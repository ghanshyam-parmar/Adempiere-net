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

    /// <summary>Java <c>setPage(Page page)</c>: attaches the desktop to the page (the ZK page binding is not ported).</summary>
    public virtual void setPage(object? page)
    {
    }

    /// <summary>Java <c>openProcessDialog(int processId, boolean soTrx)</c>: opens the process dialog (overridden by the
    /// desktop implementations).</summary>
    public virtual object? openProcessDialog(int processId, bool soTrx) => null;

    /// <summary>Java <c>openForm(int formId)</c>: opens the form (overridden by the desktop implementations).</summary>
    public virtual object? openForm(int formId) => null;

    /// <summary>Java <c>openBrowse(int AD_Browse_ID, Boolean isSOTrx)</c> (overridden by the desktop implementations).</summary>
    public virtual object? openBrowse(int adBrowseId, bool? isSoTrx) => null;

    /// <summary>Java <c>openWindow(int windowId)</c> (overridden by the desktop implementations).</summary>
    public virtual object? openWindow(int windowId) => null;

    /// <summary>Java <c>openWindow(int windowId, MQuery query)</c> (overridden by the desktop implementations).</summary>
    public virtual object? openWindow(int windowId, Compiere.Model.MQuery? query) => null;

    /// <summary>Java <c>openTask(int task_ID)</c> (overridden by the desktop implementations).</summary>
    public virtual void openTask(int taskId)
    {
    }

    /// <summary>Java <c>openWorkflow(int workflow_ID)</c> (overridden by the desktop implementations).</summary>
    public virtual void openWorkflow(int workflowId)
    {
    }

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

    /// <summary>Java abstract <c>showEmbedded(Window win)</c> (default no-op in the port).</summary>
    protected virtual void showEmbedded(object? win)
    {
    }

    /// <summary>Java <c>showModal(Window win)</c>: falls back to highlighted (the ZK doModal is not ported).</summary>
    protected virtual void showModal(object? win) => showHighlighted(win, null);

    /// <summary>Java <c>showHighlighted(Window win, String position)</c>: shows the window highlighted at the position
    /// (AEnv.showScreen).</summary>
    protected virtual void showHighlighted(object? win, string? position)
        => org.adempiere.webui.apps.AEnv.showScreen(win, position ?? "center");

    /// <summary>Java <c>showOverlapped(Window win, String position)</c>.</summary>
    protected virtual void showOverlapped(object? win, string? position)
        => org.adempiere.webui.apps.AEnv.showScreen(win, position ?? "center");

    /// <summary>Java <c>showPopup(Window win, String position)</c>.</summary>
    protected virtual void showPopup(object? win, string? position)
        => org.adempiere.webui.apps.AEnv.showScreen(win, position ?? "center");

    /// <summary>Java <c>stripHtml(String htmlString, boolean all)</c>: removes the html/body/head tags and, when all,
    /// encodes &gt; and &lt;.</summary>
    protected string stripHtml(string? htmlString, bool all)
    {
        var result = htmlString ?? string.Empty;
        result = result.Replace("<html>", string.Empty).Replace("</html>", string.Empty)
            .Replace("<body>", string.Empty).Replace("</body>", string.Empty)
            .Replace("<head>", string.Empty).Replace("</head>", string.Empty);
        if (all)
        {
            result = result.Replace(">", "&gt;").Replace("<", "&lt;");
        }

        return result;
    }
}
