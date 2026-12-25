using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace Adempiere.Server.Webui.Panel;

/// <summary>
/// Port of <c>org.adempiere.webui.panel.AbstractADWindowPanel</c> (2551 J, partial): the abstract window panel - toolbar, ADTab,
/// status bar, title, grid window, initPanel/initTab, the navigation/toolbar callbacks. The ZK layout/rendering is not ported.
/// </summary>
public abstract class AbstractADWindowPanel
{
    /// <summary>The window number.</summary>
    public int WindowNo { get; protected set; }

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
        WindowNo = windowNo;
    }

    /// <summary>Parameterless ctor (the port's subclasses use it before the context is set).</summary>
    protected AbstractADWindowPanel()
    {
    }

    /// <summary>Java <c>getStatusBar()</c>.</summary>
    public StatusBarPanel? GetStatusBar() => statusBar;

    /// <summary>Java <c>getTitle()</c>.</summary>
    public string? GetTitle() => title;

    /// <summary>Java <c>isEmbedded()</c>.</summary>
    public bool IsEmbedded() => false;

    /// <summary>Java abstract <c>createADTab()</c>.</summary>
    protected abstract object? CreateADTab();

    /// <summary>Java <c>initPanel(int adWindowId, MQuery query)</c>.</summary>
    public virtual bool InitPanel(int adWindowId, MQuery? query) => true;

    /// <summary>Java <c>initTab(MQuery, int tabIndex)</c>.</summary>
    protected void InitTab(MQuery? query, int tabIndex)
    {
    }

    /// <summary>Java <c>onDetailRecord()</c>.</summary>
    public void OnDetailRecord() { }

    /// <summary>Java <c>onParentRecord()</c>.</summary>
    public void OnParentRecord() { }

    /// <summary>Java <c>onFirst()</c>.</summary>
    public void OnFirst() { }

    /// <summary>Java <c>onLast()</c>.</summary>
    public void OnLast() { }

    /// <summary>Java <c>onNext()</c>.</summary>
    public void OnNext() { }

    /// <summary>Java <c>onPrevious()</c>.</summary>
    public void OnPrevious() { }

    /// <summary>Java <c>onRefresh()</c>.</summary>
    public void OnRefresh() { }

    /// <summary>Java <c>onSave()</c>.</summary>
    public void OnSave() { }

    /// <summary>Java <c>onNew()</c>.</summary>
    public void OnNew() { }

    /// <summary>Java <c>onDelete()</c>.</summary>
    public void OnDelete() { }
}

/// <summary>Port of <c>org.adempiere.webui.panel.MenuPanel</c> (281 J, partial): the left menu panel.</summary>
public class MenuPanel : Component.Panel
{
    /// <summary>menu_item.</summary>
    public const string MENU_ITEM_DRAGGABLE_TYPE = "menu_item";

    private readonly List<org.adempiere.webui.@event.MenuListener> listeners = [];

    /// <summary>Java ctor.</summary>
    public MenuPanel()
    {
    }

    /// <summary>Java <c>addMenuListener</c>.</summary>
    public void AddMenuListener(org.adempiere.webui.@event.MenuListener menuListener) => listeners.Add(menuListener);

    /// <summary>Java <c>removeMenuListener</c>.</summary>
    public void RemoveMenuListener(org.adempiere.webui.@event.MenuListener menuListener) => listeners.Remove(menuListener);

    /// <summary>Java <c>getMenuTree()</c>.</summary>
    public object? GetMenuTree() => null;

    /// <summary>Java <c>expandAll()</c>.</summary>
    public void ExpandAll()
    {
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }
}

/// <summary>Port of <c>org.adempiere.webui.panel.TreeSearchPanel</c> (289 J, partial): the tree search panel.</summary>
public class TreeSearchPanel : Component.Panel
{
    /// <summary>The tree (ZK Tree).</summary>
    public object? Tree { get; }

    /// <summary>The window number.</summary>
    public int WindowNo { get; }

    /// <summary>Java ctor.</summary>
    public TreeSearchPanel(object? tree, string? @event = null, int windowNo = 0)
    {
        Tree = tree;
        WindowNo = windowNo;
    }

    /// <summary>Java <c>initialise()</c>.</summary>
    public void Initialise()
    {
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }

    /// <summary>Java <c>onPostSelect()</c>.</summary>
    public void OnPostSelect()
    {
    }
}

/// <summary>Port of <c>org.adempiere.webui.panel.ADWindowPanel</c> (289 J, partial): the concrete window panel.</summary>
public class ADWindowPanel : AbstractADWindowPanel
{
    /// <summary>The grid window (Java GridWindow).</summary>
    public object? GridWindow { get; }

    /// <summary>Java ctor.</summary>
    public ADWindowPanel(IDictionary<string, object?> ctx, int windowNo)
    {
        Ctx = ctx;
        WindowNo = windowNo;
    }

    /// <summary>Java ctor (with grid window).</summary>
    public ADWindowPanel(IDictionary<string, object?> ctx, int windowNo, object? gridWindow, object? tabPanel)
        : this(ctx, windowNo)
    {
        GridWindow = gridWindow;
    }

    /// <summary>Java <c>initPanel(int adWindowId, MQuery query)</c>.</summary>
    public override bool InitPanel(int adWindowId, MQuery? query) => true;

    /// <summary>Java <c>onSelect()</c>.</summary>
    public void OnSelect()
    {
    }

    /// <summary>Java <c>getComponent()</c>.</summary>
    public object? GetComponent() => this;

    /// <inheritdoc />
    protected override object? CreateADTab() => null;

    /// <summary>Java <c>onClose(Tabpanel)</c>.</summary>
    public void OnClose(object? tabPanel)
    {
    }
}

/// <summary>Port of <c>org.adempiere.webui.panel.NewPassPanel</c> (361 J, partial): the new-password panel.</summary>
public class NewPassPanel : Component.Window
{
    /// <summary>The typed password (Java getTypedPassword/setTypedPassword).</summary>
    public string? TypedPassword { get; set; }

    /// <summary>Java ctor.</summary>
    public NewPassPanel(IDictionary<string, object?> ctx, object? loginWindow)
    {
    }

    /// <summary>Java <c>validateLogin()</c>.</summary>
    public void ValidateLogin()
    {
    }

    /// <summary>Java <c>getTypedPassword()</c>.</summary>
    public string? GetTypedPassword() => TypedPassword;

    /// <summary>Java <c>setTypedPassword(String)</c>.</summary>
    public void SetTypedPassword(string? password) => TypedPassword = password;

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }
}
