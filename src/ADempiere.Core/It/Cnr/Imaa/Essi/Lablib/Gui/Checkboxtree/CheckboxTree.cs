namespace It.Cnr.Imaa.Essi.Lablib.Gui.Checkboxtree;

/// <summary>
/// A tree whose nodes may be checked, e.g. the component usually found in software installers that allows the features to
/// install/uninstall to be selected. A node whose children have different checking states is greyed.
/// </summary>
/// <remarks>
/// <para>
/// <b>Swing substitution (state-only, with the real logic kept).</b> Port of
/// <c>it.cnr.imaa.essi.lablib.gui.checkboxtree.CheckboxTree</c>. Java extends <c>javax.swing.JTree</c>; the port keeps the
/// whole non-drawing contract:
/// </para>
/// <list type="bullet">
/// <item><description>the <see cref="TreeModel"/> binding and the <see cref="SetCheckingModel"/> re-linking, including the
/// Java quirk of nulling the old checking model's tree model and the repaint listener that Java installs on every checking
/// model (<see cref="RepaintRequested"/> replaces the Swing <c>repaint()</c> call);</description></item>
/// <item><description>the hit-testing logic of Java's <c>NodeCheckListener.mousePressed</c>, exposed as
/// <see cref="MousePressed"/>: outside any row → nothing, no row bounds → nothing, hotspot → toggle the row's path.
/// Java's <c>MouseAdapter</c> registration is a Swing input binding, so the UI layer routes a press to that method
/// (documented substitution);</description></item>
/// <item><description>the checking-model convenience API (<see cref="GetCheckingPaths"/>, <see cref="GetCheckingRoots"/>,
/// <see cref="GetGreyingPaths"/>, add/remove/set/clear paths, listeners);</description></item>
/// <item><description>the expansion state, so that <see cref="GetPathForRow"/> can compute the visible-row order from the
/// model plus the expanded paths (Java delegates this to the Swing UI delegate), and
/// <see cref="ExpandAll"/>/<see cref="ExpandPath"/> keep working;</description></item>
/// <item><description>the selection mode (<see cref="TreeSelectionModel"/>, initialized to discontiguous), the
/// "shows root handles" flag and the <c>"JTree.lineStyle"</c> client property.</description></item>
/// </list>
/// <para>
/// <b>Drawing/geometry gap.</b> <see cref="GetRowBounds"/> is the only geometric primitive the hit test needs and the port
/// cannot compute it: it returns <c>null</c> here and a UI layer overrides it with the row rectangle. With a real bounds
/// provider, <see cref="GetRowForLocation"/>, <see cref="MousePressed"/> and the renderer's hotspot test behave exactly like
/// Java.
/// </para>
/// <para>
/// <b>Omitted Java members and why.</b> The <c>CheckboxTree(TreeNode)</c> constructor is omitted because the port has no
/// <c>TreeNode</c> abstraction (nodes are plain objects, see <see cref="TreeModel"/>); callers build a model and use
/// <see cref="CheckboxTree(TreeModel)"/>. The default constructor is kept and supplies the same sample hierarchy that
/// Swing's <c>JTree.getDefaultTreeModel()</c> builds. The no-argument-selection/scroll/drag APIs of <c>JTree</c>
/// (<c>setRowHeight</c>, <c>scrollPathToVisible</c>, <c>startEditingAtPath</c>, <c>getSelectionModel</c> setters, …) are
/// drawing/editing concerns and are not ported.
/// </para>
/// </remarks>
public class CheckboxTree
{
    private TreeCheckingModel? m_checkingModel;
    private TreeModel? m_treeModel;
    private TreeCellRenderer? m_cellRenderer;
    private readonly TreeSelectionModel m_selectionModel = new();
    private readonly HashSet<TreePath> m_expandedPaths = [];
    private readonly Dictionary<object, object?> m_clientProperties = new(ReferenceEqualityComparer.Instance);
    private bool m_showsRootHandles;

    /// <summary>
    /// For GUI builders: creates a tree over the default sample model, with visible root handles, a
    /// <see cref="DefaultCheckboxTreeCellRenderer"/> and a default <see cref="DefaultTreeCheckingModel"/>.
    /// </summary>
    public CheckboxTree()
        : this(CreateDefaultTreeModel())
    {
    }

    /// <summary>
    /// Creates a tree over the specified data model, with visible root handles, a
    /// <see cref="DefaultCheckboxTreeCellRenderer"/> and a default <see cref="DefaultTreeCheckingModel"/>. Mouse presses are
    /// validated against the cell renderer (via <see cref="CheckboxTreeCellRenderer.IsOnHotspot"/>) and eventually passed on
    /// to the checking model.
    /// </summary>
    /// <param name="treemodel">The root model of the tree.</param>
    public CheckboxTree(TreeModel treemodel)
    {
        m_treeModel = treemodel ?? throw new ArgumentNullException(nameof(treemodel));
        Initialize();
    }

    /// <summary>Raised when the tree should be repainted (the substitute for Swing's <c>repaint()</c>).</summary>
    public event EventHandler? RepaintRequested;

    /// <summary>Convenience initialization method (Java <c>initialize</c>).</summary>
    private void Initialize()
    {
        SetCheckingModel(new DefaultTreeCheckingModel(m_treeModel));
        SetCellRenderer(new DefaultCheckboxTreeCellRenderer());
        // Java also calls addMouseListener(new NodeCheckListener()); the port exposes the same body as
        // MousePressed(int, int) because it has no AWT event dispatch (documented substitution).
        m_selectionModel.SetSelectionMode(TreeSelectionModel.DiscontiguousTreeSelection);
        SetShowsRootHandles(true);
        PutClientProperty("JTree.lineStyle", "Angled"); // for Metal L&F
        ResetExpansion();
    }

    /// <summary>Sets the renderer used to draw each cell.</summary>
    /// <param name="x">The checkbox renderer.</param>
    public void SetCellRenderer(CheckboxTreeCellRenderer x) => m_cellRenderer = x;

    /// <summary>Sets the renderer used to draw each cell. Use the other overload.</summary>
    /// <param name="x">The renderer.</param>
    [Obsolete("Use SetCellRenderer(CheckboxTreeCellRenderer) instead")]
    public void SetCellRenderer(TreeCellRenderer x) => m_cellRenderer = x;

    /// <summary>The current cell renderer (Java <c>getCellRenderer</c>).</summary>
    public TreeCellRenderer? GetCellRenderer() => m_cellRenderer;

    /// <summary>Sets the tree model and links it to the existing checking model (Java <c>setModel</c>).</summary>
    /// <param name="newModel">The new model, or <c>null</c>.</param>
    public void SetModel(TreeModel? newModel)
    {
        m_treeModel = newModel;
        ResetExpansion();
        if (m_checkingModel is not null)
        {
            m_checkingModel.SetTreeModel(newModel);
        }
    }

    /// <summary>The tree model (Java <c>getModel</c>).</summary>
    public TreeModel? GetModel() => m_treeModel;

    /// <summary>The checking model (Java <c>getCheckingModel</c>), or <c>null</c> when none is set.</summary>
    public TreeCheckingModel? GetCheckingModel() => m_checkingModel;

    /// <summary>Sets the checking model of this tree (Java <c>setCheckingModel</c>).</summary>
    /// <param name="newCheckingModel">The new checking model, or <c>null</c>.</param>
    public void SetCheckingModel(TreeCheckingModel? newCheckingModel)
    {
        // We must unlink the old TreeCheckingModel from the model of this tree and link the new one to it.
        TreeCheckingModel? oldCheckingModel = m_checkingModel;
        if (oldCheckingModel is not null)
        {
            // Null the model in the old TreeCheckingModel to avoid dangling pointers.
            oldCheckingModel.SetTreeModel(null);
        }

        m_checkingModel = newCheckingModel;
        if (newCheckingModel is not null)
        {
            newCheckingModel.SetTreeModel(GetModel());
            // Add a tree-checking listener so that the tree is repainted upon checking modifications.
            newCheckingModel.AddTreeCheckingListener(new RepaintOnCheckingChange(this));
        }
    }

    /// <summary>Returns the paths that are in the checking (Java <c>getCheckingPaths</c>).</summary>
    public TreePath[] GetCheckingPaths() => GetCheckingModel()!.GetCheckingPaths();

    /// <summary>Returns the paths that are in the checking set and are the (upper) roots of checked trees.</summary>
    public TreePath[] GetCheckingRoots() => GetCheckingModel()!.GetCheckingRoots();

    /// <summary>Clears the checking (Java <c>clearChecking</c>).</summary>
    public void ClearChecking() => GetCheckingModel()!.ClearChecking();

    /// <summary>Adds paths to the checking (Java <c>addCheckingPaths</c>).</summary>
    /// <param name="paths">The paths to add.</param>
    public void AddCheckingPaths(TreePath[] paths) => GetCheckingModel()!.AddCheckingPaths(paths);

    /// <summary>Adds a path to the checking (Java <c>addCheckingPath</c>).</summary>
    /// <param name="path">The path to add.</param>
    public void AddCheckingPath(TreePath path) => GetCheckingModel()!.AddCheckingPath(path);

    /// <summary>Sets one path as the only checked path (Java <c>setCheckingPath</c>).</summary>
    /// <param name="path">The path to check.</param>
    public void SetCheckingPath(TreePath path) => GetCheckingModel()!.SetCheckingPath(path);

    /// <summary>Sets the paths that are in the checking (Java <c>setCheckingPaths</c>).</summary>
    /// <param name="paths">The paths to check.</param>
    public void SetCheckingPaths(TreePath[] paths) => GetCheckingModel()!.SetCheckingPaths(paths);

    /// <summary>Returns the paths that are in the greying (Java <c>getGreyingPaths</c>).</summary>
    public TreePath[] GetGreyingPaths() => GetCheckingModel()!.GetGreyingPaths();

    /// <summary>Adds a listener for checking events (Java <c>addTreeCheckingListener</c>).</summary>
    /// <param name="tsl">The listener notified when a node is checked.</param>
    public void AddTreeCheckingListener(TreeCheckingListener tsl) => GetCheckingModel()!.AddTreeCheckingListener(tsl);

    /// <summary>Removes a checking listener (Java <c>removeTreeCheckingListener</c>).</summary>
    /// <param name="tsl">The listener to remove.</param>
    public void RemoveTreeCheckingListener(TreeCheckingListener tsl) => GetCheckingModel()!.RemoveTreeCheckingListener(tsl);

    /// <summary>Expands the whole tree (Java <c>expandAll</c>).</summary>
    public void ExpandAll()
    {
        TreePath? rootPath = GetPathForRow(0);
        if (rootPath is not null)
        {
            ExpandSubTree(rootPath);
        }
    }

    private void ExpandSubTree(TreePath path)
    {
        ExpandPath(path);
        object? node = path.GetLastPathComponent();
        int childrenNumber = GetModel()!.GetChildCount(node);
        var childrenPath = new TreePath[childrenNumber];
        for (int childIndex = 0; childIndex < childrenNumber; childIndex++)
        {
            childrenPath[childIndex] = path.PathByAddingChild(GetModel()!.GetChild(node, childIndex));
            ExpandSubTree(childrenPath[childIndex]);
        }
    }

    /// <summary>Marks a path as expanded (Java <c>JTree.expandPath</c>; the port keeps the expansion state only).</summary>
    /// <param name="path">The path to expand.</param>
    public void ExpandPath(TreePath path)
    {
        ArgumentNullException.ThrowIfNull(path);
        m_expandedPaths.Add(path);
    }

    /// <summary>Whether a path is expanded; the root is expanded by default, as in <c>JTree</c> (Java <c>isExpanded</c>).</summary>
    /// <param name="path">The path to test.</param>
    public bool IsExpanded(TreePath path)
    {
        ArgumentNullException.ThrowIfNull(path);
        return m_expandedPaths.Contains(path);
    }

    /// <summary>The number of visible rows for the current expansion state (Java <c>getRowCount</c>).</summary>
    public int GetRowCount()
    {
        TreePath? rootPath = GetRootPath();
        return rootPath is null ? 0 : CountRows(rootPath);
    }

    /// <summary>
    /// The path of a visible row, in the depth-first pre-order <c>JTree</c> uses: the root is row 0 and the children of a
    /// node are rows only while that node is expanded (Java <c>getPathForRow</c>).
    /// </summary>
    /// <param name="row">The zero-based visible row.</param>
    public TreePath? GetPathForRow(int row)
    {
        if (row < 0)
        {
            return null;
        }

        TreePath? rootPath = GetRootPath();
        if (rootPath is null)
        {
            return null;
        }

        int current = 0;
        return FindPathForRow(rootPath, row, ref current);
    }

    /// <summary>
    /// The visible row that contains the given point, or -1. Java's <c>JTree.getRowForLocation</c> scans the row bounds; the
    /// bounds come from the UI layer through <see cref="GetRowBounds"/> (documented geometry gap).
    /// </summary>
    /// <param name="x">The x coordinate, in the same space as the row bounds.</param>
    /// <param name="y">The y coordinate, in the same space as the row bounds.</param>
    public int GetRowForLocation(int x, int y)
    {
        for (int row = 0; ; row++)
        {
            if (GetRowBounds(row) is not TreeRowBounds bounds)
            {
                return -1;
            }

            if (bounds.Contains(x, y))
            {
                return row;
            }
        }
    }

    /// <summary>
    /// The bounds of a visible row, or <c>null</c> when unknown. Java asks the UI delegate; the port has no layout, so this
    /// returns <c>null</c> and a UI layer must override it — the documented geometry gap of the hit test.
    /// </summary>
    /// <param name="row">The zero-based visible row.</param>
    public virtual TreeRowBounds? GetRowBounds(int row) => null;

    /// <summary>The selection model, initialized to discontiguous selection as in Java's <c>initialize</c>.</summary>
    public TreeSelectionModel GetSelectionModel() => m_selectionModel;

    /// <summary>Whether the root handles are shown (Java <c>getShowsRootHandles</c>).</summary>
    public bool GetShowsRootHandles() => m_showsRootHandles;

    /// <summary>Sets whether the root handles are shown (Java <c>setShowsRootHandles</c>).</summary>
    /// <param name="newValue">The new flag.</param>
    public void SetShowsRootHandles(bool newValue) => m_showsRootHandles = newValue;

    /// <summary>Stores a client property (Java <c>JTree.putClientProperty</c>; the port keeps a plain dictionary).</summary>
    /// <param name="key">The key.</param>
    /// <param name="value">The value, or <c>null</c> to remove it.</param>
    public void PutClientProperty(object key, object? value)
    {
        ArgumentNullException.ThrowIfNull(key);
        if (value is null)
        {
            m_clientProperties.Remove(key);
        }
        else
        {
            m_clientProperties[key] = value;
        }
    }

    /// <summary>Reads a client property (Java <c>JTree.getClientProperty</c>).</summary>
    /// <param name="key">The key.</param>
    public object? GetClientProperty(object key)
    {
        ArgumentNullException.ThrowIfNull(key);
        return m_clientProperties.TryGetValue(key, out object? value) ? value : null;
    }

    /// <summary>
    /// Handles a mouse press at the given coordinates: this is the body of Java's inner
    /// <c>NodeCheckListener.mousePressed</c> (which used <c>mousePressed</c> instead of <c>mouseClicked</c> for
    /// performance). A press outside any node is ignored, a press on an invalid node is ignored, and a press on the renderer
    /// hotspot toggles the row's checking path.
    /// </summary>
    /// <param name="x">The x coordinate of the press.</param>
    /// <param name="y">The y coordinate of the press.</param>
    public void MousePressed(int x, int y)
    {
        int row = GetRowForLocation(x, y);
        if (row == -1)
        {
            // click outside any node
            return;
        }

        TreeRowBounds? rect = GetRowBounds(row);
        if (rect is not TreeRowBounds rowBounds)
        {
            // click on an invalid node
            return;
        }

        if (((CheckboxTreeCellRenderer)GetCellRenderer()!).IsOnHotspot(x - rowBounds.X, y - rowBounds.Y))
        {
            GetCheckingModel()!.ToggleCheckingPath(GetPathForRow(row)!);
        }
    }

    /// <inheritdoc />
    public override string ToString()
    {
        string retVal = base.ToString() ?? string.Empty;
        TreeCheckingModel? tcm = GetCheckingModel();
        if (tcm is not null)
        {
            return retVal + "\n" + tcm;
        }

        return retVal;
    }

    private void FireRepaintRequested() => RepaintRequested?.Invoke(this, EventArgs.Empty);

    private TreePath? GetRootPath()
    {
        if (m_treeModel is null)
        {
            return null;
        }

        object? root = m_treeModel.GetRoot();
        return root is null ? null : new TreePath(root);
    }

    private void ResetExpansion()
    {
        m_expandedPaths.Clear();
        TreePath? rootPath = GetRootPath();
        if (rootPath is not null)
        {
            m_expandedPaths.Add(rootPath);
        }
    }

    private int CountRows(TreePath path)
    {
        int count = 1;
        if (!IsExpanded(path))
        {
            return count;
        }

        object? node = path.GetLastPathComponent();
        int childrenNumber = m_treeModel!.GetChildCount(node);
        for (int childIndex = 0; childIndex < childrenNumber; childIndex++)
        {
            count += CountRows(path.PathByAddingChild(m_treeModel!.GetChild(node, childIndex)));
        }

        return count;
    }

    private TreePath? FindPathForRow(TreePath path, int row, ref int current)
    {
        if (current == row)
        {
            return path;
        }

        current++;
        if (!IsExpanded(path))
        {
            return null;
        }

        object? node = path.GetLastPathComponent();
        int childrenNumber = m_treeModel!.GetChildCount(node);
        for (int childIndex = 0; childIndex < childrenNumber; childIndex++)
        {
            TreePath childPath = path.PathByAddingChild(m_treeModel!.GetChild(node, childIndex));
            TreePath? found = FindPathForRow(childPath, row, ref current);
            if (found is not null)
            {
                return found;
            }
        }

        return null;
    }

    /// <summary>
    /// The sample hierarchy that Swing's <c>JTree.getDefaultTreeModel()</c> builds for the no-argument constructor (root
    /// "JTree" with the "colors", "sports" and "food" branches).
    /// </summary>
    private static TreeModel CreateDefaultTreeModel()
    {
        var model = new DefaultTreeModel("JTree");
        object? rootNode = model.GetRoot();
        AddBranch(model, rootNode, "colors", ["blue", "violet", "red", "yellow"]);
        AddBranch(model, rootNode, "sports", ["basketball", "soccer", "football", "hockey"]);
        AddBranch(model, rootNode, "food", ["hot dogs", "pizza", "ravioli", "bananas"]);
        return model;
    }

    private static void AddBranch(DefaultTreeModel model, object? parent, string branch, string[] leaves)
    {
        model.AddChild(parent, branch);
        foreach (string leaf in leaves)
        {
            model.AddChild(branch, leaf);
        }
    }

    /// <summary>
    /// Repaints the tree when the checking changes; the port's substitute for Java's anonymous
    /// <see cref="TreeCheckingListener"/> that calls <c>repaint()</c>.
    /// </summary>
    private sealed class RepaintOnCheckingChange(CheckboxTree owner) : TreeCheckingListener
    {
        /// <inheritdoc />
        public void ValueChanged(TreeCheckingEvent e) => owner.FireRepaintRequested();
    }
}
