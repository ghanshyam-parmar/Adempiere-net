using System.Text.RegularExpressions;
using Compiere.Model;

namespace Adempiere.Spin.Util;

/// <summary>
/// Parser for one SWIFT MT940 bank-statement transaction: every <c>:nn:</c> collector line is split into its
/// sub-fields and stored in the value map of the base parser.
/// Port of <c>org.spin.util.impexp.MT940BankTransaction</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><c>java.math.BigDecimal</c> → <see cref="decimal"/>; <c>java.sql.Timestamp</c> → <see cref="DateTime"/>;
/// <c>java.lang.String</c> → <see cref="string"/>.</item>
/// <item><b>Base class location</b>: Java <c>org.spin.util.impexp.BankTransactionAbstract</c> is already ported
/// line-for-line as <see cref="Compiere.Model.BankTransactionAbstract"/> (with
/// <see cref="Compiere.Model.TrxDataInterface"/>); this parser derives from that port instead of duplicating it.
/// The Java helper names are therefore the ported Pascal-case members: <c>addValue</c> → <see cref="AddValue"/>,
/// <c>subString</c> → <see cref="SubString"/>, <c>getNumber</c> → <see cref="GetNumber"/>, <c>getDate</c> →
/// <see cref="GetDate"/>, <c>getString</c> → <see cref="GetString"/>, <c>processValue</c> →
/// <see cref="ProcessValue(string?)"/>.</item>
/// <item><c>java.text.ParseException</c> does not exist in the port: the base helpers (ported from the Java
/// helpers of the same names) return <see langword="null"/> / <c>0m</c> instead of throwing, so
/// <c>parseLine</c> and <c>setValue</c> no longer declare <c>throws</c>. Java's own
/// <c>parseLine(String)</c> declares a checked exception but never throws it (the overridden body only calls
/// <c>processValue</c> and <c>setValue</c>, and <c>setValue</c> only throws on unparseable dates/amounts).</item>
/// <item><c>String.replaceAll(String, String)</c> → <see cref="Regex.Replace(string, string)"/> with the identical
/// character class; the accented characters are written as <c>\uXXXX</c> escapes so the source file stays ASCII (the
/// Java file carries them literally).</item>
/// <item><c>getDate("hhmm", …)</c>: Java's <c>SimpleDateFormat("hhmm")</c> parses a 12-hour clock without an AM/PM
/// designator and therefore always resolves to AM. The port keeps the <c>"hhmm"</c> pattern; .NET's exact parser
/// defaults a missing designator to AM as well, so the stored value is the same.</item>
/// <item><c>getAmount()</c> declares <see cref="decimal"/>? in the ported base (<c>BigDecimal</c> is nullable in
/// the port) although Java's method is non-null; <c>getNumber</c> still answers <c>0m</c> for an absent key, so no
/// caller observes the difference.</item>
/// </list>
/// </remarks>
/// <seealso href="https://github.com/adempiere/adempiere/issues/1701"/>
public class MT940BankTransaction : BankTransactionAbstract
{
    /// <summary>Timestamp of report generation in format DDDHHMM, where DDD is number of day in year and HHMM time.</summary>
    public const string HEAD_STATEMENT_DATE = ":20:";

    /// <summary>Account number in IBAN form.</summary>
    public const string HEAD_IBAN = ":25:";

    /// <summary>Statement number.</summary>
    public const string HEAD_STATEMENT_NUMBER = ":25C:";

    /// <summary>Account owner name.</summary>
    public const string HEAD_ACCOUNT_OWNER_NAME = ":NS:22";

    /// <summary>Account name.</summary>
    public const string HEAD_ACCOUNT_NAME = ":NS:23";

    /// <summary>Opening balance.</summary>
    public const string HEAD_OPENING_BALANCE = ":60F:";

    /// <summary>Sub fields.</summary>

    /// <summary>Debit/Credit indicator [1!a] C = credit (credit balance) D = debit (debit balance).</summary>
    public const string HEAD_OPENING_BALANCE_Type = HEAD_OPENING_BALANCE + "T|ype";

    /// <summary>Date [YYMMDD].</summary>
    public const string HEAD_OPENING_BALANCE_Date = HEAD_OPENING_BALANCE + "|Date";

    /// <summary>Currency [3!a].</summary>
    public const string HEAD_OPENING_BALANCE_Currency = HEAD_OPENING_BALANCE + "|Currency";

    /// <summary>Amount [15d].</summary>
    public const string HEAD_OPENING_BALANCE_Amount = HEAD_OPENING_BALANCE + "|Amount";

    /// <summary>Transaction line.</summary>
    public const string LINE_TRANSACTION = ":61:";

    /// <summary>Sub fields.</summary>

    /// <summary>Value Date [YYMMDD].</summary>
    public const string LINE_TRANSACTION_Value_Date = LINE_TRANSACTION + "|ValueDate";

    /// <summary>Value Date [MMDD].</summary>
    public const string LINE_TRANSACTION_Booking_Date = LINE_TRANSACTION + "|BookingDate";

    /// <summary>Debit/Credit indicator [1!a] C = credit D = debit.</summary>
    public const string LINE_TRANSACTION_Type = LINE_TRANSACTION + "|Type";

    /// <summary>3rd character of the currency code [1!a] 3rd character of the currency code (N for PLN).</summary>
    public const string LINE_TRANSACTION_Currency_Char = LINE_TRANSACTION + "|CurrencyChar";

    /// <summary>Transaction amount [15d].</summary>
    public const string LINE_TRANSACTION_Amount = LINE_TRANSACTION + "|Amount";

    /// <summary>Fixed value field NTRFNONREF// [Always value NTRFNONREF//].</summary>
    public const string LINE_TRANSACTION_Fixed_Value = LINE_TRANSACTION + "|FixedValue";

    /// <summary>Fixed Value.</summary>
    public const string LINE_TRANSACTION_NMSCNONREF = "NMSCNONREF//";

    /// <summary>Booking Time [HHMM].</summary>
    public const string LINE_BOOKING_TIME = ":NS:19";

    /// <summary>Transaction Detail.</summary>
    public const string LINE_TRANSACTION_DETAIL = ":86:";

    /// <summary>Sub fields.</summary>

    /// <summary>Transaction code [3!n] Numerical transaction code. List of codes available in separate document. Transaction code enables automatical recognition of transaction type.</summary>
    public const string LINE_TRANSACTION_DETAIL_Transaction_Code = LINE_TRANSACTION_DETAIL + "|TransactionCode";

    /// <summary>Transaction type [35x] Transaction type (description).</summary>
    public const string LINE_TRANSACTION_DETAIL_Transaction_Type = LINE_TRANSACTION_DETAIL + "|TransactionType";

    /// <summary>Sequence number [35x] Sequential number of transaction on account.</summary>
    public const string LINE_TRANSACTION_DETAIL_Sequence_Number = LINE_TRANSACTION_DETAIL + "|SequenceNumber";

    /// <summary>Transaction title [35x].</summary>
    public const string LINE_TRANSACTION_DETAIL_Transaction_Title = LINE_TRANSACTION_DETAIL + "|TransactionTitle";

    /// <summary>Transaction title + Continuation [35x].</summary>
    public const string LINE_TRANSACTION_DETAIL_Transaction_Title1 = LINE_TRANSACTION_DETAIL + "|TransactionTitle1";

    /// <summary>Transaction title + Continuation [35x].</summary>
    public const string LINE_TRANSACTION_DETAIL_Transaction_Title2 = LINE_TRANSACTION_DETAIL + "|TransactionTitle2";

    /// <summary>Transaction title + Continuation [35x].</summary>
    public const string LINE_TRANSACTION_DETAIL_Transaction_Title3 = LINE_TRANSACTION_DETAIL + "|TransactionTitle3";

    /// <summary>Transaction title + Continuation [35x].</summary>
    public const string LINE_TRANSACTION_DETAIL_Transaction_Title4 = LINE_TRANSACTION_DETAIL + "|TransactionTitle4";

    /// <summary>Transaction title + Continuation [35x].</summary>
    public const string LINE_TRANSACTION_DETAIL_Transaction_Title5 = LINE_TRANSACTION_DETAIL + "|TransactionTitle5";

    /// <summary>Transaction title + Continuation [35x].</summary>
    public const string LINE_TRANSACTION_DETAIL_Transaction_Title6 = LINE_TRANSACTION_DETAIL + "|TransactionTitle6";

    /// <summary>Counterparty name and address [35x] Counterparty name and address.</summary>
    public const string LINE_TRANSACTION_DETAIL_Counterparty_Address = LINE_TRANSACTION_DETAIL + "|CounterpartyAddress";

    /// <summary>Counterparty name and address [35x] Counterparty name and address.</summary>
    public const string LINE_TRANSACTION_DETAIL_Counterparty_Address1 = LINE_TRANSACTION_DETAIL + "|CounterpartyAddress1";

    /// <summary>Counterparty name and address [35x] Counterparty name and address.</summary>
    public const string LINE_TRANSACTION_DETAIL_Counterparty_Address2 = LINE_TRANSACTION_DETAIL + "|CounterpartyAddress2";

    /// <summary>Technical field [10x] Technical field (no usage).</summary>
    public const string LINE_TRANSACTION_DETAIL_Technical_Field = LINE_TRANSACTION_DETAIL + "|TechnicalField";

    /// <summary>Technical field [10x] Technical field (no usage).</summary>
    public const string LINE_TRANSACTION_DETAIL_Technical_Field1 = LINE_TRANSACTION_DETAIL + "|TechnicalField1";

    /// <summary>Technical field [24x] Technical field (no usage).</summary>
    public const string LINE_TRANSACTION_DETAIL_Technical_Field2 = LINE_TRANSACTION_DETAIL + "|TechnicalField2";

    /// <summary>Technical field [27x] Technical field (no usage).</summary>
    public const string LINE_TRANSACTION_DETAIL_Technical_Field3 = LINE_TRANSACTION_DETAIL + "|TechnicalField3";

    /// <summary>Counterparty account [34x].</summary>
    public const string LINE_TRANSACTION_DETAIL_Counterparty_Account = LINE_TRANSACTION_DETAIL + "|CounterpartyAccount";

    /// <summary>Counterparty name and address - continuation [35x].</summary>
    public const string LINE_TRANSACTION_DETAIL_Counterparty_Account1 = LINE_TRANSACTION_DETAIL + "|CounterpartyAccount1";

    /// <summary>Reconciliation code (Annotations) [35x].</summary>
    public const string LINE_TRANSACTION_DETAIL_Reconciliation_Code = LINE_TRANSACTION_DETAIL + "|ReconciliationCode";

    /// <summary>Reconciliation code (Annotations) - continuation [35x].</summary>
    public const string LINE_TRANSACTION_DETAIL_Reconciliation_Code1 = LINE_TRANSACTION_DETAIL + "|ReconciliationCode1";

    /// <summary>Transaction reference number given by bank [35x].</summary>
    public const string LINE_TRANSACTION_DETAIL_Reference_Number = LINE_TRANSACTION_DETAIL + "|ReferenceNumber";

    /// <summary>Reconciliation code (Annotations) - continuation [35x].</summary>
    public const string LINE_TRANSACTION_DETAIL_Reconciliation_Code2 = LINE_TRANSACTION_DETAIL + "|ReferenceNumber1";

    /// <summary>Closing Balance.</summary>
    public const string LINE_CLOSING_BALANCE = ":62F:";

    /// <summary>Debit/Credit indicator [1!a] C = credit (credit balance) D = debit (debit balance).</summary>
    public const string LINE_CLOSING_BALANCE_Type = LINE_CLOSING_BALANCE + "|Type";

    /// <summary>Date [YYMMDD].</summary>
    public const string LINE_CLOSING_BALANCE_Date = LINE_CLOSING_BALANCE + "|Date";

    /// <summary>Currency [3!a].</summary>
    public const string LINE_CLOSING_BALANCE_Currency = LINE_CLOSING_BALANCE + "|Currency";

    /// <summary>Amount [15d].</summary>
    public const string LINE_CLOSING_BALANCE_Amount = LINE_CLOSING_BALANCE + "|Amount";

    /// <summary>Available Balance.</summary>
    public const string LINE_AVAILABLE_BALANCE = ":64:";

    /// <summary>Debit/Credit indicator [1!a] C = credit (credit balance) D = debit (debit balance).</summary>
    public const string LINE_AVAILABLE_BALANCE_Type = LINE_AVAILABLE_BALANCE + "|Type";

    /// <summary>Date [YYMMDD].</summary>
    public const string LINE_AVAILABLE_BALANCE_Date = LINE_AVAILABLE_BALANCE + "|Date";

    /// <summary>Currency [3!a].</summary>
    public const string LINE_AVAILABLE_BALANCE_Currency = LINE_AVAILABLE_BALANCE + "|Currency";

    /// <summary>Amount [15d].</summary>
    public const string LINE_AVAILABLE_BALANCE_Amount = LINE_AVAILABLE_BALANCE + "|Amount";

    /// <summary>Additional information [6*65x].</summary>
    public const string LINE_TYPE_ADDITIONAL_INFORMATION = ":86:";

    /// <summary>Debt Constant.</summary>
    public const string DEBT = "D";

    /// <summary>Credit Constant.</summary>
    public const string CREDIT = "C";

    /// <summary>Amount Type.</summary>
    public static readonly string[] TAGS =
    [
        HEAD_STATEMENT_DATE,
        HEAD_IBAN,
        HEAD_STATEMENT_NUMBER,
        HEAD_ACCOUNT_OWNER_NAME,
        HEAD_ACCOUNT_NAME,
        HEAD_OPENING_BALANCE,
        LINE_TRANSACTION,
        LINE_BOOKING_TIME,
        LINE_TRANSACTION_DETAIL,
        LINE_CLOSING_BALANCE,
        LINE_AVAILABLE_BALANCE,
        LINE_TYPE_ADDITIONAL_INFORMATION
    ];

    /// <summary>Parses one MT940 line into the sub-field values of the transaction.</summary>
    /// <param name="line">Raw statement line.</param>
    public override void ParseLine(string? line)
    {
        var processedLine = ProcessValue(line);
        if (Compiere.Util.Util.IsEmpty(processedLine))
        {
            return;
        }

        var statementLine = processedLine!;
        // For Amount.
        foreach (var prefix in TAGS)
        {
            if (!statementLine.StartsWith(prefix, StringComparison.Ordinal))
            {
                continue;
            }

            var index = statementLine.IndexOf(prefix, StringComparison.Ordinal) + prefix.Length;
            SetValue(prefix, statementLine[index..]);
            return;
        }
    }

    /// <summary>Sets the value of one collector line by splitting it into its sub-fields.</summary>
    /// <param name="key">Collector tag (one of <see cref="TAGS"/>).</param>
    /// <param name="value">The line content after the tag.</param>
    protected virtual void SetValue(string key, string? value)
    {
        if (HEAD_STATEMENT_DATE.Equals(key, StringComparison.Ordinal))
        {
            // The Java branch is empty (the statement date is never stored), preserved as-is.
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
            // Type
            AddValue(HEAD_OPENING_BALANCE_Type, SubString(value, index, index += 1));
            // Date
            AddValue(HEAD_OPENING_BALANCE_Date, GetDate("yyMMdd", SubString(value, index, index += 6)));
            // Currency
            AddValue(HEAD_OPENING_BALANCE_Currency, SubString(value, index, index += 3));
            // Amount
            AddValue(HEAD_OPENING_BALANCE_Amount,
                GetNumber(',', "########.##", SubString(value, index, value!.Length)));
        }
        else if (LINE_TRANSACTION.Equals(key, StringComparison.Ordinal))
        {
            var index = 0;
            // Date
            AddValue(LINE_TRANSACTION_Value_Date, GetDate("yyMMdd", SubString(value, index, index += 6)));
            // Booking Date
            AddValue(LINE_TRANSACTION_Booking_Date, GetDate("MMdd", SubString(value, index, index += 4)));
            // Type
            AddValue(LINE_TRANSACTION_Type, SubString(value, index, index += 1));
            // Currency
            // addValue(LINE_TRANSACTION_Currency_Char, subString(value, index, index += 1));
            // Amount
            AddValue(LINE_TRANSACTION_Amount,
                GetNumber(',', "########.##", SubString(value, index, index += 10)));
            // Add Transaction number
            AddValue(LINE_TRANSACTION_DETAIL_Reference_Number, SubString(value, index += 12, index += 11));
        }
        else if (LINE_BOOKING_TIME.Equals(key, StringComparison.Ordinal))
        {
            // Booking Time
            AddValue(LINE_BOOKING_TIME, GetDate("hhmm", SubString(value, 0, 4)));
        }
        else if (LINE_TRANSACTION_DETAIL.Equals(key, StringComparison.Ordinal))
        {
            var index = 0;
            // Transaction Code
            AddValue(LINE_TRANSACTION_DETAIL_Transaction_Code, SubString(value, index, index += 3));
            // Transaction Type
            AddValue(LINE_TRANSACTION_DETAIL_Transaction_Type, SubString(value, index, index += 1));
            // Transaction Number
            AddValue(LINE_TRANSACTION_DETAIL_Sequence_Number, SubString(value, index, index += 16));
            // Transaction Title
            AddValue(LINE_TRANSACTION_DETAIL_Transaction_Title, SubString(value, index += 3, index += 40));
            // Transaction Title 1
            AddValue(LINE_TRANSACTION_DETAIL_Transaction_Title1, SubString(value, index, index += 35));
            // Transaction Title 2
            AddValue(LINE_TRANSACTION_DETAIL_Transaction_Title2, SubString(value, index, index += 35));
            // Transaction Title 3
            AddValue(LINE_TRANSACTION_DETAIL_Transaction_Title3, SubString(value, index, index += 35));
            // Transaction Title 4
            AddValue(LINE_TRANSACTION_DETAIL_Transaction_Title4, SubString(value, index, index += 35));
            // Transaction Title 5
            AddValue(LINE_TRANSACTION_DETAIL_Transaction_Title5, SubString(value, index, index += 35));
            // Transaction Title 6
            AddValue(LINE_TRANSACTION_DETAIL_Transaction_Title6, SubString(value, index, index += 35));
            // Counterparty Address
            AddValue(LINE_TRANSACTION_DETAIL_Counterparty_Address, SubString(value, index, index += 35));
            // Counterparty Address 1
            AddValue(LINE_TRANSACTION_DETAIL_Counterparty_Address1, SubString(value, index, index += 35));
            // Counterparty Address 2
            AddValue(LINE_TRANSACTION_DETAIL_Counterparty_Address2, SubString(value, index, index += 35));
            // Technical Comment
            AddValue(LINE_TRANSACTION_DETAIL_Technical_Field, SubString(value, index, index += 10));
            // Technical Comment 1
            AddValue(LINE_TRANSACTION_DETAIL_Technical_Field1, SubString(value, index, index += 24));
            // Technical Comment 2
            AddValue(LINE_TRANSACTION_DETAIL_Technical_Field2, SubString(value, index, index += 27));
            // Technical Comment 3
            AddValue(LINE_TRANSACTION_DETAIL_Technical_Field3, SubString(value, index, index += 27));
            // Counterparty Account
            AddValue(LINE_TRANSACTION_DETAIL_Counterparty_Account, SubString(value, index, index += 34));
            // Counterparty Address
            AddValue(LINE_TRANSACTION_DETAIL_Counterparty_Address, SubString(value, index, index += 35));
            // Reconciliation Code
            AddValue(LINE_TRANSACTION_DETAIL_Reconciliation_Code, SubString(value, index, index += 35));
            // Reconciliation Code 1
            AddValue(LINE_TRANSACTION_DETAIL_Reconciliation_Code1, SubString(value, index, index += 35));
            // Reference number
            AddValue(LINE_TRANSACTION_DETAIL_Reference_Number, SubString(value, index, index += 35));
            // Reconciliation Code 2
            AddValue(LINE_TRANSACTION_DETAIL_Reconciliation_Code2, SubString(value, index, index += 35));
        }
        else if (LINE_CLOSING_BALANCE.Equals(key, StringComparison.Ordinal))
        {
            var index = 0;
            // Transaction Type
            AddValue(LINE_CLOSING_BALANCE_Type, SubString(value, index, index += 1));
            // Date
            AddValue(LINE_CLOSING_BALANCE_Date, GetDate("yyMMdd", SubString(value, index, index += 6)));
            // Currency
            AddValue(LINE_CLOSING_BALANCE_Currency, SubString(value, index, index += 3));
            // Amount
            AddValue(LINE_CLOSING_BALANCE_Amount,
                GetNumber(',', "########.##", SubString(value, index, value!.Length)));
        }
        else if (LINE_AVAILABLE_BALANCE.Equals(key, StringComparison.Ordinal))
        {
            var index = 0;
            // Transaction Type
            AddValue(LINE_AVAILABLE_BALANCE_Type, SubString(value, index, index += 1));
            // Date
            AddValue(LINE_AVAILABLE_BALANCE_Date, GetDate("yyMMdd", SubString(value, index, index += 6)));
            // Currency
            AddValue(LINE_AVAILABLE_BALANCE_Currency, SubString(value, index, index += 3));
            // Amount
            AddValue(LINE_AVAILABLE_BALANCE_Amount,
                GetNumber(',', "########.##", SubString(value, index, value!.Length)));
        }
        else if (LINE_TYPE_ADDITIONAL_INFORMATION.Equals(key, StringComparison.Ordinal))
        {
            AddValue(LINE_TYPE_ADDITIONAL_INFORMATION, SubString(value, 0, 65));
        }
    }

    /// <summary>Get Bank Transaction Date.</summary>
    public override DateTime? GetTrxDate() => GetDate(LINE_TRANSACTION_Value_Date);

    /// <summary>Get Amount of transaction.</summary>
    public override decimal? GetAmount() => GetNumber(LINE_TRANSACTION_Amount);

    /// <summary>Get Payee Account.</summary>
    public override string? GetPayeeAccountNo() => GetString(LINE_TRANSACTION_DETAIL_Counterparty_Account);

    /// <summary>Get Memo of Transaction.</summary>
    public override string? GetMemo() => GetString(LINE_TRANSACTION_DETAIL_Transaction_Title);

    /// <summary>Get Category.</summary>
    public override string? GetTrxType() => GetString(LINE_TRANSACTION_Type);

    /// <summary>Get Check Numbers.</summary>
    public override string? GetCheckNo() => GetString(LINE_TRANSACTION_DETAIL_Reference_Number);

    /// <summary>
    /// Process or change value for import. You can override it to replace special characters.
    /// </summary>
    /// <param name="value">Raw value.</param>
    protected override string? ProcessValue(string? value)
        => value is null
            ? null
            : Regex.Replace(value,
                "[\t+^&\u00e1\u00e0\u00e4\u00e9\u00e8\u00eb\u00ed\u00ec\u00ef\u00f3\u00f2\u00f6\u00fa\u00f9\u00f1"
                + "\u00c1\u00c0\u00c4\u00c9\u00c8\u00cb\u00cd\u00cc\u00cf\u00d3\u00d2\u00d6\u00da\u00d9\u00dc\u00d1"
                + "\u00e7\u00c7$><]", "");

    /// <inheritdoc />
    public override bool IsEndTransactionLine(string? line)
        => line is not null && line.StartsWith(LINE_TRANSACTION_DETAIL, StringComparison.Ordinal);

    /// <inheritdoc />
    public override bool IsCompleteData() => true;

    /// <inheritdoc />
    public override string? GetCurrency() => GetString(HEAD_OPENING_BALANCE_Currency);

    /// <inheritdoc />
    public override DateTime? GetValueDate() => GetDate(LINE_TRANSACTION_Value_Date);

    /// <inheritdoc />
    public override DateTime? GetStatementDate() => GetDate(HEAD_STATEMENT_DATE);

    /// <inheritdoc />
    public override string? GetReferenceNo() => GetString(LINE_TRANSACTION_DETAIL_Reference_Number);

    /// <inheritdoc />
    public override string? GetTrxCode() => GetString(LINE_TRANSACTION_DETAIL_Transaction_Code);

    /// <inheritdoc />
    public override string? GetPayeeName() => GetString(LINE_TRANSACTION_DETAIL_Counterparty_Address);

    /// <inheritdoc />
    public override string? GetPayeeDescription() => GetString(LINE_TRANSACTION_DETAIL_Counterparty_Address1);
}
