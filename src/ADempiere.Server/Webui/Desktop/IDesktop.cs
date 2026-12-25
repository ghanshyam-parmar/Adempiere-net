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
    ClientInfo? GetClientInfo();

    /// <summary>Java <c>onMenuSelected(int nodeId)</c>.</summary>
    void OnMenuSelected(int nodeId);

    /// <summary>Java <c>registerWindow(Object window)</c>.</summary>
    int RegisterWindow(object? window);

    /// <summary>Java <c>findWindow(int WindowNo)</c>.</summary>
    object? FindWindow(int windowNo);

    /// <summary>Java <c>closeActiveWindow()</c>.</summary>
    bool CloseActiveWindow();

    /// <summary>Java <c>closeWindow(int windowNo)</c>.</summary>
    bool CloseWindow(int windowNo);

    /// <summary>Java <c>showURL(String, String, boolean)</c>.</summary>
    void ShowURL(string? url, string? title, bool closeable);
}

