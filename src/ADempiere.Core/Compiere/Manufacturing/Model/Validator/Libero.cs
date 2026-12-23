using Adempiere.Core.Domains.Models;
using Adempiere.Eevolution.Manufacturing.Model;
using Adempiere.Eevolution.Model;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Model.Product;
using Compiere.Process;
using Compiere.Util;

namespace Compiere.Manufacturing.Model.Validator;

/// <summary>
/// Libero Manufacturing validator: maintains the MRP net-change flags and planning records for orders, requisitions, forecasts,
/// distribution orders and manufacturing orders; updates make-to-kit manufacturing orders on shipment and distribution quantities on
/// movement completion; blocks changing a product's UOM while MRP records exist.
/// Port of <c>org.eevolution.manufacturing.model.validator.Libero</c> (429 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Reduced port</b> (documented gap): the validator structure, registration, UOM guard, delete/void/inactive MRP cleanup and the
/// movement/distribution branches are ported; the <c>MPPMRP</c> planning-record creation methods and the <c>MPPOrder</c>/<c>MPPCostCollector</c>
/// paths need the manufacturing order models (1825 / 1080 Java lines) that are not ported - <see cref="MPPMRP"/> logs a warning for the
/// planning methods, and the MInOut purchase-receipt cost-collector completion / make-to-kit update log a warning instead of running.</para>
/// <para><b>Substitutions:</b> Java's <c>po instanceof DocAction</c> → <c>po is DocAction</c> (the ported interface); <c>po.isActive()</c> →
/// <c>po.Get_ValueAsBoolean("IsActive")</c>; <c>Env.getContext(...)</c>/<c>setContext(..., true)</c> → the ported string form ("Y");
/// <c>inout.getLines()</c>/<c>move.getLines(false)</c> → the ported <c>GetLines()</c>/<c>GetLines(false)</c>; <c>rmaline.getM_InOutLine()</c> →
/// the ported <c>GetShipLine()</c>; <c>MLocator.get(ctx, id)</c> → <c>new MLocator(ctx, id, trx)</c>; <c>MWarehouse.get(ctx, id)</c> →
/// <see cref="MWarehouse.Get(IDictionary{string, object?}, int)"/>; <c>warehouse.isInTransit()</c> → <c>IsInTransit == "Y"</c>;
/// <c>order.setIsInTransit(...)</c> → the generated <c>IsInTransit</c> property; <c>MDDOrder.reserveStock(...)</c> is not ported
/// (documented on the reduced MDDOrder); the MPPOrder/MPPOrderBOMLine modelChange branches are not ported (their models are missing); the
/// event-validator arrays are the interface restatement every ported validator carries.</para>
/// </remarks>
public class Libero : Compiere.Util.ModelValidator
{
    /// <summary>Context variable which says if Libero manufacturing is enabled (Java constant).</summary>
    public const string CTX_IsLiberoEnabled = "#IsLiberoEnabled";

    /// <summary>Logger.</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(Libero));

    /// <summary>Client (Java <c>m_AD_Client_ID = -1</c>).</summary>
    private int m_AD_Client_ID = -1;

    /// <summary>The event-validator codes by model-change type (Java <c>ModelValidator.tableEventValidators</c>).</summary>
    public string[] TableEventValidators { get; } =
    [
        "",
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_TableBeforeNew,
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_TableBeforeChange,
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_TableBeforeDelete,
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_TableAfterNew,
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_TableAfterChange,
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_TableAfterDelete,
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_TableAfterNewReplication,
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_TableAfterChangeReplication,
    ];

    /// <summary>The event-validator codes by document timing (Java <c>ModelValidator.documentEventValidators</c>).</summary>
    public string[] DocumentEventValidators { get; } =
    [
        "",
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentBeforePrepare,
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentBeforeVoid,
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentBeforeClose,
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentBeforeReactivate,
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentBeforeReverseCorrect,
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentBeforeReverseAccrual,
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentBeforeComplete,
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentAfterPrepare,
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentAfterComplete,
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentAfterVoid,
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentAfterClose,
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentAfterReactivate,
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentAfterReverseCorrect,
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentAfterReverseAccrual,
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentBeforePost,
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentAfterPost,
    ];

    /// <summary>Registers the validator on the product, the MRP source tables and the order/shipment/movement documents.</summary>
    /// <param name="modelValidationEngine">the validation engine.</param>
    /// <param name="client">the client, or <see langword="null"/>.</param>
    public void Initialize(object modelValidationEngine, MClient? client)
    {
        if (modelValidationEngine is not ModelValidationEngine engine)
        {
            throw new InvalidCastException("ModelValidationEngine expected");
        }

        if (client is not null)
        {
            m_AD_Client_ID = client.GetAD_Client_ID();
        }

        engine.AddModelChange(X_M_Product.Table_Name, this);
        //	MRP Sources.
        foreach (var mrpTableName in MPPMRP.GetSourceTableNames())
        {
            engine.AddModelChange(mrpTableName, this);
        }

        engine.AddDocValidate(X_C_Order.Table_Name, this);
        engine.AddDocValidate(X_M_InOut.Table_Name, this);
        engine.AddDocValidate(X_M_Movement.Table_Name, this);
    }

    /// <summary>Model change hook (Java <c>modelChange</c>).</summary>
    /// <param name="po">the changed record.</param>
    /// <param name="type">the change type.</param>
    /// <returns><see langword="null"/>.</returns>
    public string? ModelChange(PO po, int type)
    {
        Log.Info(po.Get_TableName() + " Type: " + type);
        var isChange = Compiere.Util.ModelValidator.TYPE_AFTER_NEW == type
                       || (Compiere.Util.ModelValidator.TYPE_AFTER_CHANGE == type && MPPMRP.IsChanged(po));
        var isDelete = Compiere.Util.ModelValidator.TYPE_BEFORE_DELETE == type;
        var isReleased = false;
        var isVoided = false;

        //	Update MRP Change Net.
        if (MPPMRP.IsChanged(po)
            && (Compiere.Util.ModelValidator.TYPE_AFTER_CHANGE == type || Compiere.Util.ModelValidator.TYPE_AFTER_NEW == type))
        {
            MPPMRP.SetIsRequired(po, X_PP_Product_Planning.COLUMNNAME_IsRequiredMRP, true, po.Get_TrxName());
        }

        DocAction? doc = null;
        if (po is DocAction docAction)
        {
            doc = docAction;
        }
        else if (po is MOrderLine mOrderLine)
        {
            doc = mOrderLine.getParent();
        }

        if (doc is not null)
        {
            var docStatus = doc.GetDocStatus();
            isReleased = DocAction.STATUS_InProgress == docStatus || DocAction.STATUS_Completed == docStatus;
            isVoided = DocAction.STATUS_Voided == docStatus;
        }

        //	Can we change M_Product.C_UOM_ID?
        if (po is MProduct product
            && Compiere.Util.ModelValidator.TYPE_BEFORE_CHANGE == type
            && po.Is_ValueChanged(X_M_Product.COLUMNNAME_C_UOM_ID)
            && MPPMRP.HasProductRecords(product))
        {
            throw new global::Adempiere.Exceptions.AdempiereException("@SaveUomError@");
        }

        if (isDelete || isVoided || !po.Get_ValueAsBoolean("IsActive"))
        {
            var tableName = po.Get_TableName();
            if (tableName == X_C_Order.Table_Name
                || tableName == X_C_OrderLine.Table_Name
                || tableName == X_PP_Order.Table_Name
                || tableName == X_PP_Order_BOMLine.Table_Name
                || tableName == X_DD_Order.Table_Name
                || tableName == X_DD_OrderLine.Table_Name
                || tableName == X_M_Requisition.Table_Name
                || tableName == X_M_RequisitionLine.Table_Name
                || tableName == X_M_Forecast.Table_Name
                || tableName == X_M_ForecastLine.Table_Name)
            {
                MPPMRP.DeleteMRP(po);
            }
        }
        else if (po is MOrder order)
        {
            //	Create/Update a planning supply when isPurchase Order or when you change DatePromised or DocStatus and is Purchase Order.
            if (isChange && !order.isSOTrx())
            {
                MPPMRP.C_Order(order);
            }
            //	Update MRP when you change the status order to complete or in process for a sales order or you change DatePromised.
            else if (type == Compiere.Util.ModelValidator.TYPE_AFTER_CHANGE && order.isSOTrx())
            {
                if (isReleased || MPPMRP.IsChanged(order))
                {
                    MPPMRP.C_Order(order);
                }
            }
        }
        else if (po is MOrderLine orderLine && isChange)
        {
            var parentOrder = orderLine.getParent();
            //	Create/Update a planning supply when isPurchase Order or you change relevant fields.
            if (!parentOrder.isSOTrx())
            {
                MPPMRP.C_OrderLine(orderLine);
            }
            //	Update MRP when Sales Order have document status in process or complete and you change relevant fields.
            else if (parentOrder.isSOTrx() && isReleased)
            {
                MPPMRP.C_OrderLine(orderLine);
            }
        }
        else if (po is MRequisition requisition && isChange)
        {
            MPPMRP.M_Requisition(requisition);
        }
        else if (po is MRequisitionLine requisitionLine && isChange)
        {
            MPPMRP.M_RequisitionLine(requisitionLine);
        }
        else if (po is MForecast forecast && isChange)
        {
            MPPMRP.M_Forecast(forecast);
        }
        else if (po is MForecastLine forecastLine && isChange)
        {
            MPPMRP.M_ForecastLine(forecastLine);
        }
        else if (po is MDDOrder distributionOrder && isChange)
        {
            MPPMRP.DD_Order(distributionOrder);
        }
        else if (po is MDDOrderLine distributionOrderLine && isChange)
        {
            MPPMRP.DD_OrderLine(distributionOrderLine);
        }
        //	MPPOrder / MPPOrderBOMLine branches: the manufacturing order models are not ported (see the class remarks).

        return null;
    }

    /// <summary>Document validation hook (Java <c>docValidate</c>).</summary>
    /// <param name="po">the record.</param>
    /// <param name="timing">the document timing.</param>
    /// <returns><see langword="null"/>.</returns>
    public string? DocValidate(PO po, int timing)
    {
        Log.Info(po.Get_TableName() + " Timing: " + timing);

        if (po is MOrder order && timing == Compiere.Util.ModelValidator.TIMING_BEFORE_COMPLETE)
        {
            MPPMRP.C_Order(order);
        }

        if (po is MInOut inout && timing == Compiere.Util.ModelValidator.TIMING_AFTER_COMPLETE)
        {
            if (inout.IsSOTrx == "Y")
            {
                foreach (var outline in inout.GetLines())
                {
                    UpdateMPPOrder(outline);
                }
            }
            else
            {
                //	Purchase Receipt.
                foreach (var line in inout.GetLines())
                {
                    const string whereClause = "C_OrderLine_ID=? AND PP_Cost_Collector_ID IS NOT NULL";
                    var olines = new Query(po.GetCtx(), X_C_OrderLine.Table_Name, whereClause, po.Get_TrxName())
                        .SetParameters(line.C_OrderLine_ID)
                        .List<MOrderLine>();
                    foreach (var oline in olines)
                    {
                        if ((oline.QtyOrdered ?? 0m).CompareTo(oline.QtyDelivered ?? 0m) >= 0)
                        {
                            //	Java completes the cost collector (MPPCostCollector.completeIt), sets its doc status/action and saves it.
                            //	MPPCostCollector is not ported (reduced port).
                            Log.Warning("Libero: purchase-receipt cost collector completion not ported (MPPCostCollector) - OrderLine#"
                                        + oline.C_OrderLine_ID);
                            return null;
                        }
                    }
                }
            }
        }
        else if (po is MMovement move && timing == Compiere.Util.ModelValidator.TIMING_AFTER_COMPLETE)
        {
            //	Update Distribution Order Line.
            foreach (var line in move.GetLines(false))
            {
                if (line.DD_OrderLine_ID > 0)
                {
                    var oline = new MDDOrderLine(line.GetCtx(), line.DD_OrderLine_ID, po.Get_TrxName());
                    var locatorTo = new MLocator(line.GetCtx(), line.M_LocatorTo_ID, po.Get_TrxName());
                    var warehouse = MWarehouse.Get(line.GetCtx(), locatorTo.M_Warehouse_ID);
                    if (warehouse is not null && warehouse.IsInTransit == "Y")
                    {
                        oline.QtyInTransit = (oline.QtyInTransit ?? 0m) + (line.MovementQty ?? 0m);
                        oline.ConfirmedQty = 0m;
                    }
                    else
                    {
                        oline.QtyInTransit = (oline.QtyInTransit ?? 0m) - (line.MovementQty ?? 0m);
                        oline.QtyDelivered = (oline.QtyDelivered ?? 0m) + (line.MovementQty ?? 0m);
                    }

                    oline.SaveEx();
                }
            }

            if (move.DD_Order_ID > 0)
            {
                var distributionOrder = new MDDOrder(move.GetCtx(), move.DD_Order_ID, move.Get_TrxName());
                distributionOrder.IsInTransit = IsInTransit(distributionOrder) ? "Y" : "N";
                //	Java: order.reserveStock(order.getLines(true, null)); - MDDOrder.reserveStock is not ported (reduced MDDOrder).
                distributionOrder.SaveEx();
            }
        }

        return null;
    }

    /// <summary>Defines whether a distribution order is in transit (Java <c>isInTransting</c>).</summary>
    /// <param name="order">the distribution order.</param>
    /// <returns><see langword="true"/> when a line has a non-zero in-transit quantity.</returns>
    private static bool IsInTransit(MDDOrder order)
    {
        foreach (var line in order.GetLines(true, null))
        {
            if ((line.QtyInTransit ?? 0m) != 0m)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>User login hook: sets the <c>#IsLiberoEnabled</c> context flag (Java <c>login</c>).</summary>
    /// <param name="adOrgId">the organisation.</param>
    /// <param name="adRoleId">the role.</param>
    /// <param name="adUserId">the user.</param>
    /// <returns><see langword="null"/>.</returns>
    public string? Login(int adOrgId, int adRoleId, int adUserId)
    {
        _ = adOrgId;
        _ = adRoleId;
        _ = adUserId;
        Env.SetContext(Env.GetCtx(), CTX_IsLiberoEnabled, "Y");
        return null;
    }

    /// <summary>The validator applies to the client it was initialised for (Java <c>getAD_Client_ID</c>).</summary>
    /// <returns>the client id.</returns>
    public int GetAD_Client_ID() => m_AD_Client_ID;

    /// <summary>
    /// Updates the make-to-kit manufacturing order of a shipment line (Java <c>updateMPPOrder</c>): finds the in-progress/completed
    /// make-to-kit <c>PP_Order</c> for the line's order line, completes it or updates its shipped quantity, and closes it when there is
    /// nothing left to deliver. Reduced: the <c>MPPOrder</c> model is not ported, so this logs and returns (documented).
    /// </summary>
    /// <param name="outline">the shipment line.</param>
    private static void UpdateMPPOrder(MInOutLine outline)
    {
        //	Java: inout.getMovementType() / MRMALine.getM_InOutLine() / MPPOrder.forC_OrderLine_ID ... (MPPOrder not ported).
        Log.Warning("Libero.updateMPPOrder is not ported (MPPOrder not in the port) - M_InOutLine#" + outline.GetID()
                    + " movementType=" + outline.GetParent()?.MovementType);
    }
}
