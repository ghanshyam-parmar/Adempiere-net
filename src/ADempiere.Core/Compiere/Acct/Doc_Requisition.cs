using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Acct.Core;
using Compiere.Util;

namespace Compiere.Acct;

/// <summary>
/// Post Order Documents.
/// <para>Table: M_Requisition (702); Document Types: POR (Requisition).</para>
/// Port of <c>org.compiere.acct.Doc_Requisition</c> (<c>Doc_Requisition.java</c>, 165 lines).
/// </summary>
/// <remarks>
/// <para>Java -&gt; C# substitutions:</para>
/// <list type="bullet">
/// <item><description><c>java.sql.ResultSet</c> -&gt; <see cref="DbDataReader"/>; <c>java.math.BigDecimal</c> -&gt;
/// <see cref="decimal"/>? (amounts/quantities) / <see cref="decimal"/> (line amount); <c>Env.ZERO</c> -&gt;
/// <c>0m</c>; <c>new BigDecimal(0.0)</c> -&gt; <c>0m</c>.</description></item>
/// <item><description>Java's document model <c>MRequisition</c>/<c>MRequisitionLine</c> is not ported, so the generated
/// <see cref="X_M_Requisition"/> header (a <c>PO</c>) supplies <c>DateDoc</c>/<c>TotalLines</c>, and the lines are read
/// with a generic <see cref="Query"/> over <see cref="X_M_RequisitionLine"/> ordered by <c>Line</c> - exactly the query
/// <c>MRequisition.getLines()</c> runs in Java (<c>M_Requisition_ID=? ORDER BY Line</c>). No class is
/// invented.</description></item>
/// <item><description><c>I_M_Requisition.COLUMNNAME_DateDoc</c> -&gt;
/// <see cref="X_M_Requisition.COLUMNNAME_DateDoc"/>.</description></item>
/// <item><description><c>java.util.ArrayList&lt;Fact&gt;</c> -&gt; <see cref="List{T}"/> of <see cref="Fact"/>;
/// <c>Fact.POST_Reservation</c> posting type.</description></item>
/// <item><description><c>Level.SEVERE</c> -&gt; <see cref="LogLevel.Severe"/>; <c>serialVersionUID</c> has no
/// counterpart.</description></item>
/// </list>
/// <para>Base members relied on (ported in parallel into <c>Compiere.Acct.Doc</c>):</para>
/// <list type="bullet">
/// <item><description><c>protected Doc(MAcctSchema[] ass, Type clazz, DbDataReader rs, string? defaultDocumentType,
/// string? trxName)</c>; the document type passed here is <c>DOCTYPE_PurchaseRequisition</c>.</description></item>
/// <item><description><c>protected abstract string? LoadDocumentDetails()</c>;
/// <c>public abstract decimal GetBalance()</c>; <c>public abstract List&lt;Fact&gt;? CreateFacts(MAcctSchema as_)</c>
/// (Java's <c>createFacts</c>).</description></item>
/// <item><description><c>protected DocLine[]? p_lines</c>; <c>protected string? p_Error</c>;
/// <c>protected CLogger log</c>.</description></item>
/// <item><description>Constants <c>NO_CURRENCY</c>, <c>DOCTYPE_PurchaseRequisition</c>, <c>AMTTYPE_Gross</c>,
/// <c>AMTTYPE_Net</c>, <c>ACCTTYPE_CommitmentOffset</c>.</description></item>
/// <item><description>Accessors <c>GetPO()</c>, <c>GetCtx()</c>, <c>GetTrxName()</c>, <c>SetC_Currency_ID(int)</c>,
/// <c>GetC_Currency_ID()</c>, <c>SetDateDoc(DateTime?)</c>, <c>SetDateAcct(DateTime?)</c>,
/// <c>SetAmount(int, decimal?)</c>, <c>GetAccount(int, MAcctSchema)</c>.</description></item>
/// <item><description><c>MAcctSchema.C_Currency_ID</c> (property) and <c>IsCreateReservation()</c>; the static
/// <c>Doc.GetDateAcctColumnName()</c> hidden by <c>GetDateAcctColumnName()</c>.</description></item>
/// </list>
/// <para>Peer members relied on (same batch): <see cref="Fact"/> ctor <c>(Doc, MAcctSchema, string?)</c>;
/// <c>Fact.CreateLine(DocLine?, MAccount?, int, decimal?, decimal?)</c>; <see cref="DocLine"/> ctor <c>(PO, Doc)</c>,
/// <c>SetQty(decimal?, bool)</c>, <c>SetAmount(decimal?)</c>, <c>GetAmtSource()</c>,
/// <c>GetAccount(int, MAcctSchema)</c>.</para>
/// <para>Omitted Java members (and why): two Java locals are assigned and never read -
/// <c>BigDecimal grossAmt = getAmount(Doc.AMTTYPE_Gross);</c> in <c>createFacts</c> (the reservation block does not use
/// it) and <c>BigDecimal PriceActual = line.getPriceActual();</c> in <c>loadLines</c> (the line amount comes from
/// <c>getLineTotalAmt()</c>). Both unused locals are omitted so the port has no unused variable. Nothing else is
/// omitted.</para>
/// </remarks>
public class Doc_Requisition : Doc
{
    /// <summary>Creates the posting document for a M_Requisition record.</summary>
    /// <param name="ass">Accounting schemata.</param>
    /// <param name="rs">Reader positioned on the M_Requisition row.</param>
    /// <param name="trxName">Transaction.</param>
    public Doc_Requisition(MAcctSchema[] ass, DbDataReader rs, string? trxName)
        : base(ass, typeof(X_M_Requisition), rs, DOCTYPE_PurchaseRequisition, trxName)
    {
    } //	Doc_Requisition

    /// <summary>
    /// Load Specific Document Details.
    /// </summary>
    /// <returns><see langword="null"/> (or an error message).</returns>
    protected override string? LoadDocumentDetails()
    {
        SetC_Currency_ID(NO_CURRENCY);
        var req = (X_M_Requisition)GetPO();
        SetDateDoc(req.DateDoc);
        SetDateAcct(req.DateDoc);
        // Amounts
        SetAmount(Doc.AMTTYPE_Gross, req.TotalLines);
        SetAmount(Doc.AMTTYPE_Net, req.TotalLines);
        // Contained Objects
        p_lines = LoadLines(req);
        // log.fine( "Lines=" + p_lines.length + ", Taxes=" + m_taxes.length);
        return null;
    } //	loadDocumentDetails

    /// <summary>
    /// Load Requisition Lines.
    /// </summary>
    /// <param name="req">Requisition.</param>
    /// <returns>DocLine array.</returns>
    private DocLine[] LoadLines(X_M_Requisition req)
    {
        var list = new List<DocLine>();
        var lines = new Query(GetCtx(), X_M_RequisitionLine.Table_Name, "M_Requisition_ID=?", GetTrxName())
            .SetParameters(req.M_Requisition_ID)
            .SetOrderBy(X_M_RequisitionLine.COLUMNNAME_Line)
            .List<X_M_RequisitionLine>();
        for (var i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            var docLine = new DocLine(line, this);
            var qty = line.Qty;
            docLine.SetQty(qty, false);
            var lineTotalAmt = line.LineTotalAmt;
            docLine.SetAmount(lineTotalAmt); // DR
            list.Add(docLine);
        }

        // Return Array
        var dls = new DocLine[list.Count];
        list.CopyTo(dls);
        return dls;
    } //	loadLines

    /// <summary>
    /// Get Source Currency Balance - subtracts line and tax amounts from total - no rounding.
    /// </summary>
    /// <returns>Positive amount, if total invoice is bigger than lines.</returns>
    public override decimal GetBalance()
    {
        var retValue = 0m; //	new BigDecimal(0.0)
        return retValue;
    } //	getBalance

    /// <summary>
    /// Create Facts (the accounting logic) for POR.
    /// <code>
    /// Reservation
    ///     Expense     CR
    ///     Offset      DR
    /// </code>
    /// </summary>
    /// <param name="as_">Accounting schema.</param>
    /// <returns>Fact list.</returns>
    public override List<Fact>? CreateFacts(MAcctSchema as_)
    {
        var facts = new List<Fact>();
        var fact = new Fact(this, as_, Fact.POST_Reservation);
        SetC_Currency_ID(as_.C_Currency_ID);
        //
        // Commitment
        if (as_.IsCreateReservation())
        {
            var total = 0m; //	Env.ZERO
            var pLines = p_lines!;
            for (var i = 0; i < pLines.Length; i++)
            {
                var line = pLines[i];
                var cost = line.GetAmtSource();
                total += cost;
                // Account
                var expense = line.GetAccount(ACCTTYPE_P_Expense, as_);
                //
                //	The fact line is not used, as in Java.
                fact.CreateLine(line, expense, as_.C_Currency_ID, cost, null);
            }

            // Offset
            var offset = GetAccount(Doc.ACCTTYPE_CommitmentOffset, as_);
            if (offset == null)
            {
                p_Error = "@NotFound@ @CommitmentOffset_Acct@";
                log.Log(LogLevel.Severe, p_Error!);
                return null;
            }

            fact.CreateLine(null, offset, GetC_Currency_ID(), null, total);
            facts.Add(fact);
        }

        return facts;
    } //	createFact

    /// <summary>Product cost account type: expense (<c>ProductCost.ACCTTYPE_P_Expense</c> = 2).</summary>
    /// <remarks><c>ProductCost</c> is not ported; the Java constant values are declared here as documented
    /// substitutions (no class is invented).</remarks>
    private const int ACCTTYPE_P_Expense = 2;

    /// <summary>
    /// Returns the accounting-date column of M_Requisition.
    /// </summary>
    /// <returns><c>DateDoc</c>.</returns>
    public static new string GetDateAcctColumnName()
    {
        return X_M_Requisition.COLUMNNAME_DateDoc;
    }
} //	Doc_Requisition
