using System.Globalization;
using System.Text;

namespace Compiere.Util;

/// <summary>
/// Spanish amount-in-words converter.
/// Port of <c>org.compiere.util.AmtInWords_ES</c>.
/// </summary>
public class AmtInWords_ES : AmtInWords
{
    private static readonly string[] majorNames =
    [
        "", " MIL", " MILLÓN", " MILLARDO", " BILLÓN", " BILLARDO", " TRILLÓN"
    ];

    private static readonly string[] majorNamesPlural =
    [
        "", " MIL", " MILLONES", " MILLARDOS", " BILLONES", " BILLARDOS", " TRILLONES"
    ];

    private static readonly string[] tensNames =
    [
        "", " DIEZ", " VEINTE", " TREINTA", " CUARENTA", " CINCUENTA", " SESENTA", " SETENTA", " OCHENTA", " NOVENTA"
    ];

    private static readonly string[] numNames =
    [
        "", " UN", " DOS", " TRES", " CUATRO", " CINCO", " SEIS", " SIETE", " OCHO", " NUEVE",
        " DIEZ", " ONCE", " DOCE", " TRECE", " CATORCE", " QUINCE", " DIECISÉIS", " DIECISIETE",
        " DIECIOCHO", " DIECINUEVE"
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
            var s = number.ToString(CultureInfo.InvariantCulture);
            if (s.EndsWith("2", StringComparison.Ordinal) && soFar != "")
            {
                soFar = " VEINTI" + soFar.Trim();
            }
            else if (soFar == "")
            {
                soFar = tensNames[number % 10] + soFar;
            }
            else
            {
                soFar = tensNames[number % 10] + " Y" + soFar;
            }

            number /= 10;
        }

        if (number == 0)
        {
            // Java comment: "Begin e-Evolution ogi-cd"
            return tensNames[number % 10] + soFar;
        }

        // Unreachable in Java as well (kept verbatim).
        return numNames[number] + " CIENTO" + soFar;
    }

    /// <summary>Converts an integer to Spanish words.</summary>
    private static string Convert(long number)
    {
        if (number == 0)
        {
            return "CERO";
        }

        var prefix = "";
        if (number < 0)
        {
            number = -number;
            prefix = "MENOS";
        }

        var soFar = "";
        var place = 0;
        do
        {
            var n = number % 1000;
            if (n != 0)
            {
                var s = ConvertLessThanOneThousand((int)n);
                s = s switch
                {
                    _ when s.StartsWith("UN CIENTO", StringComparison.Ordinal) => s.Replace("UN CIENTO", "CIEN", StringComparison.Ordinal),
                    _ when s.StartsWith("DOS CIENTOS", StringComparison.Ordinal) => s.Replace("DOS CIENTOS", "DOSCIENTOS", StringComparison.Ordinal),
                    _ when s.StartsWith("TRES CIENTOS", StringComparison.Ordinal) => s.Replace("TRES CIENTOS", "TRESCIENTOS", StringComparison.Ordinal),
                    _ when s.StartsWith("CUATRO CIENTOS", StringComparison.Ordinal) => s.Replace("CUATRO CIENTOS", "CUATROCIENTOS", StringComparison.Ordinal),
                    _ when s.StartsWith("CINCO CIENTOS", StringComparison.Ordinal) => s.Replace("CINCO CIENTOS", "QUINIENTOS", StringComparison.Ordinal),
                    _ when s.StartsWith("SEIS CIENTOS", StringComparison.Ordinal) => s.Replace("SEIS CIENTOS", "SEISCIENTOS", StringComparison.Ordinal),
                    _ when s.StartsWith("SIETE CIENTOS", StringComparison.Ordinal) => s.Replace("SIETE CIENTOS", "SETECIENTOS", StringComparison.Ordinal),
                    _ when s.StartsWith("OCHO CIENTOS", StringComparison.Ordinal) => s.Replace("OCHO CIENTOS", "OCHOCIENTOS", StringComparison.Ordinal),
                    _ when s.StartsWith("NUEVE CIENTOS", StringComparison.Ordinal) => s.Replace("NUEVE CIENTOS", "NOVECIENTOS", StringComparison.Ordinal),
                    _ => s
                };

                if (s == " UNO")
                {
                    soFar = majorNames[place] + soFar;
                }
                else if (n > 1)
                {
                    soFar = s + majorNamesPlural[place] + soFar;
                }
                else
                {
                    soFar = s + majorNames[place] + soFar;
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

        var lang = Env.GetLanguage(Env.GetCtx());

        var sb = new StringBuilder();

        var pos = lang.IsDecimalPoint() ? amount.LastIndexOf('.') : amount.LastIndexOf(',');
        var pos2 = lang.IsDecimalPoint() ? amount.LastIndexOf(',') : amount.LastIndexOf('.');
        if (pos2 > pos)
        {
            pos = pos2;
        }

        var oldamt = amount;
        amount = lang.IsDecimalPoint()
            ? amount.Replace(",", "", StringComparison.Ordinal)
            : amount.Replace(".", "", StringComparison.Ordinal);

        var newpos = lang.IsDecimalPoint() ? amount.LastIndexOf('.') : amount.LastIndexOf(',');
        var pesos = long.Parse(amount[..newpos], CultureInfo.InvariantCulture);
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
