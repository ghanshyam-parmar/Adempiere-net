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
}

