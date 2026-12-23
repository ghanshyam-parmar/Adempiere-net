using System.Media;
using System.Text;
using Adempiere.Exceptions;
using Adempiere.Plaf;
using Compiere.Apps;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Swing;
using Compiere.Util;
using De.Schaeffer.Compiere.Tools;

namespace Compiere.Grid.Tree;

/// <summary>
/// Tree panel that displays a dictionary tree, its shortcut (favourite) bar, the tree search field and the node-editing
/// support of the main menu window. Port of <c>org.compiere.grid.tree.VTreePanel</c>.
/// </summary>
/// <remarks>
/// <para>Java's panel is a <c>JTree</c> over an <c>AdempiereTreeModel</c> plus: the Outlook-style shortcut bar, which is a
/// <c>JXTaskPaneContainer</c> of vertical <c>JToolBar</c>s whose buttons are the "favourites" (<c>AD_TreeBar</c> rows and
/// the recent items of <c>AD_RecentItem</c>); a search field that cycles through the pre-order enumeration of the root;
/// an expand-all check box; the cut/paste (move node) popup commands; the persisted add/remove of favourites; and the
/// node-editing entry point <see cref="NodeChanged(bool,int,string?,string?,bool,string?)"/> which the node editor calls
/// after it adds, renames or deletes a node. All of that is reproduced here.</para>
/// <para>The selection is published as the .NET event <see cref="NodeSelected"/>: Java fired
/// <c>firePropertyChange(NODE_SELECTION, null, node)</c>, so a caller that did
/// <c>treePanel.addPropertyChangeListener(VTreePanel.NODE_SELECTION, this)</c> subscribes to this event and reads the
/// <see cref="PropertyChangeEvent.NewValue"/> (the <see cref="MTreeNode"/>). <see cref="NODE_SELECTION"/> is kept as the
/// property name of the event.</para>
/// <para><b>Documented substitutions (Swing/AWT → WinForms):</b></para>
/// <list type="bullet">
/// <item><c>JTree</c>/<c>TreeModel</c>/<c>TreePath</c>/<c>DefaultTreeSelectionModel</c>/<c>DefaultMutableTreeNode</c> →
/// <see cref="TreeView"/> plus the ported <see cref="AdempiereTreeModel"/>, which carries the payload
/// <see cref="MTreeNode"/> in <see cref="TreeNode.Tag"/> and maps every payload node to its view node
/// (<see cref="AdempiereTreeModel.FindViewNode"/>). A <c>TreePath</c> therefore becomes that view node: selecting a node is
/// <see cref="TreeView.SelectedNode"/> = view node, and <c>makeVisible</c>/<c>scrollPathToVisible</c> become
/// <see cref="TreeNode.EnsureVisible"/>. <c>tree.setModel(model)</c> becomes binding the model root to
/// <see cref="TreeView.Nodes"/>. The single-selection tree selection model is the <see cref="TreeView"/> default (one
/// selected node), so no selection-model object is carried over.</item>
/// <item><c>JTree.getRowForLocation</c>/<c>getPathForLocation</c> → <see cref="TreeView.GetNodeAt(Point)"/>;
/// <c>getPathBounds</c> → <see cref="TreeNode.Bounds"/>; <c>setSelectionRow</c> → <see cref="TreeView.SelectedNode"/>;
/// <c>getSelectionPath().getLastPathComponent()</c> → the selected view node's <see cref="TreeNode.Tag"/>.</item>
/// <item><c>tree.updateUI()</c> (the Java node edit re-reads the model tree) → the corresponding
/// <see cref="AdempiereTreeModel"/> operations: <see cref="AdempiereTreeModel.InsertNodeInto"/>,
/// <see cref="AdempiereTreeModel.RemoveNodeFromParent"/> and <see cref="AdempiereTreeModel.NodeChanged"/>, which keep the
/// WinForms view in step with the payload and notify the listeners. There is no UI-object to re-install.</item>
/// <item><c>tree.setCellRenderer(new VTreeCellRenderer())</c> → a <see cref="TreeView"/> paints its nodes itself and has no
/// pluggable renderer: the ported <see cref="VTreeCellRenderer"/> is called per node (<see cref="ApplyNodeStyles"/>) and
/// its text, tooltip and foreground colour are copied onto the <see cref="TreeNode"/>. The <see cref="TreeNode"/> has no
/// image of its own in this port, so the renderer's icon is applied through the tree's <see cref="TreeView.ImageList"/>
/// and <see cref="TreeNode.ImageKey"/> (<see cref="ApplyNodeImage"/>): the list is filled from the same Font Awesome glyphs
/// the renderer resolves, plus the leaf/open/closed defaults. The WinForms tree draws its own plus/minus handles and
/// lines.</item>
/// <item><c>JPanel</c> → <see cref="CPanel"/>; <c>JScrollPane</c> → <see cref="CScrollPane"/> (<c>getViewport().add(x)</c>
/// → <see cref="Control.Controls"/> of the pane, which <i>is</i> its viewport); <c>JSplitPane</c> →
/// <see cref="SplitContainer"/> (<c>setDividerLocation</c>/<c>getDividerLocation</c> →
/// <see cref="SplitContainer.SplitterDistance"/>; the Java "divider location 0 + divider size 0" of the no-bar case becomes
/// <see cref="SplitContainer.Panel1Collapsed"/>); <c>JToolBar</c> → <see cref="ToolStrip"/> (a vertical bar is a
/// <see cref="ToolStrip"/> with <see cref="ToolStrip.LayoutStyle"/> =
/// <see cref="ToolStripLayoutStyle.VerticalStackWithOverflow"/> and no dock, because a docked strip forces the horizontal
/// style); <c>JButton</c> → <see cref="CButton"/> hosted by a <see cref="ToolStripControlHost"/> (a
/// <see cref="ToolStrip"/> hosts items, not controls); <c>JPopupMenu</c> → <see cref="ContextMenuStrip"/>;
/// <c>CMenuItem</c> → <see cref="CMenuItem"/> (it is a <see cref="ToolStripMenuItem"/>);
/// <c>JLabel</c> → <see cref="CLabel"/>; <c>JTextField</c> → <see cref="CTextField"/>; <c>JCheckBox</c> →
/// <see cref="CCheckBox"/>.</item>
/// <item><c>JXTaskPaneContainer</c> → a one-column <see cref="TableLayoutPanel"/> with auto-sized rows (the vertical stack);
/// <c>JXTaskPane</c> → the ported <see cref="CollapsiblePanel"/> (title + collapsible content). The SwingX-specific
/// behaviour is not reproduced: <c>AdempiereTaskPaneUI</c> and <c>setAnimated</c> have no counterpart, the container/task
/// pane background is the form background, and the task pane content is added with <see cref="CollapsiblePanel.Add"/>.</item>
/// <item><c>Icon</c> → <see cref="Image"/>: the client ships no GIF set, so <c>Env.getImageIcon2(ConfirmPanel.A_NEW + "16")</c>
/// and <c>MTreeNode.getIcon()</c> (which returns the GIF file name in the port) are resolved to the client's Font Awesome
/// glyphs by <see cref="GetNodeIcon"/> (<c>AIcon</c>).</item>
/// <item><c>Insets</c> → <see cref="Padding"/>; <c>Dimension</c> → <see cref="Size"/>; <c>setOpaque(false)</c> on a button →
/// a flat, borderless <see cref="Button"/> (a WinForms button cannot be transparent over the bar);
/// <c>setRequestFocusEnabled(false)</c> → <see cref="Control.TabStop"/> = <see langword="false"/>;
/// <c>setLightWeightPopupEnabled(false)</c> and <c>setFloatable</c>/<c>setRollover</c>/<c>setBorder(empty)</c> on the bars
/// map to the <see cref="ContextMenuStrip"/>/<see cref="ToolStrip"/> defaults and are not reproduced (WinForms menus are
/// native windows and a <see cref="ToolStrip"/> is neither floatable nor bordered).</item>
/// <item><c>ActionListener</c> → <see cref="ActionPerformed(string?,Control?)"/> for controls and
/// <see cref="ActionPerformed(ToolStripItem?)"/> for the menu items (a WinForms control carries no action command in its
/// event, so the Java <c>ActionEvent</c>'s source and command are passed explicitly). <c>KeyStroke</c>/<c>InputMap</c>/
/// <c>AbstractAction</c> (the <c>TransferHandler</c> cut/paste action map entries) → <see cref="Keys"/> handling in
/// <see cref="SetMappings"/> (<c>Ctrl+X</c>/<c>Ctrl+V</c> on the tree); the two menu items carry the same shortcuts.</item>
/// <item><c>ActionEvent.getActionCommand()</c> of a <see cref="CMenuItem"/> → <see cref="ToolStripItem.Name"/> (the port's
/// carrier for a menu item's command); the Java <c>TransferHandler</c> action names (<c>cut-to-clipboard</c>,
/// <c>paste-from-clipboard</c>) are kept as the constants <see cref="A_CUT"/> and <see cref="A_PASTE"/>.</item>
/// <item><c>MouseAdapter</c>/<c>KeyAdapter</c> inner classes → the nested <see cref="VTreePanel_mouseAdapter"/> and
/// <see cref="VTreePanel_keyAdapter"/>, subscribed to the controls' .NET events; the Java event's <c>getSource()</c>
/// discrimination becomes the event <c>sender</c>.</item>
/// <item><c>TransferHandler</c>/<c>Transferable</c>/<c>DropMode.INSERT</c> → <see cref="Control.DoDragDrop"/> plus the
/// <see cref="Control.ItemDrag"/>/<see cref="Control.DragEnter"/>/<see cref="Control.DragOver"/>/
/// <see cref="Control.DragDrop"/> events and the ported <see cref="TransferableTreeNode"/> as the data object payload.
/// The Java class <c>VTreeTransferHandler</c> is <b>not ported yet</b> in this repository and the panel is its only user, so
/// it is reproduced in this file as <see cref="VTreeTransferHandler"/>. A WinForms drop reports no child index, so a drop
/// inserts at index 0 (Java's <c>getChildIndex() == -1</c> fallback); the "paste" half of <c>importData</c> (after a leaf /
/// as first child of a summary) is reproduced exactly, driven by <see cref="Paste"/>. Java's <c>exportDone</c> removes the
/// dragged node when the action is MOVE; in this port the model's insert <i>is</i> the move
/// (<see cref="MTreeNode.Add"/> re-parents the node), so the handler is called with
/// <see cref="VTreeTransferHandler.NONE"/> after the drop — see <see cref="OnTreeItemDrag"/>.</item>
/// <item><c>UIManager.addPropertyChangeListener</c> for <c>"lookAndFeel"</c> → no counterpart: the ported
/// <see cref="UIManager"/> raises no look-and-feel event and installs no component UI, so
/// <see cref="SetLookAndFeelChanged"/> is the hook that sets <see cref="lookAndFeelChanged"/> (the paint override then
/// re-runs the split-pane border removal, as in Java).</item>
/// <item><c>JTree.expandRow</c>/<c>collapseRow</c> loops → <see cref="TreeView.ExpandAll"/> and
/// <see cref="TreeView.CollapseAll"/>; Java's collapse loop starts at row count (out of range) and stops above row 0, i.e. it
/// leaves the root row expanded, which the port keeps by re-expanding the first root node.</item>
/// <item><c>Env.parseContext</c> is not declared by the ported <see cref="Env"/>: <see cref="ParseContext"/> is a
/// behaviour-verbatim local substitute (the same gap and the same workaround as <c>GridTab</c>/<c>ReportEngine</c>); it is
/// called through <c>global::Compiere.Util.Util</c> because inside the <c>Compiere.*</c> namespaces the simple name
/// <c>Util</c> binds to the <c>Compiere.Util</c> namespace. <c>Env.getFrame</c> → <see cref="Control.FindForm"/>,
/// <c>ADialog.beep</c> → <see cref="SystemSounds.Beep"/>; <c>AEnv.zoom</c> is not declared by the ported
/// <see cref="AEnv"/>, so <see cref="Zoom"/> opens an <see cref="AWindow"/> with the query (the same chain the ported
/// <c>DocumentSearch</c> uses); <c>deleteEx(true)</c> → <see cref="MRecentItem.Delete(bool)"/>;
/// <c>MTable.get_Translation(column)</c> → the ported <see cref="PO.Get_Translation(string?,string?)"/> with the login
/// language (the column name constant is qualified as
/// <c>global::Adempiere.Core.Domains.Models.X_AD_Table.COLUMNNAME_Name</c>, the generated table's own constant);
/// <c>recentItem.getRecord_ID()</c> → the numeric value of the generated (string) <c>Record_ID</c> column, read through
/// <c>PO.Get_ValueAsInt</c> because <c>MRecentItem.GetRecordID</c> is private.</item>
/// <item>The ported <see cref="MTreeNode"/> declares no <c>getParent</c>/<c>getPath</c>/<c>getIndex</c>/<c>isLeaf</c>
/// (Java inherited them from <c>DefaultMutableTreeNode</c>); they are replaced by the model's view-node tree:
/// <see cref="GetParentNode"/> walks <see cref="TreeNode.Parent"/>, the child index is <see cref="TreeNode.Index"/> and the
/// leaf test is <see cref="MTreeNode.GetChildCount"/> = 0 — the JDK's own <c>DefaultMutableTreeNode.isLeaf()</c>
/// (<c>return getChildCount() == 0;</c>), which is what <c>nd.isLeaf()</c> called on an <c>MTreeNode</c> evaluates (the
/// model's <c>asksAllowsChildren</c> flag only affects <c>DefaultTreeModel.isLeaf</c>, which this panel never calls). A
/// <c>DefaultMutableTreeNode.insert</c> of an ancestor as a child of its own descendant (which Java rejected with
/// <c>IllegalArgumentException</c>) is rejected explicitly by <see cref="VTreeTransferHandler.ImportData"/>.</item>
/// <item><c>BasicSplitPaneUI.getDivider().setBorder(empty)</c> → <see cref="RemoveSplitPaneBorder"/> is a documented no-op:
/// a WinForms <see cref="SplitContainer"/>'s splitter is not a component and paints no border.</item>
/// <item>Java re-initialisation (<c>initTree</c> "may be called several times") only emptied the existing toolbars and then
/// added a fresh set of task panes on top of the old ones; the port also removes the previous task panes from the bar
/// container (<see cref="ResetBar"/>), because the Java behaviour would stack duplicate panes on every menu refresh.</item>
/// <item>Java's <c>protected</c> members of the <c>final</c> class (<c>lookAndFeelChanged</c>, <c>keyPressed</c>,
/// <c>mouseClicked</c>) are <c>private</c> in the sealed port: a sealed C# class cannot declare new protected members
/// (CS0628) and a <c>final</c> Java class cannot be subclassed either, so the visibility is unchanged. <c>paint</c> stays
/// the <see cref="OnPaint"/> override.</item>
/// <item><see cref="GetRootCount"/> is a port-only accessor for the main window (Java's <c>AMenu</c> read the model
/// root's children directly); it returns the number of root nodes the tree currently shows.</item>
/// </list>
/// <para><b>Reference:</b> Java <c>VTreePanel</c> is a <c>final</c> class of 1,231 lines; every field, constant,
/// constructor, method and inner class is reproduced, plus the separate <c>VTreeTransferHandler</c> class that has no port
/// of its own yet.</para>
/// </remarks>
public sealed class VTreePanel : CPanel
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = -6798614427038652192L;

    /// <summary>The search-field prefix that opens a document by its document number (Java <c>PREFIX_DOCUMENT_SEARCH</c>).</summary>
    private const string PREFIX_DOCUMENT_SEARCH = "/";

    /// <summary>The action-command / toolbar-name prefix of a recent item (Java <c>PREFIX_RECENT_ITEM</c>).</summary>
    private const string PREFIX_RECENT_ITEM = "RecentItem_";

    /// <summary>The action-command / toolbar-name prefix of a favourite bar item (Java <c>PREFIX_BAR_ITEM</c>).</summary>
    private const string PREFIX_BAR_ITEM = "ItemBar_";

    /// <summary>The cut action command (Java <c>TransferHandler.getCutAction().getValue(Action.NAME)</c>).</summary>
    private const string A_CUT = "cut-to-clipboard";

    /// <summary>The paste action command (Java <c>TransferHandler.getPasteAction().getValue(Action.NAME)</c>).</summary>
    private const string A_PASTE = "paste-from-clipboard";

    /// <summary>The image-list key of the leaf glyph (the renderer's default leaf icon).</summary>
    private const string IMAGE_LEAF = "TreeLeaf";

    /// <summary>The image-list key of the open-summary glyph (the renderer's default open icon).</summary>
    private const string IMAGE_OPEN = "TreeOpen";

    /// <summary>The image-list key of the closed-summary glyph (the renderer's default closed icon).</summary>
    private const string IMAGE_CLOSED = "TreeClosed";

    /// <summary>
    /// The name of the node-selection property event. Java:
    /// <c>treePanel.addPropertyChangeListener(VTreePanel.NODE_SELECTION, this)</c>.
    /// </summary>
    public const string NODE_SELECTION = "NodeSelected";

    /// <summary>The icon file names of the tree node types (the values of <see cref="MTreeNode.IMAGES"/>).</summary>
    private static readonly string[] TreeIconFiles =
    [
        "mWindow.gif", "mReport.gif", "mProcess.gif", "mWorkFlow.gif",
        "mWorkbench.gif", "mSetVariable.gif", "mUserChoice.gif", "mDocAction.gif",
    ];

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(VTreePanel));

    /// <summary>
    /// Whether the look and feel changed since the last paint (Java <c>lookAndFeelChanged</c>). Set through
    /// <see cref="SetLookAndFeelChanged"/> because the ported <see cref="UIManager"/> raises no property-change event.
    /// </summary>
    /// <remarks>Java declared the field <c>protected</c>; a <c>final</c> Java class cannot be subclassed, so the port's
    /// <c>private</c> is the same visibility (and a sealed C# class cannot declare new protected members).</remarks>
    private bool lookAndFeelChanged;

    /// <summary>The drag &amp; drop handler (Java <c>handler = new VTreeTransferHandler()</c>).</summary>
    private readonly VTreeTransferHandler m_handler = new();

    /// <summary>The cell renderer the port copies onto the nodes (Java <c>new VTreeCellRenderer()</c>).</summary>
    private readonly VTreeCellRenderer m_cellRenderer = new();

    /// <summary>The tree's image list, which carries the node glyphs the renderer resolves (port-only: see the remarks).</summary>
    private readonly ImageList m_treeImages = new()
    {
        ImageSize = new Size(16, 16),
        ColorDepth = System.Windows.Forms.ColorDepth.Depth32Bit,
    };

    /// <summary>The tree (Java <c>tree</c>).</summary>
    private TreeView m_tree = new();

    /// <summary>The persistable tree model (Java <c>treeModel</c>).</summary>
    private AdempiereTreeModel? m_treeModel;

    /// <summary>The panel holding the expand box, the search label and the search field (Java <c>southPanel</c>).</summary>
    private readonly CPanel m_southPanel = new();

    /// <summary>The full-width search band above the tree (port-only: Java kept the search field inside <c>southPanel</c>).</summary>
    private readonly CPanel m_searchRow = new();

    /// <summary>The "expand tree" check box (Java <c>treeExpand</c>).</summary>
    private readonly CCheckBox m_treeExpand = new();

    /// <summary>The tree search field (Java <c>treeSearch</c>).</summary>
    private readonly CTextField m_treeSearch = new(10);

    /// <summary>The tree search label (Java <c>treeSearchLabel</c>).</summary>
    private readonly CLabel m_treeSearchLabel = new();

    /// <summary>The tree context menu (Java <c>popMenuTree</c>).</summary>
    private readonly ContextMenuStrip m_popMenuTree = new();

    /// <summary>The favourite-button context menu (Java <c>popMenuBar</c>).</summary>
    private readonly ContextMenuStrip m_popMenuBar = new();

    /// <summary>The toolbar context menu (Java <c>popToolBar</c>).</summary>
    private readonly ContextMenuStrip m_popToolBar = new();

    /// <summary>The "move node" menu item (Java <c>mFrom</c>).</summary>
    private readonly CMenuItem m_from = new();

    /// <summary>The "insert node" menu item (Java <c>mTo</c>).</summary>
    private readonly CMenuItem m_to = new();

    /// <summary>The task-pane container of the shortcut bar (Java <c>bar</c> = <c>JXTaskPaneContainer</c>).</summary>
    private readonly TableLayoutPanel m_bar = new();

    /// <summary>The shortcut-bar toolbars (Java <c>toolbarList</c>).</summary>
    private readonly List<ToolStrip> m_toolbarList = new();

    /// <summary>The toolbars by top-level node id (Java <c>toolbarMap</c>).</summary>
    private Dictionary<int, ToolStrip> m_toolbarMap = new();

    /// <summary>The task-pane titles by toolbar (Java's local <c>titleMap</c>).</summary>
    private readonly Dictionary<ToolStrip, string> m_titleMap = new();

    /// <summary>The "add to bar" menu item (Java <c>barAdd</c>).</summary>
    private readonly CMenuItem m_barAdd = new();

    /// <summary>The "refresh bar" menu item (Java <c>refreshBar</c>).</summary>
    private readonly CMenuItem m_refreshBar = new();

    /// <summary>The "remove from bar" menu item (Java <c>barRemove</c>).</summary>
    private readonly CMenuItem m_barRemove = new();

    /// <summary>The split pane between the bar and the tree (Java <c>centerSplitPane</c>).</summary>
    private readonly SplitContainer m_centerSplitPane = new();

    /// <summary>The scroll pane around the tree (Java <c>treePane</c>).</summary>
    private readonly CScrollPane m_treePane = new();

    /// <summary>The shadow border of the tree pane (Java <c>treePane.setBorder(new ShadowBorder())</c>).</summary>
    private readonly ShadowBorder m_treePaneBorder = new();

    /// <summary>The scroll pane around the bar (Java <c>barScrollPane</c>).</summary>
    private readonly CScrollPane m_barScrollPane = new();

    /// <summary>The mouse adapter (Java <c>mouseListener = new VTreePanel_mouseAdapter(this)</c>).</summary>
    private readonly VTreePanel_mouseAdapter m_mouseListener;

    /// <summary>The key adapter (Java <c>keyListener = new VTreePanel_keyAdapter(this)</c>).</summary>
    private readonly VTreePanel_keyAdapter m_keyListener;

    /// <summary>The tree id (Java <c>treeId</c>).</summary>
    private int m_treeId;

    /// <summary>Whether the tree is editable (nodes can be moved) (Java <c>editable</c>).</summary>
    private readonly bool m_editable;

    /// <summary>Whether the tree has a shortcut bar (Java <c>hasBar</c>).</summary>
    private readonly bool m_hasBar;

    /// <summary>The root dictionary node (Java <c>root</c>).</summary>
    private MTreeNode? m_root;

    /// <summary>The loaded tree model's root, or <see langword="null"/> before <see cref="InitTree"/> (port-only accessor: the Home
    /// dashboard reads the same tree instead of loading a second copy from the database).</summary>
    /// <returns>the root.</returns>
    public MTreeNode? GetRoot() => m_root;

    /// <summary>The window number of the menu window (Java <c>windowNo</c>).</summary>
    private readonly int m_windowNo;

    /// <summary>The search text of the last pass (Java <c>m_search</c>).</summary>
    private string m_search = "";

    /// <summary>The current pre-order enumeration of the search (Java <c>m_nodeEn</c>).</summary>
    private IEnumerator<MTreeNode>? m_nodeEn;

    /// <summary>Whether <see cref="m_nodeEn"/> has a current element (the port of <c>hasMoreElements()</c>).</summary>
    private bool m_nodeEnHasNext;

    /// <summary>The selected model node (Java <c>m_selectedNode</c>).</summary>
    private MTreeNode? m_selectedNode;

    /// <summary>The favourite button whose context menu is open (Java <c>buttonSelected</c>).</summary>
    private CButton? m_buttonSelected;

    /// <summary>The toolbar whose context menu is open (Java <c>toolSelected</c>).</summary>
    private ToolStrip? m_toolSelected;

    /// <summary>The requested splitter location (Java's divider location).</summary>
    private int m_dividerLocation = 80;

    /// <summary>The node cut for a later paste (the port of Java's cut clipboard content).</summary>
    private MTreeNode? m_cutNode;

    /// <summary>
    /// Creates the tree panel (Java <c>VTreePanel(int windowNo, boolean hasBar, boolean editable)</c>).
    /// </summary>
    /// <param name="windowNo">the window number.</param>
    /// <param name="hasBar">whether the panel shows the shortcut bar.</param>
    /// <param name="editable">whether the tree can be edited (nodes moved).</param>
    public VTreePanel(int windowNo, bool hasBar, bool editable)
    {
        m_mouseListener = new VTreePanel_mouseAdapter(this);
        m_keyListener = new VTreePanel_keyAdapter(this);

        log.Config("Bar=" + hasBar + ", Editable=" + editable);
        m_nodeSelectionSupport = new PropertyChangeSupport(this);
        InitNodeSelectionSupport();
        m_hasBar = hasBar;
        m_editable = editable;
        m_windowNo = windowNo;

        //	static init
        InitComponents();
        if (!hasBar)
        {
            //	Java: barScrollPane.setPreferredSize/MaximumSize/MinimumSize(new Dimension(0,0)); the divider moves to 0
            //	and its size to 0, i.e. the bar is collapsed.
            m_centerSplitPane.Panel1Collapsed = true;
            //	Begin - [FR 1953769]
            m_bar.BackColor = AdempierePLAF.GetFormBackground();
            //	End - [FR 1953769]
            m_popMenuTree.Items.Remove(m_barAdd);
        }
        else
        {
            SetDividerLocation(80);
            //	Java: UIManager.addPropertyChangeListener(... "lookAndFeel" -> lookAndFeelChanged = true). The ported
            //	UIManager raises no such event; SetLookAndFeelChanged is the hook (see the class remarks).
        }

        //  base settings
        if (editable)
        {
            m_tree.AllowDrop = true;			//	Java: tree.setDragEnabled(true)
            m_tree.ItemDrag += OnTreeItemDrag;
            m_tree.DragEnter += OnTreeDragEnter;
            m_tree.DragOver += OnTreeDragOver;
            m_tree.DragDrop += OnTreeDragDrop;
            SetMappings(m_tree);
        }
        else
        {
            m_popMenuTree.Items.Remove(m_from);
            m_popMenuTree.Items.Remove(m_to);
        }
    }

    /// <summary>Property-change support for the node selection (Java's <c>PropertyChangeSupport</c>).</summary>
    private readonly PropertyChangeSupport m_nodeSelectionSupport;

    /// <summary>Registers the bridge that republishes the Java property change as the ported <see cref="NodeSelected"/> event.</summary>
    private void InitNodeSelectionSupport()
        => m_nodeSelectionSupport.AddPropertyChangeListener(OnNodeSelectionChanged);

    /// <summary>Bridge from the Java property-change listener registration to the ported .NET event.</summary>
    /// <param name="sender">the firing panel.</param>
    /// <param name="e">the change.</param>
    private void OnNodeSelectionChanged(object? sender, PropertyChangeEvent e) => NodeSelected?.Invoke(this, e);

    /// <summary>Raised when a node is selected by left click or by the keyboard (Java's <c>NODE_SELECTION</c> property change).</summary>
    /// <remarks>
    /// Java: <c>addPropertyChangeListener(VTreePanel.NODE_SELECTION, listener)</c>. The event source is this panel and
    /// <see cref="PropertyChangeEvent.NewValue"/> is the selected <see cref="MTreeNode"/>.
    /// </remarks>
    public event EventHandler<PropertyChangeEvent>? NodeSelected;

    /// <summary>
    /// Sets the look-and-feel-changed flag (port-only hook for the unportable <c>UIManager</c> property listener; see the
    /// class remarks).
    /// </summary>
    /// <param name="changed">the flag.</param>
    public void SetLookAndFeelChanged(bool changed) => lookAndFeelChanged = changed;

    /// <summary>
    /// Initializes the tree without an extra where clause (Java <c>initTree(int AD_Tree_ID)</c>).
    /// </summary>
    /// <param name="AD_Tree_ID">the tree to load.</param>
    /// <returns><see langword="true"/> when loaded.</returns>
    public bool InitTree(int AD_Tree_ID) => InitTree(AD_Tree_ID, null);

    /// <summary>
    /// Tree initialization; may be called several times (Java <c>initTree(int treeId, String whereClause)</c>).
    /// </summary>
    /// <param name="treeId">the tree to load.</param>
    /// <param name="whereClause">an optional where clause that restricts the nodes.</param>
    /// <returns><see langword="true"/> when loaded.</returns>
    public bool InitTree(int treeId, string? whereClause)
    {
        log.Config("AD_Tree_ID=" + treeId);
        //
        m_treeId = treeId;

        //	Yamel Senih [ 9223372036854775807 ]: add where clause.
        if (!global::Compiere.Util.Util.IsEmpty(whereClause))
        {
            whereClause = ParseContext(Env.GetCtx(), m_windowNo, whereClause, ignoreUnparsable: false, onlyWindow: false);
        }

        //  Get Tree
        var vTree = new MTree(Env.GetCtx(), treeId, m_editable, allNodes: false, whereClause, trxName: null);
        //	End Yamel Senih
        m_root = vTree.GetRoot();
        if (m_root is null)
        {
            log.Severe("Tree " + treeId + " has no root node");
            return false;
        }

        //	Translate the name of the menu.
        m_root.SetName(Msg.GetMsg(Env.GetCtx(), vTree.Name).Replace("&", "", StringComparison.Ordinal));

        log.Config("root=" + m_root);
        m_treeModel = new AdempiereTreeModel(m_root, asksAllowsChildren: true);
        m_treeModel.SetMTree(vTree);
        m_treeModel.TreeChanged += OnModelTreeChanged;
        BindTree();

        //  Shortcut Bar
        if (m_hasBar && !m_centerSplitPane.Panel1Collapsed)
        {
            ResetBar();
            //
            ToolStrip? newToolbar = null;

            //	Java (VTreePanel.java:353-376): a dedicated shortcut category holding the user's recent items (AD_RecentItem) is built
            //	before the favourite categories.
            _ = MRecentItem.DeleteExtraItems(Env.GetCtx());
            var recentItemList = MRecentItem.GetFromUserAndRole(Env.GetCtx());
            if (recentItemList is not null && recentItemList.Count != 0)
            {
                ToolStrip? recentToolbar = null;
                foreach (var recentItem in recentItemList)
                {
                    if (recentToolbar is null)
                    {
                        recentToolbar = CreateToolBar();
                        var recentItemTable = MTable.Get(Env.GetCtx(), MRecentItem.Table_ID);
                        m_titleMap[recentToolbar] = recentItemTable?.Get_Translation("Name", Env.GetAD_Language(Env.GetCtx()))
                                                        ?? MRecentItem.Table_Name;
                        m_toolbarMap[recentItem.AD_RecentItem_ID] = recentToolbar;
                        recentToolbar.Name = PREFIX_RECENT_ITEM + recentItem.AD_RecentItem_ID;
                    }

                    AddToBar(recentItem, recentToolbar, false);
                }

                if (recentToolbar is not null)
                {
                    recentToolbar.MouseClick += m_mouseListener.MouseClicked;
                    m_toolbarList.Add(recentToolbar);
                }
            }


            //
            foreach (var ndTop in Children(m_root))
            {
                var labelDrawn = false;
                foreach (var item in ndTop.PreorderEnumeration())
                {
                    if (!item.IsOnBar())
                    {
                        continue;
                    }

                    if (!labelDrawn)
                    {
                        newToolbar = CreateToolBar();
                        m_titleMap[newToolbar] = ndTop.ToString().Trim();
                        labelDrawn = true;
                        m_toolbarMap[ndTop.GetNode_ID()] = newToolbar;
                        newToolbar.Name = PREFIX_BAR_ITEM + ndTop.GetNode_ID();
                    }

                    AddToBar(item, newToolbar!, false);
                }

                if (newToolbar is not null)
                {
                    newToolbar.MouseClick += m_mouseListener.MouseClicked;
                    m_toolbarList.Add(newToolbar);
                }

                newToolbar = null;
            }

            foreach (var toolbarBorder in m_toolbarList)
            {
                //	Java: jt2.setOpaque(false); setFloatable(false); setRollover(true); setBorder(empty).
                toolbarBorder.LayoutStyle = ToolStripLayoutStyle.VerticalStackWithOverflow;
                toolbarBorder.GripStyle = ToolStripGripStyle.Hidden;
                toolbarBorder.Padding = Padding.Empty;
                toolbarBorder.BackColor = AdempierePLAF.GetFormBackground();

                //	Java: JXTaskPane + AdempiereTaskPaneUI + content pane background.
                var barPart = new CollapsiblePanel(m_titleMap.TryGetValue(toolbarBorder, out var title) ? title : string.Empty);
                barPart.GetCollapsiblePane().BackColor = AdempierePLAF.GetFormBackground();
                barPart.Add(toolbarBorder);
                AddBarPart(barPart);
                //	Begin - [FR 1953769]
                m_bar.BackColor = AdempierePLAF.GetFormBackground();
                //	End - [FR 1953769]
            }

            m_bar.PerformLayout();
            m_bar.Invalidate();
        }

        return true;
    }

    /// <summary>
    /// Static component initialization (Java <c>jbInit</c>).
    /// </summary>
    /// <remarks>
    /// The Java receiver fields <c>mainLayout</c> (<c>BorderLayout(0,5)</c>) and <c>southLayout</c> (<c>BorderLayout</c>) and
    /// the <c>DefaultTreeSelectionModel</c> have no WinForms value counterpart and are expressed by docking and by the
    /// single-selection <see cref="TreeView"/> instead (see the class remarks).
    /// </remarks>
    private void InitComponents()
    {
        this.SuspendLayout();

        //  only one node to be selected: the TreeView default (one selected node).
        //  Java tree.setEditable(false) "allows to change the text" — only the label is not editable in Java.
        m_tree.LabelEdit = false;
        m_tree.HideSelection = false;
        m_tree.ShowNodeToolTips = true;
        m_tree.Dock = DockStyle.Fill;
        m_tree.BorderStyle = BorderStyle.None;
        //	The tree's selection change is the single source of NODE_SELECTION (see <see cref="OnTreeAfterSelect"/>). Java has no
        //	selection listener: it published from mouseClicked and keyPressed, but the port also has to publish when a keyboard arrow
        //	or a programmatic SelectNode changes the selection. Firing from both the selection and the mouse listener made one click
        //	publish twice, and AMenu started the item twice (two windows, each with its own Find dialog).
        m_tree.AfterSelect += OnTreeAfterSelect;
        m_tree.MouseClick += m_mouseListener.MouseClicked;
        m_tree.KeyDown += m_keyListener.KeyPressed;
        //	Java: tree.setCellRenderer(new VTreeCellRenderer()) — the renderer is applied per node (ApplyNodeStyles) and
        //	its icon through the tree's image list (ApplyNodeImage); a TreeNode carries no image of its own in this port.
        m_tree.ImageList = m_treeImages;
        AddTreeImage(IMAGE_LEAF, AIcon.GetIcon(AIcon.TreeLeaf));
        AddTreeImage(IMAGE_OPEN, AIcon.GetIcon(AIcon.TreeOpen));
        AddTreeImage(IMAGE_CLOSED, AIcon.GetIcon(AIcon.TreeClosed));
        foreach (var iconFile in TreeIconFiles)
        {
            AddTreeImage(iconFile, GetNodeIcon(iconFile));
        }

        m_treePane.Dock = DockStyle.Fill;
        m_treePane.Controls.Add(m_tree);		//	Java: treePane.getViewport().add(tree, null)
        //	Java: treePane.setBorder(new ShadowBorder()) — a CScrollPane carries no border field of its own, so the port's
        //	border support paints it (see the class remarks).
        BorderSupport.Attach(m_treePane, () => m_treePaneBorder);
        BorderSupport.Apply(m_treePane, m_treePaneBorder);

        var treePart = new CPanel { Dock = DockStyle.Fill };
        treePart.Controls.Add(m_treePane);
        treePart.SetBorder(BorderFactory.CreateEmptyBorder());

        //
        m_treeExpand.Text = Msg.GetMsg(Env.GetCtx(), "ExpandTree");
        m_treeExpand.Name = "Expand";		//	Java: treeExpand.setActionCommand("Expand")
        m_treeExpand.MouseClick += m_mouseListener.MouseClicked;
        m_treeExpand.Click += OnTreeExpandClick;
        //
        m_treeSearchLabel.Text = Msg.GetMsg(Env.GetCtx(), "TreeSearch") + " " + Msg.GetMsg(Env.GetCtx(), "TreeSearchText");
        m_treeSearchLabel.SetLabelFor(m_treeSearch);
        m_treeSearchLabel.ToolTipText = Msg.GetMsg(Env.GetCtx(), "TreeSearchText");

        m_treeSearch.BackColor = AdempierePLAF.GetInfoBackground();
        m_treeSearch.KeyDown += m_keyListener.KeyPressed;
        //	Cue banner instead of a separate label: the label cost ~100 px of the 260 px pane, and the tree search prompt is exactly
        //	what a placeholder is for.
        m_treeSearch.PlaceholderText = Msg.GetMsg(Env.GetCtx(), "TreeSearchText");
        m_treeSearch.AccessibleName = Msg.GetMsg(Env.GetCtx(), "TreeSearch");

        //	Search row: its own full-width band above the tree (requested). The label and the expand check box shared this row before,
        //	which left the field 37 px wide on a 260 px pane: a separate row is the only way the box is usable.
        m_searchRow.Dock = DockStyle.Top;
        m_searchRow.Height = 32;
        m_searchRow.Padding = new Padding(3, 4, 3, 3);
        m_treeSearch.Dock = DockStyle.Fill;
        m_searchRow.Controls.Add(m_treeSearch);
        treePart.Controls.Add(m_searchRow);

        //	Expansion row under the search box (the prompt lives in the search field placeholder now).
        m_southPanel.Dock = DockStyle.Top;
        m_southPanel.AutoSize = false;
        m_southPanel.Height = 30;
        m_southPanel.Padding = new Padding(3, 2, 3, 2);
        m_treeSearchLabel.Visible = false;
        m_treeExpand.AutoSize = true;
        m_treeExpand.Dock = DockStyle.Left;
        m_southPanel.Controls.Add(m_treeExpand);
        treePart.Controls.Add(m_southPanel);

        //
        m_centerSplitPane.Orientation = Orientation.Vertical;
        m_centerSplitPane.Dock = DockStyle.Fill;
        m_centerSplitPane.BorderStyle = BorderStyle.None;
        m_centerSplitPane.Panel1MinSize = 0;
        m_centerSplitPane.Panel2MinSize = 0;
        m_centerSplitPane.FixedPanel = FixedPanel.Panel1;
        m_centerSplitPane.TabStop = false;
        m_centerSplitPane.SizeChanged += (_, _) => ApplyDividerLocation();
        m_bar.Dock = DockStyle.Top;
        m_bar.AutoSize = true;
        m_bar.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        m_bar.ColumnCount = 1;
        m_bar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        m_bar.BackColor = AdempierePLAF.GetFormBackground();
        m_barScrollPane.Dock = DockStyle.Fill;
        m_barScrollPane.Controls.Add(m_bar);	//	Java: barScrollPane.getViewport().add(bar)
        m_centerSplitPane.Panel1.Controls.Add(m_barScrollPane);	//	Java: JSplitPane.LEFT
        m_centerSplitPane.Panel2.Controls.Add(treePart);		//	Java: JSplitPane.RIGHT
        RemoveSplitPaneBorder();

        //	Java: the shortcut (favourites) bar is a JToolBar column left of the tree, present only when the panel was created with
        //	hasBar = true (VTreePanel.java:231 sets divider 80; initTree fills it from AD_TreeBar). The port had collapsed the pane
        //	unconditionally, which made the constructor's divider and initTree's bar build unreachable, so favourites were written
        //	to AD_TreeBar but never displayed. Collapse only when there is no bar.
        m_centerSplitPane.Panel1Collapsed = !m_hasBar;

        Controls.Add(m_centerSplitPane);

        //
        m_from.SetText(Msg.GetMsg(Env.GetCtx(), "ItemMove"));
        m_from.Name = A_CUT;
        m_from.ShortcutKeys = Keys.Control | Keys.X;
        m_from.Click += (_, _) => ActionPerformed(m_from);

        m_to.SetText(Msg.GetMsg(Env.GetCtx(), "ItemInsert"));
        m_to.Name = A_PASTE;
        m_to.ShortcutKeys = Keys.Control | Keys.V;
        m_to.SetMnemonic('V');
        m_to.Click += (_, _) => ActionPerformed(m_to);

        m_barAdd.SetText(Msg.GetMsg(Env.GetCtx(), "BarAdd"));
        m_barAdd.Name = "BarAdd";
        m_barAdd.Image = AIcon.GetIcon(AIcon.New);		//	Java: Env.getImageIcon2(ConfirmPanel.A_NEW + "16")
        m_barAdd.Click += (_, _) => ActionPerformed(m_barAdd);
        m_refreshBar.SetText(Msg.GetMsg(Env.GetCtx(), "BarRefresh"));
        m_refreshBar.Name = "BarRefresh";
        m_refreshBar.Image = AIcon.GetIcon(AIcon.Refresh);	//	Java: ConfirmPanel.A_REFRESH + "16"
        m_refreshBar.Click += (_, _) => ActionPerformed(m_refreshBar);
        m_barRemove.SetText(Msg.GetMsg(Env.GetCtx(), "BarRemove"));
        m_barRemove.Name = "BarRemove";
        m_barRemove.Image = AIcon.GetIcon(AIcon.Delete);	//	Java: ConfirmPanel.A_DELETE + "16"
        m_barRemove.Click += (_, _) => ActionPerformed(m_barRemove);
        //
        m_popMenuTree.Items.Add(m_barAdd);
        m_popMenuTree.Items.Add(m_from);
        if (!m_hasBar)
        {
            m_popMenuTree.Items.Add(new ToolStripSeparator());
        }

        m_popMenuTree.Items.Add(m_to);
        m_popMenuBar.Items.Add(m_barRemove);
        //	For ToolBar
        m_popToolBar.Items.Add(m_refreshBar);

        this.ResumeLayout(false);
    }

    /// <summary>
    /// Removes the split-pane divider border (Java <c>removeSplitPaneBorder</c>).
    /// </summary>
    /// <remarks>
    /// Java cast the <c>SplitPaneUI</c> to <c>BasicSplitPaneUI</c> and set an empty border on its divider. A WinForms
    /// <see cref="SplitContainer"/>'s splitter is not a component and paints no border, so there is nothing to remove; the
    /// method is kept because both the constructor and the paint handler call it.
    /// </remarks>
    private void RemoveSplitPaneBorder()
    {
        //	Nothing to remove (see remarks).
    }

    /// <summary>
    /// Sets the divider location (Java <c>setDividerLocation(int location)</c>).
    /// </summary>
    /// <param name="location">the location (80 by default).</param>
    public void SetDividerLocation(int location)
    {
        m_dividerLocation = location;
        ApplyDividerLocation();
    }

    /// <summary>
    /// Returns the divider location (Java <c>getDividerLocation</c>).
    /// </summary>
    /// <returns>the divider location.</returns>
    public int GetDividerLocation()
        => m_centerSplitPane.Panel1Collapsed
            ? 0
            : m_centerSplitPane.Width > 0
                ? m_centerSplitPane.SplitterDistance
                : m_dividerLocation;

    /// <summary>
    /// Applies the requested divider location within the split container's valid range (port-only; a WinForms
    /// <see cref="SplitContainer"/> throws when <see cref="SplitContainer.SplitterDistance"/> is out of range).
    /// </summary>
    private void ApplyDividerLocation()
    {
        if (m_centerSplitPane.Panel1Collapsed)
        {
            return;
        }

        var width = m_centerSplitPane.Width;
        if (width <= 0)
        {
            return;
        }

        var lower = m_centerSplitPane.Panel1MinSize;
        var upper = width - m_centerSplitPane.SplitterWidth - m_centerSplitPane.Panel2MinSize;
        if (upper < lower)
        {
            return;
        }

        //	The shortcut bar is a narrow column in Java (its own preferred width); the tree must keep the rest. A stored divider from
        //	the previous layout can equal the whole width, which left the tree at 0 px — cap the bar at 40% so the tree is always
        //	visible.
        var maxForBar = Math.Max(lower, (int)(width * 0.4));
        var location = Math.Clamp(Math.Min(m_dividerLocation, maxForBar), lower, upper);
        if (m_centerSplitPane.SplitterDistance != location)
        {
            m_centerSplitPane.SplitterDistance = location;
        }
    }

    /// <summary>
    /// Enter key handling: the document search, the tree selection and the incremental tree search (Java
    /// <c>keyPressed(KeyEvent e)</c>).
    /// </summary>
    /// <param name="sender">the event source (the tree or the search field).</param>
    /// <param name="e">the event.</param>
    /// <remarks>Java declared the method <c>protected</c> on a <c>final</c> class; the port keeps that as
    /// <c>private</c> because a sealed class cannot declare new protected members and no subclass can exist.</remarks>
    private void KeyPressed(object? sender, KeyEventArgs e)
    {
        //CHANGED - document search
        if (ReferenceEquals(sender, m_treeSearch) && m_treeSearch.Text.Length > 0
            && m_treeSearch.Text.StartsWith(PREFIX_DOCUMENT_SEARCH, StringComparison.Ordinal))
        {
            SetBusy(true);
            var search = new DocumentSearch();
            if (search.OpenDocumentsByDocumentNo(m_treeSearch.Text[1..]))
            {
                m_treeSearch.Text = string.Empty;
            }

            SetBusy(false);
            return;
        }

        //  *** treeSearch ***
        //	Java's keyPressed also published the tree selection for any key on the tree (JTree sees the key after its own handling);
        //	the port takes tree selection from AfterSelect instead, and Enter is handled in OnTreeKeyDown (the tree's own key handler
        //	runs before the selection moves, so publishing there would report the previous node).
        if (ReferenceEquals(sender, m_treeSearch))
        {
            if (e.Modifiers != Keys.None)
            {
                //	Java: e.getSource() == treeSearch && e.getModifiers() != 0 — Ctrl+key on the search field opens the selected tree node.
                if (m_tree.SelectedNode?.Tag is MTreeNode tn)
                {
                    SetSelectedNode(tn);
                }
                else
                {
                    Beep();
                }

                return;
            }

            var search = m_treeSearch.Text;
            var found = false;

            //  at the end - try from top
            if (m_nodeEn is not null && !m_nodeEnHasNext)
            {
                m_search = "";
            }

            //  this is the first time
            if (!string.Equals(search, m_search, StringComparison.Ordinal))
            {
                //  get enumeration of all nodes
                m_nodeEn = m_root?.PreorderEnumeration().GetEnumerator();
                m_nodeEnHasNext = m_nodeEn?.MoveNext() ?? false;
                m_search = search;
            }

            //  search the nodes
            var upperSearch = search.ToUpperInvariant();
            while (!found && m_nodeEn is not null && m_nodeEnHasNext)
            {
                var nd = m_nodeEn.Current;
                m_nodeEnHasNext = m_nodeEn.MoveNext();
                //	compare in upper case
                if (nd.ToString().ToUpperInvariant().IndexOf(upperSearch, StringComparison.Ordinal) != -1)
                {
                    found = true;
                    SelectNode(nd, show: true);	//	Java: setSelectionPath + makeVisible + scrollPathToVisible
                }
            }

            if (!found)
            {
                Beep();
            }
        }
    }

    /// <summary>
    /// Mouse clicked: node selection, the tree/bar context menus (Java <c>mouseClicked(MouseEvent e)</c>).
    /// </summary>
    /// <param name="sender">the event source.</param>
    /// <param name="e">the event.</param>
    /// <remarks>Java declared the method <c>protected</c> on a <c>final</c> class; the port keeps that as
    /// <c>private</c> (see <see cref="KeyPressed"/>'s remark).</remarks>
    private void MouseClicked(object? sender, MouseEventArgs e)
    {
        //  *** JTree ***
        if (ReferenceEquals(sender, m_tree))
        {
            //  Left click: the selection change publishes through AfterSelect (see OnTreeAfterSelect) — publishing here as well
            //  made one click fire twice.
            //  Right Click for PopUp
            if ((m_editable || m_hasBar) && e.Button == MouseButtons.Right)
            {
                var node = m_tree.GetNodeAt(e.X, e.Y);
                if (node is not null)
                {
                    m_tree.SelectedNode = node;
                }

                if (m_tree.SelectedNode is { Tag: MTreeNode nd } selectedNode)		//  need select first
                {
                    //  only add leaves to bar (Java: nd.isLeaf() = DefaultMutableTreeNode's getChildCount() == 0)
                    m_barAdd.Enabled = nd.GetChildCount() == 0;
                    var bounds = selectedNode.Bounds;		//	Java: tree.getPathBounds(...)
                    m_popMenuTree.Show(m_tree, new Point(bounds.Right, bounds.Top));
                }
            }
        }   //  JTree

        //  *** JButton ***
        else if (sender is CButton button)
        {
            if (e.Button == MouseButtons.Right)
            {
                m_buttonSelected = button;
                m_popMenuBar.Show(button, new Point(e.X, e.Y));
            }
        }   //  JButton
        else if (sender is ToolStrip toolStrip)
        {
            if (e.Button == MouseButtons.Right)
            {
                m_toolSelected = toolStrip;
                m_popToolBar.Show(toolStrip, new Point(e.X, e.Y));
            }
        }
    }

    /// <summary>
    /// Returns the currently selected node (Java <c>getSelectedNode</c>).
    /// </summary>
    /// <returns>the selected node, or <see langword="null"/>.</returns>
    public MTreeNode? GetSelectedNode() => m_selectedNode;

    /// <summary>
    /// Returns the search field (Java <c>getSearchField</c>).
    /// </summary>
    /// <returns>the search field.</returns>
    public Control GetSearchField() => m_treeSearch;

    /// <summary>
    /// Selects a node by id and scrolls to it (Java <c>setSelectedNode(int nodeID)</c>).
    /// </summary>
    /// <param name="nodeID">the node id; -1 (a new node) is ignored.</param>
    /// <returns><see langword="true"/> when selected.</returns>
    public bool SetSelectedNode(int nodeID)
    {
        log.Config("ID=" + nodeID);
        if (nodeID != -1)				//	new is -1
        {
            return SelectId(nodeID, show: true);     //  show selection
        }

        return false;
    }

    /// <summary>
    /// Selects an id in the tree (Java <c>selectId(int nodeID, boolean show)</c>).
    /// </summary>
    /// <param name="nodeID">the node id.</param>
    /// <param name="show">whether to expand and scroll to the node.</param>
    /// <returns><see langword="true"/> when selected.</returns>
    private bool SelectId(int nodeID, bool show)
    {
        if (m_root is null)
        {
            return false;
        }

        log.Config("NodeID=" + nodeID + ", Show=" + show + ", root=" + m_root);
        //  try to find the node
        var node = m_root.FindNode(nodeID);
        if (node is not null)
        {
            log.Config("Node=" + node + ", Path=" + node.Name);
            SelectNode(node, show);
            return true;
        }

        log.Info("Node not found; ID=" + nodeID);
        return false;
    }

    /// <summary>
    /// Selects a model node in the view, optionally expanding and scrolling to it (the port of Java's
    /// <c>tree.setSelectionPath(new TreePath(node.getPath()))</c> + <c>makeVisible</c>/<c>scrollPathToVisible</c>).
    /// </summary>
    /// <param name="node">the model node.</param>
    /// <param name="show">whether to expand and scroll to the node.</param>
    private void SelectNode(MTreeNode? node, bool show)
    {
        if (node is null || m_treeModel is null)
        {
            return;
        }

        if (m_treeModel.FindViewNode(node) is not { } viewNode)
        {
            return;
        }

        ApplyNodeStyles(viewNode);
        if (viewNode.TreeView is null)
        {
            return;	//	the model has not been bound to the tree yet
        }

        m_tree.SelectedNode = viewNode;
        if (show && viewNode.TreeView is not null)
        {
            viewNode.EnsureVisible();		//	Java: makeVisible + scrollPathToVisible
        }
    }

    /// <summary>Raises the selection event for the node the tree selected (Java JTree selection listener).</summary>
    /// <param name="sender">the tree.</param>
    /// <param name="e">the event.</param>
    private void OnTreeAfterSelect(object? sender, TreeViewEventArgs e)
    {
        if (e.Node?.Tag is MTreeNode nd)
        {
            SetSelectedNode(nd);
        }
    }

    /// <summary>
    /// Sets the selected node and notifies the listeners (Java <c>setSelectedNode(MTreeNode nd)</c>).
    /// </summary>
    /// <param name="nd">the node.</param>
    private void SetSelectedNode(MTreeNode nd)
    {
        log.Config("Node = " + nd);
        m_selectedNode = nd;
        //	Java: firePropertyChange(NODE_SELECTION, null, nd). PropertyChangeSupport applies Java's rule that an unchanged
        //	value fires nothing — that is what keeps one click (selection listener + mouse listener) from launching two windows.
        m_nodeSelectionSupport.FirePropertyChange(NODE_SELECTION, null, nd);
    }

    /// <summary>
    /// Node changed, without a parent id (Java <c>nodeChanged(boolean save, int keyID, String name, String description,
    /// boolean isSummary, String imageIndicator)</c>).
    /// </summary>
    /// <param name="save">whether the node was saved (changed/added); <see langword="false"/> when it was deleted.</param>
    /// <param name="keyID">the id of the changed row.</param>
    /// <param name="name">the name.</param>
    /// <param name="description">the description.</param>
    /// <param name="isSummary">whether the node is a summary.</param>
    /// <param name="imageIndicator">the image indicator.</param>
    public void NodeChanged(bool save, int keyID, string? name, string? description, bool isSummary,
        string? imageIndicator)
        => NodeChanged(save, keyID, name, description, isSummary, imageIndicator, 0);

    /// <summary>
    /// Node changed - synchronizes the tree with the node editor (Java <c>nodeChanged(boolean save, int keyID, String name,
    /// String description, boolean isSummary, String imageIndicator, int parentID)</c>).
    /// </summary>
    /// <param name="save">whether the node was saved (changed/added); <see langword="false"/> when it was deleted.</param>
    /// <param name="keyID">the id of the changed row.</param>
    /// <param name="name">the name.</param>
    /// <param name="description">the description.</param>
    /// <param name="isSummary">whether the node is a summary.</param>
    /// <param name="imageIndicator">the image indicator.</param>
    /// <param name="parentID">the parent node id (FR [ 729 ]).</param>
    public void NodeChanged(bool save, int keyID, string? name, string? description, bool isSummary,
        string? imageIndicator, int parentID)
    {
        log.Config("Save=" + save + ", KeyID=" + keyID + ", Name=" + name + ", Description=" + description
            + ", IsSummary=" + isSummary + ", ImageInd=" + imageIndicator + ", root=" + m_root);

        //	if ID==0=root - don't update it
        if (keyID == 0)
        {
            return;
        }

        if (m_root is null || m_treeModel is null)
        {
            return;
        }

        //  try to find the node
        var node = m_root.FindNode(keyID);
        //FR [ 729 ]
        var parentNode = m_root.FindNode(parentID);

        //  Node not found and saved -> new
        if (node is null && save)
        {
            //	Java dereferences parentNode (a missing parent is a NullPointerException); the port falls back to the
            //	root so that a node whose parent is not visible is still added.
            parentNode ??= m_root;
            node = new MTreeNode(keyID, 0, name, description, parentNode.GetNode_ID(), isSummary, imageIndicator,
                false, null);
            //	Java: parentNode.add(node) + tree.updateUI(); the model insert keeps the payload and the view in step.
            m_treeModel.InsertNodeInto(node, parentNode, parentNode.GetChildCount());
            if (m_treeModel.FindViewNode(node) is { } inserted)
            {
                ApplyNodeStyles(inserted);
            }
        }

        //  Node found and saved -> change
        else if (node is not null && save)
        {
            node.SetName(name);
            node.SetAllowsChildren(isSummary);
            m_treeModel.NodeChanged(node);
            if (m_treeModel.FindViewNode(node) is { } changed)
            {
                ApplyNodeStyles(changed);
            }
        }

        //  Node found and not saved -> delete
        else if (node is not null && !save)
        {
            var parent = GetParentNode(m_treeModel, node);
            if (parent is not null)
            {
                m_treeModel.RemoveNodeFromParent(node);
            }
            else
            {
                log.Warning("Node has no parent: " + node);
            }

            node = parent;  //  select Parent
        }

        //  Error
        else
        {
            log.Log(LogLevel.Severe, "Save=" + save + ", KeyID=" + keyID + ", Node=" + node);
            node = null;
        }

        //  Nothing to display
        if (node is null)
        {
            return;
        }

        //  (Re) Display Node
        SelectNode(node, show: true);
    }

    /// <summary>
    /// The action listener of the bar buttons and of the expand check box (Java <c>actionPerformed(ActionEvent e)</c> for a
    /// <c>JButton</c>/<c>JCheckBox</c> source).
    /// </summary>
    /// <param name="actionCommand">the Java action command of the source.</param>
    /// <param name="source">the control that raised the action.</param>
    public void ActionPerformed(string? actionCommand, Control? source)
    {
        //  bar button pressed
        if (source is CButton)
        {
            var command = actionCommand ?? string.Empty;
            //	Verify if is a Recent Item or a Item for bar
            if (command.StartsWith(PREFIX_BAR_ITEM, StringComparison.Ordinal))
            {
                //  Find Node - don't show
                _ = SelectId(ParseId(command, PREFIX_BAR_ITEM), show: false);
                //  Select it
                if (m_tree.SelectedNode?.Tag is MTreeNode tn)
                {
                    SetSelectedNode(tn);
                }
            }
            else if (command.StartsWith(PREFIX_RECENT_ITEM, StringComparison.Ordinal))
            {
                var recentItem = MRecentItem.Get(Env.GetCtx(), ParseId(command, PREFIX_RECENT_ITEM));
                //	Launch
                if (recentItem.IsOptionMenu())
                {
                    var menu = MMenu.GetFromId(Env.GetCtx(), recentItem.AD_Menu_ID);
                    if (menu is not null)
                    {
                        //	Java: new AMenuStartItem(menu.getAD_Menu_ID(), true,
                        //	menu.get_Translation(MMenu.COLUMNNAME_Name), AEnv.getAMenu(frame)).start() — the ported
                        //	dispatcher takes only the menu id and runs synchronously.
                        new AMenuStartItem(menu.AD_Menu_ID).Run();
                    }
                }
                else
                {
                    SetBusy(true);
                    var tableName = MTable.GetTableName(Env.GetCtx(), recentItem.AD_Table_ID) ?? string.Empty;
                    //	Java: recentItem.getRecord_ID() — the ported MRecentItem's GetRecordID is private and the
                    //	generated Record_ID column is a string, so the numeric value is read through PO.
                    var recordId = recentItem.Get_ValueAsInt(recentItem.GetColumnIndex("Record_ID"));
                    var query = MQuery.GetEqualQuery(tableName + "_ID", recordId);
                    AEnv.Zoom(source, recentItem.AD_Window_ID, query);	//	Java: AEnv.zoom(source, windowId, query)
                    SetBusy(false);
                }
            }
        }

        //  expand check box (Java: e.getSource() instanceof JCheckBox)
        else if (source is CCheckBox && actionCommand == "Expand")
        {
            ExpandTree();
        }
    }

    /// <summary>
    /// The action listener of the popup menu items (Java <c>actionPerformed(ActionEvent e)</c> for a <c>JMenuItem</c>
    /// source).
    /// </summary>
    /// <param name="source">the menu item; its <see cref="ToolStripItem.Name"/> carries the Java action command.</param>
    public void ActionPerformed(ToolStripItem? source)
    {
        var action = source?.Name;
        switch (action)
        {
            case A_CUT:
                //	Java: tree.getActionMap().get(action).actionPerformed(...) → the TransferHandler cut action.
                Cut();
                break;
            case A_PASTE:
                //	Java: ... → the TransferHandler paste action (importData's paste branch).
                Paste();
                break;
            case "BarAdd":
                BarAdd();
                break;
            case "BarRemove":
                BarRemove();
                break;
            case "BarRefresh":
                BarRefresh(m_toolSelected);
                //
                m_bar.PerformLayout();
                m_bar.Invalidate();
                break;
        }
    }

    /// <summary>
    /// Adds the selected tree node to the shortcut bar (Java <c>barAdd</c>).
    /// </summary>
    private void BarAdd()
    {
        if (m_tree.SelectedNode?.Tag is not MTreeNode nd)
        {
            return;
        }

        if (BarDBupdate(true, nd.GetNode_ID()))
        {
            AddToBar(nd, GetParentToolBar(nd), false);
        }
        else if (DBException.IsUniqueContraintError(CLogger.RetrieveException()!))
        {
            ADialog.Error(0, this, "BookmarkExist");
        }
    }

    /// <summary>
    /// Returns the top-level toolbar of a node, creating and adding it when the category has no bar yet (Java
    /// <c>getParentToolBar</c>).
    /// </summary>
    /// <param name="nd">the node.</param>
    /// <returns>the top-level toolbar, or <see langword="null"/> when the category is not in the tree.</returns>
    private ToolStrip? GetParentToolBar(MTreeNode nd)
    {
        var topParentId = GetTopParentId(nd);
        m_toolbarMap.TryGetValue(topParentId, out var parent);
        if (parent is null)
        {
            if (m_root is null)
            {
                return null;
            }

            foreach (var ndTop in Children(m_root))
            {
                if (ndTop.GetNode_ID() != topParentId)
                {
                    continue;
                }

                log.Fine("add new category: " + ndTop);
                parent = CreateToolBar();
                parent.Name = PREFIX_BAR_ITEM + ndTop.GetNode_ID();
                parent.MouseClick += m_mouseListener.MouseClicked;
                m_toolbarMap[ndTop.GetNode_ID()] = parent;
                m_toolbarList.Add(parent);
                parent.BackColor = AdempierePLAF.GetFormBackground();

                //	Java: JXTaskPane + AdempiereTaskPaneUI + content pane background.
                var barPart = new CollapsiblePanel(ndTop.ToString().Trim());
                barPart.GetCollapsiblePane().BackColor = AdempierePLAF.GetFormBackground();
                barPart.Add(parent);
                AddBarPart(barPart);
                return parent;
            }
        }
        else
        {
            log.Fine("parent found: " + parent);
        }

        return parent;
    }

    /// <summary>
    /// Returns the id of the top-level parent of a node (Java <c>getTopParentId</c>).
    /// </summary>
    /// <param name="nd">the node.</param>
    /// <returns>the top-level node id.</returns>
    private int GetTopParentId(MTreeNode nd)
    {
        var parent = GetParentNode(m_treeModel, nd);
        if (parent is not null && parent.GetNode_ID() != 0)
        {
            return GetTopParentId(parent);
        }

        return nd.GetNode_ID();
    }

    /// <summary>
    /// Updates all information (Java <c>updateInfo</c>).
    /// </summary>
    public void UpdateInfo()
    {
        //	For tool bar
        BarRefresh();
    }

    /// <summary>
    /// Refreshes all toolbars (Java <c>barRefresh()</c>).
    /// </summary>
    private void BarRefresh()
    {
        foreach (var toolbar in m_toolbarList)
        {
            BarRefresh(toolbar);
        }

        //
        m_bar.PerformLayout();
        m_bar.Invalidate();
    }

    /// <summary>
    /// Refreshes one toolbar (Java <c>barRefresh(JToolBar toolBar)</c>).
    /// </summary>
    /// <param name="toolBar">the toolbar; <see langword="null"/> is ignored.</param>
    private void BarRefresh(ToolStrip? toolBar)
    {
        //	Validate null
        if (toolBar is null)
        {
            return;
        }

        //
        toolBar.Items.Clear();
        //	Verify Type
        var toolBarName = toolBar.Name ?? string.Empty;
        if (toolBarName.StartsWith(PREFIX_RECENT_ITEM, StringComparison.Ordinal))
        {
            //	Delete unnecessary items
            _ = MRecentItem.DeleteExtraItems(Env.GetCtx());
            //
            var recentItems = MRecentItem.GetFromUserAndRole(Env.GetCtx());
            if (recentItems is not null)
            {
                foreach (var recentItem in recentItems)
                {
                    AddToBar(recentItem, toolBar, false);
                }
            }
        }
        else if (toolBarName.StartsWith(PREFIX_BAR_ITEM, StringComparison.Ordinal))
        {
            try
            {
                var nodeIds = DB.GetIDsEx(null, "SELECT Node_ID "
                    + "FROM AD_TreeBar "
                    + "WHERE AD_Client_ID = ? "
                    + "AND AD_User_ID = ? "
                    + "AND AD_Tree_ID = ?",
                    Env.GetAD_Client_ID(Env.GetCtx()),
                    Env.GetAD_User_ID(Env.GetCtx()),
                    m_treeId);
                //	Iterate
                var parentBarId = ParseId(toolBarName, PREFIX_BAR_ITEM);
                foreach (var nodeId in nodeIds)
                {
                    var node = m_root?.FindNode(nodeId);
                    //	Java computes the parent id before the null check and lets the NullPointerException fall into the
                    //	empty catch below; the port skips a node that is not in the tree.
                    if (node is null)
                    {
                        continue;
                    }

                    var parentId = GetTopParentId(node);
                    if (parentId == parentBarId)
                    {
                        AddToBar(node, toolBar, false);
                    }
                }
            }
            catch (Exception)
            {
                //	Java swallows the exception here as well.
            }
        }
    }

    /// <summary>
    /// Adds a tree node to a toolbar (Java <c>addToBar(MTreeNode nd, JToolBar currentToolBar, boolean isLabel)</c>).
    /// </summary>
    /// <param name="nd">the node.</param>
    /// <param name="currentToolBar">the toolbar.</param>
    /// <param name="isLabel">whether to add the label instead of the button.</param>
    private void AddToBar(MTreeNode nd, ToolStrip? currentToolBar, bool isLabel)
    {
        if (currentToolBar is null)
        {
            return;
        }

        //	Only first word of Label
        var label = nd.ToString().Trim();
        if (!isLabel)
        {
            var button = new CButton(label)
            {
                AutoSize = true,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = Padding.Empty,
                Margin = Padding.Empty,
                TabStop = false,
                FlatStyle = FlatStyle.Flat,
                Image = GetNodeIcon(nd.GetIcon()),
            };
            button.FlatAppearance.BorderSize = 0;	//	Java: setOpaque(false) + empty border
            button.ToolTipText = nd.GetDescription();
            button.ActionCommand = PREFIX_BAR_ITEM + nd.GetNode_ID();
            button.Click += OnBarButtonClick;
            button.MouseClick += m_mouseListener.MouseClicked;
            currentToolBar.Items.Add(CreateButtonHost(button));
        }
        else
        {
            currentToolBar.Items.Add(CreateLabelItem(label));
        }
    }

    /// <summary>
    /// Adds a recent item to a toolbar (Java <c>addToBar(MRecentItem recentItem, JToolBar currentToolBar, boolean
    /// isLabel)</c>).
    /// </summary>
    /// <param name="recentItem">the recent item.</param>
    /// <param name="currentToolBar">the toolbar.</param>
    /// <param name="isLabel">whether to add the label instead of the button.</param>
    private void AddToBar(MRecentItem recentItem, ToolStrip? currentToolBar, bool isLabel)
    {
        if (currentToolBar is null)
        {
            return;
        }

        //	Only first word of Label
        var label = recentItem.GetLabel();

        // Item in the meantime not existent ?
        if (label is null)
        {
            //	Java: recentItem.deleteEx(true)
            _ = recentItem.Delete(true);
            return; // record could have been deleted
        }

        if (!isLabel)
        {
            //	Validate only menu option
            if (recentItem.AD_Menu_ID == 0)
            {
                return;
            }

            var menu = MMenu.GetFromId(Env.GetCtx(), recentItem.AD_Menu_ID);
            var button = new CButton(label)
            {
                AutoSize = true,
                Padding = Padding.Empty,
                Margin = Padding.Empty,
                TabStop = false,
                FlatStyle = FlatStyle.Flat,
                //	Java: MTreeNode.getIcon(MTreeNode.getImageIndex(menu.getAction()))
                Image = GetNodeIcon(MTreeNode.GetIcon(MTreeNode.GetImageIndex(menu?.Action))),
                //	Java (VTreePanel.java:addToBar): setHorizontalAlignment(LEFT) with the default icon-left text position — the icon is
                //	drawn first, then the label, the pair left-aligned. WinForms needs the relation spelled out: with TextAlign left and
                //	the default relation the text is painted over the icon.
                TextImageRelation = TextImageRelation.ImageBeforeText,
                ImageAlign = ContentAlignment.MiddleLeft,
                TextAlign = ContentAlignment.MiddleLeft,
            };
            button.FlatAppearance.BorderSize = 0;
            button.ToolTipText = label;
            button.ActionCommand = PREFIX_RECENT_ITEM + recentItem.AD_RecentItem_ID;
            button.Click += OnBarButtonClick;
            button.MouseClick += m_mouseListener.MouseClicked;
            currentToolBar.Items.Add(CreateButtonHost(button));
        }
        else
        {
            currentToolBar.Items.Add(CreateLabelItem(label));
        }
    }

    /// <summary>
    /// Removes the selected button from the bar (Java <c>barRemove</c>).
    /// </summary>
    private void BarRemove()
    {
        //the button in on a JToolBar which is on a CPanel
        if (m_buttonSelected is not null)
        {
            foreach (var toolbar in m_toolbarList)
            {
                RemoveButton(toolbar, m_buttonSelected);
            }
        }

        m_bar.PerformLayout();
        m_bar.Invalidate();

        //	For Recent Item or Item Bar
        var command = m_buttonSelected?.ActionCommand ?? string.Empty;
        if (command.StartsWith(PREFIX_BAR_ITEM, StringComparison.Ordinal))
        {
            _ = BarDBupdate(false, ParseId(command, PREFIX_BAR_ITEM));
        }
        else if (command.StartsWith(PREFIX_RECENT_ITEM, StringComparison.Ordinal))
        {
            var item = MRecentItem.Get(Env.GetCtx(), ParseId(command, PREFIX_RECENT_ITEM));
            //	Delete item
            _ = item.Delete(true);
        }
    }

    /// <summary>
    /// Makes a bar add/remove persistent (Java <c>barDBupdate(boolean add, int Node_ID)</c>).
    /// </summary>
    /// <param name="add"><see langword="true"/> to add, <see langword="false"/> to remove.</param>
    /// <param name="Node_ID">the node id.</param>
    /// <returns><see langword="true"/> when exactly one row was updated.</returns>
    private bool BarDBupdate(bool add, int Node_ID)
    {
        var ctx = Env.GetCtx();
        var AD_Client_ID = Env.GetAD_Client_ID(ctx);
        var AD_Org_ID = Env.GetContextAsInt(ctx, "#AD_Org_ID");
        var AD_User_ID = Env.GetContextAsInt(ctx, "#AD_User_ID");
        var sql = new StringBuilder();
        if (add)
        {
            sql.Append("INSERT INTO AD_TreeBar "
                + "(AD_Tree_ID,AD_User_ID,Node_ID, "
                + "AD_Client_ID,AD_Org_ID, "
                + "IsActive,Created,CreatedBy,Updated,UpdatedBy)VALUES (")
                .Append(m_treeId).Append(",").Append(AD_User_ID).Append(",").Append(Node_ID).Append(",")
                .Append(AD_Client_ID).Append(",").Append(AD_Org_ID).Append(",")
                .Append("'Y',SysDate,").Append(AD_User_ID).Append(",SysDate,").Append(AD_User_ID).Append(")");
            //	if already exist, will result in ORA-00001: unique constraint (ADEMPIERE.AD_TREEBAR_KEY)
        }
        else
        {
            sql.Append("DELETE AD_TreeBar WHERE AD_Tree_ID=").Append(m_treeId)
                .Append(" AND AD_User_ID=").Append(AD_User_ID)
                .Append(" AND Node_ID=").Append(Node_ID);
        }

        //	Java: DB.executeUpdate(sql, false, null) — the ported overload has no ignoreError flag (see remarks).
        var no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: null);
        return no == 1;
    }

    /// <summary>
    /// Clicked on Expand All (Java <c>expandTree</c>).
    /// </summary>
    private void ExpandTree()
    {
        if (m_treeExpand.Checked)
        {
            m_tree.ExpandAll();		//	Java: for every row tree.expandRow(row)
        }
        else
        {
            //	patch: 1654055 +jgubo Changed direction of collapsing the tree nodes.
            //	Java collapses the rows from the last one down to row 1, i.e. every node except the root row.
            m_tree.CollapseAll();
            if (m_tree.Nodes.Count > 0)
            {
                m_tree.Nodes[0].Expand();
            }
        }
    }

    /// <summary>
    /// Paints the panel; a changed look and feel re-runs the split-pane border removal (Java <c>paint(Graphics g)</c>).
    /// </summary>
    /// <param name="e">the paint event.</param>
    protected override void OnPaint(PaintEventArgs e)
    {
        if (lookAndFeelChanged)
        {
            lookAndFeelChanged = false;
            if (m_hasBar)
            {
                RemoveSplitPaneBorder();
            }
        }

        base.OnPaint(e);
    }

    /// <summary>
    /// Installs the cut/paste commands of the tree's Java action map (Java <c>setMappings(JTree tree)</c>).
    /// </summary>
    /// <param name="tree">the tree.</param>
    /// <remarks>
    /// A WinForms control has no <c>ActionMap</c>: Java's two entries existed so that the popup items (which carry the
    /// action names as their action command) could invoke them and so that the key strokes reached them. The panel handles
    /// both the popup commands (<see cref="ActionPerformed(ToolStripItem?)"/>) and the two key strokes here.
    /// </remarks>
    private void SetMappings(TreeView tree)
    {
        tree.KeyDown += OnTreeKeyDown;
    }

    /// <summary>
    /// Handles the tree's Ctrl+X/Ctrl+V (the Java cut/paste action-map shortcuts).
    /// </summary>
    /// <param name="sender">the tree.</param>
    /// <param name="e">the key event.</param>
    private void OnTreeKeyDown(object? sender, KeyEventArgs e)
    {
        _ = sender;
        if (e.KeyCode == Keys.Enter && !e.Control)
        {
            //	Java: keyPressed on the tree published the selected node (Enter opened the selected menu item). The tree's own key
            //	processing runs after this event, so the selection is already the current one here.
            if (m_tree.SelectedNode?.Tag is MTreeNode tn)
            {
                SetSelectedNode(tn);
                e.Handled = true;
                e.SuppressKeyPress = true;
            }

            return;
        }

        if (!e.Control)
        {
            return;
        }

        if (e.KeyCode == Keys.X)
        {
            Cut();
            e.Handled = true;
            e.SuppressKeyPress = true;
        }
        else if (e.KeyCode == Keys.V)
        {
            Paste();
            e.Handled = true;
            e.SuppressKeyPress = true;
        }
    }

    /// <summary>
    /// Takes the selected node for a later paste (the port of Java's TransferHandler cut action, which put the node on the
    /// clipboard; a WinForms clipboard cannot carry the node reference, so it is kept in <see cref="m_cutNode"/>).
    /// </summary>
    private void Cut() => m_cutNode = m_tree.SelectedNode?.Tag as MTreeNode;

    /// <summary>
    /// Inserts the cut node after the selected leaf, or as the first child of the selected summary node (the paste branch
    /// of Java's <c>VTreeTransferHandler.importData</c>).
    /// </summary>
    private void Paste()
    {
        if (m_treeModel is null || m_cutNode is null)
        {
            return;
        }

        _ = m_handler.ImportData(m_treeModel, m_tree, new TransferableTreeNode(m_cutNode), null, isDrop: false);
    }

    /// <summary>
    /// Indicates busy (Java <c>setBusy(boolean busy)</c>).
    /// </summary>
    /// <param name="busy">the busy state.</param>
    private void SetBusy(bool busy)
    {
        var frame = FindForm();		//	Java: Env.getFrame(this)
        log.Info("frame: " + frame);
        if (frame is null)  //  during init
        {
            return;
        }

        var cursor = busy ? Cursors.WaitCursor : Cursors.Default;
        Cursor = cursor;
        frame.Cursor = cursor;
        m_treeSearch.Cursor = cursor;
    }

    /// <summary>
    /// Returns the tree id (Java <c>getTreeId</c>).
    /// </summary>
    /// <returns>the tree id.</returns>
    public int GetTreeId() => m_treeId;

    /// <summary>
    /// Returns the number of root nodes the tree currently shows (port-only accessor for the rebuilt main window).
    /// </summary>
    /// <returns>the number of root nodes, or 0 before the tree is initialized.</returns>
    /// <remarks>
    /// The ported tree keeps the dictionary root as its single top-level node (Java's <c>JTree</c> also shows the root,
    /// <c>setRootVisible</c> is never called), so the count reported here is the number of the root's children — the
    /// "menu roots" the main window reports.
    /// </remarks>
    public int GetRootCount()
        => m_tree.Nodes.Count == 1 && m_tree.Nodes[0].Nodes.Count > 0
            ? m_tree.Nodes[0].Nodes.Count
            : m_tree.Nodes.Count;

    /// <summary>
    /// The parent payload node of a model node, read from the model's view tree (port-only replacement for the
    /// <c>DefaultMutableTreeNode.getParent</c> the ported <see cref="MTreeNode"/> does not declare).
    /// </summary>
    /// <param name="model">the model.</param>
    /// <param name="node">the node.</param>
    /// <returns>the parent node, or <see langword="null"/> for the root/unknown node.</returns>
    internal static MTreeNode? GetParentNode(AdempiereTreeModel? model, MTreeNode node)
        => model?.FindViewNode(node)?.Parent?.Tag as MTreeNode;

    /// <summary>
    /// Binds the model root to the tree and applies the node styles (the port of Java's <c>tree.setModel(treeModel)</c>).
    /// </summary>
    private void BindTree()
    {
        if (m_treeModel is null)
        {
            return;
        }

        m_tree.BeginUpdate();
        try
        {
            m_tree.Nodes.Clear();
            var modelRoot = m_treeModel.GetRoot();
            m_tree.Nodes.Add(modelRoot);
            ApplyNodeStyles(modelRoot);

            //	Java showed the categories immediately: a JTree starts with its root <b>expanded</b>, so the root row and its
            //	children were visible. A WinForms TreeView starts fully collapsed instead, which left the left panel showing a single
            //	"Menu" row — the tree looked empty. Expanding the root restores the Java state.
            if (m_tree.Nodes.Count == 1)
            {
                m_tree.Nodes[0].Expand();
            }
        }
        finally
        {
            m_tree.EndUpdate();
        }
    }

    /// <summary>
    /// Re-binds the tree when the model replaced its root (Java's tree repaints itself when the model reloads).
    /// </summary>
    /// <param name="sender">the model.</param>
    /// <param name="e">the event.</param>
    private void OnModelTreeChanged(object? sender, EventArgs e)
    {
        if (m_treeModel is null)
        {
            return;
        }

        var modelRoot = m_treeModel.GetRoot();
        if (m_tree.Nodes.Count == 1 && ReferenceEquals(m_tree.Nodes[0], modelRoot))
        {
            return;	//	the change was made in place (insert/remove/node change)
        }

        BindTree();
    }

    /// <summary>
    /// Copies the ported <see cref="VTreeCellRenderer"/>'s appearance onto a view node and its subtree (the port of Java's
    /// <c>tree.setCellRenderer(...)</c>, see the class remarks).
    /// </summary>
    /// <param name="viewNode">the view node.</param>
    private void ApplyNodeStyles(TreeNode viewNode)
    {
        if (viewNode.Tag is MTreeNode payload)
        {
            //	JTree asked the tree model, and AdempiereTreeModel was built with asksAllowsChildren = true, so the
            //	renderer's leaf flag is !getAllowsChildren() (DefaultTreeModel.isLeaf).
            var leaf = !payload.GetAllowsChildren();
            var label = m_cellRenderer.GetTreeCellRendererComponent(m_tree, payload, selected: false,
                viewNode.IsExpanded, leaf, viewNode.Index, hasFocus: false);
            if (label is CLabel clabel)
            {
                viewNode.Text = clabel.Text ?? string.Empty;
                viewNode.ForeColor = clabel.ForeColor;
                viewNode.ToolTipText = clabel.ToolTipText ?? string.Empty;
            }

            ApplyNodeImage(viewNode, payload, leaf);
        }

        foreach (TreeNode child in viewNode.Nodes)
        {
            ApplyNodeStyles(child);
        }
    }

    /// <summary>
    /// Applies the node icon through the tree's image list (port-only: a <see cref="TreeNode"/> has no image of its own in
    /// this port, so the renderer's icon is expressed as an <see cref="TreeNode.ImageKey"/> into
    /// <see cref="TreeView.ImageList"/>).
    /// </summary>
    /// <param name="viewNode">the view node.</param>
    /// <param name="payload">the dictionary node.</param>
    /// <param name="leaf">whether the renderer treats the node as a leaf.</param>
    private void ApplyNodeImage(TreeNode viewNode, MTreeNode payload, bool leaf)
    {
        var icon = payload.GetIcon();
        var key = icon is not null && m_treeImages.Images.ContainsKey(icon)
            ? icon
            : leaf
                ? IMAGE_LEAF
                : viewNode.IsExpanded
                    ? IMAGE_OPEN
                    : IMAGE_CLOSED;
        if (m_treeImages.Images.ContainsKey(key))
        {
            viewNode.ImageKey = key;
        }
        else
        {
            viewNode.ImageIndex = -1;
        }
    }

    /// <summary>
    /// Adds an image to the tree's image list when the glyph is available (port-only helper).
    /// </summary>
    /// <param name="key">the image key.</param>
    /// <param name="image">the image, or <see langword="null"/> when the glyph font is unavailable.</param>
    private void AddTreeImage(string key, Image? image)
    {
        if (image is not null && !m_treeImages.Images.ContainsKey(key))
        {
            m_treeImages.Images.Add(key, image);
        }
    }

    /// <summary>
    /// The direct children of a payload node (the port replacement for the <c>children()</c> enumeration Java inherited
    /// from <c>DefaultMutableTreeNode</c>).
    /// </summary>
    /// <param name="node">the node.</param>
    /// <returns>the direct children, in tree order.</returns>
    private static IEnumerable<MTreeNode> Children(MTreeNode node)
    {
        var childLevel = node.GetLevel() + 1;
        foreach (var candidate in node.PreorderEnumeration())
        {
            if (!ReferenceEquals(candidate, node) && candidate.GetLevel() == childLevel)
            {
                yield return candidate;
            }
        }
    }

    /// <summary>
    /// Creates a vertical shortcut-bar toolbar (port of <c>new JToolBar(JToolBar.VERTICAL)</c> with the Java styling).
    /// </summary>
    /// <returns>the toolbar.</returns>
    private static ToolStrip CreateToolBar() => new()
    {
        //	A ToolStrip is not docked so that LayoutStyle stays vertical (a docked strip forces a horizontal style).
        LayoutStyle = ToolStripLayoutStyle.VerticalStackWithOverflow,
        GripStyle = ToolStripGripStyle.Hidden,	//	Java: setFloatable(false)
        CanOverflow = false,
        AutoSize = true,
        Padding = Padding.Empty,
        Margin = Padding.Empty,
        RenderMode = ToolStripRenderMode.System,
        BackColor = AdempierePLAF.GetFormBackground(),
    };

    /// <summary>
    /// Adds a task pane to the shortcut-bar container (port-only; the Java <c>bar.add(barPart)</c> of a
    /// <c>JXTaskPaneContainer</c>).
    /// </summary>
    /// <param name="barPart">the task pane.</param>
    private void AddBarPart(CollapsiblePanel barPart)
    {
        //	One auto-sized row per task pane (the tab-pane container is a vertical stack).
        var row = m_bar.RowStyles.Count;
        m_bar.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        m_bar.RowCount = m_bar.RowStyles.Count;
        barPart.Dock = DockStyle.Top;	//	the pane takes the full width and its own height
        m_bar.Controls.Add(barPart, 0, row);
    }

    /// <summary>
    /// Empties the shortcut bar before a re-initialization (port-only; see the class remarks on Java's stale panes).
    /// </summary>
    private void ResetBar()
    {
        m_bar.SuspendLayout();
        m_bar.Controls.Clear();
        m_bar.RowCount = 0;
        m_bar.RowStyles.Clear();
        m_bar.ResumeLayout(false);
        m_toolbarList.Clear();
        m_toolbarMap.Clear();
        m_titleMap.Clear();
    }

    /// <summary>
    /// Hosts a <see cref="CButton"/> in a toolbar (port-only: a <see cref="ToolStrip"/> hosts
    /// <see cref="ToolStripItem"/>s, not controls).
    /// </summary>
    /// <param name="button">the button.</param>
    /// <returns>the host item.</returns>
    private static ToolStripControlHost CreateButtonHost(Control button)
        => new(button) { AutoSize = true, Margin = Padding.Empty, Padding = Padding.Empty };

    /// <summary>
    /// Creates a bold/underlined label item (the port of Java's <c>new JLabel("&lt;html&gt;&lt;u&gt;&lt;b&gt;..." )</c>;
    /// a WinForms label does not render HTML, so the same emphasis is set through the font).
    /// </summary>
    /// <param name="label">the text.</param>
    /// <returns>the label item.</returns>
    private static ToolStripLabel CreateLabelItem(string label)
    {
        var item = new ToolStripLabel(label);
        item.Font = global::Adempiere.Plaf.AdempierePLAF.GetFont_Label();	//	no per-class style: the theme font is used
        return item;
    }

    /// <summary>
    /// Removes a button (hosted in a <see cref="ToolStripControlHost"/>) from a toolbar (Java's
    /// <c>jt.remove(buttonSelected)</c>).
    /// </summary>
    /// <param name="toolBar">the toolbar.</param>
    /// <param name="button">the button.</param>
    private static void RemoveButton(ToolStrip toolBar, CButton button)
    {
        for (var i = toolBar.Items.Count - 1; i >= 0; i--)
        {
            if (toolBar.Items[i] is ToolStripControlHost host && ReferenceEquals(host.Control, button))
            {
                toolBar.Items.RemoveAt(i);
            }
        }
    }

    /// <summary>
    /// The click handler of a bar button; it passes the Java action command of the button to the action listener.
    /// </summary>
    /// <param name="sender">the button.</param>
    /// <param name="e">the event arguments.</param>
    private void OnBarButtonClick(object? sender, EventArgs e)
    {
        _ = e;
        ActionPerformed((sender as CButton)?.ActionCommand, sender as Control);
    }

    /// <summary>
    /// The click handler of the expand check box (Java's <c>treeExpand.addActionListener(this)</c> with the action command
    /// <c>"Expand"</c>).
    /// </summary>
    /// <param name="sender">the check box.</param>
    /// <param name="e">the event arguments.</param>
    private void OnTreeExpandClick(object? sender, EventArgs e)
    {
        _ = e;
        ActionPerformed("Expand", sender as Control);
    }

    /// <summary>
    /// Reads the numeric suffix of an action command/toolbar name (Java's
    /// <c>Integer.parseInt(command.replaceAll(prefix, ""))</c>).
    /// </summary>
    /// <param name="command">the command or name.</param>
    /// <param name="prefix">the prefix to strip.</param>
    /// <returns>the number, or 0 when the suffix is not numeric.</returns>
    private static int ParseId(string command, string prefix)
    {
        var value = command.Replace(prefix, string.Empty, StringComparison.Ordinal);
        return int.TryParse(value, out var id) ? id : 0;
    }

    /// <summary>
    /// Resolves a node icon file name to the client's Font Awesome glyph (port-only replacement for
    /// <c>MTreeNode.getIcon()</c>'s Swing icon, see the class remarks).
    /// </summary>
    /// <param name="iconFile">the icon file name.</param>
    /// <returns>the image, or <see langword="null"/> when the name has no glyph.</returns>
    private static Image? GetNodeIcon(string? iconFile)
    {
        //	The glyphs are the Font Awesome 6 Free (solid) counterparts of the GIF icons the Java tree shipped.
        var glyph = iconFile switch
        {
            "mWindow.gif" => '\uf2d0',		//	fa-window-maximize
            "mReport.gif" => '\uf15c',		//	fa-file-lines
            "mProcess.gif" => '\uf085',		//	fa-gears
            "mWorkFlow.gif" => '\uf542',	//	fa-diagram-project
            "mWorkbench.gif" => '\uf0db',	//	fa-table-columns
            "mSetVariable.gif" => '\uf1de',	//	fa-sliders
            "mUserChoice.gif" => '\uf0ae',	//	fa-list-check
            "mDocAction.gif" => '\uf0e7',	//	fa-bolt
            _ => '\0',
        };
        return glyph == '\0' ? null : AIcon.GetIcon(glyph);
    }

    /// <summary>
    /// Beeps (the port of the unported <c>ADialog.beep()</c>).
    /// </summary>
    private static void Beep() => SystemSounds.Beep.Play();

    /// <summary>
    /// Temporary substitute for the unported <c>Env.parseContext(ctx, WindowNo, value, ignoreUnparsable, onlyWindow)</c>: a
    /// behaviour-verbatim copy of the helper the port uses elsewhere (<c>GridTab</c>/<c>ReportEngine</c>), built on the
    /// ported <see cref="Env.GetContext(IDictionary{string,object?},int,string?,bool)"/> overloads. Delete it once
    /// <c>Env.ParseContext</c> is ported.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Number of the window (0 for the global context).</param>
    /// <param name="value">String to be parsed.</param>
    /// <param name="ignoreUnparsable">when <see langword="true"/>, an unresolved token is kept verbatim.</param>
    /// <param name="onlyWindow">when <see langword="true"/>, no defaults are used.</param>
    /// <returns>The parsed string, or <c>""</c> when a variable cannot be resolved and is not ignored.</returns>
    private static string ParseContext(IDictionary<string, object?> ctx, int windowNo, string? value,
        bool ignoreUnparsable, bool onlyWindow)
    {
        if (value is null || value.Length == 0)
        {
            return "";
        }

        // jobriant
        var instances = value.Length - value.Replace("@", "", StringComparison.Ordinal).Length;
        if (instances > 0 && instances % 2 != 0)
        {
            // odd - could be an email address
            return value;
        }

        var inStr = value;
        var outStr = new StringBuilder();

        var i = inStr.IndexOf('@');
        while (i != -1)
        {
            outStr.Append(inStr[..i]); // up to @
            inStr = inStr[(i + 1)..]; // from first @

            var j = inStr.IndexOf('@'); // next @
            if (j < 0)
            {
                if (!ignoreUnparsable)
                {
                    log.Severe("No second tag: " + inStr);
                }

                return ""; // no second tag
            }

            var token = inStr[..j];

            var ctxInfo = Env.GetContext(ctx, windowNo, token, onlyWindow); // get context
            if (ctxInfo.Length == 0 && (token.StartsWith('#') || token.StartsWith('$')))
            {
                ctxInfo = Env.GetContext(ctx, token); // get global context
            }

            if (ctxInfo.Length == 0)
            {
                if (!ignoreUnparsable)
                {
                    log.Config("No Context Win=" + windowNo + " for: " + token);
                    return ""; // token not found
                }

                outStr.Append('@').Append(token).Append('@'); // keep the token
            }
            else
            {
                outStr.Append(ctxInfo); // replace context with Context
            }

            inStr = inStr[(j + 1)..]; // from second @
            i = inStr.IndexOf('@');
        }

        outStr.Append(inStr); // add the rest of the string

        return outStr.ToString();
    }

    /// <summary>
    /// Drags the selected node (the drag-source half of Java's <c>TransferHandler</c>: <c>getSourceActions</c> +
    /// <c>createTransferable</c> + <c>exportDone</c>).
    /// </summary>
    /// <param name="sender">the tree.</param>
    /// <param name="e">the item-drag event.</param>
    private void OnTreeItemDrag(object? sender, ItemDragEventArgs e)
    {
        _ = sender;
        _ = e;
        if (m_treeModel is null)
        {
            return;
        }

        var transferable = m_handler.CreateTransferable(m_tree);
        if (transferable is null)
        {
            return;
        }

        //	Java: getSourceActions(c) decided the drag effect the TransferHandler offered.
        var sourceActions = m_handler.GetSourceActions(m_tree);
        var effect = sourceActions == VTreeTransferHandler.MOVE ? DragDropEffects.Move : DragDropEffects.None;
        _ = m_tree.DoDragDrop(transferable.ToDataObject(), effect);
        //	Java's exportDone removes the node from its old parent when the action was MOVE; in the port the model's
        //	insertNodeInto already re-parents the node (MTreeNode.add removes it from the old parent), so the handler is
        //	told that the transfer produced no extra source-side work (NONE) — otherwise Java's unconditional removal
        //	would delete the node that was just moved in this synchronous drag.
        m_handler.ExportDone(m_treeModel, transferable, VTreeTransferHandler.NONE);
    }

    /// <summary>
    /// Accepts a tree-node drag (Java <c>canImport(TransferSupport)</c>).
    /// </summary>
    /// <param name="sender">the tree.</param>
    /// <param name="e">the drag event.</param>
    private void OnTreeDragEnter(object? sender, DragEventArgs e)
    {
        _ = sender;
        e.Effect = CanImportDrop(e) ? DragDropEffects.Move : DragDropEffects.None;
    }

    /// <summary>
    /// Keeps the drop effect of a tree-node drag (Java's <c>canImport</c> is consulted on every drag-over).
    /// </summary>
    /// <param name="sender">the tree.</param>
    /// <param name="e">the drag event.</param>
    private void OnTreeDragOver(object? sender, DragEventArgs e)
    {
        _ = sender;
        e.Effect = CanImportDrop(e) ? DragDropEffects.Move : DragDropEffects.None;
    }

    /// <summary>
    /// Asks the transfer handler whether the drop under the pointer is acceptable (Java's
    /// <c>canImport(TransferSupport)</c>: the flavor check plus the drop location WinForms does not provide).
    /// </summary>
    /// <param name="e">the drag event.</param>
    /// <returns><see langword="true"/> when the drop would be accepted.</returns>
    private bool CanImportDrop(DragEventArgs e)
    {
        if (m_treeModel is null)
        {
            return false;
        }

        //	Java's DropLocation resolved the node under the pointer and fell back to the root; an empty area in the port
        //	is the model root.
        var dropParent = GetDropParent(e);
        var transferable = VTreeTransferHandler.GetTransferable(e.Data);
        return m_handler.CanImport(m_tree, transferable, dropParent);
    }

    /// <summary>
    /// The view node under the pointer, or the model root when the pointer is over an empty area (port-only substitute for
    /// Java's <c>JTree.DropLocation.getPath()</c>).
    /// </summary>
    /// <param name="e">the drag event.</param>
    /// <returns>the parent view node, or <see langword="null"/> when there is no model.</returns>
    private TreeNode? GetDropParent(DragEventArgs e)
    {
        var dropNode = m_tree.GetNodeAt(m_tree.PointToClient(new Point(e.X, e.Y)));
        return dropNode ?? m_treeModel?.GetRoot();
    }

    /// <summary>
    /// Drops the dragged node on the node under the pointer (the drop branch of Java's
    /// <c>VTreeTransferHandler.importData</c>).
    /// </summary>
    /// <param name="sender">the tree.</param>
    /// <param name="e">the drag event.</param>
    private void OnTreeDragDrop(object? sender, DragEventArgs e)
    {
        _ = sender;
        if (m_treeModel is null)
        {
            return;
        }

        e.Effect = DragDropEffects.None;
        var transferable = VTreeTransferHandler.GetTransferable(e.Data);
        if (transferable is null)
        {
            return;
        }

        //	Java: ((JTree.DropLocation)info.getDropLocation()).getPath().getLastPathComponent(); a WinForms drop has no
        //	location object, so the view node under the pointer is used and an empty area falls back to the root.
        var dropTarget = GetDropParent(e);
        if (m_handler.ImportData(m_treeModel, m_tree, transferable, dropTarget, isDrop: true))
        {
            e.Effect = DragDropEffects.Move;
        }
    }

    /// <summary>
    /// Mouse adapter for the tree panel (port of the Java inner class <c>VTreePanel_mouseAdapter</c>, which extended
    /// <c>MouseAdapter</c>).
    /// </summary>
    private sealed class VTreePanel_mouseAdapter
    {
        /// <summary>The panel the events are forwarded to (Java <c>m_adaptee</c>).</summary>
        private readonly VTreePanel m_adaptee;

        /// <summary>Creates the adapter (Java <c>VTreePanel_mouseAdapter(VTreePanel)</c>).</summary>
        /// <param name="adaptee">the panel.</param>
        public VTreePanel_mouseAdapter(VTreePanel adaptee) => m_adaptee = adaptee;

        /// <summary>Mouse clicked (Java <c>mouseClicked(MouseEvent)</c>).</summary>
        /// <param name="sender">the event source.</param>
        /// <param name="e">the event.</param>
        public void MouseClicked(object? sender, MouseEventArgs e) => m_adaptee.MouseClicked(sender, e);
    }

    /// <summary>
    /// Key adapter for the tree panel (port of the Java inner class <c>VTreePanel_keyAdapter</c>, which extended
    /// <c>KeyAdapter</c> and forwarded only the Enter key).
    /// </summary>
    private sealed class VTreePanel_keyAdapter
    {
        /// <summary>The panel the events are forwarded to (Java <c>m_adaptee</c>).</summary>
        private readonly VTreePanel m_adaptee;

        /// <summary>Creates the adapter (Java <c>VTreePanel_keyAdapter(VTreePanel)</c>).</summary>
        /// <param name="adaptee">the panel.</param>
        public VTreePanel_keyAdapter(VTreePanel adaptee) => m_adaptee = adaptee;

        /// <summary>Key pressed; only Enter is forwarded (Java <c>keyPressed</c>).</summary>
        /// <param name="sender">the event source.</param>
        /// <param name="e">the event.</param>
        public void KeyPressed(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                m_adaptee.KeyPressed(sender, e);
            }
        }
    }
}
