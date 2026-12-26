namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.AutoComplete</c> (154 J, partial): a Combobox with the dictionary/description arrays.</summary>
public class AutoComplete : Combobox
{
    /// <summary>The dictionary values (Java setDict).</summary>
    public string[]? Dict { get; set; }

    /// <summary>The description values (Java setDescription).</summary>
    public string[]? Description { get; set; }

    /// <summary>The value (Java setValue).</summary>
    public string? Value { get; set; }

    /// <summary>Java <c>AutoComplete()</c>.</summary>
    public AutoComplete()
    {
    }

    /// <summary>Java <c>AutoComplete(String value)</c>.</summary>
    public AutoComplete(string value) => Value = value;

    /// <summary>Java <c>setDict</c>.</summary>
    public void setDict(string[] vals) => Dict = vals;

    /// <summary>Java <c>setDescription</c>.</summary>
    public void setDescription(string[] vals) => Description = vals;

    /// <summary>Java <c>setValue</c>.</summary>
    public void setValue(string? value) => Value = value;

    /// <summary>Java <c>onChanging(InputEvent evt)</c> (the ZK InputEvent is not ported).</summary>
    public virtual void onChanging(object? evt)
    {
    }
}
