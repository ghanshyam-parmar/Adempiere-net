using System.Xml;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Util;

namespace Adempiere.Pipo.Handler;

/// <summary>
/// Export an <c>AD_ImpFormat</c> record and its <c>AD_ImpFormat_Row</c> rows.
/// Port of <c>org.adempiere.pipo.handler.ImpFormatElementHandler</c>.
/// </summary>
/// <remarks>
/// Substitutions:
/// <list type="bullet">
/// <item><c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/>;
/// <c>javax.xml.transform.sax.TransformerHandler</c> → <see cref="XmlWriter"/>; the cast of the
/// <c>PackOutProcess</c> context entry becomes an <c>as</c> lookup; the Java <c>@Override create</c> hides the
/// non-virtual staged <see cref="GenericPOHandler.Create(IDictionary{string, object?}, XmlWriter)"/> with
/// <see langword="new"/> (see <see cref="FormElementHandler"/>).</item>
/// <item><c>MImpFormatRow</c> is not ported (the port's <c>ImpFormatRow</c> is a value object, not a PO); the query
/// returns the generated <see cref="X_AD_ImpFormat_Row"/> rows, which <see cref="GenericPOHandler"/> exports
/// directly.</item>
/// </list>
/// </remarks>
public class ImpFormatElementHandler : GenericPOHandler
{
    /// <summary>Create the import format element.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="document">Output writer.</param>
    public new void Create(IDictionary<string, object?> ctx, XmlWriter document)
    {
        var importId = Env.GetContextAsInt(ctx, X_AD_Package_Exp_Detail.COLUMNNAME_AD_ImpFormat_ID);
        var packOut = ctx.TryGetValue("PackOutProcess", out var packOutValue) ? packOutValue as PackOut : null;
        if (packOut is null)
        {
            packOut = new PackOut();
            packOut.SetLocalContext(ctx);
        }

        //	Parent
        packOut.CreateGenericPO(document, I_AD_ImpFormat.Table_ID, importId, true, null);
        //	Import format Row
        var impFormatRowList = new Query(ctx, I_AD_ImpFormat_Row.Table_Name, "AD_ImpFormat_ID = ?", null)
            .SetParameters(importId)
            .List<X_AD_ImpFormat_Row>();
        foreach (var row in impFormatRowList)
        {
            packOut.CreateGenericPO(document, row);
        }
    }
}
