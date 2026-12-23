using Compiere.Model;

namespace Compiere.Process;

/// <summary>
/// Copy from Invoice Batch.
/// Port of <c>org.compiere.process.CopyFromInvoiceBatch</c> (39 Java lines), with the identity constants and the
/// parameter handling of its generated parent <c>org.compiere.process.CopyFromInvoiceBatchAbstract</c> (67 Java lines)
/// folded into this class.
/// </summary>
/// <remarks>
/// <para>
/// The Java class extends the generated <c>CopyFromInvoiceBatchAbstract</c>. That parent is not on disk as a separate
/// port, so it is folded here: the <c>C_InvoiceBatch_ID</c> parameter constant, the <c>invoiceBatchId</c> field, the
/// parent's <c>prepare()</c> body and its <c>getInvoiceBatchId()</c> getter are kept. The parent's unused
/// <c>setInvoiceBatchId(int)</c> setter and its <c>getProcessId()</c>/<c>getProcessValue()</c>/<c>getProcessName()</c>
/// identity accessors are omitted (no unused members) — the same folding the sibling <c>PSCreateFromPaySelection</c>
/// port documents.
/// </para>
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item><c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>;
/// <c>getCtx()</c>/<c>getRecord_ID()</c>/<c>get_TrxName()</c> → <see cref="SvrProcess.GetCtx"/> /
/// <see cref="SvrProcess.GetRecord_ID"/> / <see cref="SvrProcess.Get_TrxName"/>.</item>
/// <item><c>getParameterAsInt(C_INVOICEBATCH_ID)</c> → <see cref="SvrProcess.GetParameterAsInt(string)"/>.</item>
/// <item><c>new MInvoiceBatch(ctx, id, trxName)</c> → the ported <see cref="MInvoiceBatch"/>;
/// <c>to.copyLinesFrom(from)</c> → <see cref="MInvoiceBatch.CopyLinesFrom(MInvoiceBatch)"/>.</item>
/// <item>Java's <c>throws Exception</c> declaration has no C# counterpart (no checked exceptions);
/// <c>prepare()</c> calls <c>super.prepare()</c> in Java, which is exactly the folded parent body kept here.</item>
/// </list>
/// </remarks>
public class CopyFromInvoiceBatch : SvrProcess
{
    /// <summary>Parameter name for Invoice Batch.</summary>
    public const string C_INVOICEBATCH_ID = "C_InvoiceBatch_ID";

    /// <summary>Parameter value for Invoice Batch.</summary>
    private int invoiceBatchId;

    /// <inheritdoc />
    protected override void Prepare()
    {
        invoiceBatchId = GetParameterAsInt(C_INVOICEBATCH_ID);
    }

    /// <summary>Getter for the Invoice Batch parameter value.</summary>
    /// <returns>The invoice batch id.</returns>
    protected int GetInvoiceBatchId()
    {
        return invoiceBatchId;
    }

    /// <inheritdoc />
    protected override string? DoIt()
    {
        var from = new MInvoiceBatch(GetCtx(), GetInvoiceBatchId(), Get_TrxName());
        var to = new MInvoiceBatch(GetCtx(), GetRecord_ID(), Get_TrxName());
        var no = to.CopyLinesFrom(from);
        return "@Copied@=" + no;
    }
}
