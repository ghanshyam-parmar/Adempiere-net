using org.adempiere.webui.part;
using org.adempiere.webui.util;

namespace org.adempiere.webui.desktop;

/// <summary>Port of <c>org.adempiere.webui.desktop.IDesktop</c> (208 J): the desktop contract.</summary>
public interface IDesktop : UIPart
{
    /// <summary>desktop.windowno.</summary>
    public const string WINDOWNO_ATTRIBUTE = "desktop.windowno";

    /// <summary>ZK_DESKTOP_CLASS.</summary>
    public const string CLASS_NAME_KEY = "ZK_DESKTOP_CLASS";

    /// <summary>Java <c>getClientInfo()</c>.</summary>
    ClientInfo? getClientInfo();

    /// <summary>Java <c>onMenuSelected(int nodeId)</c>.</summary>
    void onMenuSelected(int nodeId);

    /// <summary>Java <c>registerWindow(Object window)</c>.</summary>
    int registerWindow(object? window);

    /// <summary>Java <c>findWindow(int WindowNo)</c>.</summary>
    object? findWindow(int windowNo);

    /// <summary>Java <c>closeActiveWindow()</c>.</summary>
    bool closeActiveWindow();

    /// <summary>Java <c>closeWindow(int windowNo)</c>.</summary>
    bool closeWindow(int windowNo);

    /// <summary>Java <c>showURL(String, String, boolean)</c>.</summary>
    void showURL(string? url, string? title, bool closeable);

    /// <summary>Java <c>onServerPush(ServerPushTemplate)</c>.</summary>
    void onServerPush(ServerPushTemplate template);

    /// <summary>Java <c>showWindow(Object window)</c>.</summary>
    void showWindow(object? window);

    /// <summary>Java <c>showWindow(Object window, String position)</c>.</summary>
    void showWindow(object? window, string? position);

    /// <summary>Java <c>showZoomWindow(int AD_Window_ID, MQuery query)</c>.</summary>
    void showZoomWindow(int windowId, Compiere.Model.MQuery? query);

    /// <summary>Java <c>logout()</c>.</summary>
    void logout();

    /// <summary>Java <c>unregisterWindow(int windowNo)</c>.</summary>
    void unregisterWindow(int windowNo);

    /// <summary>Java <c>openProcessDialog(int processId, boolean soTrx)</c>: opens the process dialog.</summary>
    object? openProcessDialog(int processId, bool soTrx);

    /// <summary>Java <c>openForm(int formId)</c>: opens the form.</summary>
    object? openForm(int formId);

    /// <summary>Java <c>openBrowse(int AD_Browse_ID, Boolean isSOTrx)</c>: opens the smart browser.</summary>
    object? openBrowse(int adBrowseId, bool? isSoTrx);

    /// <summary>Java <c>openWindow(int windowId)</c>: opens the window.</summary>
    object? openWindow(int windowId);

    /// <summary>Java <c>openWindow(int windowId, MQuery query)</c>: opens the window with a query.</summary>
    object? openWindow(int windowId, Compiere.Model.MQuery? query);

    /// <summary>Java <c>openTask(int task_ID)</c>: opens the operating system task window.</summary>
    void openTask(int taskId);

    /// <summary>Java <c>openWorkflow(int workflow_ID)</c>: opens the workflow.</summary>
    void openWorkflow(int workflowId);

    /// <summary>Java <c>getComponent()</c>: the root component of the desktop.</summary>
    new object? getComponent();

    /// <summary>Java <c>setPage(Page page)</c>: attached to page.</summary>
    void setPage(object? page);

    /// <summary>Java <c>setClientInfo(ClientInfo clientInfo)</c>.</summary>
    void setClientInfo(ClientInfo? clientInfo);
}
