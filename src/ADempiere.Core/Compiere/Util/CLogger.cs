using System.Diagnostics;
using System.Globalization;

namespace Compiere.Util;

/// <summary>
/// ADempiere logger.
/// Port of <c>org.compiere.util.CLogger</c>.
/// </summary>
/// <remarks>
/// Deviations from Java:
/// <list type="bullet">
/// <item>The Java class extends <c>java.util.logging.Logger</c>; here the level gate is <see cref="CLogMgt"/> and the
/// output hook is <see cref="CLogMgt.Sink"/> (falling back to <see cref="Trace"/>).</item>
/// <item>Saved errors/warnings/infos are kept in <see cref="Env.GetCtx"/> under the same keys as Java
/// (<c>org.compiere.util.CLogger.lastError</c>, …), so <c>retrieveError</c> semantics are preserved.</item>
/// <item>Instances are cached per name, as the Java <c>LogManager</c> did.</item>
/// </list>
/// </remarks>
public class CLogger
{
    private const string LastInfo = "org.compiere.util.CLogger.lastInfo";
    private const string LastWarning = "org.compiere.util.CLogger.lastWarning";
    private const string LastError = "org.compiere.util.CLogger.lastError";
    private const string LastException = "org.compiere.util.CLogger.lastException";

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, CLogger> Loggers =
        new(StringComparer.Ordinal);

    private static CLogger? defaultLogger;

    /// <summary>Creates a logger; use the static factory methods instead.</summary>
    private CLogger(string name) => Name = name;

    /// <summary>The logger name (the Java class name).</summary>
    public string Name { get; }

    /// <summary>Returns the logger for <paramref name="className"/>, creating it on first use.</summary>
    public static CLogger GetCLogger(string? className)
        => Loggers.GetOrAdd(className ?? "", static name => new CLogger(name));

    /// <summary>Returns the logger for <paramref name="clazz"/>, creating it on first use.</summary>
    public static CLogger GetCLogger(Type? clazz)
        => clazz is null ? Get() : GetCLogger(clazz.FullName);

    /// <summary>Returns the default logger, used by serialized objects.</summary>
    public static CLogger Get() => defaultLogger ??= GetCLogger("org.compiere.default");

    /// <summary>Logs at <see cref="LogLevel.Finest"/>.</summary>
    public void Finest(string msg) => Log(LogLevel.Finest, msg);

    /// <summary>Logs at <see cref="LogLevel.Finer"/>.</summary>
    public void Finer(string msg) => Log(LogLevel.Finer, msg);

    /// <summary>Logs at <see cref="LogLevel.Fine"/>.</summary>
    public void Fine(string msg) => Log(LogLevel.Fine, msg);

    /// <summary>Logs at <see cref="LogLevel.Config"/>.</summary>
    public void Config(string msg) => Log(LogLevel.Config, msg);

    /// <summary>Logs at <see cref="LogLevel.Info"/>.</summary>
    public void Info(string msg) => Log(LogLevel.Info, msg);

    /// <summary>Logs at <see cref="LogLevel.Warning"/>.</summary>
    public void Warning(string msg) => Log(LogLevel.Warning, msg);

    /// <summary>Logs at <see cref="LogLevel.Severe"/>.</summary>
    public void Severe(string msg) => Log(LogLevel.Severe, msg);

    /// <summary>Logs <paramref name="msg"/> at <paramref name="level"/>.</summary>
    public void Log(LogLevel level, string msg) => Log(level, msg, null);

    /// <summary>Logs <paramref name="msg"/> and <paramref name="exception"/> at <paramref name="level"/>.</summary>
    public void Log(LogLevel level, string msg, Exception? exception)
    {
        if (!CLogMgt.IsEnabled(level))
        {
            return;
        }

        var sink = CLogMgt.Sink;
        if (sink is not null)
        {
            //	Java: Logger.log(LogRecord) — the record carries the logger name (the owning class) and the thrown exception, so the
            //	formatter can print "ClassName: message" (CLogFormatter.getClassMethod). Passing only a message lost the class name and
            //	every line came out as a literal "CLogger:".
            sink(new LogRecord(level, msg)
            {
                LoggerName = Name,
                SourceClassName = Name,
                SourceMethodName = null,
                Thrown = exception,
                Millis = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                ThreadId = Environment.CurrentManagedThreadId,
            });
            return;
        }

        // Compiere.Util.Trace (ported) shadows System.Diagnostics.Trace, so qualify the diagnostic writer.
        System.Diagnostics.Trace.WriteLine($"{level,-7} [{Name}] {msg}");
        if (exception is not null)
        {
            System.Diagnostics.Trace.WriteLine(exception.ToString());
        }
    }

    /// <summary>Saves an error as <see cref="ValueNamePair"/> and issues it.</summary>
    public bool SaveError(string adMessage, string message) => SaveError(adMessage, message, issueError: true);

    /// <summary>Saves an error from an exception and issues it.</summary>
    public bool SaveError(string adMessage, Exception exception) => SaveError(adMessage, exception, issueError: true);

    /// <summary>Saves an error from an exception.</summary>
    public bool SaveError(string adMessage, Exception exception, bool issueError)
    {
        Env.GetCtx()[LastException] = exception;
        return SaveError(adMessage, exception.Message, issueError);
    }

    /// <summary>Saves an error, optionally issuing it.</summary>
    public bool SaveError(string adMessage, string message, bool issueError)
    {
        Env.GetCtx()[LastError] = new ValueNamePair(adMessage, message);
        if (issueError)
        {
            Severe(adMessage + " - " + message);
        }

        return true;
    }

    /// <summary>Removes and returns the saved error.</summary>
    public static ValueNamePair? RetrieveError() => Remove(LastError);

    /// <summary>Removes and returns the saved error name, or <paramref name="defaultMsg"/>.</summary>
    public static string RetrieveErrorString(string defaultMsg)
        => RetrieveError()?.Name ?? defaultMsg;

    /// <summary>Removes and returns the saved exception.</summary>
    public static Exception? RetrieveException()
    {
        if (Env.GetCtx().TryGetValue(LastException, out var value))
        {
            Env.GetCtx().Remove(LastException);
            return value as Exception;
        }

        return null;
    }

    /// <summary>Saves a warning and issues it.</summary>
    public bool SaveWarning(string adMessage, string message)
    {
        Env.GetCtx()[LastWarning] = new ValueNamePair(adMessage, message);
        Warning(adMessage + " - " + message);
        return true;
    }

    /// <summary>Removes and returns the saved warning.</summary>
    public static ValueNamePair? RetrieveWarning() => Remove(LastWarning);

    /// <summary>Saves an info message.</summary>
    public bool SaveInfo(string adMessage, string message)
    {
        Env.GetCtx()[LastInfo] = new ValueNamePair(adMessage, message);
        return true;
    }

    /// <summary>Removes and returns the saved info message.</summary>
    public static ValueNamePair? RetrieveInfo() => Remove(LastInfo);

    /// <summary>Clears all saved messages.</summary>
    public static void ResetLast()
    {
        Env.GetCtx().Remove(LastError);
        Env.GetCtx().Remove(LastException);
        Env.GetCtx().Remove(LastWarning);
        Env.GetCtx().Remove(LastInfo);
    }

    /// <summary>Returns the root cause of <paramref name="exception"/>.</summary>
    public static Exception GetRootCause(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        var cause = exception;
        while (cause.InnerException is not null)
        {
            cause = cause.InnerException;
        }

        return cause;
    }

    /// <inheritdoc />
    public override string ToString()
        => string.Create(CultureInfo.InvariantCulture, $"CLogger[{Name},Level={CLogMgt.GetLevel()}]");

    private static ValueNamePair? Remove(string key)
    {
        if (Env.GetCtx().TryGetValue(key, out var value))
        {
            Env.GetCtx().Remove(key);
            return value as ValueNamePair;
        }

        return null;
    }
}
