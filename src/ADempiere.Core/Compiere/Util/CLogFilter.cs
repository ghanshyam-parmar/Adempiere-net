using Compiere.Util;

namespace Compiere.Util;

/// <summary>
/// Log filter that hides framework noise (sun./java.awt./javax.) while keeping warnings and severe messages.
/// Port of <c>org.compiere.util.CLogFilter</c>.
/// </summary>
/// <remarks>
/// Documented substitution: Java implements <c>java.util.logging.Filter</c>; the port exposes the same predicate as
/// <see cref="IsLoggable(LogLevel, string?, string?)"/> so the C# logger can consult it.
/// </remarks>
public class CLogFilter
{
    private static CLogFilter? s_filter;

    /// <summary>The shared filter instance.</summary>
    public static CLogFilter Get()
    {
        return s_filter ??= new CLogFilter();
    }

    /// <summary>Creates the filter.</summary>
    public CLogFilter()
    {
    }

    /// <summary>Whether a log record is loggable.</summary>
    public bool IsLoggable(LogLevel level, string? loggerName, string? sourceClassName)
    {
        if (level == LogLevel.Severe || level == LogLevel.Warning)
        {
            return true;
        }

        //
        if (loggerName is not null)
        {
            if (loggerName.StartsWith("sun.", StringComparison.Ordinal)
                || loggerName.StartsWith("java.awt.", StringComparison.Ordinal)
                || loggerName.StartsWith("javax.", StringComparison.Ordinal))
            {
                return false;
            }
        }

        if (sourceClassName is not null)
        {
            if (sourceClassName.StartsWith("sun.", StringComparison.Ordinal)
                || sourceClassName.StartsWith("java.awt.", StringComparison.Ordinal)
                || sourceClassName.StartsWith("javax.", StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }
}
