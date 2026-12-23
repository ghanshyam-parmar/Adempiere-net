using System.Globalization;
using System.Text;

namespace Compiere.Util;

/// <summary>
/// Italian amount-in-words converter.
/// Port of <c>org.compiere.util.AmtInWords_IT</c>.
/// </summary>
public class AmtInWords_IT : AmtInWords
{
    private static readonly string[] majorNames =
    [
        "", "MILLE", "UNMILIONE", "UNMILIARDO", "UNBILIONE", "UNBILIARDO", "UNTRILIONE"
    ];

    private static readonly string[] majorNamesPlural =
    [
        "", "MILA", "MILIONI", "MILIARDI", "BILIONI", "BILIARDI", "TRILIONI"
    ];

    private static readonly string[] tensNames =
    [
        "", "DIECI", "VENTI", "TRENTA", "QUARANTA", "CINQUANTA", "SESSANTA", "SETTANTA", "OTTANTA", "NOVANTA"
    ];

    private static readonly string[] numNames =
    [
        "", "UNO", "DUE", "TRE", "QUATTRO", "CINQUE", "SEI", "SETTE", "OTTO", "NOVE",
        "DIECI", "UNDICI", "DODICI", "TREDICI", "QUATTORDICI", "QUINDICI", "SEDICI",
        "DICIASSETTE", "DICIOTTO", "DICIANNOVE"
    ];

    /// <summary>Converts a number below one thousand.</summary>
    private static string ConvertLessThanOneThousand(int number)
    {
        int unit;
        int tens;
        string soFar;

        // Below 20.
        if (number % 100 < 20)
        {
            soFar = numNames[number % 100];
            number /= 100;
        }
        else
        {
            unit = number % 10;
            soFar = numNames[unit];
            number /= 10;

            tens = number % 10;
            // Uno and Otto start with a vowel, so the tens lose their final vowel: TRENTAUNO -> TRENTUNO.
            if (unit is 1 or 8)
            {
                soFar = tensNames[tens][..^1] + soFar;
            }
            else
            {
                soFar = tensNames[tens] + soFar;
            }

            number /= 10;
        }

        if (number == 0)
        {
            return soFar;
        }

        // Above 200.
        return number > 1 ? numNames[number] + "CENTO" + soFar : "CENTO" + soFar;
    }

    /// <summary>Converts an integer to Italian words.</summary>
    private static string Convert(long number)
    {
        if (number == 0)
        {
            return "ZERO";
        }

        var prefix = "";
        if (number < 0)
        {
            number = -number;
            prefix = "MENO ";
        }

        var soFar = "";
        var place = 0;
        do
        {
            var n = number % 1000;
            if (n != 0)
            {
                var s = ConvertLessThanOneThousand((int)n);
                if (n == 1 && place > 0)
                {
                    soFar = majorNames[place] + soFar;
                }
                else
                {
                    soFar = s + majorNamesPlural[place] + soFar;
                }
            }

            place++;
            number /= 1000;
        }
        while (number > 0);

        return (prefix + soFar).Trim();
    }

    /// <inheritdoc />
    public string GetAmtInWords(string amount)
    {
        if (amount is null)
        {
            return amount!;
        }

        // Assume the rightmost point or comma is the decimal separator.
        var sb = new StringBuilder();
        var pos = amount.LastIndexOf(',');
        var pos2 = amount.LastIndexOf('.');
        if (pos2 > pos)
        {
            pos = pos2;
        }

        var oldamt = amount;

        // Strip the decimals from the amount.
        if (pos >= 0)
        {
            amount = amount[..pos];
        }

        // Remove points and commas.
        amount = amount.Replace(".", "", StringComparison.Ordinal);
        amount = amount.Replace(",", "", StringComparison.Ordinal);

        var amt = amount.Length > 0 ? long.Parse(amount, CultureInfo.InvariantCulture) : 0;

        sb.Append(Convert(amt));
        if (pos >= 0)
        {
            var cents = oldamt[(pos + 1)..];
            sb.Append('/').Append(cents);
        }

        return sb.ToString();
    }
}
