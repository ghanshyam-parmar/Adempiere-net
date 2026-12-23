using System.Globalization;
using System.Text;

namespace Compiere.Util;

/// <summary>
/// Croatian amount-in-words converter (kune/lipe) with noun declension.
/// Port of <c>org.compiere.util.AmtInWords_HR</c>.
/// </summary>
/// <remarks>
/// Deviation: Java's <c>BigDecimal</c> supports the <c>googol</c> (10^100) boundary; <see cref="decimal"/> is limited to
/// ±7.9e28, so the googol checks are not reproduced and amounts beyond the decimal range cannot be passed in. Java's
/// <c>main</c> is not ported.
/// </remarks>
public partial class AmtInWords_HR : AmtInWords
{
    // Choose the first variant for the conjunction "i" before units - the grammar allows both.
    private const string I = "";
    private const string RAZMAK = " ";

    /// <summary>Converts a currency amount (kune and lipe).</summary>
    public static string SlovimaUValuti(decimal broj)
    {
        var result = new StringBuilder();

        // Round to two decimals (half-even, as Java does).
        broj = Math.Round(broj, 2, MidpointRounding.ToEven);

        // Kune (the integer part).
        var kune = Math.Truncate(broj);
        result.Append(Slovima(kune, "kuna", false, false));

        result.Append(RAZMAK + "i" + RAZMAK);

        // Lipe (only the decimals).
        var lipe = Math.Round(broj * 100, 0, MidpointRounding.ToEven) % 100;
        result.Append(Slovima(lipe, "lipa", false, false));

        return result.ToString();
    }

    /// <summary>Converts a number to words (masculine, no unit).</summary>
    public static StringBuilder Slovima(decimal broj) => Slovima(broj, null);

    /// <summary>Converts a number to words with a noun in the nominative.</summary>
    public static StringBuilder Slovima(decimal broj, string? jedinica) => Slovima(broj, jedinica, false, false);

    /// <summary>Core conversion.</summary>
    private static StringBuilder Slovima(decimal broj, string? jedinica, bool jediniceBezBroja, bool rekurzija)
    {
        var result = new StringBuilder();

        // Negative amounts: write minus and continue with the positive value.
        if (broj < 0)
        {
            result.Append("minus" + RAZMAK);
            broj = broj * -1;
        }

        var potencija = Potencija(broj);

        // Main loop: the method reduces everything to 1, &lt;20, &lt;100, &lt;1000, or a power of 1000.
        if (broj == 1)
        {
            // Add the conjunction "i" only where the grammar requires it.
            if (!jediniceBezBroja && rekurzija)
            {
                result.Append(I.Length > 1 ? I[1..] : I);
            }

            result.Append(Dekliniraj(1, jedinica, jediniceBezBroja));
        }
        else if (broj <= 20)
        {
            if (!jediniceBezBroja && rekurzija && broj < 10)
            {
                result.Append(I.Length > 1 ? I[1..] : I);
            }

            result.Append(Dekliniraj((int)broj, jedinica, false));
        }
        else if (potencija < 2)
        {
            // Numbers from 20 to 99.
            var ostatak = (int)(broj % Pow10(potencija));
            result.Append(brojevi[(int)(broj - ostatak)]);
            if (ostatak > 0)
            {
                result.Append(I.Length > 0 ? I : RAZMAK);
                result.Append(Dekliniraj(ostatak, jedinica, false));
            }
            else if (jedinica is not null)
            {
                result.Append(RAZMAK).Append(jedinica);
            }
        }
        else if (potencija < 3)
        {
            // Numbers from 100 to 999.
            var ostatak = broj % Pow10(potencija);
            if (ostatak > 0)
            {
                result.Append(brojevi[(int)(broj - ostatak)]);
                result.Append(RAZMAK);
                result.Append(Slovima(ostatak, jedinica, jediniceBezBroja, true));
            }
            else
            {
                result.Append(Dekliniraj((int)(broj - ostatak), jedinica, false));
            }
        }
        else
        {
            // All other numbers.
            var punaPotencija = potencija - potencija % 3;
            var ostatak = broj % Pow10(punaPotencija);

            result.Append(Slovima((broj - ostatak) / Pow10(punaPotencija),
                potencije[punaPotencija], true, true));
            if (ostatak > 0)
            {
                result.Append(RAZMAK);
                result.Append(Slovima(ostatak, jedinica, jediniceBezBroja, true));
            }
            else if (jedinica is not null)
            {
                result.Append(RAZMAK).Append(jedinica);
            }
        }

        return result;
    }

    /// <summary>The power of ten of the number (number of digits minus one).</summary>
    private static int Potencija(decimal broj)
    {
        var potencija = 0;
        for (var i = 10m; i <= broj; i *= 10m)
        {
            potencija++;
        }

        return potencija;
    }

    /// <summary>10^<paramref name="power"/>.</summary>
    private static decimal Pow10(int power)
    {
        var value = 1m;
        for (var i = 0; i < power; i++)
        {
            value *= 10m;
        }

        return value;
    }

    /// <summary>Declines the noun after the digit and returns the phrase.</summary>
    private static string Dekliniraj(int znamenka, string? nominativ, bool jedinceBezBroja)
    {
        if (nominativ is null)
        {
            // No nominative - return the number in the masculine form.
            return brojevi[znamenka];
        }

        foreach (var suffix in nominativi)
        {
            if (!nominativ.EndsWith(suffix[0], StringComparison.Ordinal))
            {
                continue;
            }

            var korijen = nominativ[..^1];
            string? brojStr = null;

            // Is the nominative feminine?
            if (nominativ.EndsWith('a'))
            {
                brojevi.TryGetValue(znamenka * -1, out brojStr);
            }

            // If there is no feminine variant, the number is the same as in the masculine.
            brojStr ??= brojevi[znamenka];

            // Declension.
            if (znamenka == 1)
            {
                return jedinceBezBroja ? korijen + suffix[1] : brojStr + RAZMAK + korijen + suffix[2];
            }

            if (znamenka is > 1 and < 5)
            {
                return brojStr + RAZMAK + korijen + suffix[3];
            }

            return brojStr + RAZMAK + korijen + suffix[4];
        }

        throw new ArgumentException("nominativ '" + nominativ + "' ne znam deklinirati!");
    }

    /// <inheritdoc />
    public string GetAmtInWords(string amount)
    {
        if (amount is null)
        {
            return amount!;
        }

        var sb = new StringBuilder();
        amount = amount.Replace(",", "", StringComparison.Ordinal);
        var iznos = double.Parse(amount, CultureInfo.InvariantCulture);
        sb.Append(SlovimaUValuti((decimal)iznos));
        return sb.ToString();
    }
}
