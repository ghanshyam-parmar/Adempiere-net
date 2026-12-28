namespace org.adempiere.webui.component;

/// <summary>
/// Port of the ZK <c>Tree</c> component (org.zkoss.zul.Tree) as used by the ported zkwebui classes: the child list of
/// <see cref="Treechildren"/>/<see cref="Treeitem"/> roots, <c>getItems</c> (the root items), <c>clear</c> and
/// <c>removeChild</c>. The ZK DOM rendering and the tree model/renderer plumbing are not ported.
/// </summary>
public class Tree : HtmlBasedComponent
{
    /// <summary>Java ZK <c>getItems()</c>: the root tree items (items directly under the tree or under a root
    /// <see cref="Treechildren"/>).</summary>
    public List<Treeitem> getItems()
    {
        var result = new List<Treeitem>();
        foreach (var child in Children)
        {
            if (child is Treeitem item)
            {
                result.Add(item);
            }
            else if (child is Treechildren children)
            {
                result.AddRange(children.getItems());
            }
        }

        return result;
    }

    /// <summary>Java ZK <c>clear()</c>: removes all children.</summary>
    public void clear() => Children.Clear();
}

/// <summary>Port of the ZK <c>Treechildren</c> component (org.zkoss.zul.Treechildren): the tree items of a node.</summary>
public class Treechildren : HtmlBasedComponent
{
    /// <summary>The owning tree item (set when the children are appended to a <see cref="Treeitem"/>).</summary>
    public Treeitem? ParentItem { get; set; }

    /// <summary>Java ZK <c>getItems()</c>: the child tree items.</summary>
    public List<Treeitem> getItems()
    {
        var result = new List<Treeitem>();
        foreach (var child in Children)
        {
            if (child is Treeitem item)
            {
                result.Add(item);
            }
        }

        return result;
    }

    /// <summary>Java ZK <c>getItemCount()</c>: the number of child tree items (plus Treechildren children count as
    /// Java's getItemCount returns the number of children items).</summary>
    public int getItemCount() => getItems().Count;

    /// <inheritdoc />
    public override void appendChild(object? child)
    {
        base.appendChild(child);
        if (child is Treeitem item)
        {
            item.ParentItem = ParentItem;
        }
    }
}

/// <summary>Port of the ZK <c>Treecols</c> component (org.zkoss.zul.Treecols): the tree header columns.</summary>
public class Treecols : HtmlBasedComponent
{
}

/// <summary>Port of the ZK <c>Treecol</c> component (org.zkoss.zul.Treecol): a tree header column with a label.</summary>
public class Treecol : HtmlBasedComponent
{
    /// <summary>The column label.</summary>
    public string? Label { get; private set; }

    /// <summary>Java ZK <c>Treecol()</c>.</summary>
    public Treecol()
    {
    }

    /// <summary>Java ZK <c>Treecol(String label)</c>.</summary>
    public Treecol(string? label) => Label = label;

    /// <summary>Java ZK <c>getLabel()</c>.</summary>
    public string? getLabel() => Label;

    /// <summary>Java ZK <c>setLabel(String)</c>.</summary>
    public void setLabel(string? label) => Label = label;
}

/// <summary>Port of the ZK <c>Treecell</c> component (org.zkoss.zul.Treecell): a cell of a tree row.</summary>
public class Treecell : HtmlBasedComponent
{
    /// <summary>The cell label.</summary>
    public string? Label { get; private set; }

    /// <summary>Java ZK <c>Treecell()</c>.</summary>
    public Treecell()
    {
    }

    /// <summary>Java ZK <c>Treecell(String label)</c>.</summary>
    public Treecell(string? label) => Label = label;

    /// <summary>Java ZK <c>getLabel()</c>.</summary>
    public string? getLabel() => Label;

    /// <summary>Java ZK <c>setLabel(String)</c>.</summary>
    public void setLabel(string? label) => Label = label;
}
