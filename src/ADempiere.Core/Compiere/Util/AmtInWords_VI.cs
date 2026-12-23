namespace Compiere.Util;

/// <summary>
/// Vietnamese amount-in-words converter.
/// Port of <c>org.compiere.util.AmtInWords_VI</c>.
/// </summary>
/// <remarks>
/// The word tables live in the generated partial file. Java's <c>main</c> is not ported.
/// </remarks>
public partial class AmtInWords_VI : AmtInWords
{
    /// <summary>Converts a number below one thousand.</summary>
    private string ConvertLessThanOneThousand(int number)
    {
        var soFar = "";
        // Below 10.
        if (number % 100 < 10 && number > 100)
        {
            soFar = " linh "; // See note 1
        }

        soFar += numNames[number % 100];
        number /= 100;

        if (number == 0)
        {
            return soFar;
        }

        return numNames[number] + " trăm " + soFar;
    }

    /// <summary>Converts a number to Vietnamese words.</summary>
    private string Convert(long number)
    {
        if (number == 0)
        {
            return "không";
        }

        var prefix = "";
        if (number < 0)
        {
            number = -number;
            prefix = "âm ";
        }

        var soFar = "";

        var place = 0;
        do
        {
            var n = number % 1000;
            if (n != 0)
            {
                var s = ConvertLessThanOneThousand((int)n);
                if (n < 100 && number > 1000) // See note 2
                {
                    if (n > 10)
                    {
                        s = "không trăm " + s;
                    }

                    if (n < 10)
                    {
                        s = "không trăm linh " + s;
                    }
                }

                soFar = s + majorNames[place] + soFar;
            }

            place++;
            number /= 1000;
        }
        while (number > 1000);

        var m = number % 1000000; // See note 2, this rule does not apply for the biggest major name
        if (m != 0)
        {
            var t = ConvertLessThanOneThousand((int)m);
            soFar = t + majorNames[place] + soFar;
        }

        return (prefix + soFar).Trim();
    }

    /// <inheritdoc />
    public string GetAmtInWords(string amount)
    {
        if (amount is null)
        {
            return amount!;
        }

        var sb = new System.Text.StringBuilder();
        var period = amount.LastIndexOf('.');
        var numberOfPeriods = System.Text.RegularExpressions.Regex.Replace(amount, "[^.]", "").Length;
        var comma = amount.LastIndexOf(',');
        var newpos = 0;
        var decamt = "";

        if (comma > period) // Like 1.000.000,89 or 1,000,000 or 120,355 (a hundred and twenty 355/1000)
        {
            if (period != -1) // Like 1.000.000,89
            {
                decamt = amount[(comma + 1)..];
                amount = amount.Replace(".", "", StringComparison.Ordinal);
                newpos = amount.LastIndexOf(',') + 1;
            }
            else if (amount.Length - comma - 1 <= 2)
            {
                decamt = amount[(comma + 1)..];
                newpos = comma + 1;
            }
            else // Like 1,000,000
            {
                decamt = "";
                amount = amount.Replace(",", "", StringComparison.Ordinal);
                newpos = 0;
            }
        }

        if (comma < period) // Like 1,000.09 or 1.000.000 or 120.355
        {
            if (comma != -1 | numberOfPeriods == 1) // Like 1,000.09
            {
                decamt = amount[(period + 1)..];
                amount = amount.Replace(",", "", StringComparison.Ordinal);
                newpos = amount.LastIndexOf('.') + 1;
            }
            else // Like 1.000.000
            {
                decamt = "";
                amount = amount.Replace(".", "", StringComparison.Ordinal);
                newpos = 0;
            }
        }
        else if (comma == -1 && period == -1) // Like 1000000
        {
            decamt = "";
            newpos = 0;
        }

        if (newpos != 0)
        {
            var dollars = long.Parse(amount[..(newpos - 1)], System.Globalization.CultureInfo.InvariantCulture);
            sb.Append(Convert(dollars));
            var decima = long.Parse(decamt, System.Globalization.CultureInfo.InvariantCulture);
            sb.Append(" phẩy ").Append(Convert(decima));
        }
        else
        {
            var dollars = long.Parse(amount, System.Globalization.CultureInfo.InvariantCulture);
            sb.Append(Convert(dollars));
        }

        return sb.ToString().Replace("  ", " ", StringComparison.Ordinal)
            .Replace("linh nghìn", "nghìn", StringComparison.Ordinal)
            .Replace("linh triệu", "triệu", StringComparison.Ordinal)
            .Replace("linh tỷ", "tỷ", StringComparison.Ordinal)
            .Replace("phẩy không", "", StringComparison.Ordinal)
            .Replace("mười trăm", "một nghìn", StringComparison.Ordinal)
            .Replace("nghìn nghìn", "triệu", StringComparison.Ordinal)
            .Replace("nghìn triệu", "tỷ", StringComparison.Ordinal);
    }
}
