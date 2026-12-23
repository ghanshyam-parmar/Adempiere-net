namespace Compiere.Util;

/// <summary>
/// Logging configuration.
/// Partial port of <c>org.compiere.util.CLogMgt</c>: only the level handling and the output sink are ported,
/// because the remaining members of the Java class manage log handlers, file rotation and the database trace
/// (<c>CConnection</c>/<c>MClient</c> dependent) and therefore belong to a later slice.
/// </summary>
/// <remarks>
/// Java configures <c>java.util.logging</c> handlers. Here <see cref="Sink"/> is the single output hook: when it is
/// <see langword="null"/> messages go to <see cref="System.Diagnostics.Trace"/>.
/// </remarks>
public static class CLogMgt
{
    private static volatile LogLevel level = LogLevel.Info;

    /// <summary>Receives every enabled log record; <see langword="null"/> sends them to <c>Trace</c>.</summary>
    public static Action<LogRecord>? Sink { get; set; }

    /// <summary>Returns the configured log level.</summary>
    public static LogLevel GetLevel() => level;

    /// <summary>Sets the log level.</summary>
    public static void SetLevel(LogLevel newLevel) => level = newLevel;

    /// <summary>Returns whether records at <paramref name="candidate"/> are written.</summary>
    public static bool IsEnabled(LogLevel candidate)
    {
        var current = level;
        return current != LogLevel.Off
            && candidate != LogLevel.Off
            && candidate >= current;
    }

    /// <summary>Returns whether everything up to <see cref="LogLevel.Finest"/> is written.</summary>
    public static bool IsLevelFinest() => level <= LogLevel.Finest;
}
