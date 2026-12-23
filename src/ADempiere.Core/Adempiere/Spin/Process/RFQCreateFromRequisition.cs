using Adempiere.Exceptions;
using Compiere.Model;

namespace Adempiere.Spin.Process;

/// <summary>
/// Creates request-for-quotation lines from material requisition lines.
/// Port of <c>org.spin.process.RFQCreateFromRequisition</c> (82 Java lines); Java package <c>org.spin.process</c> →
/// C# namespace <see cref="Adempiere.Spin.Process"/>.
/// </summary>
/// <remarks>
/// <para>Line-for-line port; the generated base <see cref="RFQCreateFromRequisitionAbstract"/> and the used models
/// (<see cref="MRfQ"/>, <see cref="MRfQLine"/>, <see cref="MRfQLineQty"/>, <see cref="MRequisitionLine"/>) are
/// ported.</para>
/// <para><b>Substitutions</b>: <c>prepare()</c> → <see cref="Compiere.Process.SvrProcess.Prepare"/>;
/// <c>doIt()</c> → <see cref="Compiere.Process.SvrProcess.DoIt"/> (the ported base returns <see cref="string"/>?);
/// <c>getCtx()</c>/<c>get_TrxName()</c> → <see cref="Compiere.Process.SvrProcess.GetCtx"/>/
/// <see cref="Compiere.Process.SvrProcess.Get_TrxName"/>; <c>getSelectionKeys()</c> is a
/// <see cref="List{T}"/>? in the port, so the Java stream/forEach becomes a <see langword="foreach"/> over
/// <c>GetSelectionKeys() ?? []</c> (Java's non-null contract is kept by the empty-list fallback).</para>
/// <para><c>java.util.concurrent.atomic.AtomicInteger</c> <c>line</c> is a plain <see cref="int"/>: Java only reads
/// it, increments it in the same statement that writes the line number (<c>setLine(line.getAndAdd(10))</c>), and the
/// port keeps exactly that order (<c>Line = line; line += 10;</c>). The <c>created</c> counter is never incremented in
/// Java either; it stays a local <see cref="int"/> and only feeds the returned message, as in the original.</para>
/// <para>The Java comparator loop <c>Arrays.asList(getLines()).stream().sorted(comparing(getLine).reversed()).findFirst()</c>
/// is <c>OrderByDescending(line =&gt; line.Line).FirstOrDefault()</c>. <c>setIsPurchaseQty(true)</c> is the generated
/// flag property assigned <c>"Y"</c> (ADempiere stores flags as Y/N); <c>Util.isEmpty</c> →
/// <c>global::Compiere.Util.Util.IsEmpty</c>.</para>
/// </remarks>
public class RFQCreateFromRequisition : RFQCreateFromRequisitionAbstract
{
    /// <inheritdoc />
    protected override void Prepare()
    {
        base.Prepare();
        if (GetRecord_ID() == 0)
        {
            throw new AdempiereException("@Record_ID@ @NotFound@");
        }
    }

    /// <inheritdoc />
    protected override string? DoIt()
    {
        var created = 0;
        var line = 10;

        var requestForQuotation = new MRfQ(GetCtx(), GetRecord_ID(), Get_TrxName());
        MRfQLine? lineToEvaluate = requestForQuotation.GetLines()
            .OrderByDescending(rfqLine => rfqLine.Line)
            .FirstOrDefault();
        if (lineToEvaluate is not null)
        {
            line = lineToEvaluate.Line + 10;
        }

        foreach (var key in GetSelectionKeys() ?? [])
        {
            var requisitionLine = new MRequisitionLine(GetCtx(), GetSelectionAsInt(key, "RL_M_RequisitionLine_ID"),
                Get_TrxName());
            var requiestForQuotationLine = new MRfQLine(requestForQuotation);
            requiestForQuotationLine.Line = line;
            line += 10;
            requiestForQuotationLine.M_Product_ID = requisitionLine.M_Product_ID;
            if (!global::Compiere.Util.Util.IsEmpty(requisitionLine.Description))
            {
                requiestForQuotationLine.Description = requisitionLine.Description;
            }

            if (requisitionLine.M_AttributeSetInstance_ID != 0)
            {
                requiestForQuotationLine.M_AttributeSetInstance_ID = requisitionLine.M_AttributeSetInstance_ID;
            }

            requiestForQuotationLine.SaveEx();
            //	Create Quantity
            var requestForQuotationLineQuantity = new MRfQLineQty(requiestForQuotationLine);
            requestForQuotationLineQuantity.Qty = requisitionLine.Qty;
            requestForQuotationLineQuantity.C_UOM_ID = requisitionLine.C_UOM_ID;
            requestForQuotationLineQuantity.IsPurchaseQty = "Y"; //	setIsPurchaseQty(true)
            requestForQuotationLineQuantity.SaveEx(Get_TrxName());
            //	Set reference
            requisitionLine.C_RfQLine_ID = requestForQuotationLineQuantity.C_RfQLine_ID;
            requisitionLine.SaveEx();
        }

        return "@Created@ " + created;
    }
}
