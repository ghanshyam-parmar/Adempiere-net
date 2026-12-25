using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.panel;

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
    public void addMenuListener(org.adempiere.webui.@event.MenuListener menuListener) => listeners.Add(menuListener);

    /// <summary>Java <c>removeMenuListener</c>.</summary>
    public void removeMenuListener(org.adempiere.webui.@event.MenuListener menuListener) => listeners.Remove(menuListener);

    /// <summary>Java <c>getMenuTree()</c>.</summary>
    public object? getMenuTree() => null;

    /// <summary>Java <c>expandAll()</c>.</summary>
    public void expandAll()
    {
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void onEvent(object? e)
    {
    }
}
