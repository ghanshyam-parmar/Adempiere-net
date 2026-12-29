namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.AutoComplete</c> (154 J, partial): a Combobox with the dictionary/description arrays.</summary>
public class AutoComplete : Combobox
{
    /// <summary>The dictionary values (Java setDict).</summary>
    public string?[]? Dict { get; set; }

    /// <summary>The description values (Java setDescription).</summary>
    public string?[]? Description { get; set; }

    /// <summary>The value (Java setValue).</summary>
    public string? Value { get; set; }

    /// <summary>Java <c>AutoComplete()</c>.</summary>
    public AutoComplete()
    {
    }

    /// <summary>Java <c>AutoComplete(String value)</c>.</summary>
    public AutoComplete(string value) => Value = value;

    /// <summary>Java <c>setDict</c>.</summary>
    public void setDict(string?[] vals) => Dict = vals;

    /// <summary>Java <c>setDescription</c>.</summary>
    public void setDescription(string?[] vals) => Description = vals;

    /// <summary>Java <c>setValue</c>.</summary>
    public void setValue(string? value) => Value = value;

    /// <summary>Java <c>onChanging(InputEvent evt)</c> (the ZK InputEvent is not ported).</summary>
    public virtual void onChanging(object? evt)
    {
    }

    /// <summary>Java ZK <c>getValue()</c>: the text of the combo box.</summary>
    public new string? getValue() => Value;

    /// <summary>Java ZK <c>getText()</c>.</summary>
    public new string? getText() => Value;

    /// <summary>Java ZK <c>setText(String)</c>.</summary>
    public new void setText(string? text) => Value = text;

    private int cols;

    /// <summary>Java ZK <c>getCols()</c>.</summary>
    public int getCols() => cols;

    /// <summary>Java ZK <c>setCols(int)</c>.</summary>
    public void setCols(int cols) => this.cols = cols;

    /// <summary>Autodrop (Java ZK <c>isAutodrop()</c>/<c>setAutodrop(boolean)</c>).</summary>
    public bool Autodrop { get; private set; }

    /// <summary>Java ZK <c>setAutodrop(boolean)</c>.</summary>
    public void setAutodrop(bool autodrop) => Autodrop = autodrop;

    /// <summary>Whether autocomplete is on (Java ZK <c>isAutocomplete()</c>/<c>setAutocomplete(boolean)</c>).</summary>
    public bool Autocomplete { get; private set; }

    /// <summary>Java ZK <c>setAutocomplete(boolean)</c>.</summary>
    public void setAutocomplete(bool autocomplete) => Autocomplete = autocomplete;

    /// <summary>The ZK event listeners by event name (Java ZK <c>addEventListener(String, EventListener)</c>; the ZK
    /// event dispatch itself is not ported).</summary>
    public Dictionary<string, object?> eventListeners { get; } = [];

    /// <summary>Java ZK <c>addEventListener(String, EventListener)</c>: stores the listener per event name.</summary>
    public new void addEventListener(string? evt, object? listener)
    {
        if (evt is not null && listener is not null)
        {
            eventListeners[evt] = listener;
        }
    }
}
