using System.Text;

namespace Compiere.Util;

/// <summary>
/// Persian amount-in-words converter.
/// Port of <c>org.compiere.util.AmtInWords_FA</c>.
/// </summary>
public class AmtInWords_FA : AmtInWords
{
    private static readonly string[] majorNames =
    [
        "", "هزار", "ميليون", "ميليارد", "تريليون", "کوآدريليون", "هزار کوآدريليون"
    ];

    private static readonly string[] hundredsNames =
    [
        "", "یکصد", "دویست", "سیصد", "چهارصد", "پانصد", "ششصد", "هفتصد", "هشتصد", "نهصد"
    ];

    private static readonly string[] tensNames =
    [
        "", "ده", "بیست", "سی", "چهل", "پنجاه", "شصت", "هفتاد", "هشتاد", "نود"
    ];

    private static readonly string[] numNames =
    [
        "", "یک", "دو", "سه", "چهار", "پنج", "شش", "هفت", "هشت", "نه",
        "ده", "یازده", "دوازده", "سیزده", "چهارده", "پانزده", "شانزده", "هفده", "هجده", "نوزده"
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
            soFar = hundredsNames[number] + (soFar == "" || hundredsNames[number] == "" ? soFar : " و " + soFar);
        }
        else
        {
            soFar = numNames[number % 10];
            number /= 10;
            soFar = tensNames[number % 10] + (tensNames[number % 10] == "" ? soFar : " و " + soFar);
            number /= 10;
            soFar = hundredsNames[number % 10] + (hundredsNames[number % 10] == "" ? soFar : " و " + soFar);
        }

        return soFar;
    }

    /// <summary>Converts an integer to Persian words.</summary>
    private static string Convert(long number)
    {
        if (number == 0)
        {
            return "صفر";
        }

        var prefix = "";
        if (number < 0)
        {
            number = -number;
            prefix = "منفی ";
        }

        var soFar = "";
        var place = 0;
        do
        {
            var n = number % 1000;
            if (n != 0)
            {
                var s = ConvertLessThanOneThousand((int)n);
                if (soFar != "")
                {
                    soFar = s + " " + majorNames[place]
                            + (s == "" || majorNames[place] == "" ? soFar : " و " + soFar);
                }
                else
                {
                    soFar = s + " " + majorNames[place];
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
