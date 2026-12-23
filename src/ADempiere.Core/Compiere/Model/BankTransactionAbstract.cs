using System.Globalization;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Base class for bank-statement transaction parsers.
/// Port of <c>org.adam.bankstatement.BankTransactionAbstract</c>.
/// </summary>
/// <remarks>
/// Java's <c>DecimalFormat</c>/<c>DecimalFormatSymbols</c> are replaced with <see cref="CultureInfo"/> number parsing
/// that honours the grouping/decimal separator pair, and <c>SimpleDateFormat</c> with an exact-format date parse.
/// </remarks>
public abstract class BankTransactionAbstract : TrxDataInterface
{
    private readonly Dictionary<string, object?> values = [];

    /// <summary>Whether the line ends the transaction.</summary>
    public abstract bool IsEndTransactionLine(string? line);

    /// <summary>Stores a parsed value.</summary>
    protected void AddValue(string key, object? value) => values[key] = value;

    /// <summary>Reads a parsed value.</summary>
    protected object? GetValue(string key) => values.TryGetValue(key, out var value) ? value : null;

    /// <summary>Reads a parsed value as a decimal (zero when absent or non-numeric).</summary>
    protected decimal GetNumber(string key)
    {
        var value = GetValue(key);
        return value switch
        {
            decimal d => d,
            double dbl => (decimal)dbl,
            float f => (decimal)f,
            int i => i,
            long l => l,
            _ => 0m
        };
    }

    /// <summary>Substring that returns <see langword="null"/> for empty/invalid ranges (Java's helper).</summary>
    protected string? SubString(string? value, int fromPosition, int toPosition)
    {
        if (Compiere.Util.Util.IsEmpty(value))
        {
            return null;
        }

        if (fromPosition < 0)
        {
            return null;
        }

        if (fromPosition >= toPosition)
        {
            return null;
        }

        if (value!.Length >= toPosition)
        {
            return value.Substring(fromPosition, toPosition - fromPosition);
        }

        return value;
    }

    /// <summary>Parses a number with the given grouping separator and pattern.</summary>
    protected decimal GetNumber(char separator, string? pattern, string? value)
    {
        var decimalSeparator = separator == '.' ? ',' : '.';
        var normalized = (value ?? "").Replace(separator.ToString(), "");
        if (separator != decimalSeparator)
        {
            normalized = normalized.Replace(decimalSeparator, '.');
        }

        return decimal.TryParse(normalized, NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed) ? parsed : 0m;
    }

    /// <summary>Parses a date with the given pattern.</summary>
    protected DateTime? GetDate(string? pattern, string? value)
        => DateTime.TryParseExact(value, pattern, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed)
            ? parsed
            : null;

    /// <summary>Reads a stored date.</summary>
    protected DateTime? GetDate(string key) => GetValue(key) as DateTime?;

    /// <summary>Reads a stored string.</summary>
    protected string? GetString(string key) => GetValue(key)?.ToString();

    /// <summary>Parses a line into the value map.</summary>
    public virtual void ParseLine(string? line)
    {
        line = ProcessValue(line);
        if (Compiere.Util.Util.IsEmpty(line))
        {
            return;
        }
    }

    /// <summary>Processes a raw line into parsed values.</summary>
    protected abstract string? ProcessValue(string? value);

    /// <summary>Whether all required data was collected.</summary>
    public abstract bool IsCompleteData();

    /// <inheritdoc />
    public override string ToString()
    {
        var buffer = new System.Text.StringBuilder();
        foreach (var (key, value) in values)
        {
            buffer.Append("Key=").Append(key).Append(", Value=").Append(value).Append(Env.NL);
        }

        return buffer.ToString();
    }

    /// <summary>The transaction date.</summary>
    public abstract DateTime? GetTrxDate();

    /// <summary>The value date.</summary>
    public abstract DateTime? GetValueDate();

    /// <summary>The statement date.</summary>
    public abstract DateTime? GetStatementDate();

    /// <summary>The amount.</summary>
    public abstract decimal? GetAmount();

    /// <summary>The payee account number.</summary>
    public abstract string? GetPayeeAccountNo();

    /// <summary>The payee name.</summary>
    public abstract string? GetPayeeName();

    /// <summary>The payee description.</summary>
    public abstract string? GetPayeeDescription();

    /// <summary>The memo.</summary>
    public abstract string? GetMemo();

    /// <summary>The transaction type.</summary>
    public abstract string? GetTrxType();

    /// <summary>The transaction code.</summary>
    public abstract string? GetTrxCode();

    /// <summary>The check number.</summary>
    public abstract string? GetCheckNo();

    /// <summary>The reference number.</summary>
    public abstract string? GetReferenceNo();

    /// <summary>The currency.</summary>
    public abstract string? GetCurrency();
}
