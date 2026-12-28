namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.SimpleListModel</c> (171 J): the list model with the truncate helper.</summary>
public class SimpleListModel
{
    /// <summary>The list (Java protected List list).</summary>
    protected List<object?> list;

    /// <summary>Per-column maximum length for truncation (Java maxLength).</summary>
    private int[]? maxLength;

    /// <summary>Rendered cells (Java ListCell added to the Listitem; ZK tree build substituted by this list).</summary>
    public List<ListCell> RenderedCells { get; } = [];

    /// <summary>Java ZK ListitemRendererExt.DETACH_ON_RENDER.</summary>
    public const int DETACH_ON_RENDER = 2;

    /// <summary>Java <c>SimpleListModel()</c>.</summary>
    public SimpleListModel()
    {
        list = [];
    }

    /// <summary>Java <c>SimpleListModel(List)</c>.</summary>
    public SimpleListModel(List<object?> list)
    {
        this.list = list;
    }

    /// <summary>Java <c>getElementAt</c>: null when out of range.</summary>
    public object? getElementAt(int index) => index >= 0 && index < list.Count ? list[index] : null;

    /// <summary>Java <c>getSize</c>.</summary>
    public int getSize() => list.Count;

    /// <summary>Java <c>truncate(String, int)</c>: trims trailing whitespace and appends "...".</summary>
    public string truncate(string src, int maxLength)
    {
        var j = maxLength;
        while (j > 0 && char.IsWhiteSpace(src[j - 1]))
        {
            --j;
        }

        return src[..j] + "...";
    }

    /// <summary>Java <c>render(Listitem, Object)</c>: array -> renderArray, collection -> renderCollection, else one cell.</summary>
    public void render(object? item, object? data)
    {
        if (data is object?[] array)
        {
            renderArray(item, array);
        }
        else if (data is System.Collections.IEnumerable collection && data is not string)
        {
            renderCollection(item, collection);
        }
        else
        {
            var value = data is not null ? data.ToString() ?? "" : "";
            renderCell(0, item, value);
        }
    }

    /// <summary>Java <c>renderCell(int col, Listitem item, String value)</c>: truncate + tooltip.</summary>
    protected void renderCell(int col, object? item, string value)
    {
        string? tooltip = null;
        if (maxLength is not null && maxLength.Length > col && maxLength[col] > 0 && value.Length > maxLength[col])
        {
            tooltip = value;
            value = truncate(value, maxLength[col]);
        }

        var listCell = new ListCell(value);
        RenderedCells.Add(listCell);
        _ = tooltip;
    }

    /// <summary>Java <c>renderCollection(Listitem, Collection)</c>.</summary>
    private void renderCollection(object? item, System.Collections.IEnumerable data)
    {
        var i = 0;
        foreach (var col in data)
        {
            var value = col is not null ? col.ToString() ?? "" : "";
            renderCell(i, item, value);
            i++;
        }
    }

    /// <summary>Java <c>renderArray(Listitem, Object[])</c>.</summary>
    private void renderArray(object? item, object?[] data)
    {
        var i = 0;
        foreach (var col in data)
        {
            var value = col is not null ? col.ToString() ?? "" : "";
            renderCell(i, item, value);
            i++;
        }
    }

    /// <summary>Java <c>getControls()</c>: DETACH_ON_RENDER.</summary>
    public int getControls() => DETACH_ON_RENDER;

    /// <summary>Java <c>newListcell(Listitem)</c>: null.</summary>
    public ListCell? newListcell(object? item) => null;

    /// <summary>Java <c>newListitem(Listbox)</c>: new ListItem + applyProperties.</summary>
    public ListItem newListitem(object? listbox)
    {
        var item = new ListItem();
        item.applyProperties();
        return item;
    }

    /// <summary>Java <c>setMaxLength(int[])</c>.</summary>
    public void setMaxLength(int[]? maxLength) => this.maxLength = maxLength;

    /// <summary>Java <c>addElement(Object)</c>: append and fire the INTERVAL_ADDED event.</summary>
    public virtual void addElement(object? obj)
    {
        list.Add(obj);
        var index = list.Count - 1;
        fireEvent("INTERVAL_ADDED", index, index);
    }

    /// <summary>Java <c>add(int index, Object)</c>.</summary>
    public void add(int index, object? obj)
    {
        list.Insert(index, obj);
        fireEvent("INTERVAL_ADDED", index, index);
    }

    /// <summary>Java <c>removeAllElements()</c>: clear and fire CONTENTS_CHANGED.</summary>
    public void removeAllElements()
    {
        list.Clear();
        fireEvent("CONTENTS_CHANGED", -1, -1);
    }

    /// <summary>Java <c>removeElement(Object)</c>: remove and fire INTERVAL_REMOVED.</summary>
    public void removeElement(object? element)
    {
        var index = list.IndexOf(element);
        list.Remove(element);
        fireEvent("INTERVAL_REMOVED", index, index);
    }

    /// <summary>Java <c>setElementAt(Object, int)</c>: replace and fire CONTENTS_CHANGED.</summary>
    public void setElementAt(object? element, int index)
    {
        list[index] = element;
        fireEvent("CONTENTS_CHANGED", index, index);
    }

    /// <summary>Java <c>indexOf(Object)</c>.</summary>
    public int indexOf(object? value) => list.IndexOf(value);

    /// <summary>Java <c>getElements()</c>.</summary>
    public List<object?> getElements() => list;

    /// <summary>The fired list-data events (Java fireEvent(ListDataEvent...); ZK listeners are not ported).</summary>
    public List<(string type, int index0, int index1)> Events { get; } = [];

    /// <summary>Java <c>fireEvent(int type, int index0, int index1)</c>.</summary>
    protected void fireEvent(string type, int index0, int index1) => Events.Add((type, index0, index1));
}
