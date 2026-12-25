namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.Combobox</c> (138 J): enabled flag, appendItem, removeAllItems.</summary>
public class Combobox
{
    private readonly List<ComboItem> items = [];

    /// <summary>Enabled (Java setEnabled -> setDisabled(!enabled)).</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>The items (Java getItems).</summary>
    public IReadOnlyList<ComboItem> Items => items;

    /// <summary>Java <c>setEnabled</c>.</summary>
    public void SetEnabled(bool enabled) => Enabled = enabled;

    /// <summary>Java <c>isEnabled</c>.</summary>
    public bool IsEnabled() => Enabled;

    /// <summary>Java <c>appendItem(String label)</c>: a ComboItem with the label, parent this.</summary>
    public ComboItem AppendItem(string label)
    {
        var item = new ComboItem(label);
        items.Add(item);
        return item;
    }

    /// <summary>Java <c>removeAllItems</c>.</summary>
    public void RemoveAllItems()
    {
        for (var i = items.Count - 1; i >= 0; i--)
        {
            items.RemoveAt(i);
        }
    }

    /// <summary>Java <c>getItemCount</c>.</summary>
    public int GetItemCount() => items.Count;
}
