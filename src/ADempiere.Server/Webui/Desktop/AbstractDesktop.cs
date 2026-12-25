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
    public virtual void onMenuSelected(int menuId)
    {
    }

    /// <inheritdoc />
    public virtual void onServerPush(ServerPushTemplate template)
    {
    }


    /// <inheritdoc />
    public ClientInfo? getClientInfo() => clientInfo;

    /// <summary>Java <c>setClientInfo(ClientInfo)</c>.</summary>
    public void setClientInfo(ClientInfo? info) => clientInfo = info;

    /// <inheritdoc />
    public int registerWindow(object? win)
    {
        var windowNo = nextWindowNo++;
        windows[windowNo] = win;
        return windowNo;
    }

    /// <summary>Java <c>unregisterWindow(int)</c>.</summary>
    public void unregisterWindow(int windowNo) => windows.Remove(windowNo);

    /// <inheritdoc />
    public object? findWindow(int windowNo) => windows.TryGetValue(windowNo, out var win) ? win : null;

    /// <summary>Java <c>showWindow(Window)</c>.</summary>
    public virtual void showWindow(object? win)
    {
    }

    /// <inheritdoc />
    public virtual void showZoomWindow(int windowId, Compiere.Model.MQuery? query)
    {
    }

    /// <summary>Java <c>showWindow(Window, String)</c>.</summary>
    public virtual void showWindow(object? win, string? position)
    {
    }

    /// <inheritdoc />
    public virtual bool closeActiveWindow() => false;

    /// <inheritdoc />
    public virtual bool closeWindow(int windowNo)
    {
        windows.Remove(windowNo);
        return true;
    }

    /// <inheritdoc />
    public virtual void showURL(string? url, string? title, bool closeable)
    {
    }

    /// <inheritdoc />
    public virtual void logout()
    {
    }
}

