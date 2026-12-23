using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Create Production Batch.
/// Port of <c>org.compiere.process.ProductionBatchCreate</c> (69 Java lines).
/// </summary>
/// <remarks>
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item><c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>;
/// <c>getCtx()</c>/<c>getRecord_ID()</c>/<c>get_TrxName()</c> → <see cref="SvrProcess.GetCtx"/> /
/// <see cref="SvrProcess.GetRecord_ID"/> / <see cref="SvrProcess.Get_TrxName"/>; <c>log.log(Level.SEVERE, ...)</c> →
/// <see cref="CLogger.Log(LogLevel, string)"/> with <see cref="LogLevel.Severe"/>.</item>
/// <item><c>MProductionBatch</c> keeps the ported constructor and accessors; <c>get_ID()</c> →
/// <see cref="PO.GetID"/>; <c>isProcessed()</c> → <c>Processed == "Y"</c> (the ported generated flag column is a
/// "Y"/"N" string); <c>getDocStatus()</c> → <see cref="MProductionBatch.GetDocStatus"/>; <c>getQtyCompleted()</c> /
/// <c>getTargetQty()</c> → the generated <c>QtyCompleted</c>/<c>TargetQty</c> properties (nullable
/// <see cref="decimal"/>, compared with <c>?? 0m</c> so no <c>.Value</c> is taken, matching Java's
/// <c>compareTo</c>); <c>createAutomaticProduction()</c> → <see cref="MProductionBatch.CreateAutomaticProduction"/>.</item>
/// <item>The generated <c>X_M_ProductionBatch</c>/<c>DocAction</c> constants are not emitted by the C# generator
/// (<c>MProductionBatch.DOCACTION_Close</c>/<c>DOCACTION_Void</c>/<c>DOCACTION_Complete</c> = <c>"CL"</c>/<c>"VO"</c>/
/// <c>"CO"</c> in Java), so the same values are compared through the ported
/// <see cref="DocAction.ACTION_Close"/>/<see cref="DocAction.ACTION_Void"/>/
/// <see cref="DocAction.ACTION_Complete"/> constants. The comparison uses the null-safe
/// <see cref="string.Equals(string?, string?, StringComparison)"/> with <see cref="StringComparison.Ordinal"/>, which is
/// what Java's <c>String.equals</c> does (the same substitution the sibling port <c>InvoiceGenerate</c> documents).</item>
/// <item><c>AdempiereUserError</c> is not ported as a separate type; the failure is thrown as
/// <see cref="AdempiereException"/> with the same message. The Java <c>throws Exception</c> declarations have no C#
/// counterpart.</item>
/// <item><b>Unused Java members</b>: <c>m_CreateMovement</c> and <c>m_CreateProductionLine</c> are declared (and
/// initialised) by Java but never read; they are omitted under the no-unused-members rule.</item>
/// </list>
/// <para>The Java <c>createProduction()</c> helper keeps its own body (a one-line delegation) rather than being
/// inlined, for line-for-line parity.</para>
/// </remarks>
public class ProductionBatchCreate : SvrProcess
{
    /// <summary>Parameter value for Production Batch.</summary>
    private int p_M_Production_Batch_ID = 0;

    /// <summary>Production batch.</summary>
    private MProductionBatch pBatch = null!;

    /// <summary>
    /// Prepare.
    /// </summary>
    protected override void Prepare()
    {
        var para = GetParameter();
        for (int i = 0; i < para.Length; i++)
        {
            var name = para[i].GetParameterName();
            log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
        }

        p_M_Production_Batch_ID = GetRecord_ID();
        pBatch = new MProductionBatch(GetCtx(), p_M_Production_Batch_ID, Get_TrxName());
    }   //	prepare

    /// <inheritdoc />
    protected override string? DoIt()
    {
        if (pBatch.GetID() == 0)
            throw new AdempiereException("Could not load production batch");

        if (pBatch.Processed == "Y")
        {
            if (string.Equals(pBatch.GetDocStatus(), DocAction.ACTION_Close, StringComparison.Ordinal))
                return "Can not process, Production Batch is closed";
            else if (string.Equals(pBatch.GetDocStatus(), DocAction.ACTION_Void, StringComparison.Ordinal))
                return "Can not process, Production Batch is voided";
            else if (string.Equals(pBatch.GetDocStatus(), DocAction.ACTION_Complete, StringComparison.Ordinal))
            {
                if ((pBatch.QtyCompleted ?? 0m).CompareTo(pBatch.TargetQty ?? 0m) >= 0)
                    return "Already processed target qty of production batch";
                return CreateProduction();
            }
        }
        else
        {
            return "Please first confirm/complete the batch";
        }

        return null;
    }

    /// <summary>
    /// Create the automatic production for the batch.
    /// </summary>
    /// <returns>The model's result message.</returns>
    protected string? CreateProduction()
    {
        var result = pBatch.CreateAutomaticProduction();
        return result;
    }
}
