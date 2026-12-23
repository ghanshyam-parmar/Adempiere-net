using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Crm.Model.Validator;

/// <summary>
/// Validator for the Sales Management module: synchronises the opportunity amount with the order grand total after an order or order line is
/// created/changed.
/// Port of <c>org.compiere.crm.model.validator.CustomerRelationshipManagement</c> (163 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b> Java's <c>line.getC_Order()</c> navigation getter is not emitted by the port's generator; the
/// ported <c>MOrderLine</c> exposes <see cref="MOrderLine.getParent"/> for exactly that lookup; <c>MOrder.Table_Name</c>/
/// <c>MOrderLine.Table_Name</c> are the generated <c>X_C_Order</c>/<c>X_C_OrderLine</c> table names; <c>order.get_ValueAsInt("C_Opportunity_ID")</c>
/// is the generated <c>C_Opportunity_ID</c> property; the event-validator arrays are the interface restatement every ported validator carries.</para>
/// </remarks>
public class CustomerRelationshipManagement : Compiere.Util.ModelValidator
{
    /// <summary>Logger.</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(CustomerRelationshipManagement));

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

    /// <summary>The event-validator codes by document timing (empty: the Java doc-validate registration is commented out).</summary>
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

    /// <summary>Registers the validator for orders and order lines (Java <c>initialize</c>).</summary>
    /// <param name="modelValidationEngine">the validation engine.</param>
    /// <param name="client">the client, or <see langword="null"/> for a global validator.</param>
    public void Initialize(object modelValidationEngine, MClient? client)
    {
        if (modelValidationEngine is not ModelValidationEngine engine)
        {
            throw new InvalidCastException("ModelValidationEngine expected");
        }

        if (client is not null)
        {
            m_AD_Client_ID = client.GetAD_Client_ID();
            Log.Info(client.ToString());
        }
        else
        {
            Log.Info("Initializing global validator: " + this);
        }

        //	Tables to be monitored.
        engine.AddModelChange(X_C_Order.Table_Name, this);
        engine.AddModelChange(X_C_OrderLine.Table_Name, this);
        //	Documents to be monitored (commented out in Java: engine.addDocValidate(MInvoice.Table_Name, this)).
    }

    /// <summary>Model change hook (Java <c>modelChange</c>).</summary>
    /// <param name="po">the changed record.</param>
    /// <param name="type">the change type.</param>
    /// <returns><see langword="null"/>.</returns>
    public string? ModelChange(PO po, int type)
    {
        Log.Info(po.Get_TableName() + " Type: " + type);

        if (po.Get_TableName() == X_C_Order.Table_Name
            && (type == Compiere.Util.ModelValidator.TYPE_AFTER_NEW || type == Compiere.Util.ModelValidator.TYPE_AFTER_CHANGE))
        {
            SyncOpportunity((MOrder)po);
        }

        if (po.Get_TableName() == X_C_OrderLine.Table_Name
            && (type == Compiere.Util.ModelValidator.TYPE_AFTER_NEW || type == Compiere.Util.ModelValidator.TYPE_AFTER_CHANGE))
        {
            var line = (MOrderLine)po;
            //	Java: MOrder order = (MOrder) line.getC_Order(); - the ported MOrderLine exposes getParent() for that lookup.
            var order = line.getParent();
            SyncOpportunity(order);
        }

        return null;
    }

    /// <summary>Sets the opportunity amount to the order's grand total when the order is the opportunity's linked order.</summary>
    /// <param name="order">the order.</param>
    private static void SyncOpportunity(MOrder order)
    {
        var opId = order.C_Opportunity_ID;
        if (opId > 0)
        {
            var op = new MOpportunity(order.GetCtx(), opId, order.Get_TrxName());
            if (op is not null && op.C_Order_ID == order.C_Order_ID)
            {
                op.OpportunityAmt = order.GrandTotal;
            }

            op?.SaveEx();
        }
    }

    /// <summary>Document validation hook: no-op in Java.</summary>
    /// <param name="po">the record.</param>
    /// <param name="timing">the timing.</param>
    /// <returns><see langword="null"/>.</returns>
    public string? DocValidate(PO po, int timing)
    {
        _ = po;
        _ = timing;
        return null;
    }

    /// <summary>User login hook: logs the user id and returns <see langword="null"/>.</summary>
    /// <param name="adOrgId">the organisation.</param>
    /// <param name="adRoleId">the role.</param>
    /// <param name="adUserId">the user.</param>
    /// <returns><see langword="null"/>.</returns>
    public string? Login(int adOrgId, int adRoleId, int adUserId)
    {
        _ = adOrgId;
        _ = adRoleId;
        Log.Info("AD_User_ID=" + adUserId);
        return null;
    }

    /// <summary>The client the validator monitors (Java <c>getAD_Client_ID</c>).</summary>
    /// <returns>the client id, or -1 for a global validator.</returns>
    public int GetAD_Client_ID() => m_AD_Client_ID;

    /// <inheritdoc />
    public override string ToString() => "SalesMgmtValidator";
}
