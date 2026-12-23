namespace Compiere.Model;

/// <summary>
/// Common data contract of a bank-statement transaction line.
/// Port of <c>org.compiere.model.TrxDataInterface</c>.
/// </summary>
public interface TrxDataInterface
{
    /// <summary>The transaction date.</summary>
    DateTime? GetTrxDate();

    /// <summary>The value date.</summary>
    DateTime? GetValueDate();

    /// <summary>The statement date.</summary>
    DateTime? GetStatementDate();

    /// <summary>The amount.</summary>
    decimal? GetAmount();

    /// <summary>The payee account number.</summary>
    string? GetPayeeAccountNo();

    /// <summary>The payee name.</summary>
    string? GetPayeeName();

    /// <summary>The payee description.</summary>
    string? GetPayeeDescription();

    /// <summary>The memo.</summary>
    string? GetMemo();

    /// <summary>The transaction type.</summary>
    string? GetTrxType();

    /// <summary>The transaction code.</summary>
    string? GetTrxCode();

    /// <summary>The check number.</summary>
    string? GetCheckNo();

    /// <summary>The reference number.</summary>
    string? GetReferenceNo();

    /// <summary>The currency.</summary>
    string? GetCurrency();
}
