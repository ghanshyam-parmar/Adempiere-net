namespace Compiere.Util;

/// <summary>
/// Log4J utilities. Not intended to be called directly.
/// Port of <c>org.compiere.util.CLogMgtLog4J</c> (68 Java lines).
/// </summary>
/// <remarks>
/// <para>
/// Log4J is absent from this port (there is no <c>org.apache.log4j</c> and no C# log4j equivalent), so the portable part
/// is expressed over the port's single logging level, <see cref="CLogMgt"/> (the level-only part of the Java
/// <c>CLogMgt</c>). The same gap style as the <c>CLogFile</c>/<c>CLogConsole</c> handler stand-ins applies.
/// </para>
/// <list type="bullet">
/// <item><c>org.apache.log4j.Level.WARN</c> → <see cref="LogLevel.Warning"/>; <c>Level.OFF</c> →
/// <see cref="LogLevel.Off"/>.</item>
/// <item><c>LogManager.getRootLogger().setLevel(level)</c> → <see cref="CLogMgt.SetLevel"/>; the root logger's
/// <c>getLevel()</c> → <see cref="CLogMgt.GetLevel"/>.</item>
/// <item><c>LogManager.resetConfiguration()</c> has no counterpart: the port has no handler configuration to reset (see
/// the handler stand-ins documented by <c>CLogFile</c>/<c>CLogConsole</c>), so only the level is re-applied.</item>
/// <item>Java's <c>protected static initialize(boolean)</c> is called by <c>CLogMgt.initialize</c>; the ported
/// <see cref="CLogMgt"/> is a level-only partial port without that method, so the member is kept as the documented
/// contract with no caller yet (Java also documents the class as "not intended to be called directly").</item>
/// </list>
/// </remarks>
public class CLogMgtLog4J
{
    /// <summary>
    /// Initialize Logging.
    /// </summary>
    /// <param name="isClient">client.</param>
    protected static void Initialize(bool isClient)
    {
        if (isClient)
        {
            //	GAP: LogManager.resetConfiguration() — the port has no handler configuration to reset.
            CLogMgt.SetLevel(s_currentLevelLog4J);
        }
    }	//	initialize

    /// <summary>Current Log4J level (Java <c>Level.WARN</c>).</summary>
    private static LogLevel s_currentLevelLog4J = LogLevel.Warning;

    /// <summary>
    /// Enable/Disable Log4J logging.
    /// </summary>
    /// <param name="enableLogging">false assumed.</param>
    public static void Enable(bool enableLogging)
    {
        if (enableLogging)
        {
            CLogMgt.SetLevel(s_currentLevelLog4J);
        }
        else
        {
            var level = CLogMgt.GetLevel();
            CLogMgt.SetLevel(LogLevel.Off);
            s_currentLevelLog4J = level;
        }
    }	//	enableLog4J
}	//	CLogMgtLog4J
