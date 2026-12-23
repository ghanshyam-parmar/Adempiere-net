using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Acct.Core;
using Compiere.Model.Cost;

namespace Adempiere.Engine;

/// <summary>
/// Costing method contract: it is configured with the cost dimension and the material transaction to cost, and
/// produces the resulting cost detail.
/// Port of <c>org.adempiere.engine.ICostingMethod</c> (47 lines).
/// </summary>
/// <remarks>
/// <para>Java → C# substitutions for this file:</para>
/// <list type="bullet">
/// <item><description><c>java.math.BigDecimal</c> → <see cref="decimal"/> (nullable); <c>java.lang.Boolean</c> →
/// <see cref="bool"/> (nullable, as Java's boxed value may be <see langword="null"/>).</description></item>
/// <item><description><c>org.compiere.model.MTransaction</c> is not ported; the generated
/// <see cref="X_M_Transaction"/> is used instead, which exposes every column the costing methods read (the same
/// substitution <c>MCostDetail</c> already makes).</description></item>
/// <item><description><c>process()</c> returns <see cref="MCostDetail"/>? because the implementing classes leave their
/// <c>costDetail</c> field <see langword="null"/> until processing has produced a record; Java does not express the
/// nullable contract.</description></item>
/// <item><description>The commented-out <c>processCostDetail(MCostDetail)</c> declaration of Java line 46 is not
/// repeated (it is dead in Java as well).</description></item>
/// </list>
/// </remarks>
public interface ICostingMethod
{
    /// <summary>
    /// Configures the costing method with the accounting schema, the material transaction, the document line, the
    /// cost dimension and the cost prices of this level and of the lower level.
    /// </summary>
    /// <param name="accountSchema">Accounting schema.</param>
    /// <param name="transaction">Material transaction.</param>
    /// <param name="model">Document line being costed.</param>
    /// <param name="dimension">Cost dimension (cost record of the product dimension).</param>
    /// <param name="costThisLevel">Cost price of this level.</param>
    /// <param name="costLowLevel">Cost price of the lower level.</param>
    /// <param name="isSalesTransaction">Whether the document line is a sales transaction.</param>
    void SetCostingMethod(MAcctSchema accountSchema, X_M_Transaction transaction, IDocumentLine model,
        MCost dimension, decimal? costThisLevel, decimal? costLowLevel, bool? isSalesTransaction);

    /// <summary>
    /// Processes the configured transaction and returns the resulting cost detail.
    /// </summary>
    /// <returns>The created cost detail, or <see langword="null"/> when the implementation produced none.</returns>
    MCostDetail? Process();
}
