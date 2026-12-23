using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Cost;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Project.Model.Validator;

/// <summary>
/// Project model validator: copies the project's account dimensions onto the order/invoice/payment lines that reference it, and keeps the
/// project balance in step when a payment is completed or reversed.
/// Port of <c>org.eevolution.project.model.validator.ProjectModelValidator</c> (149 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b> Java's generated navigation getters <c>payment.getC_Project()</c> (and <c>MProject</c> via the
/// payment) are not emitted by the port's generator, so the project is loaded from <c>C_Project_ID</c> (same record); the Y/N flag
/// <c>isReceipt()</c> is the generated <c>IsReceipt</c> string compared with <c>"Y"</c>; the generated model table-name constants live on the
/// <c>X_</c> classes the port emits (<c>X_C_Payment.Table_Name</c> etc.); <c>project.ProjectBalanceAmt</c> is a read-only generated property, so
/// it is written with <see cref="PO.Set_ValueOfColumn(string?, object?)"/> (the write path <c>MProject</c> itself uses).</para>
/// </remarks>
public class ProjectModelValidator : Compiere.Util.ModelValidator
{
    /// <summary>The event-validator codes by model-change type (interface restatement, as in the other ported validators).</summary>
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

    /// <summary>Registers the validator on payments (document), orders, order lines, invoices, invoice lines and payments.</summary>
    /// <param name="modelValidationEngine">the validation engine.</param>
    /// <param name="client">the client, or <see langword="null"/>.</param>
    public void Initialize(object modelValidationEngine, MClient? client)
    {
        if (modelValidationEngine is not ModelValidationEngine engine)
        {
            throw new InvalidCastException("ModelValidationEngine expected");
        }

        _ = client;
        //	Check when a payment is completed.
        engine.AddDocValidate(X_C_Payment.Table_Name, this);
        //	Set Account dimension based on project if this not exist.
        engine.AddModelChange(X_C_Order.Table_Name, this);
        engine.AddModelChange(X_C_OrderLine.Table_Name, this);
        engine.AddModelChange(X_C_Invoice.Table_Name, this);
        engine.AddModelChange(X_C_InvoiceLine.Table_Name, this);
        engine.AddModelChange(X_C_Payment.Table_Name, this);
    }

    /// <summary>The validator applies to the current client (Java <c>getAD_Client_ID</c>).</summary>
    /// <returns>the context client id.</returns>
    public int GetAD_Client_ID() => Env.GetAD_Client_ID(Env.GetCtx());

    /// <summary>No login hook (Java returns <c>""</c>).</summary>
    /// <param name="adOrgId">the organisation.</param>
    /// <param name="adRoleId">the role.</param>
    /// <param name="adUserId">the user.</param>
    /// <returns>an empty string.</returns>
    public string? Login(int adOrgId, int adRoleId, int adUserId)
    {
        _ = adOrgId;
        _ = adRoleId;
        _ = adUserId;
        return string.Empty;
    }

    /// <summary>Model change hook: fills the project's account dimensions on the dependent record (Java <c>modelChange</c>).</summary>
    /// <param name="entity">the changed record.</param>
    /// <param name="type">the change type.</param>
    /// <returns><see langword="null"/>.</returns>
    public string? ModelChange(PO entity, int type)
    {
        if (Compiere.Util.ModelValidator.TYPE_BEFORE_CHANGE == type)
        {
            var projectId = entity.Get_ValueAsInt(entity.GetColumnIndex(MProject.COLUMNNAME_C_Project_ID));
            if (projectId > 0)
            {
                var project = new MProject(entity.GetCtx(), projectId, entity.Get_TrxName());

                if (entity.GetColumnIndex(MProject.COLUMNNAME_C_Campaign_ID) > 0
                    && entity.Get_ValueAsInt(entity.GetColumnIndex(MProject.COLUMNNAME_C_Campaign_ID)) <= 0
                    && project.C_Campaign_ID > 0)
                {
                    entity.Set_ValueOfColumn(MProject.COLUMNNAME_C_Campaign_ID, project.C_Campaign_ID);
                }

                if (entity.GetColumnIndex(MProject.COLUMNNAME_C_Activity_ID) > 0
                    && entity.Get_ValueAsInt(entity.GetColumnIndex(MProject.COLUMNNAME_C_Activity_ID)) <= 0
                    && project.C_Activity_ID > 0)
                {
                    entity.Set_ValueOfColumn(MProject.COLUMNNAME_C_Activity_ID, project.C_Activity_ID);
                }

                if (entity.GetColumnIndex(MProject.COLUMNNAME_User1_ID) > 0
                    && entity.Get_ValueAsInt(entity.GetColumnIndex(MProject.COLUMNNAME_User1_ID)) <= 0
                    && project.User1_ID > 0)
                {
                    entity.Set_ValueOfColumn(MProject.COLUMNNAME_User1_ID, project.User1_ID);
                }

                if (entity.GetColumnIndex(MProject.COLUMNNAME_User2_ID) > 0
                    && entity.Get_ValueAsInt(entity.GetColumnIndex(MProject.COLUMNNAME_User2_ID)) <= 0
                    && project.User2_ID > 0)
                {
                    entity.Set_ValueOfColumn(MProject.COLUMNNAME_User2_ID, project.User2_ID);
                }

                if (entity.GetColumnIndex(MProject.COLUMNNAME_User3_ID) > 0
                    && entity.Get_ValueAsInt(entity.GetColumnIndex(MProject.COLUMNNAME_User3_ID)) <= 0
                    && project.User3_ID > 0)
                {
                    entity.Set_ValueOfColumn(MProject.COLUMNNAME_User3_ID, project.User3_ID);
                }

                if (entity.GetColumnIndex(MProject.COLUMNNAME_User4_ID) > 0
                    && entity.Get_ValueAsInt(entity.GetColumnIndex(MProject.COLUMNNAME_User4_ID)) <= 0
                    && project.User4_ID > 0)
                {
                    entity.Set_ValueOfColumn(MProject.COLUMNNAME_User4_ID, project.User4_ID);
                }
            }
        }

        return null;
    }

    /// <summary>
    /// Document validation hook: updates the project balance when a payment is completed (or reverses the update when the payment is
    /// reversed) (Java <c>docValidate</c>).
    /// </summary>
    /// <param name="entity">the record.</param>
    /// <param name="timing">the document timing.</param>
    /// <returns><see langword="null"/>.</returns>
    public string? DocValidate(PO entity, int timing)
    {
        if (X_C_Payment.Table_ID == entity.Get_Table_ID()
            && entity.Get_ValueAsInt(entity.GetColumnIndex(MProject.COLUMNNAME_C_Project_ID)) > 0)
        {
            var payment = (MPayment)entity;
            //	Java: (MProject) payment.getC_Project() - the generated navigation getter is not emitted by the port.
            var project = new MProject(payment.GetCtx(), payment.C_Project_ID, payment.Get_TrxName());
            var paymentAmount = payment.PayAmt ?? 0m;
            if (payment.C_Currency_ID != project.C_Currency_ID)
            {
                paymentAmount = MConversionRate.Convert(
                    entity.GetCtx(),
                    paymentAmount,
                    project.C_Currency_ID,
                    payment.C_Currency_ID,
                    payment.DateAcct,
                    payment.C_ConversionType_ID,
                    GetAD_Client_ID(),
                    payment.GetAD_Org_ID()) ?? 0m;
            }

            //	Get payment with project link.
            if (Compiere.Util.ModelValidator.TIMING_AFTER_COMPLETE == timing && payment.Reversal_ID <= 0)
            {
                var balance = project.ProjectBalanceAmt ?? 0m;
                if (payment.IsReceipt == "Y")
                {
                    project.Set_ValueOfColumn(MProject.COLUMNNAME_ProjectBalanceAmt, balance + paymentAmount);
                }
                else
                {
                    project.Set_ValueOfColumn(MProject.COLUMNNAME_ProjectBalanceAmt, balance - paymentAmount);
                }

                project.SaveEx();
            }

            if (payment.Reversal_ID > 0
                && (Compiere.Util.ModelValidator.TIMING_AFTER_REVERSECORRECT == timing
                    || Compiere.Util.ModelValidator.TIMING_AFTER_REVERSEACCRUAL == timing))
            {
                var balance = project.ProjectBalanceAmt ?? 0m;
                if (payment.IsReceipt == "Y")
                {
                    project.Set_ValueOfColumn(MProject.COLUMNNAME_ProjectBalanceAmt, balance - paymentAmount);
                }
                else
                {
                    project.Set_ValueOfColumn(MProject.COLUMNNAME_ProjectBalanceAmt, balance + paymentAmount);
                }

                project.SaveEx();
            }
        }

        return null;
    }
}
