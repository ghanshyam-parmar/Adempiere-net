namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.zkoss.zul.Separator</c> stand-in: the visual separator between BOM items / feature groups.</summary>
public class Separator : HtmlBasedComponent
{
    /// <summary>Orientation (Java ZK <c>Separator(String orient)</c>).</summary>
    public string? Orient { get; private set; }

    /// <summary>Java ZK <c>Separator(String orient)</c>.</summary>
    public Separator(string? orient)
    {
        Orient = orient;
    }

    /// <summary>Java ZK <c>Separator()</c>.</summary>
    public Separator()
    {
    }

    /// <summary>Whether the separator is drawn as a bar (Java ZK <c>setBar(boolean)</c>).</summary>
    public bool Bar { get; private set; }

    /// <summary>Java ZK <c>setBar(boolean)</c>.</summary>
    public void setBar(bool bar) => Bar = bar;

    /// <summary>Java ZK <c>isBar()</c>.</summary>
    public bool isBar() => Bar;

    /// <summary>Java ZK <c>getOrient()</c>.</summary>
    public string? getOrient() => Orient;

    /// <summary>Java ZK <c>setOrient(String)</c>: "vertical" for the WAcctViewer query/display split.</summary>
    public void setOrient(string? orient) => Orient = orient;
}
