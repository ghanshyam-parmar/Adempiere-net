using System.Globalization;
using System.Text.RegularExpressions;

namespace Compiere.Util;

/// <summary>
/// Expression evaluator for ADempiere display logic.
/// Port of <c>org.compiere.util.Evaluator</c>.
/// </summary>
/// <remarks>
/// Format: <c>@variable@operator value</c> joined by <c>&amp;</c> or <c>|</c>, with operators <c>=</c>, <c>!</c>,
/// <c>^</c> (<c>&lt;</c>, <c>&gt;</c>).
/// <para>
/// Two Java behaviours are reproduced deliberately, because ported callers depend on them:
/// </para>
/// <list type="bullet">
/// <item><see cref="IsAllVariablesDefined"/> extracts the variable with
/// <c>substring(first + 1, second - 1)</c>, which drops the last character of the variable name. The port keeps that
/// off-by-one.</item>
/// <item>Numeric comparison requires *both* operands to parse; a failure on either clears both and falls back to
/// ordinal string comparison.</item>
/// </list>
/// </remarks>
public static class Evaluator
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(Evaluator));

    private static readonly Regex NumericContext = new(@"^@\d+$", RegexOptions.Compiled);

    /// <summary>Returns whether all variables referenced by <paramref name="logic"/> resolve to a value.</summary>
    public static bool IsAllVariablesDefined(Evaluatee source, string? logic)
    {
        ArgumentNullException.ThrowIfNull(source);

        if (string.IsNullOrEmpty(logic))
        {
            return true;
        }

        var pos = 0;
        while (pos < logic!.Length)
        {
            var first = logic.IndexOf('@', pos);
            if (first == -1)
            {
                return true;
            }

            var second = logic.IndexOf('@', first + 1);
            if (second == -1)
            {
                Log.Severe("No second @ in Logic: " + logic);
                return false;
            }

            // Java: substring(first + 1, second - 1) — drops the variable's last character.
            var variable = logic.Substring(first + 1, second - 1 - (first + 1));
            var eval = source.Get_ValueAsString(variable);
            Log.Finest(variable + "=" + eval);

            if (string.IsNullOrEmpty(eval))
            {
                return false;
            }

            pos = second + 1;
        }

        return true;
    }

    /// <summary>Evaluates <paramref name="logic"/> against <paramref name="source"/>.</summary>
    public static bool EvaluateLogic(Evaluatee source, string? logic)
    {
        ArgumentNullException.ThrowIfNull(source);

        var str = logic?.Trim() ?? "";
        var st = new JavaStringTokenizer(str, "&|", true);
        var it = st.CountTokens();

        // Only an odd number of tokens (expression [logic expression]) is valid.
        if (((it / 2) - ((it + 1) / 2)) == 0)
        {
            Log.Severe("Logic does not comply with format '<expression> [<logic> <expression>]' => " + logic);
            return false;
        }

        var exprStrand = st.NextToken().Trim();
        if (NumericContext.IsMatch(exprStrand))
        {
            exprStrand += st.NextToken();
            exprStrand += st.NextToken();
        }

        var retValue = EvaluateLogicTuple(source, exprStrand);

        while (st.HasMoreTokens())
        {
            var logOp = st.NextToken().Trim();

            exprStrand = st.NextToken().Trim();
            if (NumericContext.IsMatch(exprStrand))
            {
                exprStrand += st.NextToken();
                exprStrand += st.NextToken();
            }

            var temp = EvaluateLogicTuple(source, exprStrand);

            if (logOp == "&")
            {
                retValue &= temp;
            }
            else if (logOp == "|")
            {
                retValue |= temp;
            }
            else
            {
                Log.Log(LogLevel.Severe, "Logic operant '|' or '&' expected => " + logic);
                return false;
            }
        }

        return retValue;
    }

    /// <summary>Evaluates a single <c>@context@=value</c> tuple.</summary>
    private static bool EvaluateLogicTuple(Evaluatee source, string lg)
    {
        var st = new JavaStringTokenizer(lg.Trim(), "!=^><", true);
        if (st.CountTokens() != 3)
        {
            Log.Log(LogLevel.Info,
                "Logic tuple does not comply with format '@context@=value' where operand could be one of '=!^><' => " + lg);
            return false;
        }

        // First part.
        var first = st.NextToken().Trim();
        var firstEval = first.Trim();
        if (first.Contains('@', StringComparison.Ordinal))
        {
            first = first.Replace("@", " ", StringComparison.Ordinal).Trim();
            firstEval = source.Get_ValueAsString(first) ?? "";
        }

        firstEval = firstEval.Replace('\'', ' ').Replace('"', ' ').Trim();

        // Comparator.
        var operand = st.NextToken();

        // Second part.
        var second = st.NextToken();
        var secondEval = second.Trim();
        if (second.Contains('@', StringComparison.Ordinal))
        {
            second = second.Replace("@", " ", StringComparison.Ordinal).Trim();
            secondEval = source.Get_ValueAsString(second) ?? "";
        }

        secondEval = secondEval.Replace('\'', ' ').Replace('"', ' ').Trim();

        // Handling of ID compare (null => 0).
        if (first.Contains("_ID", StringComparison.Ordinal) && firstEval.Length == 0)
        {
            firstEval = "0";
        }

        if (second.Contains("_ID", StringComparison.Ordinal) && secondEval.Length == 0)
        {
            secondEval = "0";
        }

        var result = EvaluateLogicTuple(firstEval, operand, secondEval);

        if (CLogMgt.IsLevelFinest())
        {
            Log.Finest($"{lg} => \"{firstEval}\" {operand} \"{secondEval}\" => {result}");
        }

        return result;
    }

    /// <summary>Comparing two values with <paramref name="operand"/>.</summary>
    private static bool EvaluateLogicTuple(string? value1, string? operand, string? value2)
    {
        if (value1 is null || operand is null || value2 is null)
        {
            return false;
        }

        decimal? value1Bd = null;
        decimal? value2Bd = null;
        try
        {
            if (!value1.StartsWith('\''))
            {
                value1Bd = decimal.Parse(value1, NumberStyles.Float, CultureInfo.InvariantCulture);
            }

            if (!value2.StartsWith('\''))
            {
                value2Bd = decimal.Parse(value2, NumberStyles.Float, CultureInfo.InvariantCulture);
            }
        }
        catch (Exception)
        {
            // Java clears both operands when either parse fails.
            value1Bd = null;
            value2Bd = null;
        }

        switch (operand)
        {
            case "=" when value1Bd is not null && value2Bd is not null:
                return value1Bd.Value.CompareTo(value2Bd.Value) == 0;
            case "=":
                return string.CompareOrdinal(value1, value2) == 0;

            case "<" when value1Bd is not null && value2Bd is not null:
                return value1Bd.Value.CompareTo(value2Bd.Value) < 0;
            case "<":
                return string.CompareOrdinal(value1, value2) < 0;

            case ">" when value1Bd is not null && value2Bd is not null:
                return value1Bd.Value.CompareTo(value2Bd.Value) > 0;
            case ">":
                return string.CompareOrdinal(value1, value2) > 0;

            // Interpreted as "not".
            default:
                return value1Bd is not null && value2Bd is not null
                    ? value1Bd.Value.CompareTo(value2Bd.Value) != 0
                    : string.CompareOrdinal(value1, value2) != 0;
        }
    }

    /// <summary>Adds every <c>@variable@</c> found in <paramref name="parseString"/> to <paramref name="list"/>.</summary>
    public static void ParseDepends(List<string> list, string? parseString)
    {
        ArgumentNullException.ThrowIfNull(list);

        if (string.IsNullOrEmpty(parseString))
        {
            return;
        }

        // FR [ 305 ].
        var s = Regex.Replace(parseString!, "^@SQL=", "", RegexOptions.None, TimeSpan.FromSeconds(1));

        // While we have variables.
        while (s.Contains('@', StringComparison.Ordinal))
        {
            var pos = s.IndexOf('@', StringComparison.Ordinal);
            s = s[(pos + 1)..];
            pos = s.IndexOf('@', StringComparison.Ordinal);
            if (pos == -1)
            {
                continue; // Wrong number of @@.
            }

            var variable = s[..pos];
            s = s[(pos + 1)..];
            list.Add(variable);
        }
    }
}
