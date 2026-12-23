using System.Text;
using System.Xml;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Util;

namespace Adempiere.Pipo.Handler;

/// <summary>
/// Export an <c>AD_View</c> record with its view definitions, the tables of the definitions and their view columns.
/// Port of <c>org.adempiere.pipo.handler.ViewElementHandler</c>.
/// </summary>
/// <remarks>
/// Substitutions:
/// <list type="bullet">
/// <item><c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/>; <c>java.lang.StringBuilder</c> →
/// <see cref="StringBuilder"/>; <c>javax.xml.transform.sax.TransformerHandler</c> → <see cref="XmlWriter"/>; the
/// cast of the <c>PackOutProcess</c> context entry becomes an <c>as</c> lookup; the Java <c>@Override create</c>
/// hides the non-virtual staged <see cref="GenericPOHandler.Create(IDictionary{string, object?}, XmlWriter)"/> with
/// <see langword="new"/> (see <see cref="FormElementHandler"/>).</item>
/// <item><c>MViewDefinition</c>/<c>MViewColumn</c> are not ported; the queries return the generated
/// <see cref="X_AD_View_Definition"/>/<see cref="X_AD_View_Column"/> rows, whose key/table properties are the ones
/// this handler reads.</item>
/// </list>
/// </remarks>
public class ViewElementHandler : GenericPOHandler
{
    /// <summary>Create the view element.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="document">Output writer.</param>
    public new void Create(IDictionary<string, object?> ctx, XmlWriter document)
    {
        var viewId = Env.GetContextAsInt(ctx, "AD_View_ID");
        var packOut = ctx.TryGetValue("PackOutProcess", out var packOutValue) ? packOutValue as PackOut : null;
        if (packOut is null)
        {
            packOut = new PackOut();
            packOut.SetLocalContext(ctx);
        }

        //	Task
        packOut.CreateGenericPO(document, I_AD_View.Table_ID, viewId, true, null);
        var whereClause = new StringBuilder(I_AD_View.COLUMNNAME_AD_View_ID).Append("=?");
        var viewDefinitions = new Query(ctx, I_AD_View_Definition.Table_Name, whereClause.ToString(),
                GetTrxName(ctx))
            .SetParameters(viewId)
            .SetOrderBy(X_AD_View_Definition.COLUMNNAME_SeqNo + "," + X_AD_View_Definition.COLUMNNAME_AD_View_Definition_ID)
            .List<X_AD_View_Definition>();

        foreach (var viewDefinition in viewDefinitions)
        {
            if (viewDefinition.AD_Table_ID > 0)
            {
                packOut.CreateTable(viewDefinition.AD_Table_ID, document);
            }

            packOut.CreateGenericPO(document, I_AD_View_Definition.Table_ID, viewDefinition.AD_View_Definition_ID,
                true, null);
            // View Columns tags.
            whereClause = new StringBuilder(I_AD_View_Definition.COLUMNNAME_AD_View_Definition_ID).Append("=?");
            var viewColumns = new Query(ctx, I_AD_View_Column.Table_Name, whereClause.ToString(), GetTrxName(ctx))
                .SetParameters(viewDefinition.AD_View_Definition_ID)
                .List<X_AD_View_Column>();
            foreach (var viewColumn in viewColumns)
            {
                packOut.CreateGenericPO(document, I_AD_View_Column.Table_ID, viewColumn.AD_View_Column_ID, true, null);
            }
        }
    }
}
