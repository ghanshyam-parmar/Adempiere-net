using System.Text;

namespace Compiere.Util;

/// <summary>
/// Indonesian amount-in-words converter.
/// Port of <c>org.compiere.util.AmtInWords_IN</c>.
/// </summary>
public class AmtInWords_IN : AmtInWords
{
    private static readonly string[] basenumbers =
    [
        "Nol", "Satu", "Dua", "Tiga", "Empat", "Lima", "Enam", "Tujuh", "Delapan", "Sembilan", "Sepuluh", "Sebelas"
    ];

    private const long POWER_THREE = 1000L;
    private const long POWER_SIX = 1000000L;
    private const long POWER_NINE = 1000000000L;
    private const long POWER_TWELVE = 1000000000000L;
    private const long POWER_FIFTEEN = 1000000000000000L;

    /// <summary>Converts a number to Indonesian words.</summary>
    public static string SayNumber(double number)
    {
        var result = new StringBuilder();
        SayNumber(result, number);
        return result.ToString();
    }

    /// <summary>Appends the number in words.</summary>
    public static string SayNumber(StringBuilder appendTo, double number)
    {
        if (number == double.MinValue)
        {
            throw new ArgumentException("Out of range");
        }

        if (number < 0)
        {
            appendTo.Append("Minus ");
        }

        var abs = Math.Abs(number);
        if (abs < POWER_THREE)
        {
            SaySimpleNumber(appendTo, (int)abs);
        }
        else if (abs < 2000)
        {
            var thousand = (int)(abs % POWER_THREE);
            appendTo.Append("Seribu ");
            SaySimpleNumber(appendTo, thousand);
        }
        else if (abs < POWER_SIX)
        {
            var thousand = (int)(abs % POWER_SIX / POWER_THREE);
            SaySimpleNumber(appendTo, thousand);
            appendTo.Append(" Ribu");
            var remainder = abs - thousand * POWER_THREE;
            if (remainder > 0)
            {
                appendTo.Append(' ');
                SayNumber(appendTo, remainder);
            }
        }
        else if (abs < POWER_NINE)
        {
            var million = (int)(abs % POWER_NINE / POWER_SIX);
            SaySimpleNumber(appendTo, million);
            appendTo.Append(" Juta");
            var remainder = abs - million * POWER_SIX;
            if (remainder > 0)
            {
                appendTo.Append(' ');
                SayNumber(appendTo, remainder);
            }
        }
        else if (abs < POWER_TWELVE)
        {
            var billion = (int)(abs % POWER_TWELVE / POWER_NINE);
            SaySimpleNumber(appendTo, billion);
            appendTo.Append(" Milyar");
            var remainder = abs - billion * POWER_NINE;
            if (remainder > 0)
            {
                appendTo.Append(' ');
                SayNumber(appendTo, remainder);
            }
        }
        else if (abs < POWER_FIFTEEN)
        {
            var trillion = (int)(abs % POWER_FIFTEEN / POWER_TWELVE);
            SaySimpleNumber(appendTo, trillion);
            appendTo.Append(" Trilyun");
            var remainder = abs - trillion * POWER_TWELVE;
            if (remainder > 0)
            {
                appendTo.Append(' ');
                SayNumber(appendTo, remainder);
            }
        }
        else
        {
            appendTo.Append("Lebih Dari Seribu Triliun");
        }

        return appendTo.ToString();
    }

    /// <summary>Converts a number below one thousand.</summary>
    internal static void SaySimpleNumber(StringBuilder appendTo, int number)
    {
        if (number < 12)
        {
            appendTo.Append(basenumbers[number]);
        }
        else if (number < 20)
        {
            var belasan = number % 10;
            appendTo.Append(basenumbers[belasan]);
            appendTo.Append(" Belas");
        }
        else if (number < 100)
        {
            var puluhan = number / 10;
            appendTo.Append(basenumbers[puluhan]);
            appendTo.Append(" Puluh");
            var remainder = number - puluhan * 10;
            if (remainder > 0)
            {
                appendTo.Append(' ');
                SaySimpleNumber(appendTo, remainder);
            }
        }
        else if (number < 200)
        {
            appendTo.Append("Seratus");
            var remainder = number - 100;
            if (remainder > 0)
            {
                appendTo.Append(' ');
                SaySimpleNumber(appendTo, remainder);
            }
        }
        else if (number != 0)
        {
            var ratusan = number % 1000 / 100;
            appendTo.Append(basenumbers[ratusan]);
            appendTo.Append(" Ratus");
            var remainder = number - ratusan * 100;
            if (remainder > 0)
            {
                appendTo.Append(' ');
                SaySimpleNumber(appendTo, remainder);
            }
        }
    }

    /// <inheritdoc />
    public string GetAmtInWords(string amount)
    {
        if (amount is null)
        {
            return amount!;
        }

        var result = new StringBuilder();
        var pos = amount.LastIndexOf('.');
        var oldamt = amount;
        amount = amount.Replace(",", "", StringComparison.Ordinal);
        var cents = pos > 0 ? oldamt[(pos + 1)..] : null;
        var numDouble = double.Parse(amount, System.Globalization.CultureInfo.InvariantCulture);
        SayNumber(result, numDouble);
        if (cents is not null)
        {
            result.Append(" Koma ");
            numDouble = double.Parse(cents, System.Globalization.CultureInfo.InvariantCulture);
            SayNumber(result, numDouble);
        }

        return result.ToString();
    }
}
