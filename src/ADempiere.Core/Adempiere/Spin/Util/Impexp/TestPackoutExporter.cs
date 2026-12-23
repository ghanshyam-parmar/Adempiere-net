using System.Xml;
using Adempiere.Core.Domains.Models;
using Adempiere.Pipo;
using Adempiere.Pipo.Handler;
using Compiere.Model;

namespace Adempiere.Spin.Util.Impexp;

/// <summary>
/// Custom pack-out exporter test handler: exports the Spin-Suite menu by UUID.
/// Port of <c>org.spin.util.impexp.TestPackoutExporter</c> (55 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Java → C# substitutions</b>: the SAX <c>org.xml.sax.helpers.AttributesImpl</c> /
/// <c>javax.xml.transform.sax.TransformerHandler</c> stream is replaced by <see cref="XmlWriter"/>, which is the
/// document sink of the ported pack-out framework (<see cref="GenericPOHandler.Create"/>); <c>Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>Query.list()</c> → <see cref="Query.List{T}"/>.</para>
/// <para>Java's <c>ctx.get("PackOutProcess")</c> convention is preserved, so a caller can hand a configured
/// <see cref="PackOut"/> to the handler; otherwise a fresh one bound to the context is used.</para>
/// </remarks>
public class TestPackoutExporter : GenericPOHandler
{
    /// <inheritdoc />
    public override void Create(IDictionary<string, object?> ctx, XmlWriter document)
    {
        var packOut = ctx.TryGetValue("PackOutProcess", out var packOutValue)
            ? packOutValue as PackOut
            : null;
        if (packOut is null)
        {
            packOut = new PackOut();
            packOut.SetLocalContext(ctx);
        }

        //	Example Exporting modules
        var menus = new Query(ctx, I_AD_Menu.Table_Name,
                I_AD_Menu.COLUMNNAME_UUID + " = ?", null)
            //	Spin-Suite
            .SetParameters("8e518a88-fb40-11e8-a479-7a0060f0aa01")
            .SetOnlyActiveRecords(true)
            .List<MMenu>();
        //	Export menu
        foreach (var menu in menus)
        {
            packOut.CreateMenu(menu.AD_Menu_ID, document);
        }
    }
}
