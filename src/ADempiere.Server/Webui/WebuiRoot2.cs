namespace Adempiere.Server.Webui;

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

/// <summary>
/// Port of <c>org.adempiere.webui.ServerContextCallback</c> (53 J): Java's InvocationHandler proxy over ServerContext.getCurrentInstance().
/// </summary>
/// <remarks>
/// The Java class is a <c>java.lang.reflect.InvocationHandler</c> used with a ByteBuddy-generated Properties subclass
/// (<c>ZkContextProvider</c>). .NET has no dynamic proxy of that shape: the port keeps the two fast paths (getProperty(String) and
/// getProperty(String, String)) as <see cref="Invoke"/> over the context dictionary; other methods return null (Java reflects on
/// Properties - there is no such dictionary method surface here).
/// </remarks>
public class ServerContextCallback
{
    /// <summary>The Java <c>invoke(proxy, method, args)</c>.</summary>
    public object? Invoke(IDictionary<string, string> context, string methodName, object?[]? args)
    {
        if (methodName == "getProperty")
        {
            if (args is [string key])
            {
                return context.TryGetValue(key, out var value) ? value : null;
            }

            if (args is [string key2, string defaultProperty])
            {
                return context.TryGetValue(key2, out var value) ? value : defaultProperty;
            }
        }

        return null;
    }
}

/// <summary>
/// Port of <c>org.adempiere.webui.ZkContextProvider</c> (76 J): the ZK ContextProvider exposing the server context and showURL.
/// </summary>
/// <remarks>
/// Java builds a ByteBuddy Properties subclass whose every method goes through <see cref="ServerContextCallback"/>; the port uses a
/// <see cref="Dictionary{TKey,TValue}"/> context + the callback. <c>showURL</c> is Java's
/// <c>SessionManager.getAppDesktop().showURL(url, title, true)</c> - the session package is a later port, so the request is recorded and
/// raised through <see cref="ShowUrlRequested"/>.
/// </remarks>
public class ZkContextProvider : IContextProvider
{
    private static readonly ServerContextCallback Callback = new();

    private static readonly Dictionary<string, string> Context = new();

    /// <summary>The callback used for the context access (Java <c>callback</c>).</summary>
    public static ServerContextCallback GetCallback() => Callback;

    /// <summary>The URL the last showURL call asked for.</summary>
    public string? LastShowUrl { get; private set; }

    /// <summary>The title of the last showURL call.</summary>
    public string? LastShowUrlTitle { get; private set; }

    /// <summary>Raised with (url, title) so the UI can open the URL.</summary>
    public event Action<string, string>? ShowUrlRequested;

    /// <inheritdoc />
    public IDictionary<string, string> GetContext() => Context;

    /// <inheritdoc />
    public void ShowURL(string url) => ShowURL(url, string.Empty);

    /// <inheritdoc />
    public void ShowURL(string url, string title)
    {
        LastShowUrl = url;
        LastShowUrlTitle = title;
        ShowUrlRequested?.Invoke(url, title);
    }
}

/// <summary>Substitute for the ZK component <c>getUuid()</c> used by LayoutUtils.sendDeferLayoutEvent.</summary>
public interface ILayoutComponent
{
    /// <summary>Java <c>Component.getUuid()</c>.</summary>
    string? Uuid { get; }
}

/// <summary>Substitute for the ZK <c>HtmlBasedComponent.getSclass/setSclass</c> used by LayoutUtils.addSclass/hasSclass.</summary>
public interface ISclassComponent
{
    /// <summary>Java <c>getSclass()</c>.</summary>
    string? GetSclass();

    /// <summary>Java <c>setSclass(String)</c>.</summary>
    void SetSclass(string? sclass);
}

/// <summary>Port of <c>org.adempiere.webui.LayoutUtils</c> (75 J).</summary>
/// <remarks>
/// Java <c>sendDeferLayoutEvent</c> sends <c>ad_deferRenderBorderLayout('uuid', timeout);</c> through a ZK <c>AuScript</c>/<c>Clients.response</c>;
/// the port returns the JavaScript text (the caller evaluates it via JS interop). <c>makeRightAlign</c> wraps a Label into a
/// text-align:right Div - the port returns a <see cref="RightAlignedDiv"/> descriptor.
/// </remarks>
public static class LayoutUtils
{
    /// <summary>Builds the deferRenderBorderLayout script (Java <c>sendDeferLayoutEvent</c>).</summary>
    public static string SendDeferLayoutEvent(object? layout, int timeout)
    {
        var uuid = (layout as ILayoutComponent)?.Uuid ?? string.Empty;
        return "ad_deferRenderBorderLayout('" + uuid + "'," + timeout.ToString(System.Globalization.CultureInfo.InvariantCulture) + ");";
    }

    /// <summary>Adds a CSS class (Java <c>addSclass</c>).</summary>
    public static void AddSclass(string? cls, ISclassComponent target)
    {
        if (!HasSclass(cls, target))
        {
            var sclass = target.GetSclass();
            target.SetSclass(sclass is null ? cls : sclass + " " + cls);
        }
    }

    /// <summary>Whether the class is present (Java <c>hasSclass</c>).</summary>
    public static bool HasSclass(string? cls, ISclassComponent target)
    {
        var sclass = target.GetSclass() ?? string.Empty;
        return cls is null || (" " + sclass + " ").Contains(" " + cls + " ", StringComparison.Ordinal);
    }

    /// <summary>Wraps a Label in a right-aligned Div descriptor (Java <c>makeRightAlign</c>).</summary>
    public static RightAlignedDiv MakeRightAlign(object? label) => new(label);
}

/// <summary>The Div wrapper of LayoutUtils.makeRightAlign: label + style "text-align: right".</summary>
public sealed class RightAlignedDiv
{
    /// <summary>Creates the wrapper.</summary>
    public RightAlignedDiv(object? label) => Label = label;

    /// <summary>The wrapped label.</summary>
    public object? Label { get; }

    /// <summary>The Java div style.</summary>
    public string Style => "text-align: right";
}
