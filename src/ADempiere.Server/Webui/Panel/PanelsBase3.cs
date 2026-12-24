using Compiere.Model;

namespace Adempiere.Server.Webui.Panel;

/// <summary>Stub for <c>org.adempiere.webui.panel.AbstractADWindowPanel</c> (2551 J, ported in a later increment).</summary>
public class AbstractADWindowPanel
{
    /// <summary>The window number.</summary>
    public int WindowNo { get; protected set; }
}

/// <summary>Port of <c>org.adempiere.webui.panel.MenuPanel</c> (281 J, partial): the left menu panel.</summary>
public class MenuPanel : Component.Panel
{
    /// <summary>menu_item.</summary>
    public const string MENU_ITEM_DRAGGABLE_TYPE = "menu_item";

    private readonly List<Event.MenuListener> listeners = [];

    /// <summary>Java ctor.</summary>
    public MenuPanel()
    {
    }

    /// <summary>Java <c>addMenuListener</c>.</summary>
    public void AddMenuListener(Event.MenuListener menuListener) => listeners.Add(menuListener);

    /// <summary>Java <c>removeMenuListener</c>.</summary>
    public void RemoveMenuListener(Event.MenuListener menuListener) => listeners.Remove(menuListener);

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
    /// <summary>The context (Java Properties ctx).</summary>
    public IDictionary<string, object?>? Ctx { get; }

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
    public bool InitPanel(int adWindowId, MQuery? query) => true;

    /// <summary>Java <c>onSelect()</c>.</summary>
    public void OnSelect()
    {
    }

    /// <summary>Java <c>getComponent()</c>.</summary>
    public object? GetComponent() => this;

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
