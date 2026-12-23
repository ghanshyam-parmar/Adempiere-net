using Adempiere.Core.Domains.Models;
using Adempiere.Eevolution.Model;
using Compiere.Model;
using Compiere.Util;

namespace Compiere.Wms.Model.Validator;

/// <summary>
/// Warehouse Management model validator: when the delivered quantity of a distribution order line changes and the order quantity still covers
/// it, adds the delivered quantity to the picked quantity of the linked outbound-operation line.
/// Port of <c>org.eevolution.wms.model.validator.WarehouseManagement</c> (97 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b> <c>MDDOrderLine</c> and <c>MWMInOutBoundLine</c> are reduced ports in
/// <see cref="Adempiere.Eevolution.Model"/> (the members used here; see their remarks for the not-ported members);
/// <c>Env.getContext(ctx, "#IsLiberoEnabled").equals("Y")</c> → <see cref="Env.GetContext(IDictionary{string, object?}, string)"/>;
/// <c>BigDecimal.add/compareTo</c> → <c>decimal</c> arithmetic; <c>Env.setContext(ctx, CTX_IsLiberoWMEnabled, true)</c> → the ported
/// string setter with <c>"Y"</c> (the flag value); the event-validator arrays are the interface restatement every ported validator carries.</para>
/// </remarks>
public class WarehouseManagement : Compiere.Util.ModelValidator
{
    /// <summary>Context variable which says if Libero warehouse management is enabled (Java constant).</summary>
    public const string CTX_IsLiberoWMEnabled = "#IsLiberoWMEnabled";

    /// <summary>Logger.</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(WarehouseManagement));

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

    /// <summary>The event-validator codes by document timing (interface restatement).</summary>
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

    /// <summary>Registers the validator for the distribution order line (Java <c>initialize</c>).</summary>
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

        engine.AddModelChange(X_DD_OrderLine.Table_Name, this);
    }

    /// <summary>Model change hook (Java <c>modelChange</c>).</summary>
    /// <param name="po">the changed record.</param>
    /// <param name="type">the change type.</param>
    /// <returns><see langword="null"/>.</returns>
    public string? ModelChange(PO po, int type)
    {
        var isLiberoEnabled = "Y".Equals(Env.GetContext(po.GetCtx(), "#IsLiberoEnabled"), StringComparison.Ordinal);
        Log.Info(po.Get_TableName() + " Type: " + type);
        if (!isLiberoEnabled)
        {
            return null;
        }

        if (po is MDDOrderLine
            && (Compiere.Util.ModelValidator.TYPE_AFTER_CHANGE == type && po.Is_ValueChanged(MDDOrderLine.COLUMNNAME_QtyDelivered)))
        {
            var orderLine = (MDDOrderLine)po;
            var outboundLine = new MWMInOutBoundLine(orderLine.GetCtx(), orderLine.WM_InOutBoundLine_ID, orderLine.Get_TrxName());
            if (outboundLine is not null
                && outboundLine.WM_InOutBoundLine_ID > 0
                && (orderLine.QtyOrdered ?? 0m).CompareTo(orderLine.QtyDelivered ?? 0m) >= 0)
            {
                var pickedQuantity = outboundLine.PickedQty ?? 0m;
                var totalPickedQuantity = pickedQuantity + (orderLine.QtyDelivered ?? 0m);
                outboundLine.PickedQty = totalPickedQuantity;
                outboundLine.SaveEx();
            }
        }

        return null;
    }

    /// <summary>Document validation hook: logs the timing and returns <see langword="null"/> (Java).</summary>
    /// <param name="po">the record.</param>
    /// <param name="timing">the timing.</param>
    /// <returns><see langword="null"/>.</returns>
    public string? DocValidate(PO po, int timing)
    {
        Log.Info(po.Get_TableName() + " Timing: " + timing);
        return null;
    }

    /// <summary>User login hook: sets the <c>#IsLiberoWMEnabled</c> context flag (Java <c>login</c>).</summary>
    /// <param name="adOrgId">the organisation.</param>
    /// <param name="adRoleId">the role.</param>
    /// <param name="adUserId">the user.</param>
    /// <returns><see langword="null"/>.</returns>
    public string? Login(int adOrgId, int adRoleId, int adUserId)
    {
        _ = adOrgId;
        _ = adRoleId;
        _ = adUserId;
        Env.SetContext(Env.GetCtx(), CTX_IsLiberoWMEnabled, "Y");
        return null;
    }

    /// <summary>The client the validator monitors (Java <c>getAD_Client_ID</c>).</summary>
    /// <returns>the client id.</returns>
    public int GetAD_Client_ID() => m_AD_Client_ID;
}
