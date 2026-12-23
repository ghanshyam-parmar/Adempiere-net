using System.Xml;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Util;

namespace Adempiere.Pipo.Handler;

/// <summary>
/// Export an <c>AD_BrowseCustom</c> record with its custom browse fields.
/// Port of <c>org.adempiere.pipo.handler.BrowseCustomElementHandler</c>.
/// </summary>
/// <remarks>
/// Substitutions:
/// <list type="bullet">
/// <item><c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/>; <c>ArrayList</c> →
/// <see cref="List{T}"/>; <c>javax.xml.transform.sax.TransformerHandler</c> → <see cref="XmlWriter"/>; the cast of the
/// <c>PackOutProcess</c> context entry becomes an <c>as</c> lookup; the Java <c>@Override create</c> hides the
/// non-virtual staged <see cref="GenericPOHandler.Create(IDictionary{string, object?}, XmlWriter)"/> with
/// <see langword="new"/> (see <see cref="FormElementHandler"/>).</item>
/// <item><c>MBrowseFieldCustom</c> is not ported; the query returns the generated
/// <see cref="X_AD_BrowseFieldCustom"/> rows, which are POs and therefore exportable directly.</item>
/// </list>
/// </remarks>
public class BrowseCustomElementHandler : GenericPOHandler
{
    /// <summary>Create the browse customization element.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="document">Output writer.</param>
    public new void Create(IDictionary<string, object?> ctx, XmlWriter document)
    {
        var browseCustomId = Env.GetContextAsInt(ctx, I_AD_BrowseCustom.COLUMNNAME_AD_BrowseCustom_ID);
        var packOut = ctx.TryGetValue("PackOutProcess", out var packOutValue) ? packOutValue as PackOut : null;
        if (packOut is null)
        {
            packOut = new PackOut();
            packOut.SetLocalContext(ctx);
        }

        //	Excluded
        var excludedTables = new List<string> { I_AD_User.Table_Name, I_AD_Role.Table_Name };
        //
        packOut.CreateGenericPO(document, I_AD_BrowseCustom.Table_ID, browseCustomId, true, excludedTables);
        //	Parameters
        var fieldList = new Query(ctx, I_AD_BrowseFieldCustom.Table_Name,
                I_AD_BrowseFieldCustom.COLUMNNAME_AD_BrowseCustom_ID + " = ?", null)
            .SetParameters(browseCustomId)
            .SetOnlyActiveRecords(true)
            .List<X_AD_BrowseFieldCustom>();
        //
        foreach (var field in fieldList)
        {
            packOut.CreateGenericPO(document, field, true, excludedTables);
        }
    }
}
