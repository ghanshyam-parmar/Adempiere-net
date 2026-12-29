namespace org.adempiere.webui.component;

/// <summary>
/// Stand-in for the ZK <c>Menuitem</c> created in the <c>WEditorPopupMenu</c> (used by <c>WTrialBalance</c> to drill into
/// a cell): keeps the menu item's parent popup so a click can resolve the popup attribute <c>ref</c>.
/// </summary>
public class Menuitem
{
    /// <summary>Java ZK <c>Menuitem()</c>.</summary>
    public Menuitem()
    {
    }

    /// <summary>Java ZK <c>Menuitem(String label)</c>.</summary>
    public Menuitem(string? label) => Label = label;

    /// <summary>Java ZK <c>Menuitem(String label, String image)</c>.</summary>
    public Menuitem(string? label, string? image)
    {
        Label = label;
        Image = image;
    }

    /// <summary>The menu item image (Java ZK <c>getImage()</c>/<c>setImage(String)</c>).</summary>
    public string? Image { get; private set; }

    /// <summary>Java ZK <c>setImage(String)</c>.</summary>
    public void setImage(string? image) => Image = image;

    /// <summary>Java ZK <c>getImage()</c>.</summary>
    public string? getImage() => Image;

    /// <summary>The menu item value (Java ZK <c>getValue()</c>/<c>setValue(Object)</c>; the tree drop menu uses
    /// "InsertAfter"/"MoveInto").</summary>
    public object? Value { get; private set; }

    /// <summary>Java ZK <c>getValue()</c>.</summary>
    public object? getValue() => Value;

    /// <summary>Java ZK <c>setValue(Object)</c>.</summary>
    public void setValue(object? value) => Value = value;

    /// <summary>Java ZK <c>getLabel()</c>.</summary>
    public string? getLabel() => Label;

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
