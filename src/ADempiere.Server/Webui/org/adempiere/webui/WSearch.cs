using Component = org.adempiere.webui.component;
using org.adempiere.webui.part;
using Compiere.Model.Core;

namespace org.adempiere.webui;

/// <summary>Port of <c>org.adempiere.webui.WSearch</c> (163 J, partial): the search menu action.</summary>
public class WSearch
{
    /// <summary>The window panel.</summary>
    public object? Panel { get; }

    /// <summary>The invoker.</summary>
    public object? invoker { get; }

    /// <summary>The current grid tab.</summary>
    public object? currentTab { get; }

    /// <summary>The grid fields.</summary>
    public object? gridFields { get; }

    /// <summary>Java ctor.</summary>
    public WSearch(object? panel, object? invoker, object? currentTab, object? gridFields)
    {
        Panel = panel;
        this.invoker = invoker;
        this.currentTab = currentTab;
        this.gridFields = gridFields;
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void onEvent(object? e)
    {
    }
}
