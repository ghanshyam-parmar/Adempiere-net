using Adempiere.Core.Domains.Models;
using Adempiere.Eevolution.Freight.Engine;
using Adempiere.Eevolution.Model;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Model.Product;
using Compiere.Util;

namespace Compiere.Freight.Model.Validator;

/// <summary>
/// Model validators for freight: calculates the freight amount of order lines / distribution order lines / outbound-operation lines /
/// packages when the delivery-via rule is Shipper, and rolls the lines' freight up to the document header on completion.
/// Port of <c>org.eevolution.freight.model.validator.Freight</c> (354 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b> Java's generated navigation getters are not emitted by the port's generator, so
/// <c>order.getM_Warehouse()</c> → <c>MWarehouse.Get(ctx, M_Warehouse_ID, trx)</c>, <c>order.getC_BPartner_Location()</c> →
/// <c>new MBPartnerLocation(ctx, C_BPartner_Location_ID, trx)</c>, <c>line.getM_Shipper()</c> → <c>new X_M_Shipper(ctx, M_Shipper_ID, trx)</c>,
/// <c>locator.getM_Warehouse()</c> → <c>MWarehouse.Get(ctx, locator.M_Warehouse_ID, trx)</c>; the <c>MDDOrder</c>/<c>MDDOrderLine</c>/
/// <c>MWMInOutBound</c>/<c>MWMInOutBoundLine</c> classes are reduced ports (see their remarks); <c>Optional</c> → null checks with Java's
/// <c>orElseGet</c> semantics; <c>AtomicReference&lt;BigDecimal&gt;</c> accumulation → a <c>decimal</c> accumulator; the freight cost rule
/// constants are declared in <see cref="MDDOrder"/> / <see cref="MWMInOutBound"/> (Java's generated <c>X_</c> classes carry them; the port's
/// generated ones do not) and the <c>MOrder</c> values ("S"/"L"/"C"/"I") are declared in this class because the port's <c>MOrder</c> keeps them
/// private; <c>isCalculatedFreight(String)</c> stays as Java's (string) parameter.</para>
/// <para><b>Mirrored Java quirk:</b> the package path calls <c>calculate(ctx, C_Currency_ID, locationFromId, locationToId, shipperId,
/// freightCategoryId, ...)</c> with the currency/shipper arguments in the Java order (the Java <c>FreightRuleInterface</c> declares
/// <c>shipperId</c> first) - kept as-is for parity.</para>
/// </remarks>
public class Freight : Compiere.Util.ModelValidator
{
    /// <summary>MOrder.DELIVERYVIARULE_Shipper ("S"; private in the ported MOrder).</summary>
    private const string MORDER_DELIVERYVIARULE_Shipper = "S";

    /// <summary>MOrder.FREIGHTCOSTRULE_Line ("L").</summary>
    private const string MORDER_FREIGHTCOSTRULE_Line = "L";

    /// <summary>MOrder.FREIGHTCOSTRULE_Calculated ("C").</summary>
    private const string MORDER_FREIGHTCOSTRULE_Calculated = "C";

    /// <summary>MOrder.FREIGHTCOSTRULE_FreightIncluded ("I").</summary>
    private const string MORDER_FREIGHTCOSTRULE_FreightIncluded = "I";

    /// <summary>MPackage.DELIVERYVIARULE_Shipper ("S"; Java value from X_M_Package, not declared by the ported MPackage/X_M_Package).</summary>
    private const string MPACKAGE_DELIVERYVIARULE_Shipper = "S";

    /// <summary>The freight engine of the client (Java <c>FreightEngine freightEngine</c>).</summary>
    private FreightEngine? freightEngine;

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

    /// <summary>Registers the validator on the order/distribution/outbound/package tables (Java <c>initialize</c>).</summary>
    /// <param name="modelValidationEngine">the validation engine.</param>
    /// <param name="client">the client, or <see langword="null"/>.</param>
    public void Initialize(object modelValidationEngine, MClient? client)
    {
        if (modelValidationEngine is not ModelValidationEngine engine)
        {
            throw new InvalidCastException("ModelValidationEngine expected");
        }

        int clientId;
        if (client is not null)
        {
            clientId = client.GetAD_Client_ID();
        }
        else
        {
            clientId = GetAD_Client_ID();
        }

        freightEngine = FreightEngineFactory.GetFreightEngine(clientId);
        engine.AddModelChange(X_C_OrderLine.Table_Name, this);
        engine.AddModelChange(X_WM_InOutBoundLine.Table_Name, this);
        engine.AddModelChange(X_DD_OrderLine.Table_Name, this);
        engine.AddModelChange(X_M_Package.Table_Name, this);
        engine.AddModelChange(X_M_PackageLine.Table_Name, this);

        engine.AddDocValidate(X_C_Order.Table_Name, this);
        engine.AddDocValidate(X_DD_Order.Table_Name, this);
        engine.AddDocValidate(X_WM_InOutBound.Table_Name, this);
    }

    /// <summary>The validator applies to the current client (Java <c>getAD_Client_ID</c>).</summary>
    /// <returns>the context client id.</returns>
    public int GetAD_Client_ID() => Env.GetAD_Client_ID(Env.GetCtx());

    /// <summary>No login hook (Java returns <see langword="null"/>).</summary>
    /// <param name="orgId">the organisation.</param>
    /// <param name="roleId">the role.</param>
    /// <param name="userId">the user.</param>
    /// <returns><see langword="null"/>.</returns>
    public string? Login(int orgId, int roleId, int userId)
    {
        _ = orgId;
        _ = roleId;
        _ = userId;
        return null;
    }

    /// <summary>Document validation hook: rolls the lines' freight up to the header when the document is completed.</summary>
    /// <param name="po">the record.</param>
    /// <param name="timing">the document timing.</param>
    /// <returns><see langword="null"/>.</returns>
    public string? DocValidate(PO po, int timing)
    {
        if (Compiere.Util.ModelValidator.TIMING_AFTER_COMPLETE == timing)
        {
            if (po is MOrder order)
            {
                var totalFreight = 0m;
                foreach (var orderLine in order.getLines())
                {
                    totalFreight += orderLine.FreightAmt ?? 0m;
                }

                order.FreightAmt = totalFreight;
                order.SaveEx();
            }

            if (po is MDDOrder distributionOrder)
            {
                var totalFreight = 0m;
                foreach (var orderLine in distributionOrder.GetLines())
                {
                    totalFreight += orderLine.FreightAmt ?? 0m;
                }

                distributionOrder.FreightAmt = totalFreight;
                distributionOrder.SaveEx();
            }

            if (po is MWMInOutBound outboundOrder)
            {
                var totalFreight = 0m;
                foreach (var orderLine in outboundOrder.GetLines(false, null))
                {
                    if (MWMInOutBound.DELIVERYVIARULE_Shipper == orderLine.GetParent().DeliveryViaRule)
                    {
                        totalFreight += orderLine.FreightAmt ?? 0m;
                    }
                }

                outboundOrder.FreightAmt = totalFreight;
                outboundOrder.SaveEx();
            }
        }

        return null;
    }

    /// <summary>Model change hook: calculates the freight of the line (Java <c>modelChange</c>).</summary>
    /// <param name="po">the changed record.</param>
    /// <param name="type">the change type.</param>
    /// <returns><see langword="null"/>.</returns>
    public string? ModelChange(PO po, int type)
    {
        //	Calculate Freight for Sales Order Line.
        if (Compiere.Util.ModelValidator.TYPE_BEFORE_CHANGE == type || Compiere.Util.ModelValidator.TYPE_NEW == type)
        {
            if (po is MOrderLine orderLine)
            {
                var parent = orderLine.getParent();
                if (MORDER_DELIVERYVIARULE_Shipper == parent.DeliveryViaRule)
                {
                    var info = GetFreight(orderLine, null, null);
                    orderLine.FreightAmt = info.GetFreightAmount() * (orderLine.QtyOrdered ?? 0m);
                    if (MORDER_FREIGHTCOSTRULE_FreightIncluded != parent.FreightCostRule && info.GetFreightAmount() != 0m)
                    {
                        var price = (orderLine.PriceActual ?? 0m) + info.GetFreightAmount();
                        orderLine.PriceEntered = price;
                        orderLine.setPriceActual(price);
                        orderLine.setLineNetAmt();
                    }
                }
            }
            else if (po is MDDOrderLine distributionOrderLine)
            {
                //	Calculate Freight for Distribution Order Line.
                if (MDDOrder.DELIVERYVIARULE_Shipper == distributionOrderLine.GetParent().DeliveryViaRule)
                {
                    var info = GetFreight(distributionOrderLine, null, null);
                    distributionOrderLine.FreightRate = info.GetFreightRate();
                    if (info.GetFreightId() != 0)
                    {
                        distributionOrderLine.M_Freight_ID = info.GetFreightId();
                    }

                    distributionOrderLine.FreightAmt = info.GetFreightAmount() * (distributionOrderLine.QtyOrdered ?? 0m);
                }
            }
            else if (po is MWMInOutBoundLine outboundLine)
            {
                //	Calculate Freight for Outbound Order Line.
                if (MWMInOutBound.DELIVERYVIARULE_Shipper == outboundLine.GetParent().DeliveryViaRule)
                {
                    var info = GetFreight(outboundLine);
                    //	Add references.
                    outboundLine.FreightRate = info.GetFreightRate();
                    if (info.GetFreightId() != 0)
                    {
                        outboundLine.M_Freight_ID = info.GetFreightId();
                    }

                    outboundLine.FreightAmt = info.GetFreightAmount() * outboundLine.GetMovementQty();
                }
            }
            else if (po is MPackage packageToCalculate)
            {
                //	Calculate for package.
                if (MPACKAGE_DELIVERYVIARULE_Shipper == packageToCalculate.DeliveryViaRule)
                {
                    var info = GetFreightInfo(packageToCalculate);
                    //	Add references.
                    packageToCalculate.FreightAmt = info.GetFreightAmount();
                    packageToCalculate.FreightRate = info.GetFreightRate();
                    if (info.GetFreightId() != 0)
                    {
                        packageToCalculate.M_Freight_ID = info.GetFreightId();
                    }
                }
            }
        }

        return null;
    }

    /// <summary>Gets freight based on a sales order line and outbound order (Java <c>getFreight(MOrderLine, ...)</c>).</summary>
    /// <param name="orderLine">the sales order line.</param>
    /// <param name="outboundOrder">the outbound order, or <see langword="null"/>.</param>
    /// <param name="outboundOrderLine">the outbound order line, or <see langword="null"/>.</param>
    /// <returns>the freight info.</returns>
    private FreightInfo GetFreight(MOrderLine orderLine, MWMInOutBound? outboundOrder, MWMInOutBoundLine? outboundOrderLine)
    {
        var order = orderLine.getParent();
        var freightInfo = new FreightInfo();
        //	Java: (MWarehouse) order.getM_Warehouse() - the generated navigation getter is not emitted by the port.
        var warehouse = MWarehouse.Get(order.GetCtx(), order.M_Warehouse_ID, order.Get_TrxName());
        var shipper = ResolveShipper(outboundOrder, outboundOrderLine, order.FreightCostRule,
            ShipperOf(orderLine.M_Shipper_ID, orderLine), ShipperOf(order.M_Shipper_ID, order), outboundOrder?.FreightCostRule == MWMInOutBound.FREIGHTCOSTRULE_Line);
        if (shipper is not null)
        {
            var freightCategoryId = outboundOrder is null
                ? (MORDER_FREIGHTCOSTRULE_Line == order.FreightCostRule ? orderLine.M_FreightCategory_ID : order.M_FreightCategory_ID)
                : outboundOrder.M_FreightCategory_ID;
            if (IsCalculatedFreight(order.FreightCostRule) && freightCategoryId > 0)
            {
                var parameters = new Dictionary<string, object?>();
                //	Add extra values.
                var weight = 0m;
                var volume = 0m;
                if (orderLine.M_Product_ID != 0)
                {
                    var product = MProduct.Get(orderLine.GetCtx(), orderLine.M_Product_ID);
                    if (product is not null)
                    {
                        weight = product.Weight ?? 0m;
                        volume = product.Volume ?? 0m;
                        parameters["M_Product_ID"] = product.M_Product_ID;
                    }
                }

                freightEngine = FreightEngineFactory.GetFreightEngine(orderLine.GetAD_Client_ID());
                var partnerLocation = PartnerLocationOf(order, order.C_BPartner_Location_ID);
                return freightEngine.GetFreightRuleFactory(shipper, order.FreightCostRule)
                    .Calculate(order.GetCtx(),
                        shipper.M_Shipper_ID,
                        warehouse?.C_Location_ID ?? 0,
                        partnerLocation?.C_Location_ID ?? 0,
                        freightCategoryId,
                        order.C_Currency_ID,
                        order.DateOrdered,
                        weight,
                        volume,
                        order.Get_TrxName(),
                        parameters);
            }
        }

        return freightInfo;
    }

    /// <summary>Gets freight based on a distribution order line and outbound order (Java <c>getFreight(MDDOrderLine, ...)</c>).</summary>
    /// <param name="orderLine">the distribution order line.</param>
    /// <param name="outboundOrder">the outbound order, or <see langword="null"/>.</param>
    /// <param name="outboundOrderLine">the outbound order line, or <see langword="null"/>.</param>
    /// <returns>the freight info.</returns>
    private FreightInfo GetFreight(MDDOrderLine orderLine, MWMInOutBound? outboundOrder, MWMInOutBoundLine? outboundOrderLine)
    {
        var order = orderLine.GetParent();
        var freightInfo = new FreightInfo();
        var shipper = ResolveShipper(outboundOrder, outboundOrderLine, order.FreightCostRule,
            ShipperOf(orderLine.M_Shipper_ID, orderLine), ShipperOf(order.M_Shipper_ID, order), outboundOrder?.FreightCostRule == MWMInOutBound.FREIGHTCOSTRULE_Line);
        if (shipper is not null)
        {
            var freightCategoryId = outboundOrder is null
                ? (MDDOrder.FREIGHTCOSTRULE_Line == order.FreightCostRule ? orderLine.M_FreightCategory_ID : order.M_FreightCategory_ID)
                : outboundOrder.M_FreightCategory_ID;
            if (IsCalculatedFreight(order.FreightCostRule) && freightCategoryId > 0)
            {
                var parameters = new Dictionary<string, object?>();
                //	Add extra values.
                var weight = 0m;
                var volume = 0m;
                if (orderLine.M_Product_ID != 0)
                {
                    var product = MProduct.Get(orderLine.GetCtx(), orderLine.M_Product_ID);
                    if (product is not null)
                    {
                        weight = product.Weight ?? 0m;
                        volume = product.Volume ?? 0m;
                        parameters["M_Product_ID"] = product.M_Product_ID;
                    }
                }

                freightInfo = freightEngine!.GetFreightRuleFactory(shipper, order.FreightCostRule)
                    .Calculate(order.GetCtx(),
                        shipper.M_Shipper_ID,
                        LocatorWarehouseLocation(orderLine),
                        PartnerLocationOf(order, order.C_BPartner_Location_ID)?.C_Location_ID ?? 0,
                        freightCategoryId,
                        order.GetC_Currency_ID(),
                        order.DateOrdered,
                        weight,
                        volume,
                        order.Get_TrxName(),
                        parameters);
            }
        }

        return freightInfo;
    }

    /// <summary>Gets freight based on a package (Java <c>getFreightInfo(MPackage)</c>).</summary>
    /// <param name="packageToCalculate">the package.</param>
    /// <returns>the freight info.</returns>
    private FreightInfo GetFreightInfo(MPackage packageToCalculate)
    {
        var shipper = packageToCalculate.GetM_Shipper();
        var warehouse = MWarehouse.Get(packageToCalculate.GetCtx(), packageToCalculate.M_Warehouse_ID, packageToCalculate.Get_TrxName());
        var locationFromId = warehouse?.C_Location_ID ?? 0;
        var locationToId = packageToCalculate.GetC_BPartner_Location()?.C_Location_ID ?? 0;
        var freightInfo = new FreightInfo();
        var values = new Dictionary<string, object?>
        {
            ["Width"] = packageToCalculate.Width,
            ["Height"] = packageToCalculate.Height,
            ["Depth"] = packageToCalculate.Depth,
        };
        if (shipper is not null)
        {
            var freightCategoryId = MDDOrder.FREIGHTCOSTRULE_Line == packageToCalculate.FreightCostRule
                ? packageToCalculate.M_FreightCategory_ID
                : packageToCalculate.M_FreightCategory_ID;
            if (IsCalculatedFreight(packageToCalculate.FreightCostRule) && freightCategoryId > 0)
            {
                //	Mirrors Java's argument order (currency first, shipperId at the currency position): see the class remarks.
                return freightEngine!.GetFreightRuleFactory(shipper, packageToCalculate.FreightCostRule)
                    .Calculate(packageToCalculate.GetCtx(),
                        packageToCalculate.GetC_Currency_ID(),
                        locationFromId,
                        locationToId,
                        shipper.M_Shipper_ID,
                        freightCategoryId,
                        packageToCalculate.DateDoc,
                        packageToCalculate.Weight ?? 0m,
                        packageToCalculate.Volume ?? 0m,
                        packageToCalculate.Get_TrxName(),
                        values);
            }
        }

        return freightInfo;
    }

    /// <summary>Gets freight based on an outbound order line (Java <c>getFreight(MWMInOutBoundLine)</c>).</summary>
    /// <param name="orderLine">the outbound line.</param>
    /// <returns>the freight info.</returns>
    private FreightInfo GetFreight(MWMInOutBoundLine orderLine)
    {
        if (orderLine.C_OrderLine_ID > 0)
        {
            return GetFreight(orderLine.GetC_OrderLine()!, orderLine.GetParent(), orderLine);
        }

        if (orderLine.DD_OrderLine_ID > 0)
        {
            var distributionOrderLine = new MDDOrderLine(orderLine.GetCtx(), orderLine.DD_OrderLine_ID, orderLine.Get_TrxName());
            return GetFreight(distributionOrderLine, orderLine.GetParent(), orderLine);
        }

        return new FreightInfo();
    }

    /// <summary>Whether a freight cost rule is one of the calculated ones (Java <c>isCalculatedFreight</c>).</summary>
    /// <param name="freightCostRule">the rule.</param>
    /// <returns>whether it is calculated.</returns>
    private static bool IsCalculatedFreight(string? freightCostRule)
        => MORDER_FREIGHTCOSTRULE_Line == freightCostRule
           || MORDER_FREIGHTCOSTRULE_Calculated == freightCostRule
           || MORDER_FREIGHTCOSTRULE_FreightIncluded == freightCostRule;

    /// <summary>
    /// The shipper selection of the Java <c>Optional.ofNullable(outboundOrder).map(...).orElseGet(...)</c> chain: the outbound order's
    /// shipper (line rule) or the order's shipper when it yields one, otherwise the line/order shipper of the sales/distribution order.
    /// </summary>
    private static X_M_Shipper? ResolveShipper(MWMInOutBound? outboundOrder, MWMInOutBoundLine? outboundOrderLine,
        string? orderFreightCostRule, X_M_Shipper? lineShipper, X_M_Shipper? orderShipper, bool outboundUsesLineRule)
    {
        X_M_Shipper? shipper = null;
        if (outboundOrder is not null)
        {
            shipper = outboundUsesLineRule ? outboundOrderLine?.GetM_Shipper() : outboundOrder.GetM_Shipper();
        }

        if (shipper is null)
        {
            shipper = orderFreightCostRule == MORDER_FREIGHTCOSTRULE_Line ? lineShipper : orderShipper;
        }

        return shipper;
    }

    /// <summary>Location of the line's locator warehouse (Java <c>orderLine.getM_Locator().getM_Warehouse().getC_Location_ID()</c>).</summary>
    private static int LocatorWarehouseLocation(MDDOrderLine orderLine)
    {
        var locator = orderLine.GetM_Locator();
        if (locator is null)
        {
            return 0;
        }

        var warehouse = MWarehouse.Get(orderLine.GetCtx(), locator.M_Warehouse_ID, orderLine.Get_TrxName());
        return warehouse?.C_Location_ID ?? 0;
    }

    /// <summary>Loads a shipper from an id (Java <c>line.getM_Shipper()</c>/<c>order.getM_Shipper()</c> navigation substitutes).</summary>
    private static X_M_Shipper? ShipperOf(int mShipperId, PO owner)
        => mShipperId > 0 ? new X_M_Shipper(owner.GetCtx(), mShipperId, owner.Get_TrxName()) : null;

    /// <summary>Loads a business partner location from an id (Java <c>order.getC_BPartner_Location()</c> navigation substitute).</summary>
    private static MBPartnerLocation? PartnerLocationOf(PO owner, int cBPartnerLocationId)
        => cBPartnerLocationId > 0 ? new MBPartnerLocation(owner.GetCtx(), cBPartnerLocationId, owner.Get_TrxName()) : null;
}
