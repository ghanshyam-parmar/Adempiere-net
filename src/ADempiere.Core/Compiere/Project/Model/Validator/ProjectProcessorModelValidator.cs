using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Project.Services;
using Compiere.Util;

namespace Compiere.Project.Model.Validator;

/// <summary>
/// Project processor model validator: queues the project-processor notifications when a project, phase or task is created or one of the
/// monitored columns changes, and keeps <c>DueType</c>/<c>DateLastAlert</c> in step with the schedule dates.
/// Port of <c>org.compiere.project.model.validator.ProjectProcessorModelValidator</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b> <c>MProjectProcessorLog.EVENTCHANGELOG_Insert</c>/<c>Update</c> are exposed on
/// <see cref="ProjectProcessorService"/> (the ported log model only carries the generated column); the project line level is read through the
/// generated <c>ProjectLineLevel</c> property and compared with the Java values (<c>P</c>, <c>A</c>) declared here because the ported
/// <see cref="MProject"/> keeps its own constants private.</para>
/// </remarks>
public class ProjectProcessorModelValidator : Compiere.Util.ModelValidator
{
    /// <summary>Project line level: project (Java <c>MProject.PROJECTLINELEVEL_Project</c>).</summary>
    private const string PROJECTLINELEVEL_Project = "P";

    /// <summary>Project line level: phase.</summary>
    private const string PROJECTLINELEVEL_Phase = "A";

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

    /// <summary>The event-validator codes by document timing (empty here, as in Java).</summary>
    public string[] DocumentEventValidators { get; } =
    [
        "",
    ];

    /// <summary>Registers the validator for the project, phase and task tables (Java <c>initialize</c>).</summary>
    /// <param name="modelValidationEngine">the validation engine.</param>
    /// <param name="client">the client, or <see langword="null"/>.</param>
    public void Initialize(object modelValidationEngine, MClient? client)
    {
        if (modelValidationEngine is not ModelValidationEngine engine)
        {
            throw new InvalidCastException("ModelValidationEngine expected");
        }

        _ = client;
        engine.AddModelChange(MProject.Table_Name, this);
        engine.AddModelChange(MProjectPhase.Table_Name, this);
        engine.AddModelChange(MProjectTask.Table_Name, this);
    }

    /// <summary>The validator applies to every client (Java returns 0).</summary>
    /// <returns>0.</returns>
    public int GetAD_Client_ID() => 0;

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

    /// <summary>Model change hook (Java <c>modelChange</c>).</summary>
    /// <param name="po">the changed record.</param>
    /// <param name="type">the change type.</param>
    /// <returns><see langword="null"/>.</returns>
    public string? ModelChange(PO po, int type)
    {
        var tableName = po.Get_TableName();
        if (tableName is null
            || (tableName != MProject.Table_Name
                && tableName != MProjectPhase.Table_Name
                && tableName != MProjectTask.Table_Name))
        {
            return null;
        }

        if (type != Compiere.Util.ModelValidator.TYPE_AFTER_NEW
            && (type != Compiere.Util.ModelValidator.TYPE_AFTER_CHANGE || !ColumnsValid(po)))
        {
            return null;
        }

        var eventChangeLog = type == Compiere.Util.ModelValidator.TYPE_AFTER_NEW
            ? ProjectProcessorService.EVENTCHANGELOG_Insert
            : ProjectProcessorService.EVENTCHANGELOG_Update;

        if (po.Get_Table_ID() == MProjectPhase.Table_ID || po.Get_Table_ID() == MProjectTask.Table_ID)
        {
            MProject? project;
            if (po.Get_Table_ID() == MProjectPhase.Table_ID)
            {
                var projectPhase = new MProjectPhase(po.GetCtx(), po.GetID(), po.Get_TrxName());
                project = projectPhase.GetC_Project();
                if (project?.ProjectLineLevel == PROJECTLINELEVEL_Project)
                {
                    return null;
                }
            }
            else
            {
                var projectTask = new MProjectTask(po.GetCtx(), po.GetID(), po.Get_TrxName());
                var projectPhase = new MProjectPhase(po.GetCtx(), projectTask.C_ProjectPhase_ID, po.Get_TrxName());
                project = projectPhase.GetC_Project();
                if (project is not null
                    && (project.ProjectLineLevel == PROJECTLINELEVEL_Project
                        || project.ProjectLineLevel == PROJECTLINELEVEL_Phase))
                {
                    return null;
                }
            }
        }

        if (!po.Is_ValueChanged(MProject.COLUMNNAME_DueType))
        {
            var dueType = po.Get_ValueAsString(MProject.COLUMNNAME_DueType);
            if (po.Is_ValueChanged(MProject.COLUMNNAME_DateStartSchedule)
                && !string.IsNullOrEmpty(dueType)
                && dueType == "7")
            {
                po.Set_ValueOfColumn(MProject.COLUMNNAME_DueType, null);
                po.Set_ValueOfColumn(MProject.COLUMNNAME_DateLastAlert, null);
                _ = po.Save();
            }
            else if ((po.Is_ValueChanged(MProject.COLUMNNAME_DateFinishSchedule)
                      || po.Is_ValueChanged(MProject.COLUMNNAME_DateDeadline))
                     && (dueType == "5" || dueType == "3"))
            {
                po.Set_ValueOfColumn(MProject.COLUMNNAME_DueType, "7");
                po.Set_ValueOfColumn(MProject.COLUMNNAME_DateLastAlert, null);
                _ = po.Save();
            }
        }

        _ = ProjectProcessorService.RunProjectProcessor(po, null, string.Empty, eventChangeLog);
        return null;
    }

    /// <summary>Document validation hook (Java returns <see langword="null"/>).</summary>
    /// <param name="po">the record.</param>
    /// <param name="timing">the timing.</param>
    /// <returns><see langword="null"/>.</returns>
    public string? DocValidate(PO po, int timing)
    {
        _ = po;
        _ = timing;
        return null;
    }

    /// <summary>The columns changed by the record (Java <c>columnsChanged</c>).</summary>
    /// <param name="entity">the record.</param>
    /// <returns>the changed column names.</returns>
    private static List<string> ColumnsChanged(PO entity)
    {
        var result = new List<string>();
        var pInfo = POInfo.GetPOInfo(entity.GetCtx(), entity.Get_Table_ID(), entity.Get_TrxName());
        for (var i = 0; i < entity.GetColumnCount(); i++)
        {
            if (entity.Is_ValueChanged(i))
            {
                result.Add(pInfo?.GetColumnName(i) ?? string.Empty);
            }
        }

        return result;
    }

    /// <summary>Whether a changed column is monitored (Java <c>columnsValids</c>).</summary>
    /// <param name="entity">the record.</param>
    /// <returns><see langword="true"/> when one changed column is listened to.</returns>
    private static bool ColumnsValid(PO entity)
    {
        foreach (var columnName in ColumnsChanged(entity))
        {
            if (ProjectProcessorService.IsListenColumn(columnName))
            {
                return true;
            }
        }

        return false;
    }
}
