using Adempiere.Exceptions;
using Compiere.Model;

namespace Compiere.Process;

/// <summary>
/// Copy From Distribution.
/// Port of <c>org.compiere.process.CopyFromDistribution</c> (41 Java lines), with the identity constants and the
/// parameter handling of its generated parent <c>org.compiere.process.CopyFromDistributionAbstract</c> (67 Java lines)
/// folded into this class.
/// </summary>
/// <remarks>
/// <para>
/// The Java class extends the generated <c>CopyFromDistributionAbstract</c>. That parent is not on disk as a separate
/// port, so it is folded here: the <c>GL_Distribution_ID</c> parameter constant, the <c>distributionId</c> field, the
/// parent's <c>prepare()</c> body and its <c>getDistributionId()</c> getter are kept. The parent's unused
/// <c>setDistributionId(int)</c> setter and its <c>getProcessId()</c>/<c>getProcessValue()</c>/<c>getProcessName()</c>
/// identity accessors are omitted (no unused members).
/// </para>
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item><c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>;
/// <c>getCtx()</c>/<c>getRecord_ID()</c>/<c>get_TrxName()</c> → <see cref="SvrProcess.GetCtx"/> /
/// <see cref="SvrProcess.GetRecord_ID"/> / <see cref="SvrProcess.Get_TrxName"/>.</item>
/// <item><c>getParameterAsInt(GL_DISTRIBUTION_ID)</c> → <see cref="SvrProcess.GetParameterAsInt(string)"/>.</item>
/// <item><c>new MDistribution(ctx, id, trxName)</c> → the ported <see cref="MDistribution"/>;
/// <c>to.copyLinesFrom(from)</c> → <see cref="MDistribution.CopyLinesFrom(MDistribution)"/>.</item>
/// <item>Java throws <c>IllegalArgumentException</c> when the target record id is 0; by project convention that maps to
/// <see cref="AdempiereException"/> with the same message.</item>
/// <item>Java's <c>throws Exception</c> declaration has no C# counterpart; <c>prepare()</c> calls
/// <c>super.prepare()</c>, which is the folded parent body kept here.</item>
/// </list>
/// </remarks>
public class CopyFromDistribution : SvrProcess
{
    /// <summary>Parameter name for GL Distribution.</summary>
    private const string GL_DISTRIBUTION_ID = "GL_Distribution_ID";

    /// <summary>Parameter value for GL Distribution.</summary>
    private int distributionId;

    /// <inheritdoc />
    protected override void Prepare()
    {
        distributionId = GetParameterAsInt(GL_DISTRIBUTION_ID);
    }

    /// <summary>Getter for the GL Distribution parameter value.</summary>
    /// <returns>The distribution id.</returns>
    protected int GetDistributionId()
    {
        return distributionId;
    }

    /// <inheritdoc />
    protected override string? DoIt()
    {
        if (GetRecord_ID() == 0)
            throw new AdempiereException("@GL_Distribution_ID@ @NotFound@");

        var from = new MDistribution(GetCtx(), GetDistributionId(), Get_TrxName());
        var to = new MDistribution(GetCtx(), GetRecord_ID(), Get_TrxName());
        var no = to.CopyLinesFrom(from);
        return "@Copied@=" + no;
    }
}
