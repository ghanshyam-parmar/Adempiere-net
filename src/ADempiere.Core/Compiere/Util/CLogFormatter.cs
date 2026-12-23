using System.Globalization;
using System.Text;

namespace Compiere.Util;

/// <summary>
/// Adempiere Log Formatter.
/// Port of <c>org.compiere.util.CLogFormatter</c> (321 lines).
/// </summary>
/// <remarks>
/// Line-for-line port of the formatting logic.
/// <para>
/// Substitutions for the absent <c>java.util.logging</c> classes (the same class-carried contract as
/// <c>CLogErrorBuffer</c>, no java.util.logging framework is invented):
/// <list type="bullet">
/// <item><c>extends Formatter</c> → the formatter contract (<see cref="Format"/>, <see cref="GetHead"/>,
/// <see cref="GetTail"/>, <see cref="SetFormat"/>) is carried by this class itself.
/// <see cref="GetHead"/> and <see cref="GetTail"/> take the handler as <see cref="object"/>: Java only calls
/// <c>h.getClass().getName()</c> on it (the same text is produced from the handler's .NET type name), so no
/// <c>Handler</c> type is needed.</item>
/// <item><c>java.util.logging.LogRecord</c> → the port's <see cref="LogRecord"/> stand-in declared next to
/// <see cref="CLogErrorBuffer"/> (level, message, millis, parameters, thrown, logger/source names, thread id).</item>
/// <item><c>java.util.logging.Level</c> → <see cref="LogLevel"/> (the port declares the same numeric values).</item>
/// <item><c>System.getProperty("line.separator")</c> → <see cref="Env.NL"/> (the platform newline, as in the port's
/// other logging classes).</item>
/// <item><c>java.sql.Timestamp.toString()</c> (then <c>substring(11, 23)</c>) → the same 12-character
/// <c>HH:mm:ss.fff</c> text formatted from the record time with <see cref="CultureInfo.InvariantCulture"/>
/// (<see cref="FormatTimestamp"/> keeps the Java timestamp shape with a fixed seven-digit fraction). Java's
/// <c>try/catch</c> around the timestamp text (with the underscore fallback) is not reproduced because formatting a
/// .NET <see cref="DateTime"/> cannot fail.</item>
/// <item><c>Toolkit.getDefaultToolkit().beep()</c> on SEVERE is omitted: there is no AWT in the port (the same omission
/// as <c>CLogErrorBuffer</c>).</item>
/// <item><c>java.sql.SQLException.getSQLState()/getErrorCode()</c> → the trace text cannot add them because
/// <see cref="System.Data.Common.DbException"/> does not expose the SQL state/error code; the exception text itself is
/// unchanged. <c>java.rmi.ServerException</c> does not exist in the port (no RMI), so the Java
/// <c>thrown instanceof ServerException</c> condition reduces to the <c>org.compiere.</c> frame test that the port keeps
/// with the port's <c>Compiere.</c>/<c>compiere.</c> namespace prefixes (the same rule <c>CLogErrorBuffer</c> uses).
/// <c>StackTraceElement</c> → the <see cref="Exception.StackTrace"/> text lines and
/// <c>Throwable.getCause()</c> → <see cref="Exception.InnerException"/>.</item>
/// <item>The Java local <c>firstError</c> in <c>fillExceptionTrace</c> is assigned but never read; it is omitted (unused
/// local).</item>
/// </list>
/// </para>
/// </remarks>
public class CLogFormatter
{
    /// <summary>Singleton.</summary>
    private static CLogFormatter? s_formatter = null;

    /// <summary>New Line.</summary>
    public static readonly string NL = Env.NL;

    /// <summary>
    /// Get Formatter.
    /// </summary>
    /// <returns>Singleton.</returns>
    public static CLogFormatter Get()
    {
        return s_formatter ??= new CLogFormatter();
    }   //	get

    /// <summary>
    /// CLogFormatter.
    /// </summary>
    /// <remarks>
    /// Java calls <c>super()</c>, which only reaches <see cref="object"/> (the task of <c>java.util.logging.Formatter</c>);
    /// there is nothing to initialize in the port.
    /// </remarks>
    private CLogFormatter()
    {
    }	//	CLogFormatter

    /// <summary>Short Format.</summary>
    private bool m_shortFormat = false;

    /// <summary>
    /// Format a log record.
    /// </summary>
    /// <param name="record">Log record.</param>
    /// <returns>Formatted string.</returns>
    public string Format(LogRecord record)
    {
        var sb = new StringBuilder();

        var ms = record.Millis;
        var timestamp = ms == 0
            ? DateTime.Now
            : DateTimeOffset.FromUnixTimeMilliseconds(ms).LocalDateTime;
        //	Java: new Timestamp(ms).toString() + "00", then substring(11, 23) — "HH:mm:ss.fff". The fraction is written
        //	with a fixed seven digits so the Java length/shape is preserved, then the "00" tail is appended to it.
        var tsStr = FormatTimestamp(timestamp) + "00";

        /**	Time/Error		*/
        if (record.Level == LogLevel.Severe)
        {	//		   12:12:12.123
            sb.Append("===========> ");
            //	Java beeps the Toolkit when Ini.isClient(); no AWT in the port (see the type remarks).
        }
        else if (record.Level == LogLevel.Warning)
        {	//		   12:12:12.123
            sb.Append("-----------> ");
        }
        else
        {
            sb.Append(tsStr.Substring(11, 12));
            var spaces = 11;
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
        if (!m_shortFormat)
        {
            sb.Append(GetClassMethod(record)).Append(": ");
        }

        /**	Message			**/
        sb.Append(record.Message);
        /** Parameters		**/
        var parameters = GetParameters(record);
        if (parameters.Length > 0)
        {
            sb.Append(" (").Append(parameters).Append(')');
        }

        /**	Level			**
        sb.append(" ")
            .append(record.getLevel().getLocalizedName());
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

    /// <summary>
    /// Return the header string for a set of formatted records.
    /// </summary>
    /// <param name="handler">The target handler (Java's <c>Handler</c>; only its class name is used).</param>
    /// <returns>Header string.</returns>
    public string GetHead(object handler)
    {
        var className = GetHandlerClassName(handler);
        var sb = new StringBuilder()
            .Append("*** ")
            .Append(FormatTimestamp(DateTime.Now))
            .Append(" Adempiere Log (").Append(className)
            .Append(") ***").Append(NL);
        return sb.ToString();
    }	//	getHead

    /// <summary>
    /// Return the tail string for a set of formatted records.
    /// </summary>
    /// <param name="handler">The target handler (Java's <c>Handler</c>; only its class name is used).</param>
    /// <returns>Tail string.</returns>
    public string GetTail(object handler)
    {
        var className = GetHandlerClassName(handler);
        var sb = new StringBuilder()
            .Append(NL)
            .Append("*** ")
            .Append(FormatTimestamp(DateTime.Now))
            .Append(" Adempiere Log (").Append(className)
            .Append(") ***").Append(NL);
        return sb.ToString();
    }	//	getTail

    /// <summary>
    /// Set Format.
    /// </summary>
    /// <param name="shortFormat">Format.</param>
    public void SetFormat(bool shortFormat)
    {
        m_shortFormat = shortFormat;
    }	//	setFormat

    /// <summary>
    /// Get Class Method from Log Record.
    /// </summary>
    /// <param name="record">Record.</param>
    /// <returns>Class.method.</returns>
    public static string GetClassMethod(LogRecord record)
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

    /// <summary>
    /// Get Log Parameters.
    /// </summary>
    /// <param name="record">Log record.</param>
    /// <returns>Parameters empty string or parameters.</returns>
    public static string GetParameters(LogRecord record)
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

    /// <summary>
    /// Get Log Exception.
    /// </summary>
    /// <param name="record">Log record.</param>
    /// <returns>Null if no exception, otherwise the trace.</returns>
    public static string? GetExceptionTrace(LogRecord record)
    {
        var thrown = record.Thrown;
        if (thrown is null)
        {
            return null;
        }

        var sb = new StringBuilder();
        try
        {
            /** Print Stack		**
                StringWriter sw = new StringWriter();
                PrintWriter pw = new PrintWriter(sw);
                thrown.printStackTrace(pw);
                pw.close();
                sb.append(sw.toString());
                /**	Create Stack	**/
            FillExceptionTrace(sb, "", thrown);
        }
        catch (Exception)
        {
        }

        return sb.ToString();
    }	//	getException

    /// <summary>
    /// Fill Exception Trace.
    /// </summary>
    /// <param name="sb">String buffer.</param>
    /// <param name="hdr">Header.</param>
    /// <param name="thrown">Thrown.</param>
    private static void FillExceptionTrace(StringBuilder sb, string hdr, Exception thrown)
    {
        sb.Append(hdr)
            .Append(thrown.ToString());
        //	GAP: the Java java.sql.SQLException state/error-code suffix is not reproducible (DbException exposes neither).
        sb.Append(NL);
        //
        var trace = thrown.StackTrace?.Split(["\r\n", "\n"], StringSplitOptions.None) ?? [];
        var adempiereTrace = false;
        var adempiereTraceNo = 0;
        for (var i = 0; i < trace.Length; i++)
        {
            var className = GetFrameClassName(trace[i]);
            adempiereTrace = className.StartsWith("Compiere.", StringComparison.Ordinal)
                || className.StartsWith("compiere.", StringComparison.Ordinal);
            //	Java: if (thrown instanceof ServerException || adempiereTrace) — RMI is absent, so only the trace test is
            //	left, and non-adempiere frames break at the same limits Java uses.
            if (adempiereTrace)
            {
                sb.Append("\tat ").Append(trace[i].Trim()).Append(NL);
            }
            else if (i > 20
                || (i > 10 && adempiereTraceNo > 8))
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

    /// <summary>
    /// Java <c>Timestamp.toString()</c>: <c>yyyy-MM-dd HH:mm:ss.fffffff</c> with a fixed fraction width (Java prints
    /// nine nanosecond digits; seven tick digits are the .NET resolution).
    /// </summary>
    /// <param name="timestamp">Timestamp.</param>
    /// <returns>Java-shaped timestamp text.</returns>
    private static string FormatTimestamp(DateTime timestamp)
    {
        return timestamp.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)
            + '.'
            + (timestamp.Ticks % TimeSpan.TicksPerSecond).ToString("D7", CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Java <c>h.getClass().getName()</c> with the package removed (<c>lastIndexOf('.')</c>).
    /// </summary>
    /// <param name="handler">Handler.</param>
    /// <returns>The simple class name.</returns>
    private static string GetHandlerClassName(object handler)
    {
        //	Java dereferences the handler (NullPointerException); the port keeps the non-null parameter contract.
        var className = handler.GetType().FullName ?? handler.GetType().Name;
        var index = className.LastIndexOf('.');
        if (index != -1)
        {
            className = className[(index + 1)..];
        }

        return className;
    }

    /// <summary>Extracts the class name from a .NET stack-trace line (Java <c>StackTraceElement.getClassName()</c>).</summary>
    /// <param name="frame">Stack-trace line.</param>
    /// <returns>Class name.</returns>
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
}	//	CLogFormatter
