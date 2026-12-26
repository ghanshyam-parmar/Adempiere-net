using org.adempiere.webui.part;
using org.adempiere.webui.util;

namespace org.adempiere.webui.desktop;

/// <summary>Port of <c>org.adempiere.webui.desktop.NavBarDesktop</c> (519 J, partial).</summary>
public class NavBarDesktop : TabbedDesktop
{
    /// <summary>Java ctor.</summary>
    public NavBarDesktop()
    {
    }

    /// <summary>Java <c>doCreatePart(Component)</c>.</summary>
    protected override object? doCreatePart(object? parent) => this;

    /// <inheritdoc />
    public override object? getComponent() => this;

    /// <summary>Java <c>onServerPush(ServerPushTemplate)</c>.</summary>
    public override void onServerPush(ServerPushTemplate template)
    {
    }

    /// <summary>Java <c>logout()</c>.</summary>
    public override void logout()
    {
    }

    /// <summary>Java <c>updateUI()</c>.</summary>
    public void updateUI()
    {
    }

    /// <summary>Java <c>autoHideMenu()</c>: hide the collapsed west menu (the ZK javascript hook is not ported).</summary>
    private void autoHideMenu()
    {
    }

    /// <summary>Java <c>openWindow(int)</c>: autoHideMenu + super.openWindow.</summary>
    public override object? openWindow(int windowId)
    {
        autoHideMenu();
        return base.openWindow(windowId);
    }

    /// <summary>Java <c>openForm(int)</c>: autoHideMenu + super.openForm.</summary>
    public override object? openForm(int formId)
    {
        autoHideMenu();
        return base.openForm(formId);
    }

    /// <summary>Java <c>openBrowse(int, Boolean)</c>: autoHideMenu + super.openBrowse.</summary>
    public override object? openBrowse(int browseId, bool? isSOTrx)
    {
        autoHideMenu();
        return base.openBrowse(browseId, isSOTrx);
    }

    /// <summary>Java <c>openProcessDialog(int, boolean)</c>: autoHideMenu + super.openProcessDialog.</summary>
    public override object? openProcessDialog(int processId, bool soTrx)
    {
        autoHideMenu();
        return base.openProcessDialog(processId, soTrx);
    }

    /// <summary>Java <c>openTask(int)</c>: autoHideMenu + super.openTask.</summary>
    public override void openTask(int taskId)
    {
        autoHideMenu();
        base.openTask(taskId);
    }

    /// <summary>Java <c>openWorkflow(int)</c>: autoHideMenu + super.openWorkflow.</summary>
    public override void openWorkflow(int workflowId)
    {
        autoHideMenu();
        base.openWorkflow(workflowId);
    }

    /// <summary>Java page (Page; the ZK layout is not ported).</summary>
    private object? m_page;

    /// <summary>Java <c>setPage(Page page)</c>.</summary>
    public override void setPage(object? page) => m_page = page;

    /// <summary>Java <c>onEvent(Event event)</c>: menu selection events (the ZK Event type is not ported).</summary>
    public void onEvent(object? eventArg)
    {
    }
}



