namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.zkoss.zul.Separator</c> stand-in: the visual separator between BOM items / feature groups.</summary>
public class Separator : HtmlBasedComponent
{
    /// <summary>Whether the separator is drawn as a bar (Java ZK <c>setBar(boolean)</c>).</summary>
    public bool Bar { get; private set; }

    /// <summary>Java ZK <c>setBar(boolean)</c>.</summary>
    public void setBar(bool bar) => Bar = bar;

    /// <summary>Java ZK <c>isBar()</c>.</summary>
    public bool isBar() => Bar;
}
