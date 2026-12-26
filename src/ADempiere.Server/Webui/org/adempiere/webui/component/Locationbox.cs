namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.Locationbox</c> (164 J): the EditorBox with the url/route-url buttons.</summary>
public class Locationbox : EditorBox
{
    /// <summary>The url button.</summary>
    public Button? urlButton { get; set; }

    /// <summary>The route url button.</summary>
    public Button? routeUrlButton { get; set; }

    /// <summary>Java <c>Locationbox()</c>.</summary>
    public Locationbox()
    {
    }

    /// <summary>Java <c>Locationbox(String text)</c>.</summary>
    public Locationbox(string text) => Text = text;

    /// <summary>Java <c>setButtonUrlImage(String imageSrc)</c>.</summary>
    public void setButtonUrlImage(string? imageSrc) => urlButton = new Button { Label = imageSrc };

    /// <summary>Java <c>setEnabled(boolean enabled)</c>: sets the enabled state of the location box and its URL buttons.</summary>
    public new void setEnabled(bool enabled)
    {
        base.setEnabled(enabled);
        urlButton?.setEnabled(enabled);
        routeUrlButton?.setEnabled(enabled);
    }

    /// <summary>Java <c>addEventListener(String evtnm, EventListener listener)</c>.</summary>
    public new bool addEventListener(string? evtnm, object? listener) => base.addEventListener(evtnm, listener);
}
