namespace org.adempiere.webui;

/// <summary>Substitute for ZK's <c>org.zkoss.zk.ui.util.ContextProvider</c>.</summary>
public interface IContextProvider
{
    /// <summary>Java <c>getContext()</c>.</summary>
    IDictionary<string, string> GetContext();

    /// <summary>Java <c>showURL(String)</c>.</summary>
    void ShowURL(string url);

    /// <summary>Java <c>showURL(String, String)</c>.</summary>
    void ShowURL(string url, string title);
}
