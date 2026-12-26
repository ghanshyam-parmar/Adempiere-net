namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.Panel</c> (43 J): a Div with the horizontal/vertical constants.</summary>
public class Panel : HtmlBasedComponent
{
    /// <summary>Horizontal.</summary>
    public const string HORIZONTAL = "horizontal";

    /// <summary>Vertical.</summary>
    public const string VERTICAL = "vertical";

    /// <summary>Alignment (Java ZK <c>getAlign()</c>/<c>setAlign(String)</c>).</summary>
    public string? Align { get; private set; }

    /// <summary>Java ZK <c>setAlign(String)</c>.</summary>
    public void setAlign(string? align) => Align = align;
}
