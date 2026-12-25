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

