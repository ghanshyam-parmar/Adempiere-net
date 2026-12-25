using Compiere.Model;

namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.CompositeADTab</c> (163 J, partial): the composite ADTab implementation.</summary>
public class CompositeADTab : AbstractADTab
{
    /// <summary>The tab list (Java ADButtonTabList tabList).</summary>
    public ADButtonTabList TabList { get; } = new();

    /// <inheritdoc />
    protected override void DoAddTab(object? tab, object? tabPanel) => TabList.SetItems([]);

    /// <inheritdoc />
    protected override void DoTabSelectionChanged(int oldIndex, int newIndex)
    {
    }

    /// <inheritdoc />
    protected override void UpdateTabState()
    {
    }

    /// <summary>Java <c>setTabplacement</c>.</summary>
    public void SetTabplacement(int tabPlacement) => TabList.SetTabplacement(tabPlacement);

    /// <summary>Java <c>getComponent</c>.</summary>
    public object? getComponent() => this;
}

