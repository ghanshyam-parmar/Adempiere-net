namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.zkoss.zul.Hbox</c> stand-in: a horizontal box with the ZK width ratios.</summary>
public class Hbox : HtmlBasedComponent
{
    /// <summary>Widths (Java ZK <c>getWidths()</c>/<c>setWidths(String)</c>).</summary>
    public string? Widths { get; private set; }

    /// <summary>Java ZK <c>setWidths(String)</c>.</summary>
    public void setWidths(string? widths) => Widths = widths;

    /// <summary>Java ZK <c>getWidths()</c>.</summary>
    public string? getWidths() => Widths;

    /// <summary>Java ZK <c>getPack()</c>: the horizontal packing ("start", "center", "end").</summary>
    public string? Pack { get; private set; }

    /// <summary>Java ZK <c>setPack(String)</c>.</summary>
    public void setPack(string? pack) => Pack = pack;

    /// <summary>Java ZK <c>getPack()</c>.</summary>
    public string? getPack() => Pack;
}
