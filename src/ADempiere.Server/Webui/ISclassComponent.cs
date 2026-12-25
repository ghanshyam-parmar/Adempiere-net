namespace org.adempiere.webui;

/// <summary>Substitute for the ZK <c>HtmlBasedComponent.getSclass/setSclass</c> used by LayoutUtils.addSclass/hasSclass.</summary>
public interface ISclassComponent
{
    /// <summary>Java <c>getSclass()</c>.</summary>
    string? getSclass();

    /// <summary>Java <c>setSclass(String)</c>.</summary>
    void setSclass(string? sclass);
}
