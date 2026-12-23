using Adempiere.Core.Domains.Models;
using Adempiere.Eevolution.Model;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Model.Product;
using Compiere.Util;

namespace Adempiere.Eevolution.Manufacturing.Model;

/// <summary>
/// PP MRP (<c>PP_MRP</c>) planning-record model.
/// Reduced port of <c>org.eevolution.manufacturing.model.MPPMRP</c> (1221 Java lines): the members the ported
/// <see cref="Compiere.Manufacturing.Model.Validator.Libero"/> validator uses are present.
/// </summary>
/// <remarks>
/// <para><b>Ported:</b> the static source-table/column map (<c>s_sourceColumnNames</c> - Java's map, table names as strings because the
/// <c>MPP*</c> model classes are not ported), <see cref="IsChanged"/>, <see cref="GetSourceTableNames"/>, <see cref="HasProductRecords"/>,
/// <see cref="SetIsRequired"/> and <see cref="DeleteMRP"/> (the SQL delete; the MOrderLine-generated-order branch is not ported).</para>
/// <para><b>Not ported</b> (documented gap - reduced port): the planning-record creation methods <c>C_Order</c>/<c>C_OrderLine</c>/
/// <c>M_Requisition</c>/<c>M_RequisitionLine</c>/<c>M_Forecast</c>/<c>M_ForecastLine</c>/<c>DD_Order</c>/<c>DD_OrderLine</c> and the
/// <c>PP_Order</c>/<c>PP_Order_BOMLine</c> variants, plus <c>createMO</c>/<c>createMOMakeTo</c>, the quantity-on-hand/reserved/ordered
/// helpers, <c>getMaxLowLevel</c>, <c>getDurationDays</c> and <c>getDocType</c>: they build PP_MRP and PP_Order records and need the full
/// <c>MPPOrder</c> (1825 Java lines) / <c>MPPProductPlanning</c> / routing-service models. The ported methods log a warning and return
/// (keeping the validator callable without changing data).</para>
/// </remarks>
public class MPPMRP : X_PP_MRP
{
    /// <summary>Logger.</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MPPMRP));

    /// <summary>
    /// Java's <c>s_sourceColumnNames</c>: the MRP-relevant columns per source table (table name → column names).
    /// </summary>
    private static readonly Dictionary<string, string[]> SourceColumnNames = new(StringComparer.Ordinal)
    {
        [X_C_Order.Table_Name] = ["DatePromised", "DocStatus"],
        [X_C_OrderLine.Table_Name] =
        [
            "AD_Org_ID", "DateOrdered", "DatePromised", "C_BPartner_ID", "M_Warehouse_ID", "M_Product_ID", "C_UOM_ID", "QtyOrdered",
            "QtyDelivered",
        ],
        [X_M_Requisition.Table_Name] = ["DateRequired", "M_Warehouse_ID"],
        [X_M_RequisitionLine.Table_Name] = ["AD_Org_ID", "M_Product_ID", "Qty", "C_OrderLine_ID"],
        [X_M_Forecast.Table_Name] = ["Processed"],
        [X_M_ForecastLine.Table_Name] = ["AD_Org_ID", "DatePromised", "M_Warehouse_ID", "M_Product_ID", "Qty"],
        [X_DD_Order.Table_Name] = ["DocStatus", "C_BPartner_ID"],
        [X_DD_OrderLine.Table_Name] =
        [
            "AD_Org_ID", "M_Product_ID", "C_UOM_ID", "DatePromised", "QtyOrdered", "QtyDelivered", "ConfirmedQty", "M_Locator_ID",
            "M_LocatorTo_ID", "ConfirmedQty",
        ],
        [X_PP_Order.Table_Name] =
        [
            "AD_Org_ID", "M_Product_ID", "C_UOM_ID", "DatePromised", "QtyOrdered", "DateStartSchedule", "DateFinishSchedule", "QtyDelivered",
            "PP_Product_BOM_ID", "AD_Workflow_ID", "DocStatus",
        ],
        [X_PP_Order_BOMLine.Table_Name] = ["M_Product_ID", "C_UOM_ID", "M_Warehouse_ID", "QtyEntered", "QtyDelivered", "QtyRequired"],
        [X_PP_Product_Planning.Table_Name] =
        [
            "M_Product_ID", "S_Resource_ID", "IsActive", "Planner_ID", "PP_Product_BOM_ID", "IsPhantom", "AD_Workflow_ID",
            "DD_NetworkDistribution_ID", "IsMPS", "IsCreatePlan", "TimeFence", "DeliveryTime_Promised", "TransferTime", "Order_Policy",
            "Order_Period", "Order_Qty", "Order_Min", "Order_Max", "Order_Pack", "SafetyStock", "Yield",
        ],
        [X_M_Product_PO.Table_Name] = ["IsCurrentVendor", "DeliveryTime_Promised", "IsActive", "Order_Min", "Order_Pack"],
        [X_M_Product.Table_Name] = ["IsActive", "C_UOM_ID", "IsBOM", "IsPurchased", "IsVerified", "IsStocked", "ProductType"],
        [X_M_Storage.Table_Name] = ["QtyOnHand"],
    };

    /// <summary>Loads an MRP record by ID.</summary>
    /// <param name="ctx">the context.</param>
    /// <param name="PP_MRP_ID">the record id.</param>
    /// <param name="trxName">the transaction.</param>
    public MPPMRP(IDictionary<string, object?> ctx, int PP_MRP_ID, string? trxName = null)
        : base(ctx, PP_MRP_ID, trxName)
    {
    }

    /// <summary>Creates an MRP record from the current reader row.</summary>
    /// <param name="ctx">the context.</param>
    /// <param name="rs">the reader row.</param>
    /// <param name="trxName">the transaction.</param>
    public MPPMRP(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader rs, string? trxName = null)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>Checks whether a persistent object changed from the MRP point of view (Java <c>isChanged</c>).</summary>
    /// <param name="po">the MRP-relevant PO.</param>
    /// <returns><see langword="true"/> when it changed.</returns>
    public static bool IsChanged(PO po)
    {
        if (!SourceColumnNames.TryGetValue(po.Get_TableName() ?? string.Empty, out var columnNames) || columnNames.Length == 0)
        {
            return false;
        }

        if (po.IsNewRecord() || po.Is_ValueChanged("IsActive"))
        {
            return true;
        }

        foreach (var columnName in columnNames)
        {
            if (po.Is_ValueChanged(columnName))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The MRP source tables (Java <c>getSourceTableNames</c>).</summary>
    /// <returns>the table names.</returns>
    public static ICollection<string> GetSourceTableNames() => SourceColumnNames.Keys;

    /// <summary>Marks the product planning rows as needing MRP (Java <c>setIsRequired</c>).</summary>
    /// <param name="po">the source record.</param>
    /// <param name="type">the column to set (e.g. <c>IsRequiredMRP</c>).</param>
    /// <param name="isRequiredMRP">the value.</param>
    /// <param name="trxName">the transaction.</param>
    public static void SetIsRequired(PO po, string type, bool isRequiredMRP, string? trxName)
    {
        var mProductId = po.Get_ValueAsInt(po.GetColumnIndex("M_Product_ID"));
        var mWarehouseId = po.Get_ValueAsInt(po.GetColumnIndex("M_Warehouse_ID"));
        if (mWarehouseId <= 0)
        {
            var mLocatorId = po.Get_ValueAsInt(po.GetColumnIndex("M_Locator_ID"));
            if (mLocatorId > 0)
            {
                mWarehouseId = DB.GetSQLValue(trxName, "SELECT M_Warehouse_ID FROM M_Locator WHERE M_Locator_ID=?", mLocatorId);
            }
        }

        if (mProductId <= 0)
        {
            return;
        }

        var sql = new System.Text.StringBuilder();
        var parameters = new List<object?> { isRequiredMRP, po.GetAD_Client_ID() };
        _ = sql.Append("UPDATE PP_Product_Planning SET ").Append(type).Append("=?")
            .Append(" WHERE ").Append(X_PP_Product_Planning.COLUMNNAME_AD_Client_ID).Append("=? AND ");
        if (po.GetAD_Org_ID() > 0)
        {
            _ = sql.Append(X_PP_Product_Planning.COLUMNNAME_AD_Org_ID).Append("=? AND ");
            parameters.Add(po.GetAD_Org_ID());
        }

        if (mWarehouseId > 0)
        {
            _ = sql.Append(X_PP_Product_Planning.COLUMNNAME_M_Warehouse_ID).Append("=? AND ");
            parameters.Add(mWarehouseId);
        }

        _ = sql.Append(X_PP_Product_Planning.COLUMNNAME_M_Product_ID).Append("=? ");
        parameters.Add(mProductId);
        _ = DB.ExecuteUpdateEx(sql.ToString(), parameters, trxName);
    }

    /// <summary>Deletes the MRP records of a source record (Java <c>deleteMRP</c>; the generated-order branch is not ported).</summary>
    /// <param name="po">the source record.</param>
    public static void DeleteMRP(PO po)
    {
        var tableName = po.Get_TableName() ?? string.Empty;
        var no = DB.ExecuteUpdateEx(
            "DELETE FROM " + Table_Name + " WHERE " + tableName + "_ID=? AND AD_Client_ID=?",
            [po.GetID(), po.GetAD_Client_ID()],
            po.Get_TrxName());
        Log.Finest("Deleted " + tableName + " #" + no);
        if (po is MOrderLine)
        {
            //	Java also deletes the generated, unprocessed manufacturing order (MPPOrder.forC_OrderLine_ID ... deleteEx(true));
            //	MPPOrder is not ported (see the class remarks).
            Log.Warning("deleteMRP: generated manufacturing order cleanup not ported (MPPOrder)");
        }
    }

    /// <summary>Whether the product has non-zero MRP records (Java <c>hasProductRecords</c>).</summary>
    /// <param name="product">the product.</param>
    /// <returns><see langword="true"/> when records exist.</returns>
    public static bool HasProductRecords(MProduct product)
    {
        return new Query(product.GetCtx(), Table_Name, COLUMNNAME_M_Product_ID + "=? AND " + COLUMNNAME_Qty + "&lt;&gt;0", product.Get_TrxName())
            .SetParameters(product.M_Product_ID)
            .Match();
    }

    /// <summary>MRP planning creation for an order — not ported (see the class remarks).</summary>
    /// <param name="order">the order.</param>
    public static void C_Order(MOrder order) => NotPorted("C_Order", order);

    /// <summary>MRP planning creation for an order line — not ported.</summary>
    /// <param name="orderLine">the order line.</param>
    public static void C_OrderLine(MOrderLine orderLine) => NotPorted("C_OrderLine", orderLine);

    /// <summary>MRP planning creation for a requisition — not ported.</summary>
    /// <param name="requisition">the requisition.</param>
    public static void M_Requisition(MRequisition requisition) => NotPorted("M_Requisition", requisition);

    /// <summary>MRP planning creation for a requisition line — not ported.</summary>
    /// <param name="requisitionLine">the requisition line.</param>
    public static void M_RequisitionLine(MRequisitionLine requisitionLine) => NotPorted("M_RequisitionLine", requisitionLine);

    /// <summary>MRP planning creation for a forecast — not ported.</summary>
    /// <param name="forecast">the forecast.</param>
    public static void M_Forecast(MForecast forecast) => NotPorted("M_Forecast", forecast);

    /// <summary>MRP planning creation for a forecast line — not ported.</summary>
    /// <param name="forecastLine">the forecast line.</param>
    public static void M_ForecastLine(MForecastLine forecastLine) => NotPorted("M_ForecastLine", forecastLine);

    /// <summary>MRP planning creation for a distribution order — not ported.</summary>
    /// <param name="order">the distribution order.</param>
    public static void DD_Order(MDDOrder order) => NotPorted("DD_Order", order);

    /// <summary>MRP planning creation for a distribution order line — not ported.</summary>
    /// <param name="orderLine">the distribution order line.</param>
    public static void DD_OrderLine(MDDOrderLine orderLine) => NotPorted("DD_OrderLine", orderLine);

    /// <summary>Logs the documented reduced-port gap for a planning method.</summary>
    private static void NotPorted(string method, PO po)
    {
        Log.Warning("MPPMRP." + method + " is not ported (reduced MPPMRP port) - " + po.Get_TableName() + "#" + po.GetID());
    }
}
