using System.Text;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Payment field validation (credit card, routing/account/check numbers).
/// Port of <c>org.compiere.model.MPaymentValidate</c>.
/// </summary>
/// <remarks>
/// The credit-card type codes mirror the generated Java constants in <c>X_C_Payment</c>
/// (<c>CREDITCARDTYPE_Amex = "A"</c>, <c>MasterCard = "M"</c>, <c>Visa = "V"</c>, <c>Diners = "D"</c>,
/// <c>Discover = "N"</c>); this generator does not emit reference-list constants, so they are declared here.
/// </remarks>
public static class MPaymentValidate
{
    /// <summary>Amex.</summary>
    public const string CREDITCARDTYPE_Amex = "A";
    /// <summary>MasterCard.</summary>
    public const string CREDITCARDTYPE_MasterCard = "M";
    /// <summary>Visa.</summary>
    public const string CREDITCARDTYPE_Visa = "V";
    /// <summary>Diners.</summary>
    public const string CREDITCARDTYPE_Diners = "D";
    /// <summary>Discover.</summary>
    public const string CREDITCARDTYPE_Discover = "N";

    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MPaymentValidate));

    /// <summary>Validates a credit-card expiry date in MMYY form.</summary>
    public static string ValidateCreditCardExp(string? mmyy)
    {
        var exp = CheckNumeric(mmyy);
        if (exp.Length != 4)
        {
            return "CreditCardExpFormat";
        }

        if (!int.TryParse(exp[..2], out var mm) || !int.TryParse(exp[2..4], out var yy))
        {
            return "CreditCardExpFormat";
        }

        return ValidateCreditCardExp(mm, yy);
    }

    /// <summary>Returns the month of an MMYY expiry.</summary>
    public static int GetCreditCardExpMM(string? mmyy)
    {
        if (string.IsNullOrEmpty(mmyy) || mmyy!.Length < 2)
        {
            return 0;
        }

        return int.TryParse(mmyy[..2], out var mm) ? mm : 0;
    }

    /// <summary>Returns the year of an MMYY expiry.</summary>
    public static int GetCreditCardExpYY(string? mmyy)
    {
        if (string.IsNullOrEmpty(mmyy) || mmyy!.Length < 4)
        {
            return 0;
        }

        return int.TryParse(mmyy[2..], out var yy) ? yy : 0;
    }

    /// <summary>Validates a credit-card expiry month/year.</summary>
    public static string ValidateCreditCardExp(int mm, int yy)
    {
        if (mm < 1 || mm > 12)
        {
            return "CreditCardExpMonth";
        }

        var today = DateTime.Today;
        var year = today.Year - 2000;
        var month = today.Month;

        if (yy < year || (yy == year && mm < month))
        {
            return "CreditCardExpired";
        }

        return "";
    }

    /// <summary>Validates a credit-card number with the LUHN formula.</summary>
    public static string ValidateCreditCardNumber(string? creditCardNumber)
    {
        if (string.IsNullOrEmpty(creditCardNumber))
        {
            return "CreditCardNumberError";
        }

        // Clean up the number and reverse it.
        var ccNumber1 = CheckNumeric(creditCardNumber);
        var ccLength = ccNumber1.Length;
        var buf = new StringBuilder();
        for (var i = ccLength; i != 0; i--)
        {
            buf.Append(ccNumber1[i - 1]);
        }

        var ccNumber = buf.ToString();

        var sum = 0;
        for (var i = 0; i < ccLength; i++)
        {
            var digit = (int)char.GetNumericValue(ccNumber[i]);
            if (i % 2 == 1)
            {
                digit *= 2;
                if (digit > 9)
                {
                    digit -= 9;
                }
            }

            sum += digit;
        }

        if (sum % 10 == 0)
        {
            return "";
        }

        Log.Fine("validateCreditCardNumber - " + creditCardNumber + " -> " + ccNumber + ", Luhn=" + sum);
        return "CreditCardNumberError";
    }

    /// <summary>Validates a credit-card number against its type (start digits and length).</summary>
    public static string ValidateCreditCardNumber(string? creditCardNumber, string? creditCardType)
    {
        if (creditCardNumber is null || creditCardType is null)
        {
            return "CreditCardNumberError";
        }

        string ccStartList;
        string ccLengthList;

        if (creditCardType == CREDITCARDTYPE_MasterCard)
        {
            ccStartList = "51,52,53,54,55";
            ccLengthList = "16";
        }
        else if (creditCardType == CREDITCARDTYPE_Visa)
        {
            ccStartList = "4";
            ccLengthList = "13,16";
        }
        else if (creditCardType == CREDITCARDTYPE_Amex)
        {
            ccStartList = "34,37";
            ccLengthList = "15";
        }
        else if (creditCardType == CREDITCARDTYPE_Discover)
        {
            ccStartList = "6011";
            ccLengthList = "16";
        }
        else if (creditCardType == CREDITCARDTYPE_Diners)
        {
            ccStartList = "300,301,302,303,304,305,36,38";
            ccLengthList = "14";
        }
        else
        {
            // enRouteCard
            ccStartList = "2014,2149";
            ccLengthList = "15";
            // JCBCard
            ccStartList += ",3088,3096,3112,3158,3337,3528";
            ccLengthList += ",16";
            // JCBCard
            ccStartList += ",2131,1800";
            ccLengthList += ",15";
        }

        // Clean up the number.
        var ccNumber = CheckNumeric(creditCardNumber);

        // Check length.
        var ccLength = ccNumber.Length;
        var ccLengthOk = false;
        foreach (var token in ccLengthList.Split(','))
        {
            if (int.TryParse(token, out var length) && ccLength == length)
            {
                ccLengthOk = true;
                break;
            }
        }

        if (!ccLengthOk)
        {
            Log.Fine("validateCreditCardNumber Length=" + ccLength + " <> " + ccLengthList);
            return "CreditCardNumberError";
        }

        // Check start digits.
        var ccIdentified = false;
        foreach (var token in ccStartList.Split(','))
        {
            if (ccNumber.StartsWith(token, StringComparison.Ordinal))
            {
                ccIdentified = true;
                break;
            }
        }

        if (!ccIdentified)
        {
            Log.Fine("validateCreditCardNumber Type=" + creditCardType + " <> " + ccStartList);
        }

        var check = ValidateCreditCardNumber(ccNumber);
        if (check.Length != 0)
        {
            return check;
        }

        if (!ccIdentified)
        {
            return "CreditCardNumberProblem?";
        }

        return "";
    }

    /// <summary>Validates a card verification value.</summary>
    public static string ValidateCreditCardVV(string? creditCardVV)
    {
        if (creditCardVV is null)
        {
            return "";
        }

        var length = CheckNumeric(creditCardVV).Length;
        if (length is 3 or 4)
        {
            return "";
        }

        if (int.TryParse(creditCardVV, out _))
        {
            return "";
        }

        Log.Fine("validateCreditCardVV - length=" + length);
        return "CreditCardVVError";
    }

    /// <summary>Validates a card verification value against its card type.</summary>
    public static string ValidateCreditCardVV(string? creditCardVV, string? creditCardType)
    {
        // No data.
        if (string.IsNullOrEmpty(creditCardVV) || string.IsNullOrEmpty(creditCardType))
        {
            return "";
        }

        var length = CheckNumeric(creditCardVV).Length;

        // Amex = 4 digits.
        if (creditCardType == CREDITCARDTYPE_Amex)
        {
            if (length == 4 && int.TryParse(creditCardVV, out _))
            {
                return "";
            }

            Log.Fine("validateCreditCardVV(4) CC=" + creditCardType + ", length=" + length);
            return "CreditCardVVError";
        }

        // Visa & MasterCard - 3 digits.
        if (creditCardType is CREDITCARDTYPE_Visa or CREDITCARDTYPE_MasterCard)
        {
            if (length == 3 && int.TryParse(creditCardVV, out _))
            {
                return "";
            }

            Log.Fine("validateCreditCardVV(3) CC=" + creditCardType + ", length=" + length);
            return "CreditCardVVError";
        }

        // Other.
        return "";
    }

    /// <summary>Validates a bank routing number.</summary>
    public static string ValidateRoutingNo(string? routingNo)
        => CheckNumeric(routingNo).Length > 0 ? "" : "PaymentBankRoutingNotValid";

    /// <summary>Validates a bank account number.</summary>
    public static string ValidateAccountNo(string? accountNo)
        => CheckNumeric(accountNo).Length > 0 ? "" : "PaymentBankAccountNotValid";

    /// <summary>Validates a check number.</summary>
    public static string ValidateCheckNo(string? checkNo)
        => CheckNumeric(checkNo).Length > 0 ? "" : "PaymentBankCheckNotValid";

    /// <summary>Returns only the digits of <paramref name="data"/>, ignoring the rest.</summary>
    public static string CheckNumeric(string? data)
    {
        if (string.IsNullOrEmpty(data))
        {
            return "";
        }

        var sb = new StringBuilder();
        foreach (var c in data!)
        {
            if (char.IsDigit(c))
            {
                sb.Append(c);
            }
        }

        return sb.ToString();
    }
}
