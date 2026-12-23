using System.Collections.Generic;
using Compiere.Acct;
using Compiere.Model.Acct.Core;

namespace Compiere.Model;

/// <summary>
/// Facts validator contract.
/// Line-for-line port of <c>org.compiere.model.FactsValidator</c> (21 Java lines); Java package
/// <c>org.compiere.model</c> -&gt; C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere\Model\Stage17</c>; <c>ADempiere.Core.csproj</c> excludes the
/// <c>Stage*</c> folders from compilation, so this file is staged rather than built.</para>
/// <para><b>Java -&gt; C# substitutions</b> (house rules): <c>java.util.List</c> -&gt; <see cref="List{T}"/>;
/// <c>org.compiere.acct.Fact</c> -&gt; <see cref="Fact"/>; <c>org.compiere.model.MAcctSchema</c> -&gt;
/// <see cref="MAcctSchema"/> (ported into <c>Compiere.Model.Acct.Core</c>); <c>String</c> return -&gt;
/// <see cref="string"/>? (Java returns <see langword="null"/> for "no error"). Java method names are kept
/// PascalCased, matching the other ported contracts (<c>DocAction.getDocStatus</c> -&gt; <c>GetDocStatus</c>).</para>
/// </remarks>
public interface FactsValidator
{
    /// <summary>Get Client to be monitored.</summary>
    /// <returns>AD_Client_ID.</returns>
    int GetAD_Client_ID();

    /// <summary>Validates the facts of a document before posting.</summary>
    /// <param name="schema">accounting schema.</param>
    /// <param name="facts">facts to validate.</param>
    /// <param name="po">document.</param>
    /// <returns>error message or <see langword="null"/> - if not null, the document will be marked as Invalid.</returns>
    string? FactsValidate(MAcctSchema schema, List<Fact> facts, PO po);
}
