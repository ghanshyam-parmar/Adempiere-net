using System.Globalization;

namespace Compiere.Model;

/// <summary>
/// Generic QIF bank transaction parser (US locale, <c>dd/MM/yyyy</c> dates).
/// Port of <c>org.com.adaxa.bankstatement.GenericQIFBankTransaction</c>.
/// </summary>
public class GenericQIFBankTransaction : QIFBankTransaction
{
    /// <summary>Creates a generic bank QIF parser.</summary>
    public GenericQIFBankTransaction() => SetFileType(HEAD_TYPE_Bank);

    /// <inheritdoc />
    public override CultureInfo GetLocale() => CultureInfo.InvariantCulture;

    /// <inheritdoc />
    public override string? GetDatePattern() => "dd/MM/yyyy";

    /// <inheritdoc />
    public override string? GetDecimalSeparator() => ".";

    /// <inheritdoc />
    protected override string? ProcessValue(string? value)
        => value is null
            ? null
            : System.Text.RegularExpressions.Regex.Replace(value,
                "[\\t+^:&áàäéèëíìïóòöúùüñÁÀÄÉÈËÍÌÏÓÒÖÚÙÜÑçÇ$]", "");

    /// <inheritdoc />
    public override string? GetDecimalPattern() => "###,###,###,###,###,###,###.########";

    /// <inheritdoc />
    public override bool IsCompleteData() => true;

    /// <inheritdoc />
    public override string? GetPayeeName() => null;

    /// <inheritdoc />
    public override string? GetPayeeDescription() => null;
}
