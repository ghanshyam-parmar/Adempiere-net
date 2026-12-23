using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// QIF (Quicken Interchange Format) bank statement transaction parser.
/// Port of <c>org.com.adaxa.bankstatement.QIFBankTransaction</c>.
/// </summary>
/// <remarks>
/// Java returns <c>java.util.Locale</c> from <see cref="GetLocale"/>; the port uses
/// <see cref="System.Globalization.CultureInfo"/>.
/// </remarks>
public abstract class QIFBankTransaction : BankTransactionAbstract
{
    /// <summary>File start marker.</summary>
    public const string FILE_START = "!Type:";

    /// <summary>End-of-transaction marker.</summary>
    public const string END_LINE = "^";

    /// <summary>Header type: cash.</summary>
    public const string HEAD_TYPE_Cash = "Cash";

    /// <summary>Header type: bank.</summary>
    public const string HEAD_TYPE_Bank = "Bank";

    /// <summary>Header type: credit card.</summary>
    public const string HEAD_TYPE_CCard = "CCard";

    /// <summary>Header type: investment.</summary>
    public const string HEAD_TYPE_Invst = "Invst";

    /// <summary>Header type: other assets.</summary>
    public const string HEAD_TYPE_Oth_A = "Oth A";

    /// <summary>Header type: other liabilities.</summary>
    public const string HEAD_TYPE_Oth_L = "Oth L";

    /// <summary>Header type: invoice.</summary>
    public const string HEAD_TYPE_Invoice = "Invoice";

    /// <summary>Line type: date.</summary>
    public const string LINE_TYPE_All_Date = "D";

    /// <summary>Line type: amount.</summary>
    public const string LINE_TYPE_All_Amount = "T";

    /// <summary>Line type: amount (uncleared).</summary>
    public const string LINE_TYPE_All_Amount_U = "U";

    /// <summary>Line type: memo.</summary>
    public const string LINE_TYPE_All_Memo = "M";

    /// <summary>Line type: cleared status.</summary>
    public const string LINE_TYPE_All_Cleared_Status = "C";

    /// <summary>Line type: check number.</summary>
    public const string LINE_TYPE_Banking_Check_Number = "N";

    /// <summary>Line type: payee.</summary>
    public const string LINE_TYPE_Banking_Payee = "P";

    /// <summary>Line type: payee address.</summary>
    public const string LINE_TYPE_Banking_Payee_Address = "A";

    /// <summary>Line type: category.</summary>
    public const string LINE_TYPE_Banking_Category = "L";

    /// <summary>Line type: flag.</summary>
    public const string LINE_TYPE_Banking_Flag = "F";

    /// <summary>Line type: split category.</summary>
    public const string LINE_TYPE_Splits_Category = "S";

    /// <summary>Line type: split memo.</summary>
    public const string LINE_TYPE_Splits_Memo = "E";

    /// <summary>Line type: split amount.</summary>
    public const string LINE_TYPE_Splits_Amount = "$";

    /// <summary>Line type: split percentage.</summary>
    public const string LINE_TYPE_Splits_Percentage = "%";

    /// <summary>Line type: investment action.</summary>
    public const string LINE_TYPE_Investment_Action = "N";

    /// <summary>Line type: investment name.</summary>
    public const string LINE_TYPE_Investment_Name = "Y";

    /// <summary>Line type: investment price.</summary>
    public const string LINE_TYPE_Investment_Price = "I";

    /// <summary>Line type: investment quantity.</summary>
    public const string LINE_TYPE_Investment_Quantity = "Q";

    /// <summary>Line type: investment commission.</summary>
    public const string LINE_TYPE_Investment_Commission = "O";

    /// <summary>Line type: investment amount.</summary>
    public const string LINE_TYPE_Investment_Amount = "$";

    /// <summary>Line type: budgeted categories.</summary>
    public const string LINE_TYPE_Categories_Budgeted = "B";

    /// <summary>Line type: invoices extended data.</summary>
    public const string LINE_TYPE_Invoices_Extended_Data = "X";

    /// <summary>Line type: invoices ship-to.</summary>
    public const string LINE_TYPE_Invoices_Ship_To = "XA";

    /// <summary>Line type: invoice transaction type.</summary>
    public const string LINE_TYPE_Invoices_Trx_Type = "XI";

    /// <summary>Line type: invoice due date.</summary>
    public const string LINE_TYPE_Invoices_Due_Date = "XE";

    /// <summary>Line type: invoice tax account.</summary>
    public const string LINE_TYPE_Invoices_Tax_Account = "XC";

    /// <summary>Line type: invoice tax rate.</summary>
    public const string LINE_TYPE_Invoices_Tax_Rate = "XR";

    /// <summary>Line type: invoice tax amount.</summary>
    public const string LINE_TYPE_Invoices_Tax_Amount = "XT";

    /// <summary>Line type: invoice line description.</summary>
    public const string LINE_TYPE_Invoices_Line_Item_Description = "XS";

    /// <summary>Line type: invoice line category.</summary>
    public const string LINE_TYPE_Invoices_Line_Item_Category = "XN";

    /// <summary>Line type: invoice line quantity.</summary>
    public const string LINE_TYPE_Invoices_Line_Item_Quantity = "X#";

    /// <summary>Line type: invoice line price.</summary>
    public const string LINE_TYPE_Invoices_Line_Item_Price = "X$";

    /// <summary>Line type: invoice line taxable flag.</summary>
    public const string LINE_TYPE_Invoices_Line_Item_Taxable = "XF";

    /// <summary>Amount line prefixes.</summary>
    public static readonly string[] TYPE_AMOUNT =
    [
        LINE_TYPE_All_Amount,
        LINE_TYPE_All_Amount_U,
        LINE_TYPE_Splits_Amount,
        LINE_TYPE_Splits_Percentage,
        LINE_TYPE_Investment_Price,
        LINE_TYPE_Investment_Quantity,
        LINE_TYPE_Investment_Commission,
        LINE_TYPE_Investment_Amount,
        LINE_TYPE_Categories_Budgeted,
        LINE_TYPE_Invoices_Tax_Rate,
        LINE_TYPE_Invoices_Tax_Amount,
        LINE_TYPE_Invoices_Line_Item_Quantity,
        LINE_TYPE_Invoices_Line_Item_Price,
        LINE_TYPE_Invoices_Line_Item_Taxable
    ];

    /// <summary>Date line prefixes.</summary>
    public static readonly string[] TYPE_DATE =
    [
        LINE_TYPE_All_Date,
        LINE_TYPE_Invoices_Due_Date
    ];

    /// <summary>String line prefixes.</summary>
    public static readonly string[] TYPE_STRING =
    [
        LINE_TYPE_All_Memo,
        LINE_TYPE_All_Cleared_Status,
        LINE_TYPE_Banking_Check_Number,
        LINE_TYPE_Banking_Payee,
        LINE_TYPE_Banking_Payee_Address,
        LINE_TYPE_Banking_Category,
        LINE_TYPE_Banking_Flag,
        LINE_TYPE_Splits_Category,
        LINE_TYPE_Splits_Memo,
        LINE_TYPE_Investment_Action,
        LINE_TYPE_Investment_Name,
        LINE_TYPE_Invoices_Extended_Data,
        LINE_TYPE_Invoices_Ship_To,
        LINE_TYPE_Invoices_Trx_Type,
        LINE_TYPE_Invoices_Tax_Account,
        LINE_TYPE_Invoices_Line_Item_Description,
        LINE_TYPE_Invoices_Line_Item_Category
    ];

    private string? type;

    /// <summary>The locale used by the parser.</summary>
    public abstract System.Globalization.CultureInfo GetLocale();

    /// <summary>The date pattern.</summary>
    public abstract string? GetDatePattern();

    /// <summary>The decimal pattern.</summary>
    public abstract string? GetDecimalPattern();

    /// <summary>The decimal separator.</summary>
    public abstract string? GetDecimalSeparator();

    /// <summary>Parses a QIF line into the value map.</summary>
    public override void ParseLine(string? line)
    {
        line = ProcessValue(line);
        if (Compiere.Util.Util.IsEmpty(line))
        {
            return;
        }

        var index = 0;
        if (line!.StartsWith(FILE_START, StringComparison.Ordinal) && type is not null)
        {
            index = line.IndexOf(FILE_START, StringComparison.Ordinal) + FILE_START.Length;
            SetFileType(line[index..]);
            return;
        }

        // For amount.
        foreach (var prefix in TYPE_AMOUNT)
        {
            if (!line.StartsWith(prefix, StringComparison.Ordinal))
            {
                continue;
            }

            index = line.IndexOf(prefix, StringComparison.Ordinal) + prefix.Length;
            AddValue(prefix, GetNumber(GetDecimalSeparator()![0], GetDecimalPattern(), line[index..]));
            return;
        }

        // For date.
        foreach (var prefix in TYPE_DATE)
        {
            if (!line.StartsWith(prefix, StringComparison.Ordinal))
            {
                continue;
            }

            index = line.IndexOf(prefix, StringComparison.Ordinal) + prefix.Length;
            AddValue(prefix, GetDate(GetDatePattern(), line[index..]));
            return;
        }

        // For all.
        foreach (var prefix in TYPE_STRING)
        {
            if (!line.StartsWith(prefix, StringComparison.Ordinal))
            {
                continue;
            }

            index = line.IndexOf(prefix, StringComparison.Ordinal) + prefix.Length;
            AddValue(prefix, line[index..]);
            return;
        }
    }

    /// <summary>Whether the line ends a transaction.</summary>
    public override bool IsEndTransactionLine(string? line)
        => !Compiere.Util.Util.IsEmpty(line) && line!.Trim().StartsWith(END_LINE, StringComparison.Ordinal);

    /// <summary>Sets the file type.</summary>
    protected void SetFileType(string? value) => type = value;

    /// <summary>The file type.</summary>
    protected string? GetFileType() => type;

    /// <summary>The transaction date.</summary>
    public override DateTime? GetTrxDate() => GetDate(LINE_TYPE_All_Date);

    /// <summary>The amount.</summary>
    public override decimal? GetAmount() => GetNumber(LINE_TYPE_All_Amount);

    /// <summary>The payee account number.</summary>
    public override string? GetPayeeAccountNo() => GetString(LINE_TYPE_Banking_Payee);

    /// <summary>The memo.</summary>
    public override string? GetMemo() => GetString(LINE_TYPE_All_Memo);

    /// <summary>The transaction type.</summary>
    public override string? GetTrxType() => GetString(LINE_TYPE_Banking_Category);

    /// <summary>The check number.</summary>
    public override string? GetCheckNo() => GetReferenceNo();

    /// <summary>The reference number.</summary>
    public override string? GetReferenceNo() => GetString(LINE_TYPE_Banking_Check_Number);


    /// <summary>The value date.</summary>
    public override DateTime? GetValueDate() => GetDate(LINE_TYPE_All_Date);

    /// <summary>The statement date.</summary>
    public override DateTime? GetStatementDate() => GetDate(LINE_TYPE_All_Date);

    /// <summary>The currency (not provided by QIF).</summary>
    public override string? GetCurrency() => null;

    /// <summary>The transaction code.</summary>
    public override string? GetTrxCode() => GetString(LINE_TYPE_Banking_Category);
}
