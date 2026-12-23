using System.Xml;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Print;
using Compiere.Util;

namespace Adempiere.Pipo.Handler;

/// <summary>
/// Export an <c>AD_ReportView</c> record with its table, its print formats and its report view columns.
/// Port of <c>org.adempiere.pipo.handler.ReportViewElementHandler</c>.
/// </summary>
/// <remarks>
/// Substitutions:
/// <list type="bullet">
/// <item><c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/>;
/// <c>javax.xml.transform.sax.TransformerHandler</c> → <see cref="XmlWriter"/>; the cast of the
/// <c>PackOutProcess</c> context entry becomes an <c>as</c> lookup; the Java <c>@Override create</c> hides the
/// non-virtual staged <see cref="GenericPOHandler.Create(IDictionary{string, object?}, XmlWriter)"/> with
/// <see langword="new"/> (see <see cref="FormElementHandler"/>).</item>
/// <item><c>MReportView.get</c> → <see cref="MReportView.Get"/>; <c>Query.list()</c> for the print formats uses
/// <see cref="Query.List{T}"/> on <see cref="MPrintFormat"/> (which has the reader constructor); the report view
/// columns are the generated <see cref="X_AD_ReportView_Col"/> rows because no <c>MReportViewCol</c> model exists in
/// this port.</item>
/// </list>
/// </remarks>
public class ReportViewElementHandler : GenericPOHandler
{
    /// <summary>Create the report view element.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="document">Output writer.</param>
    public new void Create(IDictionary<string, object?> ctx, XmlWriter document)
    {
        var reportViewId = Env.GetContextAsInt(ctx, "AD_ReportView_ID");
        var packOut = ctx.TryGetValue("PackOutProcess", out var packOutValue) ? packOutValue as PackOut : null;
        if (packOut is null)
        {
            packOut = new PackOut();
            packOut.SetLocalContext(ctx);
        }

        //	Table
        var reportView = MReportView.Get(ctx, reportViewId)!;
        packOut.CreateTable(reportView.AD_Table_ID, document);
        //
        packOut.CreateGenericPO(document, reportView, true, null);
        //	Get all columns
        var printFormatList = new Query(ctx, I_AD_PrintFormat.Table_Name,
                I_AD_PrintFormat.COLUMNNAME_AD_ReportView_ID + " = ?", null)
            .SetParameters(reportViewId)
            .SetClient_ID()
            .List<MPrintFormat>();
        //	All
        foreach (var printFormat in printFormatList)
        {
            packOut.CreatePrintFormat(printFormat.AD_PrintFormat_ID, document);
        }

        //	Get all columns
        var reportViewColumnList = new Query(ctx, I_AD_ReportView_Col.Table_Name,
                I_AD_ReportView_Col.COLUMNNAME_AD_ReportView_ID + " = ?", null)
            .SetParameters(reportViewId)
            .SetClient_ID()
            .List<X_AD_ReportView_Col>();
        foreach (var reportViewColumn in reportViewColumnList)
        {
            packOut.CreateGenericPO(document, I_AD_ReportView_Col.Table_ID, reportViewColumn.AD_ReportView_Col_ID, true,
                null);
        }
    }
}
