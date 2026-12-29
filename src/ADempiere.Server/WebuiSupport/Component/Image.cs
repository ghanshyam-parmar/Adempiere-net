namespace org.adempiere.webui.component;

/// <summary>
/// Port of the ZK <c>Image</c> component (org.zkoss.zul.Image) as used by the ported zkwebui classes: the image source
/// and the inherited visibility/style state of <see cref="HtmlBasedComponent"/> (the ZK DOM rendering is not ported).
/// </summary>
public class Image : HtmlBasedComponent
{
    /// <summary>The image content (Java ZK <c>getContent()</c>/<c>setContent(Object)</c>): the <c>AImage</c> stand-in.</summary>
    public object? Content { get; private set; }

    /// <summary>Java ZK <c>getContent()</c>.</summary>
    public object? getContent() => Content;

    /// <summary>Java ZK <c>setContent(Object)</c>.</summary>
    public void setContent(object? content) => Content = content;

    /// <summary>The image source (Java ZK <c>getSrc()</c>/<c>setSrc(String)</c>).</summary>
    public string? Src { get; private set; }

    /// <summary>Java ZK <c>setSrc(String)</c>.</summary>
    public void setSrc(string? src) => Src = src;

    /// <summary>Java ZK <c>getSrc()</c>.</summary>
    public string? getSrc() => Src;
}
