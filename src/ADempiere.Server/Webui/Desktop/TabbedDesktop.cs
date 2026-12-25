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
    }

    /// <summary>Java <c>openWindow(int)</c>.</summary>
    public virtual object? openWindow(int windowId) => openWindow(windowId, null);

    /// <summary>Java <c>openWindow(int, MQuery)</c>.</summary>
    public virtual object? openWindow(int windowId, Compiere.Model.MQuery? query) => new org.adempiere.webui.window.ADWindow(new Dictionary<string, object?>(), windowId);

    /// <summary>Java <c>openProcessDialog(int, boolean)</c>.</summary>
    public virtual object? openProcessDialog(int processId, bool soTrx) => null;

    /// <summary>Java <c>openForm(int)</c>.</summary>
    public virtual object? openForm(int formId) => null;

    /// <summary>Java <c>openBrowse(int, Boolean)</c>.</summary>
    public virtual object? openBrowse(int browseId, bool? isSOTrx) => null;

    /// <summary>Java <c>openWorkflow(int)</c>.</summary>
    public virtual void openWorkflow(int workflowId)
    {
    }

    /// <summary>Java <c>openTask(int)</c>.</summary>
    public virtual void openTask(int taskId)
    {
    }

    /// <inheritdoc />
    public override void showURL(string? url, string? title, bool closeable)
    {
    }
}

