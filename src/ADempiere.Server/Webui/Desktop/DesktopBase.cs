using Adempiere.Server.Webui.Part;
using org.adempiere.webui.util;

namespace Adempiere.Server.Webui.Desktop;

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

/// <summary>Port of <c>org.adempiere.webui.desktop.TabbedDesktop</c> (353 J, partial): the tabbed desktop.</summary>
public abstract class TabbedDesktop : AbstractDesktop
{
    /// <summary>The window container.</summary>
    protected WindowContainer? windowContainer;

    /// <summary>Java <c>TabbedDesktop()</c>.</summary>
    protected TabbedDesktop()
    {
    }

    /// <summary>Java <c>openWindow(int)</c>.</summary>
    public object? OpenWindow(int windowId) => OpenWindow(windowId, null);

    /// <summary>Java <c>openWindow(int, MQuery)</c>.</summary>
    public object? OpenWindow(int windowId, Compiere.Model.MQuery? query) => new org.adempiere.webui.window.ADWindow(new Dictionary<string, object?>(), windowId);

    /// <summary>Java <c>openProcessDialog(int, boolean)</c>.</summary>
    public object? OpenProcessDialog(int processId, bool soTrx) => null;

    /// <summary>Java <c>openForm(int)</c>.</summary>
    public object? OpenForm(int formId) => null;

    /// <summary>Java <c>openBrowse(int, Boolean)</c>.</summary>
    public object? OpenBrowse(int browseId, bool? isSOTrx) => null;

    /// <summary>Java <c>openWorkflow(int)</c>.</summary>
    public void OpenWorkflow(int workflowId)
    {
    }

    /// <summary>Java <c>openTask(int)</c>.</summary>
    public void OpenTask(int taskId)
    {
    }

    /// <inheritdoc />
    public override void ShowURL(string? url, string? title, bool closeable)
    {
    }
}

/// <summary>Port of <c>org.adempiere.webui.desktop.DefaultDesktop</c> (527 J, partial).</summary>
public class DefaultDesktop : TabbedDesktop
{
    /// <summary>Java ctor.</summary>
    public DefaultDesktop()
    {
    }

    /// <summary>Java <c>doCreatePart(Component)</c>.</summary>
    protected override object? DoCreatePart(object? parent) => this;

    /// <inheritdoc />
    public override object? GetComponent() => this;

    /// <inheritdoc />
    public override void OnMenuSelected(int menuId)
    {
    }

    /// <summary>Java <c>onServerPush(ServerPushTemplate)</c>.</summary>
    public void OnServerPush(ServerPushTemplate template)
    {
    }

    /// <summary>Java <c>logout()</c>.</summary>
    public void Logout()
    {
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }
}

/// <summary>Port of <c>org.adempiere.webui.desktop.NavBarDesktop</c> (519 J, partial).</summary>
public class NavBarDesktop : TabbedDesktop
{
    /// <summary>Java ctor.</summary>
    public NavBarDesktop()
    {
    }

    /// <summary>Java <c>doCreatePart(Component)</c>.</summary>
    protected override object? DoCreatePart(object? parent) => this;

    /// <inheritdoc />
    public override object? GetComponent() => this;

    /// <summary>Java <c>onServerPush(ServerPushTemplate)</c>.</summary>
    public void OnServerPush(ServerPushTemplate template)
    {
    }

    /// <summary>Java <c>logout()</c>.</summary>
    public void Logout()
    {
    }

    /// <summary>Java <c>updateUI()</c>.</summary>
    public void UpdateUI()
    {
    }
}

/// <summary>Port of <c>org.adempiere.webui.desktop.NavBar2Desktop</c> (499 J, partial).</summary>
public class NavBar2Desktop : TabbedDesktop
{
    /// <summary>Java ctor.</summary>
    public NavBar2Desktop()
    {
    }

    /// <summary>Java <c>doCreatePart(Component)</c>.</summary>
    protected override object? DoCreatePart(object? parent) => this;

    /// <inheritdoc />
    public override object? GetComponent() => this;

    /// <summary>Java <c>onServerPush(ServerPushTemplate)</c>.</summary>
    public void OnServerPush(ServerPushTemplate template)
    {
    }

    /// <summary>Java <c>logout()</c>.</summary>
    public void Logout()
    {
    }

    /// <summary>Java <c>updateUI()</c>.</summary>
    public void UpdateUI()
    {
    }
}


