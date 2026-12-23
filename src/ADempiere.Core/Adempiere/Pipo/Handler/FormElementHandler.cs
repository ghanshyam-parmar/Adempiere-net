using System.Xml;
using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Adempiere.Pipo.Handler;

/// <summary>
/// Export an <c>AD_Form</c> record as a generic PO element.
/// Port of <c>org.adempiere.pipo.handler.FormElementHandler</c>.
/// </summary>
/// <remarks>
/// Substitutions:
/// <list type="bullet">
/// <item><c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/> to
/// <see cref="object"/> (the context convention of this port).</item>
/// <item><c>javax.xml.transform.sax.TransformerHandler</c> → <see cref="XmlWriter"/> (see
/// <see cref="AbstractElementHandler"/>); <c>org.xml.sax.SAXException</c> has no C# counterpart, so the member is not
/// declared to throw it.</item>
/// <item>The context cast <c>(PackOut) ctx.get("PackOutProcess")</c> becomes a typed lookup with
/// <c>as</c>; a missing or foreign entry yields <see langword="null"/> exactly like the Java cast of
/// <see langword="null"/>, so the same fallback creation of a local <see cref="PackOut"/> runs.</item>
/// <item>Java's <c>@Override create</c> cannot override the staged <see cref="GenericPOHandler"/>, whose
/// <c>Create</c> member is not declared <see langword="virtual"/>; the method therefore hides it with
/// <see langword="new"/>. <see cref="PackOut"/> holds the concrete handler type, so the export dispatch still reaches
/// this method.</item>
/// </list>
/// </remarks>
public class FormElementHandler : GenericPOHandler
{
    /// <summary>Create the form element.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="document">Output writer.</param>
    public new void Create(IDictionary<string, object?> ctx, XmlWriter document)
    {
        var formId = Env.GetContextAsInt(ctx, "AD_Form_ID");
        var packOut = ctx.TryGetValue("PackOutProcess", out var packOutValue) ? packOutValue as PackOut : null;
        if (packOut is null)
        {
            packOut = new PackOut();
            packOut.SetLocalContext(ctx);
        }

        //	Task
        packOut.CreateGenericPO(document, I_AD_Form.Table_ID, formId, true, null);
    }
}
