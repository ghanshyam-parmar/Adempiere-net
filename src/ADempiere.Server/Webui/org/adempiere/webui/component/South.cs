namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.zkoss.zkex.zul.South</c> stand-in: the south region of a <see cref="Borderlayout"/>.</summary>
public class South : HtmlBasedComponent
{
    /// <summary>Border (Java ZK <c>setBorder(String)</c>).</summary>
    public string? Border { get; private set; }

    /// <summary>Java ZK <c>setBorder(String)</c>.</summary>
    public void setBorder(string? border) => Border = border;
}
