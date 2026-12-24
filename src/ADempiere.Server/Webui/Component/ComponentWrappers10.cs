using Compiere.Model;

namespace Adempiere.Server.Webui.Component;

/// <summary>Port of <c>org.adempiere.webui.component.WAppsAction</c> (155 J, partial): a toolbar action (name, accelerator, button).</summary>
public class WAppsAction
{
    /// <summary>The action name (Java getName).</summary>
    public string Name { get; }

    /// <summary>The accelerator (Java getCtrlKeys).</summary>
    public string? Accelerator { get; }

    /// <summary>The tooltip.</summary>
    public string? ToolTipText { get; }

    /// <summary>The button (Java getButton).</summary>
    public Button? Button { get; private set; }

    /// <summary>Java <c>WAppsAction(String action, String accelerator)</c>.</summary>
    public WAppsAction(string action, string? accelerator) : this(action, accelerator, null)
    {
    }

    /// <summary>Java <c>WAppsAction(String action, String accelerator, String toolTipText)</c>.</summary>
    public WAppsAction(string action, string? accelerator, string? toolTipText)
    {
        Name = action;
        Accelerator = accelerator;
        ToolTipText = toolTipText;
        Button = new Button();
    }

    /// <summary>Java <c>getName</c>.</summary>
    public string GetName() => Name;

    /// <summary>Java <c>getButton</c>.</summary>
    public Button? GetButton() => Button;

    /// <summary>Java <c>getCtrlKeys</c>.</summary>
    public string? GetCtrlKeys() => Accelerator;
}

/// <summary>Substitute for the ZK <c>Command</c> base used by TokenCommand/ZoomCommand/DrillCommand.</summary>
public abstract class Command
{
    /// <summary>The command id.</summary>
    public string Id { get; }

    /// <summary>The flags.</summary>
    public int Flags { get; }

    /// <summary>Java ctor.</summary>
    protected Command(string id, int flags)
    {
        Id = id;
        Flags = flags;
    }

    /// <summary>Java <c>process(AuRequest)</c> - the ZK AU request is not ported; the port takes the request data.</summary>
    protected abstract void Process(object? request);
}

/// <summary>Port of <c>org.adempiere.webui.component.TokenCommand</c> (50 J, partial): posts the TokenEvent (ZK event post not ported).</summary>
public class TokenCommand : Command
{
    /// <summary>Java ctor.</summary>
    public TokenCommand(string id, int flags) : base(id, flags)
    {
    }

    /// <inheritdoc />
    protected override void Process(object? request)
    {
    }
}

/// <summary>Port of <c>org.adempiere.webui.component.ZoomCommand</c> (72 J, partial).</summary>
public class ZoomCommand : Command
{
    /// <summary>Java ctor.</summary>
    public ZoomCommand(string id, int flags) : base(id, flags)
    {
    }

    /// <inheritdoc />
    protected override void Process(object? request)
    {
    }
}

/// <summary>Port of <c>org.adempiere.webui.component.DrillCommand</c> (58 J, partial): posts the DrillEvent.</summary>
public class DrillCommand : Command
{
    /// <summary>Java ctor.</summary>
    public DrillCommand(string id, int flags) : base(id, flags)
    {
    }

    /// <inheritdoc />
    protected override void Process(object? request)
    {
    }
}

/// <summary>Port of <c>org.adempiere.webui.component.IADTab</c> (127 J): the tab container interface.</summary>
public interface IADTab
{
    /// <summary>Java <c>getSelectedIndex</c>.</summary>
    int GetSelectedIndex();

    /// <summary>Java <c>setSelectedIndex</c>.</summary>
    void SetSelectedIndex(int i);

    /// <summary>Java <c>updateSelectedIndex</c>.</summary>
    bool UpdateSelectedIndex(int oldTabIndex, int newTabIndex);

    /// <summary>Java <c>getSelectedTabpanel</c>.</summary>
    object? GetSelectedTabpanel();

    /// <summary>Java <c>canNavigateTo</c>.</summary>
    bool CanNavigateTo(int fromIndex, int toIndex);

    /// <summary>Java <c>isDisplay</c>.</summary>
    bool IsDisplay(int index);

    /// <summary>Java <c>addTab(GridTab, IADTabPanel)</c>.</summary>
    void AddTab(GridTab tab, object? tabPanel);

    /// <summary>Java <c>getTabCount</c>.</summary>
    int GetTabCount();

    /// <summary>Java <c>evaluate(DataStatusEvent)</c>.</summary>
    void Evaluate(object? e);

    /// <summary>Java <c>getPath</c>.</summary>
    string GetPath();

    /// <summary>Java <c>addSelectionEventListener</c>.</summary>
    void AddSelectionEventListener(object? listener);

    /// <summary>Java <c>getTabSelectionComponent</c>.</summary>
    object? GetTabSelectionComponent();

    /// <summary>Java <c>isUseExternalSelection</c>.</summary>
    bool IsUseExternalSelection();

    /// <summary>Java <c>getADTabpanel(int)</c>.</summary>
    object? GetADTabpanel(int index);
}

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
    public object? GetComponent() => this;
}
