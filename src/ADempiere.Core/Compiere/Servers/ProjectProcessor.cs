using Adempiere.Core.Domains.Models;
using Adempiere.Spin.Queue.Notification;
using Adempiere.Eevolution.Model;
using Compiere.Model;
using Compiere.Model.Support;
using Compiere.Model.Core;
using Compiere.Util;

namespace Compiere.Servers;

/// <summary>
/// Project processor: sends the start-date, due and overdue alerts of projects/phases/tasks, advances timed-out project statuses and
/// delivers the queued notifications of manual project changes.
/// Port of <c>org.compiere.server.ProjectProcessor</c> (the inner <c>ScheduleChange</c> helper becomes <see cref="ScheduleChange"/>).
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions / gaps:</b></para>
/// <list type="bullet">
/// <item><c>org.eevolution.model.MProjectProcessor</c> â†’ <see cref="Compiere.Model.MProjectProcessor"/> (the ported model).</item>
/// <item>Java's <c>ProjectProcessorService</c> is ported (<see cref="Compiere.Project.Services.ProjectProcessorService"/>): the changed
/// columns are filtered with its <c>isExcludeColumn</c>, the message renders the RESPONSIBLE/INFO/TIME column blocks through its
/// <c>getDisplayValue</c>, and the queued recipients come from <c>C_ProjectProcessorLog</c> rows the validator/processor service creates
/// (the model validator <c>ProjectProcessorModelValidator</c> is ported too).</item>
/// <item>The notification queue does not transport file attachments; these notifications have none anyway.</item>
/// <item><c>java.util.Properties ctx</c> â†’ <see cref="IDictionary{TKey,TValue}"/> of <c>string, object?</c>.</item>
/// </list>
/// </remarks>
public class ProjectProcessor : AdempiereServer
{
    /// <summary>Due type: scheduled (generated <c>X_C_Project.DUETYPE_Scheduled</c>).</summary>
    public const string DUETYPE_Scheduled = "7";

    /// <summary>Due type: due.</summary>
    public const string DUETYPE_Due = "5";

    /// <summary>Due type: overdue.</summary>
    public const string DUETYPE_Overdue = "3";

    /// <summary>Notification type: e-mail.</summary>
    public const string NOTIFICATIONTYPE_EMail = "E";

    /// <summary>Notification type: notice.</summary>
    public const string NOTIFICATIONTYPE_Notice = "N";

    /// <summary>Notification type: e-mail plus notice.</summary>
    public const string NOTIFICATIONTYPE_EMailPlusNotice = "B";

    /// <summary>Event change log: insert.</summary>
    public const string EVENTCHANGELOG_Insert = "I";

    /// <summary>Event change log: update.</summary>
    public const string EVENTCHANGELOG_Update = "U";

    private readonly MProjectProcessor m_model;
    private string m_summary = string.Empty;
    private PO? m_PO;
    private readonly List<string> m_columns = [];
    private readonly List<string?> m_Values = [];
    private MProject? m_Project;
    private MProjectPhase? m_ProjectPhase;
    private MProjectTask? m_ProjectTask;
    private string m_PrefixSubject = string.Empty;
    private string m_PrefixTextMail = string.Empty;
    private string m_TextNotice = string.Empty;
    private MMailText? m_MailText;
    private string m_ExtraMsg = string.Empty;
    private bool isScheduled;

    /// <summary>Creates the project processor for its dictionary row (Java <c>ProjectProcessor(MProjectProcessor)</c>).</summary>
    /// <param name="model">the <c>C_ProjectProcessor</c> row.</param>
    public ProjectProcessor(MProjectProcessor model)
        : base(model.Name)
    {
        m_model = model;
        SetProcessor(model);
        //	Java: super(model, 60) - 1 minute delay.
        SetSleepSeconds(60);
    }

    /// <summary>The dictionary row (port-only accessor).</summary>
    public MProjectProcessor GetModel() => m_model;

    /// <inheritdoc />
    public override string? GetProcessorName() => m_model.Name;

    /// <inheritdoc />
    public override bool CanDoWork()
    {
        var dateNextRun = m_model.GetDateNextRun(true);
        return dateNextRun is null || DateTime.Now >= dateNextRun.Value;
    }

    /// <inheritdoc />
    public override bool DoWork()
    {
        m_summary = string.Empty;
        m_MailText = new MMailText(Env.GetCtx(), m_model.R_MailText_ID, null);
        ClearGlobals();
        //	Process queued manual changes.
        ProcessQueued();
        //	Process scheduled changes.
        ProcessProjects();
        ProcessQueued();
        return true;
    }

    /// <summary>The server info line (Java <c>getServerInfo</c>).</summary>
    public string GetServerInfo() => "#" + GetWorkCount() + " - Last=" + m_summary;

    private void ProcessProjects()
    {
        ProcessStartDateAlert();
        ProcessStatus();
        ProcessDueAlert();
        ProcessOverDueAlert();
    }

    /// <summary>Delivers the queued notifications of the processor logs (Java <c>processQueued</c>).</summary>
    private void ProcessQueued()
    {
        const string whereClause = " EXISTS (SELECT 1"
                                   + " FROM C_ProjectProcessorQueued q"
                                   + " WHERE q.SendEmail='N' AND q.C_ProjectProcessorLog_ID = C_ProjectProcessorLog.C_ProjectProcessorLog_ID )";
        var pLogs = m_model.GetProcessorLogs(whereClause);
        foreach (var projectProcessorLog in pLogs)
        {
            var loadMsj = LoadMsgToSend(projectProcessorLog);
            var queued = projectProcessorLog.GetQueued("SendEmail='N'");
            foreach (var projectProcessorQueued in queued)
            {
                if (loadMsj)
                {
                    var notificationType = string.IsNullOrEmpty(projectProcessorQueued.NotificationType)
                        ? NOTIFICATIONTYPE_EMail
                        : projectProcessorQueued.NotificationType;
                    if (notificationType == NOTIFICATIONTYPE_EMail)
                    {
                        SendEmail(projectProcessorQueued);
                    }
                    else if (notificationType == NOTIFICATIONTYPE_EMailPlusNotice)
                    {
                        SendEmail(projectProcessorQueued);
                        CreateNotice(projectProcessorQueued);
                    }
                    else if (notificationType == NOTIFICATIONTYPE_Notice)
                    {
                        CreateNotice(projectProcessorQueued);
                    }
                }

                projectProcessorQueued.SendEMail = "Y";
                _ = projectProcessorQueued.Save();
            }

            ClearGlobals();
        }
    }

    /// <summary>Sends one queued e-mail through the ported notifier (Java <c>sendEmail</c>).</summary>
    /// <param name="queued">the queued notification.</param>
    /// <returns>always <see langword="true"/>.</returns>
    private bool SendEmail(MProjectProcessorQueued queued)
    {
        var recipient = MUser.Get(Env.GetCtx(), queued.AD_User_ID);
        m_MailText?.SetUser(recipient);
        if (m_PO is not null)
        {
            m_MailText?.SetPO(m_PO);
        }

        try
        {
            var header = m_MailText?.GetMailHeader() ?? string.Empty;
            var subject = (!string.IsNullOrEmpty(header) ? header + " " : string.Empty) + m_PrefixSubject;
            var message = m_MailText is not null && m_MailText.R_MailText_ID != 0 ? m_MailText.GetMailText(true) : string.Empty;

            var notifier = new DefaultNotifier()
                .WithContext(Env.GetCtx())
                .ClearMessage()
                .WithApplicationType(DefaultNotifier.DefaultNotificationType_UserDefined)
                .WithText(m_PrefixTextMail + (message ?? string.Empty) + "\n")
                .WithDescription(subject);
            if (m_model.Supervisor_ID != 0)
            {
                _ = notifier.WithUserId(m_model.Supervisor_ID);
            }

            _ = notifier.AddRecipient(queued.AD_User_ID);
            if (m_PO is not null)
            {
                _ = notifier.WithEntity(m_PO);
            }

            _ = notifier.AddToQueue();
        }
        catch (Exception exception)
        {
            Log.Severe("sendEmail - " + exception.Message);
        }

        return true;
    }

    /// <summary>Creates the notice of a queued notification (Java <c>createNotice</c>).</summary>
    /// <param name="queued">the queued notification.</param>
    /// <returns>whether the notice was saved.</returns>
    private bool CreateNotice(MProjectProcessorQueued queued)
    {
        var to = MUser.Get(Env.GetCtx(), queued.AD_User_ID);
        if (to.AD_User_ID != 0 && m_PO is not null)
        {
            var note = new MNote(Env.GetCtx(), "Error", to.AD_User_ID, m_PO.Get_TrxName());
            note.SetRecord(m_PO.Get_Table_ID(), m_PO.GetID());
            note.Reference = m_PrefixSubject;
            note.TextMsg = m_TextNotice;
            if (!note.Save())
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Advances the project, phase and task statuses whose timeout has expired (Java <c>processStatus</c>).</summary>
    private void ProcessStatus()
    {
        var currentDate = DateTime.Today;
        foreach (var table in new[] { MProject.Table_Name, MProjectPhase.Table_Name, MProjectTask.Table_Name })
        {
            var whereClause = "EXISTS (SELECT 1 FROM C_ProjectStatus ps"
                              + " WHERE ps.C_ProjectStatus_ID = " + table + ".C_ProjectStatus_ID"
                              + " AND ps.TimeoutDays > 0 AND ps.Next_Status_ID > 0"
                              + " AND " + table + ".DateLastAction + ps.TimeoutDays < ?) ";
            new ScheduleChange(Env.GetCtx(), table, whereClause, m_model.Get_TrxName())
                .SetAlertMessageColumn("@C_ProjectStatus_ID@ @HasBeenChanged@")
                .IsNextProjectStatus()
                .SetParameters(currentDate)
                .ProcessScheduleChanges();
        }
    }

    /// <summary>The start-date alert pass (Java <c>processStartDateAlert</c>).</summary>
    private void ProcessStartDateAlert()
    {
        isScheduled = true;
        var currentDate = DateTime.Today;
        var daysBeforeStart = m_model.Get_ValueAsInt(m_model.GetColumnIndex("DaysBeforeStart"));
        var whereClauseGeneral = "(DateStartSchedule IS NOT NULL AND DateStartSchedule - ? <= ? AND DateStartSchedule > ?)"
                                 + " AND DueType = ?";
        var parameters = new List<object?> { daysBeforeStart, currentDate, currentDate, DUETYPE_Scheduled };
        whereClauseGeneral += " AND (DateLastAlert IS NULL OR DateLastAlert<>?)";
        parameters.Add(currentDate);

        var whereClause = string.Empty;
        if (m_model.C_ProjectType_ID != 0)
        {
            whereClause += " AND C_ProjectType_ID = ?";
            parameters.Add(m_model.C_ProjectType_ID);
        }

        new ScheduleChange(Env.GetCtx(), MProject.Table_Name, whereClauseGeneral + whereClause, m_model.Get_TrxName())
            .SetColumns("DueType", "DateLastAlert")
            .SetValues(DUETYPE_Scheduled, currentDate)
            .SetAlertMessageColumn("@C_Project_ID@ @IsFor@ @Start@")
            .SetParameters(parameters)
            .ProcessScheduleChanges();

        whereClause = string.Empty;
        if (m_model.C_ProjectType_ID != 0)
        {
            whereClause += " AND EXISTS (SELECT 1 FROM C_Project p WHERE p.C_Project_ID = C_ProjectPhase.C_Project_ID AND p.C_ProjectType_ID = ?)";
            parameters.Add(m_model.C_ProjectType_ID);
        }

        new ScheduleChange(Env.GetCtx(), MProjectPhase.Table_Name, whereClauseGeneral + whereClause, m_model.Get_TrxName())
            .SetColumns("DueType", "DateLastAlert")
            .SetValues(DUETYPE_Scheduled, currentDate)
            .SetAlertMessageColumn("@C_ProjectPhase_ID@ @IsFor@ @Start@")
            .SetParameters(parameters)
            .ProcessScheduleChanges();

        whereClause = string.Empty;
        if (m_model.C_ProjectType_ID != 0)
        {
            whereClause += " AND EXISTS (SELECT 1 FROM C_Project p"
                           + " INNER JOIN C_ProjectPhase ph ON (p.C_Project_ID = ph.C_Project_ID)"
                           + " WHERE ph.C_ProjectPhase_ID = C_ProjectTask.C_ProjectPhase_ID AND p.C_ProjectType_ID = ?)";
        }

        if (m_model.C_ProjectTaskCategory_ID != 0)
        {
            whereClause += " AND C_ProjectTaskCategory_ID=?";
            parameters.Add(m_model.C_ProjectTaskCategory_ID);
        }

        new ScheduleChange(Env.GetCtx(), MProjectTask.Table_Name, whereClauseGeneral + whereClause, m_model.Get_TrxName())
            .SetColumns("DueType", "DateLastAlert")
            .SetValues(DUETYPE_Scheduled, currentDate)
            .SetAlertMessageColumn("@C_ProjectTask_ID@ @IsFor@ @Start@")
            .SetParameters(parameters)
            .ProcessScheduleChanges();
    }

    /// <summary>The due-alert pass (Java <c>processDueAlert</c>).</summary>
    private void ProcessDueAlert()
    {
        if (m_model.OverdueAlertDays == 0)
        {
            return;
        }

        isScheduled = true;
        var currentDate = DateTime.Today;
        var whereClauseGeneral = "(COALESCE(DateDeadLine,DateFinishSchedule) IS NOT NULL) AND (DueType IS NULL OR DueType=?)"
                                 + " AND (COALESCE(DateDeadline,DateFinishSchedule) + ? <= ? AND COALESCE(DateDeadline,DateFinishSchedule) + ? > ?)";
        var parameters = new List<object?>
        {
            DUETYPE_Scheduled, m_model.OverdueAlertDays, currentDate, m_model.OverdueAlertDays, currentDate,
        };

        var whereClause = "AND  (DateFinish IS NULL) ";
        if (m_model.C_ProjectType_ID != 0)
        {
            whereClause += "AND (C_ProjectType_ID = ?) ";
            parameters.Add(m_model.C_ProjectType_ID);
        }

        new ScheduleChange(Env.GetCtx(), MProject.Table_Name, whereClauseGeneral + whereClause, m_model.Get_TrxName())
            .SetColumns("DueType", "DateLastAlert")
            .SetValues(DUETYPE_Due, currentDate)
            .SetAlertMessageColumn("@C_Project_ID@ @IsDue@")
            .SetParameters(parameters)
            .ProcessScheduleChanges();

        whereClause = "AND  (EndDate IS NULL) ";
        if (m_model.C_ProjectType_ID != 0)
        {
            whereClause += "AND EXISTS (SELECT 1 FROM C_Project p WHERE p.C_Project_ID = C_ProjectPhase.C_Project_ID AND p.C_ProjectType_ID = ?)";
            parameters.Add(m_model.C_ProjectType_ID);
        }

        new ScheduleChange(Env.GetCtx(), MProjectPhase.Table_Name, whereClauseGeneral + whereClause, m_model.Get_TrxName())
            .SetColumns("DueType", "DateLastAlert")
            .SetValues(DUETYPE_Due, currentDate)
            .SetAlertMessageColumn("@C_ProjectPhase_ID@ @IsDue@")
            .SetParameters(parameters)
            .ProcessScheduleChanges();

        whereClause = "AND  (DateFinish IS NULL) ";
        if (m_model.C_ProjectType_ID != 0)
        {
            whereClause += " AND (EXISTS (SELECT 1 FROM C_Project p"
                           + " INNER JOIN C_ProjectPhase ph ON (p.C_Project_ID = ph.C_Project_ID)"
                           + " WHERE ph.C_ProjectPhase_ID = C_ProjectTask.C_ProjectPhase_ID AND p.C_ProjectType_ID = ?))";
            parameters.Add(m_model.C_ProjectType_ID);
        }

        if (m_model.C_ProjectTaskCategory_ID != 0)
        {
            whereClause += " AND (C_ProjectTaskCategory_ID=?)";
            parameters.Add(m_model.C_ProjectTaskCategory_ID);
        }

        new ScheduleChange(Env.GetCtx(), MProjectTask.Table_Name, whereClauseGeneral + whereClause, m_model.Get_TrxName())
            .SetColumns("DueType", "DateLastAlert")
            .SetValues(DUETYPE_Due, currentDate)
            .SetAlertMessageColumn("@C_ProjectTask_ID@ @IsDue@")
            .SetParameters(parameters)
            .ProcessScheduleChanges();
    }

    /// <summary>The overdue-alert pass (Java <c>processOverDueAlert</c>).</summary>
    private void ProcessOverDueAlert()
    {
        if (m_model.OverdueAssignDays == 0)
        {
            return;
        }

        isScheduled = true;
        var currentDate = DateTime.Today;
        var whereClauseGeneral = "(COALESCE(DateDeadLine,DateFinishSchedule) IS NOT NULL) AND (DueType IS NULL OR DueType=?)"
                                 + " AND (COALESCE(DateDeadline,DateFinishSchedule) + ? >= ? AND COALESCE(DateDeadline,DateFinishSchedule) + ? < ?)";
        var parameters = new List<object?>
        {
            DUETYPE_Scheduled, m_model.OverdueAssignDays, currentDate, m_model.OverdueAssignDays, currentDate,
        };

        var whereClause = "AND  (DateFinish IS NULL) ";
        if (m_model.C_ProjectType_ID != 0)
        {
            whereClause += "AND (C_ProjectType_ID = ?) ";
            parameters.Add(m_model.C_ProjectType_ID);
        }

        new ScheduleChange(Env.GetCtx(), MProject.Table_Name, whereClauseGeneral + whereClause, m_model.Get_TrxName())
            .SetColumns("DueType", "DateLastAlert")
            .SetValues(DUETYPE_Overdue, currentDate)
            .SetAlertMessageColumn("@C_Project_ID@ @OverDue@")
            .SetParameters(parameters)
            .ProcessScheduleChanges();

        whereClause = "AND  (EndDate IS NULL) ";
        if (m_model.C_ProjectType_ID != 0)
        {
            whereClause += "AND EXISTS (SELECT 1 FROM C_Project p WHERE p.C_Project_ID = C_ProjectPhase.C_Project_ID AND p.C_ProjectType_ID = ?)";
            parameters.Add(m_model.C_ProjectType_ID);
        }

        new ScheduleChange(Env.GetCtx(), MProjectPhase.Table_Name, whereClauseGeneral + whereClause, m_model.Get_TrxName())
            .SetColumns("DueType", "DateLastAlert")
            .SetValues(DUETYPE_Overdue, currentDate)
            .SetAlertMessageColumn("@C_ProjectPhase_ID@ @OverDue@")
            .SetParameters(parameters)
            .ProcessScheduleChanges();

        whereClause = "AND  (DateFinish IS NULL) ";
        if (m_model.C_ProjectType_ID != 0)
        {
            whereClause += " AND (EXISTS (SELECT 1 FROM C_Project p"
                           + " INNER JOIN C_ProjectPhase ph ON (p.C_Project_ID = ph.C_Project_ID)"
                           + " WHERE ph.C_ProjectPhase_ID = C_ProjectTask.C_ProjectPhase_ID AND p.C_ProjectType_ID = ?))";
            parameters.Add(m_model.C_ProjectType_ID);
        }

        if (m_model.C_ProjectTaskCategory_ID != 0)
        {
            whereClause += " AND (C_ProjectTaskCategory_ID=?)";
            parameters.Add(m_model.C_ProjectTaskCategory_ID);
        }

        new ScheduleChange(Env.GetCtx(), MProjectTask.Table_Name, whereClauseGeneral + whereClause, m_model.Get_TrxName())
            .SetColumns("DueType", "DateLastAlert")
            .SetValues(DUETYPE_Overdue, currentDate)
            .SetAlertMessageColumn("@C_ProjectTask_ID@ @OverDue@")
            .SetParameters(parameters)
            .ProcessScheduleChanges();
    }

    /// <summary>Loads the changed values and the message of a processor log (Java <c>loadMsgToSend</c>, reduced - see remarks).</summary>
    /// <param name="log">the processor log.</param>
    /// <returns>whether there was a change to report.</returns>
    private bool LoadMsgToSend(MProjectProcessorLog log)
    {
        var changes = log.GetChange(null);
        if (changes.Length == 0)
        {
            return false;
        }

        MProjectStatus? status = null;
        var nameHeader = string.Empty;
        var itemStatus = string.Empty;
        MUser? createdBy = null;
        MUser? updatedBy = null;

        foreach (var change in changes)
        {
            if (m_PO is null)
            {
                if (change.AD_Table_ID == MProject.Table_ID)
                {
                    m_Project = new MProject(Env.GetCtx(), change.Record_ID, change.Get_TrxName());
                    m_PO = m_Project;
                }
                else if (change.AD_Table_ID == MProjectPhase.Table_ID)
                {
                    m_ProjectPhase = new MProjectPhase(Env.GetCtx(), change.Record_ID, change.Get_TrxName());
                    m_Project = m_ProjectPhase.GetC_Project();
                    m_PO = m_ProjectPhase;
                }
                else if (change.AD_Table_ID == MProjectTask.Table_ID)
                {
                    m_ProjectTask = new MProjectTask(Env.GetCtx(), change.Record_ID, change.Get_TrxName());
                    m_ProjectPhase = new MProjectPhase(Env.GetCtx(), m_ProjectTask.C_ProjectPhase_ID, m_ProjectTask.Get_TrxName());
                    m_Project = m_ProjectPhase?.GetC_Project();
                    m_PO = m_ProjectPhase;
                }
            }

            if (m_PO is not null && isScheduled)
            {
                m_ExtraMsg = m_PO.Get_ValueAsString("AlertMessage") ?? string.Empty;
            }

            if (change.AD_Column_ID != 0)
            {
                var col = MColumn.Get(change.GetCtx(), change.AD_Column_ID);
                m_columns.Add(col.GetColumnName() ?? string.Empty);
                m_Values.Add(change.NewValue);
            }
        }

        if (m_Project is not null)
        {
            m_PrefixSubject = "[" + m_Project.Name;
        }

        if (m_ProjectTask is not null)
        {
            m_PrefixTextMail = Msg.ParseTranslation(Env.GetCtx(), "@C_ProjectTask_ID@") + " #" + m_ProjectTask.SeqNo;
            m_PrefixSubject += (string.IsNullOrEmpty(m_PrefixSubject) ? string.Empty : " - ") + m_PrefixTextMail;
            nameHeader = m_ProjectTask.Name ?? string.Empty;
            createdBy = MUser.Get(Env.GetCtx(), m_ProjectTask.Get_ValueAsInt(m_ProjectTask.GetColumnIndex("CreatedBy")));
            updatedBy = MUser.Get(Env.GetCtx(), m_ProjectTask.Get_ValueAsInt(m_ProjectTask.GetColumnIndex("UpdatedBy")));
            if (m_ProjectTask.C_ProjectStatus_ID != 0)
            {
                status = MProjectStatus.Get(Env.GetCtx(), m_ProjectTask.C_ProjectStatus_ID);
                itemStatus = "(" + status?.Name + ")";
            }
        }
        else if (m_ProjectPhase is not null)
        {
            m_PrefixTextMail = Msg.ParseTranslation(Env.GetCtx(), "@C_ProjectPhase_ID@") + " #" + m_ProjectPhase.SeqNo;
            m_PrefixSubject += (string.IsNullOrEmpty(m_PrefixSubject) ? string.Empty : " - ") + m_PrefixTextMail;
            nameHeader = m_ProjectPhase.Name ?? string.Empty;
            createdBy = MUser.Get(Env.GetCtx(), m_ProjectPhase.Get_ValueAsInt(m_ProjectPhase.GetColumnIndex("CreatedBy")));
            updatedBy = MUser.Get(Env.GetCtx(), m_ProjectPhase.Get_ValueAsInt(m_ProjectPhase.GetColumnIndex("UpdatedBy")));
            if (m_ProjectPhase.C_ProjectStatus_ID != 0)
            {
                status = MProjectStatus.Get(Env.GetCtx(), m_ProjectPhase.C_ProjectStatus_ID);
                itemStatus = "(" + status?.Name + ")";
            }
        }
        else if (m_Project is not null)
        {
            m_PrefixTextMail = Msg.ParseTranslation(Env.GetCtx(), "@C_Project_ID@") + " " + m_Project.Name;
            createdBy = MUser.Get(Env.GetCtx(), m_Project.Get_ValueAsInt(m_Project.GetColumnIndex("CreatedBy")));
            updatedBy = MUser.Get(Env.GetCtx(), m_Project.Get_ValueAsInt(m_Project.GetColumnIndex("UpdatedBy")));
            if (m_Project.C_ProjectStatus_ID != 0)
            {
                status = MProjectStatus.Get(Env.GetCtx(), m_Project.C_ProjectStatus_ID);
                itemStatus = "(" + status?.Name + ")";
            }
        }

        if (!string.IsNullOrEmpty(m_PrefixSubject))
        {
            m_PrefixSubject += "] ";
        }

        m_PrefixSubject += itemStatus + " " + nameHeader;
        if (log.EventChangeLog is not null)
        {
            if (log.EventChangeLog == EVENTCHANGELOG_Insert && createdBy is not null)
            {
                m_PrefixTextMail += " " + Msg.ParseTranslation(Env.GetCtx(), "@CreatedBy@") + " " + createdBy.Name;
            }
            else if (log.EventChangeLog == EVENTCHANGELOG_Update && updatedBy is not null)
            {
                m_PrefixTextMail += " " + Msg.ParseTranslation(Env.GetCtx(), "@UpdatedBy@") + " " + updatedBy.Name;
            }

            m_TextNotice = m_PrefixTextMail;
            var sb = new System.Text.StringBuilder("<HR>\n")
                .Append(m_PrefixTextMail).Append('\n')
                .Append(GetMessageColumnsChanged());
            m_PrefixTextMail = sb.ToString();
        }

        return true;
    }

    /// <summary>The list of the changed columns and the alert message (Java <c>getMessageColumnsChanged</c>).</summary>
    private string GetMessageColumnsChanged()
    {
        var sb = new System.Text.StringBuilder();
        if (m_columns.Count > 0 || !string.IsNullOrEmpty(m_ExtraMsg))
        {
            sb.Append("<ul>\n");
        }

        for (var i = 0; i < m_columns.Count; i++)
        {
            var column = m_columns[i];
            var value = m_Values[i];
            if (Compiere.Project.Services.ProjectProcessorService.IsExcludeColumn(column))
            {
                continue;
            }

            var item = GetItemPO(column, value);
            m_TextNotice += item + "\n";
            sb.Append(item);
        }

        if (!string.IsNullOrEmpty(m_ExtraMsg))
        {
            sb.Append("<li><strong>").Append(m_ExtraMsg).Append("</li></strong>");
            m_TextNotice += m_ExtraMsg + "\n";
        }

        if (m_columns.Count > 0 || !string.IsNullOrEmpty(m_ExtraMsg))
        {
            sb.Append("</ul>\n").Append("<HR>\n");
        }

        return sb.ToString();
    }

    /// <summary>One list item: the translated column name and the value (Java <c>getItemPO</c>).</summary>
    /// <param name="column">the column name.</param>
    /// <param name="value">the new value, or <see langword="null"/>.</param>
    /// <returns>the HTML list item.</returns>
    private string GetItemPO(string column, string? value)
    {
        var result = new System.Text.StringBuilder();
        result.Append("<li><strong>").Append(Msg.ParseTranslation(Env.GetCtx(), "@" + column + "@")).Append(":</strong> ");
        result.Append(value
                      ?? (m_PO is null
                          ? string.Empty
                          : Compiere.Project.Services.ProjectProcessorService.GetDisplayValue(column, m_PO)));
        result.Append("</li>\n");
        return result.ToString();
    }

    /// <summary>Clears the per-message state (Java <c>clearGlobals</c>).</summary>
    private void ClearGlobals()
    {
        m_PrefixSubject = string.Empty;
        m_PrefixTextMail = string.Empty;
        m_columns.Clear();
        m_Values.Clear();
        m_PO = null;
        m_Project = null;
        m_ProjectPhase = null;
        m_ProjectTask = null;
        m_ExtraMsg = string.Empty;
        m_TextNotice = string.Empty;
        isScheduled = false;
    }

    /// <inheritdoc />
    public override string ToString() => "ProjectProcessor[" + m_model.Name + ", " + GetStatistics() + "]";
}

/// <summary>
/// Sets columns/values on the rows of a query and optionally advances the project status (Java's package-private <c>ScheduleChange</c>
/// class inside <c>ProjectProcessor.java</c>, promoted to a top-level class).
/// </summary>
public class ScheduleChange
{
    private readonly IDictionary<string, object?> ctx;
    private readonly string? trxName;
    private string tableName;
    private string whereClause;
    private string[] columnsToSet = [];
    private object?[] valuesToSet = [];
    private object?[] parameters = [];
    private readonly System.Text.StringBuilder message = new();
    private bool nextProjectStatus;

    /// <summary>Creates the helper.</summary>
    /// <param name="ctx">the context.</param>
    /// <param name="tableName">the table.</param>
    /// <param name="whereClause">the where clause.</param>
    /// <param name="trxName">the transaction.</param>
    public ScheduleChange(IDictionary<string, object?> ctx, string tableName, string whereClause, string? trxName)
    {
        this.ctx = ctx;
        this.tableName = tableName;
        this.whereClause = whereClause;
        this.trxName = trxName;
    }

    /// <summary>Sets the table name.</summary>
    public ScheduleChange SetTableName(string tableName)
    {
        this.tableName = tableName;
        return this;
    }

    /// <summary>Sets the where clause.</summary>
    public ScheduleChange SetWhereClause(string whereClause)
    {
        this.whereClause = whereClause;
        return this;
    }

    /// <summary>Sets the columns to change.</summary>
    public ScheduleChange SetColumns(params string[] columns)
    {
        columnsToSet = columns;
        return this;
    }

    /// <summary>Sets the values to assign.</summary>
    public ScheduleChange SetValues(params object?[] values)
    {
        valuesToSet = values;
        return this;
    }

    /// <summary>Sets the query parameters.</summary>
    public ScheduleChange SetParameters(params object?[] parameters)
    {
        this.parameters = parameters;
        return this;
    }

    /// <summary>Sets the query parameters from a list.</summary>
    public ScheduleChange SetParameters(IEnumerable<object?> parameters)
    {
        this.parameters = parameters.ToArray();
        return this;
    }

    /// <summary>Sets the alert message (translated).</summary>
    public ScheduleChange SetAlertMessageColumn(string message)
    {
        _ = this.message.Append(Msg.ParseTranslation(ctx, message));
        return this;
    }

    /// <summary>Marks that the project status advances to its next status.</summary>
    public ScheduleChange IsNextProjectStatus()
    {
        nextProjectStatus = true;
        return this;
    }

    /// <summary>Applies the changes to every matching row (Java <c>processScheduleChanges</c>).</summary>
    public void ProcessScheduleChanges()
    {
        var entities = new Query(ctx, tableName, whereClause, trxName)
            .SetParameters(parameters)
            .List<PO>();
        foreach (var entity in entities)
        {
            for (var i = 0; i < columnsToSet.Length; i++)
            {
                entity.Set_ValueOfColumn(columnsToSet[i], valuesToSet[i]);
            }

            if (nextProjectStatus)
            {
                if (entity.GetColumnIndex("C_ProjectStatus_ID") >= 0)
                {
                    var projectStatusId = entity.Get_ValueAsInt(entity.GetColumnIndex("C_ProjectStatus_ID"));
                    if (projectStatusId > 0)
                    {
                        var pStatus = MProjectStatus.Get(ctx, projectStatusId);
                        if (pStatus is not null)
                        {
                            entity.Set_ValueOfColumn("C_ProjectStatus_ID", GetNextStatus(pStatus));
                        }
                    }
                }
            }

            if (message.Length > 0)
            {
                entity.Set_ValueOfColumn("AlertMessage", message.ToString());
            }

            _ = entity.Save();
        }
    }

    private static int GetNextStatus(MProjectStatus projectStatus)
        => projectStatus.TimeoutDays <= 0 || projectStatus.Next_Status_ID == 0
            ? projectStatus.C_ProjectStatus_ID
            : projectStatus.Next_Status_ID;
}