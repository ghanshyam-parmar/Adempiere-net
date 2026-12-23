using Adempiere.Core.Domains.Models;
using Compiere.Model;

namespace Compiere.Impexp;

/// <summary>
/// Bank statement matcher algorithm interface: a pluggable algorithm that finds the payment/invoice/business partner of a
/// bank statement line.
/// Port of <c>org.compiere.impexp.BankStatementMatcherInterface</c> (50 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere\Impexp\Staging</c> (staging folders are excluded from compilation);
/// Java package <c>org.compiere.impexp</c> → C# namespace <c>Compiere.Impexp</c>, so its eventual home is
/// <c>Compiere\Impexp\BankStatementMatcherInterface.cs</c> (next to <c>BankStatementLoaderInterface</c>).</para>
/// <para><b>Type substitutions</b>:</para>
/// <list type="bullet">
/// <item><c>org.compiere.model.MBankStatementLine</c> → <see cref="MBankStatementLine"/> (ported in
/// <c>Compiere.Model</c>); <c>org.adempiere.core.domains.models.X_I_BankStatement</c> →
/// <see cref="X_I_BankStatement"/> (ported generated row).</item>
/// <item><c>org.compiere.impexp.BankStatementMatchInfo</c> → <see cref="BankStatementMatchInfo"/> — the port placed the
/// class in <c>Compiere.Model</c> (Java <c>org.compiere.impexp.BankStatementMatchInfo</c>), hence both the
/// <c>using Compiere.Model</c> above and this namespace-qualified reference.</item>
/// <item><c>java.util.List&lt;Integer&gt;</c> → <see cref="List{T}"/> of <see cref="int"/>?, for both list parameters:
/// Java passes <see langword="null"/> for "no restriction" (the Java caller of the second overload passes
/// <c>null, null</c>), and the ported matchers already receive <c>List&lt;int&gt;?</c>.</item>
/// <item><c>BankStatementMatchInfo</c> return → <see cref="BankStatementMatchInfo"/>?: the Java javadoc says "found
/// matches or null" and the Java caller tests the result for <see langword="null"/> before using it, so the result is
/// nullable. A matcher that always builds an instance (all ported matchers do, as the Java implementations do) simply
/// declares the non-nullable type, which satisfies this member.</item>
/// <item>The parameters keep the Java names, including the misspelt <c>exludedPayments</c> — the ported matchers already
/// use that spelling, and renaming would silently break the Java-parity of the contract.</item>
/// </list>
/// <para><b>Rebase.</b> <c>Compiere.Model.MBankStatementMatcher.GetMatcher()</c> documents this interface as absent and
/// therefore returns <see cref="object"/>?; it can now return <see cref="BankStatementMatcherInterface"/>? and the Java
/// cast <c>(BankStatementMatcherInterface)matcherClass.newInstance()</c> becomes
/// <c>(BankStatementMatcherInterface)Activator.CreateInstance(matcherClass)!</c> (alternatively an
/// <c>is BankStatementMatcherInterface</c> test, which is the safer form the port uses elsewhere). The matcher
/// implementations in <c>Adempiere.Spin.Util.Impexp</c> (<c>GenericBankMatcher</c>, the six
/// <c>ReferenceNo*_BankMatcher</c> classes) document the interface as absent, declare the same public members without
/// implementing it and omit the
/// <c>FindMatch(MBankStatementLine, List&lt;int&gt;?, List&lt;int&gt;?)</c> overload "because <c>MBankStatementLine</c> is not
/// ported"; they can now declare <c>: BankStatementMatcherInterface</c> after re-adding that overload —
/// <see cref="MBankStatementLine"/> <b>is</b> ported (the note in those files is stale).</para>
/// </remarks>
public interface BankStatementMatcherInterface
{
    /// <summary>
    /// Matches a bank statement line.
    /// </summary>
    /// <param name="bsl">The bank statement line.</param>
    /// <param name="includedPayments">Only these payments may be matched, or <see langword="null"/> for all.</param>
    /// <param name="exludedPayments">These payments must not be matched, or <see langword="null"/>.</param>
    /// <returns>The found matches, or <see langword="null"/> as in Java.</returns>
    BankStatementMatchInfo? FindMatch(MBankStatementLine bsl, List<int>? includedPayments, List<int>? exludedPayments);

    /// <summary>
    /// Matches a bank statement import line.
    /// </summary>
    /// <param name="ibs">The bank statement import line.</param>
    /// <param name="includedPayments">Only these payments may be matched, or <see langword="null"/> for all.</param>
    /// <param name="exludedPayments">These payments must not be matched, or <see langword="null"/>.</param>
    /// <returns>The found matches, or <see langword="null"/> as in Java.</returns>
    BankStatementMatchInfo? FindMatch(X_I_BankStatement ibs, List<int>? includedPayments, List<int>? exludedPayments);
}
