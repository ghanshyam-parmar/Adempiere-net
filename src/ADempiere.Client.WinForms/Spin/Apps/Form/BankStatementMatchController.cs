using Adempiere.Core.Domains.Models;
using Compiere.MiniGrid;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Model.Core;
using Compiere.Process;
using Compiere.Util;

namespace Spin.Apps.Form;

/// <summary>
/// Controller of the Bank Statement Matcher form: it lists the payments of a bank account and the imported bank statement
/// lines, matches them manually or through the configured matchers, and writes the result back. Port of
/// <c>org.spin.apps.form.BankStatementMatchController</c>.
/// </summary>
/// <remarks>
/// <para>The Java class is the model of the <c>WBankStatementMatch</c> form; the visual table is only seen through the
/// ported <see cref="IMiniTable"/> contract (the WinForms implementation is <see cref="MiniTable"/>).</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>java.math.BigDecimal</c> Ã¢â€ â€™ <see cref="decimal"/>?/ <see cref="decimal"/>; <c>java.sql.Timestamp</c> Ã¢â€ â€™
/// <see cref="DateTime"/>?; <c>Env.NL</c> (not declared by the ported <see cref="Env"/>) Ã¢â€ â€™
/// <see cref="Environment.NewLine"/>.</item>
/// <item><c>java.util.Vector&lt;Vector&lt;Object&gt;&gt;</c> Ã¢â€ â€™ <see cref="List{T}"/> of <see cref="List{T}"/> of
/// <see cref="object"/>? (the rows); <c>Vector&lt;String&gt;</c> Ã¢â€ â€™ <see cref="List{T}"/> of
/// <see cref="string"/>; <c>HashMap&lt;Integer,T&gt;</c> Ã¢â€ â€™ <see cref="Dictionary{TKey,TValue}"/> of
/// <see cref="int"/>.</item>
/// <item><c>PreparedStatement</c> + <c>setInt/setTimestamp/setBigDecimal</c> + <c>ResultSet</c> Ã¢â€ â€™
/// <see cref="DB.PrepareStatement(string,IReadOnlyList{object?}?,string?,int)"/> with the positional parameter list, plus
/// <see cref="SqlStatement.ExecuteReader"/> and the JDBC accessors of <see cref="JdbcRead"/>; the Java
/// <c>DB.close(rs, pstmt)</c> finally block collapses into the <c>using</c> declarations.</item>
/// <item>Boolean SQL parameters: the Java query binds <c>true</c> for the <c>IsActive</c>/<c>IsACH</c> <c>CHAR(1)</c>
/// columns; the port binds the equivalent <c>"Y"</c> string (the binder does not convert booleans Ã¢â‚¬â€ see
/// <c>MBrowse</c>). The <c>getBPAccounts</c>-style binding bug of the sibling controller does not occur here: the
/// statement is built with exactly as many parameters as placeholders.</item>
/// <item><c>PreparedStatement</c> without a transaction (Java passes <see langword="null"/> as the transaction name) Ã¢â€ â€™
/// <see cref="DB.PrepareStatement(string,IReadOnlyList{object?}?,string?,int)"/> with a <see langword="null"/>
/// transaction, i.e. an auto-commit connection.</item>
/// <item><c>IDColumn</c> reads: the ported <see cref="IMiniTable"/> exposes no <c>getValueAt</c>, so the selection state
/// is read through <see cref="IMiniTable.IsRowChecked"/> and the record id through
/// <see cref="IMiniTable.GetRowKey"/>; clearing/checking is
/// <see cref="IMiniTable.SetRowChecked"/>. The behaviour is the same because the selection column of every table here is a
/// <see cref="IDColumn"/> keyed by the row key.</item>
/// <item><c>AtomicInteger</c> in <c>saveData</c>: the Java stream lambda counts with atomics; the port uses a plain
/// <c>foreach</c> loop and <see cref="int"/> counters (the iteration order is the insertion order of the map in both
/// cases, and nothing runs concurrently).</item>
/// <item><c>List.stream().collect(Collectors.toList())</c> Ã¢â€ â€™ <see cref="Enumerable.ToList{TSource}"/>; the Java
/// <c>matchedPaymentHashMap.put(entry.getValue().getC_Payment_ID(), Ã¢â‚¬Â¦)</c> key (which can be <c>0</c> or <c>-1</c>) is
/// kept unchanged.</item>
/// <item><c>MBankStatementLine(statement, import, lineNo)</c>, <c>MBankStatement.isProcessed()</c>,
/// <c>MBankStatementMatcher.getMatchersList/isMatcherValid/getMatcher</c> and
/// <c>BankStatementMatcherInterface.findMatch</c> are the ported members of the same names.</item>
/// <item><c>X_I_BankStatement.set_TrxName/saveEx/setC_Payment_ID/setC_BPartner_ID/setC_Invoice_ID/setI_IsImported/
/// setProcessed</c> Ã¢â€ â€™ <see cref="PO.Set_TrxName"/>/<see cref="PO.SaveEx()"/> and the generated settable properties
/// <c>C_Payment_ID</c>/<c>C_BPartner_ID</c>/<c>C_Invoice_ID</c>/<c>I_IsImported</c>/<c>Processed</c>.</item>
/// <item><c>log.log(Level.SEVERE, sql, e)</c> Ã¢â€ â€™ <see cref="CLogger.Log(LogLevel,string,Exception)"/>; the Java
/// <c>Msg.translate/getMsg</c> calls are <see cref="Msg.Translate(IDictionary{string,object?},string?)"/>/
/// <see cref="Msg.GetMsg(IDictionary{string,object?},string?)"/>.</item>
/// <item><c>dynInit() throws Exception</c> Ã¢â€ â€™ the port has no checked exceptions; the signature keeps the name and the
/// empty body (it only calls <c>setFromPO(null)</c>).</item>
/// </list>
/// </remarks>
public class BankStatementMatchController
{
    /// <summary>Logger (Java <c>log</c>).</summary>
    public CLogger Log { get; } = CLogger.GetCLogger(typeof(BankStatementMatchController));

    /// <summary>Bank account (Java <c>bankAccountId</c>).</summary>
    private int bankAccountId;

    /// <summary>Window number (Java <c>windowNo</c>).</summary>
    private int windowNo;

    /// <summary>Bank statement (Java <c>bankStatement</c>), or <see langword="null"/> when the form is not opened from one.</summary>
    private MBankStatement? bankStatement;

    /// <summary>Language value used in the tender-type join (Java <c>languageValue</c>).</summary>
    private string? languageValue;

    /// <summary>Imported bank statement lines to match (Java <c>importedPaymentHashMap</c>).</summary>
    private Dictionary<int, X_I_BankStatement> importedPaymentHashMap = new();

    /// <summary>Payments of the bank account to match (Java <c>currentPaymentHashMap</c>).</summary>
    private Dictionary<int, MPayment> currentPaymentHashMap = new();

    /// <summary>Imported bank statement lines already matched (Java <c>matchedPaymentHashMap</c>).</summary>
    private Dictionary<int, X_I_BankStatement> matchedPaymentHashMap = new();

    /// <summary>The payment rows shown in the table (Java <c>paymentData</c>).</summary>
    private List<List<object?>> paymentData = [];

    /// <summary>The bank account model (Java <c>account</c>).</summary>
    private MBankAccount? account;

    /// <summary>Amount from (Java <c>amtFrom</c>).</summary>
    private decimal? amtFrom;

    /// <summary>Amount to (Java <c>amtTo</c>).</summary>
    private decimal? amtTo;

    /// <summary>Date from (Java <c>dateFrom</c>).</summary>
    private DateTime? dateFrom;

    /// <summary>Date to (Java <c>dateTo</c>).</summary>
    private DateTime? dateTo;

    /// <summary>Business partner (Java <c>bpartnerId</c>).</summary>
    private int bpartnerId;

    /// <summary>Match mode (Java <c>matchMode</c>, <c>-1</c> when not chosen).</summary>
    private int matchMode = -1;

    /// <summary>Current selected payment (Java <c>currentSelectedPaymentId</c>).</summary>
    private int currentSelectedPaymentId;

    /// <summary>Current selected imported payment (Java <c>currentSelectedImportedPaymentId</c>).</summary>
    private int currentSelectedImportedPaymentId;

    /// <summary>Whether a matched row is selected (Java <c>hasSelection</c>).</summary>
    private bool hasSelection;

    /// <summary>The match-mode labels (Java <c>m_matchMode</c>).</summary>
    public string[] m_matchMode;

    /// <summary>Match mode "not matched" (Java <c>MODE_NOTMATCHED</c>).</summary>
    public const int MODE_NOTMATCHED = 0;

    /// <summary>Match mode "matched" (Java <c>MODE_MATCHED</c>).</summary>
    public const int MODE_MATCHED = 1;

    /// <summary>
    /// Creates the controller and initialises the match-mode labels (Java's instance initialiser of <c>m_matchMode</c>).
    /// </summary>
    public BankStatementMatchController()
    {
        m_matchMode =
        [
            Msg.Translate(Env.GetCtx(), "NotMatched"),
            Msg.Translate(Env.GetCtx(), "Matched")
        ];
    }

    /// <summary>
    /// Initialises the controller with the window number and the process info (Java <c>init</c>).
    /// </summary>
    /// <param name="windowNo">the window number.</param>
    /// <param name="processInfo">the process info, or <see langword="null"/>.</param>
    public void Init(int windowNo, ProcessInfo? processInfo)
    {
        SetFromPO(processInfo);
        //
        this.windowNo = windowNo;
        languageValue = Env.GetAD_Language(Env.GetCtx());
    }

    /// <summary>Clears the matched data and the manual-match indexes (Java <c>clear</c>).</summary>
    public void Clear()
    {
        matchedPaymentHashMap = new();
        ResetManualMatch();
    }

    /// <summary>Whether the form was created from a bank statement (Java <c>isFromStatement</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsFromStatement() => bankStatement is not null;

    /// <summary>The statement date of the parent bank statement (Java <c>getStatementDate</c>).</summary>
    /// <returns>the date, or <see langword="null"/> when there is no parent statement.</returns>
    public DateTime? GetStatementDate()
    {
        if (IsFromStatement())
        {
            return bankStatement!.StatementDate;
        }

        //	default
        return null;
    }

    /// <summary>The message of the match/unmatch button (Java <c>getButtonMatchMessage(boolean)</c>).</summary>
    /// <param name="isMatchMode">whether the form is in matched mode.</param>
    /// <returns>the translated message.</returns>
    public string GetButtonMatchMessage(bool isMatchMode)
    {
        if (isMatchMode)
        {
            return Msg.Translate(Env.GetCtx(), "BankStatementMatch.SimulateUnMatch");
        }

        //	Default
        return Msg.Translate(Env.GetCtx(), "BankStatementMatch.SimulateMatch");
    }

    /// <summary>The message of the match/unmatch button for the current mode (Java <c>getButtonMatchMessage()</c>).</summary>
    /// <returns>the translated message.</returns>
    public string GetButtonMatchMessage() => GetButtonMatchMessage(IsMatchedMode());

    /// <summary>The confirmation message of the match/unmatch action (Java <c>getAskMatchMessage</c>).</summary>
    /// <returns>the translated message.</returns>
    public string GetAskMatchMessage()
    {
        if (IsMatchedMode())
        {
            return Msg.Translate(Env.GetCtx(), "BankStatementMatch.AskUnMatch");
        }

        //	Default
        return Msg.Translate(Env.GetCtx(), "BankStatementMatch.AskMatch");
    }

    /// <summary>Whether the form is in matched mode (Java <c>isMatchedMode</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsMatchedMode() => GetMatchedMode() == MODE_MATCHED;

    /// <summary>The window number (Java <c>getWindowNo</c>).</summary>
    /// <returns>the window number.</returns>
    public int GetWindowNo() => windowNo;

    /// <summary>Sets the window number (Java <c>setWindowNo</c>).</summary>
    /// <param name="windowNo">the window number.</param>
    public void SetWindowNo(int windowNo) => this.windowNo = windowNo;

    /// <summary>Reinitialises the controller without a process info (Java <c>dynInit</c>).</summary>
    public void DynInit() => SetFromPO(null);

    /// <summary>
    /// Sets the bank statement and its account from the process info when it points at a statement (Java
    /// <c>setFromPO</c>).
    /// </summary>
    /// <param name="processInfo">the process info, or <see langword="null"/>.</param>
    public void SetFromPO(ProcessInfo? processInfo)
    {
        if (processInfo is not null
            && processInfo.GetTable_ID() > 0
            && processInfo.GetRecord_ID() > 0)
        {
            var statement = new MBankStatement(Env.GetCtx(), processInfo.GetRecord_ID(),
                processInfo.GetTransactionName());
            bankStatement = statement;
            bankAccountId = statement.C_BankAccount_ID;
            SetBankAccountId(bankAccountId);
        }
    }

    /// <summary>
    /// Sets the bank account and loads its model (Java <c>setBankAccountId</c>).
    /// </summary>
    /// <param name="bankAccountId">the bank account id.</param>
    public void SetBankAccountId(int bankAccountId)
    {
        this.bankAccountId = bankAccountId;
        if (bankAccountId > 0)
        {
            account = MBankAccount.Get(Env.GetCtx(), bankAccountId);
        }
    }

    /// <summary>
    /// Loads the payment rows to show in the two tables (Java <c>getPaymentData</c>).
    /// </summary>
    /// <returns>the rows.</returns>
    public List<List<object?>> GetPaymentData()
    {
        paymentData = [];
        //
        var sql = new System.Text.StringBuilder("SELECT p.C_Payment_ID, p.DateTrx, p.IsReceipt, p.DocumentNo, "
                                               + "p.C_BPartner_ID, bp.Name BPName, tt.TenderTypeName AS TenderType, "
                                               + "c.ISO_Code, (p.PayAmt * CASE WHEN p.IsReceipt = 'Y' THEN 1 ELSE -1 END) AS PayAmt, p.Description, p.* "
                                               + "FROM C_Payment p "
                                               + "INNER JOIN C_BPartner bp ON(bp.C_BPartner_ID = p.C_BPartner_ID) "
                                               + "INNER JOIN C_Currency c ON(c.C_Currency_ID = p.C_Currency_ID) "
                                               + "INNER JOIN (SELECT tt.Value AS TenderType, COALESCE(ttr.Name, tt.Name) AS TenderTypeName"
                                               + "				FROM AD_Ref_List tt"
                                               + "				LEFT JOIN AD_Ref_List_Trl ttr ON(ttr.AD_Ref_List_ID = tt.AD_Ref_List_ID AND AD_Language = '"
                                               + languageValue + "')"
                                               + "				WHERE tt.AD_Reference_ID=214) tt ON(tt.TenderType = p.TenderType) ");
        //	Where Clause
        sql.Append("WHERE p.C_BankAccount_ID = ? ");
        sql.Append(" AND p.DocStatus NOT IN('IP', 'DR') ");
        sql.Append(" AND p.IsReconciled = 'N' ");
        var statementFilter = bankStatement;
        if (statementFilter is not null)
        {
            sql.Append("AND NOT EXISTS(SELECT 1 FROM C_BankStatement bs "
                       + "INNER JOIN C_BankStatementLine bsl ON(bsl.C_BankStatement_ID = bs.C_BankStatement_ID) "
                       + "WHERE bsl.C_Payment_ID = p.C_Payment_ID "
                       + "AND bs.DocStatus IN('CO', 'CL') "
                       + "AND bsl.C_BankStatement_ID <> ").Append(statementFilter.C_BankStatement_ID).Append(") ");
        }

        //	Match
        if (IsMatchedMode())
        {
            sql.Append("AND EXISTS(SELECT 1 FROM I_BankStatement ibs "
                       + "WHERE (ibs.C_Payment_ID = p.C_Payment_ID))");
        }
        else
        {
            sql.Append("AND NOT EXISTS(SELECT 1 FROM I_BankStatement ibs "
                       + "WHERE ibs.C_Payment_ID = p.C_Payment_ID)");
        }

        //	For parameters
        //	Date Trx
        var parameters = new List<object?> { bankAccountId };
        if (GetDateFrom() is not null)
        {
            sql.Append("AND p.DateTrx >= ? ");
            parameters.Add(GetDateFrom());
        }

        if (GetDateTo() is not null)
        {
            sql.Append("AND p.DateTrx <= ? ");
            parameters.Add(GetDateTo());
        }

        //	Amount
        if (GetAmtFrom() is not null)
        {
            sql.Append("AND p.PayAmt >= ? ");
            parameters.Add(GetAmtFrom());
        }

        if (GetAmtTo() is not null)
        {
            sql.Append("AND p.PayAmt <= ? ");
            parameters.Add(GetAmtTo());
        }

        //	for BP
        if (GetBpartnerId() > 0)
        {
            sql.Append("AND p.C_BPartner_ID = ? ");
            parameters.Add(GetBpartnerId());
        }

        // role security
        var secureSql = MRole.GetDefault(Env.GetCtx(), false)
            .AddAccessSQL(sql.ToString(), "p", MRole.SQL_FULLYQUALIFIED, MRole.SQL_RO);
        //	Order by
        secureSql += "ORDER BY p.DateTrx";
        //	fill hash
        currentPaymentHashMap = new();
        try
        {
            using var statement = DB.PrepareStatement(secureSql, parameters, null);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                var line = new List<object?>
                {
                    new IDColumn(JdbcRead.GetInt(reader, "C_Payment_ID")), //  0-Selection
                    JdbcRead.GetTimestamp(reader, reader.GetOrdinal("DateTrx")), //  1-DateTrx
                    JdbcRead.GetString(reader, "IsReceipt") == "Y", //  2-IsReceipt
                    JdbcRead.GetString(reader, "DocumentNo"), //  3-DocumentNo
                    new KeyNamePair(JdbcRead.GetInt(reader, "C_BPartner_ID"),
                        JdbcRead.GetString(reader, "BPName")), //	4-BPName
                    JdbcRead.GetString(reader, "TenderType"), //  5-TenderType
                    JdbcRead.GetString(reader, "ISO_Code"), //  6-Currency
                    JdbcRead.GetDecimal(reader, reader.GetOrdinal("PayAmt")), //  7-PayAmt
                    JdbcRead.GetString(reader, "Description"), // 	8-Description
                };
                //	Add model class
                currentPaymentHashMap[JdbcRead.GetInt(reader, "C_Payment_ID")] =
                    new MPayment(Env.GetCtx(), reader, null);
                paymentData.Add(line);
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, secureSql, e);
        }

        //
        return paymentData;
    }

    /// <summary>The column names of the imported payments table (Java <c>getImportedPaymentColumnNames</c>).</summary>
    /// <returns>the column headers.</returns>
    public List<string> GetImportedPaymentColumnNames()
    {
        //  Header Info
        var columnNames = new List<string>(8)
        {
            Msg.GetMsg(Env.GetCtx(), "Select"),
            Msg.Translate(Env.GetCtx(), "DateTrx"),
            Msg.Translate(Env.GetCtx(), "IsReceipt"),
            Msg.Translate(Env.GetCtx(), "ReferenceNo"),
            Msg.Translate(Env.GetCtx(), "C_BPartner_ID"),
            Msg.Translate(Env.GetCtx(), "C_Currency_ID"),
            Msg.Translate(Env.GetCtx(), "Amount"),
            Msg.Translate(Env.GetCtx(), "Memo"),
        };
        return columnNames;
    }

    /// <summary>Configures the imported payments table (Java <c>configureImportedPaymentTable</c>).</summary>
    /// <param name="miniTable">the table.</param>
    public void ConfigureImportedPaymentTable(IMiniTable miniTable)
    {
        miniTable.SetKeyColumnIndex(0);
        miniTable.SetColumnClass(0, typeof(IDColumn), true, GetImportedPaymentColumnNames()[0]); //  0-Selection
        miniTable.SetColumnClass(1, typeof(DateTime), true); //  1-TrxDate
        miniTable.SetColumnClass(2, typeof(bool), true); //  2-IsReceipt
        miniTable.SetColumnClass(3, typeof(string), true); //  3-ReferenceNo
        miniTable.SetColumnClass(4, typeof(string), true); //  4-C_BPartner_ID
        miniTable.SetColumnClass(5, typeof(string), true); //  5-C_Currency_ID
        miniTable.SetColumnClass(6, typeof(decimal), true); //  6-Amount
        miniTable.SetColumnClass(7, typeof(string), true); //  7-Description
        //  Table UI
        miniTable.AutoSize();
    }

    /// <summary>The column names of the payments table (Java <c>getCurrentPaymentColumnNames</c>).</summary>
    /// <returns>the column headers.</returns>
    public List<string> GetCurrentPaymentColumnNames()
    {
        //  Header Info
        var columnNames = new List<string>(9)
        {
            Msg.GetMsg(Env.GetCtx(), "Select"),
            Msg.Translate(Env.GetCtx(), "DateTrx"),
            Msg.Translate(Env.GetCtx(), "IsReceipt"),
            Msg.Translate(Env.GetCtx(), "DocumentNo"),
            Msg.Translate(Env.GetCtx(), "C_BPartner_ID"),
            Msg.Translate(Env.GetCtx(), "TenderType"),
            Msg.Translate(Env.GetCtx(), "C_Currency_ID"),
            Msg.Translate(Env.GetCtx(), "Amount"),
            Msg.Translate(Env.GetCtx(), "Description"),
        };
        return columnNames;
    }

    /// <summary>Configures the payments table (Java <c>configureCurrentPaymentTable</c>).</summary>
    /// <param name="miniTable">the table.</param>
    public void ConfigureCurrentPaymentTable(IMiniTable miniTable)
    {
        miniTable.SetKeyColumnIndex(0);
        miniTable.SetColumnClass(0, typeof(IDColumn), true, GetCurrentPaymentColumnNames()[0]); //  0-Selection
        miniTable.SetColumnClass(1, typeof(DateTime), true); //  1-TrxDate
        miniTable.SetColumnClass(2, typeof(bool), true); //  2-IsCollect
        miniTable.SetColumnClass(3, typeof(string), true); //  3-DocumentNo
        miniTable.SetColumnClass(4, typeof(string), true); //  4-C_BPartner_ID
        miniTable.SetColumnClass(5, typeof(string), true); //  5-TenderType
        miniTable.SetColumnClass(6, typeof(string), true); //  6-C_Currency_ID
        miniTable.SetColumnClass(7, typeof(decimal), true); //  7-Amount
        miniTable.SetColumnClass(8, typeof(string), true); //  8-Description
        //  Table UI
        miniTable.AutoSize();
    }

    /// <summary>The column names of the matched payments table (Java <c>getMatchedPaymentColumnNames</c>).</summary>
    /// <returns>the column headers.</returns>
    public List<string> GetMatchedPaymentColumnNames()
    {
        //  Header Info
        var columnNames = new List<string>(11)
        {
            Msg.GetMsg(Env.GetCtx(), "Select"),
            Msg.Translate(Env.GetCtx(), "DateTrx"),
            Msg.Translate(Env.GetCtx(), "IsReceipt"),
            Msg.Translate(Env.GetCtx(), "DocumentNo"),
            Msg.Translate(Env.GetCtx(), "C_BPartner_ID"),
            Msg.Translate(Env.GetCtx(), "TenderType"),
            Msg.Translate(Env.GetCtx(), "C_Currency_ID"),
            Msg.Translate(Env.GetCtx(), "Amount"),
            Msg.Translate(Env.GetCtx(), "Description"),
            Msg.Translate(Env.GetCtx(), "ReferenceNo"),
            Msg.Translate(Env.GetCtx(), "Memo"),
        };
        return columnNames;
    }

    /// <summary>Configures the matched payments table (Java <c>configureMatchedPaymentTable</c>).</summary>
    /// <param name="miniTable">the table.</param>
    public void ConfigureMatchedPaymentTable(IMiniTable miniTable)
    {
        miniTable.SetKeyColumnIndex(0);
        miniTable.SetColumnClass(0, typeof(IDColumn), true, GetMatchedPaymentColumnNames()[0]); //  0-Selection
        miniTable.SetColumnClass(1, typeof(DateTime), true); //  1-TrxDate
        miniTable.SetColumnClass(2, typeof(bool), true); //  2-IsCollect
        miniTable.SetColumnClass(3, typeof(string), true); //  3-DocumentNo
        miniTable.SetColumnClass(4, typeof(string), true); //  4-C_BPartner_ID
        miniTable.SetColumnClass(5, typeof(string), true); //  5-TenderType
        miniTable.SetColumnClass(6, typeof(string), true); //  6-C_Currency_ID
        miniTable.SetColumnClass(7, typeof(decimal), true); //  7-Amount
        miniTable.SetColumnClass(8, typeof(string), true); //  8-Description
        miniTable.SetColumnClass(9, typeof(string), true); //  9-ReferenceNo
        miniTable.SetColumnClass(10, typeof(string), true); //  10-Memo
        //  Table UI
        miniTable.AutoSize();
    }

    /// <summary>
    /// Loads the imported bank statement rows to show in the two tables (Java <c>getImportedPaymentData</c>).
    /// </summary>
    /// <returns>the rows.</returns>
    public List<List<object?>> GetImportedPaymentData()
    {
        var data = new List<List<object?>>();
        //
        var sql = new System.Text.StringBuilder(
            "SELECT p.I_BankStatement_ID, p.StatementLineDate, (CASE WHEN p.TrxAmt < 0 THEN 'N' ELSE 'Y' END) AS IsReceipt, "
            + "p.ReferenceNo, p.C_BPartner_ID, (CASE WHEN p.C_BPartner_ID IS NULL THEN BPartnerValue ELSE bp.Name END) BPName, "
            + "COALESCE(p.ISO_Code, c.ISO_Code) AS ISO_Code, p.TrxAmt, p.Memo, p.* "
            + "FROM I_BankStatement p "
            + "LEFT JOIN C_BPartner bp ON(bp.C_BPartner_ID = p.C_BPartner_ID) "
            + "LEFT JOIN C_Currency c ON(c.C_Currency_ID = p.C_Currency_ID) ");
        //	Where Clause
        sql.Append("WHERE p.C_BankAccount_ID = ? ");
        //	Match
        if (IsMatchedMode())
        {
            sql.Append(
                "AND (p.C_Payment_ID IS NOT NULL OR p.C_BPartner_ID IS NOT NULL OR p.C_Invoice_ID IS NOT NULL) ");
        }
        else
        {
            sql.Append("AND (p.C_Payment_ID IS NULL AND p.C_BPartner_ID IS NULL AND p.C_Invoice_ID IS NULL) ");
        }

        //	For parameters
        var parameters = new List<object?> { bankAccountId };
        //	Date Trx
        if (GetDateFrom() is not null)
        {
            sql.Append("AND p.StatementLineDate >= ? ");
            parameters.Add(GetDateFrom());
        }

        if (GetDateTo() is not null)
        {
            sql.Append("AND p.StatementLineDate <= ? ");
            parameters.Add(GetDateTo());
        }

        //	Amount
        if (GetAmtFrom() is not null)
        {
            sql.Append("AND p.TrxAmt >= ? ");
            parameters.Add(GetAmtFrom());
        }

        if (GetAmtTo() is not null)
        {
            sql.Append("AND p.TrxAmt <= ? ");
            parameters.Add(GetAmtTo());
        }

        // role security
        var secureSql = MRole.GetDefault(Env.GetCtx(), false)
            .AddAccessSQL(sql.ToString(), "p", MRole.SQL_FULLYQUALIFIED, MRole.SQL_RO);
        //	Order by
        secureSql += "ORDER BY p.StatementLineDate";
        //	fill hash
        importedPaymentHashMap = new();
        try
        {
            using var statement = DB.PrepareStatement(secureSql, parameters, null);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                var line = new List<object?>
                {
                    new IDColumn(JdbcRead.GetInt(reader, "I_BankStatement_ID")), //  0-Selection
                    JdbcRead.GetTimestamp(reader, reader.GetOrdinal("StatementLineDate")), //  1-StatementLineDate
                    JdbcRead.GetString(reader, "IsReceipt") == "Y", //  2-IsReceipt
                    JdbcRead.GetString(reader, "ReferenceNo"), //  3-ReferenceNo
                    new KeyNamePair(JdbcRead.GetInt(reader, "C_BPartner_ID"),
                        JdbcRead.GetString(reader, "BPName")), //	4-BPName
                    JdbcRead.GetString(reader, "ISO_Code"), //  5-Currency
                    JdbcRead.GetDecimal(reader, reader.GetOrdinal("TrxAmt")), //  6-TrxAmt
                    JdbcRead.GetString(reader, "Memo"), // 	7-Memo
                };
                data.Add(line);
                //	Add model class
                importedPaymentHashMap[JdbcRead.GetInt(reader, "I_BankStatement_ID")] =
                    new X_I_BankStatement(Env.GetCtx(), reader, null);
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, secureSql, e);
        }

        //
        return data;
    }

    /// <summary>
    /// Runs the match/unmatch action for all imported rows (Java <c>actionMatchUnMatch</c>).
    /// </summary>
    /// <returns>the number of processed rows.</returns>
    public int ActionMatchUnMatch()
    {
        var processed = 0;
        //	Instance
        matchedPaymentHashMap = new();
        //	For all
        if (importedPaymentHashMap.Count == 0)
        {
            return 0;
        }

        //	Apply
        if (!IsMatchedMode())
        {
            processed = FindMatch();
        }
        else
        {
            processed = UnMatch();
        }

        //
        return processed;
    }

    /// <summary>
    /// Unmatches the rows selected in the matched table (Java <c>actionUnMatchSelected</c>).
    /// </summary>
    /// <param name="matched">the matched table.</param>
    /// <returns>the number of unmatched rows.</returns>
    public int ActionUnMatchSelected(IMiniTable matched)
    {
        var processed = 0;
        var rows = matched.GetRowCount();
        for (var i = 0; i < rows; i++)
        {
            if (matched.IsRowChecked(i))
            {
                matchedPaymentHashMap.Remove(matched.GetRowKey(i));
                processed++;
            }
        }

        //
        return processed;
    }

    /// <summary>
    /// Matches or unmatches two records manually (Java <c>actionFindManualMatch</c>).
    /// </summary>
    /// <param name="paymentId">the payment.</param>
    /// <param name="bankStatementId">the imported bank statement line.</param>
    /// <returns>whether the action succeeded.</returns>
    public bool ActionFindManualMatch(int paymentId, int bankStatementId)
    {
        var processed = false;
        //	For all
        if (importedPaymentHashMap.Count == 0)
        {
            return processed;
        }

        //	Apply
        if (!IsMatchedMode())
        {
            processed = FindManualMatch(0, 0);
        }
        else
        {
            processed = FindManualUnMatch(paymentId, bankStatementId);
        }

        //
        return processed;
    }

    /// <summary>Unmatches all imported rows that carry a payment/partner/invoice (Java <c>unMatch</c>).</summary>
    /// <returns>the number of unmatched rows.</returns>
    private int UnMatch()
    {
        var matched = 0;
        //
        foreach (var entry in importedPaymentHashMap)
        {
            var currentpayment = entry.Value;
            if (currentpayment.C_Payment_ID == 0
                && currentpayment.C_BPartner_ID == 0
                && currentpayment.C_Invoice_ID == 0)
            {
                continue;
            }

            //	put on hash
            matchedPaymentHashMap[currentpayment.C_Payment_ID] = currentpayment;
            //	remove payment
            if (currentpayment.C_Payment_ID != 0)
            {
                currentpayment.C_Payment_ID = -1;
            }

            //	Remove BPartner
            if (currentpayment.C_BPartner_ID != 0)
            {
                currentpayment.C_BPartner_ID = -1;
            }

            //	Invoice
            if (currentpayment.C_Invoice_ID != 0)
            {
                currentpayment.C_Invoice_ID = -1;
            }

            matched++;
        }

        //	Return
        return matched;
    }

    /// <summary>
    /// Finds the match between two records manually (Java <c>findManualMatch</c>).
    /// </summary>
    /// <param name="paymentId">the payment.</param>
    /// <param name="bankStatementId">the imported bank statement line.</param>
    /// <returns>whether a possible match exists.</returns>
    public bool FindManualMatch(int paymentId, int bankStatementId)
    {
        var importedPayment = importedPaymentHashMap.TryGetValue(bankStatementId, out var imported) ? imported : null;
        var currentPayment = currentPaymentHashMap.TryGetValue(paymentId, out var payment) ? payment : null;
        var processed = false;
        if (importedPayment is not null
            && currentPayment is not null)
        {
            //	Validate amount
            if ((double)(currentPayment.PayAmt ?? 0m) == (double)(importedPayment.TrxAmt ?? 0m)
                && currentPayment.C_Currency_ID == importedPayment.C_Currency_ID)
            {
                importedPayment.C_Payment_ID = paymentId;
                matchedPaymentHashMap[paymentId] = importedPayment;
                processed = true;
            }

            ResetManualMatch();
        }

        //
        if (processed)
        {
            DeleteOldMatchedImportedPayment(paymentId, bankStatementId);
        }

        //
        return processed;
    }

    /// <summary>
    /// Deletes an old matched imported payment (Java <c>deleteOldMatchedImportedPayment</c>).
    /// </summary>
    /// <param name="paymentId">the payment.</param>
    /// <param name="importedPaymentId">the imported bank statement line.</param>
    private void DeleteOldMatchedImportedPayment(int paymentId, int importedPaymentId)
    {
        var oldpaymentId = 0;
        foreach (var entry in matchedPaymentHashMap)
        {
            var currentPayment = entry.Value;
            if (currentPayment.I_BankStatement_ID == importedPaymentId)
            {
                oldpaymentId = entry.Key;
                if (oldpaymentId != paymentId)
                {
                    break;
                }
            }
        }

        //	Validate
        if (oldpaymentId > 0
            && paymentId != oldpaymentId)
        {
            matchedPaymentHashMap.Remove(oldpaymentId);
        }
    }

    /// <summary>
    /// Marks a payment as the one to apply a match for (Java <c>paymentApplyForMatch</c>).
    /// </summary>
    /// <param name="paymentId">the payment.</param>
    /// <returns>whether the match was done.</returns>
    public bool PaymentApplyForMatch(int paymentId)
    {
        currentSelectedPaymentId = paymentId;
        return ApplyManualMatch();
    }

    /// <summary>
    /// Marks an imported payment as the one to apply a match for (Java <c>importedPaymentApplyForMatch</c>).
    /// </summary>
    /// <param name="importedPaymentId">the imported bank statement line.</param>
    /// <returns>whether the match was done.</returns>
    public bool ImportedPaymentApplyForMatch(int importedPaymentId)
    {
        currentSelectedImportedPaymentId = importedPaymentId;
        return ApplyManualMatch();
    }

    /// <summary>Applies a manual match from the current selections (Java <c>applyManualMatch</c>).</summary>
    /// <returns><see langword="true"/> when the match was done.</returns>
    private bool ApplyManualMatch()
    {
        var ok = false;
        if (currentSelectedImportedPaymentId > 0
            && currentSelectedPaymentId > 0)
        {
            ok = FindManualMatch(currentSelectedPaymentId, currentSelectedImportedPaymentId);
        }

        return ok;
    }

    /// <summary>
    /// Gets the imported payment of a matched payment (Java <c>getImportedPaymentId</c>).
    /// </summary>
    /// <param name="paymentId">the payment.</param>
    /// <returns>the imported bank statement id, or <c>-1</c>.</returns>
    public int GetImportedPaymentId(int paymentId)
    {
        if (matchedPaymentHashMap.TryGetValue(paymentId, out var currentPayment))
        {
            return currentPayment.I_BankStatement_ID;
        }

        //
        return -1;
    }

    /// <summary>Resets the indexes of the manual match (Java <c>resetManualMatch</c>).</summary>
    public void ResetManualMatch()
    {
        currentSelectedPaymentId = 0;
        currentSelectedImportedPaymentId = 0;
    }

    /// <summary>
    /// Unmatches a payment manually (Java <c>findManualUnMatch</c>).
    /// </summary>
    /// <param name="paymentId">the payment.</param>
    /// <param name="bankStatementId">the imported bank statement line.</param>
    /// <returns><see langword="true"/> when the unmatch was done.</returns>
    private bool FindManualUnMatch(int paymentId, int bankStatementId)
    {
        if (importedPaymentHashMap.TryGetValue(bankStatementId, out var currentPayment))
        {
            //	remove payment
            if (currentPayment.C_Payment_ID != 0)
            {
                currentPayment.C_Payment_ID = -1;
            }

            //	Remove BPartner
            if (currentPayment.C_BPartner_ID != 0)
            {
                currentPayment.C_BPartner_ID = -1;
            }

            //	Invoice
            if (currentPayment.C_Invoice_ID != 0)
            {
                currentPayment.C_Invoice_ID = -1;
            }

            matchedPaymentHashMap[paymentId] = currentPayment;
            return true;
        }

        //	Return
        return false;
    }

    /// <summary>
    /// Finds the matches between the imported payments and the ADempiere payments (Java <c>findMatch</c>).
    /// </summary>
    /// <returns>the number of matched payments.</returns>
    private int FindMatch()
    {
        var matched = 0;
        var bankId = 0;
        if (account is not null)
        {
            bankId = account.C_Bank_ID;
        }

        var matchersList = MBankStatementMatcher.GetMatchersList(Env.GetCtx(), bankId);
        if (matchersList is null)
        {
            return 0;
        }

        //
        foreach (var entry in importedPaymentHashMap)
        {
            var currentBankStatementImport = entry.Value;
            if (currentBankStatementImport.C_Payment_ID != 0
                || currentBankStatementImport.C_BPartner_ID != 0
                || currentBankStatementImport.C_Invoice_ID != 0)
            {
                //	put on hash
                matchedPaymentHashMap[currentBankStatementImport.C_Payment_ID] = currentBankStatementImport;
                matched++;
                continue;
            }

            foreach (var matcher in matchersList)
            {
                if (matcher.IsMatcherValid())
                {
                    var info = matcher.GetMatcher()?.FindMatch(currentBankStatementImport,
                        currentPaymentHashMap.Keys.ToList(), matchedPaymentHashMap.Keys.ToList());
                    if (info is not null && info.IsMatched())
                    {
                        //	Duplicate match
                        if (matchedPaymentHashMap.ContainsKey(info.GetC_Payment_ID()))
                        {
                            continue;
                        }

                        if (info.GetC_Payment_ID() > 0)
                        {
                            currentBankStatementImport.C_Payment_ID = info.GetC_Payment_ID();
                        }

                        if (info.GetC_Invoice_ID() > 0)
                        {
                            currentBankStatementImport.C_Invoice_ID = info.GetC_Invoice_ID();
                        }

                        if (info.GetC_BPartner_ID() > 0)
                        {
                            currentBankStatementImport.C_BPartner_ID = info.GetC_BPartner_ID();
                        }

                        //	put on hash
                        matchedPaymentHashMap[currentBankStatementImport.C_Payment_ID] = currentBankStatementImport;
                        matched++;
                        break;
                    }
                }
            } //	for all matchers
        }

        //	Return
        return matched;
    }

    /// <summary>
    /// Adds the matched payments to the table (Java <c>getMatchedPayments</c>).
    /// </summary>
    /// <returns>the rows.</returns>
    public List<List<object?>> GetMatchedPayments()
    {
        var data = new List<List<object?>>();
        //
        foreach (var row in paymentData)
        {
            if (row[0] is IDColumn key
                && key.GetRecord_ID() is int recordId
                && matchedPaymentHashMap.TryGetValue(recordId, out var matched)
                && matched.Is_Changed())
            {
                //	Add Reference No
                row.Add(matched.ReferenceNo);
                //	Add Memo
                row.Add(matched.Memo);
                data.Add(row);
            }
        }

        //
        return data;
    }

    /// <summary>Clears the selection of a table (Java <c>clearSelection</c>).</summary>
    /// <param name="table">the table.</param>
    public void ClearSelection(IMiniTable table)
    {
        for (var row = 0; row < table.GetRowCount(); row++)
        {
            table.SetRowChecked(row, false);
        }
    }

    /// <summary>
    /// Saves the matched data and imports the matched lines into the bank statement (Java <c>saveData</c>).
    /// </summary>
    /// <param name="m_WindowNo">the window number (unused, as in Java).</param>
    /// <param name="trxName">the transaction name.</param>
    /// <returns>the translated result message.</returns>
    public string SaveData(int m_WindowNo, string? trxName)
    {
        var processed = 0;
        var lineNo = 10;

        foreach (var entry in importedPaymentHashMap)
        {
            var currentBankStatementImport = entry.Value;
            //	Set trx
            currentBankStatementImport.Set_TrxName(trxName);
            //	Save It
            currentBankStatementImport.SaveEx();
            //	For Bank Statement
            if (bankStatement is not null
                && bankStatement.Processed != "Y")
            {
                if (currentBankStatementImport.C_BankStatementLine_ID == 0)
                {
                    ImportMatched(currentBankStatementImport, lineNo);
                    lineNo += 10;
                }
                else
                {
                    var currentStatementLine = new MBankStatementLine(Env.GetCtx(),
                        currentBankStatementImport.C_BankStatementLine_ID, trxName);
                    currentStatementLine.C_Payment_ID =
                        currentBankStatementImport.C_Payment_ID == 0 ? -1 : currentBankStatementImport.C_Payment_ID;
                    currentStatementLine.C_BPartner_ID =
                        currentBankStatementImport.C_BPartner_ID == 0 ? -1 : currentBankStatementImport.C_BPartner_ID;
                    currentStatementLine.C_Invoice_ID =
                        currentBankStatementImport.C_Invoice_ID == 0 ? -1 : currentBankStatementImport.C_Invoice_ID;
                    currentStatementLine.SaveEx();
                }

                currentBankStatementImport.SaveEx();
            }

            processed++;
        }

        //	Return processed
        return Msg.Translate(Env.GetCtx(), "BankStatementMatch.MatchedProcessed") + ": " + processed;
    }

    /// <summary>
    /// Imports a matched line into the parent bank statement (Java <c>importMatched</c>).
    /// </summary>
    /// <param name="toBeImport">the imported bank statement line.</param>
    /// <param name="lineNo">the line number.</param>
    private void ImportMatched(X_I_BankStatement toBeImport, int lineNo)
    {
        var statement = bankStatement;
        if (statement is null)
        {
            return;
        }

        //
        var lineToImport = new MBankStatementLine(statement, toBeImport, lineNo);
        lineToImport.SaveEx();
        toBeImport.C_BankStatement_ID = statement.C_BankStatement_ID;
        toBeImport.C_BankStatementLine_ID = lineToImport.C_BankStatementLine_ID;
        toBeImport.I_IsImported = "Y";
        toBeImport.Processed = "Y";
        toBeImport.SaveEx();
    }


    /// <summary>
    /// Selects the source of a match in the two tables (Java <c>selectFromMatch</c>).
    /// </summary>
    /// <param name="currentPaymentTable">the payments table.</param>
    /// <param name="importedPaymentTable">the imported payments table.</param>
    /// <param name="paymentId">the payment.</param>
    public void SelectFromMatch(IMiniTable currentPaymentTable, IMiniTable importedPaymentTable, int paymentId)
    {
        for (var row = 0; row < currentPaymentTable.GetRowCount(); row++)
        {
            if (currentPaymentTable.GetRowKey(row) == paymentId)
            {
                currentPaymentTable.SetRowChecked(row, true);
            }
        }

        var importedPaymentId = GetImportedPaymentId(paymentId);
        if (importedPaymentId > 0)
        {
            for (var row = 0; row < importedPaymentTable.GetRowCount(); row++)
            {
                if (importedPaymentTable.GetRowKey(row) == importedPaymentId)
                {
                    importedPaymentTable.SetRowChecked(row, true);
                }
            }
        }
    }

    /// <summary>
    /// Validates the parameters of the form (Java <c>validateParameters</c>).
    /// </summary>
    /// <returns>a translated message when something is missing, otherwise <see langword="null"/>.</returns>
    public string? ValidateParameters()
    {
        var message = new System.Text.StringBuilder();
        if (bankAccountId <= 0)
        {
            message.Append("@C_BankAccount_ID@ @NotFound@");
        }

        //
        if (message.Length > 0)
        {
            return message.ToString();
        }

        //	Match Mode
        if (matchMode < 0)
        {
            if (message.Length > 0)
            {
                message.Append(Environment.NewLine);
            }

            //
            message.Append("@MatchMode@ @NotFound@");
        }

        //	Default
        return null;
    }

    /// <summary>The bank account model (Java <c>getAccount</c>).</summary>
    /// <returns>the account, or <see langword="null"/>.</returns>
    public MBankAccount? GetAccount() => account;

    /// <summary>Sets the bank account model (Java <c>setAccount</c>).</summary>
    /// <param name="account">the account.</param>
    public void SetAccount(MBankAccount? account) => this.account = account;

    /// <summary>Amount from (Java <c>getAmtFrom</c>).</summary>
    /// <returns>the amount, or <see langword="null"/>.</returns>
    public decimal? GetAmtFrom() => amtFrom;

    /// <summary>Sets the amount from (Java <c>setAmtFrom</c>).</summary>
    /// <param name="amtFrom">the amount.</param>
    public void SetAmtFrom(decimal? amtFrom) => this.amtFrom = amtFrom;

    /// <summary>Amount to (Java <c>getAmtTo</c>).</summary>
    /// <returns>the amount, or <see langword="null"/>.</returns>
    public decimal? GetAmtTo() => amtTo;

    /// <summary>Sets the amount to (Java <c>setAmtTo</c>).</summary>
    /// <param name="amtTo">the amount.</param>
    public void SetAmtTo(decimal? amtTo) => this.amtTo = amtTo;

    /// <summary>Date from (Java <c>getDateFrom</c>).</summary>
    /// <returns>the date, or <see langword="null"/>.</returns>
    public DateTime? GetDateFrom() => dateFrom;

    /// <summary>Sets the date from (Java <c>setDateFrom</c>).</summary>
    /// <param name="dateFrom">the date.</param>
    public void SetDateFrom(DateTime? dateFrom) => this.dateFrom = dateFrom;

    /// <summary>Date to (Java <c>getDateTo</c>).</summary>
    /// <returns>the date, or <see langword="null"/>.</returns>
    public DateTime? GetDateTo() => dateTo;

    /// <summary>Sets the date to (Java <c>setDateTo</c>).</summary>
    /// <param name="dateTo">the date.</param>
    public void SetDateTo(DateTime? dateTo) => this.dateTo = dateTo;

    /// <summary>Business partner (Java <c>getBpartnerId</c>).</summary>
    /// <returns>the business partner, or <c>0</c>.</returns>
    public int GetBpartnerId() => bpartnerId;

    /// <summary>Sets the business partner (Java <c>setBpartnerId</c>).</summary>
    /// <param name="bpartnerId">the business partner.</param>
    public void SetBpartnerId(int bpartnerId) => this.bpartnerId = bpartnerId;

    /// <summary>The match mode (Java <c>getMatchedMode</c>).</summary>
    /// <returns>the match mode, or <c>-1</c> when not chosen.</returns>
    public int GetMatchedMode() => matchMode;

    /// <summary>Sets the match mode (Java <c>setMatchMode</c>).</summary>
    /// <param name="matchMode">the match mode.</param>
    public void SetMatchMode(int matchMode) => this.matchMode = matchMode;

    /// <summary>The bank account id (Java <c>getBankAccountId</c>).</summary>
    /// <returns>the bank account id.</returns>
    public int GetBankAccountId() => bankAccountId;

    /// <summary>Whether a matched row is selected (Java <c>isHasSelection</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsHasSelection() => hasSelection;

    /// <summary>Sets whether a matched row is selected (Java <c>setHasSelection</c>).</summary>
    /// <param name="hasSelection">the flag.</param>
    public void SetHasSelection(bool hasSelection) => this.hasSelection = hasSelection;
}
