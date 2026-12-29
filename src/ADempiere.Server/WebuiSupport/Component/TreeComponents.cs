namespace org.adempiere.webui.component;

/// <summary>
/// Port of the ZK <c>Tree</c> component (org.zkoss.zul.Tree) as used by the ported zkwebui classes: the child list of
/// <see cref="Treechildren"/>/<see cref="Treeitem"/> roots, <c>getItems</c> (the root items), <c>clear</c> and
/// <c>removeChild</c>. The ZK DOM rendering and the tree model/renderer plumbing are not ported.
/// </summary>
public class Tree : HtmlBasedComponent, org.adempiere.webui.util.ITree
{
    /// <summary>Java ZK <c>isMultiple()</c>/<c>setMultiple(boolean)</c>.</summary>
    public bool Multiple { get; private set; } = true;

    /// <summary>Java ZK <c>setMultiple(boolean)</c>.</summary>
    public void setMultiple(bool multiple) => Multiple = multiple;

    /// <summary>Java ZK <c>isMultiple()</c>.</summary>
    public bool isMultiple() => Multiple;

    /// <summary>Java ZK <c>isFixedLayout()</c>/<c>setFixedLayout(boolean)</c>.</summary>
    public bool FixedLayout { get; private set; } = true;

    /// <summary>Java ZK <c>setFixedLayout(boolean)</c>.</summary>
    public void setFixedLayout(bool fixedLayout) => FixedLayout = fixedLayout;

    /// <summary>Java ZK <c>isFixedLayout()</c>.</summary>
    public bool isFixedLayout() => FixedLayout;

    /// <summary>Java ZK <c>setClass(String)</c>: maps to the CSS class.</summary>
    public void setClass(string? cssClass) => setSclass(cssClass);

    private object? model;

    private object? treeitemRenderer;

    private int pageSize;

    /// <summary>Java <c>Tree.getTreechildren()</c> (the <see cref="org.adempiere.webui.util.ITree"/> member).</summary>
    org.adempiere.webui.util.ITreechildren? org.adempiere.webui.util.ITree.GetTreechildren() => getTreechildren();

    /// <summary>Java ZK <c>getModel()</c>: the tree model set through <see cref="setModel"/>.</summary>
    public object? getModel() => model;

    /// <summary>
    /// Java ZK <c>setModel(Object)</c>: stores the model and builds the tree items for a
    /// <see cref="SimpleTreeModel"/> (the ZK lazy rendering is ported by materialising the root's children as
    /// <see cref="Treeitem"/> rows with their nested children; the header columns are kept).
    /// </summary>
    public void setModel(object? model)
    {
        this.model = model;
        RebuildFromModel();
    }

    /// <summary>Java ZK <c>getTreeitemRenderer()</c>/<c>setTreeitemRenderer(TreeitemRenderer)</c>.</summary>
    public object? getTreeitemRenderer() => treeitemRenderer;

    /// <summary>Java ZK <c>setTreeitemRenderer(TreeitemRenderer)</c>.</summary>
    public void setTreeitemRenderer(object? treeitemRenderer) => this.treeitemRenderer = treeitemRenderer;

    /// <summary>Java ZK <c>setPageSize(int)</c>.</summary>
    public void setPageSize(int pageSize) => this.pageSize = pageSize;

    /// <summary>Java ZK <c>getPageSize()</c>.</summary>
    public int getPageSize() => pageSize;

    /// <summary>Java ZK <c>getTreecols()</c>: the tree header columns child, or null.</summary>
    public Treecols? getTreecols()
    {
        foreach (var child in Children)
        {
            if (child is Treecols cols)
            {
                return cols;
            }
        }

        return null;
    }

    /// <summary>Java ZK <c>getTreefoot()</c>: the tree foot child (not ported; always null).</summary>
    public object? getTreefoot() => null;

    /// <summary>Java ZK <c>getTreechildren()</c>: the root treechildren child, or null.</summary>
    public Treechildren? getTreechildren()
    {
        foreach (var child in Children)
        {
            if (child is Treechildren children)
            {
                return children;
            }
        }

        return null;
    }

    /// <summary>Java ZK <c>setSelectedItem(Treeitem item)</c>: selects the given item (clearing the selection of all
    /// other items first); null clears the selection.</summary>
    public void setSelectedItem(Treeitem? item)
    {
        foreach (var root in getItems())
        {
            ClearSelection(root);
        }

        item?.setSelected(true);
    }

    private static void ClearSelection(Treeitem item)
    {
        item.setSelected(false);
        foreach (var child in item.Children)
        {
            if (child is Treechildren children)
            {
                foreach (var childItem in children.getItems())
                {
                    ClearSelection(childItem);
                }
            }
        }
    }

    /// <summary>Java ZK <c>getSelectedItem()</c>: the first selected tree item in the tree, or null.</summary>
    public Treeitem? getSelectedItem()
    {
        foreach (var item in getItems())
        {
            var selected = FindSelected(item);
            if (selected != null)
            {
                return selected;
            }
        }

        return null;
    }

    private static Treeitem? FindSelected(Treeitem item)
    {
        if (item.isSelected())
        {
            return item;
        }

        foreach (var child in item.Children)
        {
            if (child is Treechildren children)
            {
                foreach (var childItem in children.getItems())
                {
                    var selected = FindSelected(childItem);
                    if (selected != null)
                    {
                        return selected;
                    }
                }
            }
        }

        return null;
    }

    /// <summary>
    /// Java ZK <c>renderItemByPath(int[] path)</c>: the tree item at the child-index path from the roots; when the
    /// items are stale with respect to the current model they are rebuilt from the model first.
    /// </summary>
    public Treeitem? renderItemByPath(int[]? path)
    {
        if (path == null || path.Length == 0)
        {
            return null;
        }

        var item = GetItemAtPath(path);
        if (item == null && model != null)
        {
            RebuildFromModel();
            item = GetItemAtPath(path);
        }

        return item;
    }

    private Treeitem? GetItemAtPath(int[] path)
    {
        var roots = getItems();
        if (path[0] < 0 || path[0] >= roots.Count)
        {
            return null;
        }

        var current = roots[path[0]];
        for (var i = 1; i < path.Length; i++)
        {
            Treechildren? children = null;
            foreach (var child in current.Children)
            {
                if (child is Treechildren tc)
                {
                    children = tc;
                    break;
                }
            }

            if (children == null)
            {
                return null;
            }

            var items = children.getItems();
            if (path[i] < 0 || path[i] >= items.Count)
            {
                return null;
            }

            current = items[path[i]];
        }

        return current;
    }

    private void RebuildFromModel()
    {
        Children.RemoveAll(child => child is Treechildren);
        if (model is SimpleTreeModel treeModel && treeModel.getRoot() is SimpleTreeNode root)
        {
            var rootChildren = new Treechildren();
            BuildItems(rootChildren, root.Children);
            Children.Add(rootChildren);
        }
    }

    private void BuildItems(Treechildren parent, IEnumerable<SimpleTreeNode> nodes)
    {
        foreach (var node in nodes)
        {
            var item = new Treeitem();
            item.Tree = this;
            item.setValue(node);
            item.setLabel(node.Name ?? node.Data?.ToString() ?? string.Empty);
            parent.appendChild(item);
            if (node.Children.Count > 0)
            {
                var childChildren = new Treechildren();
                item.appendChild(childChildren);
                BuildItems(childChildren, node.Children);
            }
        }
    }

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
public class Treechildren : HtmlBasedComponent, org.adempiere.webui.util.ITreechildren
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

    /// <summary>Java <c>getChildren()</c> (<see cref="org.adempiere.webui.util.ITreechildren"/>).</summary>
    IList<object?> org.adempiere.webui.util.ITreechildren.GetChildren() => Children;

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

    /// <summary>Java ZK <c>Treecell(String label, String image)</c>: a cell with text and an image source.</summary>
    public Treecell(string? label, string? image)
    {
        Label = label;
        Image = image;
    }

    /// <summary>The cell image source (Java ZK <c>getImage()</c>/<c>setImage(String)</c>).</summary>
    public string? Image { get; private set; }

    /// <summary>Java ZK <c>getImage()</c>.</summary>
    public string? getImage() => Image;

    /// <summary>Java ZK <c>setImage(String)</c>.</summary>
    public void setImage(string? image) => Image = image;

    /// <summary>Java ZK <c>getLabel()</c>.</summary>
    public string? getLabel() => Label;

    /// <summary>Java ZK <c>setLabel(String)</c>.</summary>
    public void setLabel(string? label) => Label = label;
}
