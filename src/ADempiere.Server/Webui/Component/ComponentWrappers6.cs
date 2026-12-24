namespace Adempiere.Server.Webui.Component;

/// <summary>Port of <c>org.adempiere.webui.component.Col</c> (133 J, partial): the text/align/focus parts of the Div-based grid column.</summary>
public class Col
{
    /// <summary>The text.</summary>
    public string? Text { get; set; }

    /// <summary>Read-only.</summary>
    public bool IsReadOnly { get; set; }

    /// <summary>The text-align style prefix (Java textAlign = "text-align:").</summary>
    public string TextAlignPrefix { get; private set; } = "text-align:";

    /// <summary>The aligned value (Java setTextAlign).</summary>
    public string? TextAlign { get; private set; }

    /// <summary>The focus flag.</summary>
    public bool HasFocus { get; private set; }

    /// <summary>Java <c>setFocus(boolean)</c>.</summary>
    public void SetFocus(bool focus) => HasFocus = focus;

    /// <summary>Java <c>hasFocus()</c>.</summary>
    public bool HasFocusMethod() => HasFocus;

    /// <summary>Java <c>setTextAlign(String align)</c>.</summary>
    public void SetTextAlign(string? align) => TextAlign = align;
}

/// <summary>Port of <c>org.adempiere.webui.component.Radio</c> (110 J): enabled/text/oldValue helpers of the ZK radio.</summary>
public class Radio
{
    /// <summary>Enabled.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>The label text.</summary>
    public string? Text { get; set; }

    /// <summary>The value.</summary>
    public string? Value { get; set; }

    private object? oldValue;

    /// <summary>Java <c>setEnabled</c>.</summary>
    public void SetEnabled(bool enabled) => Enabled = enabled;

    /// <summary>Java <c>isEnabled</c>.</summary>
    public bool IsEnabled() => Enabled;

    /// <summary>Java <c>setText(String label)</c>.</summary>
    public void SetText(string? label) => Text = label;

    /// <summary>Java <c>getValue()</c>.</summary>
    public string? GetValue() => Value;

    /// <summary>Java <c>set_oldValue()</c>.</summary>
    public void Set_oldValue() => oldValue = Value;

    /// <summary>Java <c>get_oldValue()</c>.</summary>
    public object? Get_oldValue() => oldValue;

    /// <summary>Java <c>hasChanged()</c>.</summary>
    public bool HasChanged() => !Equals(oldValue, Value);
}

/// <summary>
/// Port of <c>org.adempiere.webui.component.Borderlayout</c> (84 J): the five append methods returning the layout (ZK Borderlayout).
/// </summary>
public class Borderlayout
{
    /// <summary>North child.</summary>
    public object? North { get; private set; }

    /// <summary>West child.</summary>
    public object? West { get; private set; }

    /// <summary>South child.</summary>
    public object? South { get; private set; }

    /// <summary>East child.</summary>
    public object? East { get; private set; }

    /// <summary>Center child.</summary>
    public object? Center { get; private set; }

    /// <summary>Java <c>appendNorth(Component)</c>.</summary>
    public Borderlayout AppendNorth(object? c)
    {
        North = c;
        return this;
    }

    /// <summary>Java <c>appendWest(Component)</c>.</summary>
    public Borderlayout AppendWest(object? c)
    {
        West = c;
        return this;
    }

    /// <summary>Java <c>appendSouth(Component)</c>.</summary>
    public Borderlayout AppendSouth(object? c)
    {
        South = c;
        return this;
    }

    /// <summary>Java <c>appendEast(Component)</c>.</summary>
    public Borderlayout AppendEast(object? c)
    {
        East = c;
        return this;
    }

    /// <summary>Java <c>appendCenter(Component)</c>.</summary>
    public Borderlayout AppendCenter(object? c)
    {
        Center = c;
        return this;
    }
}

/// <summary>Port of <c>org.adempiere.webui.component.Tabpanel</c> (89 J): enabled, tabLevel, onClose + handler.</summary>
public class Tabpanel
{
    /// <summary>Enabled.</summary>
    public bool Enabled { get; private set; }

    /// <summary>Tab level.</summary>
    public int TabLevel { get; private set; }

    /// <summary>The on-close handler action (Java ITabOnCloseHandler).</summary>
    public Action? OnCloseHandler { get; set; }

    /// <summary>Java <c>isEnabled</c>.</summary>
    public bool IsEnabled() => Enabled;

    /// <summary>Java <c>setEnabled</c>.</summary>
    public void SetEnabled(bool enabled) => Enabled = enabled;

    /// <summary>Java <c>getTabLevel</c>.</summary>
    public int GetTabLevel() => TabLevel;

    /// <summary>Java <c>setTabLevel</c>.</summary>
    public void SetTabLevel(int l) => TabLevel = l;

    /// <summary>Java <c>onClose()</c>: calls the handler.</summary>
    public void OnClose() => OnCloseHandler?.Invoke();

    /// <summary>Java <c>setOnCloseHandler(ITabOnCloseHandler)</c>.</summary>
    public void SetOnCloseHandler(Action handler) => OnCloseHandler = handler;
}
