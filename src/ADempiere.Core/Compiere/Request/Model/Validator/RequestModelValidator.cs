using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Util;

namespace Compiere.Request.Model.Validator;

/// <summary>
/// Request model validator: creates the standard requests (from <c>R_StandardRequestType</c>) on model changes, document events and the
/// project phase/task type links, and clears the request-update invoice link when a draft invoice is deleted.
/// Port of <c>org.compiere.request.model.validator.RequestModelValidator</c> (167 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b> Java's <c>getEventModelValidator().startsWith("T")</c> → null-safe <c>StartsWith</c>; the Java
/// <c>MStandardRequestType.getByTable(entity).stream().filter(...).forEach(...)</c> → the same predicate over the ported
/// <c>List&lt;MStandardRequestType&gt;</c>; <c>MTable.getTableName(ctx, tableId)</c> → <see cref="MTable.GetTableName"/>; the
/// <c>tableEventValidators[type]</c>/<c>documentEventValidators[timing]</c> arrays are the interface restatement every ported validator carries
/// (bounds-guarded); the Y/N flags and the generated table ids are the ported <c>X_</c> constants.</para>
/// </remarks>
public class RequestModelValidator : Compiere.Util.ModelValidator
{
    /// <summary>The event-validator codes by model-change type (Java <c>ModelValidator.tableEventValidators</c>).</summary>
    public string[] TableEventValidators { get; } =
    [
        "",
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_TableBeforeNew, // 1
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_TableBeforeChange, // 2
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_TableBeforeDelete, // 3
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_TableAfterNew, // 4
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_TableAfterChange, // 5
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_TableAfterDelete, // 6
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_TableAfterNewReplication, // 7
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_TableAfterChangeReplication, // 8
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_TableBeforeDeleteReplication, // 9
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

    /// <summary>Registers the validator on the tables the active standard request types listen to (Java <c>initialize</c>).</summary>
    /// <param name="modelValidationEngine">the validation engine.</param>
    /// <param name="client">the client, or <see langword="null"/>.</param>
    public void Initialize(object modelValidationEngine, MClient? client)
    {
        if (modelValidationEngine is not ModelValidationEngine engine)
        {
            throw new InvalidCastException("ModelValidationEngine expected");
        }

        _ = client;
        var standardRequestTypes = new Query(Env.GetCtx(), MStandardRequestType.Table_Name, null, null)
            .SetOnlyActiveRecords(true)
            .SetOrderBy(MStandardRequestType.COLUMNNAME_AD_Table_ID + "," + MStandardRequestType.COLUMNNAME_C_DocType_ID)
            .List<MStandardRequestType>();

        foreach (var tableGroup in standardRequestTypes
                     .Where(standardRequestType => standardRequestType.isValidFromTo()
                                                   && (standardRequestType.EventModelValidator ?? string.Empty).StartsWith("T", StringComparison.Ordinal))
                     .GroupBy(standardRequestType => standardRequestType.AD_Table_ID))
        {
            var tableName = MTable.GetTableName(Env.GetCtx(), tableGroup.Key);
            if (tableName is not null)
            {
                engine.AddModelChange(tableName, this);
            }
        }

        foreach (var tableGroup in standardRequestTypes
                     .Where(standardRequestType => standardRequestType.isValidFromTo()
                                                   && (standardRequestType.EventModelValidator ?? string.Empty).StartsWith("D", StringComparison.Ordinal))
                     .GroupBy(standardRequestType => standardRequestType.AD_Table_ID))
        {
            var tableName = MTable.GetTableName(Env.GetCtx(), tableGroup.Key);
            if (tableName is not null)
            {
                engine.AddDocValidate(tableName, this);
            }
        }
    }

    /// <summary>The validator applies to the current client (Java <c>getAD_Client_ID</c>).</summary>
    /// <returns>the context client id.</returns>
    public int GetAD_Client_ID() => Env.GetAD_Client_ID(Env.GetCtx());

    /// <summary>No login hook (Java returns <see langword="null"/>).</summary>
    /// <param name="adOrgId">the organisation.</param>
    /// <param name="adRoleId">the role.</param>
    /// <param name="adUserId">the user.</param>
    /// <returns><see langword="null"/>.</returns>
    public string? Login(int adOrgId, int adRoleId, int adUserId)
    {
        _ = adOrgId;
        _ = adRoleId;
        _ = adUserId;
        return null;
    }

    /// <summary>Model change hook: creates the standard requests (Java <c>modelChange</c>).</summary>
    /// <param name="entity">the changed record.</param>
    /// <param name="type">the change type.</param>
    /// <returns><see langword="null"/>, or <c>""</c> for the project phase/task branches.</returns>
    public string? ModelChange(PO entity, int type)
    {
        //	#2541 Allow to delete draft or in process invoices generated from a request update.
        if (X_C_Invoice.Table_ID == entity.Get_Table_ID() && Compiere.Util.ModelValidator.TYPE_BEFORE_DELETE == type)
        {
            const string statement = "UPDATE R_RequestUpdate r SET C_InvoiceLine_ID = NULL WHERE "
                                     + "EXISTS (SELECT 1 FROM C_Invoice i INNER JOIN C_InvoiceLine il ON (i.C_Invoice_ID=il.C_Invoice_ID) "
                                     + "WHERE i.DocStatus IN('DR','IP') AND i.C_Invoice_ID=? AND il.C_InvoiceLine_ID = r.C_InvoiceLine_ID)";
            _ = DB.ExecuteUpdate(statement, [entity.GetID()], entity.Get_TrxName());
        }

        var eventValidator = type >= 0 && type < TableEventValidators.Length ? TableEventValidators[type] : string.Empty;

        //	Create Request for Project Phase.
        if (MProjectPhase.Table_ID == entity.Get_Table_ID())
        {
            var projectPhase = (MProjectPhase)entity;
            if (projectPhase is not null && projectPhase.C_Phase_ID > 0)
            {
                var projectTypePhase = new MProjectTypePhase(projectPhase.GetCtx(), projectPhase.C_Phase_ID, projectPhase.Get_TrxName());
                foreach (var standardRequestType in MStandardRequestType.getByTable(entity)
                             .Where(standardRequestType => standardRequestType.GetID() == projectTypePhase.R_StandardRequestType_ID
                                                           && standardRequestType.EventModelValidator == eventValidator
                                                           && standardRequestType.isValid(entity)))
                {
                    _ = standardRequestType.createStandardRequest(entity);
                }

                return string.Empty;
            }
        }

        //	Create Request for Project Task.
        if (MProjectTask.Table_ID == entity.Get_Table_ID())
        {
            var projectTask = (MProjectTask)entity;
            if (projectTask is not null && projectTask.C_Task_ID > 0)
            {
                var projectTypeTask = new MProjectTypeTask(projectTask.GetCtx(), projectTask.C_Task_ID, projectTask.Get_TrxName());
                foreach (var standardRequestType in MStandardRequestType.getByTable(entity)
                             .Where(standardRequestType => standardRequestType.GetID() == projectTypeTask.R_StandardRequestType_ID
                                                           && standardRequestType.EventModelValidator == eventValidator
                                                           && standardRequestType.isValid(entity)))
                {
                    _ = standardRequestType.createStandardRequest(entity);
                }

                return string.Empty;
            }
        }

        //	Create Request for an Entity.
        foreach (var standardRequestType in MStandardRequestType.getByTable(entity)
                     .Where(standardRequestType => standardRequestType.EventModelValidator == eventValidator
                                                   && standardRequestType.isValid(entity)))
        {
            _ = standardRequestType.createStandardRequest(entity);
        }

        return null;
    }

    /// <summary>Document validation hook for the standard request types (Java <c>docValidate</c>).</summary>
    /// <param name="entity">the record.</param>
    /// <param name="timing">the document timing.</param>
    /// <returns><see langword="null"/>.</returns>
    public string? DocValidate(PO entity, int timing)
    {
        var documentStatus = entity.Get_ValueAsString(MStandardRequestType.COLUMNNAME_DocStatus);
        var documentTypeId = entity.Get_ValueAsInt(entity.GetColumnIndex(MStandardRequestType.COLUMNNAME_C_DocType_ID));
        var timingValidator = timing >= 0 && timing < DocumentEventValidators.Length ? DocumentEventValidators[timing] : string.Empty;

        foreach (var standardRequestType in MStandardRequestType.getByTable(entity)
                     .Where(standardRequestType => standardRequestType.EventModelValidator == timingValidator
                                                   && standardRequestType.isValidDocument(entity, documentTypeId, documentStatus)))
        {
            _ = standardRequestType.createStandardRequest(entity);
        }

        return null;
    }
}
