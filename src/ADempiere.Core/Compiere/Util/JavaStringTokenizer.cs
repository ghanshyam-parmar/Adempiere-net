namespace Compiere.Util;

/// <summary>
/// Stand-in for <c>java.util.StringTokenizer</c>.
/// </summary>
/// <remarks>
/// ADempiere's <see cref="Evaluator"/> relies on the exact tokenizer semantics — delimiter-returning mode, skipping
/// runs of delimiters, and an empty final token that the caller must handle. This port reproduces those semantics
/// rather than using <c>string.Split</c>, which differs in all three respects.
/// </remarks>
public sealed class JavaStringTokenizer
{
    private readonly string str;
    private readonly string delimiters;
    private readonly bool returnDelims;
    private readonly int maxPosition;

    private int currentPosition;
    private int newPosition;

    /// <summary>Creates a tokenizer.</summary>
    public JavaStringTokenizer(string str, string delimiters, bool returnDelims = false)
    {
        this.str = str ?? throw new ArgumentNullException(nameof(str));
        this.delimiters = delimiters ?? throw new ArgumentNullException(nameof(delimiters));
        this.returnDelims = returnDelims;
        maxPosition = str.Length;
    }

    /// <summary>Returns whether another token is available.</summary>
    public bool HasMoreTokens()
    {
        newPosition = currentPosition;
        if (returnDelims)
        {
            return newPosition < maxPosition;
        }

        while (newPosition < maxPosition && IsDelimiter(str[newPosition]))
        {
            newPosition++;
        }

        return newPosition < maxPosition;
    }

    /// <summary>Returns the next token.</summary>
    public string NextToken()
    {
        if (!HasMoreTokens())
        {
            throw new InvalidOperationException("No more tokens available.");
        }

        currentPosition = newPosition;

        if (returnDelims && IsDelimiter(str[currentPosition]))
        {
            return str[currentPosition++].ToString();
        }

        while (newPosition < maxPosition && !IsDelimiter(str[newPosition]))
        {
            newPosition++;
        }

        var result = str[currentPosition..newPosition];
        currentPosition = newPosition;
        return result;
    }

    /// <summary>Returns the number of remaining tokens.</summary>
    public int CountTokens()
    {
        var count = 0;
        var currPos = currentPosition;

        while (currPos < maxPosition)
        {
            if (!returnDelims)
            {
                while (currPos < maxPosition && IsDelimiter(str[currPos]))
                {
                    currPos++;
                }
            }

            if (currPos >= maxPosition)
            {
                break;
            }

            count++;

            if (returnDelims && IsDelimiter(str[currPos]))
            {
                currPos++;
                continue;
            }

            while (currPos < maxPosition && !IsDelimiter(str[currPos]))
            {
                currPos++;
            }
        }

        return count;
    }

    private bool IsDelimiter(char c) => delimiters.Contains(c);
}
