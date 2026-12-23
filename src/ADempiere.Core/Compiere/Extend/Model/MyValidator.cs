using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Extend.Model;

/// <summary>
/// Validator example implementation (client-level validator configured on the GardenWorld client): logs order changes and order
/// before-prepare, and remembers the logged-in user/role.
/// Port of <c>compiere.model.MyValidator</c> (extend module, 263 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b> Java's <c>orderDiscount(MOrder)</c> example method is dead code (its call is inside a Java block
/// comment and the whole method is never invoked) and is not ported; <c>beforeSaveProperties()</c> is a Java-only hook of the old
/// <c>ModelValidator</c> (the ported interface has no such member; the port's own <c>ModelValidationEngine.BeforeSaveProperties</c> exists but
/// this Java method only contains commented-out examples and a role lookup whose effect is a no-op); the event-validator arrays are the
/// interface restatement every ported validator carries.</para>
/// </remarks>
public class MyValidator : Compiere.Util.ModelValidator
{
    /// <summary>Logger.</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MyValidator));

    /// <summary>Client (Java <c>m_AD_Client_ID = -1</c>).</summary>
    private int m_AD_Client_ID = -1;

    /// <summary>User (Java <c>m_AD_User_ID = -1</c>).</summary>
    private int m_AD_User_ID = -1;

    /// <summary>Role (Java <c>m_AD_Role_ID = -1</c>).</summary>
    private int m_AD_Role_ID = -1;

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

    /// <summary>Registers the validator on orders (Java <c>initialize</c>).</summary>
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
            Log.Info(client.ToString());
        }
        else
        {
            Log.Info("Initializing global validator: " + this);
        }

        //	We want to be informed when C_Order is created/changed.
        engine.AddModelChange(X_C_Order.Table_Name, this);
        //	We want to validate Order before preparing.
        engine.AddDocValidate(X_C_Order.Table_Name, this);
    }

    /// <summary>Model change hook (Java <c>modelChange</c>).</summary>
    /// <param name="po">the changed record.</param>
    /// <param name="type">the change type.</param>
    /// <returns><see langword="null"/>.</returns>
    public string? ModelChange(PO po, int type)
    {
        if (po.Get_TableName() == "C_Order" && type == Compiere.Util.ModelValidator.TYPE_CHANGE)
        {
            _ = (MOrder)po;
            Log.Info(po.ToString());
        }

        return null;
    }

    /// <summary>Document validation hook (Java <c>docValidate</c>).</summary>
    /// <param name="po">the record.</param>
    /// <param name="timing">the timing.</param>
    /// <returns><see langword="null"/>.</returns>
    public string? DocValidate(PO po, int timing)
    {
        Log.Info(po.Get_TableName() + " Timing: " + timing);

        //	Ignore all after Complete events.
        if (timing == Compiere.Util.ModelValidator.TIMING_AFTER_COMPLETE)
        {
            return null;
        }

        if (timing == Compiere.Util.ModelValidator.TIMING_BEFORE_PREPARE)
        {
            if (po.Get_TableName() == X_C_Order.Table_Name)
            {
                //	The Java "Order Discount Example" is inside a block comment - only the log call runs.
                Log.Info(po.ToString());
            }
        }

        return null;
    }

    /// <summary>User login hook (Java <c>login</c>).</summary>
    /// <param name="adOrgId">the organisation.</param>
    /// <param name="adRoleId">the role.</param>
    /// <param name="adUserId">the user.</param>
    /// <returns><see langword="null"/>.</returns>
    public string? Login(int adOrgId, int adRoleId, int adUserId)
    {
        _ = adOrgId;
        Log.Info("AD_User_ID=" + adUserId);
        m_AD_User_ID = adUserId;
        m_AD_Role_ID = adRoleId;
        return null;
    }

    /// <summary>The client the validator monitors (Java <c>getAD_Client_ID</c>).</summary>
    /// <returns>the client id.</returns>
    public int GetAD_Client_ID() => m_AD_Client_ID;

    /// <inheritdoc />
    public override string ToString()
    {
        var sb = new System.Text.StringBuilder("MyValidator[Order@Gardenworld");
        _ = sb.Append(']');
        return sb.ToString();
    }
}
