namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.SimpleListModel</c> (171 J): the list model with the truncate helper.</summary>
public class SimpleListModel
{
    /// <summary>The list (Java protected List list).</summary>
    protected List<object?> list;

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
}
