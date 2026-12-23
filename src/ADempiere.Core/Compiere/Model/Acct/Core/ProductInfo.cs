using Compiere.Model.Cost;
using Compiere.Model.Product;
using Compiere.Util;

namespace Compiere.Model.Acct.Core;

/// <summary>
/// Product information and cost seeding for accounting.
/// Port of <c>org.compiere.acct.ProductInfo</c>.
/// </summary>
public class ProductInfo
{
    private int m_M_Product_ID;
    private readonly string? m_trxName;

    // Product info.
    private int m_AD_Client_ID;
    private int m_AD_Org_ID;
    private string? m_productType;
    private string? m_ProductCategory;
    private bool m_isBOM;
    private bool m_isStocked;
    private int m_C_RevenueRecognition_ID;
    private int m_C_UOM_ID;
    private decimal? m_qty;

    private readonly CLogger Log = CLogger.GetCLogger(typeof(ProductInfo));

    /// <summary>Loads the product information.</summary>
    public ProductInfo(int mProductId, string? trxName)
    {
        m_trxName = trxName;
        m_M_Product_ID = mProductId;
        Init(mProductId);
    }

    private void Init(int mProductId)
    {
        if (mProductId == 0)
        {
            return;
        }

        const string Sql = "SELECT p.ProductType, pc.Value, " // 1..2
                           + "p.C_RevenueRecognition_ID,p.C_UOM_ID, " // 3..4
                           + "p.AD_Client_ID,p.AD_Org_ID, " // 5..6
                           + "p.IsBOM, p.IsStocked " // 7..8
                           + "FROM M_Product_Category pc"
                           + " INNER JOIN M_Product p ON (pc.M_Product_Category_ID=p.M_Product_Category_ID) "
                           + "WHERE p.M_Product_ID=?"; // #1
        try
        {
            using var statement = DB.PrepareStatement(Sql, [m_M_Product_ID]);
            using var reader = statement.ExecuteReader();
            if (reader.Read())
            {
                m_productType = reader.IsDBNull(0) ? null : reader.GetString(0);
                m_ProductCategory = reader.IsDBNull(1) ? null : reader.GetString(1);
                m_C_RevenueRecognition_ID = reader.IsDBNull(2) ? 0 : reader.GetInt32(2);
                m_C_UOM_ID = reader.IsDBNull(3) ? 0 : reader.GetInt32(3);
                // Reference.
                m_AD_Client_ID = reader.IsDBNull(4) ? 0 : reader.GetInt32(4);
                m_AD_Org_ID = reader.IsDBNull(5) ? 0 : reader.GetInt32(5);
                //
                m_isBOM = !reader.IsDBNull(6) && reader.GetString(6) == "Y";
                m_isStocked = !reader.IsDBNull(7) && reader.GetString(7) == "Y";
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, Sql, e);
        }
    }

    /// <summary>Whether the product is an item.</summary>
    public bool IsProduct() => MProduct.PRODUCTTYPE_Item.Equals(m_productType);

    /// <summary>Whether the product is a bill of materials.</summary>
    public bool IsBOM() => m_isBOM;

    /// <summary>Whether the product is stocked.</summary>
    public bool IsStocked() => m_isStocked;

    /// <summary>Whether the product is a service.</summary>
    public bool IsService() => MProduct.PRODUCTTYPE_Service.Equals(m_productType);

    /// <summary>The product-category value.</summary>
    public string? GetProductCategory() => m_ProductCategory;

    /// <summary>Whether revenue recognition is enabled.</summary>
    public bool IsRevenueRecognition() => m_C_RevenueRecognition_ID != 0;

    /// <summary>The revenue-recognition id.</summary>
    public int GetC_RevenueRecognition_ID() => m_C_RevenueRecognition_ID;

    /// <summary>The UOM id.</summary>
    public int GetC_UOM_ID() => m_C_UOM_ID;

    /// <summary>Sets the quantity.</summary>
    public void SetQty(decimal? qty) => m_qty = qty;

    /// <summary>Sets the quantity, converting from another UOM at standard precision.</summary>
    public void SetQty(decimal? qty, int cUomId)
    {
        m_qty = MUOMConversion.Convert(cUomId, m_C_UOM_ID, qty, true); // StdPrecision
        if (qty is not null && m_qty is null) // conversion error
        {
            Log.Log(LogLevel.Severe, "Conversion error - set to " + qty);
            m_qty = qty;
        }
    }

    /// <summary>The quantity.</summary>
    public decimal? GetQty() => m_qty;

    /// <summary>Seeds/updates the product cost for a schema and returns the cost used.</summary>
    public decimal? UpdateCosts(MAcctSchema as_, bool create)
    {
        // Create zero record.
        if (create)
        {
            var InsertSql = "INSERT INTO M_Product_Costing "
                                     + "(M_Product_ID,C_AcctSchema_ID,"
                                     + " AD_Client_ID,AD_Org_ID,IsActive,Created,CreatedBy,Updated,UpdatedBy,"
                                     + " CurrentCostPrice,CostStandard,FutureCostPrice,"
                                     + " CostStandardPOQty,CostStandardPOAmt,CostStandardCumQty,CostStandardCumAmt,"
                                     + " CostAverage,CostAverageCumQty,CostAverageCumAmt,"
                                     + " PriceLastPO,PriceLastInv, TotalInvQty,TotalInvAmt) "
                                     + "VALUES (" + m_M_Product_ID + ","
                                     + as_.Get_ValueAsInt(as_.GetColumnIndex("C_AcctSchema_ID")) + ","
                                     + m_AD_Client_ID + "," + m_AD_Org_ID + ","
                                     + "'Y',SysDate,0,SysDate,0, 0,0,0,  0,0,0,0,  0,0,0,  0,0,  0,0)";
            var noInsert = DB.ExecuteUpdate(InsertSql, parameters: null, m_trxName);
            if (noInsert == 1)
            {
                Log.Fine("CostingCreated");
            }
        }

        // Try to find non-zero price.
        var costSource = "PriceList-PO";
        var costs = GetPriceList(as_, true);
        if (costs is null || costs == 0m)
        {
            costSource = "PO Cost";
            costs = GetPOCost(as_);
        }

        if (costs is null || costs == 0m)
        {
            costSource = "PriceList";
            costs = GetPriceList(as_, false);
        }

        // If not found use $1 (to be able to do material transactions).
        if (costs is null || costs == 0m)
        {
            costSource = "Not Found";
            costs = 1m;
        }

        // Update current costs.
        var sql = "UPDATE M_Product_Costing "
                  + "SET CurrentCostPrice=" + costs
                  + " WHERE M_Product_ID=" + m_M_Product_ID
                  + " AND C_AcctSchema_ID=" + as_.Get_ValueAsInt(as_.GetColumnIndex("C_AcctSchema_ID"));
        var no = DB.ExecuteUpdate(sql, parameters: null, m_trxName);
        if (no == 1)
        {
            Log.Fine(costSource + " - " + costs);
        }

        return costs;
    }

    private decimal? GetPriceList(MAcctSchema as_, bool onlyPoPriceList)
    {
        var sql = "SELECT pl.C_Currency_ID, pp.PriceList, pp.PriceStd, pp.PriceLimit "
                  + "FROM M_PriceList pl, M_PriceList_Version plv, M_ProductPrice pp "
                  + "WHERE pl.M_PriceList_ID = plv.M_PriceList_ID"
                  + " AND plv.M_PriceList_Version_ID = pp.M_PriceList_Version_ID"
                  + " AND pp.M_Product_ID=?";
        if (onlyPoPriceList)
        {
            sql += " AND pl.IsSOPriceList='N'";
        }

        sql += " ORDER BY pl.IsSOPriceList ASC, plv.ValidFrom DESC";
        var cCurrencyId = 0;
        decimal? priceList = null;
        decimal? priceStd = null;
        decimal? priceLimit = null;
        try
        {
            using var statement = DB.PrepareStatement(sql, [m_M_Product_ID]);
            using var reader = statement.ExecuteReader();
            if (reader.Read())
            {
                cCurrencyId = reader.IsDBNull(0) ? 0 : reader.GetInt32(0);
                priceList = reader.IsDBNull(1) ? null : reader.GetDecimal(1);
                priceStd = reader.IsDBNull(2) ? null : reader.GetDecimal(2);
                priceLimit = reader.IsDBNull(3) ? null : reader.GetDecimal(3);
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, sql, e);
        }

        // Nothing found.
        if (cCurrencyId == 0)
        {
            return null;
        }

        var price = priceLimit; // best bet
        if (price is null || price == 0m)
        {
            price = priceStd;
        }

        if (price is null || price == 0m)
        {
            price = priceList;
        }

        // Convert.
        if (price is not null && price != 0m)
        {
            price = MConversionRate.Convert(as_.GetCtx(), price, cCurrencyId,
                as_.Get_ValueAsInt(as_.GetColumnIndex("C_Currency_ID")), as_.AD_Client_ID, 0);
        }

        return price;
    }

    private decimal? GetPOCost(MAcctSchema as_)
    {
        const string Sql = "SELECT C_Currency_ID, PriceList,PricePO,PriceLastPO "
                           + "FROM M_Product_PO WHERE M_Product_ID=? "
                           + "ORDER BY IsCurrentVendor DESC";
        var cCurrencyId = 0;
        decimal? priceList = null;
        decimal? pricePo = null;
        decimal? priceLastPo = null;
        try
        {
            using var statement = DB.PrepareStatement(Sql, [m_M_Product_ID]);
            using var reader = statement.ExecuteReader();
            if (reader.Read())
            {
                cCurrencyId = reader.IsDBNull(0) ? 0 : reader.GetInt32(0);
                priceList = reader.IsDBNull(1) ? null : reader.GetDecimal(1);
                pricePo = reader.IsDBNull(2) ? null : reader.GetDecimal(2);
                priceLastPo = reader.IsDBNull(3) ? null : reader.GetDecimal(3);
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, Sql, e);
        }

        // Nothing found.
        if (cCurrencyId == 0)
        {
            return null;
        }

        var cost = priceLastPo; // best bet
        if (cost is null || cost == 0m)
        {
            cost = pricePo;
        }

        if (cost is null || cost == 0m)
        {
            cost = priceList;
        }

        // Convert - standard precision!! - should be costing precision.
        if (cost is not null && cost != 0m)
        {
            cost = MConversionRate.Convert(as_.GetCtx(), cost, cCurrencyId,
                as_.Get_ValueAsInt(as_.GetColumnIndex("C_Currency_ID")), m_AD_Client_ID, m_AD_Org_ID);
        }

        return cost;
    }
}
