using Component = org.adempiere.webui.component;
using Compiere.Model;
using Compiere.Model.Core;

namespace org.adempiere.webui.window;

/// <summary>Port of <c>org.adempiere.webui.window.AboutWindow</c> (533 J, partial): the About window.</summary>
public class AboutWindow : Component.Window
{
    /// <summary>Java <c>AboutWindow()</c>.</summary>
    public AboutWindow()
    {
        Shadow = false;
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }
}
