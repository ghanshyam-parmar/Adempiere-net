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

    /// <summary>Java <c>onEvent(Event event)</c>: closes the dialog on OK (the event target is passed as the control id).</summary>
    public void onEvent(object? eventArg)
    {
        if (eventArg is string id && id == Component.ConfirmPanel.A_OK)
        {
            dispose();
        }
    }
}
