using org.adempiere.webui.part;
using org.adempiere.webui.util;

namespace org.adempiere.webui.desktop;

/// <summary>Port of <c>org.adempiere.webui.desktop.TabbedDesktop</c> (353 J, partial): the tabbed desktop.</summary>
public abstract class TabbedDesktop : AbstractDesktop
{
    /// <summary>The window container.</summary>
    protected WindowContainer? windowContainer;

    /// <summary>Java <c>TabbedDesktop()</c>.</summary>
    protected TabbedDesktop()
    {
        windowContainer = new WindowContainer();
    }

    /// <summary>Java <c>openWindow(int)</c>.</summary>
    public override object? openWindow(int windowId) => openWindow(windowId, null);

    /// <summary>Java <c>openWindow(int, MQuery)</c>.</summary>
    public override object? openWindow(int windowId, Compiere.Model.MQuery? query) => new org.adempiere.webui.window.ADWindow(new Dictionary<string, object?>(), windowId);

    /// <summary>Java <c>openProcessDialog(int, boolean)</c>.</summary>
    public override object? openProcessDialog(int processId, bool soTrx) => null;

    /// <summary>Java <c>openForm(int)</c>.</summary>
    public override object? openForm(int formId) => null;

    /// <summary>Java <c>openBrowse(int, Boolean)</c>.</summary>
    public override object? openBrowse(int browseId, bool? isSOTrx) => null;

    /// <summary>Java <c>openWorkflow(int)</c>.</summary>
    public override void openWorkflow(int workflowId)
    {
    }

    /// <summary>Java <c>openTask(int)</c>.</summary>
    public override void openTask(int taskId)
    {
    }

    /// <inheritdoc />
    public override void showURL(string? url, string? title, bool closeable)
    {
    }

    /// <summary>Java <c>showZoomWindow(int AD_Window_ID, MQuery query)</c>: opens the zoom window (the port opens the window
    /// panel for the query).</summary>
    public override void showZoomWindow(int windowId, Compiere.Model.MQuery? query) => openWindow(windowId, query);

    /// <summary>Java <c>showWindow(int AD_Window_ID, MQuery query)</c>: opens the window for the query.</summary>
    public virtual void showWindow(int adWindowId, Compiere.Model.MQuery? query) => openWindow(adWindowId, query);

    /// <summary>Java <c>showEmbedded(Window window)</c>: adds a window as a tab (title from the window).</summary>
    protected override void showEmbedded(object? window)
    {
        preOpenNewTab();
        windowContainer?.addWindow(window, (window as org.adempiere.webui.component.Window)?.Title, true);
    }

    /// <summary>Java <c>closeActiveWindow()</c>: closes the selected tab in the window container.</summary>
    public override bool closeActiveWindow()
    {
        if (windowContainer?.getSelectedTab() is not null)
        {
            return windowContainer.closeActiveWindow();
        }

        return false;
    }

    /// <summary>Java <c>getActiveWindow()</c>: the component of the selected tab.</summary>
    public object? getActiveWindow() => windowContainer?.getSelectedTab();

    /// <summary>Java <c>closeWindow(int windowNo)</c>: closes the window (the port unregisters it from the window map;
    /// the tab-to-window-number link is not modelled by the port's WindowContainer).</summary>
    public override bool closeWindow(int windowNo)
    {
        if (windowContainer is not null && windowContainer.getSelectedTab() is not null)
        {
            _ = windowContainer.closeActiveWindow();
        }

        return base.closeWindow(windowNo);
    }

    /// <summary>Java <c>preOpenNewTab()</c> - empty in Java.</summary>
    protected virtual void preOpenNewTab()
    {
    }
}
