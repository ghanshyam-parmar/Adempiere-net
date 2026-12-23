using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Acct.Core;
using Compiere.Model.Cost;
using Compiere.Model.Documents;
using Compiere.Model.Product;
using Compiere.Util;

namespace Compiere.Acct;

/// <summary>
/// Post Shipment/Receipt Documents.
/// <para>Table: M_InOut (319); Document Types: MMS, MMR.</para>
/// Port of <c>org.compiere.acct.Doc_InOut</c> (<c>Doc_InOut.java</c>, 560 lines).
/// </summary>
/// <remarks>
/// <para>Java -&gt; C# substitutions:</para>
/// <list type="bullet">
/// <item><description><c>java.sql.ResultSet</c> -&gt; <see cref="DbDataReader"/>; <c>java.math.BigDecimal</c> -&gt;
/// <see cref="decimal"/>? (costs) / <see cref="decimal"/> (running total); <c>Env.ZERO</c> -&gt; <c>0m</c>;
/// <c>Env.ONE.negate()</c> -&gt; <c>-1m</c>; <c>negate()</c> -&gt; unary minus; <c>signum()</c> -&gt; comparison with
/// <c>0m</c>.</description></item>
/// <item><description><c>MInOut.getMovementDate()/getReversal_ID()/getLines(false)</c> are the ported
/// <see cref="MInOut.MovementDate"/>, <see cref="MInOut.GetReversal_ID"/> and
/// <see cref="MInOut.GetLines(bool)"/>; <c>MInOutLine.isDescription()/getMovementQty()/isReversalParent()/
/// getReversalLine_ID()/getC_OrderLine_ID()</c> are the generated <c>IsDescription</c> flag (a "Y"/"N" string, as flag
/// columns are strings in the port), <c>GetMovementQty()</c>, <c>IsReversalParent()</c>,
/// <c>GetReversalLine_ID()</c> and the generated <c>C_OrderLine_ID</c> property.</description></item>
/// <item><description><c>DB.getSQLValueEx(trxName, sql, new Object[]{ id })</c> -&gt;
/// <see cref="DB.GetSQLValueEx"/>.</description></item>
/// <item><description><c>ProductCost.ACCTTYPE_P_*</c> -&gt; the documented local constants at the end of this class
/// (<c>ProductCost</c> is not ported; the Java values are 1..23).</description></item>
/// <item><description><c>MCostDetail.existsCost/getTotalCost</c> -&gt; <see cref="MCostDetail.ExistsCost"/> /
/// <see cref="MCostDetail.GetTotalCost"/>; <c>cost.getM_CostElement().getName() + " " +
/// cost.getM_CostType().getName()</c> is reproduced with <see cref="MCostElement.Get"/> and
/// <see cref="MCostDetail.GetM_CostType"/> because the ported <c>MCostDetail</c> exposes no
/// <c>GetM_CostElement()</c>. <c>cost.setProcessed(true)/saveEx()</c> -&gt; the generated flag property write
/// (<c>cost.Processed = "Y"</c>) and <see cref="Compiere.Model.PO.SaveEx()"/>.</description></item>
/// <item><description><c>MProduct.isService()</c> -&gt; <see cref="MProduct.IsService"/>; <c>getDocumentType()</c>
/// -&gt; <see cref="Doc.GetDocumentType"/>; <c>Level.WARNING/SEVERE</c> -&gt; <see cref="LogLevel.Warning"/>/
/// <see cref="LogLevel.Severe"/>; <c>ArrayList&lt;Fact&gt;</c> -&gt; <see cref="List{T}"/>. Java's
/// <c>serialVersionUID</c> has no counterpart.</description></item>
/// </list>
/// <para>Base members relied on (ported in parallel into <c>Compiere.Acct.Doc</c>):</para>
/// <list type="bullet">
/// <item><description><c>protected Doc(MAcctSchema[] ass, Type clazz, DbDataReader rs, string? defaultDocumentType,
/// string? trxName)</c>; the document type is passed as <see langword="null"/> (taken from
/// C_DocType).</description></item>
/// <item><description><c>protected abstract string? LoadDocumentDetails()</c>;
/// <c>public abstract decimal GetBalance()</c>; <c>public abstract List&lt;Fact&gt;? CreateFacts(MAcctSchema as_)</c>
/// (Java's <c>createFacts</c>).</description></item>
/// <item><description><c>protected DocLine[]? p_lines</c>; <c>protected string? p_Error</c>;
/// <c>protected CLogger log</c>.</description></item>
/// <item><description>Constants <c>NO_CURRENCY</c>, <c>DOCTYPE_MatShipment</c>, <c>DOCTYPE_MatReceipt</c>,
/// <c>ACCTTYPE_NotInvoicedReceipts</c>.</description></item>
/// <item><description>Accessors <c>GetPO()</c>, <c>GetTrxName()</c>, <c>GetDocumentType()</c>, <c>IsSOTrx()</c>,
/// <c>SetC_Currency_ID(int)</c>, <c>SetDateDoc(DateTime?)</c>, <c>GetC_BPartner_Location_ID()</c>,
/// <c>GetAccount(int, MAcctSchema)</c>.</description></item>
/// <item><description><c>MAcctSchema.C_Currency_ID</c> (property), <c>IsAccrual</c> (a "Y"/"N" string property, so Java's
/// <c>isAccrual()</c> becomes <c>"Y".Equals(as_.IsAccrual, StringComparison.Ordinal)</c>) and
/// <c>IsCreateSOCommitment()</c>.</description></item>
/// </list>
/// <para>Peer members relied on (same batch): <see cref="Fact"/> ctor <c>(Doc, MAcctSchema, string?)</c>,
/// <c>POST_Actual</c>; <c>Fact.CreateLine(DocLine?, MAccount?, int, decimal?, decimal?)</c>; <see cref="FactLine"/>
/// <c>SetM_Locator_ID(int)</c>, <c>SetM_Product_ID(int)</c>, <c>SetQty(decimal?)</c>, <c>SetAD_Org_ID(int)</c>,
/// <c>SetLocationFromLocator(int, bool)</c>, <c>SetLocationFromBPartner(int, bool)</c>,
/// <c>AddDescription(string?)</c>, <c>UpdateReverseLine(int, int, int, decimal?, decimal?)</c>,
/// <c>GetAcctBalance()</c>; <see cref="DocLine"/> ctor <c>(PO, Doc)</c>, <c>SetQty(decimal?, bool)</c>,
/// <c>GetQty()</c>, <c>SetReversalLine_ID(int)</c>, <c>GetReversalLine_ID()</c>,
/// <c>SetPP_Cost_Collector_ID(int)</c>, <c>GetPP_Cost_Collector_ID()</c>, <c>GetM_Product_ID()</c>,
/// <c>GetM_Locator_ID()</c>, <c>GetOrder_Org_ID()</c>, <c>GetProduct()</c>,
/// <c>GetAccount(int, MAcctSchema)</c>, <c>GetCostDetail(MAcctSchema, bool)</c>.</para>
/// <para>Peer members relied on (same batch, beyond <see cref="Fact"/>/<see cref="FactLine"/>/<see cref="DocLine"/>):
/// <c>Doc_Order.GetCommitmentSalesRelease(MAcctSchema, Doc, decimal?, int, decimal?)</c> (Java
/// <c>Doc_Order.getCommitmentSalesRelease</c>; it is <c>internal static</c> in the sibling port exactly so this class
/// can call it) - used by the Sales-Shipment commitment-release block.</para>
/// <para>Omitted Java members (and why): none.</para>
/// </remarks>
public class Doc_InOut : Doc
{
    /// <summary>Creates the posting document for a M_InOut record.</summary>
    /// <param name="ass">Accounting schemata.</param>
    /// <param name="rs">Reader positioned on the M_InOut row.</param>
    /// <param name="trxName">Transaction.</param>
    public Doc_InOut(MAcctSchema[] ass, DbDataReader rs, string? trxName)
        : base(ass, typeof(MInOut), rs, null, trxName)
    {
    } //	DocInOut

    /// <summary>Reversal document (original voided/reversed document).</summary>
    private int m_Reversal_ID = 0;

    /// <summary>
    /// Load Document Details.
    /// </summary>
    /// <returns>Error message or <see langword="null"/>.</returns>
    protected override string? LoadDocumentDetails()
    {
        SetC_Currency_ID(NO_CURRENCY);
        var inout = (MInOut)GetPO();
        SetDateDoc(inout.MovementDate);
        m_Reversal_ID = inout.GetReversal_ID(); //	store original (voided/reversed) document
        //	Contained Objects
        var lines = LoadLines(inout);
        p_lines = lines;
        log.Fine("Lines=" + lines.Length);
        return null;
    } //	loadDocumentDetails

    /// <summary>
    /// Load InOut Line.
    /// </summary>
    /// <param name="inout">Shipment/receipt.</param>
    /// <returns>DocLine array.</returns>
    private DocLine[] LoadLines(MInOut inout)
    {
        var list = new List<DocLine>();
        var lines = inout.GetLines(false);
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            if ("Y".Equals(line.IsDescription, StringComparison.Ordinal))
            {
                log.Finer("Ignored: " + line);
                continue;
            }

            var docLine = new DocLine(line, this);
            var qty = line.GetMovementQty();
            if (!line.IsReversalParent())
            {
                docLine.SetReversalLine_ID(line.GetReversalLine_ID());
            }

            docLine.SetQty(qty,
                !GetDocumentType()!.Equals(DOCTYPE_MatShipment, StringComparison.Ordinal)); //  sets Trx and Storage Qty

            //Define if Outside Processing
            const string sql =
                "SELECT PP_Cost_Collector_ID  FROM C_OrderLine WHERE C_OrderLine_ID=? AND PP_Cost_Collector_ID IS NOT NULL";
            var ppCostCollectorId = DB.GetSQLValueEx(GetTrxName(), sql, line.C_OrderLine_ID);
            docLine.SetPP_Cost_Collector_ID(ppCostCollectorId);
            //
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
    /// Validate Line for product.
    /// </summary>
    /// <param name="docLine">Document line.</param>
    /// <returns><see langword="true"/> when the line has a product and a non-zero quantity.</returns>
    private bool IsValidLine(DocLine docLine)
    {
        return docLine.GetM_Product_ID() > 0 && (docLine.GetQty() ?? 0m) != 0m;
    }

    /// <summary>
    /// Create Facts (the accounting logic) for MMS, MMR.
    /// <code>
    /// Shipment
    ///     CoGS (RevOrg)   DR
    ///     Inventory               CR
    /// Shipment of Project Issue
    ///     CoGS            DR
    ///     Project                 CR
    /// Receipt
    ///     Inventory       DR
    ///     NotInvoicedReceipt      CR
    /// </code>
    /// </summary>
    /// <param name="as_">Accounting schema.</param>
    /// <returns>Fact list.</returns>
    public override List<Fact>? CreateFacts(MAcctSchema as_)
    {
        //
        var facts = new List<Fact>();
        //  create Fact Header
        var fact = new Fact(this, as_, Fact.POST_Actual);
        SetC_Currency_ID(as_.C_Currency_ID);

        //  Line pointers
        FactLine? dr = null;
        FactLine? cr = null;

        var pLines = p_lines!;

        //  *** Sales - Shipment
        if (GetDocumentType()!.Equals(DOCTYPE_MatShipment, StringComparison.Ordinal) && IsSOTrx())
        {
            var total = 0m; //	Env.ZERO
            for (var i = 0; i < pLines.Length; i++)
            {
                var line = pLines[i];
                if (!IsValidLine(line))
                {
                    continue;
                }

                decimal? costs = null;
                foreach (var cost in line.GetCostDetail(as_, false))
                {
                    if (!MCostDetail.ExistsCost(cost))
                    {
                        continue;
                    }

                    costs = MCostDetail.GetTotalCost(cost, as_);
                    total += costs ?? 0m;

                    //	get costing method for product
                    var description = GetCostDescription(cost);

                    //  CoGS            DR
                    dr = fact.CreateLine(line,
                        line.GetAccount(ACCTTYPE_P_Cogs, as_),
                        as_.C_Currency_ID, costs, null);
                    if (dr == null)
                    {
                        p_Error = "FactLine DR not created: " + line;
                        log.Log(LogLevel.Warning, p_Error!);
                        return null;
                    }

                    dr.SetM_Locator_ID(line.GetM_Locator_ID());
                    dr.SetLocationFromLocator(line.GetM_Locator_ID(), true); //  from Loc
                    dr.SetLocationFromBPartner(GetC_BPartner_Location_ID(), false); //  to Loc
                    dr.SetAD_Org_ID(line.GetOrder_Org_ID()); //	Revenue X-Org
                    dr.SetM_Product_ID(cost.M_Product_ID);
                    dr.SetQty(-(cost.Qty ?? 0m));
                    dr.AddDescription(description);
                    if (m_Reversal_ID != 0 && line.GetReversalLine_ID() != 0)
                    {
                        //	Set AmtAcctDr from Original Shipment/Receipt
                        if (!dr.UpdateReverseLine(X_M_InOut.Table_ID,
                                m_Reversal_ID, line.GetReversalLine_ID(), -(cost.Qty ?? 0m), -1m))
                        {
                            p_Error = "Original Shipment/Receipt not posted yet";
                            return null;
                        }
                    }

                    //  Inventory               CR
                    cr = fact.CreateLine(line,
                        line.GetAccount(ACCTTYPE_P_Asset, as_),
                        as_.C_Currency_ID, null, costs);
                    if (cr == null)
                    {
                        p_Error = "FactLine CR not created: " + line;
                        log.Log(LogLevel.Warning, p_Error!);
                        return null;
                    }

                    cr.SetM_Locator_ID(line.GetM_Locator_ID());
                    cr.SetLocationFromLocator(line.GetM_Locator_ID(), true); // from Loc
                    cr.SetLocationFromBPartner(GetC_BPartner_Location_ID(), false); // to Loc
                    cr.AddDescription(description);
                    cr.SetM_Product_ID(cost.M_Product_ID);
                    cr.SetQty(cost.Qty);
                    if (m_Reversal_ID != 0 && line.GetReversalLine_ID() != 0)
                    {
                        //	Set AmtAcctCr from Original Shipment/Receipt
                        if (!cr.UpdateReverseLine(X_M_InOut.Table_ID,
                                m_Reversal_ID, line.GetReversalLine_ID(), cost.Qty, -1m))
                        {
                            p_Error = "Original Shipment/Receipt not posted yet";
                            return null;
                        }

                        costs = cr.GetAcctBalance(); //	get original cost
                    }
                } // costing elements
            } //	for all lines

            /** Commitment release										****/
            if ("Y".Equals(as_.IsAccrual, StringComparison.Ordinal) && as_.IsCreateSOCommitment())
            {
                for (var i = 0; i < pLines.Length; i++)
                {
                    var line = pLines[i];
                    var multiplier = 1m; //	Env.ONE
                    if (m_Reversal_ID != 0 && m_Reversal_ID < Get_ID())
                    {
                        multiplier = -multiplier;
                    }

                    var factcomm = Doc_Order.GetCommitmentSalesRelease(as_, this,
                        line.GetQty(), line.GetID(), multiplier);
                    if (factcomm != null)
                    {
                        facts.Add(factcomm);
                    }
                }
            } //	Commitment
        } //	Shipment

        //	  *** Sales - Return
        else if (GetDocumentType()!.Equals(DOCTYPE_MatReceipt, StringComparison.Ordinal) && IsSOTrx())
        {
            var total = 0m; //	Env.ZERO
            for (var i = 0; i < pLines.Length; i++)
            {
                var line = pLines[i];
                if (!IsValidLine(line))
                {
                    continue;
                }

                decimal? costs = null;
                foreach (var cost in line.GetCostDetail(as_, false))
                {
                    if (!MCostDetail.ExistsCost(cost))
                    {
                        continue;
                    }

                    costs = MCostDetail.GetTotalCost(cost, as_);

                    total += costs ?? 0m;

                    var description = GetCostDescription(cost);

                    //  Inventory               DR
                    dr = fact.CreateLine(line,
                        line.GetAccount(ACCTTYPE_P_Asset, as_),
                        as_.C_Currency_ID, costs, null);
                    if (dr == null)
                    {
                        p_Error = "FactLine DR not created: " + line;
                        log.Log(LogLevel.Warning, p_Error!);
                        return null;
                    }

                    dr.SetM_Locator_ID(line.GetM_Locator_ID());
                    dr.SetLocationFromLocator(line.GetM_Locator_ID(), true); // from Loc
                    dr.SetLocationFromBPartner(GetC_BPartner_Location_ID(), false); // to Loc
                    dr.SetM_Product_ID(cost.M_Product_ID);
                    dr.SetQty(cost.Qty);
                    dr.AddDescription(description);
                    if (m_Reversal_ID != 0 && line.GetReversalLine_ID() != 0)
                    {
                        //	Set AmtAcctDr from Original Shipment/Receipt
                        if (!dr.UpdateReverseLine(X_M_InOut.Table_ID,
                                m_Reversal_ID, line.GetReversalLine_ID(), cost.Qty, -1m))
                        {
                            p_Error = "Original Shipment/Receipt not posted yet";
                            return null;
                        }

                        costs = dr.GetAcctBalance(); //	get original cost
                    }

                    //  CoGS            CR
                    cr = fact.CreateLine(line,
                        line.GetAccount(ACCTTYPE_P_Cogs, as_),
                        as_.C_Currency_ID, null, costs);
                    if (cr == null)
                    {
                        p_Error = "FactLine CR not created: " + line;
                        log.Log(LogLevel.Warning, p_Error!);
                        return null;
                    }

                    cr.SetM_Locator_ID(line.GetM_Locator_ID());
                    cr.SetLocationFromLocator(line.GetM_Locator_ID(), true); //  from Loc
                    cr.SetLocationFromBPartner(GetC_BPartner_Location_ID(), false); //  to Loc
                    cr.SetAD_Org_ID(line.GetOrder_Org_ID()); //	Revenue X-Org
                    cr.SetM_Product_ID(cost.M_Product_ID);
                    cr.SetQty(-(cost.Qty ?? 0m));
                    cr.AddDescription(description);
                    if (m_Reversal_ID != 0 && line.GetReversalLine_ID() != 0)
                    {
                        //	Set AmtAcctCr from Original Shipment/Receipt
                        if (!cr.UpdateReverseLine(X_M_InOut.Table_ID,
                                m_Reversal_ID, line.GetReversalLine_ID(), -(cost.Qty ?? 0m), -1m))
                        {
                            p_Error = "Original Shipment/Receipt not posted yet";
                            return null;
                        }
                    }
                }

                if (total == 0m) //	zero costs OK
                {
                    /*if (product.isStocked())
                    {
                        p_Error = "No Costs for " + line.getProduct().getName();
                        log.log(Level.WARNING, p_Error);
                        return null;
                    }
                    else	//	ignore service
                        continue;
                    */
                }
            } //	for all lines
        } //	Sales Return

        //  *** Purchasing - Receipt
        else if (GetDocumentType()!.Equals(DOCTYPE_MatReceipt, StringComparison.Ordinal) && !IsSOTrx())
        {
            var total = 0m; //	Env.ZERO
            for (var i = 0; i < pLines.Length; i++)
            {
                var cCurrencyId = as_.C_Currency_ID;
                //
                var line = pLines[i];
                if (!IsValidLine(line))
                {
                    continue;
                }

                decimal? costs = null;
                var product = line.GetProduct()!;
                foreach (var cost in line.GetCostDetail(as_, true))
                {
                    if (cost.C_InvoiceLine_ID > 0)
                    {
                        continue;
                    }

                    if (!MCostDetail.ExistsCost(cost))
                    {
                        continue;
                    }

                    costs = MCostDetail.GetTotalCost(cost, as_);

                    total += costs ?? 0m;

                    var description = GetCostDescription(cost);
                    //  Inventory/Asset			DR
                    var assets = line.GetAccount(ACCTTYPE_P_Asset, as_);
                    if (product.IsService())
                    {
                        //if the line is a Outside Processing then DR WIP
                        if (line.GetPP_Cost_Collector_ID() > 0)
                        {
                            assets = line.GetAccount(ACCTTYPE_P_WorkInProcess, as_);
                        }
                        else
                        {
                            assets = line.GetAccount(ACCTTYPE_P_Expense, as_);
                        }
                    }

                    dr = fact.CreateLine(line, assets,
                        cCurrencyId, costs, null);
                    if (dr == null)
                    {
                        p_Error = "DR not created: " + line;
                        log.Log(LogLevel.Warning, p_Error!);
                        return null;
                    }

                    dr.SetM_Locator_ID(line.GetM_Locator_ID());
                    dr.SetLocationFromBPartner(GetC_BPartner_Location_ID(), true); // from Loc
                    dr.SetLocationFromLocator(line.GetM_Locator_ID(), false); // to Loc
                    dr.SetM_Product_ID(cost.M_Product_ID);
                    dr.SetQty(cost.Qty);
                    dr.AddDescription(description);
                    if (m_Reversal_ID != 0 && line.GetReversalLine_ID() != 0)
                    {
                        //	Set AmtAcctDr from Original Shipment/Receipt
                        if (!dr.UpdateReverseLine(X_M_InOut.Table_ID,
                                m_Reversal_ID, line.GetReversalLine_ID(), cost.Qty, -1m))
                        {
                            p_Error = "Original Receipt not posted yet";
                            return null;
                        }
                    }

                    cr = fact.CreateLine(line,
                        GetAccount(Doc.ACCTTYPE_NotInvoicedReceipts, as_),
                        cCurrencyId, null, costs);
                    //
                    if (cr == null)
                    {
                        p_Error = "CR not created: " + line;
                        log.Log(LogLevel.Warning, p_Error!);
                        return null;
                    }

                    cr.AddDescription(description);
                    cr.SetM_Locator_ID(line.GetM_Locator_ID());
                    cr.SetLocationFromBPartner(GetC_BPartner_Location_ID(), true); //  from Loc
                    cr.SetLocationFromLocator(line.GetM_Locator_ID(), false); //  to Loc
                    cr.SetM_Product_ID(cost.M_Product_ID);
                    cr.SetQty(-(cost.Qty ?? 0m));
                    if (m_Reversal_ID != 0 && line.GetReversalLine_ID() != 0)
                    {
                        //	Set AmtAcctCr from Original Shipment/Receipt
                        if (!cr.UpdateReverseLine(X_M_InOut.Table_ID,
                                m_Reversal_ID, line.GetReversalLine_ID(), -(cost.Qty ?? 0m), -1m))
                        {
                            p_Error = "Original Receipt not posted yet";
                            return null;
                        }
                    }

                    cost.Processed = "Y"; //	Java: cost.setProcessed(true)
                    cost.SaveEx();
                }

                /*if (total == null || total.signum() == 0)
                {
                    p_Error = "Resubmit - No Costs for " + product.getName();
                    log.log(Level.WARNING, p_Error);
                    return null;
                }*/
            }
        } //	Receipt

        //	  *** Purchasing - return
        else if (GetDocumentType()!.Equals(DOCTYPE_MatShipment, StringComparison.Ordinal) && !IsSOTrx())
        {
            var total = 0m; //	Env.ZERO
            for (var i = 0; i < pLines.Length; i++)
            {
                var cCurrencyId = as_.C_Currency_ID;
                //
                var line = pLines[i];
                if (!IsValidLine(line))
                {
                    continue;
                }

                decimal? costs = null;

                var product = line.GetProduct()!;
                foreach (var cost in line.GetCostDetail(as_, true))
                {
                    if (!MCostDetail.ExistsCost(cost))
                    {
                        continue;
                    }

                    costs = MCostDetail.GetTotalCost(cost, as_);

                    total += costs ?? 0m;

                    var description = GetCostDescription(cost);

                    dr = fact.CreateLine(line,
                        GetAccount(Doc.ACCTTYPE_NotInvoicedReceipts, as_),
                        cCurrencyId, costs, null);
                    if (dr == null)
                    {
                        p_Error = "CR not created: " + line;
                        log.Log(LogLevel.Warning, p_Error!);
                        return null;
                    }

                    dr.AddDescription(description);
                    dr.SetM_Locator_ID(line.GetM_Locator_ID());
                    dr.SetLocationFromBPartner(GetC_BPartner_Location_ID(), true); //  from Loc
                    dr.SetLocationFromLocator(line.GetM_Locator_ID(), false); //  to Loc
                    dr.SetM_Product_ID(cost.M_Product_ID);
                    dr.SetQty(-(cost.Qty ?? 0m));
                    if (m_Reversal_ID != 0 && line.GetReversalLine_ID() != 0)
                    {
                        //	Set AmtAcctDr from Original Shipment/Receipt
                        if (!dr.UpdateReverseLine(X_M_InOut.Table_ID,
                                m_Reversal_ID, line.GetReversalLine_ID(), -(cost.Qty ?? 0m), -1m))
                        {
                            p_Error = "Original Receipt not posted yet";
                            return null;
                        }
                    }

                    //  Inventory/Asset			CR
                    var assets = line.GetAccount(ACCTTYPE_P_Asset, as_);
                    if (product.IsService())
                    {
                        assets = line.GetAccount(ACCTTYPE_P_Expense, as_);
                    }

                    cr = fact.CreateLine(line, assets,
                        cCurrencyId, null, costs);
                    //
                    if (cr == null)
                    {
                        p_Error = "DR not created: " + line;
                        log.Log(LogLevel.Warning, p_Error!);
                        return null;
                    }

                    cr.SetM_Locator_ID(line.GetM_Locator_ID());
                    cr.SetLocationFromBPartner(GetC_BPartner_Location_ID(), true); // from Loc
                    cr.SetLocationFromLocator(line.GetM_Locator_ID(), false); // to Loc
                    cr.AddDescription(description);
                    cr.SetM_Product_ID(cost.M_Product_ID);
                    cr.SetQty(cost.Qty);
                    if (m_Reversal_ID != 0 && line.GetReversalLine_ID() != 0)
                    {
                        //	Set AmtAcctCr from Original Shipment/Receipt
                        if (!cr.UpdateReverseLine(X_M_InOut.Table_ID,
                                m_Reversal_ID, line.GetReversalLine_ID(), cost.Qty, -1m))
                        {
                            p_Error = "Original Receipt not posted yet";
                            return null;
                        }
                    }
                }

                /*if (total == null || total.signum() == 0)
                {
                    p_Error = "Resubmit - No Costs for " + product.getName();
                    log.log(Level.WARNING, p_Error);
                    return null;
                }*/
            }
        } //	Purchasing Return
        else
        {
            p_Error = "DocumentType unknown: " + GetDocumentType();
            log.Log(LogLevel.Severe, p_Error!);
            return null;
        }

        //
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

    /// <summary>Product cost account type: expense (<c>ProductCost.ACCTTYPE_P_Expense</c> = 2).</summary>
    private const int ACCTTYPE_P_Expense = 2;

    /// <summary>Product cost account type: asset (<c>ProductCost.ACCTTYPE_P_Asset</c> = 3).</summary>
    private const int ACCTTYPE_P_Asset = 3;

    /// <summary>Product cost account type: CoGS (<c>ProductCost.ACCTTYPE_P_Cogs</c> = 4).</summary>
    private const int ACCTTYPE_P_Cogs = 4;

    /// <summary>Product cost account type: work in process
    /// (<c>ProductCost.ACCTTYPE_P_WorkInProcess</c> = 11).</summary>
    private const int ACCTTYPE_P_WorkInProcess = 11;
} //	Doc_InOut
