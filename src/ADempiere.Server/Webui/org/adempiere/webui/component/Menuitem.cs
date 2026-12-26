namespace org.adempiere.webui.component;

/// <summary>
/// Stand-in for the ZK <c>Menuitem</c> created in the <c>WEditorPopupMenu</c> (used by <c>WTrialBalance</c> to drill into
/// a cell): keeps the menu item's parent popup so a click can resolve the popup attribute <c>ref</c>.
/// </summary>
public class Menuitem
{
    /// <summary>The owning popup (Java ZK <c>getParent()</c>).</summary>
    public object? Parent { get; private set; }

    /// <summary>Java ZK <c>getParent()</c>.</summary>
    public object? getParent() => Parent;

    /// <summary>Java ZK <c>setParent(Component)</c>.</summary>
    public void setParent(object? parent) => Parent = parent;

    /// <summary>The label.</summary>
    public string? Label { get; set; }

    /// <summary>Event listeners by event name (Java ZK <c>addEventListener</c>; the ZK dispatch is not ported).</summary>
    private readonly Dictionary<string, object?> eventListeners = [];

    /// <summary>Java ZK <c>addEventListener(String, EventListener)</c>.</summary>
    public void addEventListener(string? evt, object? listener)
    {
        if (evt is not null && listener is not null)
        {
            eventListeners[evt] = listener;
        }
    }
}
