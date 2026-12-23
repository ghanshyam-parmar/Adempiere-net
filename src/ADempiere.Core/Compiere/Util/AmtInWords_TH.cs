namespace Compiere.Util;

/// <summary>
/// Thai amount-in-words converter (baht/satang).
/// Port of <c>org.compiere.util.AmtInWords_TH</c>.
/// </summary>
/// <remarks>
/// The word tables live in the generated partial file. Java's <c>main</c> is not ported.
/// </remarks>
public partial class AmtInWords_TH : AmtInWords
{
    /// <summary>Converts a number below one million.</summary>
    private string ConvertLessThanOneMillion(int number)
    {
        var soFar = numNames[number % 100];
        number /= 100;

        if (number != 0)
        {
            soFar = numNames[number % 10];
            if (number != 1 && soFar == "หนึ่ง")
            {
                soFar = "เอ็ด";
            }

            number /= 10;

            soFar = tensNames[number % 10] + soFar;
            number /= 10;

            soFar = hundredNames[number % 10] + soFar;
            number /= 10;

            soFar = thousandNames[number % 10] + soFar;
            number /= 10;

            soFar = tenThousandNames[number % 10] + soFar;
            number /= 10;

            soFar = hundredThousandNames[number % 10] + soFar;
            number /= 10;
        }

        if (number == 0)
        {
            return soFar;
        }

        return numNames[number] + "ร้อยล้าน" + soFar;
    }

    /// <summary>Converts a number to Thai words.</summary>
    private string Convert(int number)
    {
        if (number == 0)
        {
            return "ศูนย์";
        }

        var prefix = "";
        if (number < 0)
        {
            number = -number;
            prefix = "ลบ ";
        }

        var soFar = "";
        var place = 0;
        do
        {
            var n = number % 1000000;
            if (n != 0)
            {
                var s = ConvertLessThanOneMillion(n);
                place = place > 0 ? 1 : 0;

                soFar = s + majorNames[place] + soFar;
            }

            place++;
            number /= 1000000;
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

        var sb = new System.Text.StringBuilder();
        var pos = amount.LastIndexOf('.');
        var pos2 = amount.LastIndexOf(',');
        if (pos2 > pos)
        {
            pos = pos2;
        }

        var oldamt = amount;
        amount = amount.Replace(",", "", StringComparison.Ordinal);
        var newpos = amount.LastIndexOf('.');
        if (newpos != -1)
        {
            var pesos = int.Parse(amount[..newpos], System.Globalization.CultureInfo.InvariantCulture);
            sb.Append(Convert(pesos)).Append("บาท");
            for (var i = 0; i < oldamt.Length; i++)
            {
                if (pos != i)
                {
                    continue;
                }

                var cents = oldamt[(i + 1)..];
                var stang = int.Parse(cents, System.Globalization.CultureInfo.InvariantCulture);
                if (stang != 0)
                {
                    sb.Append(Convert(stang)).Append("สตางค์");
                }
                else
                {
                    sb.Append("ถ้วน");
                }

                break;
            }
        }
        else
        {
            var pesos = int.Parse(amount, System.Globalization.CultureInfo.InvariantCulture);
            sb.Append(Convert(pesos)).Append("บาท").Append("ถ้วน");
        }

        return sb.ToString();
    }

    /// <summary>Converts an amount in the given ISO currency.</summary>
    public string GetAmtInWords(string amount, string iso)
    {
        if (amount is null)
        {
            return amount!;
        }

        var sb = new System.Text.StringBuilder();
        var pos = amount.LastIndexOf('.');
        var pos2 = amount.LastIndexOf(',');
        if (pos2 > pos)
        {
            pos = pos2;
        }

        var oldamt = amount;
        amount = amount.Replace(",", "", StringComparison.Ordinal);
        var newpos = amount.LastIndexOf('.');
        if (newpos != -1)
        {
            var pesos = int.Parse(amount[..newpos], System.Globalization.CultureInfo.InvariantCulture);
            if (iso == "THB")
            {
                sb.Append(Convert(pesos)).Append("บาท");
                for (var i = 0; i < oldamt.Length; i++)
                {
                    if (pos != i)
                    {
                        continue;
                    }

                    var cents = oldamt[(i + 1)..];
                    var stang = int.Parse(cents, System.Globalization.CultureInfo.InvariantCulture);
                    if (stang != 0)
                    {
                        sb.Append(Convert(stang)).Append("สตางค์");
                    }
                    else
                    {
                        sb.Append("ถ้วน");
                    }

                    break;
                }
            }
            else
            {
                sb.Append(Convert(pesos)).Append("เหรียญ");
                for (var i = 0; i < oldamt.Length; i++)
                {
                    if (pos != i)
                    {
                        continue;
                    }

                    var cents = oldamt[(i + 1)..];
                    var stang = int.Parse(cents, System.Globalization.CultureInfo.InvariantCulture);
                    if (stang != 0)
                    {
                        sb.Append(Convert(stang)).Append("เซ็นต์").Append(" [").Append(iso).Append(']');
                    }

                    break;
                }
            }
        }
        else
        {
            var pesos = int.Parse(amount, System.Globalization.CultureInfo.InvariantCulture);
            if (iso == "THB")
            {
                sb.Append(Convert(pesos)).Append("บาท").Append("ถ้วน");
            }
            else
            {
                sb.Append(Convert(pesos)).Append("เหรียญ").Append(" [").Append(iso).Append(']');
            }
        }

        return sb.ToString();
    }
}
