namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.zkoss.zkex.zul.North</c> stand-in: the north region of a <see cref="Borderlayout"/>.</summary>
public class North : HtmlBasedComponent
{
    /// <summary>Border (Java ZK <c>setBorder(String)</c>).</summary>
    public string? Border { get; private set; }

    /// <summary>Flex (Java ZK <c>setFlex(boolean)</c>).</summary>
    public bool Flex { get; private set; }

    /// <summary>Java ZK <c>setBorder(String)</c>.</summary>
    public void setBorder(string? border) => Border = border;

    /// <summary>Java ZK <c>setFlex(boolean)</c>.</summary>
    public void setFlex(bool flex) => Flex = flex;
}
