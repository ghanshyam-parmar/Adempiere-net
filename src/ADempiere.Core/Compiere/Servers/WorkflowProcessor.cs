using Adempiere.Spin.Queue.Notification;
using Compiere.Model;
using Compiere.Model.Wf;
using Compiere.Process;
using Compiere.Util;

namespace Compiere.Servers;

/// <summary>
/// Workflow processor: wakes up sleeping activities, recalculates their dynamic priority and sends the overdue-workflow alerts of an
/// <c>AD_WorkflowProcessor</c> row.
/// Port of <c>org.compiere.server.WorkflowProcessor</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions / gaps:</b></para>
/// <list type="bullet">
/// <item>Java sends the alerts as <c>EMail</c> objects built by the workflow responsible; the port queues them through the ported
/// <see cref="DefaultNotifier"/> exactly like the ported scheduler notifications (the mail transport is the queue). The escalation variant
/// (a second alert carries the <c>ActivityOverPriority</c>/<c>ActivityEndWaitTime</c> subject) is kept as a flag in the message.</item>
/// <item><c>java.util.Properties ctx</c> Ã¢â€ â€™ <see cref="IDictionary{TKey,TValue}"/> of <c>string, object?</c>; the JDBC result-set activity
/// rows are read through the ported models' PO ctor over a <c>DbDataReader</c> (the port's <see cref="DB.PrepareStatement"/> returns one).</item>
/// </list>
/// </remarks>
public class WorkflowProcessor : AdempiereServer
{
    /// <summary>The dictionary row (Java <c>m_model</c>).</summary>
    private readonly MWorkflowProcessor m_model;

    /// <summary>The client of the row (Java <c>m_client</c>).</summary>
    private readonly MClient m_client;

    /// <summary>Last summary (Java <c>m_summary</c>).</summary>
    private string m_summary = string.Empty;

    /// <summary>Creates the workflow processor for its dictionary row (Java <c>WorkflowProcessor(MWorkflowProcessor)</c>).</summary>
    /// <param name="model">the <c>AD_WorkflowProcessor</c> row.</param>
    public WorkflowProcessor(MWorkflowProcessor model)
        : base(model.GetName())
    {
        m_model = model;
        SetProcessor(model);
        //	Java: super(model, 120) - 2 minute delay.
        SetSleepSeconds(120);
        m_client = MClient.Get(Env.GetCtx(), model.AD_Client_ID);
    }

    /// <summary>The dictionary row (port-only accessor).</summary>
    public MWorkflowProcessor GetModel() => m_model;

    /// <inheritdoc />
    public override string? GetProcessorName() => m_model.GetName();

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
        Wakeup();
        DynamicPriority();
        SendAlerts();

        var deletedLogs = m_model.DeleteLog();
        m_summary += "Logs deleted=" + deletedLogs;
        var log = new MWorkflowProcessorLog(m_model, m_summary, null);
        log.Reference = "#" + GetWorkCount() + " - " + TimeUtil.FormatElapsed(GetStart());
        log.SaveEx();
        return true;
    }

    /// <summary>The server info line (port-only, mirrors the other processors).</summary>
    public string GetServerInfo() => "#" + GetWorkCount() + " - Last=" + m_summary;

    /// <summary>Wakes up the suspended activities whose node action is "sleeping" (Java <c>wakeup</c>).</summary>
    private void Wakeup()
    {
        const string sql = "SELECT * FROM AD_WF_Activity a"
                           + " WHERE Processed='N' AND WFState='OS'"
                           + " AND EndWaitTime > CURRENT_TIMESTAMP"
                           + " AND AD_Client_ID=?"
                           + " AND EXISTS (SELECT * FROM AD_Workflow wf"
                           + " INNER JOIN AD_WF_Node wfn ON (wf.AD_Workflow_ID=wfn.AD_Workflow_ID)"
                           + " WHERE a.AD_WF_Node_ID=wfn.AD_WF_Node_ID"
                           + " AND wfn.Action='Z'"
                           + " AND (wf.AD_WorkflowProcessor_ID IS NULL OR wf.AD_WorkflowProcessor_ID=?))";
        var count = 0;
        try
        {
            using var statement = DB.PrepareStatement(sql, [m_model.AD_Client_ID, m_model.AD_WorkflowProcessor_ID]);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                var activity = new MWFActivity(Env.GetCtx(), reader, null);
                activity.SetWFState(StateEngine.STATE_Completed);
                count++;
            }
        }
        catch (Exception exception)
        {
            Log.Severe("wakeup: " + exception.Message);
        }

        m_summary += "Wakeup #" + count + " - ";
    }

    /// <summary>Recalculates the dynamic priority of the suspended activities (Java <c>dynamicPriority</c>).</summary>
    private void DynamicPriority()
    {
        const string sql = "SELECT * FROM AD_WF_Activity a"
                           + " WHERE Processed='N' AND WFState='OS'"
                           + " AND EXISTS (SELECT * FROM AD_Workflow wf"
                           + " INNER JOIN AD_WF_Node wfn ON (wf.AD_Workflow_ID=wfn.AD_Workflow_ID)"
                           + " WHERE a.AD_WF_Node_ID=wfn.AD_WF_Node_ID AND wf.AD_WorkflowProcessor_ID=?"
                           + " AND wfn.DynPriorityUnit IS NOT NULL AND wfn.DynPriorityChange IS NOT NULL)";
        var count = 0;
        try
        {
            using var statement = DB.PrepareStatement(sql, [m_model.AD_WorkflowProcessor_ID]);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                var activity = new MWFActivity(Env.GetCtx(), reader, null);
                if (activity.DynPriorityStart == 0)
                {
                    activity.DynPriorityStart = activity.Priority;
                }

                var milliseconds = (long)(DateTime.Now - (activity.Created ?? DateTime.Now)).TotalMilliseconds;
                var node = activity.GetNode();
                var priorityDiff = node.CalculateDynamicPriority((int)(milliseconds / 1000));
                activity.Priority = activity.DynPriorityStart + priorityDiff;
                activity.SaveEx();
                count++;
            }
        }
        catch (Exception exception)
        {
            Log.Severe("dynamicPriority: " + exception.Message);
        }

        m_summary += "DynPriority #" + count + " - ";
    }

    /// <summary>Sends the alerts for overdue activities (Java <c>sendAlerts</c>).</summary>
    private void SendAlerts()
    {
        //	Alert over priority.
        if (m_model.AlertOverPriority > 0)
        {
            var sql = "SELECT * FROM AD_WF_Activity a"
                      + " WHERE Processed='N' AND WFState='OS'"
                      + " AND Priority >= ?"
                      + " AND (DateLastAlert IS NULL";
            if (m_model.RemindDays > 0)
            {
                sql += " OR (DateLastAlert + " + m_model.RemindDays + ") < CURRENT_TIMESTAMP";
            }

            sql += ") AND EXISTS (SELECT * FROM AD_Workflow wf"
                   + " INNER JOIN AD_WF_Node wfn ON (wf.AD_Workflow_ID=wfn.AD_Workflow_ID)"
                   + " WHERE a.AD_WF_Node_ID=wfn.AD_WF_Node_ID"
                   + " AND (wf.AD_WorkflowProcessor_ID IS NULL OR wf.AD_WorkflowProcessor_ID=?))";
            var count = 0;
            var countMails = 0;
            try
            {
                using var statement = DB.PrepareStatement(sql, [m_model.AlertOverPriority, m_model.AD_WorkflowProcessor_ID]);
                using var reader = statement.ExecuteReader();
                while (reader.Read())
                {
                    var activity = new MWFActivity(Env.GetCtx(), reader, null);
                    var escalate = activity.DateLastAlert is not null;
                    countMails += SendEmail(activity, "ActivityOverPriority", escalate);
                    activity.DateLastAlert = DateTime.Now;
                    activity.SaveEx();
                    count++;
                }
            }
            catch (Exception exception)
            {
                Log.Severe("(Priority) " + exception.Message);
            }

            m_summary += "OverPriority #" + count;
            if (countMails > 0)
            {
                m_summary += " (" + countMails + " EMail)";
            }

            m_summary += " - ";
        }

        //	Alert end of wait time.
        var endWaitSql = "SELECT * FROM AD_WF_Activity a"
                         + " WHERE Processed='N' AND WFState='OS'"
                         + " AND EndWaitTime > CURRENT_TIMESTAMP"
                         + " AND (DateLastAlert IS NULL";
        if (m_model.RemindDays > 0)
        {
            endWaitSql += " OR (DateLastAlert + " + m_model.RemindDays + ") < CURRENT_TIMESTAMP";
        }

        endWaitSql += ") AND EXISTS (SELECT * FROM AD_Workflow wf"
                      + " INNER JOIN AD_WF_Node wfn ON (wf.AD_Workflow_ID=wfn.AD_Workflow_ID)"
                      + " WHERE a.AD_WF_Node_ID=wfn.AD_WF_Node_ID"
                      + " AND wfn.Action<>'Z'"
                      + " AND (wf.AD_WorkflowProcessor_ID IS NULL OR wf.AD_WorkflowProcessor_ID=?))";
        var endWaitCount = 0;
        var endWaitMails = 0;
        try
        {
            using var statement = DB.PrepareStatement(endWaitSql, [m_model.AD_WorkflowProcessor_ID]);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                var activity = new MWFActivity(Env.GetCtx(), reader, null);
                var escalate = activity.DateLastAlert is not null;
                endWaitMails += SendEmail(activity, "ActivityEndWaitTime", escalate);
                activity.DateLastAlert = DateTime.Now;
                activity.SaveEx();
                endWaitCount++;
            }
        }
        catch (Exception exception)
        {
            Log.Severe("(EndWaitTime) " + exception.Message);
        }

        m_summary += "EndWaitTime #" + endWaitCount;
        if (endWaitMails > 0)
        {
            m_summary += " (" + endWaitMails + " EMail)";
        }
    }

    /// <summary>
    /// Queues the alert of one activity for its responsible user (Java <c>sendEmail</c> through the responsible's mail).
    /// </summary>
    /// <param name="activity">the overdue activity.</param>
    /// <param name="subject">the message key.</param>
    /// <param name="escalate">whether the alert escalates.</param>
    /// <returns>whether a message was queued.</returns>
    private int SendEmail(MWFActivity activity, string subject, bool escalate)
    {
        var userId = activity.AD_User_ID > 0 ? activity.AD_User_ID : activity.GetResponsible().AD_User_ID;
        if (userId <= 0)
        {
            return 0;
        }

        try
        {
            _ = new DefaultNotifier()
                .WithContext(Env.GetCtx())
                .ClearMessage()
                .WithApplicationType(DefaultNotifier.DefaultNotificationType_UserDefined)
                .WithUserId(userId)
                .AddRecipient(userId)
                .WithText((escalate ? "(escalated) " : string.Empty) + Msg.Translate(Env.GetCtx(), subject)
                          + ": " + activity.GetNode().GetName(true))
                .WithDescription(m_client.Name)
                .WithEntity(activity)
                .AddToQueue();
            return 1;
        }
        catch (Exception exception)
        {
            Log.Warning("sendEmail - " + exception.Message);
            return 0;
        }
    }

    /// <inheritdoc />
    public override string ToString() => "WorkflowProcessor[" + m_model.GetName() + ", " + GetStatistics() + "]";
}