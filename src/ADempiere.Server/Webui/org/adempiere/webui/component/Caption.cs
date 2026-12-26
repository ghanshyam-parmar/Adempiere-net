namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.zkoss.zul.Caption</c> stand-in for the BOM-drop form: the caption label of a
/// <see cref="Groupbox"/>.</summary>
public class Caption : HtmlBasedComponent
{
    private string? label;

    /// <summary>Java ZK <c>Caption()</c>.</summary>
    public Caption()
    {
    }

    /// <summary>Java ZK <c>Caption(String label)</c>.</summary>
    public Caption(string? label) => this.label = label;

    /// <summary>Java ZK <c>getLabel()</c>.</summary>
    public string? getLabel() => label;

    /// <summary>Java ZK <c>setLabel(String)</c>.</summary>
    public void setLabel(string? label) => this.label = label;
}
