using Compiere.Util;

namespace Compiere.Model.Core;

/// <summary>
/// A node of an <see cref="MTree"/>.
/// Port of <c>org.compiere.model.MTreeNode</c>.
/// </summary>
/// <remarks>
/// Substitutions:
/// <list type="bullet">
/// <item>Java extends <c>javax.swing.tree.DefaultMutableTreeNode</c>; the port implements the parent/child and
/// pre-order traversal API directly (<see cref="Add"/>, <see cref="RemoveFromParent"/>, <see cref="GetLevel"/>,
/// <see cref="PreorderEnumeration"/>).</item>
/// <item><c>javax.swing.Icon</c> → the icon file name as a string (<see cref="GetIcon"/>).</item>
/// <item><c>java.awt.Color</c> → <see cref="Rgb"/>, with black as the default.</item>
/// <item>The <c>ACTION_*</c> workflow-node constants (<c>X_AD_WF_Node</c> reference list) are declared here with the
/// Java values.</item>
/// </list>
/// </remarks>
public sealed class MTreeNode
{
    /// <summary>Image index: window.</summary>
    public const int TYPE_WINDOW = 1;

    /// <summary>Image index: report.</summary>
    public const int TYPE_REPORT = 2;

    /// <summary>Image index: process.</summary>
    public const int TYPE_PROCESS = 3;

    /// <summary>Image index: workflow.</summary>
    public const int TYPE_WORKFLOW = 4;

    /// <summary>Image index: workbench.</summary>
    public const int TYPE_WORKBENCH = 5;

    /// <summary>Image index: set variable.</summary>
    public const int TYPE_SETVARIABLE = 6;

    /// <summary>Image index: user choice.</summary>
    public const int TYPE_USERCHOICE = 7;

    /// <summary>Image index: document action.</summary>
    public const int TYPE_DOCACTION = 8;

    /// <summary>Workflow action: user window.</summary>
    public const string ACTION_UserWindow = "W";

    /// <summary>Workflow action: user form.</summary>
    public const string ACTION_UserForm = "X";

    /// <summary>Workflow action: report.</summary>
    public const string ACTION_AppsReport = "R";

    /// <summary>Workflow action: process.</summary>
    public const string ACTION_AppsProcess = "P";

    /// <summary>Workflow action: task.</summary>
    public const string ACTION_AppsTask = "T";

    /// <summary>Workflow action: sub-workflow.</summary>
    public const string ACTION_SubWorkflow = "F";

    /// <summary>Workflow action: workbench.</summary>
    public const string ACTION_UserWorkbench = "B";

    /// <summary>Workflow action: set variable.</summary>
    public const string ACTION_SetVariable = "V";

    /// <summary>Workflow action: user choice.</summary>
    public const string ACTION_UserChoice = "C";

    /// <summary>Workflow action: document action.</summary>
    public const string ACTION_DocumentAction = "D";

    /// <summary>Workflow action: wait/sleep.</summary>
    public const string ACTION_WaitSleep = "Z";

    /// <summary>Workflow action: smart browse.</summary>
    public const string ACTION_SmartBrowse = "S";

    /// <summary>The icon names by image index (Java loads Swing icons).</summary>
    public static readonly string?[] IMAGES =
    [
        null, "mWindow.gif", "mReport.gif", "mProcess.gif", "mWorkFlow.gif",
        "mWorkbench.gif", "mSetVariable.gif", "mUserChoice.gif", "mDocAction.gif"
    ];

    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MTreeNode));

    private readonly int m_node_ID;
    private readonly int m_seqNo;
    private string m_name;
    private string m_description;
    private int m_parent_ID;
    private bool m_isSummary;
    private string? m_imageIndicator;
    private int m_imageIndex;
    private bool m_onBar;
    private readonly Rgb? m_color;
    private int m_menu_ID;
    private bool m_iscollapsible;
    private bool m_allowsChildren;

    private int m_lastID = -1;
    private MTreeNode? m_lastNode;
    private readonly List<MTreeNode> m_children = [];
    private MTreeNode? m_parent;

    /// <summary>Creates a tree node.</summary>
    public MTreeNode(int nodeId, int seqNo, string? name, string? description, int parentId, bool isSummary,
        string? imageIndicator, bool onBar, Rgb? color)
    {
        m_node_ID = nodeId;
        m_seqNo = seqNo;
        m_name = name ?? "";
        m_description = description ?? "";
        m_parent_ID = parentId;
        SetSummary(isSummary);
        SetImageIndicator(imageIndicator);
        m_onBar = onBar;
        m_color = color;
    }

    /// <summary>Creates a tree node with a menu id and collapsible flag.</summary>
    public MTreeNode(int nodeId, int seqNo, string? name, string? description, int parentId, bool isSummary,
        int menuId, string? img, bool isCollapsible)
    {
        m_node_ID = nodeId;
        m_seqNo = seqNo;
        m_name = name ?? "";
        m_description = description ?? "";
        m_parent_ID = parentId;
        SetSummary(isSummary);
        m_menu_ID = menuId;
        m_iscollapsible = isCollapsible;
        SetImageIndicator(img);
    }

    /// <summary>The node id.</summary>
    public int GetNode_ID() => m_node_ID;

    /// <summary>Sets the name.</summary>
    public void SetName(string? name) => m_name = name ?? "";

    /// <summary>Returns the name (Java <c>getName</c>).</summary>
    public string GetName() => m_name;

    /// <summary>The name.</summary>
    public string Name => m_name;

    /// <summary>The sequence number padded to five digits.</summary>
    public string GetSeqNo()
    {
        var retValue = "0000" + m_seqNo; // not more than 100,000 nodes
        if (m_seqNo > 99999)
        {
            Log.Log(LogLevel.Severe, "MTreeNode.getIndex - TreeNode Index is higher than 99999");
        }

        if (retValue.Length > 5)
        {
            retValue = retValue[^5..]; // last 5
        }

        return retValue;
    }

    /// <summary>The parent id.</summary>
    public int GetParent_ID() => m_parent_ID;

    /// <summary>Sets the parent id.</summary>
    public void SetParent_ID(int parentId) => m_parent_ID = parentId;

    /// <inheritdoc />
    public override string ToString() => m_name;

    /// <summary>The description.</summary>
    public string GetDescription() => m_description;

    /// <summary>Sets the summary flag (which also controls children).</summary>
    public void SetSummary(bool isSummary)
    {
        m_isSummary = isSummary;
        m_allowsChildren = isSummary;
    }

    /// <summary>Sets whether children are allowed.</summary>
    public void SetAllowsChildren(bool isSummary)
    {
        m_allowsChildren = isSummary;
        m_isSummary = isSummary;
    }

    /// <summary>Whether children are allowed.</summary>
    public bool GetAllowsChildren() => m_allowsChildren;

    /// <summary>Whether the node is a summary.</summary>
    public bool IsSummary() => m_isSummary;

    /// <summary>The image index of an action indicator.</summary>
    public static int GetImageIndex(string? imageIndicator)
    {
        var imageIndex = 0;
        if (imageIndicator is null)
        {
            // none
        }
        else if (imageIndicator == ACTION_UserWindow || imageIndicator == ACTION_UserForm)
        {
            imageIndex = TYPE_WINDOW;
        }
        else if (imageIndicator == ACTION_AppsReport)
        {
            imageIndex = TYPE_REPORT;
        }
        else if (imageIndicator == ACTION_AppsProcess || imageIndicator == ACTION_AppsTask)
        {
            imageIndex = TYPE_PROCESS;
        }
        else if (imageIndicator == ACTION_SubWorkflow)
        {
            imageIndex = TYPE_WORKFLOW;
        }
        else if (imageIndicator == ACTION_UserWorkbench)
        {
            imageIndex = TYPE_WORKBENCH;
        }
        else if (imageIndicator == ACTION_SetVariable)
        {
            imageIndex = TYPE_SETVARIABLE;
        }
        else if (imageIndicator == ACTION_UserChoice)
        {
            imageIndex = TYPE_USERCHOICE;
        }
        else if (imageIndicator == ACTION_DocumentAction)
        {
            imageIndex = TYPE_DOCACTION;
        }
        else if (imageIndicator == ACTION_WaitSleep)
        {
            // none
        }
        else if (imageIndicator == ACTION_SmartBrowse)
        {
            imageIndex = TYPE_DOCACTION;
        }

        return imageIndex;
    }

    /// <summary>Sets the image indicator.</summary>
    public void SetImageIndicator(string? imageIndicator)
    {
        if (imageIndicator is not null)
        {
            m_imageIndicator = imageIndicator;
            m_imageIndex = GetImageIndex(m_imageIndicator);
        }
    }

    /// <summary>The image indicator (Java's <c>getImageIndiactor</c> typo preserved).</summary>
    public string? GetImageIndiactor() => m_imageIndicator;

    /// <summary>The icon file name of an image index.</summary>
    public static string? GetIcon(int index)
        => index == 0 || index > IMAGES.Length ? null : IMAGES[index];

    /// <summary>The icon file name of this node.</summary>
    public string? GetIcon() => GetIcon(m_imageIndex);

    /// <summary>Whether the node is on the tree bar.</summary>
    public bool IsOnBar() => m_onBar;

    /// <summary>Sets whether the node is on the tree bar.</summary>
    public void SetOnBar(bool isOnBar) => m_onBar = isOnBar;

    /// <summary>Whether the node is a process.</summary>
    public bool IsProcess() => m_imageIndicator == MTree.ACTION_Process;

    /// <summary>Whether the node is a report.</summary>
    public bool IsReport() => m_imageIndicator == MTree.ACTION_Report;

    /// <summary>Whether the node is a window.</summary>
    public bool IsWindow() => m_imageIndicator == MTree.ACTION_Window;

    /// <summary>Whether the node is a workbench.</summary>
    public bool IsWorkbench() => m_imageIndicator == MTree.ACTION_Workbench;

    /// <summary>Whether the node is a workflow.</summary>
    public bool IsWorkFlow() => m_imageIndicator == MTree.ACTION_WorkFlow;

    /// <summary>Whether the node is a form.</summary>
    public bool IsForm() => m_imageIndicator == MTree.ACTION_Form;

    /// <summary>Whether the node is a smart browse.</summary>
    public bool IsBrowse() => m_imageIndicator == MTree.ACTION_SmartBrowse;

    /// <summary>Whether the node is a task.</summary>
    public bool IsTask() => m_imageIndicator == MTree.ACTION_Task;

    /// <summary>The node color (black when unset).</summary>
    public Rgb GetColor() => m_color ?? Rgb.Black;

    /// <summary>Finds a node by id in this subtree (with last-hit cache, as Java).</summary>
    public MTreeNode? FindNode(int id)
    {
        if (m_node_ID == id)
        {
            return this;
        }

        if (id == m_lastID && m_lastNode is not null)
        {
            return m_lastNode;
        }

        foreach (var nd in PreorderEnumeration())
        {
            if (id == nd.GetNode_ID())
            {
                m_lastID = id;
                m_lastNode = nd;
                return nd;
            }
        }

        return null;
    }

    /// <summary>The menu id.</summary>
    public int GetMenu_ID() => m_menu_ID;

    /// <summary>Sets the menu id.</summary>
    public void SetMenu_ID(int menuId) => m_menu_ID = menuId;

    /// <summary>Whether the node is collapsible.</summary>
    public bool IsCollapsible() => m_iscollapsible;

    /// <summary>Sets whether the node is collapsible.</summary>
    public void SetIsCollapsible(bool iscollapsible) => m_iscollapsible = iscollapsible;

    /// <summary>Adds a child node.</summary>
    public void Add(MTreeNode child)
    {
        child.m_parent?.m_children.Remove(child);
        child.m_parent = this;
        m_children.Add(child);
    }

    /// <summary>The number of direct children.</summary>
    public int GetChildCount() => m_children.Count;

    /// <summary>The direct children in tree order (Java <c>DefaultMutableTreeNode.children()</c> enumeration).</summary>
    /// <returns>the children.</returns>
    public IEnumerable<MTreeNode> GetChildren() => m_children;

    /// <summary>Removes this node from its parent.</summary>
    public void RemoveFromParent() => m_parent?.m_children.Remove(this);

    /// <summary>The depth of this node (root = 0).</summary>
    public int GetLevel()
    {
        var level = 0;
        for (var node = m_parent; node is not null; node = node.m_parent)
        {
            level++;
        }

        return level;
    }

    /// <summary>Enumerates this node and its descendants in pre-order.</summary>
    /// <remarks>
    /// Java's <c>DefaultMutableTreeNode.preorderEnumeration()</c> walks a <c>Vector</c> through <c>Enumeration</c>, which is
    /// <b>not</b> fail-fast: pruning nodes inside the loop (as <see cref="MTree.TrimTree"/> does) is legal in Java. A C#
    /// iterator over the live child list throws <see cref="InvalidOperationException"/> in that case, so the children are
    /// snapshotted before they are visited — the traversal order is identical and the tree stays prunable while walking it.
    /// </remarks>
    public IEnumerable<MTreeNode> PreorderEnumeration()
    {
        yield return this;
        //	Snapshot, because callers prune nodes during the walk (see the remarks).
        var children = m_children.Count == 0 ? Array.Empty<MTreeNode>() : m_children.ToArray();
        foreach (var child in children)
        {
            foreach (var descendant in child.PreorderEnumeration())
            {
                yield return descendant;
            }
        }
    }
}
