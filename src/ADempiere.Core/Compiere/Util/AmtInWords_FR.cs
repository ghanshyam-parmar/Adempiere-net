using System.Globalization;
using System.Text;

namespace Compiere.Util;

/// <summary>
/// French amount-in-words converter.
/// Port of <c>org.compiere.util.AmtInWords_FR</c>.
/// </summary>
public class AmtInWords_FR : AmtInWords
{
    private static readonly string[] majorNames =
    [
        "", " mille", " million", " milliard", " trillion", " quadrillion", " quintillion"
    ];

    private static readonly string[] tensNames =
    [
        "", " dix", " vingt", " trente", " quarante", " cinquante", " soixante", " soixante-dix",
        " quatre-vingt", " quatre-vingt-dix"
    ];

    private static readonly string[] numNames =
    [
        "", " un", " deux", " trois", " quatre", " cinq", " six", " sept", " huit", " neuf",
        " dix", " onze", " douze", " treize", " quatorze", " quinze", " seize", " dix-sept",
        " dix-huit", " dix-neuf"
    ];

    /// <summary>Converts a number below one thousand.</summary>
    private static string ConvertLessThanOneThousand(int number)
    {
        string soFar;
        if (number % 100 < 20)
        {
            // 19 and under.
            soFar = numNames[number % 100];
            number /= 100;
        }
        else if (number % 100 is < 80 and > 70)
        {
            // 71 -> 79 (soixante et onze).
            soFar = numNames[(number - 60) % 100];
            number /= 10;
            soFar = tensNames[(number - 1) % 10] + soFar;
            number /= 10;
        }
        else if (number % 100 is < 100 and > 90)
        {
            // 91 -> 99.
            soFar = numNames[(number - 80) % 100];
            number /= 10;
            soFar = tensNames[(number - 1) % 10] + soFar;
            number /= 10;
        }
        else
        {
            // 9 and under.
            soFar = numNames[number % 10];
            number /= 10;
            // 90, 80, … 20.
            soFar = tensNames[number % 10] + soFar;
            number /= 10;
        }

        // Remaining hundreds.
        if (number == 0)
        {
            return soFar;
        }

        // Return "cent xxxx" rather than "un cent xxxx".
        return number == 1 ? " cent" + soFar : numNames[number] + " cent" + soFar;
    }

    /// <summary>Converts an integer to French words.</summary>
    private static string Convert(int number)
    {
        if (number == 0)
        {
            return "zero";
        }

        var prefix = "";
        if (number < 0)
        {
            number = -number;
            prefix = "moins";
        }

        var soFar = "";
        var place = 0;
        var pluralPossible = true;
        var pluralForm = false;
        do
        {
            var n = number % 1000;
            // Per thousand block.
            if (n != 0)
            {
                var s = ConvertLessThanOneThousand(n);
                if (s.Trim() == "un" && place == 1)
                {
                    // No "un" for one thousand.
                    soFar = majorNames[place] + soFar;
                }
                else
                {
                    if (place == 0)
                    {
                        if (s.Trim().EndsWith("cent", StringComparison.Ordinal)
                            && !s.Trim().StartsWith("cent", StringComparison.Ordinal))
                        {
                            // nnn200 … nnn900 take an "s".
                            pluralForm = true;
                        }
                        else
                        {
                            // Never an "s".
                            pluralPossible = false;
                        }
                    }

                    if (place > 0 && pluralPossible)
                    {
                        if (!s.Trim().StartsWith("un", StringComparison.Ordinal))
                        {
                            // With "s".
                            pluralForm = true;
                        }
                        else
                        {
                            // Never an "s".
                            pluralPossible = false;
                        }
                    }

                    soFar = s + majorNames[place] + soFar;
                }
            }

            place++;
            number /= 1000;
        }
        while (number > 0);

        var result = (prefix + soFar).Trim();
        return pluralForm ? result + "s" : result;
    }

    /// <inheritdoc />
    public string GetAmtInWords(string amount)
    {
        if (amount is null)
        {
            return amount!;
        }

        var sb = new StringBuilder();
        var pos = amount.LastIndexOf('.');
        var pos2 = amount.LastIndexOf(',');
        if (pos2 > pos)
        {
            pos = pos2;
        }

        var oldamt = amount;
        amount = amount.Replace(",", "", StringComparison.Ordinal);

        var amtToBeTranslated = amount[..pos];

        // Clean unexpected spaces from the amount.
        var finalAmount = "";
        foreach (var c in amtToBeTranslated)
        {
            if (!char.IsWhiteSpace(c))
            {
                finalAmount += c;
            }
        }

        var pesos = int.Parse(finalAmount, CultureInfo.InvariantCulture);
        sb.Append(Convert(pesos));

        for (var i = 0; i < oldamt.Length; i++)
        {
            if (pos != i)
            {
                continue;
            }

            var cents = oldamt[(i + 1)..];
            sb.Append(' ').Append(cents).Append("/100");
            break;
        }

        return sb.ToString();
    }
}
