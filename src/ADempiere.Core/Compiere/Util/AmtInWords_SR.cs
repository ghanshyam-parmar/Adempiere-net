using System.Globalization;
using System.Text;

namespace Compiere.Util;

/// <summary>
/// Serbian amount-in-words converter.
/// Port of <c>org.compiere.util.AmtInWords_SR</c>.
/// </summary>
public class AmtInWords_SR : AmtInWords
{
    private const string zero = "Nula";
    private const string negative = "minus";
    private const string concat = "i";
    private static readonly string[] din = ["dinar", "dinara"];

    private static readonly string[][] majorNames =
    [
        ["", "", ""],
        ["Hiljadu", "Hiljade", "Hiljada"],
        ["Milion", "Miliona", "Miliona"],
        ["Milijarda", "Milijarde", "Milijardi"],
        ["Bilion", "Biliona", "Biliona"],
        ["Bilijarda", "Bilijarde", "Bilijardi"],
        ["Trilion", "Triliona", "Triliona"]
    ];

    private static readonly string[] tensNames =
    [
        "", "Deset", "Dvadeset", "Trideset", "Četrdeset", "Pedeset", "Šestdeset",
        "Sedamdeset", "Osamdeset", "Devedeset"
    ];

    private static readonly string[] hundredNames =
    [
        "", "JednaStotina", "DveStotine", "TriStotine", "ČetiriStotine",
        "PetStotina", "ŠestStotina", "SedamStotina", "OsamStotina", "DevetStotina"
    ];

    private static readonly string[][] numNames =
    [
        ["", ""],
        ["Jedan", "Jedna"],
        ["Dva", "Dve"],
        ["Tri", "Tri"],
        ["Četiri", "Četiri"],
        ["Pet", "Pet"],
        ["Šest", "Šest"],
        ["Sedam", "Sedam"],
        ["Osam", "Osam"],
        ["Devet", "Devet"],
        ["Deset", "Deset"],
        ["Jedanaest", "Jedanast"],
        ["Dvanaeset", "Dvanaest"],
        ["Trinaeset", "Trinaest"],
        ["Četrnaest", "Četrnaest"],
        ["Petnaest", "Petnaest"],
        ["Šestnaest", "Šestnaest"],
        ["Sedamnaest", "Sedamnaest"],
        ["Osamnaest", "Osamnaest"],
        ["Devetnaest", "Devetnaest"]
    ];

    /// <summary>Converts a number below one thousand (w selects the gender form).</summary>
    private static string ConvertLessThanOneThousand(int number, int w)
    {
        string soFar;
        // Below 20.
        if (number % 100 < 20)
        {
            soFar = numNames[number % 100][w];
            number /= 100;
        }
        else
        {
            soFar = numNames[number % 10][w];
            number /= 10;
            soFar = soFar == "" ? tensNames[number % 10] : tensNames[number % 10] + concat + soFar;
            number /= 10;
        }

        if (number == 0)
        {
            return soFar;
        }

        return hundredNames[number] + soFar;
    }

    /// <summary>Converts a number to Serbian words.</summary>
    private static string Convert(long number)
    {
        if (number == 0)
        {
            return zero;
        }

        var prefix = "";
        if (number < 0)
        {
            number = -number;
            prefix = negative + " ";
        }

        var soFar = "";
        var place = 0;
        do
        {
            var n = number % 1000;
            if (n != 0)
            {
                var s = ConvertLessThanOneThousand((int)n, place == 1 ? 1 : 0);
                if (place == 1 && s == numNames[1][1])
                {
                    soFar = majorNames[place][0] + soFar;
                }
                else
                {
                    var lastDigit = n % 10;
                    var lastTwoDigits = n % 100;
                    var teen = lastTwoDigits is > 10 and < 20;

                    string major;
                    if (lastDigit == 1 && !teen)
                    {
                        major = majorNames[place][0];
                    }
                    else if (lastDigit is > 1 and < 5 && !teen)
                    {
                        // 2,3,4,22,23,24,32,33,34 ...
                        major = majorNames[place][1];
                    }
                    else
                    {
                        // 0,5,6,7,8,9,11,12,13,...,19
                        major = majorNames[place][2];
                    }

                    soFar = s + major + soFar;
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

        var sb = new StringBuilder();
        amount = amount.Replace(" ", "", StringComparison.Ordinal).Replace("\u00A0", "", StringComparison.Ordinal);
        // Determine the separator: comma or full stop.
        var separator = amount.Contains(',', StringComparison.Ordinal) ? ',' : '.';
        var pos = amount.LastIndexOf(separator);
        var dins = long.Parse(pos >= 0 ? amount[..pos] : amount, CultureInfo.InvariantCulture);
        sb.Append(Convert(dins) + " " + din[dins == 1 ? 0 : 1]);

        if (pos > 0)
        {
            var para = amount[(pos + 1)..];
            if (para.Length > 2)
            {
                para = para[..2];
            }

            sb.Append(' ').Append(concat).Append(' ').Append(para).Append("/100");
        }

        return sb.ToString();
    }
}
