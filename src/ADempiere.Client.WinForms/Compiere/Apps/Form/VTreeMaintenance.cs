using Compiere.Apps;
using Compiere.Grid.Tree;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps.Forms;

/// <summary>
/// Tree maintenance form: tree selector, tree panel, list of the selectable tree items and the add/add-all/delete/delete-all
/// actions. Port of <c>org.compiere.apps.form.VTreeMaintenance</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <see cref="TreeMaintenance"/> and implements <c>FormPanel</c>, <c>ActionListener</c>,
/// <c>ListSelectionListener</c> and <c>PropertyChangeListener</c>. The port implements <see cref="FormPanel"/> and exposes
/// the callbacks as methods (<see cref="ActionPerformed(string)"/>, <see cref="ValueChanged"/>,
/// <see cref="NodeSelected(PropertyChangeEvent)"/>) wired to the WinForms events.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>BorderLayout</c> → <see cref="DockStyle"/>; the flow-laid north panel → a <see cref="FlowLayoutPanel"/>.</item>
/// <item><c>JSplitPane</c> → <see cref="SplitContainer"/> (vertical orientation: tree left, list right).</item>
/// <item><c>JList</c>/<c>DefaultListModel</c>/<c>ListModel</c>/<c>ListSelectionModel.SINGLE_SELECTION</c> →
/// <see cref="ListBox"/> with the <see cref="TreeMaintenance.ListItem"/> objects in its item collection,
/// <see cref="ListBox.SelectedItem"/> and <see cref="ListBox.SelectedIndexChanged"/>.</item>
/// <item><c>JScrollPane</c> → <see cref="CScrollPane"/>.</item>
/// <item><c>Env.getImageIcon("FastBack24.gif")</c> etc. (the Java GIF set is not ported) → text glyphs on the
/// <see cref="CButton"/>s with the Java tool tips; <see cref="AIcon"/> has no matching 24x24 glyphs for every GIF.</item>
/// <item><c>VTreePanel.addPropertyChangeListener(VTreePanel.NODE_SELECTION, this)</c> → the ported
/// <see cref="VTreePanel.NodeSelected"/> event, whose <see cref="PropertyChangeEvent"/> carries the
/// <see cref="MTreeNode"/> in <see cref="PropertyChangeEvent.NewValue"/>.</item>
/// <item><c>MTree</c>/<c>MTreeNode</c> are the ported model classes; <c>m_tree.isAllNodes()</c>/<c>getAD_Tree_ID()</c> →
/// the generated <c>IsAllNodes</c>/<c>AD_Tree_ID</c> properties.</item>
/// <item><c>centerList.setSelectedIndex(index)</c> → <see cref="ListBox.SelectedIndex"/>; the Java loop that leaves
/// <c>index == size</c> when nothing matches sets the selection past the end, which WinForms clamps to the last item — the
/// port keeps the loop and documents the difference.</item>
/// <item>Java's public fields become the ported <see cref="TreeMaintenance"/> properties: <c>m_WindowNo</c> →
/// <see cref="TreeMaintenance.WindowNo"/>, <c>m_tree</c> → <see cref="TreeMaintenance.Tree"/>; the <c>ListItem</c> nested
/// class becomes <see cref="TreeMaintenance.ListItem"/> with the same members.</item>
/// </list>
/// <para>The class has no constant and no nested type in Java.</para>
/// </remarks>
public class VTreeMaintenance : TreeMaintenance, FormPanel
{
    /// <summary>The dialog parent panel (Java <c>panel</c>).</summary>
    private readonly CPanel m_panel = new();

    /// <summary>The hosting frame (Java <c>m_frame</c>).</summary>
    private FormFrame? m_frame;

    /// <summary>The north panel (Java <c>northPanel</c>).</summary>
    private readonly FlowLayoutPanel m_northPanel = new();

    /// <summary>The tree label (Java <c>treeLabel</c>).</summary>
    private readonly CLabel m_treeLabel = new();

    /// <summary>The tree combo box (Java <c>treeField</c>).</summary>
    private CComboBox? m_treeField;

    /// <summary>Add-all button (Java <c>bAddAll</c>).</summary>
    private readonly CButton m_bAddAll = new("<<");

    /// <summary>Add button (Java <c>bAdd</c>).</summary>
    private readonly CButton m_bAdd = new("<");

    /// <summary>Delete button (Java <c>bDelete</c>).</summary>
    private readonly CButton m_bDelete = new(">");

    /// <summary>Delete-all button (Java <c>bDeleteAll</c>).</summary>
    private readonly CButton m_bDeleteAll = new(">>");

    /// <summary>The "all nodes" check box (Java <c>cbAllNodes</c>).</summary>
    private readonly CCheckBox m_cbAllNodes = new();

    /// <summary>The tree info label (Java <c>treeInfo</c>).</summary>
    private readonly CLabel m_treeInfo = new();

    /// <summary>The split pane (Java <c>splitPane</c>).</summary>
    private readonly SplitContainer m_splitPane = new();

    /// <summary>The tree panel (Java <c>centerTree</c>).</summary>
    private VTreePanel? m_centerTree;

    /// <summary>The item list (Java <c>centerList</c>).</summary>
    private readonly ListBox m_centerList = new();

    /// <summary>
    /// Initialises the panel (Java <c>init</c>).
    /// </summary>
    /// <param name="WindowNo">the window number.</param>
    /// <param name="frame">the hosting frame.</param>
    public void Init(int WindowNo, FormFrame frame)
    {
        this.WindowNo = WindowNo;
        m_frame = frame;
        log.Info("VTreeMaintenance.init - WinNo=" + WindowNo);
        try
        {
            PreInit();
            JbInit();
            frame.GetContentPane()?.Controls.Add(m_panel);
            ActionLoadTree();
        }
        catch (Exception ex)
        {
            log.Severe("VTreeMaintenance.init: " + ex);
        }
    }

    /// <summary>
    /// Creates the tree combo box and the tree panel (Java <c>preInit</c>).
    /// </summary>
    private void PreInit()
    {
        m_treeField = new CComboBox(GetTreeData());
        m_treeField.SelectedIndexChanged += (_, _) => ActionPerformed("Tree");
        //
        m_centerTree = new VTreePanel(WindowNo, false, true);
        m_centerTree.NodeSelected += (_, e) => NodeSelected(e);
    }

    /// <summary>
    /// Builds the UI (Java <c>jbInit</c>).
    /// </summary>
    private void JbInit()
    {
        m_panel.Dock = DockStyle.Fill;
        m_treeLabel.Text = Msg.Translate(Env.GetCtx(), "AD_Tree_ID");
        m_cbAllNodes.Enabled = false;
        m_cbAllNodes.Text = Msg.Translate(Env.GetCtx(), "IsAllNodes");
        m_treeInfo.Text = " ";
        m_bAdd.ToolTipText = "Add to Tree";
        m_bAddAll.ToolTipText = "Add ALL to Tree";
        m_bDelete.ToolTipText = "Delete from Tree";
        m_bDeleteAll.ToolTipText = "Delete ALL from Tree";
        m_bAdd.Click += (_, _) => ActionPerformed("Add");
        m_bAddAll.Click += (_, _) => ActionPerformed("AddAll");
        m_bDelete.Click += (_, _) => ActionPerformed("Delete");
        m_bDeleteAll.Click += (_, _) => ActionPerformed("DeleteAll");
        m_northPanel.Dock = DockStyle.Top;
        m_northPanel.FlowDirection = FlowDirection.LeftToRight;
        m_northPanel.AutoSize = true;
        m_northPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        m_northPanel.WrapContents = false;
        //
        m_panel.Controls.Add(m_northPanel);
        m_northPanel.Controls.Add(m_treeLabel);
        if (m_treeField is not null)
        {
            m_northPanel.Controls.Add(m_treeField);
        }

        m_northPanel.Controls.Add(m_cbAllNodes);
        m_northPanel.Controls.Add(m_treeInfo);
        m_northPanel.Controls.Add(m_bAddAll);
        m_northPanel.Controls.Add(m_bAdd);
        m_northPanel.Controls.Add(m_bDelete);
        m_northPanel.Controls.Add(m_bDeleteAll);
        //
        m_panel.Controls.Add(m_splitPane);
        m_splitPane.Dock = DockStyle.Fill;
        m_splitPane.Orientation = Orientation.Vertical;
        m_splitPane.Panel1.Controls.Add(m_centerTree!);
        m_centerTree!.Dock = DockStyle.Fill;
        var listPane = new CScrollPane();
        listPane.Dock = DockStyle.Fill;
        listPane.GetViewport().Controls.Add(m_centerList);
        m_centerList.Dock = DockStyle.Fill;
        m_splitPane.Panel2.Controls.Add(listPane);
        m_centerList.SelectionMode = SelectionMode.One;
        m_centerList.SelectedIndexChanged += (_, _) => ValueChanged();
    }

    /// <summary>
    /// Disposes the panel and its window (Java <c>dispose</c>).
    /// </summary>
    public void Dispose()
    {
        if (m_frame is not null)
        {
            m_frame.Dispose();
        }

        m_frame = null;
    }

    /// <summary>
    /// Handles the panel actions (Java <c>actionPerformed</c>).
    /// </summary>
    /// <param name="actionCommand">the Java action command.</param>
    public void ActionPerformed(string actionCommand)
    {
        if (actionCommand == "Tree")
        {
            ActionLoadTree();
        }
        else if (actionCommand == "AddAll")
        {
            ActionTreeAddAll();
        }
        else if (actionCommand == "Add")
        {
            ActionTreeAdd(m_centerList.SelectedItem as TreeMaintenance.ListItem);
        }
        else if (actionCommand == "Delete")
        {
            ActionTreeDelete(m_centerList.SelectedItem as TreeMaintenance.ListItem);
        }
        else if (actionCommand == "DeleteAll")
        {
            ActionTreeDeleteAll();
        }
    }

    /// <summary>
    /// Fills the list and the tree for the selected tree (Java <c>action_loadTree</c>).
    /// </summary>
    private void ActionLoadTree()
    {
        var tree = m_treeField?.SelectedItem as KeyNamePair;
        log.Info("Tree=" + tree);
        if (tree is null || tree.Key <= 0)
        {
            m_centerList.Items.Clear();
            return;
        }

        //	Tree
        Tree = new MTree(Env.GetCtx(), tree.Key, null);
        var allNodes = Tree.IsAllNodes == "Y";
        m_cbAllNodes.Checked = allNodes;
        m_bAddAll.Enabled = !allNodes;
        m_bAdd.Enabled = !allNodes;
        m_bDelete.Enabled = !allNodes;
        m_bDeleteAll.Enabled = !allNodes;
        //

        //	List
        m_centerList.Items.Clear();
        var items = GetTreeItemData();
        foreach (var item in items)
        {
            m_centerList.Items.Add(item);
        }

        //	List
        log.Config("#" + m_centerList.Items.Count);
        //	Tree
        m_centerTree?.InitTree(Tree.AD_Tree_ID);
    }

    /// <summary>
    /// Handles a list selection change (Java <c>valueChanged</c>): the add button is enabled when the node is not in the tree.
    /// </summary>
    public void ValueChanged()
    {
        TreeMaintenance.ListItem? selected = null;
        try
        {
            //	throws an exception in Java when the root is selected
            selected = m_centerList.SelectedItem as TreeMaintenance.ListItem;
        }
        catch (Exception)
        {
            //	Java swallowed the ArrayIndexOutOfBoundsException of the root selection; the port keeps the guard.
        }

        log.Info("Selected=" + selected);
        if (selected is not null)	//	allow add if not in tree
        {
            m_bAdd.Enabled = !(m_centerTree?.SetSelectedNode(selected.Id) ?? false);
        }
    }

    /// <summary>
    /// Selects the list entry of the node selected in the tree (Java <c>propertyChange</c>).
    /// </summary>
    /// <param name="e">the property change event carrying the <see cref="MTreeNode"/>.</param>
    public void NodeSelected(PropertyChangeEvent e)
    {
        if (e.NewValue is not MTreeNode tn)
        {
            return;
        }

        log.Info(tn.ToString() ?? string.Empty);
        var size = m_centerList.Items.Count;
        var index = -1;
        for (index = 0; index < size; index++)
        {
            if (m_centerList.Items[index] is TreeMaintenance.ListItem item && item.Id == tn.GetNode_ID())
            {
                break;
            }
        }

        m_centerList.SelectedIndex = index;
    }

    /// <summary>
    /// Adds a node to the tree (Java <c>action_treeAdd</c>).
    /// </summary>
    /// <param name="item">the item.</param>
    private void ActionTreeAdd(TreeMaintenance.ListItem? item)
    {
        log.Info("Item=" + item);
        if (item is not null)
        {
            m_centerTree?.NodeChanged(true, item.Id, item.Name,
                item.Description, item.IsSummary, item.ImageIndicator);

            //	May cause Error if in tree
            AddNode(item);
        }
    }

    /// <summary>
    /// Deletes a node from the tree (Java <c>action_treeDelete</c>).
    /// </summary>
    /// <param name="item">the item.</param>
    private void ActionTreeDelete(TreeMaintenance.ListItem? item)
    {
        log.Info("Item=" + item);
        if (item is not null)
        {
            m_centerTree?.NodeChanged(false, item.Id, item.Name,
                item.Description, item.IsSummary, item.ImageIndicator);

            DeleteNode(item);
        }
    }

    /// <summary>
    /// Adds every listed node to the tree (Java <c>action_treeAddAll</c>).
    /// </summary>
    private void ActionTreeAddAll()
    {
        log.Info("");
        var size = m_centerList.Items.Count;
        for (var index = 0; index < size; index++)
        {
            ActionTreeAdd(m_centerList.Items[index] as TreeMaintenance.ListItem);
        }
    }

    /// <summary>
    /// Deletes every listed node from the tree (Java <c>action_treeDeleteAll</c>).
    /// </summary>
    private void ActionTreeDeleteAll()
    {
        log.Info("");
        var size = m_centerList.Items.Count;
        for (var index = 0; index < size; index++)
        {
            ActionTreeDelete(m_centerList.Items[index] as TreeMaintenance.ListItem);
        }
    }
}
