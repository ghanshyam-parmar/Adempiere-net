using System.Xml;
using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Adempiere.Pipo.Handler;

/// <summary>
/// Export an <c>AD_Element</c> record (and the reference of its reference value) as generic PO elements.
/// Port of <c>org.adempiere.pipo.handler.AdElementHandler</c>.
/// </summary>
/// <remarks>
/// Substitutions:
/// <list type="bullet">
/// <item><c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/>;
/// <c>javax.xml.transform.sax.TransformerHandler</c> → <see cref="XmlWriter"/>; the cast of the
/// <c>PackOutProcess</c> context entry becomes an <c>as</c> lookup; the Java <c>@Override create</c> hides the
/// non-virtual staged <see cref="GenericPOHandler.Create(IDictionary{string, object?}, XmlWriter)"/> with
/// <see langword="new"/> (see <see cref="FormElementHandler"/>).</item>
/// <item><c>org.compiere.model.M_Element</c> is not ported (the port has <c>MElement</c>, which is the
/// <c>C_Element</c> account element, a different table). Only <c>getAD_Reference_Value_ID()</c> is read from the row,
/// so the generated <see cref="X_AD_Element"/> row of the same id is used instead.</item>
/// </list>
/// </remarks>
public class AdElementHandler : GenericPOHandler
{
    /// <summary>Create the AD element.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="document">Output writer.</param>
    public new void Create(IDictionary<string, object?> ctx, XmlWriter document)
    {
        var elementId = Env.GetContextAsInt(ctx, I_AD_Element.COLUMNNAME_AD_Element_ID);
        var packOut = ctx.TryGetValue("PackOutProcess", out var packOutValue) ? packOutValue as PackOut : null;
        if (packOut is null)
        {
            packOut = new PackOut();
            packOut.SetLocalContext(ctx);
        }

        //	Element
        var element = new X_AD_Element(ctx, elementId, null);
        if (element.AD_Reference_Value_ID > 0)
        {
            packOut.CreateReference(element.AD_Reference_Value_ID, document);
        }

        packOut.CreateGenericPO(document, I_AD_Element.Table_ID, elementId, true, null);
    }
}
