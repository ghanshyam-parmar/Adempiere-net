using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Acct.Core;
using Compiere.Model.Cost;
using Compiere.Model.Product;
using Compiere.Util;

namespace Compiere.Acct;

/// <summary>
/// Post Inventory Movement Documents.
/// <para>Table: M_Movement (323); Document Types: MMM.</para>
/// Port of <c>org.compiere.acct.Doc_Movement</c> (<c>Doc_Movement.java</c>, 209 lines).
/// </summary>
/// <remarks>
/// <para>Java -&gt; C# substitutions:</para>
/// <list type="bullet">
/// <item><description><c>java.sql.ResultSet</c> -&gt; <see cref="DbDataReader"/>; <c>java.math.BigDecimal</c> -&gt;
/// <see cref="decimal"/>? (costs/quantities) / <see cref="decimal"/> (running total); <c>Env.ZERO</c> -&gt;
/// <c>0m</c>; <c>Env.ONE.negate()</c> -&gt; <c>-1m</c>; <c>negate()</c> -&gt; unary minus.</description></item>
/// <item><description>Java's document model <c>MMovement</c>/<c>MMovementLine</c> is not ported, so the generated
/// <see cref="X_M_Movement"/> header (a <c>PO</c>) supplies <c>MovementDate</c>/<c>Reversal_ID</c>/<c>DocStatus</c>,
/// and the lines are read with a generic <see cref="Query"/> over <see cref="X_M_MovementLine"/> ordered by
/// <c>Line</c> - exactly the query <c>MMovement.getLines(false)</c> runs in Java
/// (<c>M_Movement_ID=? ORDER BY Line</c>). No class is invented.</description></item>
/// <item><description>Java's <c>MTransaction</c> is not ported: the ported generated record
/// <see cref="X_M_Transaction"/> is loaded with the same key (<c>M_Transaction_ID</c>) and its <c>MovementType</c>
/// column is compared with the Java constants <c>MTransaction.MOVEMENTTYPE_MovementFrom</c> ("M-") and
/// <c>MOVEMENTTYPE_MovementTo</c> ("M+"), declared here because the C# generator emits no
/// <c>MOVEMENTTYPE_*</c> constants.</description></item>
/// <item><description><c>ProductCost.ACCTTYPE_P_Asset</c> -&gt; the documented local constant
/// <see cref="ACCTTYPE_P_Asset"/> (<c>ProductCost</c> is not ported).</description></item>
/// <item><description><c>MCostDetail.existsCost(cost)</c> -&gt; <see cref="MCostDetail.ExistsCost"/>,
/// <c>MCostDetail.getTotalCost(cost, as)</c> -&gt; <see cref="MCostDetail.GetTotalCost"/> (returns
/// <see cref="decimal"/>?); the cost-element/cost-type description is built with
/// <see cref="MCostElement.Get"/> and <see cref="MCostDetail.GetM_CostType"/> because the ported
/// <c>MCostDetail</c> exposes no <c>GetM_CostElement()</c>.</description></item>
/// <item><description><c>java.util.ArrayList&lt;Fact&gt;</c> -&gt; <see cref="List{T}"/> of <see cref="Fact"/>; Java's
/// <c>serialVersionUID</c> has no counterpart.</description></item>
/// </list>
/// <para>Base members relied on (ported in parallel into <c>Compiere.Acct.Doc</c>):</para>
/// <list type="bullet">
/// <item><description><c>protected Doc(MAcctSchema[] ass, Type clazz, DbDataReader rs, string? defaultDocumentType,
/// string? trxName)</c>; the document type passed here is <c>DOCTYPE_MatMovement</c>.</description></item>
/// <item><description><c>protected abstract string? LoadDocumentDetails()</c>;
/// <c>public abstract decimal GetBalance()</c>; <c>public abstract List&lt;Fact&gt;? CreateFacts(MAcctSchema as_)</c>
/// (Java's <c>createFacts</c>).</description></item>
/// <item><description><c>protected DocLine[]? p_lines</c>; <c>protected string? p_Error</c>;
/// <c>protected CLogger log</c>.</description></item>
/// <item><description>Constants <c>NO_CURRENCY</c>, <c>DOCTYPE_MatMovement</c>.</description></item>
/// <item><description>Accessors <c>GetPO()</c>, <c>GetCtx()</c>, <c>GetTrxName()</c>, <c>SetC_Currency_ID(int)</c>,
/// <c>SetDateDoc(DateTime?)</c>, <c>SetDateAcct(DateTime?)</c>; the static
/// <c>Doc.GetDateAcctColumnName()</c> hidden by <c>GetDateAcctColumnName()</c>.</description></item>
/// <item><description><c>MAcctSchema.C_Currency_ID</c> (property).</description></item>
/// </list>
/// <para>Peer members relied on (same batch): <see cref="Fact"/> ctor <c>(Doc, MAcctSchema, string?)</c>,
/// <c>POST_Actual</c>; <c>Fact.CreateLine(DocLine?, MAccount?, int, decimal)</c>; <see cref="FactLine"/>
/// <c>SetM_Locator_ID(int)</c>, <c>SetM_Product_ID(int)</c>, <c>SetQty(decimal?)</c>,
/// <c>AddDescription(string?)</c>, <c>UpdateReverseLine(int, int, int, decimal?, decimal?)</c>,
/// <c>GetAcctBalance()</c>; <see cref="DocLine"/> ctor <c>(PO, Doc)</c>, <c>SetQty(decimal?, bool)</c>,
/// <c>SetReversalLine_ID(int)</c>, <c>GetReversalLine_ID()</c>, <c>GetM_Locator_ID()</c>,
/// <c>GetM_LocatorTo_ID()</c>, <c>GetAccount(int, MAcctSchema)</c>,
/// <c>GetCostDetail(MAcctSchema, bool)</c>.</para>
/// <para>Omitted Java members (and why): the private field <c>m_DocStatus</c> is assigned from
/// <c>MMovement.getDocStatus()</c> but never read in Java (only the reversal id is used by the accounting logic); the
/// unused member is omitted so the port has no dead field, and the <c>DocumentStatus</c> requirement is met by the
/// generated record in <c>LoadDocumentDetails</c> only if a subclass needs it. Nothing else is omitted.</para>
/// </remarks>
public class Doc_Movement : Doc
{
    /// <summary>Creates the posting document for a M_Movement record.</summary>
    /// <param name="ass">Accounting schemata.</param>
    /// <param name="rs">Reader positioned on the M_Movement row.</param>
    /// <param name="trxName">Transaction.</param>
    public Doc_Movement(MAcctSchema[] ass, DbDataReader rs, string? trxName)
        : base(ass, typeof(X_M_Movement), rs, DOCTYPE_MatMovement, trxName)
    {
    } //	Doc_Movement

    /// <summary>Reversal document (original voided/reversed document).</summary>
    private int m_Reversal_ID = 0;

    /// <summary>
    /// Load Document Details.
    /// </summary>
    /// <returns>Error message or <see langword="null"/>.</returns>
    protected override string? LoadDocumentDetails()
    {
        SetC_Currency_ID(NO_CURRENCY);
        var move = (X_M_Movement)GetPO();
        SetDateDoc(move.MovementDate);
        SetDateAcct(move.MovementDate);
        m_Reversal_ID = move.Reversal_ID; //	store original (voided/reversed) document
        //	Contained Objects
        var lines = LoadLines(move);
        p_lines = lines;
        log.Fine("Lines=" + lines.Length);
        return null;
    } //	loadDocumentDetails

    /// <summary>
    /// Load Invoice Line.
    /// </summary>
    /// <param name="move">Movement.</param>
    /// <returns>Document lines.</returns>
    private DocLine[] LoadLines(X_M_Movement move)
    {
        var list = new List<DocLine>();
        var lines = new Query(GetCtx(), X_M_MovementLine.Table_Name, "M_Movement_ID=?", GetTrxName())
            .SetParameters(move.M_Movement_ID)
            .SetOrderBy(X_M_MovementLine.COLUMNNAME_Line)
            .List<X_M_MovementLine>();
        for (var i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            var docLine = new DocLine(line, this);
            docLine.SetQty(line.MovementQty, false);
            docLine.SetReversalLine_ID(line.ReversalLine_ID);
            log.Fine(docLine.ToString());
            list.Add(docLine);
        }

        //	Return Array
        var dls = new DocLine[list.Count];
        list.CopyTo(dls);
        return dls;
    } //	loadLines

    /// <summary>
    /// Get Balance.
    /// </summary>
    /// <returns>Balance (ZERO) - always balanced.</returns>
    public override decimal GetBalance()
    {
        var retValue = 0m; //	Env.ZERO
        return retValue;
    } //	getBalance

    /// <summary>
    /// Create Facts (the accounting logic) for MMM.
    /// <code>
    /// Movement
    ///     Inventory       DR      CR
    ///     InventoryTo     DR      CR
    /// </code>
    /// </summary>
    /// <param name="as_">Accounting schema.</param>
    /// <returns>Fact list.</returns>
    public override List<Fact>? CreateFacts(MAcctSchema as_)
    {
        //  create Fact Header
        var fact = new Fact(this, as_, Fact.POST_Actual);
        SetC_Currency_ID(as_.C_Currency_ID);

        //  Line pointers
        FactLine? dr = null;
        FactLine? cr = null;

        var pLines = p_lines!;
        for (var i = 0; i < pLines.Length; i++)
        {
            var line = pLines[i];
            var costs = 0m; //	Env.ZERO
            foreach (var cost in line.GetCostDetail(as_, false))
            {
                if (!MCostDetail.ExistsCost(cost))
                {
                    continue;
                }

                //	get costing method for product
                var description = GetCostDescription(cost);

                costs = MCostDetail.GetTotalCost(cost, as_) ?? 0m;

                var trx = new X_M_Transaction(GetCtx(), cost.M_Transaction_ID, GetTrxName());
                if (MOVEMENTTYPE_MovementFrom.Equals(trx.MovementType, StringComparison.Ordinal))
                {
                    //  ** Inventory       DR      CR
                    dr = fact.CreateLine(line,
                        line.GetAccount(ACCTTYPE_P_Asset, as_),
                        as_.C_Currency_ID, -costs); //	from (-) CR
                    if (dr == null)
                    {
                        continue;
                    }

                    dr.SetM_Locator_ID(line.GetM_Locator_ID());
                    dr.AddDescription(description);
                    dr.SetM_Product_ID(cost.M_Product_ID);
                    dr.SetQty(-(cost.Qty ?? 0m)); //	outgoing
                    if (m_Reversal_ID != 0 && line.GetReversalLine_ID() != 0)
                    {
                        //	Set AmtAcctDr from Original Movement
                        if (!dr.UpdateReverseLine(X_M_Movement.Table_ID,
                                m_Reversal_ID, line.GetReversalLine_ID(), -(cost.Qty ?? 0m), -1m))
                        {
                            p_Error = "Original Inventory Move not posted yet";
                            return null;
                        }
                    }

                    continue;
                }

                if (MOVEMENTTYPE_MovementTo.Equals(trx.MovementType, StringComparison.Ordinal))
                {
                    //  ** InventoryTo     DR      CR
                    cr = fact.CreateLine(line,
                        line.GetAccount(ACCTTYPE_P_Asset, as_),
                        as_.C_Currency_ID, costs); //	to (+) DR
                    if (cr == null)
                    {
                        continue;
                    }

                    cr.SetM_Locator_ID(line.GetM_LocatorTo_ID());
                    cr.AddDescription(description);
                    cr.SetM_Product_ID(cost.M_Product_ID);
                    cr.SetQty(cost.Qty);
                    if (m_Reversal_ID != 0 && line.GetReversalLine_ID() != 0)
                    {
                        //	Set AmtAcctCr from Original Movement
                        if (!cr.UpdateReverseLine(X_M_Movement.Table_ID, m_Reversal_ID,
                                line.GetReversalLine_ID(), cost.Qty, -1m))
                        {
                            p_Error = "Original Inventory Move not posted yet";
                            return null;
                        }

                        costs = cr.GetAcctBalance(); //	get original cost
                    }
                }
            }
        }

        //
        var facts = new List<Fact>();
        facts.Add(fact);
        return facts;
    } //	createFact

    /// <summary>
    /// Builds the Java description <c>cost.getM_CostElement().getName() + " " + cost.getM_CostType().getName()</c>.
    /// </summary>
    /// <param name="cost">Cost detail.</param>
    /// <returns>Cost element name and cost type name.</returns>
    private static string GetCostDescription(MCostDetail cost)
    {
        var costElement = MCostElement.Get(cost.GetCtx(), cost.M_CostElement_ID);
        var costType = cost.GetM_CostType();
        return costElement.Name + " " + costType.Name;
    }

    /// <summary>
    /// Returns the accounting-date column of M_Movement.
    /// </summary>
    /// <returns><c>MovementDate</c>.</returns>
    public static new string GetDateAcctColumnName()
    {
        return X_M_Movement.COLUMNNAME_MovementDate;
    }

    /// <summary>Movement type "Movement From" (<c>MTransaction.MOVEMENTTYPE_MovementFrom</c> = "M-").</summary>
    private const string MOVEMENTTYPE_MovementFrom = "M-";

    /// <summary>Movement type "Movement To" (<c>MTransaction.MOVEMENTTYPE_MovementTo</c> = "M+").</summary>
    private const string MOVEMENTTYPE_MovementTo = "M+";

    /// <summary>Product cost account type: asset (<c>ProductCost.ACCTTYPE_P_Asset</c> = 3).</summary>
    /// <remarks><c>ProductCost</c> is not ported; the Java constant value is declared here as a documented
    /// substitution (no class is invented).</remarks>
    private const int ACCTTYPE_P_Asset = 3;
} //	Doc_Movement
