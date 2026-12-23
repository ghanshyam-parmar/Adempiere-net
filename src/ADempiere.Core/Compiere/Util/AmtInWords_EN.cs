using System.Globalization;
using System.Text;

namespace Compiere.Util;

/// <summary>
/// Amount in words for English.
/// Port of <c>org.compiere.util.AmtInWords_EN</c>.
/// </summary>
/// <remarks>
/// The class name keeps Java's underscore form because <see cref="Msg.GetAmtInWords"/> resolves implementations by
/// the <c>AmtInWords_XX</c> naming convention.
/// </remarks>
public class AmtInWords_EN : AmtInWords
{
    private static readonly string[] MajorNames =
    [
        "",
        "Thousand-",
        "Million-",
        "Billion-",
        "Trillion-",
        "Quadrillion-",
        "Quintillion-",
    ];

    private static readonly string[] TensNames =
    [
        "",
        "Ten",
        "Twenty",
        "Thirty",
        "Forty",
        "Fifty",
        "Sixty",
        "Seventy",
        "Eighty",
        "Ninety",
    ];

    private static readonly string[] NumNames =
    [
        "",
        "One",
        "Two",
        "Three",
        "Four",
        "Five",
        "Six",
        "Seven",
        "Eight",
        "Nine",
        "Ten",
        "Eleven",
        "Twelve",
        "Thirteen",
        "Fourteen",
        "Fifteen",
        "Sixteen",
        "Seventeen",
        "Eighteen",
        "Nineteen",
    ];

    /// <inheritdoc />
    public string GetAmtInWords(string amount)
    {
        ArgumentNullException.ThrowIfNull(amount);

        var builder = new StringBuilder();
        var pos = amount.LastIndexOf('.');
        var pos2 = amount.LastIndexOf(',');
        if (pos2 > pos)
        {
            pos = pos2;
        }

        var oldAmount = amount;
        amount = amount.Replace(",", "", StringComparison.Ordinal);
        var newPos = amount.LastIndexOf('.');
        var dollars = long.Parse(amount[..newPos], CultureInfo.InvariantCulture);
        builder.Append(Convert(dollars));

        for (var i = 0; i < oldAmount.Length; i++)
        {
            if (pos == i)
            {
                var cents = oldAmount[(i + 1)..];
                builder.Append(' ').Append(cents).Append("/100");
                break;
            }
        }

        return builder.ToString();
    }

    /// <summary>Converts a number below one thousand.</summary>
    private static string ConvertLessThanOneThousand(int number)
    {
        string soFar;

        // Below 20.
        if (number % 100 < 20)
        {
            soFar = NumNames[number % 100];
            number /= 100;
        }
        else
        {
            soFar = NumNames[number % 10];
            number /= 10;
            soFar = TensNames[number % 10] + soFar;
            number /= 10;
        }

        if (number == 0)
        {
            return soFar;
        }

        return NumNames[number] + "Hundred-" + soFar;
    }

    /// <summary>Converts a whole number.</summary>
    private static string Convert(long number)
    {
        if (number == 0)
        {
            return "Zero";
        }

        var prefix = "";
        if (number < 0)
        {
            number = -number;
            prefix = "Negative ";
        }

        var soFar = "";
        var place = 0;
        do
        {
            var n = number % 1000;
            if (n != 0)
            {
                var s = ConvertLessThanOneThousand((int)n);
                soFar = s + MajorNames[place] + soFar;
            }

            place++;
            number /= 1000;
        }
        while (number > 0);

        return (prefix + soFar).Trim();
    }
}
