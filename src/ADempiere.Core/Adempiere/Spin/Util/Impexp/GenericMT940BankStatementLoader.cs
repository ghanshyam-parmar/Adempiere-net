using Compiere.Model;

namespace Adempiere.Spin.Util.Impexp;

/// <summary>
/// Bank-statement loader that parses MT940 lines through the MT940 transaction parser.
/// Port of <c>org.spin.util.impexp.GenericMT940BankStatementLoader</c> (30 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Spin\Staging</c> (staging folders are excluded from compilation);
/// Java package <c>org.spin.util.impexp</c> -&gt; C# namespace <see cref="Adempiere.Spin.Util.Impexp"/>.</para>
/// <para>Line-for-line port. Language mappings: Java's <c>final class</c> becomes <see langword="sealed"/>;
/// <c>getBankTransactionInstance()</c> keeps its Java role as the
/// <see cref="BankStatementHandler.GetBankTransactionInstance"/> override, and Java's file-local base
/// <c>BankStatementHandler</c> is the ported <see cref="BankStatementHandler"/> (whose default instance is the QIF
/// parser). Nothing else is declared: the class only selects the MT940 format for the inherited read loop.</para>
/// <para><b>Missing class (documented gap)</b>: <c>org.spin.util.impexp.TestMT940BankTransaction</c> (153 Java lines,
/// the MT940 variant that overrides <c>setValue</c> to split the Polish statement sub-fields) is not ported, so the
/// override below is a forward reference to its future port - the same construction
/// <see cref="GenericQIFBankStatementLoader"/> performs with the already ported
/// <see cref="Compiere.Model.GenericQIFBankTransaction"/>. No substitute parser is invented: the return type
/// <see cref="BankTransactionAbstract"/> is ported, and this file compiles unchanged once
/// <c>TestMT940BankTransaction</c> lands in <c>Adempiere.Spin.Util.Impexp</c>. The production parser
/// <see cref="MT940BankTransaction"/> is ported but is the base of the missing variant, not a replacement for it.</para>
/// </remarks>
public sealed class GenericMT940BankStatementLoader : BankStatementHandler
{
    /// <inheritdoc />
    protected override BankTransactionAbstract GetBankTransactionInstance()
        => new TestMT940BankTransaction();
}
