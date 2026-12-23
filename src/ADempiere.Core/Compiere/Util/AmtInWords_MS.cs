using System.Text;

namespace Compiere.Util;

/// <summary>
/// Malay amount-in-words converter.
/// Port of <c>org.compiere.util.AmtInWords_MS</c>.
/// </summary>
/// <remarks>
/// The Java class prints ringgit/sen, e.g. <c>RINGGIT Satu Ratus dan SEN Kosong</c>.
/// </remarks>
public class AmtInWords_MS : AmtInWords
{
    private static readonly string[] majorNames =
    [
        "", "Ribu, ", "Juta, ", "Bilion, ", "Trilion, ", "Quadrillion, ", "Quintillion, "
    ];

    private static readonly string[] tensNames =
    [
        "", "Sepuluh ", "Dua Puluh ", "Tiga Puluh ", "Empat Puluh ", "Lima Puluh ",
        "Enam Puluh ", "Tujuh Puluh ", "Lapan Puluh ", "Sembilan Puluh "
    ];

    private static readonly string[] numNames =
    [
        "", "Satu ", "Dua ", "Tiga ", "Empat ", "Lima ", "Enam ", "Tujuh ", "Lapan ", "Sembilan ",
        "Sepuluh ", "Sebelas", "Dua Belas ", "Tiga Belas ", "Empat Belas ", "Lima Belas ",
        "Enam Belas ", "Tujuh Belas ", "Lapan Belas ", "Sembilan Belas "
    ];

    /// <summary>Converts a number below one thousand.</summary>
    private static string ConvertLessThanOneThousand(int number)
    {
        string soFar;
        // Below 20.
        if (number % 100 < 20)
        {
            soFar = numNames[number % 100];
            number /= 100;
        }
        else
        {
            soFar = numNames[number % 10];
            number /= 10;
            soFar = tensNames[number % 10] + soFar;
            number /= 10;
        }

        if (number == 0)
        {
            return soFar;
        }

        return numNames[number] + "Ratus " + soFar;
    }

    /// <summary>Converts an integer to Malay words.</summary>
    private static string Convert(long number)
    {
        if (number == 0)
        {
            return "Kosong";
        }

        var prefix = "";
        if (number < 0)
        {
            number = -number;
            prefix = "Negatif ";
        }

        var soFar = "";
        var place = 0;
        do
        {
            var n = number % 1000;
            if (n != 0)
            {
                var s = ConvertLessThanOneThousand((int)n);
                soFar = s + majorNames[place] + soFar;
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
        sb.Append("RINGGIT ");

        var pos = amount.LastIndexOf('.');
        var pos2 = amount.LastIndexOf(',');
        if (pos2 > pos)
        {
            pos = pos2;
        }

        var oldamt = amount;
        amount = amount.Replace(",", "", StringComparison.Ordinal);
        var newpos = amount.LastIndexOf('.');
        var dollars = long.Parse(amount[..newpos], System.Globalization.CultureInfo.InvariantCulture);
        sb.Append(Convert(dollars));

        for (var i = 0; i < oldamt.Length; i++)
        {
            if (pos != i)
            {
                continue;
            }

            var cents = oldamt[(i + 1)..];
            var sen = long.Parse(cents, System.Globalization.CultureInfo.InvariantCulture);
            sb.Append(" dan SEN");
            sb.Append(' ').Append(Convert(sen));
            break;
        }

        return sb.ToString();
    }
}
