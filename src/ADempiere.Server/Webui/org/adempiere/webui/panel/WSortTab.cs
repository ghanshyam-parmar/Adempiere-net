using Component = org.adempiere.webui.component;
namespace org.adempiere.webui.panel;

/// <summary>Port of <c>org.adempiere.webui.panel.WSortTab</c> (647 J, partial): the sort-tab panel (implements IADTabPanel).</summary>
public class WSortTab : Component.Panel, IADTabPanel
{
    /// <summary>The window number.</summary>
    public int windowNo { get; }

    /// <summary>The grid tab.</summary>
    public Compiere.Model.GridTab? GridTab { get; }

    /// <summary>Java ctor.</summary>
    public WSortTab(int windowNo, Compiere.Model.GridTab gridTab)
    {
        this.windowNo = windowNo;
        GridTab = gridTab;
    }

    /// <summary>Java <c>addElement(Object)</c>.</summary>
    public void addElement(object? obj)
    {
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void onEvent(object? e)
    {
    }

    /// <inheritdoc />
    public string? getDisplayLogic() => null;

    /// <inheritdoc />
    public int getTabLevel() => 0;

    /// <inheritdoc />
    public bool isCurrent() => false;

    /// <inheritdoc />
    public string? getTitle() => Title;

    /// <inheritdoc />
    public void createUI()
    {
    }

    /// <inheritdoc />
    public object? getGridTab() => GridTab;

    /// <inheritdoc />
    public void activate(bool b)
    {
    }

    /// <inheritdoc />
    public void query()
    {
    }

    /// <summary>The title.</summary>
    public string? Title { get; set; }
}
