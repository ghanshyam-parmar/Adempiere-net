using System.Xml;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Util;

namespace Adempiere.Pipo.Handler;

/// <summary>
/// Export an <c>AD_WindowCustom</c> record with its custom tabs and their custom fields.
/// Port of <c>org.adempiere.pipo.handler.WindowCustomElementHandler</c>.
/// </summary>
/// <remarks>
/// Substitutions:
/// <list type="bullet">
/// <item><c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/>; <c>ArrayList</c> →
/// <see cref="List{T}"/>; <c>javax.xml.transform.sax.TransformerHandler</c> → <see cref="XmlWriter"/>; the cast of the
/// <c>PackOutProcess</c> context entry becomes an <c>as</c> lookup; the Java <c>@Override create</c> hides the
/// non-virtual staged <see cref="GenericPOHandler.Create(IDictionary{string, object?}, XmlWriter)"/> with
/// <see langword="new"/> (see <see cref="FormElementHandler"/>).</item>
/// <item><c>MTabCustom</c>/<c>MFieldCustom</c> are not ported; the queries return the generated
/// <see cref="X_AD_TabCustom"/>/<see cref="X_AD_FieldCustom"/> rows, which are POs and therefore exportable
/// directly.</item>
/// </list>
/// </remarks>
public class WindowCustomElementHandler : GenericPOHandler
{
    /// <summary>Create the window customization element.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="document">Output writer.</param>
    public new void Create(IDictionary<string, object?> ctx, XmlWriter document)
    {
        var windowCustomId = Env.GetContextAsInt(ctx, I_AD_WindowCustom.COLUMNNAME_AD_WindowCustom_ID);
        var packOut = ctx.TryGetValue("PackOutProcess", out var packOutValue) ? packOutValue as PackOut : null;
        if (packOut is null)
        {
            packOut = new PackOut();
            packOut.SetLocalContext(ctx);
        }

        //	Excluded
        var excludedTables = new List<string> { I_AD_User.Table_Name, I_AD_Role.Table_Name };
        //
        packOut.CreateGenericPO(document, I_AD_WindowCustom.Table_ID, windowCustomId, true, excludedTables);
        //	Tabs
        var tabList = new Query(ctx, I_AD_TabCustom.Table_Name,
                I_AD_TabCustom.COLUMNNAME_AD_WindowCustom_ID + " = ?", null)
            .SetParameters(windowCustomId)
            .SetOnlyActiveRecords(true)
            .List<X_AD_TabCustom>();
        //
        foreach (var tab in tabList)
        {
            packOut.CreateGenericPO(document, tab, true, excludedTables);
            //	Fields
            var fieldList = new Query(ctx, I_AD_FieldCustom.Table_Name,
                    I_AD_FieldCustom.COLUMNNAME_AD_TabCustom_ID + " = ?", null)
                .SetParameters(tab.AD_TabCustom_ID)
                .SetOnlyActiveRecords(true)
                .List<X_AD_FieldCustom>();
            //
            foreach (var field in fieldList)
            {
                packOut.CreateGenericPO(document, field, true, excludedTables);
            }
        }
    }
}
