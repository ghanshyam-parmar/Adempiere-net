namespace org.adempiere.webui.component;

/// <summary>
/// Port of the ZK <c>Space</c> component (org.zkoss.zul.Space) as used by the ported zkwebui classes: an empty spacer
/// component carrying the inherited component state.
/// </summary>
public class Space : HtmlBasedComponent
{
    /// <summary>Spacing (Java ZK <c>getSpacing()</c>/<c>setSpacing(String)</c>).</summary>
    public string? Spacing { get; private set; }

    /// <summary>Java ZK <c>setSpacing(String)</c>.</summary>
    public void setSpacing(string? spacing) => Spacing = spacing;

    /// <summary>Java ZK <c>getSpacing()</c>.</summary>
    public string? getSpacing() => Spacing;

    /// <summary>Orientation (Java ZK <c>getOrient()</c>/<c>setOrient(String)</c>).</summary>
    public string? Orient { get; private set; }

    /// <summary>Java ZK <c>setOrient(String)</c>.</summary>
    public void setOrient(string? orient) => Orient = orient;

    /// <summary>Java ZK <c>getOrient()</c>.</summary>
    public string? getOrient() => Orient;
}
