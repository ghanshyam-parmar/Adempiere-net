using System.Xml;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Print;
using Compiere.Util;

namespace Adempiere.Pipo.Handler;

/// <summary>
/// Export an <c>AD_PrintFormat</c> record (and the child formats referencing it) with the print format items.
/// Port of <c>org.adempiere.pipo.handler.PrintFormatElementHandler</c>.
/// </summary>
/// <remarks>
/// Substitutions:
/// <list type="bullet">
/// <item><c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/>;
/// <c>javax.xml.transform.sax.TransformerHandler</c> → <see cref="XmlWriter"/>; the cast of the
/// <c>PackOutProcess</c> context entry becomes an <c>as</c> lookup; the Java <c>@Override create</c> hides the
/// non-virtual staged <see cref="GenericPOHandler.Create(IDictionary{string, object?}, XmlWriter)"/> with
/// <see langword="new"/> (see <see cref="FormElementHandler"/>).</item>
/// <item><c>Querys</c> for the formats/items use <see cref="Query.List{T}"/> on <see cref="MPrintFormat"/> and
/// <see cref="MPrintFormatItem"/> (both have the reader constructor); <c>printFormatItem.deleteEx(true)</c> →
/// <see cref="PO.DeleteEx"/> with a <see langword="null"/> transaction name, as Java passes none.</item>
/// <item>Java's <c>afterSave</c> cast <c>(MPrintFormat) entity</c> is an unchecked cast in C# too; a foreign PO would
/// raise <see cref="InvalidCastException"/> like Java's <c>ClassCastException</c>.</item>
/// </list>
/// </remarks>
public class PrintFormatElementHandler : GenericPOHandler
{
    /// <summary>Create the print format element.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="document">Output writer.</param>
    public new void Create(IDictionary<string, object?> ctx, XmlWriter document)
    {
        var printFormatId = Env.GetContextAsInt(ctx, X_AD_Package_Exp_Detail.COLUMNNAME_AD_PrintFormat_ID);
        var packOut = ctx.TryGetValue("PackOutProcess", out var packOutValue) ? packOutValue as PackOut : null;
        if (packOut is null)
        {
            packOut = new PackOut();
            packOut.SetLocalContext(ctx);
        }

        //	Task
        var printFormatList = new Query(ctx, I_AD_PrintFormat.Table_Name, "AD_PrintFormat_ID = ? "
                + "OR EXISTS(SELECT 1 FROM AD_PrintFormatItem pfi WHERE pfi.AD_PrintFormatChild_ID = AD_PrintFormat.AD_PrintFormat_ID AND pfi.AD_PrintFormat_ID = ?)",
                null)
            .SetParameters(printFormatId, printFormatId)
            .List<MPrintFormat>();
        //
        foreach (var printFormat in printFormatList)
        {
            packOut.CreateGenericPO(document, I_AD_PrintFormat.Table_ID, printFormat.AD_PrintFormat_ID, true, null);
            var printFormatItemList = new Query(ctx, I_AD_PrintFormatItem.Table_Name,
                    I_AD_PrintFormatItem.COLUMNNAME_AD_PrintFormat_ID + " = ? ", null)
                .SetParameters(printFormatId)
                .List<MPrintFormatItem>();
            //	For
            foreach (var printFormatItem in printFormatItemList)
            {
                packOut.CreateGenericPO(document, I_AD_PrintFormatItem.Table_ID,
                    printFormatItem.AD_PrintFormatItem_ID, true, null);
            }
        }

        packOut.CreateGenericPO(document, I_AD_PrintFormat.Table_ID, printFormatId, true, null);
    }

    /// <summary>Delete the print format items of the saved format (the port of Java's <c>afterSave</c>).</summary>
    /// <param name="entity">Saved entity.</param>
    protected override void AfterSave(PO entity)
    {
        var printFormat = (MPrintFormat)entity;
        var printFormatItemList = new Query(Env.GetCtx(), I_AD_PrintFormatItem.Table_Name,
                I_AD_PrintFormatItem.COLUMNNAME_AD_PrintFormat_ID + " = ? ", null)
            .SetParameters(printFormat.AD_PrintFormat_ID)
            .List<MPrintFormatItem>();
        //	For
        foreach (var printFormatItem in printFormatItemList)
        {
            printFormatItem.DeleteEx(true, null);
        }
    }
}
