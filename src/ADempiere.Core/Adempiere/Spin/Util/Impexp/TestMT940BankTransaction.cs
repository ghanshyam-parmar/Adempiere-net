using Compiere.Util;

namespace Adempiere.Spin.Util.Impexp;

/// <summary>
/// Parses String line from file to values of transaction (MT940 test/statement variant).
/// Port of <c>org.spin.util.impexp.TestMT940BankTransaction</c> (153 Java lines).
/// </summary>
/// <remarks>
/// <para>
/// Line-for-line port of the Java class extending <see cref="MT940BankTransaction"/>. The MT940 field grammar
/// documented by the Java header (n / a / c / x / d and the 35x, 3!a, 2n, 4*35x notations) is unchanged.
/// </para>
/// <para><b>Java → C# substitutions</b> (house rules): <c>java.math.BigDecimal</c> → <see cref="decimal"/>?;
/// <c>java.util.Date</c> → <see cref="DateTime"/>?; <c>Util.isEmpty</c> →
/// <c>global::Compiere.Util.Util.IsEmpty</c>; <c>throws ParseException</c> has no C# counterpart (the ported
/// <see cref="BankTransactionAbstract"/> helpers return <see langword="null"/> instead of throwing).</para>
/// <para>Inherited helpers used (declared in <see cref="BankTransactionAbstract"/>): <c>AddValue</c> →
/// <see cref="BankTransactionAbstract.AddValue"/>, <c>SubString</c> → <see cref="BankTransactionAbstract.SubString"/>,
/// <c>GetNumber(char, string?, string?)</c> and <c>GetDate(string?, string?)</c> keep their Java names.</para>
/// </remarks>
public class TestMT940BankTransaction : MT940BankTransaction
{
    /// <summary>
    /// Sets the value of one collector line by splitting it into its sub-fields.
    /// </summary>
    /// <param name="key">Collector tag (one of <see cref="MT940BankTransaction.TAGS"/>).</param>
    /// <param name="value">The line content after the tag.</param>
    protected override void SetValue(string key, string? value)
    {
        if (HEAD_STATEMENT_DATE.Equals(key, StringComparison.Ordinal))
        {
            //	Statement Date
            AddValue(HEAD_STATEMENT_DATE, GetDate("ddMMyy", SubString(value, 1, 6)));
        }
        else if (HEAD_IBAN.Equals(key, StringComparison.Ordinal))
        {
            AddValue(key, value);
        }
        else if (HEAD_STATEMENT_NUMBER.Equals(key, StringComparison.Ordinal))
        {
            AddValue(key, GetNumber('.', "#####", value));
        }
        else if (HEAD_ACCOUNT_OWNER_NAME.Equals(key, StringComparison.Ordinal))
        {
            AddValue(key, SubString(value, 0, 35));
        }
        else if (HEAD_ACCOUNT_NAME.Equals(key, StringComparison.Ordinal))
        {
            AddValue(key, SubString(value, 0, 35));
        }
        else if (HEAD_OPENING_BALANCE.Equals(key, StringComparison.Ordinal))
        {
            var index = 0;
            //	Type
            AddValue(HEAD_OPENING_BALANCE_Type, SubString(value, index, index += 1));
            //	Date
            AddValue(HEAD_OPENING_BALANCE_Date, GetDate("yyMMdd", SubString(value, index, index += 6)));
            //	Currency
            AddValue(HEAD_OPENING_BALANCE_Currency, SubString(value, index, index += 3));
            //	Amount
            AddValue(HEAD_OPENING_BALANCE_Amount,
                GetNumber(',', "########.##", SubString(value, index, value!.Length)));
        }
        else if (LINE_TRANSACTION.Equals(key, StringComparison.Ordinal))
        {
            var index = 0;
            //	Date
            AddValue(LINE_TRANSACTION_Value_Date, GetDate("yyMMdd", SubString(value, index, index += 6)));
            //	Booking Date
            AddValue(LINE_TRANSACTION_Booking_Date, GetDate("MMdd", SubString(value, index, index += 4)));
            //	Type
            var trxType = SubString(value, index, index += 1);
            AddValue(LINE_TRANSACTION_Type, trxType);
            //	Currency
            //	addValue(LINE_TRANSACTION_Currency_Char, subString(value, index, index += 1));
            //	Amount
            var nm = value!.IndexOf(LINE_TRANSACTION_NMSCNONREF, StringComparison.Ordinal);
            var amount = GetNumber(',', "########.##", SubString(value, index, nm));
            if (!global::Compiere.Util.Util.IsEmpty(trxType)
                && trxType!.Equals(DEBT, StringComparison.Ordinal)
                && amount != 0m)
            {
                amount = -amount;
            }

            AddValue(LINE_TRANSACTION_Amount, amount);
            //	Add Transaction number
            AddValue(LINE_TRANSACTION_DETAIL_Reference_Number,
                SubString(value, nm + LINE_TRANSACTION_NMSCNONREF.Length, value.Length));
        }
        else if (LINE_BOOKING_TIME.Equals(key, StringComparison.Ordinal))
        {
            //	Booking Time
            AddValue(LINE_BOOKING_TIME, GetDate("hhmm", SubString(value, 0, 4)));
        }
        else if (LINE_TRANSACTION_DETAIL.Equals(key, StringComparison.Ordinal))
        {
            var index = 0;
            //	Transaction Code
            AddValue(LINE_TRANSACTION_DETAIL_Transaction_Code, SubString(value, index, index += 3));
            //	Transaction Title
            AddValue(LINE_TRANSACTION_DETAIL_Transaction_Title, SubString(value, index += 3, index += 40));
            //	Reconciliation Code
            AddValue(LINE_TRANSACTION_DETAIL_Reconciliation_Code, SubString(value, index += 1, index += 6));
            //	Transaction Title 1
            AddValue(LINE_TRANSACTION_DETAIL_Transaction_Title1, SubString(value, index += 3, index + 13));
            //	Reconciliation Code 1
            AddValue(LINE_TRANSACTION_DETAIL_Reconciliation_Code1, SubString(value, index += 9, index += 4));
        }
        else if (LINE_CLOSING_BALANCE.Equals(key, StringComparison.Ordinal))
        {
            var index = 0;
            //	Transaction Type
            AddValue(LINE_CLOSING_BALANCE_Type, SubString(value, index, index += 1));
            //	Date
            AddValue(LINE_CLOSING_BALANCE_Date, GetDate("yyMMdd", SubString(value, index, index += 6)));
            //	Currency
            AddValue(LINE_CLOSING_BALANCE_Currency, SubString(value, index, index += 3));
            //	Amount
            AddValue(LINE_CLOSING_BALANCE_Amount,
                GetNumber(',', "########.##", SubString(value, index, value!.Length)));
        }
        else if (LINE_AVAILABLE_BALANCE.Equals(key, StringComparison.Ordinal))
        {
            var index = 0;
            //	Transaction Type
            AddValue(LINE_AVAILABLE_BALANCE_Type, SubString(value, index, index += 1));
            //	Date
            AddValue(LINE_AVAILABLE_BALANCE_Date, GetDate("yyMMdd", SubString(value, index, index += 6)));
            //	Currency
            AddValue(LINE_AVAILABLE_BALANCE_Currency, SubString(value, index, index += 3));
            //	Amount
            AddValue(LINE_AVAILABLE_BALANCE_Amount,
                GetNumber(',', "########.##", SubString(value, index, value!.Length)));
        }
        else if (LINE_TYPE_ADDITIONAL_INFORMATION.Equals(key, StringComparison.Ordinal))
        {
            AddValue(LINE_TYPE_ADDITIONAL_INFORMATION, SubString(value, 0, 65));
        }
    }
}
