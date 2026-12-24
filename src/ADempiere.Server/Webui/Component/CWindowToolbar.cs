using Adempiere.Server.Webui.Event;

namespace Adempiere.Server.Webui.Component;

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

    /// <summary>Whether the toolbar is embedded (Java ctor arg).</summary>
    public bool Embedded { get; }

    /// <summary>The current tab panel (Java getCurrentPanel/setCurrentPanel).</summary>
    public object? CurrentPanel { get; private set; }

    /// <summary>The previous tab panel (Java getPreviousPanel/setPreviousPanel).</summary>
    public object? PreviousPanel { get; private set; }

    /// <summary>History records enabled.</summary>
    public bool HistoryRecordsEnabled { get; private set; }

    /// <summary>Navigation enabled.</summary>
    public bool NavigationEnabled { get; private set; }

    /// <summary>Tab navigation enabled.</summary>
    public bool TabNavigationEnabled { get; private set; }

    /// <summary>Java <c>CWindowToolbar()</c>.</summary>
    public CWindowToolbar()
    {
    }

    /// <summary>Java <c>CWindowToolbar(boolean embedded)</c>.</summary>
    public CWindowToolbar(bool embedded) => Embedded = embedded;

    /// <summary>Java <c>setPreviousPanel</c>.</summary>
    public void SetPreviousPanel(object? previousTab) => PreviousPanel = previousTab;

    /// <summary>Java <c>getPreviousPanel</c>.</summary>
    public object? GetPreviousPanel() => PreviousPanel;

    /// <summary>Java <c>getCurrentPanel</c>.</summary>
    public object? GetCurrentPanel() => CurrentPanel;

    /// <summary>Java <c>setCurrentPanel</c>.</summary>
    public void SetCurrentPanel(object? tabPanel) => CurrentPanel = tabPanel;

    /// <summary>Java <c>getButton(String name)</c>.</summary>
    public ToolBarButton? GetButton(string name) => buttons.TryGetValue(name, out var button) ? button : null;

    /// <summary>Registers a toolbar button (Java's createButton).</summary>
    public ToolBarButton CreateButton(string name, string? label)
    {
        var button = new ToolBarButton { Name = name, Label = label };
        buttons[name] = button;
        return button;
    }

    /// <summary>Java <c>addListener(ToolbarListener)</c>.</summary>
    public void AddListener(ToolbarListener toolbarListener) => listeners.Add(toolbarListener);

    /// <summary>Java <c>removeListener(ToolbarListener)</c>.</summary>
    public void RemoveListener(ToolbarListener toolbarListener) => listeners.Remove(toolbarListener);

    /// <summary>Java <c>enableHistoryRecords</c>.</summary>
    public void EnableHistoryRecords(bool enabled) => HistoryRecordsEnabled = enabled;

    /// <summary>Java <c>enableNavigation</c>.</summary>
    public void EnableNavigation(bool enabled) => NavigationEnabled = enabled;

    /// <summary>Java <c>enableTabNavigation</c>.</summary>
    public void EnableTabNavigation(bool enabled) => TabNavigationEnabled = enabled;
}
