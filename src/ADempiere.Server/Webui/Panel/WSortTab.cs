using Component = org.adempiere.webui.component;
namespace org.adempiere.webui.panel;

/// <summary>Port of <c>org.adempiere.webui.panel.WSortTab</c> (647 J, partial): the sort-tab panel (implements IADTabPanel).</summary>
public class WSortTab : Component.Panel, IADTabPanel
{
    /// <summary>The window number.</summary>
    public int WindowNo { get; }

    /// <summary>The grid tab.</summary>
    public Compiere.Model.GridTab? GridTab { get; }

    /// <summary>Java ctor.</summary>
    public WSortTab(int windowNo, Compiere.Model.GridTab gridTab)
    {
        WindowNo = windowNo;
        GridTab = gridTab;
    }

    /// <summary>Java <c>addElement(Object)</c>.</summary>
    public void AddElement(object? obj)
    {
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }

    /// <inheritdoc />
    public string? GetDisplayLogic() => null;

    /// <inheritdoc />
    public int GetTabLevel() => 0;

    /// <inheritdoc />
    public bool IsCurrent() => false;

    /// <inheritdoc />
    public string? GetTitle() => Title;

    /// <inheritdoc />
    public void CreateUI()
    {
    }

    /// <inheritdoc />
    public object? GetGridTab() => GridTab;

    /// <inheritdoc />
    public void Activate(bool b)
    {
    }

    /// <inheritdoc />
    public void Query()
    {
    }

    /// <summary>The title.</summary>
    public string? Title { get; set; }
}
