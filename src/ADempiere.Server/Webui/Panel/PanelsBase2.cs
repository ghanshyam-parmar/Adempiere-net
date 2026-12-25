using Component = org.adempiere.webui.component;
namespace Adempiere.Server.Webui.Panel;

/// <summary>Port of <c>org.adempiere.webui.panel.HeaderPanel</c> (106 J, partial).</summary>
public class HeaderPanel : Component.Panel
{
    /// <summary>Java ctor.</summary>
    public HeaderPanel()
    {
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }
}

/// <summary>Port of <c>org.adempiere.webui.panel.WProcessAction</c> (110 J, partial): the process menu action.</summary>
public class WProcessAction
{
    /// <summary>The parent window panel (Java AbstractADWindowPanel).</summary>
    public object? Parent { get; }

    /// <summary>Java ctor.</summary>
    public WProcessAction(object? parent) => Parent = parent;

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }

    /// <summary>Java <c>openOption(Component invoker)</c>.</summary>
    public void OpenOption(object? invoker)
    {
    }
}

/// <summary>Port of <c>org.adempiere.webui.panel.IADTabPanel</c> (144 J): the tab panel contract.</summary>
public interface IADTabPanel
{
    /// <summary>Java <c>getDisplayLogic()</c>.</summary>
    string? GetDisplayLogic();

    /// <summary>Java <c>getTabLevel()</c>.</summary>
    int GetTabLevel();

    /// <summary>Java <c>isCurrent()</c>.</summary>
    bool IsCurrent();

    /// <summary>Java <c>getTitle()</c>.</summary>
    string? GetTitle();

    /// <summary>Java <c>createUI()</c>.</summary>
    void CreateUI();

    /// <summary>Java <c>getGridTab()</c>.</summary>
    object? GetGridTab();

    /// <summary>Java <c>activate(boolean)</c>.</summary>
    void Activate(bool b);

    /// <summary>Java <c>query()</c>.</summary>
    void Query();
}

/// <summary>Port of <c>org.adempiere.webui.panel.WOnlyCurrentDays</c> (153 J, partial): the current-days dialog.</summary>
public class WOnlyCurrentDays : Component.Window
{
    /// <summary>The current days (Java getCurrentDays).</summary>
    public int CurrentDays { get; private set; }

    /// <summary>Java ctor.</summary>
    public WOnlyCurrentDays()
    {
    }

    /// <summary>Java <c>getCurrentDays()</c>.</summary>
    public int GetCurrentDays() => CurrentDays;

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }
}

/// <summary>Port of <c>org.adempiere.webui.panel.WSchedule</c> (205 J, partial): the schedule panel.</summary>
public class WSchedule : Component.Panel
{
    /// <summary>Java ctor (InfoSchedule).</summary>
    public WSchedule(object? infoSchedule)
    {
    }

    /// <summary>Java <c>recreate(int S_Resource_ID, Date date)</c>.</summary>
    public void Recreate(int sResourceId, object? date)
    {
    }

    /// <summary>Java <c>onAssignmentCallback()</c>.</summary>
    public void OnAssignmentCallback()
    {
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }
}

/// <summary>Port of <c>org.adempiere.webui.panel.PassResetPanel</c> (209 J, partial): the password-reset panel.</summary>
public class PassResetPanel : Component.Window
{
    /// <summary>Java ctor.</summary>
    public PassResetPanel(IDictionary<string, object?> ctx, object? loginWindow)
    {
    }

    /// <summary>Java <c>validatePassReset()</c>.</summary>
    public void ValidatePassReset()
    {
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }
}

/// <summary>Port of <c>org.adempiere.webui.panel.ADTreePanel</c> (245 J, partial): the AD-tree panel.</summary>
public class ADTreePanel : Component.Panel
{
    /// <summary>The window number.</summary>
    public int WindowNo { get; }

    /// <summary>Editable.</summary>
    public bool Editable { get; }

    /// <summary>The tree id (Java getTreeId).</summary>
    public int TreeId { get; private set; }

    /// <summary>Java ctor.</summary>
    public ADTreePanel(int windowNo, bool editable)
    {
        WindowNo = windowNo;
        Editable = editable;
    }

    /// <summary>Java <c>initTree(int AD_Tree_ID, String whereClause)</c>.</summary>
    public void InitTree(int adTreeId, string? whereClause) => TreeId = adTreeId;

    /// <summary>Java <c>expandAll()</c>.</summary>
    public void ExpandAll()
    {
    }

    /// <summary>Java <c>collapseAll()</c>.</summary>
    public void CollapseAll()
    {
    }

    /// <summary>Java <c>getTree()</c>.</summary>
    public object? GetTree() => null;

    /// <summary>Java <c>getTreeId()</c>.</summary>
    public int GetTreeId() => TreeId;

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }
}

/// <summary>Port of <c>org.adempiere.webui.panel.UserPanel</c> (255 J, partial): the user panel.</summary>
public class UserPanel
{
    /// <summary>Java <c>cleanup()</c>.</summary>
    public void Cleanup()
    {
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }
}
