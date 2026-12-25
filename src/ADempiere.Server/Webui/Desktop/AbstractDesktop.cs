using org.adempiere.webui.part;
using org.adempiere.webui.util;

namespace org.adempiere.webui.desktop;

/// <summary>Port of <c>org.adempiere.webui.desktop.AbstractDesktop</c> (276 J, partial): the abstract desktop.</summary>
public abstract class AbstractDesktop : AbstractUIPart, IDesktop
{
    private readonly Dictionary<int, object?> windows = [];
    private ClientInfo? clientInfo;
    private int nextWindowNo = 1;

    /// <summary>Java <c>AbstractDesktop()</c>.</summary>
    public AbstractDesktop()
    {
    }

    /// <inheritdoc />
    public virtual void OnMenuSelected(int menuId)
    {
    }

    /// <inheritdoc />
    public ClientInfo? GetClientInfo() => clientInfo;

    /// <summary>Java <c>setClientInfo(ClientInfo)</c>.</summary>
    public void SetClientInfo(ClientInfo? info) => clientInfo = info;

    /// <inheritdoc />
    public int RegisterWindow(object? win)
    {
        var windowNo = nextWindowNo++;
        windows[windowNo] = win;
        return windowNo;
    }

    /// <summary>Java <c>unregisterWindow(int)</c>.</summary>
    public void UnregisterWindow(int windowNo) => windows.Remove(windowNo);

    /// <inheritdoc />
    public object? FindWindow(int windowNo) => windows.TryGetValue(windowNo, out var win) ? win : null;

    /// <summary>Java <c>showWindow(Window)</c>.</summary>
    public void ShowWindow(object? win)
    {
    }

    /// <summary>Java <c>showWindow(Window, String)</c>.</summary>
    public void ShowWindow(object? win, string? position)
    {
    }

    /// <inheritdoc />
    public virtual bool CloseActiveWindow() => false;

    /// <inheritdoc />
    public virtual bool CloseWindow(int windowNo)
    {
        windows.Remove(windowNo);
        return true;
    }

    /// <inheritdoc />
    public virtual void ShowURL(string? url, string? title, bool closeable)
    {
    }
}

