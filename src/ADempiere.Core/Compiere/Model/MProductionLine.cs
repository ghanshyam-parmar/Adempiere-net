using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Documents;
using Compiere.Model.Product;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Production Line Model.
/// Line-for-line port of <c>org.compiere.model.MProductionLine</c> (290 Java lines, contributed from Adaxa); Java
/// package <c>org.compiere.model</c> -&gt; C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item><description><b>Constructor</b>: Java's <c>setM_ProductionLine_ID(0)</c> is omitted because the generated
/// <see cref="X_M_ProductionLine"/> exposes its primary key read-only and a 0 assignment has no effect; the nullable
/// foreign keys that the generated row also exposes read-only (<c>M_Production_ID</c>, <c>M_ProductionPlan_ID</c>) are
/// written through <see cref="PO.Set_ValueOfColumn(string?, object?)"/>. The <c>AD_Client_ID</c>/<c>AD_Org_ID</c>
/// assignment pair of the parent constructor is the ported <see cref="PO.SetClientOrg(int, int)"/>.</description></item>
/// <item><description><b>Flags</b>: <c>setProcessed(boolean)</c> and <c>setIsEndProduct(boolean)</c> become the generated
/// "Y"/"N" string flag setters; <c>isProcessed()</c> and <c>isEndProduct()</c> become <c>== "Y"</c> comparisons (house
/// rule: Y/N string flags).</description></item>
/// <item><description><b>ZERO</b>: <c>Env.ZERO</c> is not a member of the ported <see cref="Env"/>, so
/// <see cref="decimal.Zero"/> is used (same value). Java's <c>BigDecimal.signum()</c> becomes
/// <see cref="Math.Sign(decimal)"/> over <c>(value ?? 0m)</c> so no <c>.Value</c> is taken on a nullable column;
/// Java's <c>BigDecimal.add/subtract/negate</c> are the lifted decimal operators.</description></item>
/// <item><description><b>Absent navigation accessors</b> (<c>getM_Production()</c>, <c>getM_ProductionPlan()</c>,
/// <c>getReversalLine()</c>): the generated C# rows carry only the ids, so the same records are loaded through the
/// ported <see cref="MProduction"/>/<see cref="MProductionPlan"/> constructors (same tables, same records) by the
/// private helpers at the end of the class.</description></item>
/// <item><description><b>Absent model <c>MProductionBatchLine</c></b> (not ported): its <c>getbyProduct</c> helper is
/// reproduced with a <see cref="Query"/> over the generated <see cref="X_M_ProductionBatchLine"/> rows - the same table,
/// filter and parameter order - and the returned row is written through the generated properties (the Java model's
/// <c>setQtyReserved</c> and <c>saveEx</c> become the property setter and <see cref="PO.SaveEx()"/>). Java's helper
/// ignores its <c>ctx</c> argument in favour of <c>Env.getCtx()</c>, so the port drops that unused parameter.</description></item>
/// <item><description><b>Absent <c>MClient.getC_Currency_ID()</c></b>: as in the ported <see cref="MProduction"/>,
/// the currency is read from the client info's accounting schema, which is the same source Java resolves.</description></item>
/// <item><description><b><c>Query.firstId()</c></b> does not exist in the port: the first id of
/// <see cref="Query.GetIDsAsList"/> is returned, or <c>-1</c> (the Java <c>firstId</c> contract). The generated
/// constant <c>X_C_DocType.DOCBASETYPE_MaterialProduction</c> is not emitted by the C# generator, so it is declared here
/// with the identical Java value <c>"MMP"</c>.</description></item>
/// <item><description><b>IDocumentLine</b>: the Java interface members <c>getDateAcct</c>, <c>isSOTrx</c>,
/// <c>getPriceActual</c>, <c>getReversalDocumentLine</c>, <c>getM_AttributeSetInstanceTo_ID</c>,
/// <c>getM_LocatorTo_ID</c>, <c>getC_DocType_ID</c>, <c>getPriceActualCurrency</c>, <c>getC_Currency_ID</c>,
/// <c>getC_ConversionType_ID</c> and <c>isReversalParent</c> are ported; the C# interface additionally declares the
/// adapters <see cref="GetDescription"/>, <see cref="GetMovementQty"/>, <see cref="GetReversalLine_ID"/> and the
/// <c>C_DocType_ID</c> property, which forward to the same generated columns.</description></item>
/// </list>
/// <para>No Java member was omitted (<c>deleteMA</c>, <c>toString</c>, the two query helpers, the parent/product
/// accessors, the three lifecycle overrides and every <see cref="IDocumentLine"/> member are ported);
/// <c>serialVersionUID</c> does not exist in C#.</para>
/// </remarks>
public class MProductionLine : X_M_ProductionLine, IDocumentLine
{
    /// <summary>Document base type <c>MaterialProduction</c> (Java <c>X_C_DocType.DOCBASETYPE_MaterialProduction</c>).</summary>
    private const string DOCBASETYPE_MaterialProduction = "MMP";

    /// <summary>Parent.</summary>
    private MProduction? m_parent;

    /// <summary>Product.</summary>
    private MProduct? m_product;

    /// <summary>
    /// Standard Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="M_ProductionLine_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    public MProductionLine(IDictionary<string, object?> ctx, int M_ProductionLine_ID, string? trxName)
        : base(ctx, M_ProductionLine_ID, trxName)
    {
        if (M_ProductionLine_ID == 0)
        {
            Line = 0;                                       //	@SQL=SELECT NVL(MAX(Line),0)+10 ...
            M_AttributeSetInstance_ID = 0;
            //	setM_Locator_ID (0);	// @M_Locator_ID@
            //	setM_Product_ID (0);
            //	setM_ProductionLine_ID (0);	-- primary key, read-only
            Set_ValueOfColumn(COLUMNNAME_M_Production_ID, 0);
            MovementQty = decimal.Zero;                     //	Env.ZERO
            Processed = "N";                                //	setProcessed (false)
        }
    }

    /// <summary>
    /// Load Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MProductionLine(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>
    /// Parent Constructor.
    /// </summary>
    /// <param name="header">production header.</param>
    public MProductionLine(MProduction header)
        : base(header.GetCtx(), 0, header.Get_TrxName())
    {
        Set_ValueOfColumn(COLUMNNAME_M_Production_ID, header.M_Production_ID);
        SetClientOrg(header.AD_Client_ID, header.AD_Org_ID);
    }

    /// <summary>
    /// Delete the line's attribute-set assignments.
    /// </summary>
    /// <returns>number of rows deleted.</returns>
    public int DeleteMA()
    {
        var sql = "DELETE FROM M_ProductionLineMA WHERE M_ProductionLine_ID = " + GetID();
        return DB.ExecuteUpdateEx(sql, Get_TrxName());
    }

    /// <inheritdoc />
    public override string ToString()
    {
        if (M_Product_ID == 0)
        {
            return "No product defined for production line " + Line;
        }

        var product = new MProduct(GetCtx(), M_Product_ID, Get_TrxName());
        return "Production line:" + Line + " -- " + MovementQty + " of " + product.Value;
    }

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        if (GetParent().M_Product_ID == M_Product_ID
            && Signum(GetParent().ProductionQty) == Signum(MovementQty))
        {
            IsEndProduct = "Y";
        }
        else
        {
            IsEndProduct = "N";
        }

        if (IsEndProduct == "Y" && M_AttributeSetInstance_ID != 0)
        {
            var where = "M_QualityTest_ID IN (SELECT M_QualityTest_ID "
                + "FROM M_Product_QualityTest WHERE M_Product_ID=?) "
                + "AND M_QualityTest_ID NOT IN (SELECT M_QualityTest_ID "
                + "FROM M_QualityTestResult WHERE M_AttributeSetInstance_ID=?)";

            var tests = new Query(GetCtx(), MQualityTest.Table_Name, where, Get_TrxName())
                .SetOnlyActiveRecords(true).SetParameters(M_Product_ID, M_AttributeSetInstance_ID).List<MQualityTest>();
            //	create quality control results
            foreach (var test in tests)
            {
                test.CreateResult(M_AttributeSetInstance_ID);
            }
        }

        return true;
    }

    /// <inheritdoc />
    protected override bool BeforeDelete()
    {
        if (GetM_Production().Processed == "Y")
        {
            return false;
        }

        DeleteMA();
        //	if (pBatch.getHeaders(true).length)
        var pbLine = GetBatchLineByProduct(GetParent().M_ProductionBatch_ID, M_Product_ID, Get_TrxName());
        if (pbLine != null)
        {
            var qtyReserved = IsEndProduct == "Y" ? -(MovementQty ?? 0m) : (MovementQty ?? 0m);
            pbLine.QtyReserved = (pbLine.QtyReserved ?? 0m) + qtyReserved;
            pbLine.SaveEx();
        }

        return true;
    }

    /// <summary>
    /// Whether the production line is the parent product.
    /// </summary>
    /// <returns>true when the line's product is the plan/header product.</returns>
    public bool IsParent()
    {
        var isParent = M_Product_ID == GetM_ProductionPlan().M_Product_ID;
        if (!isParent)
        {
            isParent = M_Product_ID == GetM_Production().M_Product_ID;
        }

        return isParent;
    }

    /// <inheritdoc />
    public DateTime? GetDateAcct()
    {
        if (M_ProductionPlan_ID != 0)
        {
            var plan = GetM_ProductionPlan();
            return new MProduction(GetCtx(), plan.M_Production_ID, Get_TrxName()).MovementDate;
        }

        return GetM_Production().MovementDate;
    }

    /// <inheritdoc />
    public bool IsSOTrx()
    {
        return false;
    }

    /// <inheritdoc />
    public decimal? GetPriceActual()
    {
        return decimal.Zero;    //	Env.ZERO
    }

    /// <inheritdoc />
    public IDocumentLine? GetReversalDocumentLine()
    {
        return GetM_ReversalLine();
    }

    /// <inheritdoc />
    public int M_AttributeSetInstanceTo_ID => -1;

    /// <inheritdoc />
    public int M_LocatorTo_ID => -1;

    /// <inheritdoc />
    public int C_DocType_ID
    {
        get
        {
            var whereClause = new StringBuilder();
            whereClause.Append(X_C_DocType.COLUMNNAME_DocBaseType).Append("=?");

            var ids = new Query(GetCtx(), X_C_DocType.Table_Name, whereClause.ToString(), Get_TrxName())
                .SetClient_ID().SetParameters(DOCBASETYPE_MaterialProduction).GetIDsAsList();
            return ids.Count > 0 ? ids[0] : -1;
        }
    }

    /// <summary>
    /// Set parent.
    /// </summary>
    /// <param name="parent">parent production.</param>
    protected void SetParent(MProduction parent)
    {
        m_parent = parent;
    }

    /// <summary>
    /// Get Parent.
    /// </summary>
    /// <returns>parent production.</returns>
    public MProduction GetParent()
    {
        if (m_parent == null)
        {
            m_parent = new MProduction(GetCtx(), M_Production_ID, Get_TrxName());
        }

        return m_parent;
    }

    /// <summary>
    /// Get Product.
    /// </summary>
    /// <returns>product, or <see langword="null"/> when no product is set.</returns>
    public MProduct? GetProduct()
    {
        if (m_product == null && M_Product_ID != 0)
        {
            m_product = MProduct.Get(GetCtx(), M_Product_ID);
        }

        return m_product;
    }

    /// <inheritdoc />
    protected override bool AfterSave(bool newRecord, bool success)
    {
        var mProductionBatchId = GetParent().M_ProductionBatch_ID;
        if (newRecord)
        {
            if (mProductionBatchId == 0)
            {
                return true;
            }

            var pbLine = GetBatchLineByProduct(mProductionBatchId, M_Product_ID, Get_TrxName());
            if (pbLine != null)
            {
                var movementQty = IsEndProduct == "Y" ? (MovementQty ?? 0m) : -(MovementQty ?? 0m);
                pbLine.QtyReserved = (pbLine.QtyReserved ?? 0m) + movementQty;
                pbLine.SaveEx();
                return true;
            }

            var newMovementQty = IsEndProduct == "Y" ? (MovementQty ?? 0m) : -(MovementQty ?? 0m);
            pbLine = new X_M_ProductionBatchLine(GetCtx(), 0, Get_TrxName());
            pbLine.M_ProductionBatch_ID = mProductionBatchId;
            pbLine.M_Product_ID = M_Product_ID;
            pbLine.QtyReserved = newMovementQty;
            pbLine.IsEndProduct = IsEndProduct;
            pbLine.SaveEx();
            return true;
        }
        //	return true;
        if (Is_ValueChanged(COLUMNNAME_MovementQty))
        {
            var oldValue = Get_ValueOld(COLUMNNAME_MovementQty) as decimal? ?? 0m;
            var diff = (MovementQty ?? 0m) - oldValue;
            diff = IsEndProduct == "Y" ? diff : -diff;
            var pbLine = GetBatchLineByProduct(mProductionBatchId, M_Product_ID, Get_TrxName());
            if (pbLine == null)
            {
                pbLine = new X_M_ProductionBatchLine(GetCtx(), 0, Get_TrxName());
                pbLine.M_ProductionBatch_ID = mProductionBatchId;
                pbLine.M_Product_ID = M_Product_ID;
                pbLine.QtyReserved = -(MovementQty ?? 0m);
                pbLine.SaveEx();
            }

            pbLine.QtyReserved = (QtyReserved ?? 0m) + diff;
            pbLine.SaveEx();
        }

        return base.AfterSave(newRecord, success);
    }

    /// <inheritdoc />
    public decimal? GetPriceActualCurrency()
    {
        return decimal.Zero;    //	BigDecimal.ZERO
    }

    /// <inheritdoc />
    public int C_Currency_ID => GetParent().GetC_Currency_ID();

    /// <inheritdoc />
    public int C_ConversionType_ID => MConversionType.GetDefault(AD_Client_ID);

    /// <inheritdoc />
    public bool IsReversalParent()
    {
        return M_ProductionLine_ID < ReversalLine_ID;
    }

    /// <inheritdoc />
    public string? GetDescription() => Description;

    /// <inheritdoc />
    public decimal? GetMovementQty() => MovementQty;

    /// <inheritdoc />
    public int GetReversalLine_ID() => ReversalLine_ID;

    /// <summary>Java <c>BigDecimal.signum()</c> (-1, 0 or 1).</summary>
    /// <param name="value">nullable amount.</param>
    /// <returns>-1, 0 or 1.</returns>
    private static int Signum(decimal? value) => Math.Sign(value ?? 0m);

    /// <summary>Substitute for Java's generated <c>getM_Production()</c> navigation.</summary>
    /// <returns>production header of this line.</returns>
    private MProduction GetM_Production() => new(GetCtx(), M_Production_ID, Get_TrxName());

    /// <summary>Substitute for Java's generated <c>getM_ProductionPlan()</c> navigation.</summary>
    /// <returns>production plan of this line.</returns>
    private MProductionPlan GetM_ProductionPlan() => new(GetCtx(), M_ProductionPlan_ID, Get_TrxName());

    /// <summary>Substitute for Java's generated <c>getReversalLine()</c> navigation.</summary>
    /// <returns>the reversal line record.</returns>
    private MProductionLine GetM_ReversalLine() => new(GetCtx(), ReversalLine_ID, Get_TrxName());

    /// <summary>
    /// Substitute for the unported <c>MProductionBatchLine.getbyProduct(...)</c> helper: same table, filter and
    /// parameter order, over the generated row.
    /// </summary>
    /// <param name="M_ProductionBatch_ID">production batch.</param>
    /// <param name="M_Product_ID">product.</param>
    /// <param name="trxName">transaction.</param>
    /// <returns>batch line or <see langword="null"/>.</returns>
    private static X_M_ProductionBatchLine? GetBatchLineByProduct(int M_ProductionBatch_ID, int M_Product_ID,
        string? trxName)
    {
        var whereClause = X_M_ProductionBatch.COLUMNNAME_M_ProductionBatch_ID + "=? and "
            + X_M_ProductionBatch.COLUMNNAME_M_Product_ID + " =?";
        return new Query(Env.GetCtx(), X_M_ProductionBatchLine.Table_Name, whereClause, trxName)
            .SetParameters(M_ProductionBatch_ID, M_Product_ID)
            .First<X_M_ProductionBatchLine>();
    }
}
