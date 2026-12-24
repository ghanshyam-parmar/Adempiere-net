namespace Adempiere.Server.Webui.Component;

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
    public void SetDict(string[] vals) => Dict = vals;

    /// <summary>Java <c>setDescription</c>.</summary>
    public void SetDescription(string[] vals) => Description = vals;

    /// <summary>Java <c>setValue</c>.</summary>
    public void SetValue(string? value) => Value = value;
}

/// <summary>Port of <c>org.adempiere.webui.component.Grid</c> (179 J, partial): no-strip, newRows, odd-row sclass.</summary>
public class Grid
{
    /// <summary>Whether no-strip was set (Java makeNoStrip).</summary>
    public bool NoStrip { get; private set; }

    /// <summary>The rows (Java newRows).</summary>
    public Rows? Rows { get; private set; }

    /// <summary>The odd-row sclass (Java getOddRowSclass/setOddRowSclass).</summary>
    public string? OddRowSclass { get; set; }

    /// <summary>Java <c>makeNoStrip()</c>.</summary>
    public void MakeNoStrip() => NoStrip = true;

    /// <summary>Java <c>newRows()</c>.</summary>
    public Rows NewRows()
    {
        Rows = new Rows();
        return Rows;
    }
}

/// <summary>Port of <c>org.adempiere.webui.component.StringBox</c> (292 J, partial): text/readonly/enabled/name surface.</summary>
public class StringBox
{
    /// <summary>The text box (Java getTextBox).</summary>
    public Textbox? TextBox { get; set; }

    /// <summary>The value (Java getValue/setValue).</summary>
    public string? Value { get; set; }

    /// <summary>Readonly (Java isReadonly/setReadonly).</summary>
    public bool Readonly { get; set; }

    /// <summary>Disabled (Java isDisabled/setDisabled).</summary>
    public bool Disabled { get; set; }

    /// <summary>The name (Java getName/setName).</summary>
    public string? Name { get; set; }

    /// <summary>The error message (Java getErrorMessage).</summary>
    public string? ErrorMessage { get; set; }

    /// <summary>Java <c>setValue(Object)</c>.</summary>
    public void SetValue(object? value) => Value = value?.ToString();

    /// <summary>Java <c>getValue</c>.</summary>
    public string? GetValue() => Value;

    /// <summary>Java <c>isReadonly</c>.</summary>
    public bool IsReadonly() => Readonly;

    /// <summary>Java <c>isEnabled</c>.</summary>
    public bool IsEnabled() => !Disabled;

    /// <summary>Java <c>setDisabled</c>.</summary>
    public void SetDisabled(bool disabled) => Disabled = disabled;

    /// <summary>Java <c>setReadonly</c>.</summary>
    public void SetReadonly(bool @readonly) => Readonly = @readonly;

    /// <summary>Java <c>getName</c>.</summary>
    public string? GetName() => Name;

    /// <summary>Java <c>setName</c>.</summary>
    public void SetName(string? name) => Name = name;

    /// <summary>Java <c>getErrorMessage</c>.</summary>
    public string? GetErrorMessage() => ErrorMessage;
}

/// <summary>Port of <c>org.adempiere.webui.component.ADButtonTabList</c> (178 J, partial): the IADTabList state.</summary>
public class ADButtonTabList : IADTabList
{
    private List<ADTabListModel.ADTabLabel> items = [];

    /// <summary>The tab placement (Java setTabplacement).</summary>
    public int TabPlacement { get; private set; }

    /// <summary>The selected index.</summary>
    public int SelectedIndex { get; private set; } = -1;

    /// <summary>Java <c>setTabplacement</c>.</summary>
    public void SetTabplacement(int tabPlacement) => TabPlacement = tabPlacement;

    /// <summary>Java <c>getSelectedIndex</c>.</summary>
    public int GetSelectedIndex() => SelectedIndex;

    /// <summary>Java <c>setSelectedIndex</c>.</summary>
    public void SetSelectedIndex(int index) => SelectedIndex = index;

    /// <summary>Java <c>setItems</c>.</summary>
    public void SetItems(List<ADTabListModel.ADTabLabel> listItems) => items = listItems;

    /// <summary>Java <c>refresh</c>.</summary>
    public void Refresh()
    {
        //	re-render hook (the list model is read by the view on Refresh).
    }
}
