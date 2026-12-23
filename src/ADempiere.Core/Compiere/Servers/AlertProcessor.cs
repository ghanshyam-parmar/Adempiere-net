using Adempiere.Print.Export;
using Adempiere.Spin.Queue.Notification;
using Compiere.Model;
using Compiere.Util;

namespace Compiere.Servers;

/// <summary>
/// Alert processor: evaluates the alert rules of every <c>AD_Alert</c> of an <c>AD_AlertProcessor</c> row and notifies the recipients.
/// Port of <c>org.compiere.server.AlertProcessor</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions / gaps:</b></para>
/// <list type="bullet">
/// <item>Java builds an XLS attachment (when <c>ALERT_SEND_ATTACHMENT_AS_XLS</c>) through <c>ArrayExcelExporter</c> and adds it to the
/// <c>DefaultNotifier</c> queue; the port produces the same XLS file through the ported <see cref="ArrayExcelExporter"/> (the
/// <c>CreateReportFile</c> of the rule) and attaches it through the notification queue (<c>DefaultNotifier.AddAttachment</c> stores an
/// <c>AD_Attachment</c> row per notification, verified by the <c>--queue-probe</c> diagnostic).</item>
/// <item><c>java.util.Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of <c>string, object?</c>. Java's
/// <c>DB.executeUpdate(sql, ignoreError, trxName)</c> → <see cref="DB.ExecuteUpdate(string, IReadOnlyList{object?}?, string?, int)"/>
/// with <c>null</c> parameters.</item>
/// </list>
/// </remarks>
public class AlertProcessor : AdempiereServer
{
    /// <summary>The dictionary row (Java <c>m_model</c>).</summary>
    /// <summary>Static logger for the static report helpers.</summary>
    private static readonly CLogger StaticLog = CLogger.GetCLogger(typeof(AlertProcessor));

    private readonly MAlertProcessor m_model;

    /// <summary>Last summary (Java <c>m_summary</c>).</summary>
    private string m_summary = string.Empty;

    /// <summary>Errors of the run (Java <c>m_errors</c>).</summary>
    private string m_errors = string.Empty;

    /// <summary>Creates the alert processor for its dictionary row (Java <c>AlertProcessor(MAlertProcessor)</c>).</summary>
    /// <param name="model">the <c>AD_AlertProcessor</c> row.</param>
    public AlertProcessor(MAlertProcessor model)
        : base(model.Name)
    {
        m_model = model;
        SetProcessor(model);
        //	Java: super(model, 180) - 3 minute delay.
        SetSleepSeconds(180);
    }

    /// <summary>The dictionary row (port-only accessor).</summary>
    public MAlertProcessor GetModel() => m_model;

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
        m_errors = string.Empty;

        var count = 0;
        var countError = 0;
        var alerts = m_model.GetAlerts(false);
        foreach (var alertRow in alerts)
        {
            //	The ported model returns the generated X_AD_Alert rows; Java's getAlerts returns MAlert (which extends X_AD_Alert).
            var alert = alertRow as MAlert ?? new MAlert(Env.GetCtx(), alertRow.GetID(), null);
            if (!ProcessAlert(alert))
            {
                countError++;
            }

            count++;
        }

        var summary = "Total=" + count;
        if (countError > 0)
        {
            summary += ", Not processed=" + countError;
        }

        summary += " - ";
        m_summary = summary + m_summary;

        var deletedLogs = m_model.DeleteLog();
        m_summary += "Logs deleted=" + deletedLogs;
        AddAlertProcessorLog();
        return true;
    }

    /// <summary>The server info line (Java <c>getServerInfo</c>).</summary>
    public string GetServerInfo() => "#" + GetWorkCount() + " - Last=" + m_summary;

    /// <summary>Adds the <c>AD_AlertProcessorLog</c> row (Java <c>addAlertProcessorLog</c>).</summary>
    private void AddAlertProcessorLog()
    {
        var alertProcessorLog = new MAlertProcessorLog(m_model, m_summary, null);
        alertProcessorLog.Reference = "#" + GetWorkCount() + " - " + TimeUtil.FormatElapsed(GetStart());
        alertProcessorLog.TextMsg = m_errors;
        alertProcessorLog.SaveEx();
    }

    /// <summary>Processes one alert (Java <c>processAlert</c>).</summary>
    /// <param name="alert">the alert.</param>
    /// <returns>whether the alert was valid and processed.</returns>
    private bool ProcessAlert(MAlert alert)
    {
        if (alert.IsValid != "Y")
        {
            return false;
        }

        Log.Info(alert.ToString() ?? string.Empty);
        var message = (alert.AlertMessage ?? string.Empty) + "\n";

        var valid = true;
        var processed = false;
        var attachments = new List<FileInfo>();
        var rules = alert.GetRules(false);
        for (var i = 0; i < rules.Length; i++)
        {
            if (i > 0)
            {
                message += "\n";
            }

            var trxName = (string?)null; // assume r/o
            var rule = rules[i];
            if (rule.IsValid != "Y")
            {
                continue;
            }

            Log.Fine(rule.ToString() ?? string.Empty);

            var sql = rule.PreProcessing;
            if (!string.IsNullOrEmpty(sql))
            {
                var no = DB.ExecuteUpdate(sql, null, trxName);
                if (no == -1)
                {
                    var error = CLogger.RetrieveError()?.Name ?? string.Empty;
                    rule.ErrorMsg = "Pre=" + error;
                    m_errors += "Pre=" + error;
                    rule.IsValid = "N";
                    rule.SaveEx();
                    valid = false;
                    break;
                }
            }

            sql = rule.GetSql(true);
            try
            {
                var text = MSysConfig.GetBooleanValue("ALERT_SEND_ATTACHMENT_AS_XLS", true, Env.GetAD_Client_ID(Env.GetCtx()))
                    ? GetExcelReport(rule, sql, attachments)
                    : GetPlainTextReport(rule, sql);
                if (!string.IsNullOrEmpty(text))
                {
                    message += text;
                    processed = true;
                }
            }
            catch (Exception exception)
            {
                rule.ErrorMsg = "Select=" + exception.Message;
                m_errors += "Select=" + exception.Message;
                rule.IsValid = "N";
                rule.SaveEx();
                valid = false;
                break;
            }

            sql = rule.PostProcessing;
            if (!string.IsNullOrEmpty(sql))
            {
                var no = DB.ExecuteUpdate(sql, null, trxName);
                if (no == -1)
                {
                    var error = CLogger.RetrieveError()?.Name ?? string.Empty;
                    rule.ErrorMsg = "Post=" + error;
                    m_errors += "Post=" + error;
                    rule.IsValid = "N";
                    rule.SaveEx();
                    valid = false;
                    break;
                }
            }
        }

        if (!valid)
        {
            alert.IsValid = "N";
            alert.SaveEx();
            return false;
        }

        if (!processed)
        {
            m_summary += alert.Name + "=No Result - ";
            return true;
        }

        var dateFormat = DisplayType.GetDateFormat(DisplayType.DateTime);
        message += "\n\n";
        message += Msg.Translate(Env.GetCtx(), "Date") + " : " + dateFormat.Format(DateTime.Now);

        var users = alert.GetRecipientUsers();
        var countMail = NotifyUsers(users, alert.AlertSubject, message, attachments);
        m_summary += alert.Name + " (EMails+Notes=" + countMail + ") - ";
        return valid;
    }

    /// <summary>
    /// Queues the alert message for every recipient (Java <c>notifyUsers</c> through <c>QueueLoader</c>).
    /// </summary>
    /// <param name="users">the recipient user ids.</param>
    /// <param name="subject">the alert subject.</param>
    /// <param name="message">the alert message.</param>
    /// <param name="attachments">the report files produced for the alert.</param>
    /// <returns>the number of queued messages.</returns>
    private int NotifyUsers(IEnumerable<int> users, string? subject, string message, IReadOnlyList<FileInfo> attachments)
    {
        var countMail = 0;
        foreach (var userId in users)
        {
            try
            {
                var notifier = new DefaultNotifier()
                    .WithContext(Env.GetCtx())
                    .ClearMessage()
                    .WithApplicationType(DefaultNotifier.DefaultNotificationType_UserDefined)
                    .AddRecipient(userId)
                    .WithText(message)
                    .WithDescription(subject);
                foreach (var attachment in attachments)
                {
                    _ = notifier.AddAttachment(attachment, null);
                }

                _ = notifier.AddToQueue();
                countMail++;
            }
            catch (Exception exception)
            {
                Log.Warning("notifyUsers - " + exception.Message);
            }
        }

        return countMail;
    }

    /// <summary>Reads the rule query (Java <c>getData</c>): the header row, then one row per result.</summary>
    /// <param name="sql">the rule's query.</param>
    /// <returns>the data table.</returns>
    private static List<List<object?>> GetData(string sql)
    {
        var data = new List<List<object?>>();
        Exception? error = null;
        try
        {
            using var statement = DB.PrepareStatement(sql);
            using var reader = statement.ExecuteReader();
            var isFirstRow = true;
            while (reader.Read())
            {
                List<object?>? header = isFirstRow ? [] : null;
                List<object?> row = [];
                for (var col = 0; col < reader.FieldCount; col++)
                {
                    header?.Add(reader.GetName(col));
                    row.Add(reader.IsDBNull(col) ? null : reader.GetValue(col));
                }

                if (isFirstRow)
                {
                    data.Add(header!);
                }

                data.Add(row);
                isFirstRow = false;
            }
        }
        catch (Exception exception)
        {
            StaticLog.Severe(sql + ": " + exception.Message);
            error = exception;
        }

        if (error is not null)
        {
            throw new InvalidOperationException("(" + sql + ") " + "\n" + error.Message, error);
        }

        return data;
    }

    /// <summary>Builds the plain-text report of a rule (Java <c>getPlainTextReport</c>).</summary>
    /// <param name="rule">the rule.</param>
    /// <param name="sql">the query.</param>
    /// <returns>the text, or <see langword="null"/> when no row was selected.</returns>
    private static string? GetPlainTextReport(MAlertRule rule, string sql)
    {
        _ = rule;
        var result = new System.Text.StringBuilder();
        try
        {
            using var statement = DB.PrepareStatement(sql);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                result.Append("------------------\n");
                for (var col = 0; col < reader.FieldCount; col++)
                {
                    result.Append(reader.GetName(col)).Append(" = ");
                    result.Append(reader.IsDBNull(col) ? string.Empty : reader.GetString(col));
                    result.Append('\n');
                }
            }

            if (result.Length == 0)
            {
                StaticLog.Fine("No rows selected");
            }
        }
        catch (Exception exception)
        {
            throw new InvalidOperationException("(" + sql + ") " + "\n" + exception.Message, exception);
        }

        return result.ToString();
    }

    /// <summary>Builds the XLS report file of a rule (Java <c>getExcelReport</c>).</summary>
    /// <param name="rule">the rule.</param>
    /// <param name="sql">the query.</param>
    /// <param name="attachments">collects the created file.</param>
    /// <returns>the message naming the attachment, or <see langword="null"/> when no row was selected.</returns>
    private static string? GetExcelReport(MAlertRule rule, string sql, ICollection<FileInfo> attachments)
    {
        var data = GetData(sql);
        if (data.Count <= 1)
        {
            return null;
        }

        var file = rule.CreateReportFile("xls");
        var exporter = new ArrayExcelExporter(Env.GetCtx(), data, false);
        exporter.Export(file, null, false);
        attachments.Add(file);
        var msg = rule.Name + " (@SeeAttachment@ " + file.Name + ")\n";
        return Msg.ParseTranslation(Env.GetCtx(), msg);
    }

    /// <inheritdoc />
    public override string ToString() => "AlertProcessor[" + m_model.Name + ", " + GetStatistics() + "]";
}
