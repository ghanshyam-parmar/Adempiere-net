namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.zkoss.zul.Treeitem</c> stand-in: a tree node holding its <see cref="Treerow"/>.</summary>
public class Treeitem : HtmlBasedComponent
{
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

    /// <inheritdoc />
    public override void appendChild(object? child)
    {
        base.appendChild(child);
        if (child is Treerow row)
        {
            row.setParent(this);
        }
    }
}
