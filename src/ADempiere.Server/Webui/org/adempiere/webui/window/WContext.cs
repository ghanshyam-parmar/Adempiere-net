using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.window;

/// <summary>Port of <c>org.adempiere.webui.window.WContext</c> (108 J, partial): the context (settings) window.</summary>
public class WContext : Component.Window
{
    /// <summary>Java <c>WContext()</c>.</summary>
    public WContext()
    {
        shadow = false;
    }

    /// <summary>Java <c>onEvent(Event event)</c>: closes the context dialog on OK.</summary>
    public void onEvent(object? evt)
    {
        if (evt is string id && id == Component.ConfirmPanel.A_OK)
        {
            dispose();
        }
    }
}
