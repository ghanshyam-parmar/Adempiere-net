using Compiere.Apps;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps.Forms;

/// <summary>
/// Delete-entities form: client/table (or clean-definition) selection, a check-box tree of the entities that would be deleted
/// and the delete execution. Port of <c>org.compiere.apps.form.VDeleteEntity</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <see cref="DeleteEntityControler"/> and implements <c>FormPanel</c> and <c>ActionListener</c>; the port
/// implements <see cref="FormPanel"/> and maps the listeners to <see cref="ActionPerformed(string)"/>.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>it.cnr.imaa.essi.lablib.gui.checkboxtree.CheckboxTree</c> (a third-party Swing check-box tree that is not ported) →
/// <see cref="TreeView"/> with <see cref="TreeView.CheckBoxes"/> enabled; the node payload is the
/// <see cref="DeleteEntitiesModel"/> in <see cref="TreeNode.Tag"/> instead of a <c>DefaultMutableTreeNode</c> user object.</item>
/// <item><c>DefaultMutableTreeNode</c>/<c>DefaultTreeModel</c>/<c>TreeNode</c>/<c>Enumeration</c> → <see cref="TreeNode"/>,
/// <see cref="TreeView.Nodes"/> and plain <c>foreach</c>/<see cref="Queue{T}"/> walks; <c>tree.expandRow(0)</c> →
/// <see cref="TreeView.ExpandAll"/> (the root row is the only row that existed before the children were loaded, so expanding
/// everything is the same initial state).</item>
/// <item><c>JScrollPane</c> → <see cref="CScrollPane"/>; <c>JLabel</c> → <see cref="CLabel"/>;
/// <c>CCheckBox(String, boolean)</c>/<c>CComboBox</c>/<c>CButton</c> → the ported controls.</item>
/// <item><c>BorderLayout</c>/<c>GridBagLayout</c>/<c>Insets</c> → <see cref="DockStyle"/> plus a
/// <see cref="TableLayoutPanel"/> with the same 5x2 coordinates and <see cref="Control.Margin"/>.</item>
/// <item><c>addToNode</c> is the abstract hook of <see cref="DeleteEntityControler"/>; the port overrides it with the same
/// signature (<c>object?</c> root node) and casts it to <see cref="TreeNode"/>.</item>
/// <item>Java's 4-argument <c>ADialog.error/info</c> → <see cref="ShowError"/>/<see cref="ShowInfo"/>, which fold the detail
/// into the translated message (the same substitution <c>VCreateFromPanel</c> documents).</item>
/// </list>
/// <para>The class has no constant and no nested type in Java.</para>
/// </remarks>
public class VDeleteEntity : DeleteEntityControler, FormPanel
{
    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(VDeleteEntity));

    /// <summary>Window number (Java <c>m_WindowNo</c>).</summary>
    private int m_WindowNo;

    /// <summary>The hosting frame (Java <c>m_frame</c>).</summary>
    private FormFrame? m_frame;

    /// <summary>The main panel (Java <c>mainPanel</c>).</summary>
    private readonly CPanel m_mainPanel = new();

    /// <summary>The center panel (Java <c>centerPanel</c>).</summary>
    private readonly CPanel m_centerPanel = new();

    /// <summary>The confirm panel (Java <c>confirmPanel</c>).</summary>
    private readonly ConfirmPanel m_confirmPanel = new(true);

    /// <summary>The tree scroll pane (Java <c>treePane</c>).</summary>
    private readonly CScrollPane m_treePane = new();

    /// <summary>The check-box tree (Java <c>tree</c>).</summary>
    private readonly TreeView m_tree = new();

    /// <summary>The client label (Java <c>clientLabel</c>).</summary>
    private readonly CLabel m_clientLabel;

    /// <summary>The client picker (Java <c>clientPick</c>).</summary>
    private readonly CComboBox m_clientPick;

    /// <summary>The table picker (Java <c>tablePick</c>).</summary>
    private readonly CComboBox m_tablePick;

    /// <summary>The table label (Java <c>tableLabel</c>).</summary>
    private readonly CLabel m_tableLabel;

    /// <summary>The clean-definition picker (Java <c>definitionPick</c>).</summary>
    private readonly CComboBox m_definitionPick;

    /// <summary>The clean-definition label (Java <c>definitionLabel</c>).</summary>
    private readonly CLabel m_definitionLabel;

    /// <summary>The "is table based" switch (Java <c>isTableBased</c>).</summary>
    private readonly CCheckBox m_isTableBased;

    /// <summary>The dry-run switch (Java <c>dryRun</c>).</summary>
    private readonly CCheckBox m_dryRun;

    /// <summary>The refresh button (Java <c>refreshButton</c>).</summary>
    private readonly CButton m_refreshButton = ConfirmPanel.CreateRefreshButton(false);

    /// <summary>The root node (Java <c>rootNode</c>).</summary>
    private TreeNode? m_rootNode;

    /// <summary>
    /// Creates the form and its controls (Java <c>VDeleteEntity()</c> — the controls are created in <c>preInit</c>).
    /// </summary>
    public VDeleteEntity()
    {
        m_dryRun = new CCheckBox(Msg.GetMsg(Env.GetCtx(), "DryRun"), true);
        m_isTableBased = new CCheckBox(Msg.GetElement(Env.GetCtx(), "IsTableBased"), true);
        m_clientLabel = new CLabel(Msg.GetElement(Env.GetCtx(), "AD_Client_ID"));
        m_clientPick = new CComboBox();
        m_tableLabel = new CLabel(Msg.GetElement(Env.GetCtx(), "AD_Table_ID"));
        m_tablePick = new CComboBox();
        m_definitionLabel = new CLabel(Msg.GetElement(Env.GetCtx(), "AD_CleanDefinition_ID"));
        m_definitionPick = new CComboBox();
    }

    /// <summary>
    /// Initialises the panel (Java <c>init</c>).
    /// </summary>
    /// <param name="WindowNo">the window number.</param>
    /// <param name="frame">the hosting frame.</param>
    public void Init(int WindowNo, FormFrame frame)
    {
        m_WindowNo = WindowNo;
        m_frame = frame;
        log.Info("VDeleteEntity.init - WinNo=" + m_WindowNo);
        try
        {
            PreInit();
            JbInit();
            frame.GetContentPane()?.Controls.Add(m_mainPanel);
        }
        catch (Exception ex)
        {
            log.Severe("VDeleteEntity.init: " + ex);
        }
    }

    /// <summary>
    /// Creates the child nodes of a node (Java <c>createNodes</c>).
    /// </summary>
    /// <param name="root">the node.</param>
    /// <param name="isParent">whether the node is a parent node of the deletion tree.</param>
    private void CreateNodes(TreeNode root, bool isParent)
    {
        var currentNode = (DeleteEntitiesModel?)root.Tag;
        if (currentNode is null)
        {
            return;
        }

        //	Load from parent
        LoadChilds(currentNode, root, isParent);
        //
        foreach (TreeNode node in root.Nodes)
        {
            if (IsAncestor(root, node))
            {
                log.Warning("Loop detected, escaping.");
                break;
            }

            if (node.Tag is DeleteEntitiesModel model && model.IsMandatoryLink())
            {
                CreateNodes(node, false);
            }
        }
    }

    /// <summary>
    /// Whether a node is an ancestor of another (Java <c>DefaultMutableTreeNode.isNodeAncestor</c>).
    /// </summary>
    /// <param name="node">the node.</param>
    /// <param name="descendant">the possible descendant.</param>
    /// <returns><see langword="true"/> when <paramref name="descendant"/> is inside <paramref name="node"/>.</returns>
    private static bool IsAncestor(TreeNode node, TreeNode descendant)
    {
        for (var parent = descendant.Parent; parent is not null; parent = parent.Parent)
        {
            if (ReferenceEquals(parent, node))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Reads the selected values into the controller (Java <c>loadValues</c>).
    /// </summary>
    private void LoadValues()
    {
        //	Client
        var o = m_clientPick.GetValue();
        if (o is KeyNamePair pair)
        {
            SetClientId(pair.Key);
        }

        SetCleanDefinition(!m_isTableBased.Checked);
        if (IsCleanDefinition())
        {
            //	Definition
            o = m_definitionPick.GetValue();
            if (o is KeyNamePair definitionPair)
            {
                SetCleanDefinitionId(definitionPair.Key);
            }

            SetTableId(0);
        }
        else
        {
            //	Table
            o = m_tablePick.GetValue();
            if (o is KeyNamePair tablePair)
            {
                SetTableId(tablePair.Key);
            }

            SetCleanDefinitionId(0);
        }

        //	Dry Run
        SetDryRun(m_dryRun.Checked);
    }

    /// <summary>
    /// Loads the entity tree for the selected values (Java <c>loadView</c>).
    /// </summary>
    private void LoadView()
    {
        //
        m_mainPanel.Cursor = Cursors.WaitCursor;
        m_confirmPanel.GetOKButton().Enabled = false;
        //
        var data = new DeleteEntitiesModel(GetClientId(), GetTableId());
        //
        m_rootNode = new TreeNode { Tag = data };
        m_tree.Nodes.Clear();
        m_tree.Nodes.Add(m_rootNode);
        CreateNodes(m_rootNode, true);

        m_tree.ExpandAll();

        //
        m_confirmPanel.GetOKButton().Enabled = true;
        m_mainPanel.Cursor = Cursors.Default;
    }

    /// <summary>
    /// Creates the controls and their data (Java <c>preInit</c>).
    /// </summary>
    private void PreInit()
    {
        m_refreshButton.Click += (_, _) => ActionPerformed(ConfirmPanel.A_REFRESH);
        //
        m_isTableBased.CheckedChanged += (_, _) => ActionPerformed("IsTableBased");
        m_clientPick.Items.AddRange(GetClients());
        m_clientPick.SetSelectedItem(null);
        m_clientPick.SetMandatory(true);
        m_clientPick.SetBackground(false);

        m_tablePick.Items.AddRange(GetTables());
        m_definitionPick.Items.AddRange(GetCleanDefinition());
        m_tablePick.SetSelectedItem(null);
        m_tablePick.SetMandatory(true);
        m_tablePick.SetBackground(false);
        m_definitionPick.SetSelectedItem(null);
        m_definitionPick.SetMandatory(true);
        m_definitionPick.SetBackground(false);
        m_definitionPick.Visible = false;
        m_definitionLabel.Visible = false;
        m_rootNode = new TreeNode();
        m_tree.CheckBoxes = true;
        m_tree.HideSelection = false;
        m_treePane.GetViewport().Controls.Add(m_tree);
    }

    /// <summary>
    /// Builds the UI (Java <c>jbInit</c>).
    /// </summary>
    private void JbInit()
    {
        //	Java (VDeleteEntity.java): mainPanel is a BorderLayout — the parameter panel (a GridBagLayout) NORTH, the tree CENTER and the
        //	confirm panel SOUTH. The port uses the ported managers for the main panel and the parameter grid.
        m_mainPanel.Dock = DockStyle.Fill;
        m_mainPanel.Padding = new Padding(5);
        var mainLayout = new Compiere.Swing.Layout.BorderLayout();
        m_mainPanel.SetLayout(mainLayout);
        mainLayout.Add(m_mainPanel, m_centerPanel, Compiere.Swing.Layout.BorderLayout.NORTH);
        mainLayout.Add(m_mainPanel, m_confirmPanel, Compiere.Swing.Layout.BorderLayout.SOUTH);
        //
        var centerLayout = new Compiere.Swing.Layout.GridBagLayout();
        m_centerPanel.SetLayout(centerLayout);
        //	Client Label / Client Pick / Is Table Based / Dry Run
        AddField(centerLayout, m_centerPanel, m_clientLabel, 0, 0);
        AddField(centerLayout, m_centerPanel, m_clientPick, 1, 0);
        AddField(centerLayout, m_centerPanel, m_isTableBased, 3, 0);
        AddField(centerLayout, m_centerPanel, m_dryRun, 4, 0);
        // Table / Definition Label+Pick / Refresh Button
        AddField(centerLayout, m_centerPanel, m_tableLabel, 0, 1);
        AddField(centerLayout, m_centerPanel, m_tablePick, 1, 1);
        AddField(centerLayout, m_centerPanel, m_definitionLabel, 0, 1);
        AddField(centerLayout, m_centerPanel, m_definitionPick, 1, 1);
        AddField(centerLayout, m_centerPanel, m_refreshButton, 3, 1);
        //
        //	Java: mainPanel.add(treePane, BorderLayout.CENTER).
        mainLayout.Add(m_mainPanel, m_treePane, Compiere.Swing.Layout.BorderLayout.CENTER);
    }

    /// <summary>
    /// Adds a control to the parameter grid (port of the Java <c>centerPanel.add(control, GridBagConstraints)</c> calls).
    /// </summary>
    /// <param name="layout">the grid.</param>
    /// <param name="control">the control, or <see langword="null"/>.</param>
    /// <param name="column">the column.</param>
    /// <param name="row">the row.</param>
    private static void AddField(Compiere.Swing.Layout.GridBagLayout layout, CPanel parent, Control? control, int column, int row)
    {
        if (control is null)
        {
            return;
        }

        //	Java: WEST/HORIZONTAL with Insets(5).
        layout.Add(parent, control, new Compiere.Swing.Layout.GridBagConstraints(column, row, 1, 1, 1.0, 0.0,
            Compiere.Swing.Layout.GridBagConstraints.WEST, Compiere.Swing.Layout.GridBagConstraints.HORIZONTAL,
            new Padding(5), 0, 0));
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
        log.Fine("from: panel action: " + actionCommand);
        //
        if (actionCommand == "IsTableBased")
        {
            m_definitionPick.Visible = !m_isTableBased.Checked;
            m_definitionLabel.Visible = !m_isTableBased.Checked;
            m_tablePick.Visible = m_isTableBased.Checked;
            m_tableLabel.Visible = m_isTableBased.Checked;
        }
        else if (actionCommand == ConfirmPanel.A_CANCEL)
        {
            Dispose();
            return;
        }
        else if (actionCommand == ConfirmPanel.A_OK)
        {
            //	Load current values
            LoadValues();
            //
            if (GetClientId() <= 0 || GetTableId() <= 0)
            {
                ShowError("Error", Msg.GetMsg(Env.GetCtx(), "SelectClient"));
            }
            else
            {
                //
                //	Prepare to delete
                foreach (var node in BreadthFirstNodes())
                {
                    if (node.Tag is DeleteEntitiesModel model)
                    {
                        AddToStackForDelete(model);
                    }
                }

                var deleted = 0;
                try
                {
                    //	Delete
                    deleted = DeleteSelectedNodes();
                }
                catch (Exception ex)
                {
                    ShowError("DeleteError", ex.Message);
                    return;
                }

                //
                ShowInfo("DeleteSuccess", Msg.GetMsg(Env.GetCtx(), "RecordsDeleted") + " #" + deleted);
                //
                LoadView();
            }
        }
        else if (actionCommand == ConfirmPanel.A_REFRESH)
        {
            //	Load current values
            LoadValues();
            //
            if (GetClientId() <= 0)
            {
                ShowError("Error", Msg.GetMsg(Env.GetCtx(), "SelectClient"));
                return;
            }

            //	Load
            LoadView();
            //
        }
    }

    /// <summary>
    /// Walks the nodes breadth first (Java <c>rootNode.breadthFirstEnumeration</c>).
    /// </summary>
    /// <returns>the nodes, root first.</returns>
    private IEnumerable<TreeNode> BreadthFirstNodes()
    {
        if (m_rootNode is null)
        {
            yield break;
        }

        var queue = new Queue<TreeNode>();
        queue.Enqueue(m_rootNode);
        while (queue.Count > 0)
        {
            var node = queue.Dequeue();
            yield return node;
            foreach (TreeNode child in node.Nodes)
            {
                queue.Enqueue(child);
            }
        }
    }

    /// <summary>
    /// Adds a model node below the given root node (Java <c>addToNode</c>).
    /// </summary>
    /// <param name="data">the model.</param>
    /// <param name="rootNode">the root node (a <see cref="TreeNode"/>).</param>
    public override void AddToNode(DeleteEntitiesModel data, object? rootNode)
    {
        var node = new TreeNode(data.GetTableName()) { Tag = data };
        //	Add to parent
        (rootNode as TreeNode)?.Nodes.Add(node);
    }

    /// <summary>
    /// Shows an error dialog with a detail (substitute for the unported 4-argument <c>ADialog.error</c>).
    /// </summary>
    /// <param name="adMessage">the message key.</param>
    /// <param name="detail">the detail.</param>
    private void ShowError(string adMessage, string? detail)
    {
        var text = Msg.GetMsg(Env.GetCtx(), adMessage);
        if (!string.IsNullOrEmpty(detail))
        {
            text += Environment.NewLine + detail;
        }

        ADialog.Error(m_WindowNo, m_mainPanel, text);
    }

    /// <summary>
    /// Shows an information dialog with a detail (substitute for the unported 4-argument <c>ADialog.info</c>).
    /// </summary>
    /// <param name="adMessage">the message key.</param>
    /// <param name="detail">the detail.</param>
    private void ShowInfo(string adMessage, string? detail)
    {
        var text = Msg.GetMsg(Env.GetCtx(), adMessage);
        if (!string.IsNullOrEmpty(detail))
        {
            text += Environment.NewLine + detail;
        }

        ADialog.Info(m_WindowNo, m_mainPanel, text);
    }

    /// <summary>
    /// The confirm panel handler (the <see cref="AppsAction.ActionListenerHandler"/> shape).
    /// </summary>
    /// <param name="actionCommand">the action command.</param>
    /// <param name="source">the source control (unused).</param>
    private void OnActionPerformed(string actionCommand, Control? source)
    {
        _ = source;
        ActionPerformed(actionCommand);
    }
}
