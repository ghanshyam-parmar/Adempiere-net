using System.Xml;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Util;

namespace Adempiere.Pipo.Handler;

/// <summary>
/// Export an <c>AD_Window</c> record with its tabs (and their table) and the fields of every tab.
/// Port of <c>org.adempiere.pipo.handler.WindowElementHandler</c>.
/// </summary>
/// <remarks>
/// Substitutions:
/// <list type="bullet">
/// <item><c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/>;
/// <c>javax.xml.transform.sax.TransformerHandler</c> → <see cref="XmlWriter"/>; the cast of the
/// <c>PackOutProcess</c> context entry becomes an <c>as</c> lookup; the Java <c>@Override create</c> hides the
/// non-virtual staged <see cref="GenericPOHandler.Create(IDictionary{string, object?}, XmlWriter)"/> with
/// <see langword="new"/> (see <see cref="FormElementHandler"/>).</item>
/// <item><c>MWindow.getTabs</c> returns the generated <see cref="X_AD_Tab"/> rows in this port (the port's
/// <c>MWindow</c> does not build <c>MTab</c> instances); each row is re-read through the
/// <see cref="MTab"/> constructor so that <c>getFields</c> is available, and the tab itself is exported from the row
/// the window query returned (same record).</item>
/// <item><c>MTab.getFields</c> → <see cref="MTab.GetFields"/>; <c>MField.getAD_Field_ID</c> → the generated
/// <c>X_AD_Field.AD_Field_ID</c> property.</item>
/// </list>
/// </remarks>
public class WindowElementHandler : GenericPOHandler
{
    /// <summary>Create the window element.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="document">Output writer.</param>
    public new void Create(IDictionary<string, object?> ctx, XmlWriter document)
    {
        var windowId = Env.GetContextAsInt(ctx, "AD_Window_ID");
        var packOut = ctx.TryGetValue("PackOutProcess", out var packOutValue) ? packOutValue as PackOut : null;
        if (packOut is null)
        {
            packOut = new PackOut();
            packOut.SetLocalContext(ctx);
        }

        //	Task
        packOut.CreateGenericPO(document, I_AD_Window.Table_ID, windowId, true, null);
        var window = new MWindow(ctx, windowId, null);
        //	For tabs
        foreach (var tabRow in window.GetTabs(true, null))
        {
            if (tabRow.AD_Table_ID > 0)
            {
                packOut.CreateTable(tabRow.AD_Table_ID, document);
            }

            //	Create Tab
            packOut.CreateGenericPO(document, tabRow, true, null);
            var tab = new MTab(ctx, tabRow.AD_Tab_ID, null);
            foreach (var field in tab.GetFields(true, null))
            {
                packOut.CreateGenericPO(document, I_AD_Field.Table_ID, field.AD_Field_ID, true, null);
            }
        }
    }
}
