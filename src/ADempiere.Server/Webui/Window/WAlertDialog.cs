using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.window;

/// <summary>Port of <c>org.adempiere.webui.window.WAlertDialog</c> (84 J, partial): the alert dialog window.</summary>
public class WAlertDialog : Component.Window
{
    /// <summary>The alert text.</summary>
    public string? Text { get; }

    /// <summary>Java ctor.</summary>
    public WAlertDialog(string? text)
    {
        Title = "Note";
        Text = text;
    }
}
