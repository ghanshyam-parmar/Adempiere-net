using Component = org.adempiere.webui.component;
namespace org.adempiere.webui.window;

/// <summary>Port of <c>org.adempiere.webui.window.WPreference</c> (140 J, partial): the preference popup.</summary>
public class WPreference
{
    /// <summary>The page (Java ZK <c>getPage()</c>/<c>setPage(Page)</c>).</summary>
    public object? Page { get; private set; }

    /// <summary>Java ZK <c>setPage(Page)</c>.</summary>
    public void setPage(object? page) => Page = page;

    /// <summary>The reference opened against (Java ZK <c>open(Component ref)</c>).</summary>
    public object? Reference { get; private set; }

    /// <summary>Java ZK <c>open(Component ref)</c>: records the popup reference (the ZK popup rendering is not ported).
    /// </summary>
    public void open(object? reference) => Reference = reference;

    /// <summary>Java ZK <c>detach()</c>: marks the popup detached.</summary>
    public void detach() => Detached = true;

    /// <summary>Whether <see cref="detach"/> was called (port-only).</summary>
    public bool Detached { get; private set; }

    /// <summary>Java <c>WPreference()</c>.</summary>
    public WPreference()
    {
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void onEvent(object? e)
    {
    }
}
