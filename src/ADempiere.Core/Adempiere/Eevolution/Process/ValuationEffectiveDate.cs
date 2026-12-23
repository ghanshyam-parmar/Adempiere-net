using System.Globalization;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Acct.Core;
using Compiere.Model.Product;
using Compiere.Process;
using Compiere.Util;

namespace Adempiere.Eevolution.Process;

/// <summary>
/// Valuation Effective Date (regenerate the inventory valuation for a date).
/// Port of <c>org.eevolution.process.ValuationEffectiveDate</c> (271 Java lines) together with the generated
/// <c>org.eevolution.process.ValuationEffectiveDateAbstract</c> (173 Java lines) it extends.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Process\Staging</c>; <c>ADempiere.Core.csproj</c> excludes
/// <c>Adempiere\Process\Staging\**\*.cs</c> from compilation, so this file is staged rather than built.</para>
/// <para><b>Folded abstract base</b>: <c>ValuationEffectiveDateAbstract</c> is not on disk as a separate type in this
/// port. Its parameter-name constants, its eight parameter fields, its getters and its <c>prepare()</c> body are folded
/// into this class in the same order; the concrete Java <c>prepare()</c> only calls <c>super.prepare()</c>, so
/// <see cref="Prepare"/> is that body. As in the sibling port <c>Adempiere.Process.InvoiceGenerateFromShipment</c>
/// (which folds its own generated abstract), the generated setters the Java class never calls and the
/// <c>getProcessId</c>/<c>getProcessValue</c>/<c>getProcessName</c> helpers are not reproduced: nothing in the Java class
/// calls them, and the abstract's <c>VALUE_FOR_PROCESS</c>/<c>NAME_FOR_PROCESS</c>/<c>ID_FOR_PROCESS</c> constants exist
/// only for those helpers.</para>
/// <para><b>Language mappings</b>: <c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>Timestamp</c> → <see cref="DateTime"/>?; <c>StringBuffer</c> →
/// <see cref="StringBuilder"/>; <c>ArrayList</c>/<c>List</c> → <see cref="List{T}"/>; <c>int[]</c> stays
/// <see cref="int"/>[]; <c>DB.TO_DATE(Timestamp)</c> → <see cref="DB.To_Date(DateTime)"/>; <c>DB.executeUpdateEx</c> →
/// <see cref="DB.ExecuteUpdateEx(string, IReadOnlyList{object?}?, string?, int)"/>; <c>DB.executeUpdate(sql, int,
/// trx)</c> → <see cref="DB.ExecuteUpdate(string, IReadOnlyList{object?}?, string?, int)"/> with the same single
/// positional parameter; <c>Query.getIDs()</c> → <see cref="Query.GetIDsAsList"/> materialized into the same
/// <see cref="int"/>[].</para>
/// <para><b>Statement/batch substitution</b>: Java prepares one updatable scrollable <c>PreparedStatement</c>
/// (<c>ResultSet.TYPE_SCROLL_INSENSITIVE</c>/<c>CONCUR_UPDATABLE</c>), binds the seven parameters per row with
/// <c>setInt</c>, calls <c>addBatch</c>, and flushes with <c>executeBatch</c>/<c>DB.close</c>. The ported
/// <see cref="SqlStatement"/> binds its parameter values when it is prepared and has no JDBC batch/scroll/updatable
/// modes, so the per-row parameter sets are queued in <see cref="batchParameters"/> and flushed through
/// <see cref="DB.ExecuteUpdateEx(string, IReadOnlyList{object?}?, string?, int)"/> at exactly the two places Java
/// flushes (the <c>batchSize</c> boundary and the final <c>executeBatch</c>); <c>DB.close(pstmt)</c> has no counterpart
/// because no JDBC statement is held. The prepared statement's result-set hints are dropped with it - they are ignored
/// by the Java insert as well. The <c>insertSql</c> field holds the statement text Java holds in <c>pstmt</c>.</para>
/// <para><b>Omitted Java locals</b>: <c>int i = no;</c> (twice) and the assignments to <c>no</c> are leftovers in the
/// Java source - <c>no</c> and <c>i</c> are never read - so the two update calls are kept without assignment, which
/// changes no behaviour.</para>
/// </remarks>
public class ValuationEffectiveDate : SvrProcess
{
    /// <summary>Parameter Name for Valuation Date.</summary>
    public const string DATEVALUE = "DateValue";

    /// <summary>Parameter Name for Accounting Schema.</summary>
    public const string C_ACCTSCHEMA_ID = "C_AcctSchema_ID";

    /// <summary>Parameter Name for Warehouse.</summary>
    public const string M_WAREHOUSE_ID = "M_Warehouse_ID";

    /// <summary>Parameter Name for Product.</summary>
    public const string M_PRODUCT_ID = "M_Product_ID";

    /// <summary>Parameter Name for Product Category.</summary>
    public const string M_PRODUCT_CATEGORY_ID = "M_Product_Category_ID";

    /// <summary>Parameter Name for Cost Type.</summary>
    public const string M_COSTTYPE_ID = "M_CostType_ID";

    /// <summary>Parameter Name for Cost Element.</summary>
    public const string M_COSTELEMENT_ID = "M_CostElement_ID";

    /// <summary>Parameter Name for Price List Version.</summary>
    public const string M_PRICELIST_VERSION_ID = "M_PriceList_Version_ID";

    /// <summary>Parameter Value for Valuation Date.</summary>
    private DateTime? dateValue;

    /// <summary>Parameter Value for Accounting Schema.</summary>
    private int acctSchemaId;

    /// <summary>Parameter Value for Warehouse.</summary>
    private int warehouseId;

    /// <summary>Parameter Value for Product.</summary>
    private int productId;

    /// <summary>Parameter Value for Product Category.</summary>
    private int productCategoryId;

    /// <summary>Parameter Value for Cost Type.</summary>
    private int costTypeId;

    /// <summary>Parameter Value for Cost Element.</summary>
    private int costElementId;

    /// <summary>Parameter Value for Price List Version.</summary>
    private int priceListVersionId;

    /// <summary>Accounting schemas to value.</summary>
    private List<MAcctSchema> acctSchemas = [];

    /// <summary>Cost types to value.</summary>
    private List<MCostType> costTypes = [];

    /// <summary>Cost elements to value.</summary>
    private List<MCostElement> costElements = [];

    /// <summary>Warehouses to value.</summary>
    private List<MWarehouse> warehouses = [];

    /// <summary>Products to value.</summary>
    private int[] products = [];

    /// <summary>First where clause (outer cost detail).</summary>
    private StringBuilder? whereClause1;

    /// <summary>Second where clause (latest-sequence subquery).</summary>
    private StringBuilder? whereClause2;

    /// <summary>
    /// The insert statement text. Java keeps the prepared statement (<c>pstmt</c>) here; the port's statement layer
    /// binds parameters at prepare time, so the queued parameter sets are executed against this text instead.
    /// </summary>
    private string? insertSql;

    /// <summary>Queued parameter sets for the insert (Java's <c>pstmt.addBatch()</c> queue).</summary>
    private readonly List<IReadOnlyList<object?>> batchParameters = [];

    /// <summary>Batch size (Java's <c>batchSize</c> field).</summary>
    private int batchSize = 1000;

    /// <summary>Number of rows generated (Java's <c>count</c> field).</summary>
    private int count;

    /// <summary>
    /// Getter Parameter Value for Valuation Date.
    /// </summary>
    /// <returns>Valuation date.</returns>
    protected DateTime? GetDateValue() => dateValue;

    /// <summary>
    /// Getter Parameter Value for Accounting Schema.
    /// </summary>
    /// <returns>Accounting schema id.</returns>
    protected int GetAcctSchemaId() => acctSchemaId;

    /// <summary>
    /// Getter Parameter Value for Warehouse.
    /// </summary>
    /// <returns>Warehouse id.</returns>
    protected int GetWarehouseId() => warehouseId;

    /// <summary>
    /// Getter Parameter Value for Product.
    /// </summary>
    /// <returns>Product id.</returns>
    protected int GetProductId() => productId;

    /// <summary>
    /// Getter Parameter Value for Product Category.
    /// </summary>
    /// <returns>Product category id.</returns>
    protected int GetProductCategoryId() => productCategoryId;

    /// <summary>
    /// Getter Parameter Value for Cost Type.
    /// </summary>
    /// <returns>Cost type id.</returns>
    protected int GetCostTypeId() => costTypeId;

    /// <summary>
    /// Getter Parameter Value for Cost Element.
    /// </summary>
    /// <returns>Cost element id.</returns>
    protected int GetCostElementId() => costElementId;

    /// <summary>
    /// Getter Parameter Value for Price List Version.
    /// </summary>
    /// <returns>Price list version id.</returns>
    protected int GetPriceListVersionId() => priceListVersionId;

    /// <summary>
    /// Prepare - e.g., get Parameters. This is the folded body of
    /// <c>ValuationEffectiveDateAbstract.prepare()</c> (the Java concrete
    /// <c>prepare()</c> only calls <c>super.prepare()</c>).
    /// </summary>
    protected override void Prepare()
    {
        dateValue = GetParameterAsTimestamp(DATEVALUE);
        acctSchemaId = GetParameterAsInt(C_ACCTSCHEMA_ID);
        warehouseId = GetParameterAsInt(M_WAREHOUSE_ID);
        productId = GetParameterAsInt(M_PRODUCT_ID);
        productCategoryId = GetParameterAsInt(M_PRODUCT_CATEGORY_ID);
        costTypeId = GetParameterAsInt(M_COSTTYPE_ID);
        costElementId = GetParameterAsInt(M_COSTELEMENT_ID);
        priceListVersionId = GetParameterAsInt(M_PRICELIST_VERSION_ID);
    }

    /// <summary>
    /// Execute the Valuation Effective Date.
    /// </summary>
    /// <returns>Info.</returns>
    protected override string? DoIt()
    {
        Setup();
        foreach (var acctSchema in acctSchemas)
        {
            foreach (var warehouse in warehouses)
            {
                foreach (var costType in costTypes)
                {
                    foreach (var costElement in costElements)
                    {
                        foreach (var productId in products)
                        {
                            GenerateInventoryValue(
                                productId,
                                acctSchema.C_AcctSchema_ID,
                                acctSchema.C_Currency_ID,
                                costType.M_CostType_ID,
                                costElement.M_CostElement_ID,
                                warehouse.M_Warehouse_ID);
                        }
                    }
                }
            }
        }

        FlushBatch();
        CommitEx();

        UpdatePricePO();
        foreach (var acctSchema in acctSchemas)
        {
            var whereSeq = " (SELECT MAX(SeqNo) FROM M_CostDetail " +
                           " WHERE IsReversal='N' AND M_Product_ID=iv.M_Product_ID AND iv.M_CostType_ID=cd.M_CostType_ID AND iv.C_AcctSchema_ID=cd.C_AcctSchema_ID AND iv.M_CostElement_ID=cd.M_Costelement_ID AND DateAcct <=?))";
            if (string.Equals(acctSchema.CostingLevel, MAcctSchema.COSTINGLEVEL_Client, StringComparison.Ordinal))
            {
                List<object?> parameters =
                    [GetDateValue(), GetDateValue(), GetDateValue(), GetAD_PInstance_ID()];
                var update1 = new StringBuilder("UPDATE T_InventoryValue iv ")
                    .Append(" set costamt = (SELECT COALESCE(CurrentCostPrice,0) FROM RV_M_Transaction_Costing cd WHERE iv.M_Product_ID=cd.M_Product_ID AND cd.SeqNo= ")
                    .Append(whereSeq);
                update1.Append(", costamtll = (SELECT COALESCE(CurrentCostPriceLL) FROM RV_M_Transaction_Costing cd WHERE iv.M_Product_ID=cd.M_Product_ID AND cd.SeqNo= ")
                    .Append(whereSeq);
                update1.Append(", DateValue = ? WHERE iv.AD_PInstance_ID=?");
                DB.ExecuteUpdateEx(update1.ToString(), parameters, Get_TrxName());
                CommitEx();
                const string update2 = "UPDATE T_InventoryValue set CumulatedAmt = (CostAmt +CostAmtLL)*QtyonHand WHERE AD_PInstance_ID=?";
                DB.ExecuteUpdate(update2, [GetAD_PInstance_ID()], Get_TrxName());
            }

            if (string.Equals(acctSchema.CostingLevel, MAcctSchema.COSTINGLEVEL_Warehouse, StringComparison.Ordinal))
            {
                DB.ExecuteUpdate("UPDATE T_InventoryValue SET Cost = CASE WHEN QtyOnHand <> 0 THEN (CostAmt + CostAmtLL) / QtyOnHand ELSE  0 END  ,  CumulatedAmt = CASE WHEN QtyOnHand <> 0  THEN  CostAmt + CostAmtLL ELSE 0 END ,  DateValue = "
                        + DB.To_Date(GetDateValue() ?? DateTime.Today) + " WHERE AD_PInstance_ID=?",
                    [GetAD_PInstance_ID()], Get_TrxName());
            }
        }

        return "@Ok@ " + count;
    }

    /// <summary>
    /// Update Price PO.
    /// </summary>
    private void UpdatePricePO()
    {
        //  Update Prices
        var update = new StringBuilder("UPDATE T_InventoryValue iv "
                                       + "SET PricePO = "
                                       + "(SELECT MAX(currencyConvert (po.PricePO,po.C_Currency_ID,iv.C_Currency_ID,iv.DateValue,null, po.AD_Client_ID,po.AD_Org_ID))"
                                       + " FROM M_Product_PO po WHERE po.M_Product_ID=iv.M_Product_ID"
                                       + " AND po.IsCurrentVendor='Y') ");
        if (GetPriceListVersionId() != 0)
        {
            update.Append(", PriceList = "
                          + "(SELECT currencyConvert(pp.PriceList,pl.C_Currency_ID,iv.C_Currency_ID,iv.DateValue,null, pl.AD_Client_ID,pl.AD_Org_ID)"
                          + " FROM M_PriceList pl, M_PriceList_Version plv, M_ProductPrice pp"
                          + " WHERE pp.M_Product_ID=iv.M_Product_ID AND pp.M_PriceList_Version_ID=iv.M_PriceList_Version_ID"
                          + " AND pp.M_PriceList_Version_ID=plv.M_PriceList_Version_ID"
                          + " AND plv.M_PriceList_ID=pl.M_PriceList_ID), "
                          + "PriceStd = "
                          + "(SELECT currencyConvert(pp.PriceStd,pl.C_Currency_ID,iv.C_Currency_ID,iv.DateValue,null, pl.AD_Client_ID,pl.AD_Org_ID)"
                          + " FROM M_PriceList pl, M_PriceList_Version plv, M_ProductPrice pp"
                          + " WHERE pp.M_Product_ID=iv.M_Product_ID AND pp.M_PriceList_Version_ID=iv.M_PriceList_Version_ID"
                          + " AND pp.M_PriceList_Version_ID=plv.M_PriceList_Version_ID"
                          + " AND plv.M_PriceList_ID=pl.M_PriceList_ID), "
                          + "PriceLimit = "
                          + "(SELECT currencyConvert(pp.PriceLimit,pl.C_Currency_ID,iv.C_Currency_ID,iv.DateValue,null, pl.AD_Client_ID,pl.AD_Org_ID)"
                          + " FROM M_PriceList pl, M_PriceList_Version plv, M_ProductPrice pp"
                          + " WHERE pp.M_Product_ID=iv.M_Product_ID AND pp.M_PriceList_Version_ID=iv.M_PriceList_Version_ID"
                          + " AND pp.M_PriceList_Version_ID=plv.M_PriceList_Version_ID"
                          + " AND plv.M_PriceList_ID=pl.M_PriceList_ID)");
        }

        //	Add general where clause
        update.Append(" WHERE iv.AD_PInstance_ID=").Append(GetAD_PInstance_ID());
        //	Update
        DB.ExecuteUpdateEx(update.ToString(), Get_TrxName());
    }

    /// <summary>
    /// Setup the collections.
    /// </summary>
    private void Setup()
    {
        if (GetAcctSchemaId() > 0)
        {
            acctSchemas.Add(MAcctSchema.Get(GetCtx(), GetAcctSchemaId(), Get_TrxName()));
        }
        else
        {
            acctSchemas = [.. MAcctSchema.GetClientAcctSchema(GetCtx(), GetAD_Client_ID())];
        }

        if (GetCostTypeId() > 0)
        {
            costTypes.Add(new MCostType(GetCtx(), GetCostTypeId(), Get_TrxName()));
        }
        else
        {
            costTypes = MCostType.Get(GetCtx(), Get_TrxName());
        }

        if (GetCostElementId() > 0)
        {
            costElements.Add(MCostElement.Get(GetCtx(), GetCostElementId()));
        }
        else
        {
            costElements = MCostElement.GetCostElement(GetCtx(), Get_TrxName());
        }

        if (GetWarehouseId() > 0)
        {
            warehouses.Add(MWarehouse.Get(GetCtx(), GetWarehouseId(), Get_TrxName())!);
        }
        else
        {
            warehouses = [.. new Query(GetCtx(), MWarehouse.Table_Name, "", Get_TrxName()).SetClient_ID().List<MWarehouse>()];
        }

        if (GetProductId() == 0)
        {
            products = [.. new Query(GetCtx(), I_M_Product.Table_Name, "", Get_TrxName()).SetClient_ID().GetIDsAsList()];
        }
        else
        {
            products = [GetProductId()];
        }

        SetWhere();

        var insert = new StringBuilder();
        insert.Append("INSERT INTO T_InventoryValue ")
            .Append("(AD_PInstance_ID,DateValue,AD_Client_ID,AD_Org_ID,C_AcctSchema_ID,M_CostElement_ID,M_CostType_ID,M_Warehouse_ID,")
            .Append("M_Product_ID,M_Product_Category_ID,M_AttributeSetInstance_ID,Group1,Group2,QtyOnHand,CostAmt,CostAmtLL, M_PriceList_Version_ID, C_Currency_ID) ")
            .Append("SELECT ")
            .Append(GetAD_PInstance_ID())
            .Append(",")
            .Append("tc.DateAcct")
            .Append(",")
            .Append("p.AD_Client_ID,p.AD_Org_ID, tc.C_AcctSchema_ID ,tc.M_CostElement_ID,tc.M_CostType_ID, tc.M_Warehouse_ID,p.M_Product_ID,")
            .Append("p.M_Product_Category_ID,tc.M_AttributeSetInstance_ID,p.Group1,p.Group2,  tc.qty + tc.cumulatedqty AS QtyOnHand,")
            .Append(" CASE WHEN tc.Qty < 0 OR (tc.qty = 0 AND tc.cumulatedqty < 0) THEN ((tc.costAmt + tc.costadjustment) * -1) + tc.CumulatedAmt ELSE ((tc.costAmt + tc.costadjustment) * 1) + tc.CumulatedAmt END  AS CostAmt,")
            .Append(" CASE WHEN tc.Qty < 0 OR (tc.qty = 0 AND tc.cumulatedqty < 0) THEN ((tc.costAmtLL + tc.costadjustmentLL) * -1)  + tc.CumulatedAmtLL ELSE ((tc.costAmtLL + tc.costadjustmentLL) * 1) + tc.CumulatedAmtLL END AS CostAmtLL, ")
            .Append(GetPriceListVersionId() != 0
                ? GetPriceListVersionId().ToString(CultureInfo.InvariantCulture)
                : "null").Append(", ? ")
            .Append(" FROM M_Product p ")
            .Append(" INNER JOIN M_CostDetail tc ON (p.M_Product_ID=tc.M_Product_ID) ");
        insert.Append(whereClause1).Append(whereClause2);
        insertSql = insert.ToString();
    }

    /// <summary>
    /// Builds the two where clauses of the insert.
    /// </summary>
    public void SetWhere()
    {
        whereClause1 = new StringBuilder("WHERE tc.IsReversal='N' ");
        whereClause2 = new StringBuilder(
                " AND tc.SeqNo = (SELECT MAX(SeqNo) FROM M_CostDetail tc1")
            .Append(" WHERE tc1.IsReversal='N' AND tc1.M_Product_ID=tc.M_Product_ID AND tc1.M_Warehouse_ID = tc.M_Warehouse_ID ");

        whereClause1.Append("AND tc.DateAcct<= ").Append(DB.To_Date(GetDateValue() ?? DateTime.Today));
        whereClause2.Append("AND tc1.DateAcct<= ").Append(DB.To_Date(GetDateValue() ?? DateTime.Today));

        whereClause1.Append(" AND p.M_Product_ID=? ");

        whereClause1.Append(" AND tc.C_AcctSchema_ID=? ");
        whereClause2.Append(" AND tc1.C_AcctSchema_ID = tc.C_AcctSchema_ID");

        whereClause1.Append(" AND tc.M_CostType_ID =?  ");
        whereClause2.Append(" AND tc1.M_CostType_ID=tc.M_CostType_ID ");

        whereClause1.Append(" AND tc.M_CostElement_ID=? ");
        whereClause2.Append(" AND tc1.M_CostElement_ID = tc.M_CostElement_ID");

        whereClause1.Append(" AND tc.M_Warehouse_ID=? ");
        whereClause2.Append(")");
        //	
        if (GetProductCategoryId() > 0)
        {
            whereClause1.Append(" AND p.M_Product_Category_ID =? ");
        }
    }

    /// <summary>
    /// Generate the Inventory Valuation: queues one insert parameter set (Java's <c>pstmt.addBatch()</c>).
    /// </summary>
    /// <param name="productId">Product id.</param>
    /// <param name="accountSchemaId">Accounting schema id (Java spelling).</param>
    /// <param name="currencyId">Currency id.</param>
    /// <param name="costTypeId">Cost type id.</param>
    /// <param name="costElementId">Cost element id.</param>
    /// <param name="warehouseId">Warehouse id.</param>
    private void GenerateInventoryValue(
        int productId,
        int accountSchemaId,
        int currencyId,
        int costTypeId,
        int costElementId,
        int warehouseId)
    {
        List<object?> parameters =
            [currencyId, productId, accountSchemaId, costTypeId, costElementId, warehouseId];

        if (GetProductCategoryId() > 0)
        {
            parameters.Add(GetProductCategoryId());
        }

        batchParameters.Add(parameters);

        if (++count % batchSize == 0)
        {
            FlushBatch();
            CommitEx();
        }
    }

    /// <summary>
    /// Flushes the queued parameter sets (Java's <c>pstmt.executeBatch()</c>).
    /// </summary>
    private void FlushBatch()
    {
        foreach (var parameters in batchParameters)
        {
            DB.ExecuteUpdateEx(insertSql!, parameters, Get_TrxName());
        }

        batchParameters.Clear();
    }
}
