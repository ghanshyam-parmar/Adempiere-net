using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.MiniGrid;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Apps.Forms;

/// <summary>
/// Model of the (deprecated) "Create From" selection for bank statements: builds the payment query, fills the mini table
/// and creates the statement lines. Port of <c>org.compiere.apps.form.CreateFromStatement</c>.
/// </summary>
/// <remarks>
/// <para>Java marks the class <c>@Deprecated</c> (FR [ 441 ]: the form moved to a Smart Browse); the port keeps it for
/// the deprecated code path and repeats the note.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>Vector&lt;Vector&lt;Object&gt;&gt;</c> → <see cref="List{T}"/> of <see cref="List{T}"/> of
/// <see cref="object"/>?; <c>Vector&lt;String&gt;</c> → <see cref="List{T}"/> of <see cref="string"/>.</item>
/// <item><c>java.sql.Timestamp</c> → <see cref="DateTime"/>?; <c>BigDecimal</c> → <see cref="decimal"/>?</item>
/// <item><c>PreparedStatement</c>/<c>ResultSet</c> → the port's prepared statement with a positional parameter list and a
/// <see cref="System.Data.Common.DbDataReader"/>; Java's <c>setParameters(pstmt, …)</c> setters become the list built by
/// <see cref="SetParameters"/>, Java's 1-based <c>ResultSet</c> ordinals become 0-based reader ordinals and
/// <c>DB.close(rs, pstmt)</c> becomes the <c>using</c> scopes.</item>
/// <item><c>IMiniTable.getValueAt(int,int)</c> is not declared by the ported <see cref="IMiniTable"/> (Java declares it;
/// the port's interface omits it). The private <see cref="GetValueAt"/> resolves it through <see cref="MiniTable"/>, the
/// single implementation, and reports the gap for the interface (documented, not edited here).</item>
/// <item><c>MBankStatement.getBankAccount()</c> returns the generated <see cref="Adempiere.Core.Domains.Models.X_C_BankAccount"/>
/// in the port (Java returns <c>MBankAccount</c>, which is not ported), so the field is typed accordingly.</item>
/// <item>Java's generated setters (<c>bsl.setDateAcct</c>, <c>setValutaDate</c>, <c>setTrxAmt</c>, <c>setStmtAmt</c>,
/// <c>setC_Currency_ID</c>) are the ported row properties; <c>setStatementLineDate</c> stays the ported method because
/// Java overrides it.</item>
/// <item><c>AdempiereException</c> is the ported <see cref="AdempiereException"/>; <c>I_C_BankStatement.Table_ID</c> is
/// the ported domain constant.</item>
/// </list>
/// <para>The class has no nested type and no constant in Java; the logger and the fields keep their Java names.</para>
/// </remarks>
[Obsolete("Deprecated in Java (FR [ 441 ] - Create From for C_BankStatement replaced by a Smart Browse).")]
public class CreateFromStatement
{
    /// <summary>Logger (Java <c>log</c>, created per subclass).</summary>
    protected readonly CLogger log = CLogger.GetCLogger(typeof(CreateFromStatement));

    /// <summary>Model statement (Java <c>m_BankStatement</c>).</summary>
    private MBankStatement? m_BankStatement;

    /// <summary>Bank account of the statement (Java <c>m_BankAccount</c>).</summary>
    private X_C_BankAccount? m_BankAccount;

    /// <summary>Record identifier (Java <c>m_Record_ID</c>).</summary>
    private int m_Record_ID;

    /// <summary>
    /// Validates the table and record the form was opened for and loads the statement and its bank account
    /// (Java <c>validTable</c>).
    /// </summary>
    /// <param name="adTableId">the table the form is invoked from.</param>
    /// <param name="recordId">the statement record.</param>
    /// <exception cref="AdempiereException">when the table is not <c>C_BankStatement</c> or the record id is not set.</exception>
    protected void ValidTable(int adTableId, int recordId)
    {
        //	Valid Table
        if (adTableId != I_C_BankStatement.Table_ID)
        {
            throw new AdempiereException("@AD_Table_ID@ @C_BankStatement_ID@ @NotFound@");
        }

        //	Valid Record Identifier
        if (recordId <= 0)
        {
            throw new AdempiereException("@SaveErrorRowNotFound@");
        }

        //	Default
        m_Record_ID = recordId;
        //	Instance Bank Statement
        m_BankStatement = new MBankStatement(Env.GetCtx(), m_Record_ID, null);
        m_BankAccount = m_BankStatement.GetBankAccount();
    }

    /// <summary>
    /// The statement's bank account id, or 0 when no statement is loaded (Java <c>getC_BankAccount_ID</c>).
    /// </summary>
    /// <returns>the bank account id.</returns>
    protected int GetC_BankAccount_ID()
    {
        //	Valid null
        if (m_BankStatement is not null)
        {
            return m_BankStatement.C_BankAccount_ID;
        }

        //	Default
        return 0;
    }

    /// <summary>
    /// Builds the SQL where clause of the payment query, including the leading <c>AND</c> clauses
    /// (Java <c>getSQLWhere</c>); <see cref="SetParameters"/> binds the matching values.
    /// </summary>
    /// <param name="documentNo">document number filter (empty for none).</param>
    /// <param name="bPartner">business partner id filter, or <see langword="null"/>.</param>
    /// <param name="dateFrom">transaction date from, or <see langword="null"/>.</param>
    /// <param name="dateTo">transaction date to, or <see langword="null"/>.</param>
    /// <param name="amtFrom">amount from, or <see langword="null"/>.</param>
    /// <param name="amtTo">amount to, or <see langword="null"/>.</param>
    /// <param name="docType">document type filter, or <see langword="null"/>.</param>
    /// <param name="tenderType">tender type filter, or <see langword="null"/>.</param>
    /// <param name="authCode">authorisation code filter (empty for none).</param>
    /// <returns>the where clause.</returns>
    public string GetSQLWhere(string documentNo, object? bPartner, object? dateFrom, object? dateTo,
        object? amtFrom, object? amtTo, object? docType, object? tenderType, string authCode)
    {
        var sql = new System.Text.StringBuilder("WHERE p.Processed='Y' AND p.IsReconciled='N'"
        + " AND p.DocStatus IN ('CO','CL','RE','VO') AND p.PayAmt<>0"
        + " AND p.C_BankAccount_ID = ?");

        sql.Append(" AND NOT EXISTS (SELECT * FROM C_BankStatementLine l "
        //	Voided Bank Statements have 0 StmtAmt
            + "WHERE p.C_Payment_ID=l.C_Payment_ID AND l.StmtAmt <> 0)");

        if (documentNo.Length > 0)
        {
            sql.Append(" AND UPPER(p.DocumentNo) LIKE ?");
        }

        //
        if (bPartner is not null)
        {
            sql.Append(" AND p.C_BPartner_ID=?");
        }

        //
        if (dateFrom is not null || dateTo is not null)
        {
            var from = (DateTime?)dateFrom;
            var to = (DateTime?)dateTo;
            if (from is null && to is not null)
            {
                sql.Append(" AND TRUNC(p.DateTrx, 'DD') <= ?");
            }
            else if (from is not null && to is null)
            {
                sql.Append(" AND TRUNC(p.DateTrx, 'DD') >= ?");
            }
            else if (from is not null && to is not null)
            {
                sql.Append(" AND TRUNC(p.DateTrx, 'DD') BETWEEN ? AND ?");
            }
        }

        //
        if (amtFrom is not null || amtTo is not null)
        {
            var from = (decimal?)amtFrom;
            var to = (decimal?)amtTo;
            if (from is null && to is not null)
            {
                sql.Append(" AND p.PayAmt <= ?");
            }
            else if (from is not null && to is null)
            {
                sql.Append(" AND p.PayAmt >= ?");
            }
            else if (from is not null && to is not null)
            {
                sql.Append(" AND p.PayAmt BETWEEN ? AND ?");
            }
        }

        if (docType is not null)
        {
            sql.Append(" AND p.C_DocType_ID=?");
        }

        if (tenderType?.ToString() is { Length: > 0 })
        {
            sql.Append(" AND p.TenderType=?");
        }

        if (authCode.Length > 0)
        {
            sql.Append(" AND p.R_AuthCode LIKE ?");
        }

        log.Fine(sql.ToString());
        return sql.ToString();
    }	//	getSQLWhere

    /// <summary>
    /// Builds the positional parameters of the query defined by <see cref="GetSQLWhere"/> (Java
    /// <c>setParameters(PreparedStatement, boolean, …)</c>; the <c>forCount</c> flag is unused in Java too).
    /// </summary>
    /// <param name="forCount">whether the statement counts records; unused, as in Java.</param>
    /// <param name="documentNo">document number filter.</param>
    /// <param name="bPartner">business partner filter.</param>
    /// <param name="dateFrom">date from.</param>
    /// <param name="dateTo">date to.</param>
    /// <param name="amtFrom">amount from.</param>
    /// <param name="amtTo">amount to.</param>
    /// <param name="docType">document type.</param>
    /// <param name="tenderType">tender type.</param>
    /// <param name="authCode">authorisation code.</param>
    /// <returns>the parameter list, in select order.</returns>
    private List<object?> SetParameters(bool forCount, string documentNo, object? bPartner, object? dateFrom,
        object? dateTo, object? amtFrom, object? amtTo, object? docType, object? tenderType, string authCode)
    {
        _ = forCount;
        var parameters = new List<object?>
        {
            m_BankStatement?.C_BankAccount_ID ?? 0,
        };

        if (documentNo.Length > 0)
        {
            parameters.Add(GetSQLText(documentNo));
        }

        //
        if (bPartner is not null)
        {
            var bp = (int)bPartner;
            parameters.Add(bp);
            log.Fine("BPartner=" + bp);
        }

        //
        if (dateFrom is not null || dateTo is not null)
        {
            var from = (DateTime?)dateFrom;
            var to = (DateTime?)dateTo;
            log.Fine("Date From=" + from + ", To=" + to);
            if (from is null && to is not null)
            {
                parameters.Add(to);
            }
            else if (from is not null && to is null)
            {
                parameters.Add(from);
            }
            else if (from is not null && to is not null)
            {
                parameters.Add(from);
                parameters.Add(to);
            }
        }

        //
        if (amtFrom is not null || amtTo is not null)
        {
            var from = (decimal?)amtFrom;
            var to = (decimal?)amtTo;
            log.Fine("Amt From=" + from + ", To=" + to);
            if (from is null && to is not null)
            {
                parameters.Add(to);
            }
            else if (from is not null && to is null)
            {
                parameters.Add(from);
            }
            else if (from is not null && to is not null)
            {
                parameters.Add(from);
                parameters.Add(to);
            }
        }

        if (docType is not null)
        {
            parameters.Add((int)docType);
        }

        if (tenderType?.ToString() is { Length: > 0 })
        {
            parameters.Add((string)tenderType);
        }

        if (authCode.Length > 0)
        {
            parameters.Add(GetSQLText(authCode));
        }

        return parameters;
    }   //  setParameters

    /// <summary>
    /// Upper-cases a text filter and appends the <c>%</c> wildcard (Java <c>getSQLText</c>).
    /// </summary>
    /// <param name="text">the filter text.</param>
    /// <returns>the upper-case text ending in <c>%</c>.</returns>
    private string GetSQLText(string text)
    {
        var s = text.ToUpperInvariant();
        if (!s.EndsWith('%'))
        {
            s += "%";
        }

        log.Fine("String=" + s);
        return s;
    }   //  getSQLText

    /// <summary>
    /// Loads the unreconciled payments of the statement's bank account (Java <c>getBankData</c>).
    /// </summary>
    /// <param name="documentNo">document number filter.</param>
    /// <param name="bPartner">business partner filter.</param>
    /// <param name="dateFrom">date from.</param>
    /// <param name="dateTo">date to.</param>
    /// <param name="amtFrom">amount from.</param>
    /// <param name="amtTo">amount to.</param>
    /// <param name="docType">document type.</param>
    /// <param name="tenderType">tender type.</param>
    /// <param name="authCode">authorisation code.</param>
    /// <returns>the rows: selected, date, payment, currency, amount, converted amount, business partner.</returns>
    protected List<List<object?>> GetBankData(string documentNo, object? bPartner, object? dateFrom, object? dateTo,
        object? amtFrom, object? amtTo, object? docType, object? tenderType, string authCode)
    {
        var data = new List<List<object?>>();

        var sql = "SELECT p.DateTrx,p.C_Payment_ID,p.DocumentNo, p.C_Currency_ID,c.ISO_Code, p.PayAmt,"
            + "currencyConvert(p.PayAmt,p.C_Currency_ID,ba.C_Currency_ID,pay.DateAcct,p.C_ConversionType_ID,p.AD_Client_ID,p.AD_Org_ID),"
            + " bp.Name "
            + "FROM C_BankAccount ba"
            + " INNER JOIN C_Payment_v p ON (p.C_BankAccount_ID=ba.C_BankAccount_ID)"
            + " INNER JOIN C_Payment pay ON (p.C_Payment_ID=pay.C_Payment_ID)"
            + " INNER JOIN C_Currency c ON (p.C_Currency_ID=c.C_Currency_ID)"
            + " LEFT OUTER JOIN C_BPartner bp ON (p.C_BPartner_ID=bp.C_BPartner_ID) ";

        sql = sql + GetSQLWhere(documentNo, bPartner, dateFrom, dateTo, amtFrom, amtTo, docType, tenderType, authCode)
            + " ORDER BY p.DateTrx";

        try
        {
            var parameters = SetParameters(false, documentNo, bPartner, dateFrom, dateTo, amtFrom, amtTo, docType,
                tenderType, authCode);
            using var pstmt = DB.PrepareStatement(sql, parameters);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var line = new List<object?>(6);
                line.Add(false);                                                            //  0-Selection
                line.Add(rs.IsDBNull(0) ? null : rs.GetDateTime(0));                        //  1-DateTrx
                var pp = new KeyNamePair(
                    rs.IsDBNull(1) ? 0 : rs.GetInt32(1),
                    rs.IsDBNull(2) ? null : rs.GetString(2));
                line.Add(pp);                                                               //  2-C_Payment_ID
                pp = new KeyNamePair(
                    rs.IsDBNull(3) ? 0 : rs.GetInt32(3),
                    rs.IsDBNull(4) ? null : rs.GetString(4));
                line.Add(pp);                                                               //  3-Currency
                line.Add(rs.IsDBNull(5) ? null : rs.GetDecimal(5));                         //  4-PayAmt
                line.Add(rs.IsDBNull(6) ? null : rs.GetDecimal(6));                         //  5-Conv Amt
                line.Add(rs.IsDBNull(7) ? null : rs.GetString(7));                          //  6-BPartner
                data.Add(line);
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }

        return data;
    }

    /// <summary>
    /// Configures the mini table's columns (Java <c>configureMiniTable</c>).
    /// </summary>
    /// <param name="miniTable">the selection table.</param>
    protected void ConfigureMiniTable(IMiniTable miniTable)
    {
        miniTable.SetColumnClass(0, typeof(bool), false);        //  0-Selection
        miniTable.SetColumnClass(1, typeof(DateTime), true);     //  1-TrxDate
        miniTable.SetColumnClass(2, typeof(string), true);       //  2-Payment
        miniTable.SetColumnClass(3, typeof(string), true);       //  3-Currency
        miniTable.SetColumnClass(4, typeof(decimal), true);      //  4-Amount
        miniTable.SetColumnClass(5, typeof(decimal), true);      //  5-ConvAmount
        miniTable.SetColumnClass(6, typeof(string), true);       //  6-BPartner
        //  Table UI
        miniTable.AutoSize();
    }

    /// <summary>
    /// Creates a statement line for every checked payment (Java <c>save</c>).
    /// </summary>
    /// <param name="miniTable">the selection table.</param>
    /// <param name="trxName">the transaction name, or <see langword="null"/>.</param>
    /// <returns>always <see langword="true"/> (as in Java, which reports failures through the logger).</returns>
    public bool Save(IMiniTable miniTable, string? trxName)
    {
        //  fixed values
        var bs = new MBankStatement(Env.GetCtx(), m_Record_ID, trxName);
        log.Config(bs.ToString());

        //  Lines
        for (var i = 0; i < miniTable.GetRowCount(); i++)
        {
            if (GetValueAt(miniTable, i, 0) is bool selected && selected)
            {
                var trxDate = (DateTime?)GetValueAt(miniTable, i, 1);   //  1-DateTrx
                var pp = (KeyNamePair?)GetValueAt(miniTable, i, 2);     //  2-C_Payment_ID
                var cPaymentId = pp?.Key ?? 0;
                pp = (KeyNamePair?)GetValueAt(miniTable, i, 3);         //  3-Currency
                var cCurrencyId = pp?.Key ?? 0;
                var trxAmt = (decimal?)GetValueAt(miniTable, i, 5) ?? 0m;   //  5- Conv Amt

                log.Fine("Line Date=" + trxDate
                    + ", Payment=" + cPaymentId + ", Currency=" + cCurrencyId + ", Amt=" + trxAmt);
                //
                var bsl = new MBankStatementLine(bs);

                // BF3439695 - Create from for Statement Line picks wrong date
                bsl.DateAcct = bs.StatementDate;
                bsl.SetStatementLineDate(bs.StatementDate);
                bsl.ValutaDate = trxDate;

                bsl.SetPayment(new MPayment(Env.GetCtx(), cPaymentId, trxName));

                bsl.TrxAmt = trxAmt;
                bsl.StmtAmt = trxAmt;
                bsl.C_Currency_ID = m_BankAccount?.C_Currency_ID ?? 0;

                if (!bsl.Save())
                {
                    log.Log(LogLevel.Severe, "Line not created #" + i);
                }
            }   //  if selected
        }   //  for all rows

        return true;
    }   //  save

    /// <summary>
    /// The column headers of the selection table (Java <c>getOISColumnNames</c>).
    /// </summary>
    /// <returns>the translated column names.</returns>
    protected List<string> GetOISColumnNames()
    {
        //  Header Info
        var columnNames = new List<string>(6)
        {
            Msg.GetMsg(Env.GetCtx(), "Select"),
            Msg.Translate(Env.GetCtx(), "Date"),
            Msg.GetElement(Env.GetCtx(), "C_Payment_ID"),
            Msg.Translate(Env.GetCtx(), "C_Currency_ID"),
            Msg.Translate(Env.GetCtx(), "Amount"),
            Msg.Translate(Env.GetCtx(), "ConvertedAmount"),
            Msg.Translate(Env.GetCtx(), "C_BPartner_ID"),
        };

        return columnNames;
    }

    /// <summary>
    /// Reads a cell of the selection table (substitute for the <c>getValueAt</c> that the ported
    /// <see cref="IMiniTable"/> does not declare).
    /// </summary>
    /// <param name="miniTable">the selection table.</param>
    /// <param name="row">the row.</param>
    /// <param name="column">the column.</param>
    /// <returns>the cell value.</returns>
    /// <exception cref="NotSupportedException">when the table is not a <see cref="MiniTable"/>.</exception>
    private static object? GetValueAt(IMiniTable miniTable, int row, int column)
    {
        if (miniTable is MiniTable table)
        {
            return table.GetValueAt(row, column);
        }

        throw new NotSupportedException(
            "IMiniTable.getValueAt is not declared by the ported IMiniTable; pass a MiniGrid.MiniTable.");
    }
}
