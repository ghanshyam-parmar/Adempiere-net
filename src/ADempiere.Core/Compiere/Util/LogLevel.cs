namespace Compiere.Util;

/// <summary>
/// Log levels, mirroring the numeric values of <c>java.util.logging.Level</c>.
/// Port of the subset of <c>java.util.logging.Level</c> used by ADempiere.
/// </summary>
public enum LogLevel
{
    /// <summary>Highest priority, enables everything.</summary>
    All = 0,

    /// <summary>Very detailed tracing.</summary>
    Finest = 300,

    /// <summary>Detailed tracing.</summary>
    Finer = 400,

    /// <summary>Debug information.</summary>
    Fine = 500,

    /// <summary>Static configuration messages.</summary>
    Config = 700,

    /// <summary>Informational messages.</summary>
    Info = 800,

    /// <summary>Warning messages.</summary>
    Warning = 900,

    /// <summary>Error messages.</summary>
    Severe = 1000,

    /// <summary>Turns logging off.</summary>
    Off = 1100,
}
