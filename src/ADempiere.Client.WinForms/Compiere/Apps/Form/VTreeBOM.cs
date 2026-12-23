using System.Globalization;
using System.Media;
using System.Text;
using Compiere.Apps;
using Compiere.Apps.Search;
using Compiere.MiniGrid;
using Compiere.Model;
using Compiere.Model.Lookup;
using Compiere.Model.Product;
using Compiere.Swing;
using Adempiere.Plaf;
using Compiere.Util;

namespace Compiere.Apps.Forms;

/// <summary>
/// BOM tree maintenance: shows the bill-of-material tree of a product (explosion or implosion) next to the selected
/// product's BOM lines. Port of <c>org.compiere.apps.form.VTreeBOM</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>CPanel</c> and implements <c>FormPanel</c>, <c>ActionListener</c>, <c>ListSelectionListener</c>,
/// <c>PropertyChangeListener</c>, <c>VetoableChangeListener</c>, <c>TreeSelectionListener</c> and
/// <c>TableModelListener</c>. The port extends <see cref="CPanel"/>, implements <see cref="FormPanel"/> and
/// <see cref="IVetoableChangeListener"/> and keeps the other callbacks as methods
/// (<see cref="ActionPerformed"/>, <see cref="TableChanged"/>, <see cref="PropertyChange"/>, <see cref="ValueChanged(TreeNode)"/>),
/// because C# uses events/delegates instead of listener interfaces.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>FormPanel.dispose()</c> is implemented explicitly (<c>void FormPanel.Dispose()</c>) because a
/// <see cref="Control"/> already has <see cref="Control.Dispose()"/>.</item>
/// <item><c>JTree</c>/<c>DefaultMutableTreeNode</c>/<c>DefaultTreeSelectionModel</c>/<c>TreePath</c> →
/// <see cref="TreeView"/>/<see cref="TreeNode"/>: each Java node's user object (a <c>Vector&lt;Object&gt;</c> line) is the
/// node's <see cref="TreeNode.Tag"/>, the node text is the product <see cref="KeyNamePair"/> name, and the selection
/// callbacks are <see cref="TreeView.AfterSelect"/> → <see cref="ValueChanged(TreeNode)"/>. Java's package-private
/// <c>myJTree</c> subclass only overrode <c>convertValueToText</c>; that single behaviour is folded into the node creation
/// (<see cref="CreateNode"/>), so the port has no separate tree class (documented deviation).
/// <c>makeVisible</c>/<c>scrollPathToVisible</c> → <see cref="TreeNode.Expand"/> plus
/// <see cref="TreeView.SelectedNode"/> and <see cref="TreeView.Nodes"/>' <c>EnsureVisible</c> helper;
/// <c>expandRow</c>/<c>collapseRow</c> → <see cref="TreeNode.ExpandAll"/>/<see cref="TreeNode.Collapse"/>.</item>
/// <item><c>Enumeration</c> of nodes (the search cursor) → a <see cref="List{T}"/> of <see cref="TreeNode"/> plus an
/// index, which reproduces the same incremental search across key presses.</item>
/// <item><c>JSplitPane</c> → <see cref="SplitContainer"/> (<see cref="Orientation.Vertical"/> split, divider 300);
/// <c>JScrollPane</c> → <see cref="CScrollPane"/> with the viewport's control collection.</item>
/// <item><c>JPopupMenu</c> → <see cref="ContextMenuStrip"/>; <c>CMenuItem</c> → <see cref="CMenuItem"/> (the ported menu
/// item type); <c>Env.getImageIcon(...)</c> is not declared by the ported <see cref="Env"/>, so the two menu items carry
/// their text only (implemented locally — reported as a gap).</item>
/// <item><c>JCheckBox</c> → <see cref="CCheckBox"/>; <c>addActionListener</c> → <see cref="CheckBox.CheckedChanged"/> and
/// <c>doClick()</c> → toggling <see cref="CheckBox.Checked"/> (which raises the same handler).</item>
/// <item><c>DefaultTableModel</c> has no port: the BOM lines are loaded into the ported <see cref="MiniTable"/> with
/// <see cref="MiniTable.AddColumn"/> + <see cref="MiniTable.SetRowCount"/> + <see cref="MiniTable.SetValueAt"/> (the
/// private <see cref="LoadTableBomRows"/>), and column 0 is hidden with <see cref="MiniTable.SetColumnVisibility"/>.</item>
/// <item><c>firePropertyChange(NODE_SELECTION, …)</c> has no listener in Java; the port raises the
/// <see cref="NodeSelection"/> event with the same name constant (see <see cref="NODE_SELECTION"/>) and keeps the empty
/// <see cref="PropertyChange"/> method for the <c>PropertyChangeListener</c> role.</item>
/// <item><c>tableBOM.getModel().addTableModelListener(this)</c> → the empty <see cref="TableChanged"/> method (Java's body
/// is empty), wired to <see cref="DataGridView.CellValueChanged"/> for signature parity.</item>
/// <item><c>MProduct</c>/<c>MProductBOM</c>/<c>MUOM</c>/<c>Query</c> are the ported model classes: the generated
/// getters become row properties (<c>M_Product_ID</c>, <c>Value</c>, <c>Name</c>, <c>C_UOM_ID</c>, <c>UOMSymbol</c>,
/// <c>M_ProductBOM_ID</c>, <c>BOMQty</c>, <c>Line</c>), <c>MProduct.get</c> → <see cref="MProduct.Get"/>, and
/// <c>Query(...).setParameters(new Object[]{…}).list()</c> → <see cref="Query.SetParameters(object?[])"/> +
/// <see cref="Query.List{T}"/>.</item>
/// <item><c>KeyEvent.getSource()</c> in <see cref="KeyPressed(object?,KeyEventArgs)"/> → the WinForms event sender, which is
/// the control that raised the event (a <see cref="KeyEventArgs"/> carries no source).</item>
/// <item><c>Env.ONE</c> (a <c>BigDecimal</c> constant) is not declared by the ported <see cref="Env"/>; the value is
/// <c>1m</c>. <c>BigDecimal</c> → <see cref="decimal"/>; <c>StringBuffer</c> → <see cref="StringBuilder"/>.</item>
/// </list>
/// <para><b>Constants:</b> <see cref="SerialVersionUid"/>, <see cref="NODE_SELECTION"/> and the private
/// <c>DIVIDER_LOCATION</c> (300), which keeps its Java value. <b>Nested types:</b> Java's <c>ListItem</c> helper class (a
/// plain id/name/description holder used only by the tree renderer) is ported as the nested <see cref="ListItem"/>.</para>
/// </remarks>
public class VTreeBOM : CPanel, FormPanel, IVetoableChangeListener
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 1L;

    /// <summary>Property name raised when a node is selected (Java <c>NODE_SELECTION</c>).</summary>
    public const string NODE_SELECTION = "NodeSelected";

    /// <summary>Split-pane divider location (Java <c>DIVIDER_LOCATION</c>).</summary>
    private const int DIVIDER_LOCATION = 300;

    /// <summary>Window number (Java <c>m_WindowNo</c>).</summary>
    private int m_WindowNo;

    /// <summary>The hosting form frame (Java <c>m_frame</c>).</summary>
    private FormFrame? m_frame;

    /// <summary>The active tree (Java <c>m_tree</c>, a <c>myJTree</c>).</summary>
    private TreeView m_tree = new();

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(VTreeBOM));

    /// <summary>North panel (Java <c>northPanel</c>).</summary>
    private readonly CPanel m_northPanel = new();

    /// <summary>South panel (Java <c>southPanel</c>).</summary>
    private readonly CPanel m_southPanel = new();

    /// <summary>Second south panel (Java <c>southPanel2</c>).</summary>
    private readonly CPanel m_southPanel2 = new();

    /// <summary>Product label (Java <c>labelProduct</c>).</summary>
    private readonly CLabel m_labelProduct = new();

    /// <summary>Product lookup (Java <c>fieldProduct</c>).</summary>
    private VLookup? m_fieldProduct;

    /// <summary>Implosion check box (Java <c>implosion</c>).</summary>
    private readonly CCheckBox m_implosion = new();

    /// <summary>Tree info label (Java <c>treeInfo</c>).</summary>
    private readonly CLabel m_treeInfo = new();

    /// <summary>Spacer label (Java <c>spacer</c>).</summary>
    private readonly CLabel m_spacer = new();

    /// <summary>Split pane (Java <c>splitPane</c>).</summary>
    private readonly SplitContainer m_splitPane = new();

    /// <summary>Data scroll pane (Java <c>dataPane</c>).</summary>
    private readonly CScrollPane m_dataPane = new();

    /// <summary>Tree scroll pane (Java <c>treePane</c>).</summary>
    private readonly CScrollPane m_treePane = new();

    /// <summary>Expand-tree check box (Java <c>treeExpand</c>).</summary>
    private readonly CCheckBox m_treeExpand = new();

    /// <summary>Tree search field (Java <c>treeSearch</c>).</summary>
    private readonly CTextField m_treeSearch = new(10);

    /// <summary>Tree search label (Java <c>treeSearchLabel</c>).</summary>
    private readonly CLabel m_treeSearchLabel = new();

    /// <summary>Current search text (Java <c>m_search</c>).</summary>
    private string m_search = string.Empty;

    /// <summary>Nodes left to search (Java <c>m_nodeEn</c>, an <c>Enumeration</c>).</summary>
    private List<TreeNode>? m_nodeEn;

    /// <summary>Cursor inside <see cref="m_nodeEn"/> (the port's replacement for the enumeration state).</summary>
    private int m_nodeIndex;

    /// <summary>The selected model node (Java <c>m_selectedNode</c>).</summary>
    private TreeNode? m_selectedNode;

    /// <summary>Identifier of the selected product (Java <c>m_selected_id</c>).</summary>
    private int m_selected_id;

    /// <summary>Root node (Java <c>m_root</c>).</summary>
    private TreeNode? m_root;

    /// <summary>Confirm panel (Java <c>confirmPanel</c>).</summary>
    private readonly ConfirmPanel m_confirmPanel = new(true);

    /// <summary>Status bar (Java <c>statusBar</c>).</summary>
    private readonly StatusBar m_statusBar = new();

    /// <summary>BOM table (Java <c>tableBOM</c>).</summary>
    private readonly MiniTable m_tableBOM = new();

    /// <summary>BOM rows (Java <c>dataBOM</c>).</summary>
    private readonly List<List<object?>> m_dataBOM = [];

    /// <summary>BOM column names (Java <c>columnNames</c>).</summary>
    private List<string>? m_columnNames;

    /// <summary>Whether the tree is reloaded from the selected node (Java <c>reload</c>).</summary>
    private bool m_reload;

    /// <summary>Login language (Java <c>language</c>).</summary>
    private readonly Language m_language = Language.GetLoginLanguage();

    /// <summary>Popup menu (Java <c>popupMenu</c>).</summary>
    private readonly ContextMenuStrip m_popupMenu = new();

    /// <summary>BOM menu item (Java <c>mBOM</c>).</summary>
    private CMenuItem? m_mBOM;

    /// <summary>Implosion menu item (Java <c>mImplosion</c>).</summary>
    private CMenuItem? m_mImplosion;

    /// <summary>Product lookup model (Java <c>m_fieldProduct</c>).</summary>
    private MLookup? m_productLookup;

    /// <summary>Raised when a node is selected (Java <c>firePropertyChange(NODE_SELECTION, null, nd)</c>).</summary>
    public event Action<TreeNode>? NodeSelection;

    /// <summary>
    /// The session context (Java <c>getCtx</c>).
    /// </summary>
    /// <returns>the context.</returns>
    public IDictionary<string, object?> GetCtx() => Env.GetCtx();

    /// <summary>
    /// Initialises the form (Java <c>init</c>).
    /// </summary>
    /// <param name="windowNo">the window number.</param>
    /// <param name="frame">the hosting form frame.</param>
    public void Init(int windowNo, FormFrame frame)
    {
        m_WindowNo = windowNo;
        m_frame = frame;
        log.Info("VMerge.init - WinNo=" + m_WindowNo);
        try
        {
            PreInit();
            JbInit();

            frame.GetContentPane()?.Controls.Add(this);
        }
        catch (Exception ex)
        {
            log.Log(LogLevel.Severe, "VTreeMaintenance.init", ex);
        }
    }	//	init

    /// <summary>
    /// Fills the product combo and prepares the split pane (Java <c>preInit</c>).
    /// </summary>
    private void PreInit()
    {
        m_productLookup = MLookupFactory.Get(GetCtx(), m_WindowNo,
            MColumn.GetColumn_ID(MProduct.Table_Name, "M_Product_ID"),
            DisplayType.Search, m_language, MProduct.COLUMNNAME_M_Product_ID, 0, false,
            " M_Product.IsSummary = 'N'");
        m_fieldProduct = new VLookup("M_Product_ID", false, false, true, m_productLookup);
        //	Java overrides setValue() in an anonymous subclass to reload the BOM; the port registers the veto listener
        //	the class already implements (same trigger: the product value changed).
        m_fieldProduct.AddVetoableChangeListener(this);

        m_implosion.CheckedChanged += (_, _) => ActionPerformed("Implosion");
        m_splitPane.Panel2.Controls.Add(m_dataPane);
        m_splitPane.Panel1.Controls.Add(m_treePane);
    }	//	preInit

    /// <summary>
    /// Builds the BOM table's model (Java <c>loadTableBOM</c>).
    /// </summary>
    private void LoadTableBOM()
    {
        //  Header Info
        m_columnNames =
        [
            Msg.Translate(GetCtx(), "Select"),          // 0
            Msg.Translate(GetCtx(), "IsActive"),        // 1
            Msg.Translate(GetCtx(), "Line"),            // 2
            Msg.Translate(GetCtx(), "M_Product_ID"),    // 3
            Msg.Translate(GetCtx(), "C_UOM_ID"),        // 4
            Msg.Translate(GetCtx(), "QtyBOM"),          // 5
        ];

        LoadTableBomRows();

        m_tableBOM.SetColumnClass(0, typeof(bool), false);          //  0 Select
        m_tableBOM.SetColumnClass(1, typeof(bool), false);          //  1 IsActive
        m_tableBOM.SetColumnClass(2, typeof(int), false);           //  2 Line
        m_tableBOM.SetColumnClass(3, typeof(KeyNamePair), false);   //  3 M_Product_ID
        m_tableBOM.SetColumnClass(4, typeof(KeyNamePair), false);   //  4 C_UOM_ID
        m_tableBOM.SetColumnClass(5, typeof(decimal), false);       //  5 QtyBOM

        m_tableBOM.SetMultiSelection(false);
        m_tableBOM.SetColumnVisibility(m_tableBOM.Columns[0], false);
        m_tableBOM.AutoSize();
    }   //  dynInit

    /// <summary>
    /// Rebuilds the BOM table from the collected rows (substitute for Java's <c>new DefaultTableModel(data, columnNames)</c>).
    /// </summary>
    private void LoadTableBomRows()
    {
        m_tableBOM.Columns.Clear();
        m_tableBOM.Rows.Clear();
        foreach (var columnName in m_columnNames ?? [])
        {
            m_tableBOM.AddColumn(columnName);
        }

        m_tableBOM.SetRowCount(m_dataBOM.Count);
        for (var row = 0; row < m_dataBOM.Count; row++)
        {
            var cells = m_dataBOM[row];
            for (var col = 0; col < cells.Count && col < m_tableBOM.Columns.Count; col++)
            {
                m_tableBOM.SetValueAt(cells[col], row, col);
            }
        }
    }

    /// <summary>
    /// Builds the static UI (Java <c>jbInit</c>).
    /// </summary>
    private void JbInit()
    {
        Dock = DockStyle.Fill;
        MinimumSize = new Size(640, 480);

        m_labelProduct.Text = Msg.GetElement(GetCtx(), "M_Product_ID");
        m_implosion.Text = Msg.GetElement(GetCtx(), "Implosion");
        m_treeInfo.Text = "    ";
        m_spacer.Text = "    ";
        m_northPanel.Dock = DockStyle.Top;
        m_northPanel.AutoSize = true;
        m_northPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;

        //
        Controls.Add(m_splitPane);
        Controls.Add(m_northPanel);

        m_northPanel.Controls.Add(m_labelProduct);
        m_northPanel.Controls.Add(m_fieldProduct);
        m_northPanel.Controls.Add(m_implosion);
        m_northPanel.Controls.Add(m_spacer);
        m_northPanel.Controls.Add(m_treeInfo);

        m_treeExpand.Text = Msg.GetMsg(Env.GetCtx(), "ExpandTree");
        m_treeExpand.Name = "Expand";
        m_treeExpand.CheckedChanged += (_, _) => ActionPerformed("Expand");
        //
        m_treeSearchLabel.Text = Msg.GetMsg(Env.GetCtx(), "TreeSearch") + " ";
        m_treeSearchLabel.SetLabelFor(m_treeSearch);
        m_treeSearchLabel.ToolTipText = Msg.GetMsg(Env.GetCtx(), "TreeSearchText");
        m_treeSearch.BackColor = AdempierePLAF.GetInfoBackground();
        m_treeSearch.KeyDown += (sender, e) => KeyPressed(sender, e);

        m_southPanel.Dock = DockStyle.Bottom;
        m_southPanel.AutoSize = true;
        m_southPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Controls.Add(m_southPanel);
        m_confirmPanel.AddActionListener(OnActionPerformed);
        m_confirmPanel.WireButton(m_confirmPanel.GetOKButton(), ConfirmPanel.A_OK);
        m_confirmPanel.WireButton(m_confirmPanel.GetCancelButton(), ConfirmPanel.A_CANCEL);
        m_southPanel.Controls.Add(m_confirmPanel);

        m_southPanel2.Dock = DockStyle.Top;
        m_southPanel2.AutoSize = true;
        m_southPanel2.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        m_southPanel.Controls.Add(m_southPanel2);
        m_southPanel2.Controls.Add(m_treeExpand);
        m_southPanel2.Controls.Add(m_spacer);
        m_southPanel2.Controls.Add(m_treeSearchLabel);
        m_southPanel2.Controls.Add(m_treeSearch);

        //	Split pane
        m_splitPane.Dock = DockStyle.Fill;
        m_splitPane.Orientation = Orientation.Vertical;
        m_treePane.Dock = DockStyle.Fill;
        m_tree.Dock = DockStyle.Fill;
        m_tree.HideSelection = false;
        m_tree.AfterSelect += (_, e) => ValueChanged(e.Node);
        m_tree.MouseUp += OnTreeMouseUp;
        m_tree.KeyDown += (sender, e) => KeyPressed(sender, e);
        m_treePane.GetViewport().Controls.Add(m_tree);
        m_dataPane.Dock = DockStyle.Fill;
        m_dataPane.GetViewport().Controls.Add(m_tableBOM);
        m_tableBOM.Dock = DockStyle.Fill;
        m_splitPane.SplitterDistance = DIVIDER_LOCATION;

        //	Popup menu
        m_mBOM = new CMenuItem(Msg.GetMsg(Env.GetCtx(), "BOM"));
        m_mBOM.Click += (_, _) => ActionPerformed("BOM");
        m_popupMenu.Items.Add(m_mBOM);

        m_mImplosion = new CMenuItem(Msg.GetMsg(Env.GetCtx(), "Implosion"));
        m_mImplosion.Click += (_, _) => ActionPerformed("ImplosionMenu");
        m_popupMenu.Items.Add(m_mImplosion);
    }	//	jbInit

    /// <summary>
    /// Enter-key handler of the tree and the search field (Java <c>keyPressed</c>).
    /// </summary>
    /// <param name="sender">the control that raised the key event (Java's <c>e.getSource()</c>).</param>
    /// <param name="e">the key event.</param>
    protected void KeyPressed(object? sender, KeyEventArgs e)
    {
        //  *** Tree ***
        if (e.KeyCode == Keys.Enter && ReferenceEquals(sender, m_tree))
        {
            if (m_tree.SelectedNode is null)
            {
                Beep();
            }
            else
            {
                SetSelectedNode(m_tree.SelectedNode);
            }
        }

        //  *** treeSearch ***
        else if (e.KeyCode == Keys.Enter && ReferenceEquals(sender, m_treeSearch))
        {
            var search = m_treeSearch.Text;
            var found = false;

            //  at the end - try from top
            if (m_nodeEn is not null && m_nodeIndex >= m_nodeEn.Count)
            {
                m_search = string.Empty;
            }

            //  this is the first time
            if (!string.Equals(search, m_search, StringComparison.Ordinal))
            {
                //  get all nodes
                m_nodeEn = [];
                CollectNodes(m_root, m_nodeEn);
                m_nodeIndex = 0;
                m_search = search;
            }

            //  search the nodes
            while (!found && m_nodeEn is not null && m_nodeIndex < m_nodeEn.Count)
            {
                var nd = m_nodeEn[m_nodeIndex++];
                if (nd.Tag is List<object?> nodeInfo
                    && nodeInfo.Count > 3
                    && nodeInfo[3] is KeyNamePair pp)
                {
                    var uoName = pp.Name ?? string.Empty;
                    //	compare in upper case
                    if (uoName.ToUpperInvariant().Contains(search.ToUpperInvariant(), StringComparison.Ordinal))
                    {
                        found = true;
                        m_tree.SelectedNode = nd;
                        nd.Expand();                //	expand it
                        nd.EnsureVisible();
                    }
                }
            }

            if (!found)
            {
                Beep();
            }
        }   //  treeSearch
    }   //  keyPressed

    /// <summary>
    /// Collects every node of a subtree in pre-order (Java's <c>preorderEnumeration</c>).
    /// </summary>
    /// <param name="node">the subtree root, or <see langword="null"/>.</param>
    /// <param name="nodes">the list to fill.</param>
    private static void CollectNodes(TreeNode? node, List<TreeNode> nodes)
    {
        if (node is null)
        {
            return;
        }

        nodes.Add(node);
        foreach (TreeNode child in node.Nodes)
        {
            CollectNodes(child, nodes);
        }
    }

    /// <summary>
    /// Sets the selected node and raises the node-selection notification (Java <c>setSelectedNode</c>).
    /// </summary>
    /// <param name="nd">the node.</param>
    private void SetSelectedNode(TreeNode nd)
    {
        log.Config("Node = " + nd.Text);
        m_selectedNode = nd;
        //
        NodeSelection?.Invoke(nd);
    }   //  setSelectedNode

    /// <summary>
    /// Disposes the hosting frame (Java <c>dispose</c>; explicit because <see cref="Control.Dispose()"/> already exists).
    /// </summary>
    void FormPanel.Dispose()
    {
        if (m_frame is not null)
        {
            m_frame.Dispose();
        }

        m_frame = null;
    }	//	dispose

    /// <summary>
    /// Reacts to the product lookup change (Java <c>vetoableChange</c>).
    /// </summary>
    /// <param name="e">the change event.</param>
    public void VetoableChange(PropertyChangeEvent e)
    {
        var name = e.PropertyName;
        var value = e.NewValue;
        log.Info("VAllocation.vetoableChange - " + name + "=" + value);
        if (value is null)
        {
            return;
        }

        //  BPartner
        if (name == "M_Product_ID")
        {
            ActionLoadBOM();
        }
    }   //  vetoableChange

    /// <summary>
    /// Handles the panel's action commands (Java <c>actionPerformed</c>, which dispatched on the event source).
    /// </summary>
    /// <param name="actionCommand">the action command: <c>BOM</c>, <c>Implosion</c>, <c>ImplosionMenu</c>, <c>Expand</c>,
    /// <c>Ok</c> or <c>Cancel</c>.</param>
    public void ActionPerformed(string actionCommand)
    {
        if (actionCommand == "BOM")
        {
            m_fieldProduct?.SetValue(m_selected_id);
            if (m_implosion.Checked)
            {
                m_implosion.Checked = !m_implosion.Checked;
            }
        }

        if (actionCommand == "ImplosionMenu")
        {
            m_fieldProduct?.SetValue(m_selected_id);
            if (!m_implosion.Checked)
            {
                m_implosion.Checked = !m_implosion.Checked;
            }
        }

        if (actionCommand == "Implosion")
        {
            ActionLoadBOM();
        }

        if (actionCommand == ConfirmPanel.A_OK)
        {
            ActionLoadBOM();
        }

        // 4Layers - Close window when cancel is pressed
        if (actionCommand == ConfirmPanel.A_CANCEL)
        {
            ((FormPanel)this).Dispose();
        }
        else if (actionCommand == "Expand")
        {
            ExpandTree();
        }
        // 4Layers - End
    }	//	actionPerformed

    /// <summary>
    /// Fills the tree with the whole BOM of the selected product (Java <c>action_loadBOM</c>).
    /// </summary>
    private void ActionLoadBOM()
    {
        m_frame?.SetCursor(Cursors.WaitCursor);

        m_reload = false;

        var m_Product_ID = GetM_Product_ID();
        if (m_Product_ID == 0)
        {
            return;
        }

        var product = MProduct.Get(GetCtx(), m_Product_ID);
        if (product is null)
        {
            return;
        }

        m_treeInfo.Text = "    Current Selection: " + product.Value;

        var line = new List<object?>(17)
        {
            false,                                                  //  0 Select
            product.IsActive == "Y",                                //  1 IsActive
            0,                                                      // 2 Line
        };
        var pp = new KeyNamePair(product.M_Product_ID,
            (product.Value ?? string.Empty) + "_" + (product.Name ?? string.Empty));
        line.Add(pp);                                               //  3 M_Product_ID
        var u = new MUOM(product.GetCtx(), product.C_UOM_ID, product.Get_TrxName());
        var uom = new KeyNamePair(product.C_UOM_ID, u.UOMSymbol);
        line.Add(uom);                                              //  4 C_UOM_ID
        line.Add(1m);                                               //  5 QtyBOM

        var parent = CreateNode(line);
        m_root = parent;

        m_dataBOM.Clear();

        if (IsImplosion())
        {
            foreach (var bomline in GetParentBOMs(m_Product_ID))
            {
                AddParent(bomline, parent);
            }

            AttachTree(parent);
        }
        else
        {
            foreach (var bom in GetChildBOMs(m_Product_ID, true))
            {
                AddChild(bom, parent);
            }

            AttachTree(parent);
        }

        LoadTableBOM();
        m_splitPane.SplitterDistance = DIVIDER_LOCATION;

        m_frame?.SetCursor(Cursors.Default);
    }	//	action_fillTree

    /// <summary>
    /// Attaches the (re)built tree to the tree view (port of Java's <c>m_tree = new myJTree(parent)</c> plus listener
    /// registration).
    /// </summary>
    /// <param name="parent">the root node.</param>
    private void AttachTree(TreeNode parent)
    {
        m_tree.Nodes.Clear();
        m_tree.Nodes.Add(parent);
        parent.Expand();
    }

    /// <summary>
    /// Reloads the table from the selected node (Java <c>action_reloadBOM</c>).
    /// </summary>
    private void ActionReloadBOM()
    {
        m_frame?.SetCursor(Cursors.WaitCursor);

        m_reload = true;

        var m_Product_ID = m_selected_id;

        if (m_Product_ID == 0)
        {
            return;
        }

        var product = MProduct.Get(GetCtx(), m_Product_ID);
        if (product is null)
        {
            return;
        }

        m_treeInfo.Text = "    Current Selection: " + product.Value;

        var line = new List<object?>(17)
        {
            false,                                                  //  0 Select
            product.IsActive == "Y",                                //  1 IsActive
            0,                                                      // 2 Line
        };
        var pp = new KeyNamePair(product.M_Product_ID,
            (product.Value ?? string.Empty) + "_" + (product.Name ?? string.Empty));
        line.Add(pp);                                               //  3 M_Product_ID
        var u = new MUOM(product.GetCtx(), product.C_UOM_ID, product.Get_TrxName());
        var uom = new KeyNamePair(product.C_UOM_ID, u.UOMSymbol);
        line.Add(uom);                                              //  4 C_UOM_ID
        line.Add(1m);                                               //  5 QtyBOM

        var parent = CreateNode(line);

        m_dataBOM.Clear();

        if (IsImplosion())
        {
            foreach (var bomline in GetParentBOMs(m_Product_ID))
            {
                AddParent(bomline, parent);
            }
        }
        else
        {
            foreach (var bom in GetChildBOMs(m_Product_ID, true))
            {
                AddChild(bom, parent);
            }
        }

        LoadTableBOM();

        m_frame?.SetCursor(Cursors.Default);
    }	//	action_fillTree

    /// <summary>
    /// Adds a child product (and its own children) to the tree (Java <c>addChild</c>).
    /// </summary>
    /// <param name="bomline">the BOM line.</param>
    /// <param name="parent">the parent node.</param>
    public void AddChild(MProductBOM bomline, TreeNode parent)
    {
        var product = MProduct.Get(GetCtx(), bomline.M_ProductBOM_ID);
        if (product is null)
        {
            return;
        }

        var line = new List<object?>(17)
        {
            false,                                              //  0 Select
            bomline.IsActive == "Y",                            //  1 IsActive
            bomline.Line,                                       // 2 Line
        };
        var pp = new KeyNamePair(product.M_Product_ID,
            (product.Value ?? string.Empty) + "_" + (product.Name ?? string.Empty));
        line.Add(pp);                                           //  3 M_Product_ID
        var u = new MUOM(product.GetCtx(), product.C_UOM_ID, product.Get_TrxName());
        var uom = new KeyNamePair(product.C_UOM_ID, u.UOMSymbol);
        line.Add(uom);                                          //  4 C_UOM_ID
        line.Add(bomline.BOMQty ?? 0m);                         //  5 QtyBOM

        var child = CreateNode(line);
        parent.Nodes.Add(child);

        if (m_selected_id == bomline.M_Product_ID || GetM_Product_ID() == bomline.M_Product_ID)
        {
            m_dataBOM.Add(line);
        }

        if (m_reload)
        {
            return;
        }

        foreach (var bom in GetChildBOMs(bomline.M_ProductBOM_ID, false))
        {
            AddChild(bom, child);
        }
    }

    /// <summary>
    /// Adds a parent product (and its own parents) to the tree (Java <c>addParent</c>).
    /// </summary>
    /// <param name="bom">the BOM line.</param>
    /// <param name="parent">the parent node.</param>
    public void AddParent(MProductBOM bom, TreeNode parent)
    {
        var product = MProduct.Get(GetCtx(), bom.M_Product_ID);
        if (product is null)
        {
            return;
        }

        var line = new List<object?>(17)
        {
            false,                                              //  0 Select
            product.IsActive == "Y",                            //  1 IsActive
            bom.Line,                                           // 2 Line
        };
        var pp = new KeyNamePair(product.M_Product_ID,
            (product.Value ?? string.Empty) + "_" + (product.Name ?? string.Empty));
        line.Add(pp);                                           //  3 M_Product_ID
        var u = new MUOM(product.GetCtx(), product.C_UOM_ID, product.Get_TrxName());
        var uom = new KeyNamePair(product.C_UOM_ID, u.UOMSymbol);
        line.Add(uom);                                          //  4 C_UOM_ID
        line.Add(bom.BOMQty ?? 0m);                             //  5 QtyBOM

        m_dataBOM.Add(line);

        var child = CreateNode(line);
        parent.Nodes.Add(child);

        if (m_reload)
        {
            return;
        }

        foreach (var bomline in GetParentBOMs(bom.M_Product_ID))
        {
            AddParent(bomline, child);
        }
    }

    /// <summary>
    /// Creates a tree node for a BOM line (port of <c>myJTree.convertValueToText</c>: the node text is the product
    /// key-name pair's name).
    /// </summary>
    /// <param name="line">the line (the Java node's user object).</param>
    /// <returns>the node.</returns>
    private static TreeNode CreateNode(List<object?> line)
    {
        var text = line.Count > 3 && line[3] is KeyNamePair pp ? pp.Name ?? string.Empty : string.Empty;
        return new TreeNode(text) { Tag = line };
    }

    /// <summary>
    /// Tree selection listener (Java <c>valueChanged(TreeSelectionEvent)</c>).
    /// </summary>
    /// <param name="node">the selected node.</param>
    public void ValueChanged(TreeNode? node)
    {
        m_selectedNode = node;

        /* if nothing is selected */
        if (m_selectedNode is null)
        {
            return;
        }

        if (m_selectedNode.Tag is List<object?> nodeInfo
            && nodeInfo.Count > 3
            && nodeInfo[3] is KeyNamePair pp)
        {
            m_selected_id = pp.Key;
        }

        ActionReloadBOM();
    }

    /// <summary>
    /// List selection listener (Java <c>valueChanged(ListSelectionEvent)</c>; Java returns early while the value is
    /// adjusting).
    /// </summary>
    /// <param name="isAdjusting">whether the value is still adjusting.</param>
    public void ListValueChanged(bool isAdjusting)
    {
        if (isAdjusting)
        {
            return;
        }
    }	//	valueChanged

    /// <summary>
    /// Expands or collapses the whole tree (Java <c>expandTree</c>).
    /// </summary>
    private void ExpandTree()
    {
        if (m_treeExpand.Checked)
        {
            m_tree.ExpandAll();
        }
        else
        {
            m_tree.CollapseAll();
        }
    }   //  expandTree

    /// <summary>
    /// Property-change listener role of the Java class; the body is empty there (Java <c>propertyChange</c>).
    /// </summary>
    /// <param name="e">the event.</param>
    public void PropertyChange(PropertyChangeEvent e)
    {
        _ = e;
    }	//	propertyChange

    /// <summary>
    /// Table model listener role of the Java class; the body is empty there (Java <c>tableChanged</c>).
    /// </summary>
    /// <param name="e">the event.</param>
    public void TableChanged(EventArgs e)
    {
        _ = e;
    }

    /// <summary>Whether the tree shows the implosion (Java <c>isImplosion</c>).</summary>
    /// <returns>the flag.</returns>
    private bool IsImplosion() => m_implosion.Checked;

    /// <summary>The selected product of the lookup (Java <c>getM_Product_ID</c>).</summary>
    /// <returns>the product id, or 0.</returns>
    private int GetM_Product_ID()
    {
        var product = m_fieldProduct?.GetValue();
        return product is null ? 0 : Convert.ToInt32(product, CultureInfo.InvariantCulture);
    }

    /// <summary>Loads the child BOM lines of a product (Java <c>getChildBOMs</c>).</summary>
    /// <param name="m_Product_ID">the product.</param>
    /// <param name="onlyActiveRecords">whether inactive lines are filtered out.</param>
    /// <returns>the BOM lines.</returns>
    private List<MProductBOM> GetChildBOMs(int m_Product_ID, bool onlyActiveRecords)
    {
        var filter = MProductBOM.COLUMNNAME_M_Product_ID + "=?"
                   + (onlyActiveRecords ? " AND IsActive='Y'" : string.Empty);
        return new Query(GetCtx(), MProductBOM.Table_Name, filter, null)
            .SetParameters(new object?[] { m_Product_ID })
            .List<MProductBOM>();
    }

    /// <summary>Loads the parent BOM lines of a product (Java <c>getParentBOMs</c>).</summary>
    /// <param name="m_Product_ID">the product.</param>
    /// <returns>the BOM lines that use the product.</returns>
    private List<MProductBOM> GetParentBOMs(int m_Product_ID)
    {
        var filter = MProductBOM.COLUMNNAME_M_ProductBOM_ID + "=?";
        return new Query(GetCtx(), MProductBOM.Table_Name, filter, null)
            .SetParameters(new object?[] { m_Product_ID })
            .List<MProductBOM>();
    }

    /// <summary>
    /// Shows the popup menu on a right click (port of the Java <c>VTreeBOM_mouseAdapter.mouseClicked</c>).
    /// </summary>
    /// <param name="sender">the tree.</param>
    /// <param name="e">the mouse event.</param>
    private void OnTreeMouseUp(object? sender, MouseEventArgs e)
    {
        _ = sender;
        if (e.Button == MouseButtons.Right)
        {
            m_popupMenu.Show(m_tree, e.Location);
        }
        else
        {
            m_popupMenu.Close();
        }
    }

    /// <summary>
    /// Plays the system beep (substitute for the unported <c>ADialog.beep</c> — reported as a gap).
    /// </summary>
    private static void Beep() => SystemSounds.Beep.Play();

    /// <summary>
    /// Confirms panel callback: forwards the Java action command (the <see cref="AppsAction.ActionListenerHandler"/>
    /// shape).
    /// </summary>
    /// <param name="actionCommand">the Java action command.</param>
    /// <param name="source">the control that raised it (unused).</param>
    private void OnActionPerformed(string actionCommand, Control? source)
    {
        _ = source;
        ActionPerformed(actionCommand);
    }

    /// <summary>
    /// Tree maintenance list item (Java <c>VTreeBOM.ListItem</c>).
    /// </summary>
    public class ListItem
    {
        /// <summary>Creates the item (Java <c>ListItem(int, String, String, boolean, String)</c>).</summary>
        /// <param name="id">the id.</param>
        /// <param name="name">the name.</param>
        /// <param name="description">the description.</param>
        /// <param name="isSummary">whether the node is a summary.</param>
        /// <param name="imageIndicator">the image indicator (menu action).</param>
        public ListItem(int id, string? name, string? description, bool isSummary, string? imageIndicator)
        {
            this.id = id;
            this.name = name;
            this.description = description;
            this.isSummary = isSummary;
            this.imageIndicator = imageIndicator;
        }	//	ListItem

        /// <summary>The id.</summary>
        public int id;
        /// <summary>The name.</summary>
        public string? name;
        /// <summary>The description.</summary>
        public string? description;
        /// <summary>Whether the node is a summary.</summary>
        public bool isSummary;
        /// <summary>The image indicator (menu action).</summary>
        public string? imageIndicator;

        /// <summary>String representation (Java <c>toString</c>).</summary>
        /// <returns>the name, with the description in parentheses when present.</returns>
        public override string ToString()
        {
            var retValue = name;
            if (description is not null && description.Length > 0)
            {
                retValue += " (" + description + ")";
            }

            return retValue ?? string.Empty;
        }	//	toString
    }	//	ListItem
}	//	VTreeMaintenance
