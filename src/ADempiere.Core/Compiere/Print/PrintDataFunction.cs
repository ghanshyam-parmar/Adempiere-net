using Compiere.Util;

namespace Compiere.Print;

/// <summary>
/// Accumulates values for print-data functions (sum, mean, count, min, max, variance, deviation).
/// Port of <c>org.compiere.print.PrintDataFunction</c>.
/// </summary>
public class PrintDataFunction
{
    /// <summary>Sum.</summary>
    public const char F_SUM = 'S';
    /// <summary>Mean (average).</summary>
    public const char F_MEAN = 'A';
    /// <summary>Count.</summary>
    public const char F_COUNT = 'C';
    /// <summary>Minimum.</summary>
    public const char F_MIN = 'm';
    /// <summary>Maximum.</summary>
    public const char F_MAX = 'M';
    /// <summary>Variance (sigma squared).</summary>
    public const char F_VARIANCE = 'V';
    /// <summary>Standard deviation (sigma).</summary>
    public const char F_DEVIATION = 'D';

    private static readonly char[] FUNCTIONS =
        [F_SUM, F_MEAN, F_COUNT, F_MIN, F_MAX, F_VARIANCE, F_DEVIATION];

    private static readonly string[] FUNCTION_SYMBOLS =
        [" \u03A3", " \u03BC", " \u2116", " \u2193", " \u2191", " \u03C3\u00B2", " \u03C3"];

    private static readonly string[] FUNCTION_NAMES =
        ["Sum", "Mean", "Count", "Min", "Max", "Variance", "Deviation"];

    private decimal m_sum;
    private int m_count;
    private int m_totalCount;
    private decimal? m_min;
    private decimal? m_max;
    private decimal m_sumSquare;

    /// <summary>Adds a value to the aggregates.</summary>
    public void AddValue(decimal? bd)
    {
        if (bd is not null)
        {
            // Sum.
            m_sum += bd.Value;
            // Count.
            m_count++;
            // Min.
            m_min ??= bd.Value;
            m_min = Math.Min(m_min.Value, bd.Value);
            // Max.
            m_max ??= bd.Value;
            m_max = Math.Max(m_max.Value, bd.Value);
            // Sum of squares.
            m_sumSquare += bd.Value * bd.Value;
        }

        m_totalCount++;
    }

    /// <summary>Returns the value of the requested function.</summary>
    public decimal? GetValue(char function)
    {
        // Sum.
        if (function == F_SUM)
        {
            return m_sum;
        }

        // Min/Max.
        if (function == F_MIN)
        {
            return m_min;
        }

        if (function == F_MAX)
        {
            return m_max;
        }

        // Count.
        decimal count = m_count;
        if (function == F_COUNT)
        {
            return count;
        }

        // All other functions require count > 0.
        if (m_count == 0)
        {
            return 0m;
        }

        // Mean = sum/count - rounded to 4 digits.
        if (function == F_MEAN)
        {
            var mean = Math.Round(m_sum / count, 4, MidpointRounding.AwayFromZero);
            return mean;
        }

        // Variance = sum of squares - (square of sum / count).
        var ss = Math.Round(m_sum * m_sum / count, 4, MidpointRounding.AwayFromZero);
        var variance = m_sumSquare - ss;
        if (function == F_VARIANCE)
        {
            return Math.Round(variance, 4, MidpointRounding.AwayFromZero);
        }

        // Standard deviation.
        var deviation = (decimal)Math.Sqrt((double)variance);
        return Math.Round(deviation, 4, MidpointRounding.AwayFromZero);
    }

    /// <summary>Resets all aggregates.</summary>
    public void Reset()
    {
        m_count = 0;
        m_totalCount = 0;
        m_sum = 0m;
        m_sumSquare = 0m;
        m_min = null;
        m_max = null;
    }

    /// <inheritdoc />
    public override string ToString()
        => "[" + "Count=" + m_count + "," + m_totalCount
           + ",Sum=" + m_sum
           + ",SumSquare=" + m_sumSquare
           + ",Min=" + m_min
           + ",Max=" + m_max
           + "]";

    /// <summary>The display symbol of a function.</summary>
    public static string GetFunctionSymbol(char function)
    {
        for (var i = 0; i < FUNCTIONS.Length; i++)
        {
            if (FUNCTIONS[i] == function)
            {
                return FUNCTION_SYMBOLS[i];
            }
        }

        return "UnknownFunction=" + function;
    }

    /// <summary>The name of a function.</summary>
    public static string GetFunctionName(char function)
    {
        for (var i = 0; i < FUNCTIONS.Length; i++)
        {
            if (FUNCTIONS[i] == function)
            {
                return FUNCTION_NAMES[i];
            }
        }

        return "UnknownFunction=" + function;
    }

    /// <summary>The display type to use for a function's result.</summary>
    public static int GetFunctionDisplayType(char function, int displayType)
    {
        if (function is F_SUM or F_MIN or F_MAX)
        {
            return displayType;
        }

        if (function == F_COUNT)
        {
            return DisplayType.Integer;
        }

        // Mean, variance, standard deviation.
        return DisplayType.Number;
    }
}
