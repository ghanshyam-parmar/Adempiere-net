namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.ADTabListModel</c> (90 J): the tab list model + ADTabLabel.</summary>
public class ADTabListModel
{
    private readonly List<ADTabLabel> listItems;

    /// <summary>Java ctor (the IADTab is not needed for the data model).</summary>
    public ADTabListModel(List<ADTabLabel> listItems, object? tabbox)
    {
        this.listItems = listItems;
    }

    /// <summary>Java <c>getElementAt</c>: null when index is out of range.</summary>
    public ADTabLabel? getElementAt(int index) => index >= 0 && index < listItems.Count ? listItems[index] : null;

    /// <summary>Java <c>getSize</c>.</summary>
    public int getSize() => listItems.Count;

    /// <summary>Java static class <c>ADTabLabel</c>: label, tabLevel, description.</summary>
    public class ADTabLabel
    {
        /// <summary>The label.</summary>
        public string? label;

        /// <summary>The tab level.</summary>
        public int tabLevel;

        /// <summary>The description.</summary>
        public string? description;

        /// <summary>Java ctor.</summary>
        public ADTabLabel(string label, int tabLevel)
        {
            this.label = label;
            this.tabLevel = tabLevel;
        }

        /// <summary>Java ctor.</summary>
        public ADTabLabel(string label, int tabLevel, string description) : this(label, tabLevel)
        {
            this.description = description;
        }
    }

    /// <summary>Java <c>getControls()</c> - 0.</summary>
    public int getControls() => 0;

    /// <summary>Java <c>newListcell(Listitem item)</c>.</summary>
    public object? newListcell(object? item) => null;

    /// <summary>Java <c>newListitem(Listbox listbox)</c>.</summary>
    public object? newListitem(object? listbox) => null;

    /// <summary>Java <c>render(Listitem item, Object data)</c>: renders the tab label (the ZK list render is not ported).</summary>
    public void render(object? item, object? data)
    {
    }
}
