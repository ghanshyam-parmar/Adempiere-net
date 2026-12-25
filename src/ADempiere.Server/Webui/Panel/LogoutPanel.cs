using Component = org.adempiere.webui.component;
namespace org.adempiere.webui.panel;

/// <summary>Port of <c>org.adempiere.webui.panel.LogoutPanel</c> (62 J, partial).</summary>
public class LogoutPanel : Component.Panel
{
    /// <summary>The logout button (Java Button btnLogOut).</summary>
    public Component.Button? Button { get; private set; }

    /// <summary>Java ctor.</summary>
    public LogoutPanel()
    {
        Button = new Component.Button();
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }
}
