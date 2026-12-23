using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Acct.Core;
using Compiere.Model.Cost;
using Compiere.Model.Product;
using Compiere.Util;

namespace Compiere.Acct;

/// <summary>
/// Post Inventory Documents.
/// <para>Table: M_Inventory (321); Document Types: MMI.</para>
/// Port of <c>org.compiere.acct.Doc_Inventory</c> (<c>Doc_Inventory.java</c>, 249 lines).
/// </summary>
/// <remarks>
/// <para>Java -&gt; C# substitutions:</para>
/// <list type="bullet">
/// <item><description><c>java.sql.ResultSet</c> -&gt; <see cref="DbDataReader"/>; <c>java.math.BigDecimal</c> -&gt;
/// <see cref="decimal"/>? (costs/quantities) / <see cref="decimal"/> (running total); <c>Env.ZERO</c> -&gt;
/// <c>0m</c>; <c>Env.ONE.negate()</c> -&gt; <c>-1m</c>; <c>compareTo(...) == 0</c> -&gt; <c>==</c>,
/// <c>signum()</c> -&gt; comparison with <c>0m</c>, <c>negate()</c> -&gt; unary minus.</description></item>
/// <item><description>Java's document model <c>MInventory</c>/<c>MInventoryLine</c> is not ported, so the generated
/// <see cref="X_M_Inventory"/> header (a <c>PO</c>) supplies <c>MovementDate</c>/<c>Reversal_ID</c>/<c>DocStatus</c>,
/// and the lines are read with a generic <see cref="Query"/> over <see cref="X_M_InventoryLine"/> ordered by
/// <c>Line</c> - exactly the query <c>MInventory.getLines(false)</c> runs in Java
/// (<c>M_Inventory_ID=? ORDER BY Line</c>). No class is invented.</description></item>
/// <item><description><c>MInventory.DOCSTATUS_Reversed</c> is not emitted by the C# generator, so the Java value
/// <c>"RE"</c> is declared here (see <see cref="DOCSTATUS_Reversed"/>).</description></item>
/// <item><description><c>ProductCost.ACCTTYPE_P_Asset</c> -&gt; the documented local constant
/// <see cref="ACCTTYPE_P_Asset"/> (the <c>ProductCost</c> class is not ported; the Java values are 1..23).</description></item>
/// <item><description><c>MCostDetail.existsCost(cost)</c> -&gt; <see cref="MCostDetail.ExistsCost"/>,
/// <c>MCostDetail.getTotalCost(cost, as)</c> -&gt; <see cref="MCostDetail.GetTotalCost"/> (returns
/// <see cref="decimal"/>?). <c>cost.getM_CostElement().getName() + " " + cost.getM_CostType().getName()</c> is
/// reproduced through the ported generated records: <see cref="MCostElement.Get"/> for the element name (the ported
/// <c>MCostDetail</c> exposes no <c>GetM_CostElement()</c>) and <see cref="MCostDetail.GetM_CostType"/> for the cost
/// type name.</description></item>
/// <item><description><c>java.util.ArrayList&lt;Fact&gt;</c> -&gt; <see cref="List{T}"/> of <see cref="Fact"/>; Java's
/// <c>serialVersionUID</c> has no counterpart.</description></item>
/// </list>
/// <para>Base members relied on (ported in parallel into <c>Compiere.Acct.Doc</c>):</para>
/// <list type="bullet">
/// <item><description><c>protected Doc(MAcctSchema[] ass, Type clazz, DbDataReader rs, string? defaultDocumentType,
/// string? trxName)</c>; the document type passed here is <c>DOCTYPE_MatInventory</c>.</description></item>
/// <item><description><c>protected abstract string? LoadDocumentDetails()</c>;
/// <c>public abstract decimal GetBalance()</c>; <c>public abstract List&lt;Fact&gt;? CreateFacts(MAcctSchema as_)</c>
/// (Java's <c>createFacts</c>).</description></item>
/// <item><description><c>protected DocLine[]? p_lines</c>; <c>protected string? p_Error</c>;
/// <c>protected CLogger log</c>.</description></item>
/// <item><description>Constants <c>NO_CURRENCY</c>, <c>DOCTYPE_MatInventory</c>,
/// <c>ACCTTYPE_InvDifferences</c>.</description></item>
/// <item><description>Accessors <c>GetPO()</c>, <c>GetCtx()</c>, <c>GetTrxName()</c>, <c>SetC_Currency_ID(int)</c>,
/// <c>SetDateDoc(DateTime?)</c>, <c>SetDateAcct(DateTime?)</c>, <c>GetAccount(int, MAcctSchema)</c>; the static
/// <c>Doc.GetDateAcctColumnName()</c> hidden by <c>GetDateAcctColumnName()</c>.</description></item>
/// <item><description><c>MAcctSchema.C_Currency_ID</c> (property).</description></item>
/// </list>
/// <para>Peer members relied on (same batch): <see cref="Fact"/> ctor <c>(Doc, MAcctSchema, string?)</c>,
/// <c>POST_Actual</c>; <c>Fact.CreateLine(DocLine?, MAccount?, int, decimal)</c>; <see cref="FactLine"/>
/// <c>SetM_Locator_ID(int)</c>, <c>SetM_Product_ID(int)</c>, <c>SetQty(decimal?)</c>,
/// <c>SetAD_Org_ID(int)</c>, <c>AddDescription(string?)</c>, <c>UpdateReverseLine(int, int, int, decimal?,
/// decimal?)</c>, <c>GetAcctBalance()</c>; <see cref="DocLine"/> ctor <c>(PO, Doc)</c>,
/// <c>SetQty(decimal?, bool)</c>, <c>GetQty()</c>, <c>SetReversalLine_ID(int)</c>,
/// <c>GetReversalLine_ID()</c>, <c>GetM_Locator_ID()</c>, <c>GetC_Charge_ID()</c>, <c>GetAD_Org_ID()</c>,
/// <c>GetChargeAccount(MAcctSchema, decimal?)</c>, <c>GetAccount(int, MAcctSchema)</c>,
/// <c>GetCostDetail(MAcctSchema, bool)</c>.</para>
/// <para>Omitted Java members (and why): the trailing block of <c>createFacts</c> that tests
/// <c>if (total == null || total.signum() == 0)</c> is commented out in Java and stays commented out here (it is dead
/// code, not a member); nothing else is omitted.</para>
/// </remarks>
public class Doc_Inventory : Doc
{
    /// <summary>Creates the posting document for a M_Inventory record.</summary>
    /// <param name="ass">Accounting schemata.</param>
    /// <param name="rs">Reader positioned on the M_Inventory row.</param>
    /// <param name="trxName">Transaction.</param>
    public Doc_Inventory(MAcctSchema[] ass, DbDataReader rs, string? trxName)
        : base(ass, typeof(X_M_Inventory), rs, DOCTYPE_MatInventory, trxName)
    {
    } //	Doc_Inventory

    /// <summary>Reversal document (original voided/reversed document).</summary>
    private int m_Reversal_ID = 0;

    /// <summary>Document Status.</summary>
    private string? m_DocStatus = "";

    /// <summary>
    /// Load Document Details.
    /// </summary>
    /// <returns>Error message or <see langword="null"/>.</returns>
    protected override string? LoadDocumentDetails()
    {
        SetC_Currency_ID(NO_CURRENCY);
        var inventory = (X_M_Inventory)GetPO();
        SetDateDoc(inventory.MovementDate);
        SetDateAcct(inventory.MovementDate);
        m_Reversal_ID = inventory.Reversal_ID; //	store original (voided/reversed) document
        m_DocStatus = inventory.DocStatus;
        //	Contained Objects
        var lines = LoadLines(inventory);
        p_lines = lines;
        log.Fine("Lines=" + lines.Length);
        return null;
    } //	loadDocumentDetails

    /// <summary>
    /// Load Invoice Line.
    /// </summary>
    /// <param name="inventory">Inventory.</param>
    /// <returns>DocLine array.</returns>
    private DocLine[] LoadLines(X_M_Inventory inventory)
    {
        var list = new List<DocLine>();
        var lines = new Query(GetCtx(), X_M_InventoryLine.Table_Name, "M_Inventory_ID=?", GetTrxName())
            .SetParameters(inventory.M_Inventory_ID)
            .SetOrderBy(X_M_InventoryLine.COLUMNNAME_Line)
            .List<X_M_InventoryLine>();
        for (var i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            //	nothing to post
            if ((line.QtyBook ?? 0m) == (line.QtyCount ?? 0m)
                && (line.QtyInternalUse ?? 0m) == 0m)
            {
                continue;
            }
            //
            var docLine = new DocLine(line, this);
            var qty = line.QtyInternalUse ?? 0m;
            if (qty != 0m)
            {
                qty = -qty; //	Internal Use entered positive
            }
            else
            {
                var qtyBook = line.QtyBook ?? 0m;
                var qtyCount = line.QtyCount ?? 0m;
                qty = qtyCount - qtyBook;
            }

            docLine.SetQty(qty, false); // -5 => -5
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
    /// <returns>Zero (always balanced).</returns>
    public override decimal GetBalance()
    {
        var retValue = 0m; //	Env.ZERO
        return retValue;
    } //	getBalance

    /// <summary>
    /// Create Facts (the accounting logic) for MMI.
    /// <code>
    /// Inventory
    ///     Inventory       DR      CR
    ///     InventoryDiff   DR      CR   (or Charge)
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
        var total = 0m; //	Env.ZERO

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

                if ((line.GetQty() ?? 0m) < 0m)
                {
                    costs = -(MCostDetail.GetTotalCost(cost, as_) ?? 0m);
                }
                else
                {
                    costs = MCostDetail.GetTotalCost(cost, as_) ?? 0m;
                }

                total += costs;

                //  Inventory       DR      CR
                dr = fact.CreateLine(line,
                    line.GetAccount(ACCTTYPE_P_Asset, as_),
                    as_.C_Currency_ID, costs);
                //  may be zero difference - no line created.
                if (dr == null)
                {
                    continue;
                }

                dr.SetM_Locator_ID(line.GetM_Locator_ID());
                dr.AddDescription(description);
                dr.SetM_Product_ID(cost.M_Product_ID);
                dr.SetQty(cost.Qty);
                if (m_Reversal_ID != 0 && line.GetReversalLine_ID() != 0)
                {
                    //	Set AmtAcctDr from Original Phys.Inventory
                    if (!dr.UpdateReverseLine(X_M_Inventory.Table_ID,
                            m_Reversal_ID, line.GetReversalLine_ID(), cost.Qty, -1m))
                    {
                        p_Error = "Original Physical Inventory not posted yet";
                        return null;
                    }
                }

                //  InventoryDiff   DR      CR
                //	or Charge
                MAccount? invDiff;
                if (string.Equals(m_DocStatus, DOCSTATUS_Reversed, StringComparison.Ordinal)
                    && m_Reversal_ID != 0
                    && line.GetReversalLine_ID() != 0
                    && line.GetC_Charge_ID() != 0)
                {
                    invDiff = line.GetChargeAccount(as_, costs);
                }
                else
                {
                    invDiff = line.GetChargeAccount(as_, -costs);
                }

                invDiff ??= GetAccount(Doc.ACCTTYPE_InvDifferences, as_);
                cr = fact.CreateLine(line, invDiff,
                    as_.C_Currency_ID, -costs);
                if (cr == null)
                {
                    continue;
                }

                cr.SetM_Locator_ID(line.GetM_Locator_ID());
                cr.SetM_Product_ID(cost.M_Product_ID);
                cr.SetQty(-(cost.Qty ?? 0m));
                if (line.GetC_Charge_ID() != 0) //	explicit overwrite for charge
                {
                    cr.SetAD_Org_ID(line.GetAD_Org_ID());
                }

                if (m_Reversal_ID != 0 && line.GetReversalLine_ID() != 0)
                {
                    //	Set AmtAcctCr from Original Phys.Inventory
                    if (!cr.UpdateReverseLine(X_M_Inventory.Table_ID,
                            m_Reversal_ID, line.GetReversalLine_ID(), -(cost.Qty ?? 0m), -1m))
                    {
                        p_Error = "Original Physical Inventory not posted yet";
                        return null;
                    }

                    costs = cr.GetAcctBalance(); //	get original cost
                }

                /*if (total == null || total.signum() == 0)
                {
                    p_Error = "No Costs for " + line.getProduct().getName();
                    return null;
                }*/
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
    /// Returns the accounting-date column of M_Inventory.
    /// </summary>
    /// <returns><c>MovementDate</c>.</returns>
    public static new string GetDateAcctColumnName()
    {
        return X_M_Inventory.COLUMNNAME_MovementDate;
    }

    /// <summary>Document status "Reversed" (<c>MInventory.DOCSTATUS_Reversed</c> = "RE").</summary>
    /// <remarks>The generated C# <see cref="X_M_Inventory"/> does not emit the Java <c>DOCSTATUS_*</c> constants; the
    /// value is taken from the Java generated model.</remarks>
    private const string DOCSTATUS_Reversed = "RE";

    /// <summary>Product cost account type: asset (<c>ProductCost.ACCTTYPE_P_Asset</c> = 3).</summary>
    /// <remarks><c>ProductCost</c> is not ported; the Java constant value is declared here as a documented
    /// substitution (no class is invented).</remarks>
    private const int ACCTTYPE_P_Asset = 3;
} //	Doc_Inventory
