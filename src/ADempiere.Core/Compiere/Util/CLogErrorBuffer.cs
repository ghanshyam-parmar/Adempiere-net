using System.Globalization;
using System.Text;
using Adempiere.Core.Domains.Models;

namespace Compiere.Util;

/// <summary>
/// Stand-in for <c>java.util.logging.LogRecord</c>.
/// </summary>
/// <remarks>
/// The Java class is part of the JDK; the port has no <c>java.util.logging</c> (see <see cref="CLogMgt"/>), so the record
/// data that <see cref="CLogErrorBuffer"/> consumes is carried by this type. Only the members the Java buffer/handler code
/// reads are present, with Java's getter/setter pairs expressed as properties and Java's default thread ID (10) kept.
/// </remarks>
public class LogRecord
{
    /// <summary>Creates a log record for <paramref name="level"/> and <paramref name="message"/>.</summary>
    /// <param name="level">Record level.</param>
    /// <param name="message">Message (Java <c>getMessage()</c>).</param>
    public LogRecord(LogLevel level, string? message)
    {
        Level = level;
        Message = message;
        Millis = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        ThreadId = 10;
    }

    /// <summary>Level (Java <c>getLevel()</c>/<c>setLevel()</c>).</summary>
    public LogLevel Level { get; set; }

    /// <summary>Message (Java <c>getMessage()</c>/<c>setMessage()</c>).</summary>
    public string? Message { get; set; }

    /// <summary>Event time in milliseconds since the epoch (Java <c>getMillis()</c>).</summary>
    public long Millis { get; set; }

    /// <summary>Record parameters (Java <c>getParameters()</c>).</summary>
    public object?[]? Parameters { get; set; }

    /// <summary>Thrown exception (Java <c>getThrown()</c>).</summary>
    public Exception? Thrown { get; set; }

    /// <summary>Logger name (Java <c>getLoggerName()</c>).</summary>
    public string? LoggerName { get; set; }

    /// <summary>Source class name (Java <c>getSourceClassName()</c>).</summary>
    public string? SourceClassName { get; set; }

    /// <summary>Source method name (Java <c>getSourceMethodName()</c>).</summary>
    public string? SourceMethodName { get; set; }

    /// <summary>Thread ID (Java <c>getThreadID()</c>; JDK default 10).</summary>
    public int ThreadId { get; set; }
}

/// <summary>
/// Client Error Buffer.
/// Port of <c>org.compiere.util.CLogErrorBuffer</c>.
/// </summary>
/// <remarks>
/// Line-for-line port of the buffer logic. Language mappings: <c>Properties ctx</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of string/object (the same <see cref="Env.GetCtx"/> singleton the Java class
/// stores under the same keys); <c>LinkedList</c> → <see cref="LinkedList{T}"/>; <c>ArrayList</c> → <see cref="List{T}"/>;
/// <c>Vector</c> → <see cref="IList{T}"/>; <c>StringBuffer</c> → <see cref="StringBuilder"/>;
/// <c>java.sql.Timestamp</c> → <see cref="DateTime"/>.
/// <para>
/// Substitutions for the absent <c>java.util.logging</c>/model classes (deliberately not invented):
/// <list type="bullet">
/// <item><c>extends Handler</c> → the handler contract (level, filter, <c>isLoggable</c>, <c>publish</c>,
/// <c>flush</c>, <c>close</c>) is carried by this class itself. <c>setFormatter</c>/<c>setFilter</c> have no
/// counterpart, so the <see cref="CLogFilter"/> is consulted directly in <see cref="IsLoggable"/> and formatting is done
/// by the private reproductions at the end of this file. Java's <c>Handler.isLoggable</c> semantics (record level must be
/// at least the handler level, OFF disables everything, then the filter decides) are reproduced exactly.</item>
/// <item><c>CLogFormatter</c> is not ported (it is not part of this batch): <see cref="Format"/>,
/// <see cref="GetClassMethod"/>, <see cref="GetParameters"/>, <see cref="GetExceptionTrace"/> and
/// <see cref="FillExceptionTrace"/> reproduce the Java bodies it uses, including the "short format" flag always being
/// <see langword="false"/> (CLogErrorBuffer never calls <c>setFormat</c>). Only Java's
/// <c>Toolkit.getDefaultToolkit().beep()</c> on SEVERE is omitted (no AWT), and .NET stack frames replace
/// <c>StackTraceElement</c> text. When <c>CLogFormatter</c> is ported these helpers should delegate to it.</item>
/// <item><c>reportError(String, Exception, int)</c> (java.util.logging <c>ErrorManager.GENERIC_FAILURE</c>) → the same text
/// written to standard error.</item>
/// <item><c>MIssue.create(record)</c> (model class not ported) → <see cref="CreateIssue"/> builds the
/// <see cref="X_AD_Issue"/> row from the record exactly as the Java constructor does; <c>MIssue.report()</c> is hard-coded
/// to return "-" in Java, so the row is saved and nothing is reported over the network (Java also returns
/// <see langword="null"/> from <c>create</c> in that case, which the caller ignores). <c>MSystem.isAutoErrorReport()</c>
/// becomes an <c>AD_System.IsAutoErrorReport</c> read with the Java default (<c>true</c> when unset);
/// <c>MSystem</c>/<c>Adempiere</c> system-information fields of <c>MIssue.init(ctx)</c> are not ported and stay unset.</item>
/// <item><c>DB.isConnected(false)</c> → <see cref="DB.IsConnected()"/> (the port's <see cref="DB"/> has no boolean
/// overload).</item>
/// <item><c>CLogMgt.getInfo(sb)</c> and <c>CLogMgt.getInfoDetail(sb, ctx)</c> in <see cref="GetErrorInfo"/> are omitted: the
/// ported <see cref="CLogMgt"/> only keeps the level and the sink, not the handler/file/database details those methods
/// print. The error/log text itself is unchanged.</item>
/// <item>Java locals that are never read are omitted (unused members): the <c>className</c> local of <c>publish</c> only
/// existed to force the source-class evaluation of the Java <c>LogRecord</c>.</item>
/// </list>
/// </para>
/// </remarks>
public class CLogErrorBuffer
{
    private const string ISSUE_ERROR_KEY = "org.compiere.util.CLogErrorBuffer.issueError";
    private const string HISTORY_KEY = "org.compiere.util.CLogErrorBuffer.history";
    private const string ERRORS_KEY = "org.compiere.util.CLogErrorBuffer.errors";
    private const string LOGS_KEY = "org.compiere.util.CLogErrorBuffer.logs";

    /// <summary>Error Buffer Size.</summary>
    private const int ERROR_SIZE = 20;

    /// <summary>Log Size.</summary>
    private const int LOG_SIZE = 100;

    /// <summary>Length of the issue info fields (<c>MIssue.INFOLENGTH</c>).</summary>
    private const int INFO_LENGTH = 2000;

    /// <summary>Value of the Java generated <c>X_AD_Issue.SYSTEMSTATUS_Evaluation</c> constant.</summary>
    private const string SYSTEMSTATUS_EVALUATION = "E";

    /// <summary>Logger (Java's <c>CLogFormatter</c> is not ported, so its output goes through this logger).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(CLogErrorBuffer));

    /// <summary>New Line (Java <c>CLogFormatter.NL</c> was <c>System.getProperty("line.separator")</c>).</summary>
    private static readonly string NL = Env.NL;

    /// <summary>Appender.</summary>
    private static CLogErrorBuffer? s_handler;

    /// <summary>Level (Java's inherited <c>Handler</c> level, default INFO).</summary>
    private LogLevel m_level = LogLevel.Info;

    /// <summary>Level guard (Java's <c>synchronized setLevel</c>).</summary>
    private readonly object m_levelLock = new();

    /// <summary>
    /// Get Client Log Handler.
    /// </summary>
    /// <param name="create">Create if not exists.</param>
    /// <returns>Handler, or <see langword="null"/> when it does not exist and <paramref name="create"/> is false.</returns>
    public static CLogErrorBuffer? Get(bool create)
    {
        if (s_handler is null && create)
        {
            s_handler = new CLogErrorBuffer();
        }

        return s_handler;
    }   //	get

    /// <summary>
    /// Constructor.
    /// </summary>
    /// <remarks>
    /// Java reports the duplicate handler through <c>reportError(msg, ex, ErrorManager.GENERIC_FAILURE)</c>; the port
    /// writes the same text to standard error (see the type remarks).
    /// </remarks>
    public CLogErrorBuffer()
    {
        if (s_handler is null)
        {
            s_handler = this;
        }
        else
        {
            ReportError("Error Handler exists already",
                new InvalidOperationException("Existing Handler"));
        }

        Initialize();
    }	//	CLogErrorBuffer

    /// <summary>
    /// Initialize.
    /// </summary>
    /// <remarks>
    /// Java sets <c>CLogFormatter.get()</c> as formatter and <c>CLogFilter.get()</c> as filter; the formatter is not
    /// ported and the filter is consulted directly (see the type remarks).
    /// </remarks>
    private void Initialize()
    {
        m_level = LogLevel.Info;
    }	//	initialize

    /// <summary>
    /// Issue Error.
    /// </summary>
    /// <returns>True if issue error.</returns>
    public bool IsIssueError()
    {
        if (Env.GetCtx().TryGetValue(ISSUE_ERROR_KEY, out var value) && value is bool b)
        {
            return b;
        }

        b = true;
        SetIssueError(b);
        return b;
    }	//	isIssueError

    /// <summary>
    /// Set Issue Error.
    /// </summary>
    /// <param name="issueError">Issue error.</param>
    public void SetIssueError(bool issueError)
    {
        Env.GetCtx()[ISSUE_ERROR_KEY] = issueError;
    }	//	setIssueError

    /// <summary>
    /// Set Level.
    /// <para>
    /// Ignore OFF - and higher then FINE.
    /// </para>
    /// </summary>
    /// <param name="newLevel">Level (OFF becomes SEVERE, ALL/FINEST/FINER become FINE).</param>
    public void SetLevel(LogLevel newLevel)
    {
        lock (m_levelLock)
        {
            switch (newLevel)
            {
                case LogLevel.Off:
                    m_level = LogLevel.Severe;
                    break;
                case LogLevel.All:
                case LogLevel.Finest:
                case LogLevel.Finer:
                    m_level = LogLevel.Fine;
                    break;
                default:
                    m_level = newLevel;
                    break;
            }
        }
    }	//	SetLevel

    /// <summary>
    /// Get Level.
    /// </summary>
    /// <returns>The handler level.</returns>
    public LogLevel GetLevel()
    {
        lock (m_levelLock)
        {
            return m_level;
        }
    }	//	getLevel

    /// <summary>
    /// Whether a record is loggable (Java <c>Handler.isLoggable</c>).
    /// </summary>
    /// <param name="record">Log record.</param>
    /// <returns>True when the record level passes the handler level and the filter.</returns>
    public bool IsLoggable(LogRecord record)
    {
        var levelValue = (int)GetLevel();
        if ((int)record.Level < levelValue || levelValue == (int)LogLevel.Off)
        {
            return false;
        }

        return CLogFilter.Get().IsLoggable(record.Level, record.LoggerName, record.SourceClassName);
    }	//	isLoggable

    /// <summary>
    /// Publish.
    /// </summary>
    /// <param name="record">Log record.</param>
    public void Publish(LogRecord record)
    {
        CheckContext();

        var ctx = Env.GetCtx();
        var logs = ctx.TryGetValue(LOGS_KEY, out var logsValue) ? logsValue as LinkedList<LogRecord> : null;
        if (!IsLoggable(record) || logs is null)
        {
            return;
        }

        //	Output
        lock (logs)
        {
            if (logs.Count >= LOG_SIZE)
            {
                logs.RemoveFirst();
            }

            logs.AddLast(record);
        }

        //	We have an error
        if (record.Level == LogLevel.Severe)
        {
            var errors = ctx.TryGetValue(ERRORS_KEY, out var errorsValue) ? errorsValue as LinkedList<LogRecord> : null;
            var history = ctx.TryGetValue(HISTORY_KEY, out var historyValue) ? historyValue as LinkedList<LogRecord[]> : null;
            if (errors is null || history is null)
            {
                //	Java had a NullPointerException here (BF [ 2973298 ]); the port returns instead of throwing.
                return;
            }

            if (errors.Count >= ERROR_SIZE)
            {
                errors.RemoveFirst();
                history.RemoveFirst();
            }

            //	Add Error
            errors.AddLast(record);

            //	Create History
            var recordHistory = new List<LogRecord>();
            for (var i = logs.Count - 1; i >= 0; i--)
            {
                var rec = logs.ElementAt(i);
                if (rec.Level == LogLevel.Severe)
                {
                    if (recordHistory.Count == 0)
                    {
                        recordHistory.Add(rec);
                    }
                    else
                    {
                        break;		//	don't include previous error
                    }
                }
                else
                {
                    recordHistory.Add(rec);
                    if (recordHistory.Count > 10)
                    {
                        break;		//	no more then 10 history records
                    }
                }
            }

            var historyArray = new LogRecord[recordHistory.Count];
            var no = 0;
            for (var i = recordHistory.Count - 1; i >= 0; i--)
            {
                historyArray[no++] = recordHistory[i];
            }

            history.AddLast(historyArray);

            //	Issue Reporting
            if (IsIssueError())
            {
                var loggerName = record.LoggerName ?? "";		//	class name
                var methodName = record.SourceMethodName ?? "";	//
                var ignorable = methodName.Equals("saveError", StringComparison.Ordinal)
                    || methodName.Equals("get_Value", StringComparison.Ordinal)
                    || methodName.Equals("dataSave", StringComparison.Ordinal)
                    || loggerName.Contains("Issue", StringComparison.Ordinal)
                    || loggerName.Contains("CConnection", StringComparison.Ordinal);
                if (DB.IsConnected() && !ignorable)
                {
                    SetIssueError(false);
                    try
                    {
                        CreateIssue(record);
                        SetIssueError(true);
                    }
                    catch (Exception)
                    {
                        //	failed to save exception to db, print to console
                        Console.Error.Write(Format(record));
                        SetIssueError(false);
                    }
                }
                else if (!ignorable)
                {
                    //	display to user if database connection not available
                    Console.Error.Write(Format(record));
                }
            }
        }
    }	// publish

    /// <summary>
    /// Flush (NOP).
    /// </summary>
    public void Flush()
    {
    }	// flush

    /// <summary>
    /// Close.
    /// </summary>
    public void Close()
    {
        Env.GetCtx().Remove(LOGS_KEY);
        Env.GetCtx().Remove(ERRORS_KEY);
        Env.GetCtx().Remove(HISTORY_KEY);
    }	// close

    /// <summary>
    /// Get ColumnNames of Log Entries.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <returns>Column names.</returns>
    public IList<string> GetColumnNames(IDictionary<string, object?> ctx)
    {
        var cn = new List<string>
        {
            Msg.GetMsg(ctx, "DateTime"),
            Msg.GetMsg(ctx, "Level"),
            //
            Msg.GetMsg(ctx, "Class.Method"),
            Msg.GetMsg(ctx, "Message"),
            //2
            Msg.GetMsg(ctx, "Parameter"),
            Msg.GetMsg(ctx, "Trace"),
        };
        //
        return cn;
    }	//	getColumnNames

    /// <summary>
    /// Get Log Data.
    /// </summary>
    /// <param name="errorsOnly">If true errors otherwise log.</param>
    /// <returns>Data rows.</returns>
    public IList<IList<object?>> GetLogData(bool errorsOnly)
    {
        var records = GetRecords(errorsOnly);
        var rows = new List<IList<object?>>(records.Length);

        foreach (var record in records)
        {
            var cols = new List<object?>
            {
                DateTimeOffset.FromUnixTimeMilliseconds(record.Millis).LocalDateTime,
                GetLevelName(record.Level),
                //
                GetClassMethod(record),
                record.Message,
                //
                GetParameters(record),
                GetExceptionTrace(record),
            };
            //
            rows.Add(cols);
        }

        return rows;
    }	//	getData

    /// <summary>
    /// Get Array of events with most recent first.
    /// </summary>
    /// <param name="errorsOnly">If true errors otherwise log.</param>
    /// <returns>Array of events.</returns>
    public LogRecord[] GetRecords(bool errorsOnly)
    {
        CheckContext();

        var ctx = Env.GetCtx();
        if (errorsOnly)
        {
            var errors = ctx.TryGetValue(ERRORS_KEY, out var errorsValue) ? errorsValue as LinkedList<LogRecord> : null;
            if (errors is null)
            {
                return Array.Empty<LogRecord>();
            }

            lock (errors)
            {
                return [.. errors];
            }
        }

        var logs = ctx.TryGetValue(LOGS_KEY, out var logsValue) ? logsValue as LinkedList<LogRecord> : null;
        if (logs is null)
        {
            return Array.Empty<LogRecord>();
        }

        lock (logs)
        {
            return [.. logs];
        }
    }	//	getEvents

    /// <summary>
    /// Reset Error Buffer.
    /// </summary>
    /// <param name="errorsOnly">If true errors otherwise log.</param>
    public void ResetBuffer(bool errorsOnly)
    {
        CheckContext();

        var ctx = Env.GetCtx();
        var logs = ctx.TryGetValue(LOGS_KEY, out var logsValue) ? logsValue as LinkedList<LogRecord> : null;
        var errors = ctx.TryGetValue(ERRORS_KEY, out var errorsValue) ? errorsValue as LinkedList<LogRecord> : null;
        var history = ctx.TryGetValue(HISTORY_KEY, out var historyValue) ? historyValue as LinkedList<LogRecord[]> : null;
        if (errors is null || history is null)
        {
            return;
        }

        lock (errors)
        {
            errors.Clear();
            history.Clear();
        }

        if (!errorsOnly && logs is not null)
        {
            lock (logs)
            {
                logs.Clear();
            }
        }
    }	//	resetBuffer

    /// <summary>
    /// Get/Put Error Info in String.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="errorsOnly">If true errors otherwise log.</param>
    /// <returns>Error info.</returns>
    public string GetErrorInfo(IDictionary<string, object?>? ctx, bool errorsOnly)
    {
        CheckContext();

        var sb = new StringBuilder();
        var envCtx = Env.GetCtx();
        //
        if (errorsOnly)
        {
            var history = envCtx.TryGetValue(HISTORY_KEY, out var historyValue) ? historyValue as LinkedList<LogRecord[]> : null;
            if (history is not null)
            {
                foreach (var records in history)
                {
                    sb.Append("-------------------------------\n");
                    foreach (var record in records)
                    {
                        sb.Append(Format(record));
                    }
                }
            }
        }
        else
        {
            var logs = envCtx.TryGetValue(LOGS_KEY, out var logsValue) ? logsValue as LinkedList<LogRecord> : null;
            if (logs is not null)
            {
                foreach (var record in logs)
                {
                    sb.Append(Format(record));
                }
            }
        }

        sb.Append('\n');
        //	GAP: CLogMgt.getInfo(sb) and CLogMgt.getInfoDetail(sb, ctx) are not ported (see the type remarks).
        _ = ctx;
        //
        return sb.ToString();
    }	//	getErrorInfo

    /// <summary>
    /// Ensures the three context lists exist.
    /// </summary>
    private static void CheckContext()
    {
        var ctx = Env.GetCtx();
        if (!ctx.ContainsKey(LOGS_KEY))
        {
            ctx[LOGS_KEY] = new LinkedList<LogRecord>();
        }

        if (!ctx.ContainsKey(ERRORS_KEY))
        {
            ctx[ERRORS_KEY] = new LinkedList<LogRecord>();
        }

        if (!ctx.ContainsKey(HISTORY_KEY))
        {
            ctx[HISTORY_KEY] = new LinkedList<LogRecord[]>();
        }
    }

    /// <summary>
    /// String Representation.
    /// </summary>
    /// <returns>Info.</returns>
    public override string ToString()
    {
        CheckContext();

        var ctx = Env.GetCtx();
        var logs = ctx.TryGetValue(LOGS_KEY, out var logsValue) ? logsValue as LinkedList<LogRecord> : null;
        var errors = ctx.TryGetValue(ERRORS_KEY, out var errorsValue) ? errorsValue as LinkedList<LogRecord> : null;
        var history = ctx.TryGetValue(HISTORY_KEY, out var historyValue) ? historyValue as LinkedList<LogRecord[]> : null;
        var sb = new StringBuilder("CLogErrorBuffer[");
        sb.Append("Errors=").Append(errors?.Count ?? 0)
            .Append(",History=").Append(history?.Count ?? 0)
            .Append(",Logs=").Append(logs?.Count ?? 0)
            .Append(",Level=").Append(GetLevelName(GetLevel()))
            .Append(']');
        return sb.ToString();
    }	//	toString

    /**************************************************************************
     * 	Reproductions of CLogFormatter, MIssue and java.util.logging helpers
     *************************************************************************/

    /// <summary>Java <c>Level.getName()</c> of a record level.</summary>
    private static string GetLevelName(LogLevel level) => level switch
    {
        LogLevel.All => "ALL",
        LogLevel.Finest => "FINEST",
        LogLevel.Finer => "FINER",
        LogLevel.Fine => "FINE",
        LogLevel.Config => "CONFIG",
        LogLevel.Info => "INFO",
        LogLevel.Warning => "WARNING",
        LogLevel.Severe => "SEVERE",
        _ => "OFF",
    };

    /// <summary>Java <c>Handler.reportError(String, Exception, int)</c> (the <c>ErrorManager</c> writes to stderr).</summary>
    private static void ReportError(string message, Exception exception)
    {
        Console.Error.WriteLine(message);
        Console.Error.WriteLine(exception.ToString());
    }

    /// <summary>
    /// Reproduction of <c>CLogFormatter.format(record)</c> (the formatter is not ported).
    /// </summary>
    /// <remarks>
    /// Java builds a <c>Timestamp</c> string and takes <c>substring(11, 23)</c>; the port formats the same 12 characters
    /// (<c>HH:mm:ss.fff</c>) directly. Java's <c>Toolkit.beep()</c> on SEVERE has no counterpart (no AWT).
    /// </remarks>
    private static string Format(LogRecord record)
    {
        var sb = new StringBuilder();

        var millis = record.Millis;
        var timestamp = millis == 0
            ? DateTime.Now
            : DateTimeOffset.FromUnixTimeMilliseconds(millis).LocalDateTime;
        //	Java: new Timestamp(ms).toString() + "00", then substring(11, 23) — "HH:mm:ss.fff".
        var tsStr = timestamp.ToString("yyyy-MM-dd HH:mm:ss.fffffff", CultureInfo.InvariantCulture) + "00";

        /**	Time/Error		*/
        var spaces = 0;
        if (record.Level == LogLevel.Severe)
        {
            sb.Append("===========> ");
        }
        else if (record.Level == LogLevel.Warning)
        {
            sb.Append("-----------> ");
        }
        else
        {
            sb.Append(tsStr.Substring(11, 12));
            spaces = 11;
            if (record.Level == LogLevel.Info)
            {
                spaces = 1;
            }
            else if (record.Level == LogLevel.Config)
            {
                spaces = 3;
            }
            else if (record.Level == LogLevel.Fine)
            {
                spaces = 5;
            }
            else if (record.Level == LogLevel.Finer)
            {
                spaces = 7;
            }
            else if (record.Level == LogLevel.Finest)
            {
                spaces = 9;
            }

            sb.Append("                          "[..spaces]);
        }

        /**	Class.method	**/
        sb.Append(GetClassMethod(record)).Append(": ");

        /**	Message			**/
        sb.Append(record.Message);
        /** Parameters		**/
        var parameters = GetParameters(record);
        if (parameters.Length > 0)
        {
            sb.Append(" (").Append(parameters).Append(')');
        }

        /**	Thread			**/
        if (record.ThreadId != 10)
        {
            sb.Append(" [").Append(record.ThreadId).Append(']');
        }

        //
        sb.Append(NL);
        if (record.Thrown is not null)
        {
            sb.Append(GetExceptionTrace(record)).Append(NL);
        }

        return sb.ToString();
    }	//	format

    /// <summary>Reproduction of <c>CLogFormatter.getClassMethod(record)</c>.</summary>
    private static string GetClassMethod(LogRecord record)
    {
        var sb = new StringBuilder();
        var className = record.LoggerName;
        if (className is null
            || className.Contains("default", StringComparison.Ordinal)	//	anonymous logger
            || className.Contains("global", StringComparison.Ordinal))	//	global logger
        {
            className = record.SourceClassName;
        }

        if (className is not null)
        {
            var index = className.LastIndexOf('.');
            if (index != -1)
            {
                sb.Append(className[(index + 1)..]);
            }
            else
            {
                sb.Append(className);
            }
        }
        else
        {
            sb.Append(record.LoggerName);
        }

        if (record.SourceMethodName is not null)
        {
            sb.Append('.').Append(record.SourceMethodName);
        }

        var retValue = sb.ToString();
        if (retValue.Equals("Trace.printStack", StringComparison.Ordinal))
        {
            return "";
        }

        return retValue;
    }	//	getClassMethod

    /// <summary>Reproduction of <c>CLogFormatter.getParameters(record)</c>.</summary>
    private static string GetParameters(LogRecord record)
    {
        var sb = new StringBuilder();
        var parameters = record.Parameters;
        if (parameters is not null && parameters.Length > 0)
        {
            for (var i = 0; i < parameters.Length; i++)
            {
                if (i > 0)
                {
                    sb.Append(", ");
                }

                sb.Append(parameters[i]);
            }
        }

        return sb.ToString();
    }	//	getParameters

    /// <summary>Reproduction of <c>CLogFormatter.getExceptionTrace(record)</c>.</summary>
    private static string? GetExceptionTrace(LogRecord record)
    {
        var thrown = record.Thrown;
        if (thrown is null)
        {
            return null;
        }

        var sb = new StringBuilder();
        try
        {
            FillExceptionTrace(sb, "", thrown);
        }
        catch (Exception)
        {
            //	Java swallows the formatting error as well.
        }

        return sb.ToString();
    }	//	getException

    /// <summary>
    /// Reproduction of <c>CLogFormatter.fillExceptionTrace(sb, hdr, thrown)</c>.
    /// </summary>
    /// <remarks>
    /// Java works on <c>StackTraceElement[]</c> and a <c>ServerException</c> (RMI) check; the port parses the .NET
    /// <see cref="Exception.StackTrace"/> text, keeps the frames whose class belongs to the port, and walks
    /// <see cref="Exception.InnerException"/> where Java used <c>getCause()</c>. Java's <c>SQLException</c>
    /// state/error-code suffix is not reproducible because <see cref="System.Data.Common.DbException"/> does not expose
    /// them.
    /// </remarks>
    private static void FillExceptionTrace(StringBuilder sb, string hdr, Exception thrown)
    {
        sb.Append(hdr).Append(thrown.ToString());

        sb.Append(NL);
        //
        var trace = thrown.StackTrace?.Split(["\r\n", "\n"], StringSplitOptions.None) ?? Array.Empty<string>();
        var adempiereTrace = false;
        var adempiereTraceNo = 0;
        for (var i = 0; i < trace.Length; i++)
        {
            var className = GetFrameClassName(trace[i]);
            adempiereTrace = className.StartsWith("Compiere.", StringComparison.Ordinal)
                || className.StartsWith("compiere.", StringComparison.Ordinal);
            if (adempiereTrace)
            {
                sb.Append("\tat ").Append(trace[i].Trim()).Append(NL);
            }
            else if (i > 20 || (i > 10 && adempiereTraceNo > 8))
            {
                break;
            }
            else
            {
                sb.Append("\tat ").Append(trace[i].Trim()).Append(NL);
            }

            if (adempiereTrace)
            {
                adempiereTraceNo++;
            }
        }

        //
        var cause = thrown.InnerException;
        if (cause is not null)
        {
            FillExceptionTrace(sb, "caused by: ", cause);
        }
    }	//	fillExceptionTrace

    /// <summary>Extracts the class name from a .NET stack-trace line (Java <c>StackTraceElement.getClassName()</c>).</summary>
    private static string GetFrameClassName(string frame)
    {
        var index = frame.IndexOf(" at ", StringComparison.Ordinal);
        if (index == -1)
        {
            return "";
        }

        var text = frame[(index + 4)..].Trim();
        var paren = text.IndexOf('(');
        if (paren != -1)
        {
            text = text[..paren];
        }

        var lastDot = text.LastIndexOf('.');
        return lastDot == -1 ? text : text[..lastDot];
    }

    /// <summary>
    /// Reproduction of <c>MIssue.create(record)</c>: the Java method saves the issue row and returns
    /// <see langword="null"/> because <c>MIssue.report()</c> returns "-" unconditionally.
    /// </summary>
    private static void CreateIssue(LogRecord record)
    {
        Log.Config(record.Message ?? "");
        if (!DB.IsConnected() || !IsAutoErrorReport())
        {
            return;
        }

        var issue = new X_AD_Issue(Env.GetCtx(), 0, null);
        issue.SourceClassName = record.SourceClassName;
        issue.SourceMethodName = record.SourceMethodName;
        issue.LoggerName = record.LoggerName;
        var summary = record.Message;
        if (record.Thrown is { } thrown)
        {
            if (summary is not null && summary.Length > 0)
            {
                summary = thrown + " " + summary;
            }

            if (summary is null || summary.Length == 0)
            {
                summary = thrown.ToString();
            }

            //
            var error = new StringBuilder();
            var trace = thrown.StackTrace?.Split(["\r\n", "\n"], StringSplitOptions.None) ?? Array.Empty<string>();
            var count = 0;
            for (var i = 0; i < trace.Length; i++)
            {
                var line = trace[i].Trim();
                if (line.Contains("Adempiere", StringComparison.OrdinalIgnoreCase)
                    || line.Contains("Compiere", StringComparison.OrdinalIgnoreCase))
                {
                    error.Append(line).Append('\n');
                    if (count == 0)
                    {
                        var paren = line.IndexOf('(');
                        var source = paren != -1 ? line[..paren] : line;
                        var at = source.IndexOf(" at ", StringComparison.Ordinal);
                        if (at != -1)
                        {
                            source = source[(at + 4)..];
                        }

                        issue.SourceClassName = source.Trim();
                        issue.LineNo = 0;
                    }

                    count++;
                }

                if (count > 5 || error.Length > 2000)
                {
                    break;
                }
            }

            issue.ErrorTrace = TruncateTrace(error.ToString());
            //	Stack
            issue.StackTrace = TruncateTrace(thrown.ToString());
        }

        if (summary is null || summary.Length == 0)
        {
            summary = "??";
        }

        issue.IssueSummary = TruncateSummary(summary);
        issue.Set_ValueOfColumn(X_AD_Issue.COLUMNNAME_Record_ID, 1);
        //	Processed is getter-only in the generated row (the Java setProcessed is a PO value set).
        issue.Set_ValueOfColumn(X_AD_Issue.COLUMNNAME_Processed, "N");
        issue.SystemStatus = SYSTEMSTATUS_EVALUATION;
        issue.SaveEx();
        //	MIssue.report() returns "-" (reporting is disabled), so create() returns null: nothing is reported.
    }	//	create

    /// <summary>Reproduction of <c>MIssue.setIssueSummary</c> (java package prefixes removed, truncated).</summary>
    private static string TruncateSummary(string value)
    {
        var summary = value.Replace("java.lang.", "", StringComparison.Ordinal);
        summary = summary.Replace("java.sql.", "", StringComparison.Ordinal);
        return summary.Length > INFO_LENGTH ? summary[..(INFO_LENGTH - 1)] : summary;
    }	//	setIssueSummary

    /// <summary>Reproduction of <c>MIssue.setStackTrace</c>/<c>setErrorTrace</c> (truncated to 2000 chars).</summary>
    private static string TruncateTrace(string value)
    {
        var trace = value.Replace("java.lang.", "", StringComparison.Ordinal);
        trace = trace.Replace("java.sql.", "", StringComparison.Ordinal);
        return trace.Length > INFO_LENGTH ? trace[..(INFO_LENGTH - 1)] : trace;
    }	//	setStackTrace

    /// <summary>Reproduction of <c>MSystem.isAutoErrorReport()</c> (MSystem is not ported).</summary>
    private static bool IsAutoErrorReport()
    {
        const string sql = "SELECT IsAutoErrorReport FROM AD_System ORDER BY AD_System_ID";
        var value = DB.GetSQLValueStringEx(null, sql);
        //	MSystem sets the mandatory value to true when it is null.
        return value is null || string.Equals(value, "Y", StringComparison.Ordinal);
    }	//	isAutoErrorReport
}	//	CLogErrorBuffer
