using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.panel;

/// <summary>
/// Port of <c>org.adempiere.webui.panel.AbstractADWindowPanel</c> (2551 J, partial): the abstract window panel - toolbar, ADTab,
/// status bar, title, grid window, initPanel/initTab, the navigation/toolbar callbacks. The ZK layout/rendering is not ported.
/// </summary>
public abstract class AbstractADWindowPanel
{
    /// <summary>The window number.</summary>
    public int windowNo { get; protected set; }

    /// <summary>The context (Java Properties ctx).</summary>
    public IDictionary<string, object?>? Ctx { get; protected set; }

    /// <summary>The status bar (Java protected StatusBarPanel statusBar).</summary>
    protected StatusBarPanel? statusBar;

    /// <summary>The tab (Java protected IADTab adTab).</summary>
    protected object? adTab;

    /// <summary>The toolbar (Java protected CWindowToolbar toolbar).</summary>
    protected object? toolbar;

    /// <summary>The title (Java protected String title).</summary>
    protected string? title;

    /// <summary>The grid window.</summary>
    protected GridWindow? gridWindow;

    /// <summary>Java ctor.</summary>
    protected AbstractADWindowPanel(IDictionary<string, object?> ctx, int windowNo)
    {
        Ctx = ctx;
        this.windowNo = windowNo;
    }

    /// <summary>Parameterless ctor (the port's subclasses use it before the context is set).</summary>
    protected AbstractADWindowPanel()
    {
    }

    /// <summary>Java <c>getStatusBar()</c>.</summary>
    public StatusBarPanel? getStatusBar() => statusBar;

    /// <summary>Java <c>getTitle()</c>.</summary>
    public string? getTitle() => title;

    /// <summary>Java <c>isEmbedded()</c>.</summary>
    public bool isEmbedded() => false;

    /// <summary>Java abstract <c>createADTab()</c>.</summary>
    protected abstract object? createADTab();

    /// <summary>Java <c>initPanel(int adWindowId, MQuery query)</c>.</summary>
    public virtual bool initPanel(int adWindowId, MQuery? query) => true;

    /// <summary>Java <c>initTab(MQuery, int tabIndex)</c>.</summary>
    protected void initTab(MQuery? query, int tabIndex)
    {
    }

    /// <summary>Java <c>onDetailRecord()</c>.</summary>
    public void onDetailRecord() { }

    /// <summary>Java <c>onParentRecord()</c>.</summary>
    public void onParentRecord() { }

    /// <summary>Java <c>onFirst()</c>.</summary>
    public void onFirst() { }

    /// <summary>Java <c>onLast()</c>.</summary>
    public void onLast() { }

    /// <summary>Java <c>onNext()</c>.</summary>
    public void onNext() { }

    /// <summary>Java <c>onPrevious()</c>.</summary>
    public void onPrevious() { }

    /// <summary>Java <c>onRefresh()</c>.</summary>
    public void onRefresh() { }

    /// <summary>Java <c>onSave()</c>.</summary>
    public void onSave() { }

    /// <summary>Java <c>onNew()</c>.</summary>
    public void onNew() { }

    /// <summary>Java <c>onDelete()</c>.</summary>
    public void onDelete() { }
}
