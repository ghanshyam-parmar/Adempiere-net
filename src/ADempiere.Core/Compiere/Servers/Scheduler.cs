using Adempiere.Spin.Queue.Notification;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Print;
using Compiere.Process;
using Compiere.Util;

//	Documented substitution: Java package org.compiere.server -> Compiere.Servers (a "Compiere.Server" namespace would shadow the
//	ported Compiere.Interfaces.Server type wherever the port uses it unqualified: CConnection, EmbeddedServerProxy, ServerBean, ...).
namespace Compiere.Servers;

/// <summary>
/// Scheduler: runs the process (or report) of an <c>AD_Scheduler</c> row on the server.
/// Port of <c>org.compiere.server.Scheduler</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions / gaps:</b></para>
/// <list type="bullet">
/// <item>Java's <c>run()</c> starts a <c>it.sauronsoftware.cron4j.Scheduler</c> when <c>AD_Scheduler.CronPattern</c> is set; the port uses the
/// ported <see cref="Compiere.Util.Cron.SchedulingPattern"/> (parse + match + next matching time) in the same loop and keeps
/// <c>DateNextRun</c> in step. A pattern that does not parse falls back to the ported <see cref="AdempiereServer.Run"/> poll loop.</item>
/// <item>Java builds the process through <c>org.compiere.process.ProcessBuilder</c>; the port runs it through the ported
/// <see cref="ServerProcessCtl"/>. Supervisor/recipient notifications go through the ported <see cref="DefaultNotifier"/> queue exactly like
/// Java (error -> supervisor, success -> the AT_Scheduler recipient users); the report attachment is not generated yet (Java attaches the
/// PDF of a report process) and is documented here as a remaining gap.</item>
/// <item><c>java.util.Properties ctx</c> Ã¢â€ â€™ <see cref="IDictionary{TKey,TValue}"/> of <c>string, object?</c>.</item>
/// </list>
/// </remarks>
public class Scheduler : AdempiereServer
{
    /// <summary>The dictionary row this server runs (Java <c>schedulerConfiguration</c>).</summary>
    private readonly MScheduler m_schedulerConfiguration;

    /// <summary>The context prepared for the process (Java <c>schedulerContext</c>).</summary>
    private readonly IDictionary<string, object?> m_schedulerContext = new Dictionary<string, object?>(StringComparer.Ordinal);

    /// <summary>Last summary (Java <c>summary</c>).</summary>
    private string m_summary = string.Empty;

    /// <summary>Creates a scheduler server for a dictionary row (Java <c>Scheduler(MScheduler)</c>).</summary>
    /// <param name="model">the <c>AD_Scheduler</c> row.</param>
    public Scheduler(MScheduler model)
        : base(model.Name)
    {
        m_schedulerConfiguration = model;
        SetProcessor(model);
        //	Java: super(model, 240) - nap between polls.
        SetSleepSeconds(240);
    }

    /// <summary>The dictionary row (port-only accessor for the diagnostics).</summary>
    public MScheduler GetSchedulerConfiguration() => m_schedulerConfiguration;

    /// <inheritdoc />
    public override string? GetProcessorName() => m_schedulerConfiguration.Name;

    /// <inheritdoc />
    public override bool CanDoWork()
    {
        //	Java AdempiereServer.canDoWork(): work when the next run is due (DateNextRun re-read from the database).
        var dateNextRun = m_schedulerConfiguration.GetDateNextRun(true);
        if (dateNextRun is null)
        {
            return true;
        }

        return DateTime.Now >= dateNextRun.Value;
    }

    /// <inheritdoc />
    public override bool DoWork()
    {
        m_summary = (m_schedulerConfiguration.ToString() ?? string.Empty) + " - ";

        //	Prepare a context for the report/process (Java BF [1966880]).
        m_schedulerContext.Clear();
        var schedulerClient = MClient.Get(Env.GetCtx(), m_schedulerConfiguration.AD_Client_ID);
        Env.SetContext(m_schedulerContext, "#AD_Client_ID", schedulerClient.AD_Client_ID);
        Env.SetContext(m_schedulerContext, "#AD_Language", schedulerClient.AD_Language);
        Env.SetContext(m_schedulerContext, "#AD_Org_ID", m_schedulerConfiguration.AD_Org_ID);
        if (m_schedulerConfiguration.AD_Org_ID != 0)
        {
            var scheduledOrg = MOrgInfo.Get(Env.GetCtx(), m_schedulerConfiguration.AD_Org_ID, null);
            if (scheduledOrg is not null && scheduledOrg.M_Warehouse_ID > 0)
            {
                Env.SetContext(m_schedulerContext, "#M_Warehouse_ID", scheduledOrg.M_Warehouse_ID);
            }
        }

        var userId = GetAD_User_ID();
        Env.SetContext(m_schedulerContext, "#AD_User_ID", userId);
        Env.SetContext(m_schedulerContext, "#SalesRep_ID", userId);
        var schedulerUser = MUser.Get(Env.GetCtx(), userId);
        var schedulerRoles = schedulerUser?.GetRoles(m_schedulerConfiguration.AD_Org_ID);
        if (schedulerRoles is { Length: > 0 })
        {
            Env.SetContext(m_schedulerContext, "#AD_Role_ID", schedulerRoles[0].AD_Role_ID);
        }

        Env.SetContext(m_schedulerContext, "#Date", DateTime.Now.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture) + " 00:00:00");

        //	Swap the thread context: the process engine reads Env.GetCtx().
        var currentContext = Env.GetCtx();
        Env.SetCtx(m_schedulerContext);

        var trxName = Trx.CreateTrxName("Scheduler");
        var transaction = Trx.Get(trxName, createNew: true);
        ProcessInfo? processInfo = null;
        try
        {
            processInfo = new ProcessInfo(m_schedulerConfiguration.Name, m_schedulerConfiguration.AD_Process_ID,
                m_schedulerConfiguration.AD_Table_ID, m_schedulerConfiguration.Record_ID, managedTransaction: false);
            FillParameter(processInfo);
            _ = ServerProcessCtl.Process(null, processInfo, transaction);
            transaction?.Commit();
            m_summary += processInfo.GetSummary() ?? string.Empty;
        }
        catch (Exception exception)
        {
            transaction?.Rollback();
            Log.Warning("Scheduler " + m_schedulerConfiguration.Name + ": " + exception.Message);
            m_summary += exception.Message;
        }
        finally
        {
            transaction?.Close();
        }

        //	Restore the system context.
        Env.SetCtx(currentContext);

        //	Notify the supervisor on error / the recipients on success (Java runProcess).
        if (processInfo is not null)
        {
            Notify(processInfo, trxName);
        }

        var deletedLogs = m_schedulerConfiguration.DeleteLog();
        m_summary += " Logs deleted=" + deletedLogs;
        //	Java: if (schedulerConfiguration.get_TrxName() == null) Trx.run(this::addSchedulerLog);
        //	      else addSchedulerLog(schedulerConfiguration.get_TrxName());
        //	The closed process transaction name must NOT be reused: the ported DB layer reopened a Trx from the closed name and its
        //	INSERT AD_SchedulerLog stayed "idle in transaction" - one leaked connection per scheduler cycle, so PostgreSQL reached
        //	max_connections (100) after ~6 hours ("sorry, too many clients already") and every worker then failed.
        if (m_schedulerConfiguration.Get_TrxName() is null)
        {
            Trx.Run(name => AddSchedulerLog(name));
        }
        else
        {
            AddSchedulerLog(m_schedulerConfiguration.Get_TrxName());
        }

        //	Java returns whether the server should continue.
        return true;
    }

    /// <summary>
    /// Sends the run notifications (Java <c>runProcess</c>): the supervisor on error, the <c>AD_Scheduler_Recipient</c> users on success.
    /// </summary>
    /// <param name="processInfo">the finished process.</param>
    /// <param name="trxName">the transaction name to queue with.</param>
    private void Notify(ProcessInfo processInfo, string? trxName)
    {
        try
        {
            if (processInfo.IsError())
            {
                var supervisor = m_schedulerConfiguration.Supervisor_ID;
                if (supervisor <= 0)
                {
                    return;
                }

                ProcessInfoUtil.SetLogFromDB(processInfo);
                Queue(null, supervisor, processInfo.GetSummary() + " " + processInfo.GetLogInfo(), GetProcessName(), null);
                return;
            }

            var recipients = m_schedulerConfiguration.GetRecipientByUserIds();
            if (recipients.Length == 0)
            {
                return;
            }

            ProcessInfoUtil.SetLogFromDB(processInfo);
            //	Java: isReport = process.isReport() || process.getAD_ReportView_ID() > 0; only a report has a PDF attached and only a report
            //	notification uses the scheduler's description/name as its text/description.
            var schedulerProcess = m_schedulerConfiguration.GetProcess();
            var isReport = schedulerProcess is not null && (schedulerProcess.IsReport == "Y" || schedulerProcess.AD_ReportView_ID > 0);
            var reportFile = isReport ? GetReportFile(processInfo) : null;
            foreach (var userId in recipients)
            {
                Queue(null, userId,
                    isReport ? m_schedulerConfiguration.Description : processInfo.GetSummary() + " " + processInfo.GetLogInfo(),
                    isReport ? m_schedulerConfiguration.Name : GetProcessName(),
                    reportFile);
            }
        }
        catch (Exception exception)
        {
            Log.Warning("Scheduler " + m_schedulerConfiguration.Name + " - notification: " + exception.Message);
        }
    }

    /// <summary>Queues one user notification (Java <c>DefaultNotifier</c> chain in <c>runProcess</c>).</summary>
    /// <param name="transactionName">the transaction, or <see langword="null"/>.</param>
    /// <param name="userId">the recipient.</param>
    /// <param name="text">the message text.</param>
    /// <param name="description">the description (process name).</param>
    /// <param name="attachment">the report PDF to attach, or <see langword="null"/>.</param>
    private void Queue(string? transactionName, int userId, string? text, string? description, FileInfo? attachment)
    {
        var notifier = NotificationQueue.Create(Env.GetCtx())
            .WithTransactionName(transactionName)
            .ClearMessage()
            .WithApplicationType(DefaultNotifier.DefaultNotificationType_UserDefined)
            .WithUserId(GetAD_User_ID())
            .AddRecipient(userId)
            .WithText(text)
            .WithDescription(description)
            .WithEntity(m_schedulerConfiguration);
        if (attachment is not null)
        {
            _ = notifier.AddAttachment(attachment, null);
        }

        _ = notifier.AddToQueue();
    }

    /// <summary>Renders the PDF of a report process for the notification attachment (Java <c>ReportEngine.getPDF</c>).</summary>
    /// <param name="processInfo">the finished process.</param>
    /// <returns>the file, or <see langword="null"/> when the process is not a report.</returns>
    private FileInfo? GetReportFile(ProcessInfo processInfo)
    {
        try
        {
            var reportEngine = ReportEngine.Get(Env.GetCtx(), processInfo);
            return reportEngine?.GetPDF();
        }
        catch (Exception exception)
        {
            Log.Warning("ReportEngine: " + exception.Message);
            return null;
        }
    }

    /// <summary>The process name of the scheduler row (Java <c>process.getName()</c>).</summary>
    /// <returns>the name, or the scheduler name when the process cannot be loaded.</returns>
    private string? GetProcessName() => m_schedulerConfiguration.GetProcess()?.Name ?? m_schedulerConfiguration.Name;

    /// <summary>The server info line (Java <c>getServerInfo</c>).</summary>
    /// <returns>the info.</returns>
    public string GetServerInfo() => "#" + GetWorkCount() + " - Last=" + m_summary;

    /// <summary>Adds the <c>AD_SchedulerLog</c> entry for this run (Java <c>addSchedulerLog</c>).</summary>
    /// <param name="trxName">the transaction.</param>
    private void AddSchedulerLog(string? trxName)
    {
        var schedulerLog = new MSchedulerLog(m_schedulerConfiguration, m_summary, trxName);
        schedulerLog.Reference = "#" + GetWorkCount() + " - " + TimeUtil.FormatElapsed(GetStart());
        schedulerLog.SaveEx();
    }

    /// <summary>
    /// The user the process runs as (Java <c>getAD_User_ID</c>): supervisor, then created/updated by, then SuperUser.
    /// </summary>
    /// <returns>the <c>AD_User_ID</c>.</returns>
    private int GetAD_User_ID()
    {
        if (m_schedulerConfiguration.Supervisor_ID > 0)
        {
            return m_schedulerConfiguration.Supervisor_ID;
        }

        var createdBy = m_schedulerConfiguration.Get_ValueAsInt(m_schedulerConfiguration.GetColumnIndex("CreatedBy"));
        if (createdBy > 0)
        {
            return createdBy;
        }

        var updatedBy = m_schedulerConfiguration.Get_ValueAsInt(m_schedulerConfiguration.GetColumnIndex("UpdatedBy"));
        return updatedBy > 0 ? updatedBy : 100;
    }

    /// <summary>Fills the process parameters from <c>AD_Scheduler_Para</c> (Java <c>fillParameter</c>).</summary>
    /// <param name="processInfo">the process info to fill.</param>
    private void FillParameter(ProcessInfo processInfo)
    {
        var parameters = new List<ProcessInfoParameter>();
        foreach (var schedulerParameter in m_schedulerConfiguration.GetParameters(false))
        {
            var variable = schedulerParameter.ParameterDefault;
            Log.Fine(schedulerParameter.GetColumnName() + " = " + variable);
            object? value = variable;
            if (string.IsNullOrEmpty(variable))
            {
                value = null;
            }
            else if (variable.IndexOf('@') != -1 && variable.IndexOf('@') != variable.LastIndexOf('@'))
            {
                //	@variable@ - strip and resolve from the environment (scheduler context first, then the system context).
                var index = variable.IndexOf('@');
                var columnName = variable[(index + 1)..];
                index = columnName.IndexOf('@');
                if (index != -1)
                {
                    columnName = columnName[..index];
                    var environment = Env.GetContext(m_schedulerContext, columnName);
                    if (string.IsNullOrEmpty(environment))
                    {
                        environment = Env.GetContext(Env.GetCtx(), columnName);
                    }

                    if (string.IsNullOrEmpty(environment))
                    {
                        Log.Warning(schedulerParameter.GetColumnName() + " - not in environment =" + columnName + "(" + variable + ")");
                    }
                    else
                    {
                        value = environment;
                    }
                }
            }

            if (value is null)
            {
                continue;
            }

            try
            {
                var displayType = schedulerParameter.GetDisplayType();
                object? parameterOfProcess;
                if (DisplayType.IsNumeric(displayType) || DisplayType.IsID(displayType))
                {
                    parameterOfProcess = value is decimal decimalValue
                        ? decimalValue
                        : Convert.ToDecimal(value, System.Globalization.CultureInfo.InvariantCulture);
                }
                else if (displayType == DisplayType.YesNo)
                {
                    parameterOfProcess = value is bool flag
                        ? flag
                        : string.Equals(value.ToString()?.Replace("'", string.Empty), "Y", StringComparison.Ordinal);
                }
                else if (DisplayType.IsDate(displayType))
                {
                    parameterOfProcess = value is DateTime dateValue
                        ? dateValue
                        : Convert.ToDateTime(value, System.Globalization.CultureInfo.InvariantCulture);
                }
                else
                {
                    parameterOfProcess = value.ToString()?.Replace("'", string.Empty);
                }

                if (parameterOfProcess is not null)
                {
                    parameters.Add(new ProcessInfoParameter(schedulerParameter.GetColumnName(), parameterOfProcess, null, null, null));
                }
            }
            catch (Exception exception)
            {
                Log.Warning(schedulerParameter.GetColumnName() + " = " + variable + " - " + exception.Message);
            }
        }

        if (parameters.Count > 0)
        {
            processInfo.SetParameter([.. parameters]);
        }
    }

    /// <inheritdoc />
    public override void Run()
    {
        //	Java starts a cron4j scheduler when AD_Scheduler.CronPattern is set: run at the pattern's matching minutes while the server
        //	is alive, and keep DateNextRun in step. The pattern is validated by the generated model, so an invalid one falls back to the
        //	ported poll loop (which is what Java does when the pattern is empty).
        var cronPattern = m_schedulerConfiguration.CronPattern;
        if (!Compiere.Util.Cron.SchedulingPattern.TryParse(cronPattern, out var pattern) || pattern is null)
        {
            base.Run();
            return;
        }

        var next = pattern.NextMatchingTime(DateTime.Now);
        while (!m_canContinue || next is not null)
        {
            if (m_interrupted || !m_canContinue)
            {
                return;
            }

            //	Sleep in one-second slices so an interrupt (server stop) is noticed promptly.
            var wait = next is null ? TimeSpan.Zero : next.Value - DateTime.Now;
            while (wait > TimeSpan.Zero && !m_interrupted)
            {
                var slice = wait > TimeSpan.FromSeconds(1) ? TimeSpan.FromSeconds(1) : wait;
                try
                {
                    Thread.Sleep(slice);
                }
                catch (ThreadInterruptedException)
                {
                    return;
                }

                wait = next is null ? TimeSpan.Zero : next.Value - DateTime.Now;
            }

            if (m_interrupted)
            {
                return;
            }

            _ = DoWork();
            next = pattern.NextMatchingTime(DateTime.Now);
            if (next is not null)
            {
                m_schedulerConfiguration.DateNextRun = next;
                m_schedulerConfiguration.SaveEx();
            }
        }
    }

    /// <inheritdoc />
    public override string ToString() => "Scheduler[" + m_schedulerConfiguration.Name + ", " + GetStatistics() + "]";
}