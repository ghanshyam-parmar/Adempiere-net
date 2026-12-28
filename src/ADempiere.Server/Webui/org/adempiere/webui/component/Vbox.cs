namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.zkoss.zul.Vbox</c> stand-in: a vertical box container.</summary>
public class Vbox : HtmlBasedComponent
{
    /// <summary>Pack (Java ZK <c>getPack()</c>/<c>setPack(String)</c>).</summary>
    public string? Pack { get; private set; }

    /// <summary>Java ZK <c>setPack(String)</c>.</summary>
    public void setPack(string? pack) => Pack = pack;

    /// <summary>Java ZK <c>getPack()</c>.</summary>
    public string? getPack() => Pack;

    /// <summary>Alignment (Java ZK <c>getAlign()</c>/<c>setAlign(String)</c>).</summary>
    public string? Align { get; private set; }

    /// <summary>Java ZK <c>setAlign(String)</c>.</summary>
    public void setAlign(string? align) => Align = align;

    /// <summary>Java ZK <c>getAlign()</c>.</summary>
    public string? getAlign() => Align;
}
