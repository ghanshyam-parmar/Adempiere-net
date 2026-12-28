namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.zkoss.zul.Treeitem</c> stand-in: a tree node holding its <see cref="Treerow"/>, a value and
/// optional <see cref="Treechildren"/> child items (with its parent tree item).</summary>
public class Treeitem : HtmlBasedComponent
{
    /// <summary>The node value (Java ZK <c>getValue()</c>/<c>setValue(Object)</c>).</summary>
    public object? Value { get; set; }

    /// <summary>The parent tree item (Java ZK <c>getParentItem()</c>).</summary>
    public Treeitem? ParentItem { get; set; }

    private bool selected;

    /// <summary>Java ZK <c>isSelected()</c>.</summary>
    public bool isSelected() => selected;

    /// <summary>Java ZK <c>setSelected(boolean)</c>.</summary>
    public void setSelected(bool value) => selected = value;

    /// <summary>Java ZK <c>getValue()</c>.</summary>
    public object? getValue() => Value;

    /// <summary>Java ZK <c>setValue(Object)</c>.</summary>
    public void setValue(object? value) => Value = value;

    /// <summary>Java ZK <c>getParentItem()</c>.</summary>
    public Treeitem? getParentItem() => ParentItem;

    /// <summary>Java ZK <c>getTreerow()</c>: the first <see cref="Treerow"/> child, or <see langword="null"/>.</summary>
    public Treerow? getTreerow()
    {
        foreach (var child in Children)
        {
            if (child is Treerow row)
            {
                return row;
            }
        }

        return null;
    }

    /// <summary>Java ZK <c>getLabel()</c>: the text of the tree row's first label cell when present.</summary>
    public string? getLabel() => getTreerow()?.getLabel();

    /// <summary>Java ZK <c>setLabel(String)</c>: sets the label cell of the tree row (creating the row and its label
    /// cell when not present).</summary>
    public void setLabel(string? label)
    {
        var row = getTreerow();
        if (row is null)
        {
            row = new Treerow();
            appendChild(row);
        }

        foreach (var child in row.Children)
        {
            if (child is Label existing)
            {
                existing.setValue(label);
                return;
            }
        }

        row.appendChild(new Label(label));
    }

    /// <inheritdoc />
    public override void appendChild(object? child)
    {
        base.appendChild(child);
        if (child is Treerow row)
        {
            row.setParent(this);
        }
        else if (child is Treechildren children)
        {
            children.ParentItem = this;
        }
    }
}
