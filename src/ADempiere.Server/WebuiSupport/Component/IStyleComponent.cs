using System.Drawing;

namespace org.adempiere.webui.component;

/// <summary>Substitute for the ZK <c>HtmlBasedComponent</c> style access used by ZkCssHelper.</summary>
public interface IStyleComponent
{
    /// <summary>Java <c>getStyle()</c>.</summary>
    string? GetStyle();

    /// <summary>Java <c>setStyle(String)</c>.</summary>
    void SetStyle(string? style);
}
