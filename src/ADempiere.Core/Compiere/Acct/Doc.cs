using System.Data.Common;
using System.Globalization;

using Compiere.Model;
using Compiere.Model.Acct.Core;
using Compiere.Model.Cost;
using Compiere.Util;
using System.Reflection;
using System.Xml.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Product;
using Compiere.Process;
using DocActionInterface = Compiere.Process.DocAction;
using Adempiere.Exceptions;

namespace Compiere.Acct;

/// <summary>
/// Posting Document Root. Port of <c>org.compiere.acct.Doc</c> (2,805 lines).
/// </summary>
/// <remarks>
/// <para>
/// This class is the contract that every <c>Doc_*</c> accounting subclass is ported against.
/// Java member names are preserved; only the first letter is capitalised for methods/properties
/// (Java <c>getAmount</c> → <c>GetAmount</c>, <c>loadDocumentDetails</c> → <c>LoadDocumentDetails</c>).
/// Fields keep their Java names verbatim (<c>p_po</c>, <c>p_lines</c>, <c>p_Status</c>, <c>p_Error</c>, <c>log</c>).
/// </para>
/// <para><b>Abstract members every subclass MUST override (exact C# signatures)</b></para>
/// <list type="bullet">
/// <item><description>
/// <c>protected abstract string? LoadDocumentDetails();</c>
/// — Java <c>protected abstract String loadDocumentDetails()</c>. Returns an error message or <see langword="null"/>.
/// </description></item>
/// <item><description>
/// <c>public abstract decimal GetBalance();</c>
/// — Java <c>public abstract BigDecimal getBalance()</c>. Source balance: positive when the header total is
/// larger than the sum of lines (and tax).
/// </description></item>
/// <item><description>
/// <c>public abstract List&lt;Fact&gt;? CreateFacts(MAcctSchema as_);</c>
/// — Java <c>public abstract ArrayList&lt;Fact&gt; createFacts(MAcctSchema as)</c>. The parameter is named
/// <c>as_</c> because <c>as</c> is a C# keyword. The return is nullable because the Java implementations
/// return <c>null</c> to report an error.
/// </description></item>
/// </list>
/// <para><b>Virtual member subclasses override</b></para>
/// <list type="bullet">
/// <item><description>
/// <c>public virtual string? GetDocumentNo();</c>
/// — Java <c>public String getDocumentNo()</c>. <c>Doc_ProjectIssue</c> overrides it (Java line 89), so it is
/// the only non-abstract instance member a subclass overrides; all other Java getters are not overridden by
/// any <c>Doc_*</c> subclass and are emitted without <c>virtual</c>.
/// </description></item>
/// </list>
/// <para><b>Static member that subclasses hide (it is static, so not virtual/abstract)</b></para>
/// <list type="bullet">
/// <item><description>
/// <c>public static string GetDateAcctColumnName()</c>
/// — Java <c>public static String getDateAcctColumnName()</c>. Subclasses that provide their own
/// (Doc_Inventory, Doc_Movement, Doc_Production, Doc_BankStatement) must declare it
/// <c>public new static string GetDateAcctColumnName()</c>; otherwise the compiler reports CS0108.
/// </description></item>
/// </list>
/// <para><b>Protected members available to subclasses</b></para>
/// <list type="bullet">
/// <item><description><c>protected static CLogger s_log</c> — static log.</description></item>
/// <item><description><c>protected CLogger log</c> — per-document log (Java <c>getClass()</c> logger).</description></item>
/// <item><description><c>protected PO p_po</c> — the persistent document; never <see langword="null"/> after construction.</description></item>
/// <item><description><c>protected DocLine[]? p_lines</c> — document lines; <see langword="null"/> until <c>LoadDocumentDetails</c> fills them (Java <c>protected DocLine[] p_lines</c>).</description></item>
/// <item><description><c>protected string? p_Status</c> — posting status (STATUS_* constants).</description></item>
/// <item><description><c>protected string? p_Error</c> — posting error message.</description></item>
/// <item><description>
/// <c>protected string? P_Error</c>, <c>protected DocLine[]? PLines</c>, <c>protected CLogger Log</c> — aliases of
/// <c>p_Error</c>/<c>p_lines</c>/<c>log</c> for the parallel <c>Doc_*</c> ports that used the pascal-cased spelling;
/// they map onto the same storage, so both spellings are equivalent.
/// </description></item>
/// <item><description>
/// <c>internal string? LoadDocumentDetailsInternal()</c> — same-assembly bridge for Java's package-private
/// <c>docInvoice.loadDocumentDetails()</c> calls that one <c>Doc_*</c> class makes on a sibling document.
/// </description></item>
/// </list>
/// <para><b>Java → C# substitutions used by this port</b></para>
/// <list type="bullet">
/// <item><description><c>java.util.Properties</c> → <c>IDictionary&lt;string, object?&gt;</c>.</description></item>
/// <item><description><c>java.sql.Timestamp</c> → <c>DateTime?</c> for stored values; the getters that Java documents as throwing when absent (<c>getDateAcct</c>, <c>getDateDoc</c>) return non-nullable <c>DateTime</c> and throw <see cref="InvalidOperationException"/> instead of <c>IllegalStateException</c>.</description></item>
/// <item><description><c>java.math.BigDecimal</c> → <c>decimal?</c> (nullable where Java can return <c>null</c>; <c>Env.ZERO</c> is written as <c>0m</c>).</description></item>
/// <item><description><c>java.sql.ResultSet</c> → <see cref="DbDataReader"/>; <c>java.sql.PreparedStatement</c> → the <c>DB.PrepareStatement(sql, parameters, trxName)</c> / <c>SqlStatement</c> pair (parameters are bound when the statement is prepared).</description></item>
/// <item><description><c>Class&lt;?&gt;</c> → <see cref="Type"/>; <c>Class.forName</c> → <see cref="Type.GetType(string)"/>; <c>Method.invoke</c> → <c>MethodInfo.Invoke</c>.</description></item>
/// <item><description><c>java.util.UUID</c> → <see cref="Guid"/>; <c>Stream&lt;Integer&gt;</c> → <c>IEnumerable&lt;int&gt;</c>; <c>StringBuffer</c> → <see cref="System.Text.StringBuilder"/>.</description></item>
/// <item><description><c>DocumentEngine.STATUS_*</c> constants → <c>DocAction.STATUS_*</c> (the port keeps them on <c>DocAction</c>; the ported <c>DocumentEngine</c> has no status constants).</description></item>
/// <item><description><c>Set_ValueNoCheck</c> on another instance is not accessible in C#; <c>MFactAcct</c> values are written through the public <c>Set_ValueOfColumn</c> (same "no updateable check" semantics).</description></item>
/// </list>
/// <para><b>Known gaps (dependencies that are not ported on disk)</b></para>
/// <list type="bullet">
/// <item><description>
/// <c>org.compiere.model.ModelValidationEngine</c> is not ported: <c>Post</c>/<c>PostLogic</c> keep the
/// Java structure, but the <c>fireDocValidate</c> (TIMING_BEFORE_POST / TIMING_AFTER_POST) and
/// <c>fireFactsValidate</c> hooks are inert (they can never return a message) until it exists.
/// </description></item>
/// <item><description>
/// <c>PO.setDoc(Doc)</c> is not ported, so <c>Post</c> cannot attach this Doc to the PO; the Java call is
/// documented in place instead of being invoked.
/// </description></item>
/// <item><description>
/// <c>Fact.distribute()</c> is not ported (it needs MDistribution, which is absent); <c>PostLogic</c> omits
/// that call and documents it.
/// </description></item>
/// <item><description>
/// <c>MDocType.DOCBASETYPE_ManufacturingPlannedOrder</c> is absent from the ported generated model, so
/// <c>DOCTYPE_ManufacturingPlannedOrder</c> is the Java literal <c>"MPO"</c>.
/// </description></item>
/// <item><description>
/// <c>Fact</c>, <c>FactLine</c>, <c>DocLine</c> and <c>DocFactory</c> are ported in parallel into this same
/// folder/namespace; this file calls them by the PascalCase of their Java names.
/// </description></item>
/// <item><description>
/// <c>MFactAcct.UpdatedBy</c> has no getter in the port and <c>MFactAcct.Record_ID</c> is generated as text, so
/// those values are read/written through <c>PO.Get_Value*</c> / <c>Set_ValueOfColumn</c>.
/// </description></item>
/// </list>
/// </remarks>
public abstract partial class Doc
{
    /** AD_Table_ID's of documents */
    private static int[]? documentsTableID;

    /** Table Names of documents */
    private static string[]? documentsTableName;

    /**************************************************************************
     * Document Types
     * --------------
     * C_DocType.DocBaseType & AD_Reference_ID=183
     * C_Invoice:          ARI, ARC, ARF, API, APC
     * C_Payment:          ARP, APP
     * C_Order:            SOO, POO
     * M_Transaction:      MMI, MMM, MMS, MMR
     * C_BankStatement:    CMB
     * C_Cash:             CMC
     * C_Allocation:       CMA
     * GL_Journal:         GLJ
     * C_ProjectIssue      PJI
     * M_Requisition       POR
     * M_ProductionBatch   MPO
     **************************************************************************/

    /// <summary>AR Invoices - ARI.</summary>
    public const string DOCTYPE_ARInvoice = MDocType.DOCBASETYPE_ARInvoice;

    /// <summary>AR Credit Memo.</summary>
    public const string DOCTYPE_ARCredit = "ARC";

    /// <summary>AR Receipt.</summary>
    public const string DOCTYPE_ARReceipt = "ARR";

    /// <summary>AR ProForma.</summary>
    public const string DOCTYPE_ARProForma = "ARF";

    /// <summary>AP Invoices.</summary>
    public const string DOCTYPE_APInvoice = "API";

    /// <summary>AP Credit Memo.</summary>
    public const string DOCTYPE_APCredit = "APC";

    /// <summary>AP Payment.</summary>
    public const string DOCTYPE_APPayment = "APP";

    /// <summary>CashManagement Bank Statement.</summary>
    public const string DOCTYPE_BankStatement = "CMB";

    /// <summary>CashManagement Cash Journals.</summary>
    public const string DOCTYPE_CashJournal = "CMC";

    /// <summary>CashManagement Allocations.</summary>
    public const string DOCTYPE_Allocation = "CMA";

    /// <summary>Material Shipment.</summary>
    public const string DOCTYPE_MatShipment = "MMS";

    /// <summary>Material Receipt.</summary>
    public const string DOCTYPE_MatReceipt = "MMR";

    /// <summary>Material Inventory.</summary>
    public const string DOCTYPE_MatInventory = "MMI";

    /// <summary>Material Movement.</summary>
    public const string DOCTYPE_MatMovement = "MMM";

    /// <summary>Material Production.</summary>
    public const string DOCTYPE_MatProduction = "MMP";

    /// <summary>Match Invoice.</summary>
    public const string DOCTYPE_MatMatchInv = "MXI";

    /// <summary>Match PO.</summary>
    public const string DOCTYPE_MatMatchPO = "MXP";

    /// <summary>GL Journal.</summary>
    public const string DOCTYPE_GLJournal = "GLJ";

    /// <summary>Purchase Order.</summary>
    public const string DOCTYPE_POrder = "POO";

    /// <summary>Sales Order.</summary>
    public const string DOCTYPE_SOrder = "SOO";

    /// <summary>Project Issue.</summary>
    public const string DOCTYPE_ProjectIssue = "PJI";

    /// <summary>Purchase Requisition.</summary>
    public const string DOCTYPE_PurchaseRequisition = "POR";

    /// <summary>
    /// Planned Manufacturing Order.
    /// </summary>
    /// <remarks>
    /// Java takes this from <c>MDocType.DOCBASETYPE_ManufacturingPlannedOrder</c>; that constant is not present
    /// in the ported generated model (<c>X_C_DocType</c>), so the Java literal value is used here.
    /// </remarks>
    public const string DOCTYPE_ManufacturingPlannedOrder = "MPO";

    //  Posting Status - AD_Reference_ID=234     //

    /// <summary>Document Status - not posted.</summary>
    public const string STATUS_NotPosted = "N";

    /// <summary>Document Status - not balanced.</summary>
    public const string STATUS_NotBalanced = "b";

    /// <summary>Document Status - not convertible.</summary>
    public const string STATUS_NotConvertible = "c";

    /// <summary>Document Status - period closed.</summary>
    public const string STATUS_PeriodClosed = "p";

    /// <summary>Document Status - invalid account.</summary>
    public const string STATUS_InvalidAccount = "i";

    /// <summary>Document Status - post prepared.</summary>
    public const string STATUS_PostPrepared = "y";

    /// <summary>Document Status - posted.</summary>
    public const string STATUS_Posted = "Y";

    /// <summary>Document Status - error.</summary>
    public const string STATUS_Error = "E";

    /// <summary>
    /// Creates a posting document for a table name.
    /// </summary>
    /// <param name="ass">Accounting schemata.</param>
    /// <param name="tableName">Table name of the document.</param>
    /// <param name="Record_ID">Record ID to load.</param>
    /// <param name="trxName">Transaction name.</param>
    /// <returns>The document, or <see langword="null"/>.</returns>
    public static Doc? Get(MAcctSchema[] ass, string tableName, int Record_ID, string? trxName)
        => Get(ass, MTable.Get(Env.GetCtx(), tableName)?.GetTable_ID() ?? 0, Record_ID, trxName);

    /// <summary>
    /// Creates a posting document for an <c>AD_Table_ID</c>.
    /// </summary>
    /// <param name="ass">Accounting schemata.</param>
    /// <param name="AD_Table_ID">Table ID of the document.</param>
    /// <param name="Record_ID">Record ID to load.</param>
    /// <param name="trxName">Transaction name.</param>
    /// <returns>The document, or <see langword="null"/>.</returns>
    public static Doc? Get(MAcctSchema[] ass, int AD_Table_ID, int Record_ID, string? trxName)
        => new DocFactory()
            .WithAccountingSchemes(ass)
            .WithTableID(AD_Table_ID)
            .WithRecordID(Record_ID)
            .WithTrxName(trxName)
            .Get();

    /// <summary>
    /// Creates a posting document from an open data reader.
    /// </summary>
    /// <param name="ass">Accounting schemata.</param>
    /// <param name="tableName">Table name of the document.</param>
    /// <param name="rs">Reader positioned on the document row.</param>
    /// <param name="trxName">Transaction name.</param>
    /// <returns>The document, or <see langword="null"/>.</returns>
    public static Doc? Get(MAcctSchema[] ass, string tableName, DbDataReader rs, string? trxName)
        => Get(ass, MTable.Get(Env.GetCtx(), tableName)?.GetTable_ID() ?? 0, rs, trxName);

    /// <summary>
    /// Creates a posting document from an open data reader.
    /// </summary>
    /// <param name="ass">Accounting schemata.</param>
    /// <param name="AD_Table_ID">Table ID of the document.</param>
    /// <param name="rs">Reader positioned on the document row.</param>
    /// <param name="trxName">Transaction name.</param>
    /// <returns>The document, or <see langword="null"/>.</returns>
    public static Doc? Get(MAcctSchema[] ass, int AD_Table_ID, DbDataReader rs, string? trxName)
        => new DocFactory()
            .WithAccountingSchemes(ass)
            .WithTableID(AD_Table_ID)
            .WithResultSet(rs)
            .WithTrxName(trxName)
            .Get();

    /// <summary>
    /// Posts a document immediately.
    /// </summary>
    /// <param name="ass">Accounting schemata.</param>
    /// <param name="AD_Table_ID">Transaction table.</param>
    /// <param name="Record_ID">Record ID of this document.</param>
    /// <param name="force">Force posting.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns><see langword="null"/> if the document was posted, otherwise an error message.</returns>
    public static string? PostImmediate(MAcctSchema[] ass, int AD_Table_ID, int Record_ID, bool force, string? trxName)
    {
        var doc = Get(ass, AD_Table_ID, Record_ID, trxName);
        if (doc is not null)
            return doc.Post(force, true);    //  repost
        return "NoDoc";
    }

    private const string AND_PROCESSED_Y_AND_POSTED_N =
        " AND Processed='Y' AND Posted='N' ";

    /// <summary>
    /// Returns the record IDs of unposted documents of one table whose <c>ProcessedOn</c> matches.
    /// </summary>
    /// <param name="ctx">The properties containing the client ID.</param>
    /// <param name="tableName">The table name to search.</param>
    /// <param name="processedOn">The <c>ProcessedOn</c> value to search for.</param>
    /// <param name="trxName">The transaction name.</param>
    /// <returns>The IDs of the matching documents.</returns>
    public static IEnumerable<int> StreamUnpostedRecordIdsForTableOnDate(
        IDictionary<string, object?> ctx, string tableName, decimal? processedOn,
        string? trxName)
    {
        var where = "COALESCE(ProcessedOn, 0) = ?"
                    + AND_PROCESSED_Y_AND_POSTED_N;

        return new Query(ctx, tableName, where, trxName)
            .SetClient_ID()
            .SetOnlyActiveRecords(true)
            .SetParameters(processedOn)
            .GetIDsAsList();
    }

    /// <summary>
    /// Returns the distinct <c>ProcessedOn</c> values of unposted documents below a point in time.
    /// </summary>
    /// <param name="ctx">The properties containing the client ID.</param>
    /// <param name="tableNames">Document table names; other tables are ignored by the caller.</param>
    /// <param name="beforeTime">
    /// Maximum <c>ProcessedOn</c> value in milliseconds; <see langword="null"/> defaults to two seconds
    /// before the current time.
    /// </param>
    /// <param name="trxName">The transaction name.</param>
    /// <returns>
    /// The list of <c>ProcessedOn</c> times; when nothing is found a single <c>0</c> (<c>Env.ZERO</c>) entry.
    /// A <see langword="null"/> entry represents a <c>NULL</c> <c>ProcessedOn</c>.
    /// </returns>
    public static List<decimal?> GetListOfUnpostedProcessedOnDates(IDictionary<string, object?> ctx,
        string[] tableNames, decimal? beforeTime, string? trxName)
    {
        var max = beforeTime ?? TimeUtil.GetTwoSecondsPriorToCurrentTimeInMillis();
        var listProcessedOn = new List<decimal?>();
        for (var i = 0; i < tableNames.Length; i++)
        {
            var tableName = tableNames[i];
            //  check if table is not null
            if (tableName is null)
                continue;

            var sql = "SELECT DISTINCT ProcessedOn"
                      + " FROM " + tableName
                      + " WHERE AD_Client_ID=? AND ProcessedOn<?"
                      + AND_PROCESSED_Y_AND_POSTED_N
                      + "  AND IsActive='Y'";
            try
            {
                using var statement = DB.PrepareStatement(sql, [Env.GetAD_Client_ID(ctx), max], trxName);
                using var rs = statement.ExecuteReader();
                while (rs.Read())
                {
                    decimal? processedOn = rs.IsDBNull(0) ? null : rs.GetDecimal(0);
                    if (!listProcessedOn.Contains(processedOn))
                        listProcessedOn.Add(processedOn);
                }
            }
            catch (Exception e)
            {
                s_log.Log(LogLevel.Severe, sql, e);
            }
        }

        if (listProcessedOn.Count == 0)
            listProcessedOn.Add(0m);
        return listProcessedOn;
    }

    /// <summary>
    /// Saves the posted status and unlocks the document directly in the database.
    /// </summary>
    /// <param name="doc">The document for which the status will change.</param>
    /// <param name="postStatus">The posting status to set.</param>
    /// <param name="trxName">The transaction name to use.</param>
    public static void SavePostedStatus(Doc doc, string? postStatus, string? trxName)
    {
        ArgumentNullException.ThrowIfNull(doc);
        SetPostedStatusAndUnlock(doc.Get_TableName(), doc.Get_ID(), postStatus, trxName);
    }

    /// <summary>Static log.</summary>
    protected static CLogger s_log = CLogger.GetCLogger(typeof(Doc));

    /// <summary>Log per document. Assigned in the constructor from the runtime type.</summary>
    protected CLogger log;

    /// <summary>If the transaction must be managed locally (<c>false</c> if managed externally by the caller).</summary>
    private bool m_manageLocalTrx;

    /// <summary>
    /// Constructor.
    /// </summary>
    /// <param name="ass">Accounting schemata.</param>
    /// <param name="clazz">Document class (the <c>PO</c> subclass, e.g. <c>typeof(MInOut)</c>).</param>
    /// <param name="rs">Result set positioned on the document row.</param>
    /// <param name="defaultDocumentType">Default document type or <see langword="null"/>.</param>
    /// <param name="trxName">Transaction name.</param>
    protected Doc(MAcctSchema[] ass, Type clazz, DbDataReader rs, string? defaultDocumentType, string? trxName)
    {
        log = CLogger.GetCLogger(GetType());
        p_Status = STATUS_Error;
        accountingSchemes = ass;
        m_ctx = new Dictionary<string, object?>(accountingSchemes[0].GetCtx());
        m_ctx["#AD_Client_ID"] = accountingSchemes[0].GetAD_Client_ID().ToString(CultureInfo.InvariantCulture);
        var className = clazz.Name;

        m_trxName = trxName;
        if (m_trxName is null)
        {
            m_trxName = PostingTrxName(className);
            _ = Trx.Get(m_trxName, true);
            m_manageLocalTrx = true;
        }
        else
        {
            m_manageLocalTrx = false;
        }

        try
        {
            var constructor = clazz.GetConstructor(new[]
            {
                typeof(IDictionary<string, object?>), typeof(DbDataReader), typeof(string),
            }) ?? throw new InvalidOperationException("No constructor (Properties, ResultSet, String)");
            p_po = (PO)constructor.Invoke(new object?[] { m_ctx, rs, trxName })!;
        }
        catch (Exception e)
        {
            var msg = className + ": " + e.Message;
            log.Severe(msg);
            //  The transaction registered above belongs to this Doc; release it so a rejected document
            //  does not leave an entry behind.
            ReleaseLocalTrx();
            throw new ArgumentException(msg);
        }
        //  The PO posts on the transaction this Doc owns, so its lines and their cost detail stay on the
        //  same connection and roll back with it.
        p_po.Set_TrxName(m_trxName);
        GetDocStatus();

        //  Document Type
        SetDocumentType(defaultDocumentType);
        //  Amounts
        m_Amounts[0] = 0m;
        m_Amounts[1] = 0m;
        m_Amounts[2] = 0m;
        m_Amounts[3] = 0m;
    }

    /// <summary>Accounting Schema Array.</summary>
    private readonly MAcctSchema[] accountingSchemes;

    /// <summary>Properties.</summary>
    private readonly IDictionary<string, object?> m_ctx;

    /// <summary>Transaction Name.</summary>
    private string? m_trxName;

    /// <summary>The Document.</summary>
    protected PO p_po = null!;

    /// <summary>Document Type.</summary>
    private string? m_DocumentType;

    /// <summary>Document Status.</summary>
    private string? m_DocStatus;

    /// <summary>Document No.</summary>
    private string? m_DocumentNo;

    /// <summary>Description.</summary>
    private string? m_Description;

    /// <summary>GL Category.</summary>
    private int m_GL_Category_ID;

    /// <summary>GL Period.</summary>
    private MPeriod? m_period;

    /// <summary>Period ID.</summary>
    private int m_C_Period_ID;

    /// <summary>Location From.</summary>
    private int m_C_LocFrom_ID;

    /// <summary>Location To.</summary>
    private int m_C_LocTo_ID;

    /// <summary>Accounting Date.</summary>
    private DateTime? m_DateAcct;

    /// <summary>Document Date.</summary>
    private DateTime? m_DateDoc;

    /// <summary>Tax Included.</summary>
    private bool m_TaxIncluded;

    /// <summary>
    /// Is (Source) Multi-Currency Document - i.e. the document has different currencies
    /// (if true, the document will not be source balanced).
    /// </summary>
    private bool m_MultiCurrency;

    /// <summary>BP Sales Region.</summary>
    private int m_BP_C_SalesRegion_ID = -1;

    /// <summary>B Partner.</summary>
    private int m_C_BPartner_ID = -1;

    /// <summary>Bank Account.</summary>
    private int m_C_BankAccount_ID = -1;

    /// <summary>Cash Book.</summary>
    private int m_C_CashBook_ID = -1;

    /// <summary>Currency.</summary>
    private int m_C_Currency_ID = -1;

    /// <summary>Contained Doc Lines.</summary>
    protected DocLine[]? p_lines;

    /// <summary>Facts.</summary>
    private List<Fact>? m_fact;

    /// <summary>No Currency in Document Indicator (-1).</summary>
    public const int NO_CURRENCY = -2;

    /// <summary>Actual Document Status.</summary>
    protected string? p_Status;

    /// <summary>The posting status.</summary>
    public string? GetPostStatus() => p_Status;

    /// <summary>Error Message.</summary>
    protected string? p_Error;

    /// <summary>
    /// Get Context.
    /// </summary>
    /// <returns>context.</returns>
    public IDictionary<string, object?> GetCtx() => m_ctx;

    /// <summary>
    /// Get Table Name.
    /// </summary>
    /// <returns>table name.</returns>
    public string? Get_TableName() => p_po.Get_TableName();

    /// <summary>
    /// Get Table ID.
    /// </summary>
    /// <returns>table id.</returns>
    public int Get_Table_ID() => p_po.Get_Table_ID();

    /// <summary>
    /// Get Record_ID.
    /// </summary>
    /// <returns>record id.</returns>
    public int Get_ID() => p_po.GetID();

    /// <summary>
    /// Get Persistent Object.
    /// </summary>
    /// <returns>po.</returns>
    public PO GetPO() => p_po;

    /// <summary>
    /// Get Trx Name.
    /// </summary>
    /// <returns>Transaction Name.</returns>
    public string? GetTrxName() => m_trxName;

    /// <summary>
    /// Java's <c>Doc.getTrxName</c> under the PO spelling, for callers that use the <c>get_Xxx</c> convention.
    /// </summary>
    /// <returns>Transaction Name.</returns>
    public string? Get_TrxName() => GetTrxName();

    /// <summary>
    /// Post the document immediately.
    /// </summary>
    /// <param name="force">Force posting.</param>
    /// <returns><see langword="null"/> if posted, otherwise the error message.</returns>
    public string? PostImmediate(bool force) => Post(force, true);   //  repost

    /// <summary>
    /// Load Document Type and GL Info; sets the document type and the GL category.
    /// </summary>
    /// <returns>document type (i.e. <c>C_DocType.DocBaseType</c>).</returns>
    public string? GetDocumentType()
    {
        if (m_DocumentType is null)
            SetDocumentType(null);
        return m_DocumentType;
    }

    /// <summary>
    /// Load Document Type and GL Info; sets the document type and the GL category.
    /// </summary>
    /// <param name="documentType">Document type.</param>
    public void SetDocumentType(string? documentType)
    {
        if (documentType is not null)
            m_DocumentType = documentType;
        //  No Document Type defined
        if (m_DocumentType is null && GetC_DocType_ID() != 0)
        {
            const string sql = "SELECT DocBaseType, GL_Category_ID FROM C_DocType WHERE C_DocType_ID=?";
            try
            {
                using var statement = DB.PrepareStatement(sql, [GetC_DocType_ID()]);
                using var rsDT = statement.ExecuteReader();
                if (rsDT.Read())
                {
                    m_DocumentType = rsDT.GetString(0);
                    m_GL_Category_ID = rsDT.IsDBNull(1)
                        ? 0
                        : Convert.ToInt32(rsDT.GetValue(1), CultureInfo.InvariantCulture);
                }
            }
            catch (Exception e)
            {
                log.Log(LogLevel.Severe, sql, e);
            }
        }
        if (m_DocumentType is null)
        {
            log.Log(LogLevel.Severe, "No DocBaseType for C_DocType_ID="
                                     + GetC_DocType_ID() + ", DocumentNo=" + GetDocumentNo());
        }

        //  We have a document Type, but no GL info - search for DocType
        if (m_GL_Category_ID == 0)
        {
            const string sql = "SELECT GL_Category_ID FROM C_DocType "
                               + "WHERE AD_Client_ID=? AND DocBaseType=?";
            try
            {
                using var statement = DB.PrepareStatement(sql, [GetAD_Client_ID(), m_DocumentType]);
                using var rsDT = statement.ExecuteReader();
                if (rsDT.Read())
                    m_GL_Category_ID = rsDT.IsDBNull(0)
                        ? 0
                        : Convert.ToInt32(rsDT.GetValue(0), CultureInfo.InvariantCulture);
            }
            catch (Exception e)
            {
                log.Log(LogLevel.Severe, sql, e);
            }
        }

        //  Still no GL_Category - get Default GL Category
        if (m_GL_Category_ID == 0)
        {
            const string sql = "SELECT GL_Category_ID FROM GL_Category "
                               + "WHERE AD_Client_ID=? "
                               + "ORDER BY IsDefault DESC";
            try
            {
                using var statement = DB.PrepareStatement(sql, [GetAD_Client_ID()]);
                using var rsDT = statement.ExecuteReader();
                if (rsDT.Read())
                    m_GL_Category_ID = rsDT.IsDBNull(0)
                        ? 0
                        : Convert.ToInt32(rsDT.GetValue(0), CultureInfo.InvariantCulture);
            }
            catch (Exception e)
            {
                log.Log(LogLevel.Severe, sql, e);
            }
        }
        //
        if (m_GL_Category_ID == 0)
            log.Log(LogLevel.Severe, "No default GL_Category - " + ToString());

        if (m_DocumentType is null)
            throw new InvalidOperationException("Document Type not found");
    }

    /// <summary>
    /// Is the Source Document Balanced.
    /// </summary>
    /// <returns>true if (source) balanced.</returns>
    public bool IsBalanced()
    {
        //  Multi-Currency documents are source balanced by definition
        if (IsMultiCurrency())
            return true;
        //
        var retValue = GetBalance() == 0m;
        if (retValue)
            log.Fine("Yes " + ToString());
        else
            log.Warning("NO - " + ToString());
        return retValue;
    }

    /// <summary>
    /// Is Document convertible to currency and Conversion Type.
    /// </summary>
    /// <param name="acctSchema">Accounting schema.</param>
    /// <returns>true, if convertible to accounting currency.</returns>
    public bool IsConvertible(MAcctSchema acctSchema)
    {
        //  No Currency in document
        if (GetC_Currency_ID() == NO_CURRENCY)
        {
            log.Fine("(none) - " + ToString());
            return true;
        }
        //  Journal from a different acct schema
        if (this is Doc_GLJournal)
        {
            var gljAs = p_po.Get_ValueAsInt(p_po.GetColumnIndex("C_AcctSchema_ID"));
            if (acctSchema.C_AcctSchema_ID != gljAs)
                return true;
        }
        //  Get All Currencies
        var set = new HashSet<int>();
        set.Add(GetC_Currency_ID());
        for (var i = 0; p_lines is not null && i < p_lines.Length; i++)
        {
            var currencyId = p_lines[i].GetC_Currency_ID();
            if (currencyId != NO_CURRENCY)
                set.Add(currencyId);
        }

        //  just one and the same
        if (set.Count == 1 && acctSchema.C_Currency_ID == GetC_Currency_ID())
        {
            log.Fine("(same) Cur=" + GetC_Currency_ID() + " - " + ToString());
            return true;
        }

        var convertible = true;
        foreach (var currencyId in set)
        {
            if (!convertible)
                break;
            if (currencyId != acctSchema.C_Currency_ID)
            {
                var amt = MConversionRate.GetRate(currencyId, acctSchema.C_Currency_ID,
                    GetDateAcct(), GetC_ConversionType_ID(), GetAD_Client_ID(), GetAD_Org_ID());
                if (amt is null)
                {
                    convertible = false;
                    log.Warning("NOT from C_Currency_ID=" + currencyId
                                + " to " + acctSchema.C_Currency_ID
                                + " - " + ToString());
                }
                else
                {
                    log.Fine("From C_Currency_ID=" + currencyId);
                }
            }
        }

        log.Fine("Convertible=" + convertible + ", AcctSchema C_Currency_ID=" + acctSchema.C_Currency_ID
                 + " - " + ToString());
        return convertible;
    }

    /// <summary>
    /// Calculate Period from DateAcct.
    /// <c>m_C_Period_ID</c> is set to -1 if not open, to 0 if not found.
    /// </summary>
    public void SetPeriod()
    {
        if (m_period is not null)
            return;

        //  Period defined in GL Journal (e.g. adjustment period)
        var index = p_po.GetColumnIndex("C_Period_ID");
        if (index != -1)
        {
            var ii = p_po.Get_Value(index);
            if (ii is not null)
                m_period = MPeriod.Get(GetCtx(), Convert.ToInt32(ii, CultureInfo.InvariantCulture));
        }
        if (m_period is null)
            m_period = MPeriod.Get(GetCtx(), GetDateAcct(), GetAD_Org_ID(), null);
        //  Is Period Open?
        if (m_period is not null
            && m_period.IsOpen(GetDocumentType(), GetDateAcct()))
            m_C_Period_ID = m_period.C_Period_ID;
        else
            m_C_Period_ID = -1;
        //
        log.Fine(GetDateAcct() + " - " + GetDocumentType() + " => " + m_C_Period_ID);
    }

    /// <summary>
    /// Get C_Period_ID.
    /// </summary>
    /// <returns>period.</returns>
    public int GetC_Period_ID()
    {
        if (m_period is null)
            SetPeriod();
        return m_C_Period_ID;
    }

    /// <summary>
    /// Is Period Open.
    /// </summary>
    /// <returns>true if period is open.</returns>
    public bool IsPeriodOpen()
    {
        SetPeriod();
        var open = m_C_Period_ID > 0;
        if (open)
            log.Fine("Yes - " + ToString());
        else
            log.Warning("NO - " + ToString());
        return open;
    }

    /*************************************************************************/

    /// <summary>Amount Type - Invoice - Gross.</summary>
    public const int AMTTYPE_Gross = 0;

    /// <summary>Amount Type - Invoice - Net.</summary>
    public const int AMTTYPE_Net = 1;

    /// <summary>Amount Type - Invoice - Charge.</summary>
    public const int AMTTYPE_Charge = 2;

    /// <summary>Source Amounts (may not all be used).</summary>
    private readonly decimal?[] m_Amounts = new decimal?[4];

    /// <summary>Quantity.</summary>
    private decimal? m_qty;

    /// <summary>
    /// Get the Amount (loaded in <c>LoadDocumentDetails</c>).
    /// </summary>
    /// <param name="AmtType">see AMTTYPE_*.</param>
    /// <returns>Amount, or <see langword="null"/> when the amount type is out of range.</returns>
    public decimal? GetAmount(int AmtType)
    {
        if (AmtType < 0 || AmtType >= m_Amounts.Length)
            return null;
        return m_Amounts[AmtType];
    }

    /// <summary>
    /// Set the Amount.
    /// </summary>
    /// <param name="AmtType">see AMTTYPE_*.</param>
    /// <param name="amt">Amount.</param>
    public void SetAmount(int AmtType, decimal? amt)
    {
        if (AmtType < 0 || AmtType >= m_Amounts.Length)
            return;
        m_Amounts[AmtType] = amt ?? 0m;
    }

    /// <summary>
    /// Get Amount with index 0.
    /// </summary>
    /// <returns>Amount (primary document amount).</returns>
    public decimal GetAmount() => m_Amounts[0] ?? 0m;

    /// <summary>
    /// Set Quantity.
    /// </summary>
    /// <param name="qty">Quantity.</param>
    public void SetQty(decimal? qty) => m_qty = qty;

    /// <summary>
    /// Get Quantity.
    /// </summary>
    /// <returns>Quantity.</returns>
    public decimal? GetQty()
    {
        if (m_qty is null)
        {
            var index = p_po.GetColumnIndex("Qty");
            if (index != -1)
                m_qty = p_po.Get_ValueAsDecimal(index);
            else
                m_qty = 0m;
        }
        return m_qty;
    }

    /*************************************************************************/
    //  Compatibility aliases.
    //  The canonical spelling of these members is Java's (p_Error, p_lines, log) and matches the rest of
    //  the port (PO keeps p_ctx/m_trxName).  A few parallel Doc_* ports were written against the
    //  pascal-cased spelling, so these aliases map onto the same storage and keep both spellings linking.
    /*************************************************************************/

    /// <summary>Alias of <see cref="p_Error"/>.</summary>
    protected string? P_Error
    {
        get => p_Error;
        set => p_Error = value;
    }

    /// <summary>Alias of <see cref="p_lines"/>.</summary>
    protected DocLine[]? PLines
    {
        get => p_lines;
        set => p_lines = value;
    }

    /// <summary>Alias of <see cref="log"/>.</summary>
    protected CLogger Log => log;
}

/// <summary>
/// Posting Document Root â€” posting engine, account resolution, reversal and accessors.
/// Second half of the port of <c>org.compiere.acct.Doc</c> (Java lines 1,379-2,805).
/// </summary>
/// <remarks>
/// See <c>Doc.cs</c> for the abstract/virtual contract that the <c>Doc_*</c> subclasses override and for the
/// Java â†’ C# substitutions. This file keeps Java's member order after <c>getQty()</c>.
/// </remarks>
public abstract partial class Doc
{
    /*************************************************************************/

    /// <summary>Account Type - Invoice - Charge.</summary>
    public const int ACCTTYPE_Charge = 0;

    /// <summary>Account Type - Invoice - AR.</summary>
    public const int ACCTTYPE_C_Receivable = 1;

    /// <summary>Account Type - Invoice - AP.</summary>
    public const int ACCTTYPE_V_Liability = 2;

    /// <summary>Account Type - Invoice - AP Service.</summary>
    public const int ACCTTYPE_V_Liability_Services = 3;

    /// <summary>Account Type - Invoice - AR Service.</summary>
    public const int ACCTTYPE_C_Receivable_Services = 4;

    /// <summary>Account Type - Payment - Unallocated.</summary>
    public const int ACCTTYPE_UnallocatedCash = 10;

    /// <summary>Account Type - Payment - Transfer.</summary>
    public const int ACCTTYPE_BankInTransit = 11;

    /// <summary>Account Type - Payment - Selection.</summary>
    public const int ACCTTYPE_PaymentSelect = 12;

    /// <summary>Account Type - Payment - Prepayment.</summary>
    public const int ACCTTYPE_C_Prepayment = 13;

    /// <summary>Account Type - Payment - Prepayment.</summary>
    public const int ACCTTYPE_V_Prepayment = 14;

    /// <summary>Account Type - payment - Unidentified.</summary>
    public const int ACCTTYPE_BankUnidentified = 15;

    /// <summary>Account Type - Cash - Asset.</summary>
    public const int ACCTTYPE_CashAsset = 20;

    /// <summary>Account Type - Cash - Transfer.</summary>
    public const int ACCTTYPE_CashTransfer = 21;

    /// <summary>Account Type - Cash - Expense.</summary>
    public const int ACCTTYPE_CashExpense = 22;

    /// <summary>Account Type - Cash - Receipt.</summary>
    public const int ACCTTYPE_CashReceipt = 23;

    /// <summary>Account Type - Cash - Difference.</summary>
    public const int ACCTTYPE_CashDifference = 24;

    /// <summary>Account Type - Allocation - Discount Expense (AR).</summary>
    public const int ACCTTYPE_DiscountExp = 30;

    /// <summary>Account Type - Allocation - Discount Revenue (AP).</summary>
    public const int ACCTTYPE_DiscountRev = 31;

    /// <summary>Account Type - Allocation - Write Off.</summary>
    public const int ACCTTYPE_WriteOff = 32;

    /// <summary>Account Type - Bank Statement - Asset.</summary>
    public const int ACCTTYPE_BankAsset = 40;

    /// <summary>Account Type - Bank Statement - Interest Revenue.</summary>
    public const int ACCTTYPE_InterestRev = 41;

    /// <summary>Account Type - Bank Statement - Interest Exp.</summary>
    public const int ACCTTYPE_InterestExp = 42;

    /// <summary>Inventory Accounts - Differences.</summary>
    public const int ACCTTYPE_InvDifferences = 50;

    /// <summary>Inventory Accounts - NIR.</summary>
    public const int ACCTTYPE_NotInvoicedReceipts = 51;

    /// <summary>Project Accounts - Assets.</summary>
    public const int ACCTTYPE_ProjectAsset = 61;

    /// <summary>Project Accounts - WIP.</summary>
    public const int ACCTTYPE_ProjectWIP = 62;

    /// <summary>GL Accounts - PPV Offset.</summary>
    public const int ACCTTYPE_PPVOffset = 101;

    /// <summary>GL Accounts - Commitment Offset.</summary>
    public const int ACCTTYPE_CommitmentOffset = 111;

    /// <summary>GL Accounts - Commitment Offset Sales.</summary>
    public const int ACCTTYPE_CommitmentOffsetSales = 112;

    /// <summary>
    /// Get the Valid Combination id for Accounting Schema.
    /// </summary>
    /// <param name="acctType">see ACCTTYPE_*.</param>
    /// <param name="acctSchema">accounting schema.</param>
    /// <returns>C_ValidCombination_ID, or 0 when no account is defined.</returns>
    public int GetValidCombinationId(int acctType, MAcctSchema acctSchema)
    {
        var para_1 = 0;     //  first parameter (second is always AcctSchema)
        string? sql = null;

        //  Account Type - Invoice
        if (acctType == ACCTTYPE_Charge)    //  see getChargeAccount in DocLine
        {
            var cmp = (GetAmount(AMTTYPE_Charge) ?? 0m).CompareTo(0m);
            if (cmp == 0)
                return 0;
            else if (cmp < 0)
                sql = "SELECT CH_Expense_Acct FROM C_Charge_Acct WHERE C_Charge_ID=? AND C_AcctSchema_ID=?";
            else
                sql = "SELECT CH_Revenue_Acct FROM C_Charge_Acct WHERE C_Charge_ID=? AND C_AcctSchema_ID=?";
            para_1 = GetC_Charge_ID();
        }
        else if (acctType == ACCTTYPE_V_Liability)
        {
            sql = "SELECT V_Liability_Acct FROM C_BP_Vendor_Acct WHERE C_BPartner_ID=? AND C_AcctSchema_ID=?";
            para_1 = GetC_BPartner_ID();
        }
        else if (acctType == ACCTTYPE_V_Liability_Services)
        {
            sql = "SELECT V_Liability_Services_Acct FROM C_BP_Vendor_Acct WHERE C_BPartner_ID=? AND C_AcctSchema_ID=?";
            para_1 = GetC_BPartner_ID();
        }
        else if (acctType == ACCTTYPE_C_Receivable)
        {
            sql = "SELECT C_Receivable_Acct FROM C_BP_Customer_Acct WHERE C_BPartner_ID=? AND C_AcctSchema_ID=?";
            para_1 = GetC_BPartner_ID();
        }
        else if (acctType == ACCTTYPE_C_Receivable_Services)
        {
            sql = "SELECT C_Receivable_Services_Acct FROM C_BP_Customer_Acct WHERE C_BPartner_ID=? AND C_AcctSchema_ID=?";
            para_1 = GetC_BPartner_ID();
        }
        else if (acctType == ACCTTYPE_V_Prepayment)
        {
            sql = "SELECT V_Prepayment_Acct FROM C_BP_Vendor_Acct WHERE C_BPartner_ID=? AND C_AcctSchema_ID=?";
            para_1 = GetC_BPartner_ID();
        }
        else if (acctType == ACCTTYPE_C_Prepayment)
        {
            sql = "SELECT C_Prepayment_Acct FROM C_BP_Customer_Acct WHERE C_BPartner_ID=? AND C_AcctSchema_ID=?";
            para_1 = GetC_BPartner_ID();
        }

        //  Account Type - Payment
        else if (acctType == ACCTTYPE_UnallocatedCash)
        {
            sql = "SELECT B_UnallocatedCash_Acct FROM C_BankAccount_Acct WHERE C_BankAccount_ID=? AND C_AcctSchema_ID=?";
            para_1 = GetC_BankAccount_ID();
        }
        else if (acctType == ACCTTYPE_BankInTransit)
        {
            sql = "SELECT B_InTransit_Acct FROM C_BankAccount_Acct WHERE C_BankAccount_ID=? AND C_AcctSchema_ID=?";
            para_1 = GetC_BankAccount_ID();
        }
        else if (acctType == ACCTTYPE_BankUnidentified)
        {
            sql = "SELECT B_Unidentified_Acct FROM C_BankAccount_Acct WHERE C_BankAccount_ID=? AND C_AcctSchema_ID=?";
            para_1 = GetC_BankAccount_ID();
        }
        else if (acctType == ACCTTYPE_PaymentSelect)
        {
            sql = "SELECT B_PaymentSelect_Acct FROM C_BankAccount_Acct WHERE C_BankAccount_ID=? AND C_AcctSchema_ID=?";
            para_1 = GetC_BankAccount_ID();
        }

        //  Account Type - Allocation
        else if (acctType == ACCTTYPE_DiscountExp)
        {
            sql = "SELECT a.PayDiscount_Exp_Acct FROM C_BP_Group_Acct a, C_BPartner bp "
                  + "WHERE a.C_BP_Group_ID=bp.C_BP_Group_ID AND bp.C_BPartner_ID=? AND a.C_AcctSchema_ID=?";
            para_1 = GetC_BPartner_ID();
        }
        else if (acctType == ACCTTYPE_DiscountRev)
        {
            sql = "SELECT PayDiscount_Rev_Acct FROM C_BP_Group_Acct a, C_BPartner bp "
                  + "WHERE a.C_BP_Group_ID=bp.C_BP_Group_ID AND bp.C_BPartner_ID=? AND a.C_AcctSchema_ID=?";
            para_1 = GetC_BPartner_ID();
        }
        else if (acctType == ACCTTYPE_WriteOff)
        {
            sql = "SELECT WriteOff_Acct FROM C_BP_Group_Acct a, C_BPartner bp "
                  + "WHERE a.C_BP_Group_ID=bp.C_BP_Group_ID AND bp.C_BPartner_ID=? AND a.C_AcctSchema_ID=?";
            para_1 = GetC_BPartner_ID();
        }

        //  Account Type - Bank Statement
        else if (acctType == ACCTTYPE_BankAsset)
        {
            sql = "SELECT B_Asset_Acct FROM C_BankAccount_Acct WHERE C_BankAccount_ID=? AND C_AcctSchema_ID=?";
            para_1 = GetC_BankAccount_ID();
        }
        else if (acctType == ACCTTYPE_InterestRev)
        {
            sql = "SELECT B_InterestRev_Acct FROM C_BankAccount_Acct WHERE C_BankAccount_ID=? AND C_AcctSchema_ID=?";
            para_1 = GetC_BankAccount_ID();
        }
        else if (acctType == ACCTTYPE_InterestExp)
        {
            sql = "SELECT B_InterestExp_Acct FROM C_BankAccount_Acct WHERE C_BankAccount_ID=? AND C_AcctSchema_ID=?";
            para_1 = GetC_BankAccount_ID();
        }

        //  Account Type - Cash
        else if (acctType == ACCTTYPE_CashAsset)
        {
            sql = "SELECT CB_Asset_Acct FROM C_CashBook_Acct WHERE C_CashBook_ID=? AND C_AcctSchema_ID=?";
            para_1 = GetC_CashBook_ID();
        }
        else if (acctType == ACCTTYPE_CashTransfer)
        {
            sql = "SELECT CB_CashTransfer_Acct FROM C_CashBook_Acct WHERE C_CashBook_ID=? AND C_AcctSchema_ID=?";
            para_1 = GetC_CashBook_ID();
        }
        else if (acctType == ACCTTYPE_CashExpense)
        {
            sql = "SELECT CB_Expense_Acct FROM C_CashBook_Acct WHERE C_CashBook_ID=? AND C_AcctSchema_ID=?";
            para_1 = GetC_CashBook_ID();
        }
        else if (acctType == ACCTTYPE_CashReceipt)
        {
            sql = "SELECT CB_Receipt_Acct FROM C_CashBook_Acct WHERE C_CashBook_ID=? AND C_AcctSchema_ID=?";
            para_1 = GetC_CashBook_ID();
        }
        else if (acctType == ACCTTYPE_CashDifference)
        {
            sql = "SELECT CB_Differences_Acct FROM C_CashBook_Acct WHERE C_CashBook_ID=? AND C_AcctSchema_ID=?";
            para_1 = GetC_CashBook_ID();
        }

        //  Inventory Accounts
        else if (acctType == ACCTTYPE_InvDifferences)
        {
            sql = "SELECT W_Differences_Acct FROM M_Warehouse_Acct WHERE M_Warehouse_ID=? AND C_AcctSchema_ID=?";
            //  "SELECT W_Inventory_Acct, W_Revaluation_Acct, W_InvActualAdjust_Acct FROM M_Warehouse_Acct WHERE M_Warehouse_ID=? AND C_AcctSchema_ID=?";
            para_1 = GetM_Warehouse_ID();
        }
        else if (acctType == ACCTTYPE_NotInvoicedReceipts)
        {
            sql = "SELECT NotInvoicedReceipts_Acct FROM C_BP_Group_Acct a, C_BPartner bp "
                  + "WHERE a.C_BP_Group_ID=bp.C_BP_Group_ID AND bp.C_BPartner_ID=? AND a.C_AcctSchema_ID=?";
            para_1 = GetC_BPartner_ID();
        }

        //  Project Accounts
        else if (acctType == ACCTTYPE_ProjectAsset)
        {
            sql = "SELECT PJ_Asset_Acct FROM C_Project_Acct WHERE C_Project_ID=? AND C_AcctSchema_ID=?";
            para_1 = GetC_Project_ID();
        }
        else if (acctType == ACCTTYPE_ProjectWIP)
        {
            sql = "SELECT PJ_WIP_Acct FROM C_Project_Acct WHERE C_Project_ID=? AND C_AcctSchema_ID=?";
            para_1 = GetC_Project_ID();
        }

        //  GL Accounts
        else if (acctType == ACCTTYPE_PPVOffset)
        {
            sql = "SELECT PPVOffset_Acct FROM C_AcctSchema_GL WHERE C_AcctSchema_ID=?";
            para_1 = -1;
        }
        else if (acctType == ACCTTYPE_CommitmentOffset)
        {
            sql = "SELECT CommitmentOffset_Acct FROM C_AcctSchema_GL WHERE C_AcctSchema_ID=?";
            para_1 = -1;
        }
        else if (acctType == ACCTTYPE_CommitmentOffsetSales)
        {
            sql = "SELECT CommitmentOffsetSales_Acct FROM C_AcctSchema_GL WHERE C_AcctSchema_ID=?";
            para_1 = -1;
        }

        else
        {
            log.Severe("Not found AcctType=" + acctType);
            return 0;
        }
        //  Do we have sql & Parameter
        if (sql is null || para_1 == 0)
        {
            log.Severe("No Parameter for AcctType=" + acctType + " - SQL=" + sql);
            return 0;
        }

        //  Get Acct
        var Account_ID = 0;
        try
        {
            using var statement = para_1 == -1   //  GL Accounts
                ? DB.PrepareStatement(sql, [acctSchema.C_AcctSchema_ID])
                : DB.PrepareStatement(sql, [para_1, acctSchema.C_AcctSchema_ID]);
            using var rs = statement.ExecuteReader();
            if (rs.Read())
                Account_ID = rs.IsDBNull(0)
                    ? 0
                    : Convert.ToInt32(rs.GetValue(0), CultureInfo.InvariantCulture);
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, "AcctType=" + acctType + " - SQL=" + sql, e);
            return 0;
        }
        //  No account
        if (Account_ID == 0)
        {
            log.Severe("NO account Type=" + acctType + ", Record=" + p_po.GetID());
            return 0;
        }
        return Account_ID;
    }

    /// <summary>
    /// Get the account for Accounting Schema.
    /// </summary>
    /// <param name="acctType">see ACCTTYPE_*.</param>
    /// <param name="acctSchema">accounting schema.</param>
    /// <returns>Account, or <see langword="null"/> when no valid combination exists.</returns>
    public MAccount? GetAccount(int acctType, MAcctSchema acctSchema)
    {
        var validCombinationId = GetValidCombinationId(acctType, acctSchema);
        if (validCombinationId == 0)
            return null;
        //  Return Account
        return MAccount.GetValidCombination(acctSchema.GetCtx(), validCombinationId, GetTrxName());
    }

    /**************************************************************************
     * Save to Disk - set posted flag.
     * @param trxName transaction name
     * @return true if saved
     **************************************************************************/
    private bool Save(string? trxName)
    {
        var postStatus = p_Status;
        log.Fine(ToString() + "->" + postStatus);

        var no = SetPostedStatusAndUnlock(Get_TableName(), p_po.GetID(), postStatus, trxName);
        return no == 1;
    }

    private static int SetPostedStatusAndUnlock(string? tableName, int record_id,
        string? postStatus, string? trxName)
    {
        var sql = new StringBuilder("UPDATE ");
        sql.Append(tableName).Append(" SET Posted='").Append(postStatus)
            .Append("',Processing='N' ")
            .Append("WHERE ")
            .Append(tableName).Append("_ID=").Append(record_id);
        return DB.ExecuteUpdate(sql.ToString(), null, trxName);
    }

    /// <summary>
    /// Get DocLine with ID.
    /// </summary>
    /// <param name="Record_ID">Record ID.</param>
    /// <returns>DocLine, or <see langword="null"/>.</returns>
    public DocLine? GetDocLine(int Record_ID)
    {
        if (p_lines is null || p_lines.Length == 0 || Record_ID == 0)
            return null;

        for (var i = 0; i < p_lines.Length; i++)
        {
            if (p_lines[i].Get_ID() == Record_ID)
                return p_lines[i];
        }
        return null;
    }

    /// <summary>
    /// String Representation.
    /// </summary>
    /// <returns>String.</returns>
    public override string ToString() => p_po.ToString();

    /// <summary>
    /// Get AD_Client_ID.
    /// </summary>
    /// <returns>client.</returns>
    public int GetAD_Client_ID() => p_po.GetAD_Client_ID();

    /// <summary>
    /// Get AD_Org_ID.
    /// </summary>
    /// <returns>org.</returns>
    public int GetAD_Org_ID() => p_po.GetAD_Org_ID();

    /// <summary>
    /// Get Document No.
    /// </summary>
    /// <returns>document No.</returns>
    public virtual string? GetDocumentNo()
    {
        if (m_DocumentNo is not null)
            return m_DocumentNo;
        var index = p_po.GetColumnIndex("DocumentNo");
        if (index == -1)
            index = p_po.GetColumnIndex("Name");
        if (index == -1)
            throw new NotSupportedException("No DocumentNo");
        m_DocumentNo = p_po.Get_ValueAsString(index);
        return m_DocumentNo;
    }

    /// <summary>
    /// Get Description.
    /// </summary>
    /// <returns>Description.</returns>
    public string? GetDescription()
    {
        if (m_Description is null)
        {
            var index = p_po.GetColumnIndex("Description");
            if (index != -1)
                m_Description = p_po.Get_ValueAsString(index);
            else
                m_Description = "";
        }
        return m_Description;
    }

    /// <summary>
    /// Get C_Currency_ID.
    /// </summary>
    /// <returns>currency.</returns>
    public int GetC_Currency_ID()
    {
        if (m_C_Currency_ID == -1)
        {
            var index = p_po.GetColumnIndex("C_Currency_ID");
            if (index != -1)
            {
                var ii = p_po.Get_Value(index);
                if (ii is not null)
                    m_C_Currency_ID = Convert.ToInt32(ii, CultureInfo.InvariantCulture);
            }
            if (m_C_Currency_ID == -1)
                m_C_Currency_ID = NO_CURRENCY;
        }
        return m_C_Currency_ID;
    }

    /// <summary>
    /// Set C_Currency_ID.
    /// </summary>
    /// <param name="C_Currency_ID">id.</param>
    public void SetC_Currency_ID(int C_Currency_ID) => m_C_Currency_ID = C_Currency_ID;

    /// <summary>
    /// Is Multi Currency.
    /// </summary>
    /// <returns>mc.</returns>
    public bool IsMultiCurrency() => m_MultiCurrency;

    /// <summary>
    /// Set Multi Currency.
    /// </summary>
    /// <param name="mc">multi currency.</param>
    public void SetIsMultiCurrency(bool mc) => m_MultiCurrency = mc;

    /// <summary>
    /// Is Tax Included.
    /// </summary>
    /// <returns>tax incl.</returns>
    public bool IsTaxIncluded() => m_TaxIncluded;

    /// <summary>
    /// Set Tax Included.
    /// </summary>
    /// <param name="ti">Tax Included.</param>
    public void SetIsTaxIncluded(bool ti) => m_TaxIncluded = ti;

    /// <summary>
    /// Get C_ConversionType_ID.
    /// </summary>
    /// <returns>ConversionType.</returns>
    public int GetC_ConversionType_ID()
    {
        var index = p_po.GetColumnIndex("C_ConversionType_ID");
        return index == -1 ? 0 : p_po.Get_ValueAsInt(index);
    }

    /// <summary>
    /// Get GL_Category_ID.
    /// </summary>
    /// <returns>category.</returns>
    public int GetGL_Category_ID() => m_GL_Category_ID;

    /// <summary>
    /// Get GL_Budget_ID.
    /// </summary>
    /// <returns>budget.</returns>
    public int GetGL_Budget_ID()
    {
        var index = p_po.GetColumnIndex("GL_Budget_ID");
        return index == -1 ? 0 : p_po.Get_ValueAsInt(index);
    }

    /// <summary>
    /// Get Accounting Date.
    /// </summary>
    /// <returns>accounting date.</returns>
    /// <exception cref="InvalidOperationException">when the document has no <c>DateAcct</c>.</exception>
    public DateTime GetDateAcct()
    {
        if (m_DateAcct is not null)
            return m_DateAcct.Value;
        var index = p_po.GetColumnIndex("DateAcct");
        if (index != -1)
        {
            m_DateAcct = p_po.Get_ValueAsDateTime(index);
            if (m_DateAcct is not null)
                return m_DateAcct.Value;
        }
        throw new InvalidOperationException("No DateAcct");
    }

    /// <summary>
    /// Set Date Acct.
    /// </summary>
    /// <param name="da">accounting date.</param>
    public void SetDateAcct(DateTime? da) => m_DateAcct = da;

    /// <summary>
    /// Get Document Date.
    /// </summary>
    /// <returns>document date.</returns>
    /// <exception cref="InvalidOperationException">when the document has no <c>DateDoc</c>/<c>MovementDate</c>.</exception>
    public DateTime GetDateDoc()
    {
        if (m_DateDoc is not null)
            return m_DateDoc.Value;
        var index = p_po.GetColumnIndex("DateDoc");
        if (index == -1)
            index = p_po.GetColumnIndex("MovementDate");
        if (index != -1)
        {
            m_DateDoc = p_po.Get_ValueAsDateTime(index);
            if (m_DateDoc is not null)
                return m_DateDoc.Value;
        }
        throw new InvalidOperationException("No DateDoc");
    }

    /// <summary>
    /// Set Date Doc.
    /// </summary>
    /// <param name="dd">document date.</param>
    public void SetDateDoc(DateTime? dd) => m_DateDoc = dd;

    /// <summary>
    /// Is Document Posted.
    /// </summary>
    /// <returns>true if posted.</returns>
    public bool IsPosted()
    {
        var index = p_po.GetColumnIndex("Posted");
        if (index != -1)
        {
            var posted = p_po.Get_Value(index);
            if (posted is bool flag)
                return flag;
            if (posted is string text)
                return "Y".Equals(text, StringComparison.Ordinal);
        }
        throw new InvalidOperationException("No Posted");
    }

    /// <summary>
    /// Is Sales Trx.
    /// </summary>
    /// <returns>true if sales transaction.</returns>
    public bool IsSOTrx()
    {
        var index = p_po.GetColumnIndex("IsSOTrx");
        if (index == -1)
            index = p_po.GetColumnIndex("IsReceipt");
        if (index != -1)
        {
            var posted = p_po.Get_Value(index);
            if (posted is bool flag)
                return flag;
            if (posted is string text)
                return "Y".Equals(text, StringComparison.Ordinal);
        }
        return false;
    }

    /// <summary>
    /// Get C_DocType_ID.
    /// </summary>
    /// <returns>DocType.</returns>
    public int GetC_DocType_ID()
    {
        var index = p_po.GetColumnIndex("C_DocType_ID");
        if (index != -1)
        {
            var ii = p_po.Get_Value(index);
            //  DocType does not exist - get DocTypeTarget
            if (ii is not null && Convert.ToInt32(ii, CultureInfo.InvariantCulture) == 0)
            {
                index = p_po.GetColumnIndex("C_DocTypeTarget_ID");
                if (index != -1)
                    ii = p_po.Get_Value(index);
            }
            if (ii is not null)
                return Convert.ToInt32(ii, CultureInfo.InvariantCulture);
        }
        return 0;
    }

    /// <summary>
    /// Get header level C_Charge_ID.
    /// </summary>
    /// <returns>Charge.</returns>
    public int GetC_Charge_ID()
    {
        var index = p_po.GetColumnIndex("C_Charge_ID");
        return index == -1 ? 0 : p_po.Get_ValueAsInt(index);
    }

    /// <summary>
    /// Get SalesRep_ID.
    /// </summary>
    /// <returns>SalesRep.</returns>
    public int GetSalesRep_ID()
    {
        var index = p_po.GetColumnIndex("SalesRep_ID");
        return index == -1 ? 0 : p_po.Get_ValueAsInt(index);
    }

    /// <summary>
    /// Get C_BankAccount_ID.
    /// </summary>
    /// <returns>BankAccount.</returns>
    public int GetC_BankAccount_ID()
    {
        if (m_C_BankAccount_ID == -1)
        {
            var index = p_po.GetColumnIndex("C_BankAccount_ID");
            if (index != -1)
            {
                var ii = p_po.Get_Value(index);
                if (ii is not null)
                    m_C_BankAccount_ID = Convert.ToInt32(ii, CultureInfo.InvariantCulture);
            }
            if (m_C_BankAccount_ID == -1)
                m_C_BankAccount_ID = 0;
        }
        return m_C_BankAccount_ID;
    }

    /// <summary>
    /// Set C_BankAccount_ID.
    /// </summary>
    /// <param name="C_BankAccount_ID">bank acct.</param>
    public void SetC_BankAccount_ID(int C_BankAccount_ID) => m_C_BankAccount_ID = C_BankAccount_ID;

    /// <summary>
    /// Get C_CashBook_ID.
    /// </summary>
    /// <returns>CashBook.</returns>
    public int GetC_CashBook_ID()
    {
        if (m_C_CashBook_ID == -1)
        {
            var index = p_po.GetColumnIndex("C_CashBook_ID");
            if (index != -1)
            {
                var ii = p_po.Get_Value(index);
                if (ii is not null)
                    m_C_CashBook_ID = Convert.ToInt32(ii, CultureInfo.InvariantCulture);
            }
            if (m_C_CashBook_ID == -1)
                m_C_CashBook_ID = 0;
        }
        return m_C_CashBook_ID;
    }

    /// <summary>
    /// Set C_CashBook_ID.
    /// </summary>
    /// <param name="C_CashBook_ID">cash book.</param>
    public void SetC_CashBook_ID(int C_CashBook_ID) => m_C_CashBook_ID = C_CashBook_ID;

    /// <summary>
    /// Get M_Warehouse_ID.
    /// </summary>
    /// <returns>Warehouse.</returns>
    public int GetM_Warehouse_ID()
    {
        var index = p_po.GetColumnIndex("M_Warehouse_ID");
        return index == -1 ? 0 : p_po.Get_ValueAsInt(index);
    }

    /// <summary>
    /// Get C_BPartner_ID.
    /// </summary>
    /// <returns>BPartner.</returns>
    public int GetC_BPartner_ID()
    {
        if (m_C_BPartner_ID == -1)
        {
            var index = p_po.GetColumnIndex("C_BPartner_ID");
            if (index != -1)
            {
                var ii = p_po.Get_Value(index);
                if (ii is not null)
                    m_C_BPartner_ID = Convert.ToInt32(ii, CultureInfo.InvariantCulture);
            }
            if (m_C_BPartner_ID == -1)
                m_C_BPartner_ID = 0;
        }
        return m_C_BPartner_ID;
    }

    /// <summary>
    /// Set C_BPartner_ID.
    /// </summary>
    /// <param name="C_BPartner_ID">bp.</param>
    public void SetC_BPartner_ID(int C_BPartner_ID) => m_C_BPartner_ID = C_BPartner_ID;

    /// <summary>
    /// Get C_BPartner_Location_ID.
    /// </summary>
    /// <returns>BPartner Location.</returns>
    public int GetC_BPartner_Location_ID()
    {
        var index = p_po.GetColumnIndex("C_BPartner_Location_ID");
        return index == -1 ? 0 : p_po.Get_ValueAsInt(index);
    }

    /// <summary>
    /// Get C_Project_ID.
    /// </summary>
    /// <returns>Project.</returns>
    public int GetC_Project_ID()
    {
        var index = p_po.GetColumnIndex("C_Project_ID");
        return index == -1 ? 0 : p_po.Get_ValueAsInt(index);
    }

    /// <summary>
    /// Get C_ProjectPhase_ID.
    /// </summary>
    /// <returns>Project Phase.</returns>
    public int GetC_ProjectPhase_ID()
    {
        var index = p_po.GetColumnIndex("C_ProjectPhase_ID");
        return index == -1 ? 0 : p_po.Get_ValueAsInt(index);
    }

    /// <summary>
    /// Get C_ProjectTask_ID.
    /// </summary>
    /// <returns>Project Task.</returns>
    public int GetC_ProjectTask_ID()
    {
        var index = p_po.GetColumnIndex("C_ProjectTask_ID");
        return index == -1 ? 0 : p_po.Get_ValueAsInt(index);
    }

    /// <summary>
    /// Get C_SalesRegion_ID.
    /// </summary>
    /// <returns>Sales Region.</returns>
    public int GetC_SalesRegion_ID()
    {
        var index = p_po.GetColumnIndex("C_SalesRegion_ID");
        return index == -1 ? 0 : p_po.Get_ValueAsInt(index);
    }

    /// <summary>
    /// Get BP C_SalesRegion_ID.
    /// </summary>
    /// <returns>Sales Region.</returns>
    public int GetBP_C_SalesRegion_ID()
    {
        if (m_BP_C_SalesRegion_ID == -1)
        {
            var index = p_po.GetColumnIndex("C_SalesRegion_ID");
            if (index != -1)
            {
                var ii = p_po.Get_Value(index);
                if (ii is not null)
                    m_BP_C_SalesRegion_ID = Convert.ToInt32(ii, CultureInfo.InvariantCulture);
            }
            if (m_BP_C_SalesRegion_ID == -1)
                m_BP_C_SalesRegion_ID = 0;
        }
        return m_BP_C_SalesRegion_ID;
    }

    /// <summary>
    /// Set C_SalesRegion_ID.
    /// </summary>
    /// <param name="C_SalesRegion_ID">id.</param>
    public void SetBP_C_SalesRegion_ID(int C_SalesRegion_ID) => m_BP_C_SalesRegion_ID = C_SalesRegion_ID;

    /// <summary>
    /// Get C_Activity_ID.
    /// </summary>
    /// <returns>Activity.</returns>
    public int GetC_Activity_ID()
    {
        var index = p_po.GetColumnIndex("C_Activity_ID");
        return index == -1 ? 0 : p_po.Get_ValueAsInt(index);
    }

    /// <summary>
    /// Get C_Campaign_ID.
    /// </summary>
    /// <returns>Campaign.</returns>
    public int GetC_Campaign_ID()
    {
        var index = p_po.GetColumnIndex("C_Campaign_ID");
        return index == -1 ? 0 : p_po.Get_ValueAsInt(index);
    }

    /// <summary>
    /// Get M_Product_ID.
    /// </summary>
    /// <returns>Product.</returns>
    public int GetM_Product_ID()
    {
        var index = p_po.GetColumnIndex("M_Product_ID");
        return index == -1 ? 0 : p_po.Get_ValueAsInt(index);
    }

    /// <summary>
    /// Get AD_OrgTrx_ID.
    /// </summary>
    /// <returns>Trx Org.</returns>
    public int GetAD_OrgTrx_ID()
    {
        var index = p_po.GetColumnIndex("AD_OrgTrx_ID");
        return index == -1 ? 0 : p_po.Get_ValueAsInt(index);
    }

    /// <summary>
    /// Get C_LocFrom_ID.
    /// </summary>
    /// <returns>loc from.</returns>
    public int GetC_LocFrom_ID() => m_C_LocFrom_ID;

    /// <summary>
    /// Set C_LocFrom_ID.
    /// </summary>
    /// <param name="C_LocFrom_ID">loc from.</param>
    public void SetC_LocFrom_ID(int C_LocFrom_ID) => m_C_LocFrom_ID = C_LocFrom_ID;

    /// <summary>
    /// Get C_LocTo_ID.
    /// </summary>
    /// <returns>loc to.</returns>
    public int GetC_LocTo_ID() => m_C_LocTo_ID;

    /// <summary>
    /// Set C_LocTo_ID.
    /// </summary>
    /// <param name="C_LocTo_ID">loc to.</param>
    public void SetC_LocTo_ID(int C_LocTo_ID) => m_C_LocTo_ID = C_LocTo_ID;

    /// <summary>
    /// Get User1_ID.
    /// </summary>
    /// <returns>User1_ID.</returns>
    public int GetUser1_ID()
    {
        var index = p_po.GetColumnIndex("User1_ID");
        return index == -1 ? 0 : p_po.Get_ValueAsInt(index);
    }

    /// <summary>
    /// Get User2_ID.
    /// </summary>
    /// <returns>User2_ID.</returns>
    public int GetUser2_ID()
    {
        var index = p_po.GetColumnIndex("User2_ID");
        return index == -1 ? 0 : p_po.Get_ValueAsInt(index);
    }

    /// <summary>
    /// Get User3_ID.
    /// </summary>
    /// <returns>User3_ID.</returns>
    public int GetUser3_ID()
    {
        var index = p_po.GetColumnIndex("User3_ID");
        return index == -1 ? 0 : p_po.Get_ValueAsInt(index);
    }

    /// <summary>
    /// Get User4_ID.
    /// </summary>
    /// <returns>User4_ID.</returns>
    public int GetUser4_ID()
    {
        var index = p_po.GetColumnIndex("User4_ID");
        return index == -1 ? 0 : p_po.Get_ValueAsInt(index);
    }

    /// <summary>
    /// Get UserElement 1.
    /// </summary>
    /// <returns>user Element defined 1.</returns>
    public int GetUserElement1_ID()
    {
        var index = p_po.GetColumnIndex("UserElement1_ID");
        return index == -1 ? 0 : p_po.Get_ValueAsInt(index);
    }

    /// <summary>
    /// Get UserElement 2.
    /// </summary>
    /// <returns>user Element defined 2.</returns>
    public int GetUserElement2_ID()
    {
        var index = p_po.GetColumnIndex("UserElement2_ID");
        return index == -1 ? 0 : p_po.Get_ValueAsInt(index);
    }

    /// <summary>
    /// Get User Defined value.
    /// </summary>
    /// <param name="columnName">Column name.</param>
    /// <returns>User defined value, or 0.</returns>
    public int GetValue(string columnName)
    {
        var index = p_po.GetColumnIndex(columnName);
        return index == -1 ? 0 : p_po.Get_ValueAsInt(index);
    }

    /*************************************************************************/
    //  To be overwritten by Subclasses

    /// <summary>
    /// Load Document Details.
    /// </summary>
    /// <returns>error message or <see langword="null"/>.</returns>
    protected abstract string? LoadDocumentDetails();

    /// <summary>
    /// Same-assembly bridge for Java's <c>protected loadDocumentDetails()</c> calls made on a sibling
    /// document instance (Java package access allows that; C# protected does not).
    /// </summary>
    /// <returns>error message or <see langword="null"/>.</returns>
    internal string? LoadDocumentDetailsInternal() => LoadDocumentDetails();

    /// <summary>
    /// Get Source Currency Balance - subtracts line (and tax) amounts from total - no rounding.
    /// </summary>
    /// <returns>positive amount, if total header is bigger than lines.</returns>
    public abstract decimal GetBalance();

    /// <summary>
    /// Create Facts (the accounting logic).
    /// </summary>
    /// <param name="as_">accounting schema (<c>as</c> is a C# keyword).</param>
    /// <returns>Facts, or <see langword="null"/> (Java implementations return <c>null</c> on error).</returns>
    public abstract List<Fact>? CreateFacts(MAcctSchema as_);

    /// <summary>
    /// Get Facts (the accounting logic).
    /// </summary>
    /// <returns>Facts.</returns>
    public List<Fact>? GetFacts() => m_fact;

    /// <summary>
    /// Array of tables with a <c>Posted</c> column.
    /// </summary>
    /// <returns>AD_Table_IDs.</returns>
    public static int[] GetDocumentsTableID()
    {
        FillDocumentsTableArrays();
        return documentsTableID!;
    }

    /// <summary>
    /// Array of tables with a <c>Posted</c> column.
    /// </summary>
    /// <returns>Table names.</returns>
    public static string[] GetDocumentsTableName()
    {
        FillDocumentsTableArrays();
        return documentsTableName!;
    }

    private static void FillDocumentsTableArrays()
    {
        if (documentsTableID is not null)
            return;
        const string sql = "SELECT t.AD_Table_ID, t.TableName " +
                           "FROM AD_Table t, AD_Column c " +
                           "WHERE t.AD_Table_ID=c.AD_Table_ID AND " +
                           "c.ColumnName='Posted' AND " +
                           "IsView='N' " +
                           "ORDER BY t.AD_Table_ID";
        var tableIDs = new List<int>();
        var tableNames = new List<string>();
        try
        {
            using var statement = DB.PrepareStatement(sql);
            using var rs = statement.ExecuteReader();
            while (rs.Read())
            {
                tableIDs.Add(rs.GetInt32(0));
                tableNames.Add(rs.GetString(1));
            }
        }
        catch (Exception e)
        {
            throw new DBException(e, sql);
        }
        //  Convert to array
        documentsTableID = new int[tableIDs.Count];
        documentsTableName = new string[tableIDs.Count];
        for (var i = 0; i < documentsTableID.Length; i++)
        {
            documentsTableID[i] = tableIDs[i];
            documentsTableName[i] = tableNames[i];
        }
    }

    /// <summary>
    /// Get Document Status.
    /// </summary>
    /// <returns>DocStatus.</returns>
    public string? GetDocStatus()
    {
        if (m_DocStatus is not null)
            return m_DocStatus;

        //  DocStatus
        var index = p_po.GetColumnIndex("DocStatus");
        if (index != -1)
            m_DocStatus = p_po.Get_ValueAsString(index);

        return m_DocStatus;
    }

    /// <summary>
    /// Get Reversal Id for this Document.
    /// </summary>
    /// <returns>reversal record id.</returns>
    public int GetReversalId()
    {
        var index = p_po.GetColumnIndex("Reversal_ID");
        if (index != -1)
        {
            var ii = p_po.Get_Value(index);
            if (ii is not null)
                return Convert.ToInt32(ii, CultureInfo.InvariantCulture);
        }
        return 0;
    }

    /// <summary>
    /// Return true if document is reverted.
    /// </summary>
    /// <returns>true when <c>Reversal_ID</c> is set.</returns>
    public bool IsReversed() => GetReversalId() > 0;

    /// <summary>
    /// Return true if the document is the reverse generated.
    /// </summary>
    /// <returns>true when the reversal id is lower than the record id.</returns>
    public bool IsReverseGenerated() => GetReversalId() < GetPO().GetID();

    /// <summary>
    /// Return value from Document Type.
    /// </summary>
    /// <returns>true when <c>C_DocType.IsReversedWithOriginalAcct='Y'</c>.</returns>
    public bool IsReverseWithOriginalAccounting()
    {
        var isReverseWithOriginalAccounting = DB.GetSQLValueStringEx(GetTrxName(),
            "SELECT IsReversedWithOriginalAcct FROM C_DocType WHERE C_DocType_ID=?", GetC_DocType_ID());
        if (isReverseWithOriginalAccounting is not null
            && "Y".Equals(isReverseWithOriginalAccounting, StringComparison.Ordinal))
            return true;
        else
            return false;
    }

    /// <summary>
    /// Generate Reverse using Original Accounting.
    /// </summary>
    /// <param name="originalAccountSchema">original accounting schema.</param>
    /// <returns>STATUS_Posted.</returns>
    private string GenerateReverseWithOriginalAccounting(MAcctSchema originalAccountSchema)
    {
        foreach (var factAcct in GetReversalFactAcct(originalAccountSchema))
        {
            var reverseFactAcct = new MFactAcct(GetPO().GetCtx(), 0, GetTrxName());
            PO.CopyValues(factAcct, reverseFactAcct);
            //  The generated X_Fact_Acct properties are read-only here; Set_ValueOfColumn is the public
            //  equivalent of Java's setAD_Org_ID/setDateAcct/... (same "no updateable check" semantics).
            reverseFactAcct.Set_ValueOfColumn(MFactAcct.COLUMNNAME_AD_Org_ID, factAcct.AD_Org_ID);
            reverseFactAcct.Set_ValueOfColumn(MFactAcct.COLUMNNAME_AD_Table_ID, GetPO().Get_Table_ID());
            reverseFactAcct.Set_ValueOfColumn(MFactAcct.COLUMNNAME_DateAcct, GetDateAcct());
            reverseFactAcct.Set_ValueOfColumn(MFactAcct.COLUMNNAME_C_Period_ID, GetC_Period_ID());
            reverseFactAcct.Set_ValueOfColumn(MFactAcct.COLUMNNAME_Record_ID, GetPO().GetID());
            reverseFactAcct.Set_ValueOfColumn(MFactAcct.COLUMNNAME_Qty, -(factAcct.Qty ?? 0m));
            FactLine.SetSourceAmount(originalAccountSchema, reverseFactAcct,
                -(factAcct.AmtSourceDr ?? 0m), -(factAcct.AmtSourceCr ?? 0m));
            FactLine.SetAccountingAmount(originalAccountSchema, reverseFactAcct,
                -(factAcct.AmtAcctDr ?? 0m), -(factAcct.AmtAcctCr ?? 0m));
            reverseFactAcct.SaveEx();
        }
        return STATUS_Posted;
    }

    /// <summary>
    /// Get Reversal Fact Accounts.
    /// </summary>
    /// <param name="originalAccountSchema">original accounting schema.</param>
    /// <returns>the original facts.</returns>
    private List<MFactAcct> GetReversalFactAcct(MAcctSchema originalAccountSchema)
    {
        var whereClause = new StringBuilder();
        whereClause.Append(MFactAcct.COLUMNNAME_AD_Table_ID).Append("=? AND ");
        whereClause.Append(MFactAcct.COLUMNNAME_Record_ID).Append("=? AND ");
        whereClause.Append(MFactAcct.COLUMNNAME_C_AcctSchema_ID).Append("=?");
        return new Query(GetCtx(), MFactAcct.Table_Name, whereClause.ToString(), GetTrxName())
            .SetClient_ID()
            .SetParameters(GetPO().Get_Table_ID(), GetReversalId(), originalAccountSchema.C_AcctSchema_ID)
            .SetOrderBy(MFactAcct.COLUMNNAME_Fact_Acct_ID)
            .List<MFactAcct>();
    }

    /// <summary>
    /// This method should return the column name used for the accounting date.
    /// In most documents this is <c>DateAcct</c>, but where documents use another column they should
    /// implement this same method to return that column name.
    /// </summary>
    /// <returns>the column name used for the accounting date.</returns>
    public static string GetDateAcctColumnName() => "DateAcct";

    /// <summary>
    /// Return the column name used for the accounting date for the given table name.
    /// </summary>
    /// <param name="tableName">table name.</param>
    /// <returns>the table column name, or <see langword="null"/> if not found.</returns>
    public static string? GetDateAcctColumnName(string? tableName)
    {
        var cClass = GetDocClass(tableName);
        var getDateAcctColumnNameMethod = GetDateAcctColumnNameMethod(cClass);
        return GetDateAcctColumnName(cClass, getDateAcctColumnNameMethod);
    }

    private static Type? GetDocClass(string? tableName)
    {
        if (global::Compiere.Util.Util.IsEmpty(tableName))
            return null;

        var name = tableName!;
        string className;
        const string packageName = "Compiere.Acct";
        var firstUnderscore = name.IndexOf('_');
        if (firstUnderscore == 1)
            className = packageName + ".Doc_"
                        + name.Substring(2).Replace("_", "", StringComparison.Ordinal);
        else
            className = packageName + ".Doc_"
                        + name.Replace("_", "", StringComparison.Ordinal);

        var cClass = global::Adempiere.Util.JavaClassNameMapper.Resolve(className);
        if (cClass is null)
        {
            s_log.Config("Unrecognized classname for Document:  " + className);
        }
        return cClass;
    }

    private static MethodInfo? GetDateAcctColumnNameMethod(Type? cClass)
    {
        MethodInfo? getDateAcctColumnName = null;
        //  Java's Class.getMethod finds the most specific public method, including the inherited Doc
        //  implementation. Walk the hierarchy with DeclaredOnly so a subclass that hides the static method
        //  with `new` is picked deterministically (reflection on a hidden static can be ambiguous).
        for (var type = cClass; type is not null; type = type.BaseType)
        {
            getDateAcctColumnName = type.GetMethod("GetDateAcctColumnName",
                BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly,
                null, Type.EmptyTypes, null);
            if (getDateAcctColumnName is not null)
                break;
        }
        if (cClass is not null && getDateAcctColumnName is null)
        {
            s_log.Config("Unable to call "
                         + "GetDateAcctColumnName for Document "
                         + cClass.FullName);
        }
        return getDateAcctColumnName;
    }

    private static string? GetDateAcctColumnName(Type? cClass,
        MethodInfo? getDateAcctColumnNameMethod)
    {
        string? dateAcctColumnName = null;
        if (cClass is not null)
        {
            try
            {
                dateAcctColumnName = (string?)getDateAcctColumnNameMethod!.Invoke(null, null);
            }
            catch (Exception e) when (e is MemberAccessException or ArgumentException or TargetInvocationException)
            {
                s_log.Config("Unable to invoke "
                             + "GetDateAcctColumnName for Document "
                             + cClass.FullName + " - " + e.Message);
            }
        }
        return dateAcctColumnName;
    }

    /// <summary>
    /// Set the document lines.
    /// </summary>
    /// <param name="documentLines">document lines.</param>
    public void SetDocumentLines(List<DocLine>? documentLines)
    {
        if (documentLines is null)
        {
            p_lines = null;
        }
        //  Java assigns p_lines = documentLines.toArray(...) unconditionally and therefore throws for a
        //  null argument; the null-forgiving operator keeps that behaviour.
        p_lines = documentLines!.ToArray();
    }

    /// <summary>
    /// Set source entity or document.
    /// </summary>
    /// <param name="entity">entity.</param>
    public void SetSourceEntity(PO entity) => p_po = entity;

    /// <summary>
    /// Get the actual document status.
    /// </summary>
    /// <returns>document status.</returns>
    public string? GetDocumentStatus() => p_Status;

    /// <summary>
    /// Set the actual document status.
    /// </summary>
    /// <param name="status">document status.</param>
    public void SetDocumentStatus(string? status) => p_Status = status;

    /// <summary>
    /// Get the error message.
    /// </summary>
    /// <returns>error message.</returns>
    public string? GetError() => p_Error;

    /// <summary>
    /// Set the error message.
    /// </summary>
    /// <param name="error">error message.</param>
    public void SetError(string? error) => p_Error = error;

    /**************************************************************************
     * Post Document.
     * <pre>
     * - try to lock document (Processed='Y' (AND Processing='N' AND Posted='N'))
     *      - if not ok - return false
     *        - postlogic (for all Accounting Schema)
     *            - create Fact lines
     *        - postCommit
     *            - commits Fact lines and Document &amp; sets Processing = 'N'
     *            - if error - create Note
     * </pre>
     * @param force if true ignore that locked
     * @param repost if true ignore that already posted
     * @return null if posted error otherwise
     **************************************************************************/
    public string? Post(bool force, bool repost)
    {
        var docStatus = GetDocStatus();
        if (docStatus is null)
        {
            //  return "No DocStatus for DocumentNo=" + GetDocumentNo();
        }
        else if (DocAction.STATUS_Completed.Equals(docStatus, StringComparison.Ordinal)
                 || DocAction.STATUS_Closed.Equals(docStatus, StringComparison.Ordinal)
                 || DocAction.STATUS_Voided.Equals(docStatus, StringComparison.Ordinal)
                 || DocAction.STATUS_Reversed.Equals(docStatus, StringComparison.Ordinal))
        {
            //  valid status for posting
        }
        else
        {
            ReleaseLocalTrx();
            return "Invalid DocStatus='" + docStatus + "' for DocumentNo=" + GetDocumentNo();
        }
        //
        if (p_po.GetAD_Client_ID() != accountingSchemes[0].GetAD_Client_ID())
        {
            var error = "AD_Client_ID Conflict - Document=" + p_po.GetAD_Client_ID()
                                                               + ", AcctSchema=" + accountingSchemes[0].GetAD_Client_ID();
            log.Severe(error);
            ReleaseLocalTrx();
            return error;
        }

        if (!Lock(force, repost))
        {
            ReleaseLocalTrx();
            if (force)
                return "Cannot Lock - ReSubmit";
            return "Cannot Lock - ReSubmit or RePost with Force";
        }

        try
        {
            p_Error = LoadDocumentDetails();
        }
        catch (Exception)
        {
            //  Java catches RuntimeException; ADO.NET has no equivalent, so every failure is re-thrown
            //  after the document has been released and unlocked.
            //  lock() committed Processing='Y' outside the document transaction,
            //  so it must be unlocked here or the record never posts again.
            ReleaseLocalTrx();
            Unlock();
            throw;
        }
        if (p_Error is not null)
        {
            //  lock() committed Processing='Y' outside the document transaction,
            //  so this refusal has to unlock as well as release.
            ReleaseLocalTrx();
            Unlock();
            return p_Error;
        }

        //  Delete existing Accounting
        if (repost)
        {
            if (IsPosted() && !IsPeriodOpen())  //  already posted - don't delete if period closed
            {
                log.Log(LogLevel.Severe, ToString() + " - Period Closed for already posed document");
                ReleaseLocalTrx();
                Unlock();
                return "PeriodClosed";
            }
            //  delete it
            try
            {
                DeleteAcct();
            }
            catch (Exception e)
            {
                log.Log(LogLevel.Severe, ToString() + " - Accounting deletion failed", e);
                ReleaseLocalTrx();
                Unlock();
                return "FactAcctDeleteFailed";
            }
        }
        else if (IsPosted())
        {
            log.Log(LogLevel.Severe, ToString() + " - Document already posted");
            ReleaseLocalTrx();
            Unlock();
            return "AlreadyPosted";
        }

        p_Status = STATUS_NotPosted;

        //  Create Fact per AcctSchema
        m_fact = new List<Fact>();

        //  for all Accounting Schema
        var ok = true;
        //  GAP: Java calls getPO().setDoc(this) so the document's PO can report its posting Doc.
        //  PO.setDoc(Doc) is not ported, therefore the call is omitted here.
        try
        {
            for (var i = 0; ok && i < accountingSchemes.Length; i++)
            {
                //  if acct schema has "only" org, skip
                var skip = false;
                if (accountingSchemes[i].AD_OrgOnly_ID != 0)
                {
                    //  Header Level Org
                    skip = accountingSchemes[i].IsSkipOrg(GetAD_Org_ID());
                    //  Line Level Org
                    if (p_lines is not null)
                    {
                        for (var line = 0; skip && line < p_lines.Length; line++)
                        {
                            skip = accountingSchemes[i].IsSkipOrg(p_lines[line].GetAD_Org_ID());
                            if (!skip)
                                break;
                        }
                    }
                }
                if (skip)
                    continue;
                //  post
                log.Info("(" + i + ") " + p_po);
                p_Status = PostLogic(i);
                if (!STATUS_Posted.Equals(p_Status, StringComparison.Ordinal))
                    ok = false;
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, "", e);
            p_Status = STATUS_Error;
            p_Error = e.ToString();
            ok = false;
        }

        //  Call validator on before post
        //  GAP: org.compiere.model.ModelValidationEngine is not ported. Java calls
        //  ModelValidationEngine.get().fireDocValidate(getPO(), ModelValidator.TIMING_BEFORE_POST) here;
        //  the hook is inert until that class exists (it can never return a message).
        string? validatorMsg = null;
        if (STATUS_Posted.Equals(p_Status, StringComparison.Ordinal))
        {
            if (validatorMsg is not null)
            {
                p_Status = STATUS_Error;
                p_Error = validatorMsg;
                ok = false;
            }
        }

        //  commitFact
        p_Status = PostCommit(p_Status!);

        if (STATUS_Posted.Equals(p_Status, StringComparison.Ordinal))
        {
            //  GAP: ModelValidationEngine.get().fireDocValidate(getPO(), ModelValidator.TIMING_AFTER_POST)
            //  is inert for the same reason as above.
            if (validatorMsg is not null)
            {
                p_Status = STATUS_Error;
                p_Error = validatorMsg;
                ok = false;
            }
        }

        //  Create Note
        if (!STATUS_Posted.Equals(p_Status, StringComparison.Ordinal))
        {
            //  Insert Note
            var adMessageValue = "PostingError-" + p_Status;
            var adUserId = p_po.Get_ValueAsInt(p_po.GetColumnIndex("UpdatedBy"));
            var note = new MNote(GetCtx(), adMessageValue, adUserId,
                GetAD_Client_ID(), GetAD_Org_ID(), null);
            note.SetRecord(p_po.Get_Table_ID(), p_po.GetID());
            //  Reference
            note.Reference = ToString();    //  Document
            //  Text
            var text = new StringBuilder(Msg.GetMsg(Env.GetCtx(), adMessageValue));
            if (p_Error is not null)
                text.Append(" (").Append(p_Error).Append(')');
            var cn = GetType().FullName ?? GetType().Name;
            text.Append(" - ").Append(cn[cn.LastIndexOf('.')..])
                .Append(" (").Append(GetDocumentType())
                .Append(" - DocumentNo=").Append(GetDocumentNo())
                .Append(", DateAcct=").Append(GetDateAcct()
                    .ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)[..10])
                .Append(", Amount=").Append(GetAmount())
                .Append(", Sta=").Append(p_Status)
                .Append(" - PeriodOpen=").Append(IsPeriodOpen())
                .Append(", Balanced=").Append(IsBalanced());
            note.TextMsg = text.ToString();
            note.SaveEx();
            p_Error = text.ToString();
        }

        //  dispose facts
        if (m_fact is not null)
        {
            for (var i = 0; i < m_fact.Count; i++)
            {
                Fact? fact = m_fact[i];
                if (fact is not null)
                    fact.Dispose();
            }
        }
        p_lines = null;

        if (STATUS_Posted.Equals(p_Status, StringComparison.Ordinal))
            return null;
        return p_Error;
    }

    /// <summary>
    /// Lock the document (set <c>Processing='Y'</c>).
    /// </summary>
    /// <param name="force">if true ignore that it is locked.</param>
    /// <param name="repost">if true ignore that it is already posted.</param>
    /// <returns>true if the lock was obtained.</returns>
    internal bool Lock(bool force, bool repost)
    {
        string? trxName = null;     //  outside trx if on server
        if (!m_manageLocalTrx)
            trxName = GetTrxName(); //  on trx if it's in client

        var sql = new StringBuilder("UPDATE ");
        sql.Append(Get_TableName()).Append(" SET Processing='Y' WHERE ")
            .Append(Get_TableName()).Append("_ID=").Append(Get_ID())
            .Append(" AND Processed='Y' AND IsActive='Y'");
        if (!force)
            sql.Append(" AND (Processing='N' OR Processing IS NULL)");
        if (!repost)
            sql.Append(" AND Posted='N'");
        var locked = DB.ExecuteUpdate(sql.ToString(), null, trxName) == 1;
        if (locked)
            log.Info("Locked: " + Get_TableName() + "_ID=" + Get_ID());
        else
            log.Log(LogLevel.Severe, "Resubmit - Cannot lock " + Get_TableName()
                                     + "_ID=" + Get_ID() + ", Force=" + force
                                     + ",RePost=" + repost);

        return locked;
    }

    /// <summary>
    /// Unlock Document.
    /// </summary>
    internal void Unlock()
    {
        string? trxName = null;     //  outside trx if on server
        if (!m_manageLocalTrx)
            trxName = GetTrxName(); //  on trx if it's in client
        var sql = new StringBuilder("UPDATE ");
        sql.Append(Get_TableName()).Append(" SET Processing='N' WHERE ")
            .Append(Get_TableName()).Append("_ID=").Append(p_po.GetID());
        DB.ExecuteUpdate(sql.ToString(), null, trxName);
    }

    /// <summary>
    /// Release the locally managed transaction: rollback and close it.
    /// Used when a posting failure must abort cleanly, so the document does not retain an open transaction.
    /// </summary>
    private void ReleaseLocalTrx()
    {
        if (!m_manageLocalTrx)
            return;
        var trx = Trx.Get(GetTrxName()!, false);
        if (trx is null)
            return;
        try
        {
            trx.Rollback();
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Warning, "releaseLocalTrx - rollback failed", e);
        }
        try
        {
            trx.Close();
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Warning, "releaseLocalTrx - close failed", e);
        }
    }

    /// <summary>
    /// Delete Accounting.
    /// </summary>
    /// <returns>number of records.</returns>
    internal int DeleteAcct()
    {
        var sql = "DELETE Fact_Acct"
                  + " WHERE AD_Table_ID=" + Get_Table_ID()
                  + " AND Record_ID=" + p_po.GetID();
        var no = DB.ExecuteUpdateEx(sql, GetTrxName());
        if (no != 0)
            log.Info("deleted=" + no);
        return no;
    }

    /// <summary>
    /// Posting logic for Accounting Schema index.
    /// </summary>
    /// <param name="index">Accounting Schema index.</param>
    /// <returns>posting status/error code.</returns>
    private string PostLogic(int index)
    {
        log.Info("(" + index + ") " + p_po);

        //  rejectUnbalanced
        if (!accountingSchemes[index].IsSuspenseBalancing() && !IsBalanced())
            return STATUS_NotBalanced;

        //  rejectUnconvertible
        if (!IsConvertible(accountingSchemes[index]))
            return STATUS_NotConvertible;

        //  rejectPeriodClosed
        if (!IsPeriodOpen())
            return STATUS_PeriodClosed;

        if (IsReversed() && IsReverseGenerated() && IsReverseWithOriginalAccounting())
            return GenerateReverseWithOriginalAccounting(accountingSchemes[index]);

        //  createFacts
        var facts = CreateFacts(accountingSchemes[index]);
        if (facts is null)
            return STATUS_Error;

        //  call modelValidator
        //  GAP: ModelValidationEngine.get().fireFactsValidate(accountingSchemes[index], facts, getPO())
        //  is not ported; the hook is inert.
        string? validatorMsg = null;
        if (validatorMsg is not null)
        {
            p_Error = validatorMsg;
            return STATUS_Error;
        }

        for (var f = 0; f < facts.Count; f++)
        {
            Fact? fact = facts[f];
            if (fact is null)
                return STATUS_Error;
            m_fact!.Add(fact);
            //
            p_Status = STATUS_PostPrepared;

            //  check accounts
            if (!fact.CheckAccounts())
                return STATUS_InvalidAccount;

            //  distribute
            //  GAP: Fact.distribute() is not ported (needs MDistribution, absent); the Java call is omitted.

            //  balanceSource
            if (!fact.IsSourceBalanced())
            {
                fact.BalanceSource();
                if (!fact.IsSourceBalanced())
                    return STATUS_NotBalanced;
            }

            //  balanceSegments
            if (!fact.IsSegmentBalanced())
            {
                fact.BalanceSegments();
                if (!fact.IsSegmentBalanced())
                    return STATUS_NotBalanced;
            }

            //  balanceAccounting
            if (!fact.IsAcctBalanced())
            {
                fact.BalanceAccounting();
                if (!fact.IsAcctBalanced())
                    return STATUS_NotBalanced;
            }
        }   //  for all facts

        return STATUS_Posted;
    }

    /// <summary>
    /// Post Commit. Save Facts &amp; Document.
    /// </summary>
    /// <param name="status">status.</param>
    /// <returns>Posting Status.</returns>
    private string PostCommit(string status)
    {
        log.Info("Sta=" + status + " DT=" + GetDocumentType()
                 + " ID=" + p_po.GetID());
        p_Status = status;

        Trx? trx = Trx.Get(GetTrxName()!, true);
        try
        {
            //  *** Transaction Start       ***
            //  Commit Facts
            if (STATUS_Posted.Equals(status, StringComparison.Ordinal))
            {
                for (var i = 0; i < m_fact!.Count; i++)
                {
                    Fact? fact = m_fact[i];
                    if (fact is null)
                    {
                        //  no fact - nothing to save
                    }
                    else if (fact.Save(GetTrxName()))
                    {
                        //  saved
                    }
                    else
                    {
                        log.Log(LogLevel.Severe, "(fact not saved) ... rolling back");
                        if (m_manageLocalTrx)
                        {
                            trx?.Rollback();
                            trx?.Close();
                        }
                        Unlock();
                        return STATUS_Error;
                    }
                }
            }
            //  Commit Doc
            if (!Save(GetTrxName()))    //  contains unlock & document status update
            {
                log.Log(LogLevel.Severe, "(doc not saved) ... rolling back");
                if (m_manageLocalTrx)
                {
                    trx?.Rollback();
                    trx?.Close();
                }
                Unlock();
                return STATUS_Error;
            }
            //  Success
            if (m_manageLocalTrx)
            {
                trx!.Commit(true);
                trx.Close();
                trx = null;
            }
            //  *** Transaction End         ***
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, "... rolling back", e);
            status = STATUS_Error;
            if (m_manageLocalTrx)
            {
                try
                {
                    if (trx is not null)
                        trx.Rollback();
                }
                catch (Exception)
                {
                    //  ignore
                }
                try
                {
                    if (trx is not null)
                        trx.Close();
                    trx = null;
                }
                catch (Exception)
                {
                    //  ignore
                }
            }
            Unlock();
        }
        p_Status = status;
        return status;
    }

    /// <summary>
    /// Name a transaction this Doc owns for one posting run: per-run unique, so an aborted post cannot
    /// leave a stale name, and short because PO writes it into <c>AD_ChangeLog.TrxName</c>, a
    /// <c>varchar(60)</c> that swallows every failure.
    /// </summary>
    /// <param name="documentClassSimpleName">simple name of the posted document class.</param>
    /// <returns>unique transaction name within the audit column limit.</returns>
    internal static string PostingTrxName(string documentClassSimpleName)
    {
        var shortName = documentClassSimpleName.Length > 38
            ? documentClassSimpleName[..38]
            : documentClassSimpleName;
        return "Post_" + shortName + "_"
               + Guid.NewGuid().ToString()[..16];
    }
}
