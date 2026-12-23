using System.Text;

namespace Compiere.Util;

/// <summary>
/// Catalan amount-in-words converter.
/// Port of <c>org.compiere.util.AmtInWords_CA</c>.
/// </summary>
public class AmtInWords_CA : AmtInWords
{
    private static readonly string[] majorNames =
    [
        "", " MIL", " MILIÓ", " BILIÓ", " TRILIÓ", " QUATRILIÓ", " QUINTILIÓ"
    ];

    private static readonly string[] tensNames =
    [
        "", " DEU", " VINT", " TRENTA", " QUARANTA", " CINQUANTA", " SEIXANTA", " SETANTA", " VUITANTA", " NORANTA"
    ];

    private static readonly string[] numNames =
    [
        "", " UN", " DOS", " TRES", " QUATRE", " CINC", " SIS", " SET", " VUIT", " NOU",
        " DEU", " ONZE", " DOTZE", " TRETZE", " CATORZE", " QUINZE", " SETZE", " DISSET", " DIVUIT", " DINOU"
    ];

    /// <summary>Converts a number below one thousand.</summary>
    private static string ConvertLessThanOneThousand(int number)
    {
        string soFar;
        // Is it within the first nineteen?
        if (number % 100 < 20)
        {
            soFar = numNames[number % 100];
            number /= 100;
        }
        else
        {
            soFar = numNames[number % 10];
            number /= 10;
            var s = number.ToString(System.Globalization.CultureInfo.InvariantCulture);
            if (s.EndsWith("2", StringComparison.Ordinal) && soFar != "")
            {
                soFar = " VINT-I-" + soFar.Trim();
            }
            else if (soFar == "")
            {
                soFar = tensNames[number % 10] + soFar;
            }
            else
            {
                soFar = tensNames[number % 10] + "-" + soFar;
            }

            number /= 10;
        }

        if (number == 0)
        {
            // Java comment: "Begin e-Evolution ogi-cd"
            return tensNames[number % 10] + soFar;
        }

        // Unreachable in Java as well (kept verbatim).
        return numNames[number] + " CENT" + soFar;
    }

    /// <summary>Converts an integer to Catalan words.</summary>
    private static string Convert(int number)
    {
        if (number == 0)
        {
            return "ZERO";
        }

        var prefix = "";
        if (number < 0)
        {
            number = -number;
            prefix = "MENYS";
        }

        var soFar = "";
        var place = 0;
        do
        {
            var n = number % 1000;
            if (n != 0)
            {
                var s = ConvertLessThanOneThousand(n);
                s = s switch
                {
                    _ when s.StartsWith("DOS CENTS", StringComparison.Ordinal) => s.Replace("DOS CENTS", "DOS-CENTS", StringComparison.Ordinal),
                    _ when s.StartsWith("TRES CENTS", StringComparison.Ordinal) => s.Replace("TRES CENTS", "TRES-CENTS", StringComparison.Ordinal),
                    _ when s.StartsWith("QUATRE CENTS", StringComparison.Ordinal) => s.Replace("QUATRE CENTS", "QUATRE-CENTS", StringComparison.Ordinal),
                    _ when s.StartsWith("CINC CENTS", StringComparison.Ordinal) => s.Replace("CINC CENTS", "CINC-CENTS", StringComparison.Ordinal),
                    _ when s.StartsWith("SIS CENTS", StringComparison.Ordinal) => s.Replace("SIS CENTS", "SIS-CENTS", StringComparison.Ordinal),
                    _ when s.StartsWith("SET CENTS", StringComparison.Ordinal) => s.Replace("SET CENTS", "SET-CENTS", StringComparison.Ordinal),
                    _ when s.StartsWith("VUIT CENTS", StringComparison.Ordinal) => s.Replace("VUIT CENTS", "VUIT-CENTS", StringComparison.Ordinal),
                    _ when s.StartsWith("NOU CENTS", StringComparison.Ordinal) => s.Replace("NOU CENTS", "NOU-CENTS", StringComparison.Ordinal),
                    _ => s
                };

                soFar = s == " UN" ? majorNames[place] + soFar : s + majorNames[place] + soFar;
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

        var sb = new StringBuilder();

        var pos = amount.LastIndexOf(',');
        var pos2 = amount.LastIndexOf('.');
        if (pos2 > pos)
        {
            pos = pos2;
        }

        var oldamt = amount;
        amount = amount.Replace(".", "", StringComparison.Ordinal);

        var newpos = amount.LastIndexOf(',');
        var pesos = int.Parse(amount[..newpos], System.Globalization.CultureInfo.InvariantCulture);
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
