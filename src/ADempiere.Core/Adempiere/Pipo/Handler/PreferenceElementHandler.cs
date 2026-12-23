using System.Xml;
using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Adempiere.Pipo.Handler;

/// <summary>
/// Export an <c>AD_Preference</c> record as a generic PO element.
/// Port of <c>org.adempiere.pipo.handler.PreferenceElementHandler</c>.
/// </summary>
/// <remarks>
/// Substitutions: <c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/>;
/// <c>javax.xml.transform.sax.TransformerHandler</c> → <see cref="XmlWriter"/>; the cast of the
/// <c>PackOutProcess</c> context entry becomes an <c>as</c> lookup, and the Java <c>@Override create</c> hides the
/// non-virtual staged <see cref="GenericPOHandler.Create(IDictionary{string, object?}, XmlWriter)"/> with
/// <see langword="new"/> (see <see cref="FormElementHandler"/>).
/// </remarks>
public class PreferenceElementHandler : GenericPOHandler
{
    /// <summary>Create the preference element.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="document">Output writer.</param>
    public new void Create(IDictionary<string, object?> ctx, XmlWriter document)
    {
        var preferenceId = Env.GetContextAsInt(ctx, X_AD_Preference.COLUMNNAME_AD_Preference_ID);
        var packOut = ctx.TryGetValue("PackOutProcess", out var packOutValue) ? packOutValue as PackOut : null;
        if (packOut is null)
        {
            packOut = new PackOut();
            packOut.SetLocalContext(ctx);
        }

        //	Task
        packOut.CreateGenericPO(document, I_AD_Preference.Table_ID, preferenceId, true, null);
    }
}
