namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.zkoss.zul.Treerow</c> stand-in: a row of a <see cref="Treeitem"/>.</summary>
public class Treerow : HtmlBasedComponent
{
    /// <summary>The parent tree item (Java ZK <c>getParent()</c>).</summary>
    public new Treeitem? Parent { get; private set; }

    /// <summary>Java ZK <c>getParent()</c>.</summary>
    public new Treeitem? getParent() => Parent;

    /// <summary>Java ZK <c>setParent(Treeitem)</c>: attaches this row to the tree item.</summary>
    public void setParent(Treeitem? parent)
    {
        Parent = parent;
        if (parent is not null && !parent.Children.Contains(this))
        {
            parent.Children.Add(this);
        }
    }

    /// <summary>Java ZK <c>getLabel()</c>: the text of the first label child, or <see langword="null"/>.</summary>
    public string? getLabel()
    {
        foreach (var child in Children)
        {
            if (child is Label label)
            {
                return label.getValue();
            }

            if (child is Treecell cell)
            {
                return cell.getLabel();
            }
        }

        return null;
    }

    /// <summary>The draggable type/flag (Java ZK <c>setDraggable(String)</c>/<c>getDraggable()</c>).</summary>
    public string? Draggable { get; private set; }

    /// <summary>Java ZK <c>setDraggable(String)</c>.</summary>
    public void setDraggable(string? draggable) => Draggable = draggable;

    /// <summary>Java ZK <c>getDraggable()</c>.</summary>
    public string? getDraggable() => Draggable;

    /// <summary>The droppable type(s) (Java ZK <c>setDroppable(String)</c>/<c>getDroppable()</c>).</summary>
    public string? Droppable { get; private set; }

    /// <summary>Java ZK <c>setDroppable(String)</c>.</summary>
    public void setDroppable(string? droppable) => Droppable = droppable;

    /// <summary>Java ZK <c>getDroppable()</c>.</summary>
    public string? getDroppable() => Droppable;
}
