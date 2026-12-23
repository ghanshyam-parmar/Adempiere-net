using Adempiere.Eevolution.Model;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Model.Lookup;
using Compiere.Util;

namespace Compiere.Project.Services;

/// <summary>
/// Project processor utilities: builds the <c>C_ProjectProcessorLog</c>/<c>C_ProjectProcessorQueued</c>/<c>C_ProjectProcessorChange</c> rows
/// when a project, phase or task changes and formats the changed values for the notification message.
/// Port of <c>org.compiere.project.services.ProjectProcessorService</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b> <c>getColumnLookup(index)</c> is not ported on <see cref="POInfo"/>; the display value of a lookup
/// column is read through <see cref="MLookupFactory.GetLookupInfo(IDictionary{string, object?}, int, int, int)"/> +
/// <see cref="MLookup"/> (the same lookup the grid field uses), falling back to the raw value. Java's
/// <c>get_ColumnName(i)</c> → <see cref="POInfo.GetColumnName(int)"/> (the PO does not expose the column name by index); the
/// <c>MProjectProcessorLog(processor, summary, trxName)</c> constructor already exists in the port.</para>
/// </remarks>
public static class ProjectProcessorService
{
    /// <summary>Event change log: insert (Java <c>MProjectProcessorLog.EVENTCHANGELOG_Insert</c>).</summary>
    public const string EVENTCHANGELOG_Insert = "I";

    /// <summary>Event change log: update.</summary>
    public const string EVENTCHANGELOG_Update = "U";

    /// <summary>PO info cache (Java <c>p_info</c>).</summary>
    private static POInfo? p_info;

    /// <summary>Columns whose change is reported to the processor.</summary>
    public static readonly string[] LISTEN_COLUMNS =
    [
        MProject.COLUMNNAME_ProjectManager_ID,
        MProject.COLUMNNAME_Name,
        MProject.COLUMNNAME_Description,
        MProject.COLUMNNAME_Note,
        MProject.COLUMNNAME_C_ProjectStatus_ID,
        MProject.COLUMNNAME_DateLastAction,
        MProject.COLUMNNAME_PriorityRule,
        MProject.COLUMNNAME_DateStartSchedule,
        MProject.COLUMNNAME_DateFinishSchedule,
        MProject.COLUMNNAME_DateStart,
        MProject.COLUMNNAME_DateFinish,
        MProject.COLUMNNAME_DateDeadline,
        MProject.COLUMNNAME_DateContract,
        MProject.COLUMNNAME_IsIndefinite,
        MProject.COLUMNNAME_IsActive,
        MProject.COLUMNNAME_DateLastAlert,
        MProject.COLUMNNAME_M_PriceList_Version_ID,
        MProject.COLUMNNAME_ProjInvoiceRule,
        MProject.COLUMNNAME_C_BPartner_ID,
        MProject.COLUMNNAME_PlannedAmt,
        MProject.COLUMNNAME_PlannedQty,
        MProjectPhase.COLUMNNAME_Help,
        MProjectPhase.COLUMNNAME_Responsible_ID,
        MProjectPhase.COLUMNNAME_PercentageCompleted,
        MProjectPhase.COLUMNNAME_DurationEstimated,
        MProjectPhase.COLUMNNAME_DurationReal,
        MProjectPhase.COLUMNNAME_IsRecurrent,
        MProjectPhase.COLUMNNAME_FrequencyType,
        MProjectPhase.COLUMNNAME_Frequency,
        MProjectPhase.COLUMNNAME_RunsMax,
        MProjectPhase.COLUMNNAME_RunsRemaining,
        MProjectPhase.COLUMNNAME_DateNextRun,
        MProjectPhase.COLUMNNAME_DateLastRun,
        MProjectPhase.COLUMNNAME_StartDate,
        MProjectPhase.COLUMNNAME_EndDate,
        MProjectPhase.COLUMNNAME_IsMilestone,
        MProjectTask.COLUMNNAME_DateFinish,
        MProjectTask.COLUMNNAME_C_ProjectTaskCategory_ID,
    ];

    /// <summary>Columns excluded from the change message.</summary>
    public static readonly string[] EXCLUDE_COLUMNS = [MProject.COLUMNNAME_DateLastAlert];

    /// <summary>Responsible columns shown in every message.</summary>
    public static readonly string[] RESPONSIBLE_COLUMNS =
    [
        MProject.COLUMNNAME_ProjectManager_ID,
        MProjectPhase.COLUMNNAME_Responsible_ID,
    ];

    /// <summary>Info columns shown in every message.</summary>
    public static readonly string[] INFO_COLUMNS =
    [
        MProject.COLUMNNAME_CreatedBy,
        MProject.COLUMNNAME_C_ProjectStatus_ID,
        MProject.COLUMNNAME_PriorityRule,
        MProject.COLUMNNAME_DueType,
        MProject.COLUMNNAME_C_ProjectCategory_ID,
        MProject.COLUMNNAME_C_ProjectClass_ID,
        MProject.COLUMNNAME_C_ProjectGroup_ID,
    ];

    /// <summary>Time columns shown in every message.</summary>
    public static readonly string[] TIME_COLUMNS =
    [
        MProject.COLUMNNAME_DateStartSchedule,
        MProject.COLUMNNAME_DateFinishSchedule,
        MProject.COLUMNNAME_DateStart,
        MProject.COLUMNNAME_DateFinish,
        MProjectPhase.COLUMNNAME_StartDate,
        MProjectPhase.COLUMNNAME_EndDate,
        MProjectPhase.COLUMNNAME_DateDeadline,
        MProjectPhase.COLUMNNAME_PercentageCompleted,
    ];

    /// <summary>The display value of a column value (Java <c>getDisplayValue</c>).</summary>
    /// <param name="columnName">the column name.</param>
    /// <param name="entity">the record.</param>
    /// <returns>the formatted value, or <c>"--"</c> when there is none.</returns>
    public static string GetDisplayValue(string columnName, PO? entity)
    {
        if (entity is null)
        {
            return "--";
        }

        var value = entity.Get_Value(columnName);
        if (value is null)
        {
            return "--";
        }

        if (p_info is null || p_info.GetAD_Table_ID() != entity.Get_Table_ID())
        {
            p_info = POInfo.GetPOInfo(entity.GetCtx(), entity.Get_Table_ID(), entity.Get_TrxName());
        }

        if (p_info is null)
        {
            return entity.Get_ValueAsString(columnName) ?? string.Empty;
        }

        var retValue = value.ToString() ?? string.Empty;
        var index = entity.GetColumnIndex(columnName);
        if (index < 0)
        {
            return retValue;
        }

        var displayType = p_info.GetColumnDisplayType(index);
        if (DisplayType.IsText(displayType) || displayType == DisplayType.YesNo)
        {
            return retValue;
        }

        //	For Date
        if (DisplayType.IsDate(displayType))
        {
            try
            {
                var dateFormat = DisplayType.GetDateFormat(displayType);
                return dateFormat.Format(Convert.ToDateTime(value, System.Globalization.CultureInfo.InvariantCulture));
            }
            catch (Exception exception)
            {
                _ = exception;
                return retValue;
            }
        }

        //	For Number
        if (DisplayType.IsNumeric(displayType))
        {
            try
            {
                var numberFormat = DisplayType.GetNumberFormat(displayType);
                return numberFormat.Format(Convert.ToDecimal(value, System.Globalization.CultureInfo.InvariantCulture));
            }
            catch (Exception exception)
            {
                _ = exception;
                return retValue;
            }
        }

        //	Lookup
        try
        {
            var columnId = MColumn.GetColumn_ID(entity.Get_TableName() ?? string.Empty, columnName);
            if (columnId > 0)
            {
                var lookupInfo = MLookupFactory.GetLookupInfo(entity.GetCtx(), 0, columnId, displayType);
                if (lookupInfo is not null)
                {
                    var lookup = new MLookup(lookupInfo, 0);
                    var display = lookup.GetDisplay(value);
                    if (display is not null)
                    {
                        return display;
                    }
                }
            }
        }
        catch (Exception exception)
        {
            _ = exception;
        }

        //	Other
        return retValue;
    }

    /// <summary>
    /// Builds a processor log with the queued recipients and the changed columns of a project/phase/task record
    /// (Java <c>runProjectProcessor</c>).
    /// </summary>
    /// <param name="entity">the changed record.</param>
    /// <param name="currentProcessor">the processor, or <see langword="null"/> to find it from the project type/category.</param>
    /// <param name="summary">the summary prefix.</param>
    /// <param name="eventChangeLog">the event change log code (<c>I</c>/<c>U</c>).</param>
    /// <returns>the created log, or <see langword="null"/> when no processor matched.</returns>
    public static MProjectProcessorLog? RunProjectProcessor(PO entity, MProjectProcessor? currentProcessor,
        string summary, string? eventChangeLog)
    {
        MProject? project = null;
        MProjectPhase? projectPhase = null;
        MProjectTask? projectTask = null;
        MProjectProcessorLog? projectProcessorLog = null;

        //	Set Project / Phase / Task
        if (entity is MProject projectEntity)
        {
            project = projectEntity;
        }
        else if (entity is MProjectPhase phaseEntity)
        {
            projectPhase = phaseEntity;
            project = phaseEntity.GetC_Project();
        }
        else if (entity is MProjectTask taskEntity)
        {
            projectTask = taskEntity;
            projectPhase = new MProjectPhase(entity.GetCtx(), taskEntity.C_ProjectPhase_ID, entity.Get_TrxName());
            project = projectPhase.GetC_Project();
        }

        if (currentProcessor is null)
        {
            var processors = new Query(entity.GetCtx(), MProjectProcessor.Table_Name, "", entity.Get_TrxName())
                .SetOrderBy(MProjectProcessor.COLUMNNAME_C_ProjectType_ID + "," + MProjectProcessor.COLUMNNAME_C_ProjectTaskCategory_ID)
                .List<MProjectProcessor>();
            foreach (var mProjectProcessor in processors)
            {
                if (project is null)
                {
                    continue;
                }

                if (project.GetAD_Client_ID() != mProjectProcessor.AD_Client_ID)
                {
                    continue;
                }

                if (currentProcessor is null)
                {
                    currentProcessor = mProjectProcessor;
                }

                if (project.Get_ValueAsInt(project.GetColumnIndex("C_ProjectType_ID")) == mProjectProcessor.C_ProjectType_ID)
                {
                    currentProcessor = mProjectProcessor;
                }

                if (projectTask is not null
                    && projectTask.C_ProjectTaskCategory_ID == mProjectProcessor.C_ProjectTaskCategory_ID)
                {
                    currentProcessor = mProjectProcessor;
                    break;
                }
            }
        }

        if (currentProcessor is not null)
        {
            var no = currentProcessor.DeleteLog();
            summary += "Logs deleted=" + no;

            projectProcessorLog = new MProjectProcessorLog(currentProcessor, summary, entity.Get_TrxName());
            projectProcessorLog.EventChangeLog = eventChangeLog;
            if (!projectProcessorLog.Save())
            {
                throw new AdempiereException("@SaveError@ @C_ProjectProcessorLog_ID@");
            }

            var addQueuedCount = 0;
            var updatedBy = entity.Get_ValueAsInt(entity.GetColumnIndex("UpdatedBy"));

            //	Process Project
            if (entity.Get_Table_ID() == MProject.Table_ID && project is not null && project.ProjectManager_ID != 0)
            {
                if (AddQueued(projectProcessorLog, updatedBy, project.ProjectManager_ID, null))
                {
                    addQueuedCount++;
                }
            }

            //	Process Project Phase
            if (entity.Get_Table_ID() == MProjectPhase.Table_ID)
            {
                if (projectPhase is not null && projectPhase.Responsible_ID != 0
                    && AddQueued(projectProcessorLog, updatedBy, projectPhase.Responsible_ID, null))
                {
                    addQueuedCount++;
                }

                if (project is not null && project.ProjectManager_ID != 0
                    && AddQueued(projectProcessorLog, updatedBy, project.ProjectManager_ID, null))
                {
                    addQueuedCount++;
                }
            }

            //	Process Project Task
            if (entity.Get_Table_ID() == MProjectTask.Table_ID)
            {
                if (projectTask is not null && projectTask.Responsible_ID != 0
                    && AddQueued(projectProcessorLog, updatedBy, projectTask.Responsible_ID, null))
                {
                    addQueuedCount++;
                }

                if (projectPhase is not null && projectPhase.Responsible_ID != 0
                    && AddQueued(projectProcessorLog, updatedBy, projectPhase.Responsible_ID, null))
                {
                    addQueuedCount++;
                }

                if (project is not null && project.ProjectManager_ID != 0
                    && AddQueued(projectProcessorLog, updatedBy, project.ProjectManager_ID, null))
                {
                    addQueuedCount++;
                }
            }

            //	Project Members
            if (project is not null)
            {
                var members = MProjectMember.GetMembers(project);
                foreach (var projectMember in members)
                {
                    if (AddQueued(projectProcessorLog, updatedBy, projectMember.AD_User_ID, projectMember.NotificationType))
                    {
                        addQueuedCount++;
                    }
                }
            }

            //	Add Changes
            if (addQueuedCount > 0)
            {
                _ = AddChanges(projectProcessorLog, entity);
            }
        }

        return projectProcessorLog;
    }

    /// <summary>Adds a queued recipient to the log (Java <c>addQueued</c>).</summary>
    private static bool AddQueued(MProjectProcessorLog pLog, int updatedById, int userId, string? notificationType)
    {
        var user = MUser.Get(pLog.GetCtx(), userId);
        if (user is not null && user.AD_User_ID == updatedById && user.IsIncludeOwnChanges != "Y")
        {
            return false;
        }

        var queued = new MProjectProcessorQueued(pLog, userId);
        if (notificationType is not null && notificationType != queued.NotificationType)
        {
            queued.NotificationType = notificationType;
        }

        if (notificationType is null && queued.NotificationType is null)
        {
            queued.NotificationType = "X"; // NOTIFICATIONTYPE_None
        }

        if ((queued.IsNewRecord() || queued.Is_Changed()) && !queued.Save())
        {
            throw new AdempiereException("@SaveError@ @C_ProjectProcessorQueued_ID@");
        }

        return true;
    }

    /// <summary>Adds the changed columns as <c>C_ProjectProcessorChange</c> rows (Java <c>addChanges</c>).</summary>
    private static int AddChanges(MProjectProcessorLog log, PO entity)
    {
        var columnChanges = 0;
        var pInfo = POInfo.GetPOInfo(entity.GetCtx(), entity.Get_Table_ID(), entity.Get_TrxName());
        for (var i = 0; i < entity.GetColumnCount(); i++)
        {
            var columnName = pInfo?.GetColumnName(i) ?? string.Empty;
            var isCreated = log.EventChangeLog is not null
                            && log.EventChangeLog == EVENTCHANGELOG_Insert
                            && (columnName == MProjectProcessorLog.COLUMNNAME_Created
                                || columnName == MProjectProcessorLog.COLUMNNAME_CreatedBy);
            if ((entity.Is_ValueChanged(i) && IsListenColumn(columnName)) || isCreated)
            {
                var change = new MProjectProcessorChange(entity.GetCtx(), 0, entity.Get_TrxName());
                change.Set_ValueOfColumn("C_ProjectProcessorLog_ID", log.C_ProjectProcessorLog_ID);
                change.AD_Table_ID = entity.Get_Table_ID();
                change.Record_ID = entity.GetID();
                change.AD_Column_ID = MColumn.GetColumn_ID(entity.Get_TableName() ?? string.Empty, columnName);
                change.NewValue = GetDisplayValue(columnName, entity);
                if (!change.Save())
                {
                    throw new AdempiereException("@SaveError@ @C_ProjectProcessorQueued_ID@");
                }

                columnChanges++;
            }
        }

        return columnChanges;
    }

    /// <summary>Whether a column change is reported (Java <c>isListenColumn</c>).</summary>
    /// <param name="column">the column name.</param>
    /// <returns><see langword="true"/> when the column is listened to.</returns>
    public static bool IsListenColumn(string? column)
    {
        if (column is not null)
        {
            foreach (var listen in LISTEN_COLUMNS)
            {
                if (listen == column)
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>Whether a column is excluded from the message (Java <c>isExcludeColumn</c>).</summary>
    /// <param name="column">the column name.</param>
    /// <returns><see langword="true"/> when the column is excluded.</returns>
    public static bool IsExcludeColumn(string? column)
    {
        if (column is not null)
        {
            foreach (var exclude in EXCLUDE_COLUMNS)
            {
                if (exclude == column)
                {
                    return true;
                }
            }
        }

        return false;
    }
}
