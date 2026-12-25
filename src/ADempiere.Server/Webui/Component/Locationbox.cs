namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.Locationbox</c> (164 J): the EditorBox with the url/route-url buttons.</summary>
public class Locationbox : EditorBox
{
    /// <summary>The url button.</summary>
    public Button? UrlButton { get; set; }

    /// <summary>The route url button.</summary>
    public Button? RouteUrlButton { get; set; }

    /// <summary>Java <c>Locationbox()</c>.</summary>
    public Locationbox()
    {
    }

    /// <summary>Java <c>Locationbox(String text)</c>.</summary>
    public Locationbox(string text) => Text = text;

    /// <summary>Java <c>setButtonUrlImage(String imageSrc)</c>.</summary>
    public void SetButtonUrlImage(string? imageSrc) => UrlButton = new Button { Label = imageSrc };
}
