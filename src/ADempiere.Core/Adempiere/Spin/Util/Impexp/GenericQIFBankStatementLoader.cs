using Compiere.Model;

namespace Adempiere.Spin.Util.Impexp;

/// <summary>
/// Loads and parses data from a generic QIF file.
/// Port of <c>org.spin.util.impexp.GenericQIFBankStatementLoader</c> (31 Java lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port. Language mappings: Java's <c>final class</c> becomes <see langword="sealed"/>;
/// <c>getBankTransactionInstance()</c> keeps its Java role as the
/// <see cref="BankStatementHandler.GetBankTransactionInstance"/> override returning a new
/// <see cref="GenericQIFBankTransaction"/>.</para>
/// </remarks>
public sealed class GenericQIFBankStatementLoader : BankStatementHandler
{
    /// <inheritdoc />
    protected override BankTransactionAbstract GetBankTransactionInstance()
        => new GenericQIFBankTransaction();
}
