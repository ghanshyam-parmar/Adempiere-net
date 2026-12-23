using System.Text;

namespace Compiere.Util;

/// <summary>
/// Portuguese amount-in-words converter.
/// Port of <c>org.compiere.util.AmtInWords_PT</c>.
/// </summary>
public class AmtInWords_PT : AmtInWords
{
    private static readonly string[] majorNames =
    [
        "", " Mil", " Milhão", " Bilhão", " Trilhão", " Quatrilhão", " Quinquilhão"
    ];

    private static readonly string[] majorNamesPlural =
    [
        "", " Mil", " Milhões", " Bilhões", " Trilhões", " Quatrilhões", " Quinquilhões"
    ];

    private static readonly string[] tensNames =
    [
        "", " Dez", " Vinte", " Trinta", " Quarenta", " Cinquenta", " Sessenta", " Setenta", " Oitenta", " Noventa"
    ];

    private static readonly string[] numNames =
    [
        "", " Um", " Dois", " Três", " Quatro", " Cinco", " Seis", " Sete", " Oito", " Nove",
        " Dez", " Onze", " Doze", " Treze", " Quatorze", " Quinze", " Dezesseis", " Dezessete", " Dezoito", " Dezenove"
    ];

    /// <summary>Converts a number below one thousand.</summary>
    private string ConvertLessThanOneThousand(int number)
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
            var s = number.ToString();
            if (s.EndsWith("2", StringComparison.Ordinal) && soFar != "")
            {
                soFar = " Vinte e " + soFar.Trim();
            }
            else
            {
                soFar = tensNames[number % 10] + " e" + soFar;
            }

            number /= 10;
        }

        if (number == 0)
        {
            // Java comment: "Begin e-Evolution ogi-cd"
            return tensNames[number % 10] + soFar;
        }

        // Unreachable in Java as well (kept verbatim).
        return numNames[number] + " Cento" + soFar;
    }

    /// <summary>Converts an integer to Portuguese words.</summary>
    private string Convert(int number)
    {
        /* special case */
        if (number == 0)
        {
            return "";
        }

        if (number == 1)
        {
            return "Um";
        }

        if (number == -1)
        {
            return "Menos Um";
        }

        var prefix = "";
        if (number < 0)
        {
            number = -number;
            prefix = "Menos";
        }

        if (number > 1000000 && number < 2000000)
        {
            prefix = "Um";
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
                    _ when s.StartsWith("Um Cento e", StringComparison.Ordinal) => s.Replace("Um Cento e", "Cem", StringComparison.Ordinal),
                    _ when s.StartsWith("Dois Cento es", StringComparison.Ordinal) => s.Replace("Dois Cento es", "Duzentos", StringComparison.Ordinal),
                    _ when s.StartsWith("Três Cento es", StringComparison.Ordinal) => s.Replace("Três Cento es", "Trezentos", StringComparison.Ordinal),
                    _ when s.StartsWith("Quatro Cento es", StringComparison.Ordinal) => s.Replace("Quatro Cento es", "Quatrocentos", StringComparison.Ordinal),
                    _ when s.StartsWith("Cinco Cento es", StringComparison.Ordinal) => s.Replace("Cinco Cento es", "Quinhentos", StringComparison.Ordinal),
                    _ when s.StartsWith("Seis Cento es", StringComparison.Ordinal) => s.Replace("Seis Cento es", "Seiscentos", StringComparison.Ordinal),
                    _ when s.StartsWith("Sete Cento es", StringComparison.Ordinal) => s.Replace("Sete Cento es", "Setecentos", StringComparison.Ordinal),
                    _ when s.StartsWith("Oito Cento es", StringComparison.Ordinal) => s.Replace("Oito Cento es", "Oitocentos", StringComparison.Ordinal),
                    _ when s.StartsWith("Nove Cento es", StringComparison.Ordinal) => s.Replace("Nove Cento es", "Novecentos", StringComparison.Ordinal),
                    _ => s
                };

                if (s == " Um")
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

        var sb = new StringBuilder();

        var pos = amount.LastIndexOf(',');
        var pos2 = amount.LastIndexOf('.');
        if (pos2 > pos)
        {
            pos = pos2;
        }

        var oldamt = amount;

        var vlr = amount.Replace(",", ".", StringComparison.Ordinal);
        amount = amount.Replace(".", "", StringComparison.Ordinal);

        var newpos = amount.LastIndexOf(',');
        var pesos = int.Parse(amount[..newpos]);
        var valor = double.Parse(vlr, System.Globalization.CultureInfo.InvariantCulture);
        sb.Append(Convert(pesos));

        for (var i = 0; i < oldamt.Length; i++)
        {
            if (pos != i)
            {
                continue;
            }

            var cents = oldamt[(i + 1)..];
            if (valor > 0 && valor < 1)
            {
                if (int.Parse(cents) > 0)
                {
                    if (int.Parse(cents) > 1)
                    {
                        sb.Append(Convert(int.Parse(cents))).Append(" Centavos");
                    }
                    else
                    {
                        sb.Append(Convert(int.Parse(cents))).Append(" Centavo");
                    }
                }
            }
            else if (valor is > 1 and < 2 || valor is > -2 and < -1)
            {
                if (int.Parse(cents) > 0)
                {
                    if (int.Parse(cents) > 1)
                    {
                        sb.Append(' ').Append("Real e ").Append(Convert(int.Parse(cents))).Append(" Centavos");
                    }
                    else
                    {
                        sb.Append(' ').Append("Real e ").Append(Convert(int.Parse(cents))).Append(" Centavo");
                    }

                    break;
                }
            }
            else if (valor is > -1 and < 0)
            {
                if (int.Parse(cents) > 0)
                {
                    if (int.Parse(cents) > 1)
                    {
                        sb.Append("Menos ").Append(Convert(int.Parse(cents))).Append(" Centavos");
                    }
                    else
                    {
                        sb.Append("Menos ").Append(Convert(int.Parse(cents))).Append(" Centavo");
                    }

                    break;
                }
            }
            else
            {
                if (int.Parse(cents) > 0)
                {
                    if (int.Parse(cents) > 1)
                    {
                        sb.Append(' ').Append("Reais e ").Append(Convert(int.Parse(cents))).Append(" Centavos");
                    }
                    else
                    {
                        sb.Append(' ').Append("Reais e ").Append(Convert(int.Parse(cents))).Append(" Centavo");
                    }

                    break;
                }
            }
        }

        return sb.ToString();
    }
}
