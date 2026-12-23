using System.Text;

namespace Compiere.Util;

/// <summary>
/// Polish amount-in-words converter.
/// Port of <c>org.compiere.util.AmtInWords_PL</c>.
/// </summary>
public class AmtInWords_PL : AmtInWords
{
    private static readonly string[][] majorNames =
    [
        ["", "", ""],
        ["tysiąc", "tysiące", "tysięcy"],
        ["milion", "miliony", "milionów"],
        ["miliard", "miliardy", "miliardów"],
        ["bilion", "biliony", "bilionów"],
        ["trylion", "tryliony", "trylionów"],
        ["quadrylion", "quadryliony", "quadrylionów"]
    ];

    private static readonly string[] tensNames =
    [
        "", "dziesięć", "dwadzieścia", "trzydzieści", "czterdzieści", "pięćdziesiąt",
        "sześćdziesiąt", "siedemdziesiąt", "osiemdziesiąt", "dziewięćdziesiąt"
    ];

    private static readonly string[] hundredNames =
    [
        "", "sto", "dwieście", "trzysta", "czterysta", "pięćset", "sześćset", "siedemset", "osiemset", "dziewięćset"
    ];

    private static readonly string[] numNames =
    [
        "", "jeden", "dwa", "trzy", "cztery", "pięć", "sześć", "siedem", "osiem", "dziewięć",
        "dziesięć", "jedenaście", "dwanaście", "trzynaście", "czternaście", "piętnaście",
        "szesnaście", "siedemnaście", "osiemnaście", "dziewiętnaście"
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
            soFar = tensNames[number % 10] + " " + soFar;
            number /= 10;
        }

        soFar = hundredNames[number % 10] + " " + soFar;
        number /= 10;
        return soFar;
    }

    /// <summary>Converts an integer to Polish words.</summary>
    private static string Convert(long number)
    {
        if (number == 0)
        {
            return "zero";
        }

        var prefix = "";
        if (number < 0)
        {
            number = -number;
            prefix = "minus ";
        }

        var soFar = "";
        var place = 0;
        do
        {
            var n = number % 1000;
            if (n != 0)
            {
                var s = ConvertLessThanOneThousand((int)n);
                int pos;
                if (number % 10 == 1)
                {
                    pos = 0;
                }
                else if (number % 10 < 5)
                {
                    pos = 1;
                }
                else
                {
                    pos = 2;
                }

                if (number is > 9 and < 20)
                {
                    pos = 2;
                }

                soFar = s + " " + majorNames[place][pos] + " " + soFar;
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
            sb.Append(' ').Append(cents).Append("/100");
            break;
        }

        return sb.ToString();
    }
}
