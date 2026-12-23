using Adempiere.Core.Domains.Models;
using Adempiere.Spin.Queue.Notification;
using Compiere.Model;
using Compiere.Model.Core;
using Adempiere.Spin.Model;
using Compiere.Util;

namespace Compiere.Servers;

/// <summary>
/// Request processor: allocates sales representatives, advances timed-out statuses, sends the due/overdue/inactivity alerts, escalates
/// overdue requests and creates automatic change requests for an <c>R_RequestProcessor</c> row.
/// Port of <c>org.compiere.server.RequestProcessor</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions / gaps:</b></para>
/// <list type="bullet">
/// <item>The notice templates come from the ported <c>MRNoticeTemplate.GetMailTemplate</c> when one exists, otherwise the Java fallback
/// message keys are used (<c>RequestDue</c>, <c>RequestEscalate</c>, <c>RequestStatusTimeout</c>).</item>
/// <item>Java queues the request PDF (<c>request.createPDF()</c>) as an attachment; the port creates the PDF and attaches it through
/// <c>DefaultNotifier.AddAttachment</c> (the queue stores it as an <c>AD_Attachment</c> row).</item>
/// <item><c>java.util.Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of <c>string, object?</c>.</item>
/// </list>
/// </remarks>
public class RequestProcessor : AdempiereServer
{
    /// <summary>The dictionary row (Java <c>m_model</c>).</summary>
    private readonly MRequestProcessor m_model;

    /// <summary>The client of the row (Java <c>m_client</c>).</summary>
    private readonly MClient m_client;

    /// <summary>Last summary (Java <c>m_summary</c>).</summary>
    private string m_summary = string.Empty;

    /// <summary>Record counter of the current phase (Java <c>count</c>).</summary>
    private int count;

    /// <summary>Mail/queue counter of the current phase (Java <c>mailCount</c>).</summary>
    private int mailCount;

    /// <summary>Creates the request processor for its dictionary row (Java <c>RequestProcessor(MRequestProcessor)</c>).</summary>
    /// <param name="model">the <c>R_RequestProcessor</c> row.</param>
    public RequestProcessor(MRequestProcessor model)
        : base(model.Name)
    {
        m_model = model;
        SetProcessor(model);
        //	Java: super(model, 60) - 1 minute delay.
        SetSleepSeconds(60);
        m_client = MClient.Get(Env.GetCtx(), model.AD_Client_ID);
    }

    /// <summary>The dictionary row (port-only accessor).</summary>
    public MRequestProcessor GetModel() => m_model;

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
        ProcessEMail();
        FindSalesRep();
        ProcessStatus();
        ProcessRequests();
        ProcessECR();

        var deletedLogs = m_model.DeleteLog();
        m_summary += "Logs deleted=" + deletedLogs;
        var log = new MRequestProcessorLog(m_model, m_summary, null);
        log.Reference = "#" + GetWorkCount() + " - " + TimeUtil.FormatElapsed(GetStart());
        log.SaveEx();
        return true;
    }

    /// <summary>The server info line (Java <c>getServerInfo</c>).</summary>
    public string GetServerInfo() => "#" + GetWorkCount() + " - Last=" + m_summary;

    /// <summary>E-mail processing hook (Java's <c>processEMail</c> is empty).</summary>
    private void ProcessEMail()
    {
    }

    /// <summary>Allocates the sales representatives of unallocated requests (Java <c>findSalesRep</c>).</summary>
    private void FindSalesRep()
    {
        const string whereClause = "Processed = 'N' AND AD_Client_ID = ? AND (SalesRep_ID = 0 OR SalesRep_ID IS NULL)";
        ResetCounter();
        var requests = new Query(Env.GetCtx(), I_R_Request.Table_Name, whereClause, null)
            .SetParameters(m_model.AD_Client_ID)
            .List<MRequest>();
        foreach (var request in requests)
        {
            var salesRepId = FindSalesRep(request);
            if (salesRepId != 0)
            {
                request.SalesRep_ID = salesRepId;
                if (request.Save())
                {
                    AddMailCount();
                }
            }

            AddRecordCount();
        }

        if (mailCount == 0 && (count - mailCount) == 0)
        {
            m_summary += "No unallocated Requests";
        }
        else
        {
            m_summary += "Allocated SalesRep=" + mailCount;
        }

        if ((count - mailCount) > 0)
        {
            m_summary += ",Not=" + (count - mailCount);
        }

        m_summary += " - ";
    }

    /// <summary>Finds the sales representative of a request by type/keyword route, else the supervisor (Java <c>findSalesRep(MRequest)</c>).</summary>
    /// <param name="request">the request.</param>
    /// <returns>the <c>AD_User_ID</c>, or 0.</returns>
    private int FindSalesRep(MRequest request)
    {
        var qText = request.Summary ?? string.Empty;
        qText = qText.ToUpperInvariant();
        var routes = m_model.GetRoutes(false);
        foreach (var route in routes)
        {
            if (request.R_RequestType_ID == route.R_RequestType_ID && route.R_RequestType_ID != 0)
            {
                return route.AD_User_ID;
            }

            var keyword = route.Keyword;
            if (keyword is null)
            {
                continue;
            }

            foreach (var token in keyword.ToUpperInvariant().Split([' ', ',', ';', '\t', '\n', '\r', '\f'], StringSplitOptions.RemoveEmptyEntries))
            {
                if (qText.Contains(token, StringComparison.Ordinal))
                {
                    return route.AD_User_ID;
                }
            }
        }

        return m_model.Supervisor_ID;
    }

    /// <summary>Advances the statuses whose timeout has expired (Java <c>processStatus</c>).</summary>
    private void ProcessStatus()
    {
        ResetCounter();
        const string whereClause = "EXISTS(SELECT 1 FROM R_Status s"
                                   + " WHERE R_Request.R_Status_ID=s.R_Status_ID"
                                   + " AND s.TimeoutDays > 0 AND s.Next_Status_ID > 0"
                                   + " AND R_Request.DateLastAction+s.TimeoutDays < CURRENT_TIMESTAMP)";
        var requests = new Query(Env.GetCtx(), I_R_Request.Table_Name, whereClause, null)
            .SetOrderBy(I_R_Request.COLUMNNAME_R_Status_ID)
            .List<MRequest>();
        foreach (var request in requests)
        {
            var status = MStatus.Get(Env.GetCtx(), request.R_Status_ID);
            if (status is null || status.TimeoutDays <= 0 || status.Next_Status_ID <= 0)
            {
                continue;
            }

            var next = MStatus.Get(Env.GetCtx(), status.Next_Status_ID);
            var result = Msg.Translate(Env.GetCtx(), "RequestStatusTimeout")
                         + ": " + status.Name + " -> " + next?.Name;
            request.Result = result;
            request.R_Status_ID = status.Next_Status_ID;
            if (request.Save())
            {
                AddRecordCount();
            }
        }

        m_summary += "Status Timeout #" + count + " - ";
    }

    /// <summary>The due / overdue / escalation / inactivity phases of Java's <c>processRequests</c>.</summary>
    private void ProcessRequests()
    {
        //	New due: scheduled requests whose next action is due.
        ResetCounter();
        var parameters = new List<object?> { MRequest.DUETYPE_Scheduled, m_model.AD_Client_ID };
        var whereClause = "DueType = ? AND Processed = 'N' AND AD_Client_ID = ?";
        if (m_model.R_RequestType_ID != 0)
        {
            whereClause += " AND R_RequestType_ID = ?";
            parameters.Add(m_model.R_RequestType_ID);
        }

        whereClause += " AND DateNextAction < CURRENT_TIMESTAMP";
        var requests = new Query(Env.GetCtx(), I_R_Request.Table_Name, whereClause, null)
            .SetParameters(parameters)
            .List<MRequest>();
        foreach (var request in requests)
        {
            request.SetDueType();
            if (!request.IsDue())
            {
                continue;
            }

            if (request.GetRequestType()?.IsEMailWhenDue == "Y"
                && SendEmail(request, "SRLRA"))
            {
                request.SetDateLastAlert();
                AddMailCount();
            }

            request.SaveEx();
            AddRecordCount();
        }

        AppendPhaseSummary("New Due");

        //	New overdue: due requests past the type's tolerance.
        ResetCounter();
        parameters = [MRequest.DUETYPE_Due, m_model.AD_Client_ID];
        whereClause = "DueType = ? AND Processed = 'N' AND AD_Client_ID = ?";
        if (m_model.R_RequestType_ID != 0)
        {
            whereClause += " AND R_RequestType_ID = ?";
            parameters.Add(m_model.R_RequestType_ID);
        }

        whereClause += " AND EXISTS(SELECT 1 FROM R_RequestType rt"
                       + " WHERE R_Request.R_RequestType_ID = rt.R_RequestType_ID"
                       + " AND (R_Request.DateNextAction+rt.DueDateTolerance) < CURRENT_TIMESTAMP)";
        requests = new Query(Env.GetCtx(), I_R_Request.Table_Name, whereClause, null)
            .SetParameters(parameters)
            .List<MRequest>();
        foreach (var request in requests)
        {
            request.SetDueType();
            if (!request.IsOverdue())
            {
                continue;
            }

            if (request.GetRequestType()?.IsEMailWhenOverdue == "Y"
                && !TimeUtil.IsSameDay(request.DateLastAlert, null)
                && SendEmail(request, "ATETA"))
            {
                request.SetDateLastAlert();
                AddMailCount();
            }

            request.SaveEx();
            AddRecordCount();
        }

        AppendPhaseSummary("New Overdue");

        //	Overdue alerts.
        if (m_model.OverdueAlertDays > 0)
        {
            ResetCounter();
            parameters = [m_model.AD_Client_ID];
            whereClause = "Processed = 'N' AND AD_Client_ID = ?"
                          + " AND (DateNextAction+" + m_model.OverdueAlertDays + ") < CURRENT_TIMESTAMP"
                          + " AND (DateLastAlert IS NULL";
            if (m_model.RemindDays > 0)
            {
                whereClause += " OR (DateLastAlert+" + m_model.RemindDays + ") < CURRENT_TIMESTAMP";
            }

            whereClause += ")";
            if (m_model.R_RequestType_ID != 0)
            {
                whereClause += " AND R_RequestType_ID = ?";
                parameters.Add(m_model.R_RequestType_ID);
            }

            requests = new Query(Env.GetCtx(), I_R_Request.Table_Name, whereClause, null)
                .SetParameters(parameters)
                .List<MRequest>();
            foreach (var request in requests)
            {
                request.SetDueType();
                if (request.GetRequestType()?.IsEMailWhenOverdue == "Y"
                    && (request.DateLastAlert is null || !TimeUtil.IsSameDay(request.DateLastAlert, null)))
                {
                    if (SendEmail(request, "ATETA"))
                    {
                        request.SetDateLastAlert();
                        AddMailCount();
                    }

                    request.SaveEx();
                    AddRecordCount();
                }
            }

            AppendPhaseSummary("Alerts");
        }

        //	Escalation.
        if (m_model.OverdueAssignDays > 0)
        {
            ResetCounter();
            parameters = [m_model.AD_Client_ID];
            whereClause = "Processed = 'N' AND AD_Client_ID = ? AND IsEscalated='N'"
                          + " AND (DateNextAction+" + m_model.OverdueAssignDays + ") < CURRENT_TIMESTAMP";
            if (m_model.R_RequestType_ID != 0)
            {
                whereClause += " AND R_RequestType_ID = ?";
                parameters.Add(m_model.R_RequestType_ID);
            }

            requests = new Query(Env.GetCtx(), I_R_Request.Table_Name, whereClause, null)
                .SetParameters(parameters)
                .List<MRequest>();
            foreach (var request in requests)
            {
                if (Escalate(request))
                {
                    AddRecordCount();
                }
            }

            m_summary += "Escalated #" + count + " - ";
        }

        //	Inactivity.
        if (m_model.InactivityAlertDays > 0)
        {
            ResetCounter();
            parameters = [m_model.AD_Client_ID];
            whereClause = "Processed = 'N' AND AD_Client_ID = ?"
                          + " AND (Updated+" + m_model.InactivityAlertDays + ") < CURRENT_TIMESTAMP AND (DateLastAlert IS NULL";
            if (m_model.RemindDays > 0)
            {
                whereClause += " OR (DateLastAlert+" + m_model.RemindDays + ") < CURRENT_TIMESTAMP";
            }

            whereClause += ")";
            if (m_model.R_RequestType_ID != 0)
            {
                whereClause += " AND R_RequestType_ID = ?";
                parameters.Add(m_model.R_RequestType_ID);
            }

            requests = new Query(Env.GetCtx(), I_R_Request.Table_Name, whereClause, null)
                .SetParameters(parameters)
                .List<MRequest>();
            foreach (var request in requests)
            {
                if (request.DateLastAlert is null || !TimeUtil.IsSameDay(request.DateLastAlert, null))
                {
                    if (SendEmail(request, "ATETA"))
                    {
                        request.SetDateLastAlert();
                        AddMailCount();
                    }

                    request.SaveEx();
                    AddRecordCount();
                }
            }

            AppendPhaseSummary("Inactivity");
        }
    }

    /// <summary>Appends the Java phase summary (<c>"Name #count (n EMail) - "</c>).</summary>
    /// <param name="label">the phase label.</param>
    private void AppendPhaseSummary(string label)
    {
        m_summary += label + " #" + count;
        if (mailCount > 0)
        {
            m_summary += " (" + mailCount + " EMail)";
        }

        m_summary += " - ";
    }

    /// <summary>Creates the automatic change requests (Java <c>processECR</c>).</summary>
    private void ProcessECR()
    {
        ResetCounter();
        const string whereClause = "M_ChangeRequest_ID IS NULL"
                                   + " AND EXISTS(SELECT 1 FROM R_RequestType rt"
                                   + " WHERE rt.R_RequestType_ID = R_Request.R_RequestType_ID"
                                   + " AND rt.IsAutoChangeRequest='Y')"
                                   + " AND EXISTS (SELECT 1 FROM R_Group g"
                                   + " WHERE g.R_Group_ID = R_Request.R_Group_ID"
                                   + " AND (g.M_BOM_ID IS NOT NULL OR g.M_ChangeNotice_ID IS NOT NULL))";
        var requests = new Query(Env.GetCtx(), I_R_Request.Table_Name, whereClause, null)
            .SetOrderBy(I_R_Request.COLUMNNAME_R_Status_ID)
            .List<MRequest>();
        foreach (var request in requests)
        {
            var requestGroup = MGroup.Get(Env.GetCtx(), request.R_Group_ID);
            var changeRequest = new MChangeRequest(request, requestGroup);
            if (request.Save())
            {
                request.M_ChangeRequest_ID = changeRequest.M_ChangeRequest_ID;
                if (request.Save())
                {
                    AddMailCount();
                }
            }

            AddRecordCount();
        }

        m_summary += "Auto Change Request #" + count;
        if ((count - mailCount) > 0)
        {
            m_summary += "(fail=" + (count - mailCount) + ")";
        }

        m_summary += " - ";
    }

    /// <summary>Sends the alert of a request to its sales representative (Java <c>sendEmail</c>).</summary>
    /// <param name="request">the request.</param>
    /// <param name="eventType">the notice template event type.</param>
    /// <returns>always <see langword="true"/> (Java returns true; failures are logged).</returns>
    private bool SendEmail(MRequest request, string eventType)
    {
        string? subject = null;
        string? message = null;
        if (!string.IsNullOrEmpty(eventType))
        {
            var mailText = MRNoticeTemplate.GetMailTemplate(Env.GetCtx(), "R", eventType);
            if (mailText is not null)
            {
                mailText.SetPO(request);
                subject = mailText.GetMailHeader();
                message = mailText.GetMailText(true);
            }
        }

        if (string.IsNullOrEmpty(subject) && string.IsNullOrEmpty(message))
        {
            subject = Msg.Translate(m_client.AD_Language, "RequestDue");
            message = request.Summary;
        }

        try
        {
            var notifier = new DefaultNotifier()
                .WithContext(Env.GetCtx())
                .ClearMessage()
                .WithApplicationType(DefaultNotifier.DefaultNotificationType_UserDefined)
                .WithUserId(request.UpdatedBy)
                .AddRecipient(request.SalesRep_ID)
                .WithText(message)
                .WithDescription(subject);
            TryAttachRequestPdf(notifier, request);
            _ = notifier.AddToQueue();
        }
        catch (Exception exception)
        {
            Log.Severe("sendEmail - " + exception.Message);
        }

        return true;
    }

    /// <summary>
    /// Escalates a request to its sales representative and the supervisor (Java <c>escalate</c>).
    /// </summary>
    /// <param name="request">the request.</param>
    /// <returns>whether the request was saved.</returns>
    private bool Escalate(MRequest request)
    {
        var supervisor = request.GetSalesRep();
        var supervisorId = supervisor?.Supervisor_ID ?? 0;
        if (supervisorId == 0 && m_model.Supervisor_ID != 0)
        {
            supervisorId = m_model.Supervisor_ID;
        }

        if (supervisorId != 0 && supervisorId != request.AD_User_ID)
        {
            supervisor = MUser.Get(Env.GetCtx(), supervisorId);
        }

        string? subject = null;
        string? message = null;
        var mailText = MRNoticeTemplate.GetMailTemplate(Env.GetCtx(), "R", "SRLRA");
        if (mailText is not null)
        {
            mailText.SetPO(request);
            subject = mailText.GetMailHeader();
            message = mailText.GetMailText(true);
        }

        if (string.IsNullOrEmpty(subject) && string.IsNullOrEmpty(message))
        {
            subject = Msg.Translate(m_client.AD_Language, "RequestEscalate");
            message = request.Summary;
        }

        var recipients = new List<int> { request.SalesRep_ID };
        if (supervisor is not null && request.SalesRep_ID != supervisor.AD_User_ID)
        {
            recipients.Add(supervisor.AD_User_ID);
        }

        try
        {
            var notifier = new DefaultNotifier()
                .WithContext(Env.GetCtx())
                .ClearMessage()
                .WithApplicationType(DefaultNotifier.DefaultNotificationType_UserDefined)
                .WithText(message)
                .WithDescription(subject);
            TryAttachRequestPdf(notifier, request);
            foreach (var recipientId in recipients)
            {
                notifier.AddRecipient(recipientId);
            }

            _ = notifier.AddToQueue();
        }
        catch (Exception exception)
        {
            Log.Severe("escalate - " + exception.Message);
        }

        request.SetDueType();
        request.IsEscalated = "Y";
        request.Result = subject;
        return request.Save();
    }

    /// <summary>
    /// Creates the request PDF and attaches it to the notification (port-only helper for Java's <c>request.createPDF()</c>).
    /// </summary>
    /// <param name="notifier">the notifier.</param>
    /// <param name="request">the request.</param>
    private static void TryAttachRequestPdf(DefaultNotifier notifier, MRequest request)
    {
        try
        {
            var pdf = request.CreatePDF();
            if (!string.IsNullOrEmpty(pdf) && File.Exists(pdf))
            {
                _ = notifier.AddAttachment(new FileInfo(pdf), null);
            }
        }
        catch (Exception exception)
        {
            _ = exception;
        }
    }

    /// <summary>Increments the record counter (Java <c>addRecordCount</c>).</summary>
    private void AddRecordCount() => count++;

    /// <summary>Increments the mail counter (Java <c>addMailCount</c>).</summary>
    private void AddMailCount() => mailCount++;

    /// <summary>Resets the phase counters (Java <c>resetCounter</c>).</summary>
    private void ResetCounter()
    {
        count = 0;
        mailCount = 0;
    }

    /// <inheritdoc />
    public override string ToString() => "RequestProcessor[" + m_model.Name + ", " + GetStatistics() + "]";
}
