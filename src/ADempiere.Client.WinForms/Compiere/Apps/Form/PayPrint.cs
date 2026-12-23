using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Lookup;
using Compiere.Util;

namespace Compiere.Apps.Forms;

/// <summary>
/// Payment print/export data model: loads the bank account, payment rules and document number of a payment selection and
/// keeps the created selection checks and payment batch. Port of <c>org.compiere.apps.form.PayPrint</c>.
/// </summary>
/// <remarks>
/// <para>Java is the non-visual half of the form; <c>VPayPrint</c> extends it and owns the Swing components. The port keeps
/// the split and keeps the Java public fields with their names (<c>windowNo</c>, <c>bankAccountId</c>,
/// <c>paymentExportClass</c>, <c>paySelectionId</c>, <c>paySelectionChecks</c>, <c>paymentBatch</c>, <c>bank</c>,
/// <c>currency</c>, <c>balance</c>, <c>noPayments</c>, <c>documentNo</c>) so the ported form derives from this class
/// unchanged. Java marks the class <c>@Deprecated</c> (FR [ 297 ] moved the process to the payment-selection document
/// workflow); the port keeps it for the same compatibility reason.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>BigDecimal</c> → <see cref="decimal"/> (<c>Env.ZERO</c> → <c>0m</c>); <c>Integer</c> → <see cref="int"/>?;
/// <c>ArrayList</c> → <see cref="List{T}"/>.</item>
/// <item><c>PreparedStatement</c>/<c>ResultSet</c> → <see cref="DB.PrepareStatement(string,IReadOnlyList{object?},string?,int)"/>
/// with the positional parameter list plus a <see cref="System.Data.Common.DbDataReader"/> and the
/// <see cref="JdbcRead"/> accessors (reads by column name); <c>SQLException</c> → <see cref="Exception"/>.</item>
/// <item><c>Query.count()</c> → <see cref="Query.Count"/> with <c>setClient_ID()</c>/<c>setParameters(...)</c> →
/// <see cref="Query.SetClient_ID"/> and <see cref="Query.SetParameters(object?[])"/>.</item>
/// <item><c>MLookupFactory.getLookup_List(language, 195)</c> → <see cref="MLookupFactory.GetLookup_List"/>;
/// <c>info.Query</c>/<c>info.KeyColumn</c> are the ported public fields of <see cref="MLookupInfo"/>.</item>
/// <item><c>DB.getSQLValueEx(trxName, sql, parameters)</c> → <see cref="DB.GetSQLValueEx"/> returning <c>-1</c> when no row
/// matched, exactly the value the Java method used to report a missing bank-account document.</item>
/// <item><c>MBankAccount.setDocumentCurrentNext</c> → <see cref="MBankAccount.SetDocumentCurrentNext"/>.</item>
/// <item><c>Class.getName()</c> in the two diagnostics is replaced by the message key plus the parameters, because the port
/// has no logger that prints Java class names.</item>
/// </list>
/// <para>The class has no constant, no nested type and (implicitly) no state in Java beyond the fields listed above.</para>
/// </remarks>
public class PayPrint
{
    /// <summary>Logger (Java <c>log</c>).</summary>
    public static readonly CLogger log = CLogger.GetCLogger(typeof(PayPrint));

    /// <summary>Window number (Java <c>windowNo</c>).</summary>
    public int windowNo;

    /// <summary>The used bank account, or -1 (Java <c>bankAccountId</c>).</summary>
    public int bankAccountId = -1;

    /// <summary>The export class of the bank account (Java <c>paymentExportClass</c>).</summary>
    public string? paymentExportClass;

    /// <summary>The payment selection (Java <c>paySelectionId</c>).</summary>
    public int paySelectionId;

    /// <summary>The payment information rows (Java <c>paySelectionChecks</c>).</summary>
    public List<MPaySelectionCheck> paySelectionChecks = [];

    /// <summary>The payment batch (Java <c>paymentBatch</c>).</summary>
    public MPaymentBatch? paymentBatch;

    /// <summary>The bank display text (Java <c>bank</c>).</summary>
    public string? bank;

    /// <summary>The currency ISO code (Java <c>currency</c>).</summary>
    public string? currency;

    /// <summary>The current bank balance (Java <c>balance</c>).</summary>
    public decimal? balance;

    /// <summary>The number of payments as text (Java <c>noPayments</c>).</summary>
    public string? noPayments;

    /// <summary>The next document number (Java <c>documentNo</c>).</summary>
    public int? documentNo;

    /// <summary>
    /// Loads the bank account of the payment selection (Java <c>loadPaySelectInfo</c>, FR [ 297 ] changed it to the document
    /// type).
    /// </summary>
    /// <param name="paySelectionId">the payment selection id.</param>
    public void LoadPaySelectInfo(int paySelectionId)
    {
        //  load Banks from PaySelectLine
        bankAccountId = -1;
        var sql = "SELECT ps.C_BankAccount_ID, (b.Name || ' ' || ba.AccountNo) AS BankName,"	//	1..2
            + " c.ISO_Code, CurrentBalance, dt.IsPayrollPayment, ba.PaymentExportClass, ba.PayrollPaymentExportClass "	//	3..5
            + "FROM C_PaySelection ps"
            + " INNER JOIN C_BankAccount ba ON (ps.C_BankAccount_ID=ba.C_BankAccount_ID)"
            + " INNER JOIN C_Bank b ON (ba.C_Bank_ID=b.C_Bank_ID)"
            + " INNER JOIN C_Currency c ON (ba.C_Currency_ID=c.C_Currency_ID) "
            + " INNER JOIN C_DocType dt ON(dt.C_DocType_ID = ps.C_DocType_ID) "
            + "WHERE ps.C_PaySelection_ID=? "
            + "AND ps.DocStatus IN('CO', 'CL') "
            + "AND ba.IsActive='Y'";
        try
        {
            using var pstmt = DB.PrepareStatement(sql, [paySelectionId], null);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                bankAccountId = JdbcRead.GetInt(rs, "C_BankAccount_ID");
                bank = JdbcRead.GetString(rs, "BankName");
                currency = JdbcRead.GetString(rs, "ISO_Code");
                balance = JdbcRead.GetDecimal(rs, rs.GetOrdinal("CurrentBalance"));
                var isPayrollPayment = JdbcRead.GetString(rs, "IsPayrollPayment");
                var payrollExportClass = JdbcRead.GetString(rs, "PayrollPaymentExportClass");
                paymentExportClass = JdbcRead.GetString(rs, "PaymentExportClass");
                if (!Compiere.Util.Util.IsEmpty(isPayrollPayment)
                        && isPayrollPayment == "Y"
                        && !Compiere.Util.Util.IsEmpty(payrollExportClass))
                {
                    paymentExportClass = payrollExportClass;
                }
            }
            else
            {
                bankAccountId = -1;
                bank = string.Empty;
                currency = string.Empty;
                balance = 0m;
                paymentExportClass = null;
                log.Severe("No active BankAccount for C_PaySelection_ID=" + paySelectionId);
            }
        }
        catch (Exception e)
        {
            log.Severe(sql + " - " + e);
        }
    }

    /// <summary>
    /// Loads the payment rules that exist for the selection (Java <c>loadPaymentRule</c>).
    /// </summary>
    /// <param name="paySelectionId">the payment selection id.</param>
    /// <returns>the value/name pairs.</returns>
    public List<ValueNamePair> LoadPaymentRule(int paySelectionId)
    {
        var data = new List<ValueNamePair>();

        // load PaymentRule for Bank
        const int AD_Reference_ID = 195;  //  MLookupInfo.getAD_Reference_ID("All_Payment Rule");
        var language = Language.GetLanguage(Env.GetAD_Language(Env.GetCtx()));
        var info = MLookupFactory.GetLookup_List(language, AD_Reference_ID);
        var orderBy = info.Query.IndexOf(" ORDER BY", StringComparison.Ordinal);
        var sql = info.Query[..orderBy]
            + " AND " + info.KeyColumn
            + " IN (SELECT PaymentRule FROM C_PaySelectionCheck WHERE C_PaySelection_ID=?) "
            + info.Query[orderBy..];
        try
        {
            using var pstmt = DB.PrepareStatement(sql, [paySelectionId], null);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var pp = new ValueNamePair(JdbcRead.GetString(rs, 2), JdbcRead.GetString(rs, 3));
                data.Add(pp);
            }
        }
        catch (Exception e)
        {
            log.Severe(sql + " - " + e);
        }

        if (data.Count == 0)
        {
            log.Config("PaySel=" + paySelectionId + ", BAcct=" + bankAccountId + " - " + sql);
        }

        return data;
    }

    /// <summary>
    /// Loads the document number and the payment count for a payment rule (Java <c>loadPaymentRuleInfo</c>).
    /// </summary>
    /// <param name="paySelectionId">the payment selection id.</param>
    /// <param name="paymentRule">the payment rule value.</param>
    /// <returns><see langword="null"/> when the data was found, otherwise the error message key.</returns>
    public string? LoadPaymentRuleInfo(int paySelectionId, string? paymentRule)
    {
        var paymentCount = new Query(Env.GetCtx(), MPaySelectionCheck.Table_Name,
                MPaySelectionCheck.COLUMNNAME_C_PaySelection_ID + "=?", null)
            .SetClient_ID()
            .SetParameters(paySelectionId)
            .Count();

        noPayments = paymentCount.ToString(System.Globalization.CultureInfo.InvariantCulture);
        string? msg = null;
        //"SELECT CurrentNext FROM C_BankAccountDoc WHERE  C_BankAccount_ID=? AND PaymentRule=? AND IsActive=?
        var sql = new System.Text.StringBuilder();
        sql.Append("SELECT ")
            .Append(X_C_BankAccountDoc.COLUMNNAME_CurrentNext)
            .Append(" FROM ")
            .Append(X_C_BankAccountDoc.Table_Name)
            .Append(" WHERE ")
            .Append(X_C_BankAccountDoc.COLUMNNAME_C_BankAccount_ID).Append("=? AND ")
            .Append(X_C_BankAccountDoc.COLUMNNAME_PaymentRule).Append("=? AND ")
            .Append(X_C_BankAccountDoc.COLUMNNAME_IsActive).Append("=?");

        //  DocumentNo
        documentNo = DB.GetSQLValueEx(null, sql.ToString(), bankAccountId, paymentRule, true);
        if (documentNo == -1)
        {
            log.Severe("VPayPrint.loadPaymentRuleInfo - No active BankAccountDoc for C_BankAccount_ID="
                    + bankAccountId + " AND PaymentRule=" + paymentRule);
            msg = "VPayPrintNoDoc";
        }

        return msg;
    }

    /// <summary>
    /// The validation code that restricts the payment-selection lookup to completed selections with unpaid checks (Java
    /// <c>getValidationCode</c>).
    /// </summary>
    /// <returns>the SQL validation code.</returns>
    protected string GetValidationCode()
    {
        return "C_PaySelection.DocStatus = 'CO' "
            + "AND C_PaySelection.C_BankAccount_ID IS NOT NULL "
            + "AND EXISTS(SELECT 1 FROM C_PaySelectionCheck psc "
            + "				LEFT JOIN C_Payment p ON(p.C_Payment_ID = psc.C_Payment_ID) "
            + "				WHERE psc.C_PaySelection_ID = C_PaySelection.C_PaySelection_ID "
            + "				AND (psc.C_Payment_ID IS NULL OR p.DocStatus NOT IN('CO', 'CL')))";
    }

    /// <summary>
    /// Sets the next document number of the bank account document (Java <c>setBankAccountNextSequence</c>).
    /// </summary>
    /// <param name="paymentRule">the payment rule.</param>
    /// <param name="lastDocumentNo">the last document number used.</param>
    protected void SetBankAccountNextSequence(string? paymentRule, int lastDocumentNo)
    {
        if (bankAccountId > 0)
        {
            var bankAccount = MBankAccount.Get(Env.GetCtx(), bankAccountId);
            bankAccount.SetDocumentCurrentNext(paymentRule, lastDocumentNo);
        }
    }
}
