using System.Globalization;
using System.Numerics;
using System.Text;

namespace Compiere.Util;

/// <summary>
/// Hungarian amount-in-words converter.
/// Port of <c>org.compiere.util.AmtInWords_HU</c>.
/// </summary>
public class AmtInWords_HU : AmtInWords
{
    private static readonly string[] numbers = ["nulla", "egy", "kettő", "három", "négy", "öt", "hat", "hét", "nyolc", "kilenc"];

    private static readonly string?[] tens_solo = [null, "tíz", "húsz", "harminc", "negyven", "ötven", "hatvan", "hetven", "nyolcvan", "kilencven"];

    private static readonly string?[] tens_connected = [null, "tizen", "huszon", "harminc", "negyven", "ötven", "hatvan", "hetven", "nyolcvan", "kilencven"];

    private static readonly string[] majorNames = ["", "ezer", "millió", "billió", "trillió", "kvadrillió", "kvintillió"];

    /// <summary>Converts a number below 1000.</summary>
    public string GetAmtInWordsTo1000(int amount)
    {
        var ret = new StringBuilder();
        var hundred = amount / 100;
        var ten = (amount - (amount / 100) * 100) / 10;
        var one = amount - (amount / 10) * 10;

        if (hundred != 0)
        {
            ret.Append(numbers[hundred]);
            ret.Append("száz");
        }

        if (ten != 0)
        {
            if (one != 0)
            {
                ret.Append(tens_connected[ten]);
            }
            else
            {
                ret.Append(tens_solo[ten]);
            }
        }

        if (one != 0 || (hundred == 0 && ten == 0))
        {
            ret.Append(numbers[one]);
        }

        return ret.ToString();
    }

    /// <inheritdoc />
    public string GetAmtInWords(string amount)
    {
        if (amount is null)
        {
            return amount!;
        }

        var pos = amount.LastIndexOf(',');
        string amountWhole;
        string? cents = null;
        if (pos >= 0)
        {
            amountWhole = amount[..pos];
            cents = amount[(pos + 1)..];
        }
        else
        {
            amountWhole = amount;
        }

        var num = BigInteger.Parse(amountWhole, CultureInfo.InvariantCulture);
        var ret = new StringBuilder();
        if (num.CompareTo(BigInteger.Zero) < 0)
        {
            num = -num;
            ret.Append("mínusz ");
        }

        var needDivisor = true;
        if (num.CompareTo(new BigInteger(2000)) < 0)
        {
            needDivisor = false;
        }

        var pieces = new List<int>();
        if (BigInteger.Zero.Equals(num))
        {
            return numbers[0];
        }

        while (num.CompareTo(BigInteger.Zero) > 0)
        {
            var divAndMod = BigInteger.DivRem(num, new BigInteger(1000));
            var mod = (int)divAndMod.Remainder;
            num = divAndMod.Quotient;
            pieces.Add(mod);
        }

        pieces.Reverse();

        var firstPiece = true;
        for (var i = 0; i < pieces.Count; i++)
        {
            var piece = pieces[i];
            var weight = pieces.Count - i - 1;
            if (piece != 0 || firstPiece)
            {
                if (!firstPiece && needDivisor)
                {
                    ret.Append('-');
                }

                firstPiece = false;
                ret.Append(GetAmtInWordsTo1000(piece));
                if (majorNames.Length > weight)
                {
                    ret.Append(majorNames[weight]);
                }
                else
                {
                    throw new FormatException("number too big for converting amount to word" + amount);
                }
            }
        }

        if (cents is not null)
        {
            ret.Append(" egész ");
            ret.Append(GetAmtInWords(cents));
            ret.Append(" század");
        }

        return ret.ToString();
    }
}
