using System.Globalization;

namespace Compiere.Util;

/// <summary>
/// Adempiere Log File Handler.
/// Port of <c>org.compiere.util.CLogFile</c> (374 lines).
/// </summary>
/// <remarks>
/// Line-for-line port of the log-file creation, naming and rotation logic.
/// <para>
/// Substitutions for the absent <c>java.util.logging</c> classes (the same class-carried contract as
/// <c>CLogErrorBuffer</c>; no java.util.logging framework is invented):
/// <list type="bullet">
/// <item><c>extends Handler</c> → the handler contract (level, formatter, filter, <c>isLoggable</c>, <c>publish</c>,
/// <c>flush</c>, <c>close</c>) is carried by this class itself; <see cref="SetFormatter"/>/<see cref="GetFormatter"/>
/// and <see cref="SetFilter"/> replace the inherited accessors, and <see cref="IsLoggable"/> reproduces Java's
/// <c>Handler.isLoggable</c> (record level at least the handler level, OFF disables everything, then the filter).</item>
/// <item><c>java.util.logging.LogRecord</c> → the port's <see cref="LogRecord"/> stand-in declared next to
/// <c>CLogErrorBuffer</c>; <c>java.util.logging.Level</c> → <see cref="LogLevel"/>.</item>
/// <item><c>reportError(String, Exception, int)</c> (java.util.logging <c>ErrorManager</c> failures) → the same text
/// written to standard error (the <c>ErrorManager</c> constants have no counterpart and are dropped, as in
/// <c>CLogErrorBuffer</c>).</item>
/// <item><c>java.io.File</c> → <see cref="FileInfo"/>/<see cref="DirectoryInfo"/>/<see cref="System.IO.Directory"/>:
/// <c>exists()</c>/<c>isDirectory()</c> become <see cref="File.Exists(string)"/> and
/// <see cref="Directory.Exists(string)"/>, <c>mkdir()</c> becomes <see cref="Directory.CreateDirectory(string)"/> and
/// <c>getAbsolutePath()</c> becomes <see cref="FileSystemInfo.FullName"/>.</item>
/// <item><c>java.io.FileWriter(file, true)</c> → <see cref="StreamWriter(string, bool)"/> with
/// <c>append:true</c> (UTF-8 without BOM; Java used the platform default charset).</item>
/// <item><c>File.createTempFile(prefix, suffix)</c> → a unique file name built in <see cref="Path.GetTempPath"/> and
/// created empty, which is what the Java call does (a random middle part, the same prefix/suffix).</item>
/// <item><c>Ini.findAdempiereHome()</c> → <see cref="Ini.GetAdempiereHome"/>, the ported home lookup (the JMX lookup of
/// the Java <c>findAdempiereHome</c> is not ported, see <see cref="Ini"/>).</item>
/// <item><c>Timestamp(time).toString().substring(0, 10)</c> → the same <c>yyyy-MM-dd</c> text of the timestamp in the
/// local time zone.</item>
/// <item>The Java <c>setLevel(Level)</c> null guard is unnecessary in C# (<see cref="LogLevel"/> is a value type) and
/// the <c>synchronized</c> keyword becomes a lock; <c>SecurityException</c> is not declared (C# has no checked
/// exceptions).</item>
/// <item>The Java generated <c>CHandler</c> singleton semantics are kept: <see cref="Get"/> returns the one instance and
/// the constructor reports a duplicate handler through <see cref="ReportError"/>.</item>
/// </list>
/// </para>
/// </remarks>
public class CLogFile
{
    /// <summary>Singleton file handler.</summary>
    private static CLogFile? s_logFile = null;

    /// <summary>Adempiere Home.</summary>
    private string? m_adempiereHome = null;

    /// <summary>Printed header.</summary>
    private bool m_doneHeader = false;

    /// <summary>Output file.</summary>
    private FileInfo? m_file = null;

    /// <summary>File writer.</summary>
    private StreamWriter? m_writer = null;

    /// <summary>Current File Name Date.</summary>
    private string? m_fileNameDate = "";

    /// <summary>Record Counter.</summary>
    private int m_records = 0;

    /// <summary>Level (Java's inherited <c>Handler</c> level, default INFO).</summary>
    private LogLevel m_level = LogLevel.Info;

    /// <summary>Level guard (Java's <c>synchronized setLevel</c>).</summary>
    private readonly object m_levelLock = new();

    /// <summary>Formatter (Java's inherited <c>Handler.getFormatter()</c>).</summary>
    private CLogFormatter m_formatter = CLogFormatter.Get();

    /// <summary>Filter (Java's inherited <c>Handler.getFilter()</c>).</summary>
    private CLogFilter m_filter = CLogFilter.Get();

    /// <summary>
    /// Get File Logger.
    /// </summary>
    /// <param name="create">Create if not exists.</param>
    /// <param name="adempiereHome">Adempiere home.</param>
    /// <param name="isClient">Client.</param>
    /// <returns>File logger (or <see langword="null"/> when it does not exist and <paramref name="create"/> is false).
    /// </returns>
    public static CLogFile? Get(bool create, string? adempiereHome, bool isClient)
    {
        if (s_logFile is null && create)
        {
            s_logFile = new CLogFile(adempiereHome, true, isClient);
        }

        return s_logFile;
    }	//	get

    /// <summary>
    /// Constructor.
    /// </summary>
    /// <param name="adempiereHome">Adempiere home.</param>
    /// <param name="createLogDir">Create log directory if missing.</param>
    /// <param name="isClient">Client.</param>
    public CLogFile(string? adempiereHome, bool createLogDir, bool isClient)
    {
        if (s_logFile is null)
        {
            s_logFile = this;
        }
        else
        {
            ReportError("File Handler exists already",
                new InvalidOperationException("Existing Handler"));
        }

        //
        if (adempiereHome is not null && adempiereHome.Length > 0)
        {
            m_adempiereHome = adempiereHome;
        }
        else
        {
            m_adempiereHome = Ini.GetAdempiereHome();
        }

        Initialize(m_adempiereHome, createLogDir, isClient);
    }	//	CLogFile

    /// <summary>
    /// Initialize.
    /// </summary>
    /// <param name="adempiereHome">Log file base directory name.</param>
    /// <param name="createLogDir">Create log directory.</param>
    /// <param name="isClient">Client.</param>
    private void Initialize(string? adempiereHome, bool createLogDir, bool isClient)
    {
        //	System.out.println("CLogFile.initialize");
        //	Close Old File
        if (m_writer is not null)
        {
            Close();
        }

        m_doneHeader = false;
        //	New File Name
        if (!CreateFile(adempiereHome, createLogDir, isClient))
        {
            return;
        }

        //	New Writer
        try
        {
            m_writer = new StreamWriter(m_file!.FullName, append: true);
            m_records = 0;
        }
        catch (Exception ex)
        {
            ReportError("writer", ex);
            m_writer = null;
        }

        //	System.out.println(getFileName());

        //	Formatting
        SetFormatter(CLogFormatter.Get());
        //	Level
        SetLevel(LogLevel.All);
        //	Filter
        SetFilter(CLogFilter.Get());
    }	//	initialize

    /// <summary>
    /// Create Log File.
    /// </summary>
    /// <param name="baseDirName">Base log file directory name.</param>
    /// <param name="createLogDir">Create log directory.</param>
    /// <param name="isClient">Client.</param>
    /// <returns>True if created.</returns>
    private bool CreateFile(string? baseDirName, bool createLogDir, bool isClient)
    {
        var fileName = baseDirName;
        try
        {
            //	Test AdempiereHome
            if (fileName is not null)
            {
                if (!Directory.Exists(fileName))
                {
                    ReportError("Invalid base directory: " + fileName, null);
                    fileName = null;
                }
            }

            //	Test/Create AdempiereHome/log
            if (fileName is not null && createLogDir)
            {
                fileName += Path.DirectorySeparatorChar + "log";
                if (!Directory.Exists(fileName))
                {
                    Directory.CreateDirectory(fileName);
                }

                if (!Directory.Exists(fileName))
                {
                    ReportError("Invalid log directory: " + fileName, null);
                    fileName = null;
                }
            }

            //	Test/Create AdempiereHome/log/file
            if (fileName is not null)
            {
                fileName += Path.DirectorySeparatorChar;
                if (isClient)
                {
                    fileName += "client";
                }

                m_fileNameDate = GetFileNameDate(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
                fileName += m_fileNameDate + "_";
                for (var i = 0; i < 100; i++)
                {
                    var finalName = fileName + i + ".log";
                    if (!File.Exists(finalName))
                    {
                        m_file = new FileInfo(finalName);
                        break;
                    }
                }
            }

            if (m_file is null)
            {	//	Fallback create temp file
                m_fileNameDate = GetFileNameDate(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
                m_file = CreateTempFile("adempiere" + m_fileNameDate + "_", ".log");
            }
        }
        catch (Exception ex)
        {
            ReportError("file", ex);
            m_file = null;
            return false;
        }

        return true;
    }	//	createFile

    /// <summary>
    /// Get File Name Date portion.
    /// </summary>
    /// <param name="time">Time in ms.</param>
    /// <returns>Date String.</returns>
    public static string GetFileNameDate(long time)
    {
        //	Java: new Timestamp(time).toString().substring(0, 10)
        return DateTimeOffset.FromUnixTimeMilliseconds(time).LocalDateTime
            .ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }	//	getFileNameDate

    /// <summary>
    /// Rotate Log when day changes.
    /// </summary>
    /// <param name="time">Time.</param>
    private void RotateLog(long time)
    {
        if (m_fileNameDate is null
            || m_fileNameDate.Equals(GetFileNameDate(time), StringComparison.Ordinal))
        {
            return;
        }

        RotateLog();
    }	//	rotateLog

    /// <summary>
    /// Rotate Log.
    /// Called after Initialization.
    /// </summary>
    public void RotateLog()
    {
        Initialize(m_adempiereHome, true, Ini.IsClient());
    }	//	rotateLog

    /// <summary>
    /// Get File Name.
    /// </summary>
    /// <returns>File name.</returns>
    public string GetFileName()
    {
        if (m_file is not null)
        {
            return m_file.FullName;
        }

        return "";
    }	//	getFileName

    /// <summary>
    /// Get Log Directory.
    /// </summary>
    /// <returns>Log directory or null.</returns>
    public DirectoryInfo? GetLogDirectory()
    {
        if (m_file is not null)
        {
            return m_file.Directory;
        }

        return null;
    }	//	getLogDirectory

    /// <summary>
    /// Set Level.
    /// </summary>
    /// <param name="newLevel">New level.</param>
    public void SetLevel(LogLevel newLevel)
    {
        lock (m_levelLock)
        {
            //	Java: if (newLevel == null) return; — a C# enum is a value type, so the guard is unnecessary.
            m_level = newLevel;
        }
    }	//	setLevel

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
        if (!IsLoggable(record) || m_writer is null)
        {
            return;
        }

        RotateLog(record.Millis);

        //	Format
        string? msg;
        try
        {
            msg = m_formatter.Format(record);
        }
        catch (Exception ex)
        {
            ReportError("formatting", ex);
            return;
        }

        //	Output
        try
        {
            //	Java keeps writing through the field, so a rotation above may have replaced the writer; if the rotation
            //	could not open one, Java's write raises the NullPointerException this catch reports as a write failure.
            var writer = m_writer;
            if (!m_doneHeader)
            {
                writer!.Write(m_formatter.GetHead(this));
                m_doneHeader = true;
            }

            //
            writer!.Write(msg);
            m_records++;
            //
            if (record.Level == LogLevel.Severe
                || record.Level == LogLevel.Warning
                || m_records % 10 == 0)	//	flush every 10 records
            {
                Flush();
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
            m_writer?.Flush();
        }
        catch (Exception ex)
        {
            ReportError("flush", ex);
        }
    }	//	flush

    /// <summary>
    /// Close.
    /// </summary>
    public void Close()
    {
        var writer = m_writer;
        if (writer is null)
        {
            return;
        }

        //	Write Tail
        try
        {
            if (!m_doneHeader)
            {
                writer.Write(m_formatter.GetHead(this));
            }

            //
            writer.Write(m_formatter.GetTail(this));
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
            writer.Close();
        }
        catch (Exception ex)
        {
            ReportError("close", ex);
        }

        m_writer = null;
        m_file = null;
    }	//	close

    /// <summary>
    /// String Representation.
    /// </summary>
    /// <returns>Info.</returns>
    public override string ToString()
    {
        var sb = new System.Text.StringBuilder("CLogFile[");
        sb.Append(GetFileName()).Append(",Level=").Append(GetLevel())
            .Append(']');
        return sb.ToString();
    }	//	toString

    /// <summary>
    /// Java <c>Handler.reportError(String, Exception, int)</c> (the <c>ErrorManager</c> writes to stderr).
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
    /// Java <c>File.createTempFile(prefix, suffix)</c>: creates the empty file and returns it.
    /// </summary>
    /// <param name="prefix">Name prefix.</param>
    /// <param name="suffix">Name suffix.</param>
    /// <returns>The created file.</returns>
    private static FileInfo CreateTempFile(string prefix, string suffix)
    {
        var fileName = prefix + Guid.NewGuid().ToString("N") + suffix;
        var file = new FileInfo(Path.Combine(Path.GetTempPath(), fileName));
        file.Create().Dispose();
        return file;
    }
}	//	CLogFile
