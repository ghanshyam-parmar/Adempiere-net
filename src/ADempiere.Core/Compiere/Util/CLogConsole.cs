using System.Text;

namespace Compiere.Util;

/// <summary>
/// Adempiere Console Logger.
/// Port of <c>org.compiere.util.CLogConsole</c> (271 Java lines).
/// </summary>
/// <remarks>
/// Line-for-line port of the console handler logic.
/// <para>
/// Substitutions for the absent <c>java.util.logging</c> classes (the same class-carried contract as
/// <c>CLogFile</c>):
/// <list type="bullet">
/// <item><c>extends Handler</c> → the handler contract (level, formatter, filter, <c>isLoggable</c>, <c>publish</c>,
/// <c>flush</c>, <c>close</c>) is carried by this class itself: <see cref="SetFormatter"/>/<see cref="GetFormatter"/> and
/// <see cref="SetFilter"/> replace the inherited accessors, and <see cref="IsLoggable"/> reproduces Java's
/// <c>Handler.isLoggable</c> (record level at least the handler level, OFF disables everything, then the filter).</item>
/// <item><c>java.util.logging.LogRecord</c> → the port's <see cref="LogRecord"/> stand-in declared next to
/// <c>CLogErrorBuffer</c>; <c>java.util.logging.Level</c> → <see cref="LogLevel"/>.</item>
/// <item><c>java.io.PrintWriter</c> over <c>OutputStreamWriter(System.out/System.err)</c> → <see cref="TextWriter"/>:
/// <see cref="Console.Out"/>/<see cref="Console.Error"/> when no encoding is set, otherwise a
/// <see cref="StreamWriter"/> over <see cref="Console.OpenStandardOutput"/>/<see cref="Console.OpenStandardError"/> for
/// the requested encoding (Java's <c>new OutputStreamWriter(System.out, encoding)</c>). The encoding is kept in a field
/// so <see cref="Initialize"/> can rebuild the writers after <see cref="SetEncoding"/>. Gap: .NET's
/// <see cref="StreamWriter"/> writes the encoding's preamble (BOM) on the first write, which Java's
/// <c>OutputStreamWriter</c> does not; the default path (no encoding) uses <see cref="Console.Out"/> and is byte
/// identical.</item>
/// <item><c>reportError(String, Exception, int)</c> (the <c>ErrorManager</c> failures) → the same text written to
/// standard error; the <c>ErrorManager</c> failure codes have no counterpart and are dropped, as in
/// <c>CLogFile</c>.</item>
/// <item><c>DriverManager.setLogWriter(PrintWriter)</c> in <see cref="SetLevel"/> is omitted: JDBC's statement listing has
/// no counterpart because the port talks to ADO.NET providers, so Java's "FINEST also enables JDBC logging" side effect
/// is a documented gap. The level itself is set exactly as in Java.</item>
/// <item>The Java <c>setLevel(Level)</c> null guard is unnecessary (<see cref="LogLevel"/> is a value type) and the
/// Java <c>synchronized</c> modifier becomes a lock. <c>SecurityException</c>/<c>UnsupportedEncodingException</c> are not
/// declared because C# has no checked exceptions; <see cref="Encoding.GetEncoding(string)"/> throws
/// <see cref="ArgumentException"/> for an unknown name, which is the port's <c>UnsupportedEncodingException</c> and is
/// raised where Java's <c>super.setEncoding</c> raised it (before anything is changed).</item>
/// </list>
/// </para>
/// </remarks>
public class CLogConsole
{
    /// <summary>Console Handler.</summary>
    private static CLogConsole? s_console = null;

    /// <summary>
    /// Get Console Handler.
    /// </summary>
    /// <param name="create">Create if not exists.</param>
    /// <returns>Console handler, or <see langword="null"/> when it does not exist and <paramref name="create"/> is
    /// false.</returns>
    public static CLogConsole? Get(bool create)
    {
        if (s_console is null && create)
        {
            s_console = new CLogConsole();
        }

        return s_console;
    }	//	get

    /// <summary>
    /// Constructor.
    /// </summary>
    public CLogConsole()
    {
        if (s_console is null)
        {
            s_console = this;
        }
        else
        {
            ReportError("Console Handler exists already",
                new InvalidOperationException("Existing Handler"));
        }

        Initialize();
    }	//	CLogConsole

    /// <summary>Printed header.</summary>
    private bool m_doneHeader = false;

    /// <summary>Normal Writer.</summary>
    private TextWriter? m_writerOut = null;

    /// <summary>Error Writer.</summary>
    private TextWriter? m_writerErr = null;

    /// <summary>Encoding (Java's inherited <c>Handler.getEncoding()</c>; null until set).</summary>
    private string? m_encoding = null;

    /// <summary>Level (Java's inherited <c>Handler</c> level, default INFO).</summary>
    private LogLevel m_level = LogLevel.Info;

    /// <summary>Level guard (Java's <c>synchronized setLevel</c>).</summary>
    private readonly object m_levelLock = new();

    /// <summary>Formatter (Java's inherited <c>Handler.getFormatter()</c>).</summary>
    private CLogFormatter m_formatter = CLogFormatter.Get();

    /// <summary>Filter (Java's inherited <c>Handler.getFilter()</c>).</summary>
    private CLogFilter m_filter = CLogFilter.Get();

    /// <summary>
    /// Initialize.
    /// </summary>
    private void Initialize()
    {
        //	System.out.println("CLogConsole.initialize");
        //	Set Writers
        var encoding = GetEncoding();
        if (encoding is not null)
        {
            try
            {
                m_writerOut = CreateWriter(Console.OpenStandardOutput(), encoding);
                m_writerErr = CreateWriter(Console.OpenStandardError(), encoding);
            }
            catch (ArgumentException ex)	//	Java: UnsupportedEncodingException
            {
                ReportError("Opening encoded Writers", ex);
            }
        }

        m_writerOut ??= Console.Out;
        m_writerErr ??= Console.Error;

        //	Formatting
        SetFormatter(CLogFormatter.Get());
        //	Default Level
        SetLevel(LogLevel.Info);
        //	Filter
        SetFilter(CLogFilter.Get());
        //
    }	//	initialize

    /// <summary>
    /// Set Encoding.
    /// </summary>
    /// <param name="encoding">Encoding.</param>
    public void SetEncoding(string? encoding)
    {
        //	Java: super.setEncoding(encoding) validates and stores the name in the Handler field before returning.
        if (encoding is not null)
        {
            _ = Encoding.GetEncoding(encoding);	//	Java: UnsupportedEncodingException
        }

        m_encoding = encoding;
        //	Replace the current writer with a writer for the new encoding.
        Flush();
        Initialize();
    }	//	setEncoding

    /// <summary>
    /// Get Encoding (Java's inherited <c>Handler.getEncoding()</c>).
    /// </summary>
    /// <returns>The encoding, or <see langword="null"/> when none was set.</returns>
    public string? GetEncoding()
    {
        return m_encoding;
    }	//	getEncoding

    /// <summary>
    /// Set Level (Java's inherited <c>Handler.setLevel</c>).
    /// </summary>
    /// <param name="newLevel">New level.</param>
    public void SetLevel(LogLevel newLevel)
    {
        lock (m_levelLock)
        {
            //	Java: if (newLevel == null) return; — a C# enum is a value type, so the guard is unnecessary.
            //	GAP: DriverManager.setLogWriter on FINEST (JDBC statement listing) is not ported.
            m_level = newLevel;
        }
    }	//	setLevel

    /// <summary>
    /// Get Level (Java's inherited <c>Handler.getLevel()</c>).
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
    /// Set Formatter (Java's inherited <c>Handler.setFormatter</c>).
    /// </summary>
    /// <param name="formatter">Formatter.</param>
    public void SetFormatter(CLogFormatter formatter)
    {
        m_formatter = formatter;
    }	//	setFormatter

    /// <summary>
    /// Get Formatter (Java's inherited <c>Handler.getFormatter</c>).
    /// </summary>
    /// <returns>Formatter.</returns>
    public CLogFormatter GetFormatter()
    {
        return m_formatter;
    }	//	getFormatter

    /// <summary>
    /// Set Filter (Java's inherited <c>Handler.setFilter</c>).
    /// </summary>
    /// <param name="filter">Filter.</param>
    public void SetFilter(CLogFilter filter)
    {
        m_filter = filter;
    }	//	setFilter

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

        return m_filter.IsLoggable(record.Level, record.LoggerName, record.SourceClassName);
    }	//	isLoggable

    /// <summary>
    /// Publish.
    /// </summary>
    /// <param name="record">Log record.</param>
    public void Publish(LogRecord record)
    {
        var writerOut = m_writerOut;
        if (!IsLoggable(record) || writerOut is null)
        {
            return;
        }

        //	Format
        string? msg;
        try
        {
            msg = GetFormatter().Format(record);
        }
        catch (Exception ex)
        {
            ReportError("formatting", ex);
            return;
        }

        //	Output
        try
        {
            if (!m_doneHeader)
            {
                writerOut.Write(GetFormatter().GetHead(this));
                m_doneHeader = true;
            }

            if (record.Level == LogLevel.Severe
                || record.Level == LogLevel.Warning)
            {
                Flush();
                //	Java dereferences m_writerErr here; it is only null after close().
                m_writerErr!.Write(msg);
                Flush();
            }
            else
            {
                writerOut.Write(msg);
                writerOut.Flush();
            }
        }
        catch (Exception ex)
        {
            ReportError("writing", ex);
        }
    }	//	publish

    /// <summary>
    /// Flush.
    /// </summary>
    public void Flush()
    {
        try
        {
            m_writerOut?.Flush();
        }
        catch (Exception ex)
        {
            ReportError("flush out", ex);
        }

        try
        {
            m_writerErr?.Flush();
        }
        catch (Exception ex)
        {
            ReportError("flush err", ex);
        }
    }	//	flush

    /// <summary>
    /// Close.
    /// </summary>
    public void Close()
    {
        var writerOut = m_writerOut;
        if (writerOut is null)
        {
            return;
        }

        var writerErr = m_writerErr;

        //	Write Tail
        try
        {
            if (!m_doneHeader)
            {
                writerOut.Write(GetFormatter().GetHead(this));
            }

            //
            writerOut.Write(GetFormatter().GetTail(this));
        }
        catch (Exception ex)
        {
            ReportError("tail", ex);
        }

        //
        Flush();
        //	Close
        try
        {
            writerOut.Close();
        }
        catch (Exception ex)
        {
            ReportError("close out", ex);
        }

        m_writerOut = null;
        try
        {
            //	Java dereferences m_writerErr here (a NullPointerException is reported as a close failure).
            writerErr!.Close();
        }
        catch (Exception ex)
        {
            ReportError("close err", ex);
        }

        m_writerErr = null;
    }	//	close

    /// <summary>
    /// String Representation.
    /// </summary>
    /// <returns>Info.</returns>
    public override string ToString()
    {
        var sb = new StringBuilder("CLogConsole[");
        sb.Append("Level=").Append(GetLevel())
            .Append(']');
        return sb.ToString();
    } //	toString

    /// <summary>
    /// Java <c>Handler.reportError(String, Exception, int)</c> (the <c>ErrorManager</c> writes to standard error).
    /// </summary>
    /// <param name="message">Message.</param>
    /// <param name="exception">Optional exception.</param>
    private static void ReportError(string message, Exception? exception)
    {
        Console.Error.WriteLine(message);
        if (exception is not null)
        {
            Console.Error.WriteLine(exception.ToString());
        }
    }

    /// <summary>
    /// Java <c>new PrintWriter(new OutputStreamWriter(stream, encoding))</c>.
    /// </summary>
    /// <param name="stream">Target stream.</param>
    /// <param name="encoding">Encoding name.</param>
    /// <returns>The writer.</returns>
    private static StreamWriter CreateWriter(Stream stream, string encoding)
    {
        return new StreamWriter(stream, Encoding.GetEncoding(encoding));
    }
} // CLogConsole
