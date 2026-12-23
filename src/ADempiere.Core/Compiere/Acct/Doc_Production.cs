using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Acct.Core;
using Compiere.Model.Cost;
using Compiere.Model.Product;
using Compiere.Util;

namespace Compiere.Acct;

/// <summary>
/// Post Production Documents.
/// <para>Table: M_Production (325); Document Types: MMP.</para>
/// Port of <c>org.compiere.acct.Doc_Production</c> (<c>Doc_Production.java</c>, 376 lines; the class body ends at
/// line 263, the remainder of the Java file is a commented-out legacy <c>createFacts</c> that is kept as a comment
/// here).
/// </summary>
/// <remarks>
/// <para>Java -&gt; C# substitutions:</para>
/// <list type="bullet">
/// <item><description><c>java.sql.ResultSet</c> -&gt; <see cref="DbDataReader"/>; <c>PreparedStatement</c> -&gt;
/// <c>DB.PrepareStatement(sql, parameters, trxName)</c> with <c>using</c> declarations; <c>java.math.BigDecimal</c>
/// -&gt; <see cref="decimal"/>? (amounts/quantities) / <see cref="decimal"/> (running totals); <c>Env.ZERO</c> -&gt;
/// <c>0m</c>; <c>Env.ONE</c> -&gt; <c>1m</c>; <c>signum()</c> -&gt; comparison with <c>0m</c>; <c>negate()</c> -&gt;
/// unary minus.</description></item>
/// <item><description>Java's document model <c>MProduction</c>/<c>MProductionLine</c> is not ported: the generated
/// <see cref="X_M_Production"/> header (a <c>PO</c>) supplies <c>MovementDate</c>/<c>Reversal_ID</c>/
/// <c>DocStatus</c>/<c>M_Product_ID</c>, and the lines are read with Java's own SQL
/// (<c>SELECT * FROM M_ProductionLine pl WHERE pl.M_Production_ID=? ORDER BY pl.Line</c>) into the generated
/// <see cref="X_M_ProductionLine"/> record - the same statement the Java class issues, no class is
/// invented.</description></item>
/// <item><description><c>X_M_Product.PRODUCTTYPE_Item</c> -&gt; <see cref="MProduct.PRODUCTTYPE_Item"/> (the ported
/// <see cref="MProduct"/> declares it); <c>product.getProductType()</c> -&gt; <see cref="MProduct.ProductType"/>.
/// </description></item>
/// <item><description><c>ProductCost.ACCTTYPE_P_*</c> -&gt; the documented local constants declared at the end of this
/// class (<c>ProductCost</c> is not ported; the Java values are 1..23).</description></item>
/// <item><description><c>MCostDetail.existsCost/getTotalCost</c> -&gt; <see cref="MCostDetail.ExistsCost"/> /
/// <see cref="MCostDetail.GetTotalCost"/>; <c>MCostElement.getCostElement(ctx, trx)</c> -&gt;
/// <see cref="MCostElement.GetCostElement"/>; <c>MCostElement.COSTELEMENTTYPE_*</c> are declared by the ported
/// <see cref="MCostElement"/>; <c>MCost.validateCostForCostType(...)</c> -&gt;
/// <see cref="MCost.ValidateCostForCostType"/> (the cost type comes from <c>as.getM_CostType()</c>, which is the
/// generated <c>MAcctSchema.M_CostType_ID</c> read through <c>MCostType.Get(ctx, M_CostType_ID, trxName)</c>);
/// <c>costDimension.getCurrentCostPrice().add(getCurrentCostPriceLL())</c> -&gt; the generated
/// <see cref="X_M_Cost.CurrentCostPrice"/>/<c>CurrentCostPriceLL</c> properties.</description></item>
/// <item><description><c>DB.getSQLValue(trx, sql, id)</c> -&gt; <see cref="DB.GetSQLValue"/>; <c>Level.SEVERE</c> -&gt;
/// <see cref="LogLevel.Severe"/>; <c>ArrayList&lt;Fact&gt;</c> -&gt; <see cref="List{T}"/>. Java's
/// <c>serialVersionUID</c> has no counterpart.</description></item>
/// </list>
/// <para>Base members relied on (ported in parallel into <c>Compiere.Acct.Doc</c>):</para>
/// <list type="bullet">
/// <item><description><c>protected Doc(MAcctSchema[] ass, Type clazz, DbDataReader rs, string? defaultDocumentType,
/// string? trxName)</c>; the document type passed here is <c>DOCTYPE_MatProduction</c>.</description></item>
/// <item><description><c>protected abstract string? LoadDocumentDetails()</c>;
/// <c>public abstract decimal GetBalance()</c>; <c>public abstract List&lt;Fact&gt;? CreateFacts(MAcctSchema as_)</c>
/// (Java's <c>createFacts</c>).</description></item>
/// <item><description><c>protected DocLine[]? p_lines</c>; <c>protected string? p_Error</c>;
/// <c>protected CLogger log</c>.</description></item>
/// <item><description>Constants <c>NO_CURRENCY</c>, <c>DOCTYPE_MatProduction</c>.</description></item>
/// <item><description>Accessors <c>GetPO()</c>, <c>GetCtx()</c>, <c>GetTrxName()</c>, <c>Get_ID()</c>,
/// <c>SetC_Currency_ID(int)</c>, <c>SetDateDoc(DateTime?)</c>, <c>SetDateAcct(DateTime?)</c>; the static
/// <c>Doc.GetDateAcctColumnName()</c> hidden by <c>GetDateAcctColumnName()</c>.</description></item>
/// <item><description><c>MAcctSchema.C_Currency_ID</c> (property) and <c>M_CostType_ID</c> (generated
/// property).</description></item>
/// </list>
/// <para>Peer members relied on (same batch): <see cref="Fact"/> ctor <c>(Doc, MAcctSchema, string?)</c>,
/// <c>POST_Actual</c>; <c>Fact.CreateLine(DocLine?, MAccount?, MAccount?, int, decimal)</c>;
/// <see cref="FactLine"/> <c>SetM_Product_ID(int)</c>, <c>SetM_Locator_ID(int)</c>, <c>SetDescription(string?)</c>,
/// <c>SaveEx()</c>, <c>UpdateReverseLine(int, int, int, decimal?, decimal?)</c>; <see cref="DocLine"/> ctor
/// <c>(PO, Doc)</c>, <c>SetQty(decimal?, bool)</c>, <c>GetQty()</c>, <c>GetProduct()</c>,
/// <c>SetProductionBOM(bool)</c>, <c>IsProductionBOM()</c>, <c>GetM_Product_ID()</c>, <c>GetM_Locator_ID()</c>,
/// <c>GetM_LocatorTo_ID()</c>, <c>GetAD_Org_ID()</c>, <c>GetM_AttributeSetInstance_ID()</c>,
/// <c>GetCtx()</c>, <c>Get_TrxName()</c>, <c>GetAccount(int, MAcctSchema)</c>,
/// <c>GetCostDetail(MAcctSchema, bool)</c>.</para>
/// <para>Omitted Java members (and why): the private field <c>m_DocStatus</c> is assigned from
/// <c>X_M_Production.getDocStatus()</c> but never read in Java (the accounting logic only uses the reversal id); the
/// unused member is omitted so the port has no dead field. The legacy commented-out <c>createFacts</c> at
/// <c>Doc_Production.java</c> lines 276-375 stays commented out (it is dead code, not a member). Nothing else is
/// omitted.</para>
/// </remarks>
public class Doc_Production : Doc
{
    /// <summary>Creates the posting document for a M_Production record.</summary>
    /// <param name="ass">Accounting schemata.</param>
    /// <param name="rs">Reader positioned on the M_Production row.</param>
    /// <param name="trxName">Transaction.</param>
    public Doc_Production(MAcctSchema[] ass, DbDataReader rs, string? trxName)
        : base(ass, typeof(X_M_Production), rs, DOCTYPE_MatProduction, trxName)
    {
    } //	Doc_Production

    /// <summary>Reversal document (original voided/reversed document).</summary>
    private int m_Reversal_ID = 0;

    /// <summary>
    /// Load Document Details.
    /// </summary>
    /// <returns>Error message or <see langword="null"/>.</returns>
    protected override string? LoadDocumentDetails()
    {
        SetC_Currency_ID(NO_CURRENCY);
        var prod = (X_M_Production)GetPO();
        SetDateDoc(prod.MovementDate);
        SetDateAcct(prod.MovementDate);
        m_Reversal_ID = prod.Reversal_ID; //	store original (voided/reversed) document
        //	Contained Objects
        var lines = LoadLines(prod);
        p_lines = lines;
        log.Fine("Lines=" + lines.Length);
        return null;
    } //	loadDocumentDetails

    /// <summary>
    /// Load Invoice Line.
    /// </summary>
    /// <param name="prod">Production.</param>
    /// <returns>DocLine array.</returns>
    private DocLine[] LoadLines(X_M_Production prod)
    {
        var list = new List<DocLine>();
        //	Production
        //	-- ProductionLine	- the real level
        const string sqlPL = "SELECT * FROM M_ProductionLine pl "
                             + "WHERE pl.M_Production_ID=? "
                             + "ORDER BY pl.Line";

        try
        {
            using var pstmtPL = DB.PrepareStatement(sqlPL, new object?[] { Get_ID() }, GetTrxName());
            using var rsPL = pstmtPL.ExecuteReader();
            while (rsPL.Read())
            {
                var line = new X_M_ProductionLine(GetCtx(), rsPL, GetTrxName());
                if ((line.MovementQty ?? 0m) == 0m)
                {
                    log.Info("LineQty=0 - " + line);
                    continue;
                }

                var docLine = new DocLine(line, this);
                docLine.SetQty(line.MovementQty, false);
                //	Identify finished BOM Product
                docLine.SetProductionBOM(line.M_Product_ID == prod.M_Product_ID);
                //
                log.Fine(docLine.ToString());
                list.Add(docLine);
            }
        }
        catch (Exception ee)
        {
            log.Log(LogLevel.Severe, sqlPL, ee);
        }

        var dl = new DocLine[list.Count];
        list.CopyTo(dl);
        return dl;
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
    /// Create Facts (the accounting logic) for MMP.
    /// <code>
    /// Production
    ///     Inventory       DR      CR
    /// </code>
    /// </summary>
    /// <param name="as_">Accounting schema.</param>
    /// <returns>Fact list.</returns>
    public override List<Fact>? CreateFacts(MAcctSchema as_)
    {
        //  create Fact Header
        var fact = new Fact(this, as_, Fact.POST_Actual);
        SetC_Currency_ID(as_.C_Currency_ID);

        //  Line pointer
        FactLine factLine;
        var total = 0m; //	Env.ZERO
        DocLine? parentProductionLine = null;

        foreach (var line in p_lines!)
        {
            var product = line.GetProduct()!;
            if (line.IsProductionBOM())
            {
                parentProductionLine = line;
            }

            if (MProduct.PRODUCTTYPE_Item.Equals(product.ProductType, StringComparison.Ordinal))
            {
                var totalCosts = 0m; //	Env.ZERO
                var qty = line.GetQty() ?? 0m;
                var costTransaction = 0m; //	Env.ZERO
                foreach (var cost in line.GetCostDetail(as_, false))
                {
                    if (!MCostDetail.ExistsCost(cost))
                    {
                        continue;
                    }

                    costTransaction = MCostDetail.GetTotalCost(cost, as_) ?? 0m;
                    totalCosts += costTransaction;
                }

                if (qty < 0m)
                {
                    totalCosts = -totalCosts;
                }

                total += totalCosts;
                factLine = fact.CreateLine(line,
                    line.GetAccount(ACCTTYPE_P_Asset, as_), line.GetAccount(ACCTTYPE_P_Asset, as_),
                    as_.C_Currency_ID, totalCosts)!;
                factLine.SetM_Product_ID(line.GetM_Product_ID());
                factLine.SetM_Locator_ID(line.GetM_Locator_ID());
                factLine.SetDescription("");
                factLine.SaveEx();
            }
            else if (!MProduct.PRODUCTTYPE_Item.Equals(product.ProductType, StringComparison.Ordinal))
            {
                var totalCosts = 0m; //	Env.ZERO
                MAccount? acct = null;
                foreach (var costElement in MCostElement.GetCostElement(line.GetCtx(), line.Get_TrxName()))
                {
                    if (MCostElement.COSTELEMENTTYPE_BurdenMOverhead.Equals(costElement.CostElementType,
                            StringComparison.Ordinal))
                    {
                        acct = line.GetAccount(ACCTTYPE_P_Burden, as_);
                    }
                    else if (MCostElement.COSTELEMENTTYPE_OutsideProcessing.Equals(costElement.CostElementType,
                                 StringComparison.Ordinal))
                    {
                        acct = line.GetAccount(ACCTTYPE_P_OutsideProcessing, as_);
                    }
                    else if (MCostElement.COSTELEMENTTYPE_Overhead.Equals(costElement.CostElementType,
                                 StringComparison.Ordinal))
                    {
                        acct = line.GetAccount(ACCTTYPE_P_Overhead, as_);
                    }
                    else if (MCostElement.COSTELEMENTTYPE_Resource.Equals(costElement.CostElementType,
                                 StringComparison.Ordinal))
                    {
                        acct = line.GetAccount(ACCTTYPE_P_Labor, as_);
                    }
                    else
                    {
                        acct = line.GetAccount(ACCTTYPE_P_OutsideProcessing, as_);
                    }

                    var warehouseId =
                        DB.GetSQLValue(line.Get_TrxName(),
                            "SELECT M_Warehouse_ID from M_Locator WHERE M_Locator_ID=?", line.GetM_Locator_ID());
                    var costTransaction = 0m; //	Env.ZERO
                    var costDimension = MCost.ValidateCostForCostType(
                        as_,
                        MCostType.Get(GetCtx(), as_.M_CostType_ID, GetTrxName()),
                        costElement,
                        product.M_Product_ID,
                        line.GetAD_Org_ID(),
                        warehouseId,
                        line.GetM_AttributeSetInstance_ID(),
                        line.Get_TrxName());

                    if (costDimension != null)
                    {
                        costTransaction = (costDimension.CurrentCostPrice ?? 0m)
                                          + (costDimension.CurrentCostPriceLL ?? 0m);
                    }

                    totalCosts += costTransaction * (line.GetQty() ?? 0m);
                }

                factLine = fact.CreateLine(line, acct, acct, as_.C_Currency_ID, totalCosts)!;
                factLine.SetM_Product_ID(line.GetM_Product_ID());
                factLine.SetM_Locator_ID(line.GetM_Locator_ID());
                if (m_Reversal_ID != 0 && line.GetReversalLine_ID() != 0)
                {
                    //	Set AmtAcctDr from Original Phys.Inventory
                    if (!factLine.UpdateReverseLine(X_M_Production.Table_ID,
                            m_Reversal_ID, line.GetReversalLine_ID(), line.GetQty() ?? 0m, 1m))
                    {
                        p_Error = "Original Physical Inventory not posted yet";
                        return null;
                    }
                }

                factLine.SetDescription("");
                factLine.SaveEx();
                total += totalCosts;
            }
        }

        // When total no is zero then create an adjustment cost, can happen when of resource rate was changes from
        // original cost finish good
        if (total != 0m)
        {
            var adjustmentLine = parentProductionLine!;
            factLine = fact.CreateLine(adjustmentLine,
                adjustmentLine.GetAccount(ACCTTYPE_P_CostAdjustment, as_),
                as_.C_Currency_ID, total)!;
            factLine.SetM_Product_ID(adjustmentLine.GetM_Product_ID());
            factLine.SetM_Locator_ID(adjustmentLine.GetM_LocatorTo_ID());
            factLine.SetDescription(" Adjustment Cost");
            factLine.SaveEx();
        }

        var facts = new List<Fact>();
        facts.Add(fact);
        return facts;
    } //	createFact

    /// <summary>
    /// Returns the accounting-date column of M_Production.
    /// </summary>
    /// <returns><c>MovementDate</c>.</returns>
    public static new string GetDateAcctColumnName()
    {
        return X_M_Production.COLUMNNAME_MovementDate;
    }

    /// <summary>Product cost account type: asset (<c>ProductCost.ACCTTYPE_P_Asset</c> = 3).</summary>
    private const int ACCTTYPE_P_Asset = 3;

    /// <summary>Product cost account type: cost adjustment (<c>ProductCost.ACCTTYPE_P_CostAdjustment</c> = 9).</summary>
    private const int ACCTTYPE_P_CostAdjustment = 9;

    /// <summary>Product cost account type: labor (<c>ProductCost.ACCTTYPE_P_Labor</c> = 18).</summary>
    private const int ACCTTYPE_P_Labor = 18;

    /// <summary>Product cost account type: burden (<c>ProductCost.ACCTTYPE_P_Burden</c> = 19).</summary>
    private const int ACCTTYPE_P_Burden = 19;

    /// <summary>Product cost account type: outside processing
    /// (<c>ProductCost.ACCTTYPE_P_OutsideProcessing</c> = 20).</summary>
    private const int ACCTTYPE_P_OutsideProcessing = 20;

    /// <summary>Product cost account type: overhead (<c>ProductCost.ACCTTYPE_P_Overhead</c> = 21).</summary>
    private const int ACCTTYPE_P_Overhead = 21;

    /*
     * Java's legacy createFacts (Doc_Production.java lines 276-375) is commented out in the Java source and is kept out
     * of the compiled port for the same reason; it references MCostDetail.createProduction and
     * MAcctSchemaDefault.get(id) which are not part of the ported classes used here.
     */
} //	Doc_Production
