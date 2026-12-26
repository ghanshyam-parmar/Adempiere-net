using org.adempiere.webui.@event;

namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.CWindowToolbar</c> (710 J, partial): the window toolbar state.</summary>
/// <remarks>The Blazor counterpart is <see cref="Adempiere.Server.Components.CWindowToolbar"/> (Razor component); this class is the
/// data-model port: listeners, current/previous panel, button registry, enable flags and the Java VK_* key constants.</remarks>
public class CWindowToolbar
{
    /// <summary>VK_A.</summary>
    public const int VK_A = 0x41;

    /// <summary>VK_B.</summary>
    public const int VK_B = 0x42;

    /// <summary>VK_C.</summary>
    public const int VK_C = 0x43;

    /// <summary>VK_D.</summary>
    public const int VK_D = 0x44;

    /// <summary>VK_E.</summary>
    public const int VK_E = 0x45;

    /// <summary>VK_F.</summary>
    public const int VK_F = 0x46;

    /// <summary>VK_G.</summary>
    public const int VK_G = 0x47;

    /// <summary>VK_H.</summary>
    public const int VK_H = 0x48;

    /// <summary>VK_I.</summary>
    public const int VK_I = 0x49;

    /// <summary>VK_J.</summary>
    public const int VK_J = 0x4A;

    /// <summary>VK_K.</summary>
    public const int VK_K = 0x4B;

    /// <summary>VK_L.</summary>
    public const int VK_L = 0x4C;

    /// <summary>VK_M.</summary>
    public const int VK_M = 0x4D;

    /// <summary>VK_N.</summary>
    public const int VK_N = 0x4E;

    /// <summary>VK_O.</summary>
    public const int VK_O = 0x4F;

    /// <summary>VK_P.</summary>
    public const int VK_P = 0x50;

    /// <summary>VK_Q.</summary>
    public const int VK_Q = 0x51;

    /// <summary>VK_R.</summary>
    public const int VK_R = 0x52;

    /// <summary>VK_S.</summary>
    public const int VK_S = 0x53;

    /// <summary>VK_T.</summary>
    public const int VK_T = 0x54;

    /// <summary>VK_U.</summary>
    public const int VK_U = 0x55;

    /// <summary>VK_V.</summary>
    public const int VK_V = 0x56;

    /// <summary>VK_W.</summary>
    public const int VK_W = 0x57;

    /// <summary>VK_X.</summary>
    public const int VK_X = 0x58;

    /// <summary>VK_Y.</summary>
    public const int VK_Y = 0x59;

    /// <summary>VK_Z.</summary>
    public const int VK_Z = 0x5A;

    private readonly List<ToolbarListener> listeners = [];
    private readonly Dictionary<string, ToolBarButton> buttons = new(StringComparer.Ordinal);

    /// <summary>The last click event source (Java event).</summary>
    private object? eventArg;

    /// <summary>Java <c>boolean isPersonalLock</c> (MRole.getDefault().isPersonalLock()).</summary>
    public bool isPersonalLock { get; set; }

    /// <summary>The window number (Java windowNo).</summary>
    private int windowNo;

    /// <summary>Whether the toolbar is embedded (Java ctor arg).</summary>
    public bool Embedded { get; }

    /// <summary>The current tab panel (Java getCurrentPanel/setCurrentPanel).</summary>
    public object? currentPanel { get; private set; }

    /// <summary>The previous tab panel (Java getPreviousPanel/setPreviousPanel).</summary>
    public object? previousPanel { get; private set; }

    /// <summary>History records enabled.</summary>
    public bool historyRecordsEnabled { get; private set; }

    /// <summary>Navigation enabled.</summary>
    public bool navigationEnabled { get; private set; }

    /// <summary>Tab navigation enabled.</summary>
    public bool tabNavigationEnabled { get; private set; }

    /// <summary>Java <c>CWindowToolbar()</c>.</summary>
    public CWindowToolbar()
    {
    }

    /// <summary>Java <c>CWindowToolbar(boolean embedded)</c>.</summary>
    public CWindowToolbar(bool embedded) => Embedded = embedded;

    /// <summary>Java <c>setPreviousPanel</c>.</summary>
    public void setPreviousPanel(object? previousTab) => previousPanel = previousTab;

    /// <summary>Java <c>getPreviousPanel</c>.</summary>
    public object? getPreviousPanel() => previousPanel;

    /// <summary>Java <c>getCurrentPanel</c>.</summary>
    public object? getCurrentPanel() => currentPanel;

    /// <summary>Java <c>setCurrentPanel</c>.</summary>
    public void setCurrentPanel(object? tabPanel) => currentPanel = tabPanel;

    /// <summary>Java <c>getButton(String name)</c>.</summary>
    public ToolBarButton? getButton(string name) => buttons.TryGetValue(name, out var button) ? button : null;

    /// <summary>Registers a toolbar button (Java's createButton).</summary>
    public ToolBarButton createButton(string name, string? label)
    {
        var button = new ToolBarButton { Name = name, Label = label };
        buttons[name] = button;
        return button;
    }

    /// <summary>Java <c>addListener(ToolbarListener)</c>.</summary>
    public void addListener(ToolbarListener toolbarListener) => listeners.Add(toolbarListener);

    /// <summary>Java <c>removeListener(ToolbarListener)</c>.</summary>
    public void removeListener(ToolbarListener toolbarListener) => listeners.Remove(toolbarListener);

    /// <summary>Java <c>enableHistoryRecords</c>.</summary>
    public void enableHistoryRecords(bool enabled) => historyRecordsEnabled = enabled;

    /// <summary>Java <c>enableNavigation</c>.</summary>
    public void enableNavigation(bool enabled) => navigationEnabled = enabled;

    /// <summary>Java <c>enableTabNavigation</c>.</summary>
    public void enableTabNavigation(bool enabled) => tabNavigationEnabled = enabled;

    /// <summary>The Java button enabled state (setDisabled(!enabled) on the Java ToolBarButton).</summary>
    private readonly Dictionary<string, bool> enabledState = new(StringComparer.Ordinal);

    /// <summary>Java <c>isSaveEnable()</c>: !btnSave.isDisabled().</summary>
    public bool isSaveEnable() => isButtonEnabled("Save");

    /// <summary>Whether a toolbar action button is enabled (defaults to true).</summary>
    public bool isButtonEnabled(string name)
        => !enabledState.TryGetValue(name, out var disabled) || !disabled;

    /// <summary>Applies the Java <c>setDisabled(!enabled)</c> of one toolbar button.</summary>
    private void setEnabledState(string name, bool enabled) => enabledState[name] = !enabled;

    /// <summary>Java <c>enableFirstNavigation(boolean)</c>: first + previous.</summary>
    public void enableFirstNavigation(bool enabled)
    {
        setEnabledState("First", enabled);
        setEnabledState("Previous", enabled);
    }

    /// <summary>Java <c>enableLastNavigation(boolean)</c>: last + next.</summary>
    public void enableLastNavigation(bool enabled)
    {
        setEnabledState("Last", enabled);
        setEnabledState("Next", enabled);
    }

    /// <summary>Java <c>enabledNew(boolean)</c>.</summary>
    public void enabledNew(bool enabled) => setEnabledState("New", enabled);

    /// <summary>Java <c>enableRefresh(boolean)</c>.</summary>
    public void enableRefresh(bool enabled) => setEnabledState("Refresh", enabled);

    /// <summary>Java <c>enableSave(boolean)</c>.</summary>
    public void enableSave(bool enabled) => setEnabledState("Save", enabled);

    /// <summary>Java <c>enableDelete(boolean)</c>.</summary>
    public void enableDelete(bool enabled) => setEnabledState("Delete", enabled);

    /// <summary>Java <c>enableDeleteSelection(boolean)</c>.</summary>
    public void enableDeleteSelection(bool enabled) => setEnabledState("DeleteSelection", enabled);

    /// <summary>Java <c>enableChanges(boolean)</c>: new + copy.</summary>
    public void enableChanges(bool enabled)
    {
        setEnabledState("New", enabled);
        setEnabledState("Copy", enabled);
    }

    /// <summary>Java <c>enableIgnore(boolean)</c>.</summary>
    public void enableIgnore(bool enabled) => setEnabledState("Ignore", enabled);

    /// <summary>Java <c>enableNew(boolean)</c>.</summary>
    public void enableNew(bool enabled) => setEnabledState("New", enabled);

    /// <summary>Java <c>enableAttachment(boolean)</c>.</summary>
    public void enableAttachment(bool enabled) => setEnabledState("Attachment", enabled);

    /// <summary>Java <c>enableChat(boolean)</c>.</summary>
    public void enableChat(bool enabled) => setEnabledState("Chat", enabled);

    /// <summary>Java <c>enablePrint(boolean)</c>.</summary>
    public void enablePrint(bool enabled) => setEnabledState("Print", enabled);

    /// <summary>Java <c>enableReport(boolean)</c>.</summary>
    public void enableReport(bool enabled) => setEnabledState("Report", enabled);

    /// <summary>Java <c>enableCopy(boolean)</c>.</summary>
    public void enableCopy(bool enabled) => setEnabledState("Copy", enabled);

    /// <summary>Java <c>enableFind(boolean)</c>.</summary>
    public void enableFind(bool enabled) => setEnabledState("Find", enabled);

    /// <summary>Java <c>enableGridToggle(boolean)</c>.</summary>
    public void enableGridToggle(bool enabled) => setEnabledState("GridToggle", enabled);

    /// <summary>Java <c>enableWorkflows(boolean)</c>.</summary>
    public void enableWorkflows(bool enabled) => setEnabledState("ActiveWorkflows", enabled);

    /// <summary>Java <c>enableRequests(boolean)</c>.</summary>
    public void enableRequests(bool enabled) => setEnabledState("Requests", enabled);

    /// <summary>Java <c>enableProductInfo(boolean)</c>.</summary>
    public void enableProductInfo(bool enabled) => setEnabledState("ProductInfo", enabled);

    /// <summary>Java <c>enableZoomAcross(boolean)</c>.</summary>
    public void enableZoomAcross(bool enabled) => setEnabledState("ZoomAcross", enabled);

    /// <summary>Java <c>enableProcess(boolean)</c>.</summary>
    public void enableProcess(bool enabled) => setEnabledState("Process", enabled);

    /// <summary>Java <c>enableArchive(boolean)</c>.</summary>
    public void enableArchive(bool enabled) => setEnabledState("Archive", enabled);

    /// <summary>Java <c>enableQuickEntry(boolean)</c>.</summary>
    public void enableQuickEntry(bool enabled) => setEnabledState("QuickEntry", enabled);

    /// <summary>Java <c>enableHelp(boolean)</c>.</summary>
    public void enableHelp(bool enabled) => setEnabledState("Help", enabled);

    /// <summary>Java <c>addSeparator()</c>: adds a vertical space separator (not modelled in the port).</summary>
    protected void addSeparator()
    {
    }

    /// <summary>Java <c>getEvent()</c>.</summary>
    public object? getEvent() => eventArg;

    /// <summary>Java <c>lock(boolean locked)</c>: toggles the lock button pressed state and image.</summary>
    public void @lock(bool locked)
    {
        if (getButton("Lock") is ToolBarButton button)
        {
            button.setPressed(locked);
            button.Image = "/images/dark/" + (locked ? "LockX" : "Lock") + (Embedded ? "16.png" : "24.png");
        }
    }

    /// <summary>Java <c>onEvent(Event event)</c>: dispatches button clicks (the ZK Event type is not ported).</summary>
    public void onEvent(object? evt)
    {
    }

    /// <summary>Java <c>sendButtonClickEvent(KeyEvent keyEvent, ToolBarButton btn)</c>: sends a click to an enabled, visible
    /// button - the port dispatches to the ToolbarListener methods by button name.</summary>
    public void sendButtonClickEvent(object? keyEvent, ToolBarButton? btn)
    {
        if (btn is null)
        {
            return;
        }

        if (!btn.isDisabled() && btn.isVisible())
        {
            eventArg = btn;
            dispatchButton(btn.getName());
        }
    }

    /// <summary>Dispatches a toolbar button click to the ToolbarListener callbacks (Java doOnClick).</summary>
    private void dispatchButton(string? name)
    {
        foreach (var listener in listeners.ToArray())
        {
            switch (name)
            {
                case "New": listener.onNew(); break;
                case "First": listener.onFirst(); break;
                case "Last": listener.onLast(); break;
                case "Next": listener.onNext(); break;
                case "Previous": listener.onPrevious(); break;
                case "ParentRecord": listener.onParentRecord(); break;
                case "DetailRecord": listener.onDetailRecord(); break;
                case "Ignore": listener.onIgnore(); break;
                case "Refresh": listener.onRefresh(); break;
                case "Print": listener.onPrint(); break;
                case "Report": listener.onReport(); break;
                case "Toggle": listener.onToggle(); break;
                case "Help": listener.onHelp(); break;
                case "Delete": listener.onDelete(); break;
                case "Save": listener.onSave(); break;
                case "Find": listener.onFind(); break;
                case "Attachment": listener.onAttachment(); break;
                case "HistoryRecords": listener.onHistoryRecords(); break;
                case "Archive": listener.onArchive(); break;
                case "ZoomAcross": listener.onZoomAcross(); break;
                case "ActiveWorkflows": listener.onActiveWorkflows(); break;
                case "Process": listener.onProcess(); break;
                case "Requests": listener.onRequests(); break;
                case "ProductInfo": listener.onProductInfo(); break;
                case "QuickEntry": listener.onQuickEntry(); break;
            }
        }
    }

    /// <summary>Java <c>setVisible(String buttonName, boolean visible)</c>.</summary>
    public void setVisible(string? buttonName, bool visible)
    {
        if (buttonName is not null && buttons.TryGetValue(buttonName, out var btn))
        {
            btn.setVisible(visible);
        }
    }

    /// <summary>Java <c>setVisibleAll(boolean visible)</c>.</summary>
    public void setVisibleAll(bool visible)
    {
        foreach (var btn in buttons.Values)
        {
            btn.setVisible(visible);
        }
    }

    /// <summary>Java <c>setWindowNo(int windowNo)</c>.</summary>
    public void setWindowNo(int windowNo) => this.windowNo = windowNo;
}

