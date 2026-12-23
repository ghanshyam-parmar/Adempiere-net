using System.Globalization;
using System.Text;

namespace Compiere.Util;

/// <summary>
/// Bulgarian amount-in-words converter.
/// Port of <c>org.compiere.util.AmtInWords_BG</c>.
/// </summary>
public class AmtInWords_BG : AmtInWords
{
    private const string zero = "Нула";
    private const string negative = "Нула"; // Java uses "Нула" here too (comment says "minus").
    private const string concat = "и";
    private static readonly string[] lev = ["лев", "лева"];

    private static readonly string[][] majorNames =
    [
        ["", ""],
        ["Хиляда", "Хиляди"],
        ["Милион", "Милиона"],
        ["Милиард", "Милиарда"],
        ["Трилион", "Трилиона"],
        ["Квадралион", "Квадралиона"],
        ["Квинтилион", "Квинтилиона"]
    ];

    private static readonly string[] tensNames =
    [
        "", "Десет", "Двадесет", "Тридесет", "Четиридесет", "Петдесет",
        "Шестдесет", "Седемдесет", "Осемдесет", "Деветдесет"
    ];

    private static readonly string[] hundredNames =
    [
        "", "Сто", "Двеста", "Триста", "Четиристотин", "Петстотин",
        "Шестстотин", "Седемстотин", "Осемстотин", "Деветстотин"
    ];

    private static readonly string[][] numNames =
    [
        ["", ""],
        ["Един", "Една"],
        ["Два", "Две"],
        ["Три", "Три"],
        ["Четири", "Четири"],
        ["Пет", "Пет"],
        ["Шест", "Шест"],
        ["Седем", "Седем"],
        ["Осем", "Осем"],
        ["Девет", "Девет"],
        ["Десет", "Десет"],
        ["Единадесет", "Единадесет"],
        ["Дванадесет", "Дванадесет"],
        ["Тринадесет", "Тринадесет"],
        ["Четиринадесет", "Четиринадесет"],
        ["Петнадесет", "Петнадесет"],
        ["Шестнадесет", "Шестнадесет"],
        ["Седемнадесет", "Седемнадесет"],
        ["Осемнадесет", "Осемнадесет"],
        ["Деветнадесет", "Деветнадесет"]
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
            if (soFar == "")
            {
                soFar = tensNames[number % 10];
            }
            else
            {
                soFar = tensNames[number % 10] + " " + concat + " " + soFar;
            }

            number /= 10;
        }

        if (number == 0)
        {
            return soFar;
        }

        return hundredNames[number] + " " + soFar;
    }

    /// <summary>Converts a number to Bulgarian words.</summary>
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
                    soFar = " " + majorNames[place][0] + " " + soFar;
                }
                else
                {
                    soFar = s + " " + majorNames[place][n > 1 ? 1 : 0] + " " + soFar;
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
        var levs = long.Parse(pos >= 0 ? amount[..pos] : amount, CultureInfo.InvariantCulture);
        sb.Append(Convert(levs) + " " + lev[levs == 1 ? 0 : 1]);

        if (pos > 0)
        {
            var stotinki = amount[(pos + 1)..];
            if (stotinki.Length > 2)
            {
                stotinki = stotinki[..2];
            }

            sb.Append(' ').Append(concat).Append(' ')
                .Append(Convert(long.Parse(stotinki, CultureInfo.InvariantCulture)))
                .Append(" стотинки");
        }

        return sb.ToString();
    }
}
