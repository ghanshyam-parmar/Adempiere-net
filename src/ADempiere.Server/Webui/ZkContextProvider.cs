namespace org.adempiere.webui;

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
    public static ServerContextCallback getCallback() => Callback;

    /// <summary>The URL the last showURL call asked for.</summary>
    public string? lastShowUrl { get; private set; }

    /// <summary>The title of the last showURL call.</summary>
    public string? lastShowUrlTitle { get; private set; }

    /// <summary>Raised with (url, title) so the UI can open the URL.</summary>
    public event Action<string, string>? ShowUrlRequested;

    /// <inheritdoc />
    public IDictionary<string, string> getContext() => Context;

    /// <inheritdoc />
    public void showURL(string url) => showURL(url, string.Empty);

    /// <inheritdoc />
    public void showURL(string url, string title)
    {
        lastShowUrl = url;
        lastShowUrlTitle = title;
        ShowUrlRequested?.Invoke(url, title);
    }
}

