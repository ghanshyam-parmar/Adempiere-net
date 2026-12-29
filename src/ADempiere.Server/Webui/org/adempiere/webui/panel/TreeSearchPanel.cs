using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Util;
using Component = org.adempiere.webui.component;
using org.adempiere.webui.component;
using org.adempiere.webui.apps;
using org.adempiere.webui.util;
using org.zkoss.zk.ui.@event;
using org.zkoss.zk.ui.util;
using org.zkoss.zul.@event;
using ZkEvent = org.adempiere.webui.@event.ZkEvent;

namespace org.adempiere.webui.panel;

/// <summary>
/// Port of <c>org.adempiere.webui.panel.TreeSearchPanel</c> (Java 289 lines): the tree search box above a tree. It shows
/// the "TreeSearch:" label (translated, '&amp;' removed, tooltip TreeSearchText) with an AutoComplete combo (autodrop,
/// onChange listener) and keeps a sorted map of label/name -> tree item (or model node) built by traversing the tree
/// (TreeUtils over the tree items when the tree has no model, or over the tree model's simple nodes); the combo's
/// dictionary/description arrays are the node names/descriptions. A "/" prefix runs the DocumentSearch by document
/// number; a matching name selects/expands the tree item, shows the Loading busy message, echoes onPostSelect and posts
/// the configured event (default onClick on the tree row), then clears the combo. onPostSelect hides the busy message and
/// posts the event; the tree model changes refresh the search list.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item>ZK <c>Tree</c>/<c>Treeitem</c>/<c>SimpleTreeNode</c>/<c>AutoComplete</c>/<c>Label</c>/<c>Div</c> â†’ the ported
/// components; the ported <see cref="org.adempiere.webui.component.Tree"/>, <c>Treechildren</c>, <c>Treeitem</c>,
/// <see cref="org.adempiere.webui.component.SimpleTreeModel"/> and <see cref="SimpleTreeNode"/> now implement the
/// TreeUtils interfaces (<see cref="ITree"/>/<see cref="ITreechildren"/>/<see cref="ITreeitem"/>/
/// <see cref="ITreeModel"/>/<see cref="ISimpleTreeNode"/>), so <see cref="TreeUtils.traverse(ITree, TreeItemAction)"/>
/// and <see cref="TreeUtils.traverse(ITreeModel, TreeNodeAction)"/> work over the ported tree/model.</item>
/// <item><c>TreeDataListener</c>/<c>TreeDataEvent</c> â†’ the added <c>org.zkoss.zul.event</c> stand-ins; the ported
/// <see cref="org.adempiere.webui.component.SimpleTreeModel"/> keeps the listeners and fires events on add/remove/
/// nodeUpdated.</item>
/// <item><c>Events.echoEvent("onPostSelect", this, null)</c>/<c>Events.postEvent(Event)</c>/<c>new Event(name,
/// target)</c> â†’ the added <c>org.zkoss.zk.ui.event</c> <see cref="Events"/>/<see cref="Event"/> stand-ins (posted and
/// echoed events are recorded for the host layer).</item>
/// <item><c>Clients.showBusy</c> â†’ the ported <see cref="Clients.showBusy"/> stand-in; <c>AEnv.isInternetExplorer</c> â†’
/// the ported <see cref="AEnv.isInternetExplorer"/>; <c>Msg.getMsg</c> â†’ <see cref="Msg.GetMsg"/>.</item>
/// <item><c>DocumentSearch.openDocumentsByDocumentNo</c> â†’ the ported
/// <see cref="DocumentSearch.OpenDocumentsByDocumentNo"/> (from <see cref="AbstractDocumentSearch"/>);
/// <c>tree.getModel()</c> â†’ the ported <see cref="org.adempiere.webui.component.SimpleTreeModel"/> (addTreeDataListener,
/// getRoot/getPath); <c>tree.renderItemByPath</c>/<c>setSelectedItem</c> â†’ the ported Tree members (which materialise
/// the tree items from the model and keep the selected item's tree back-reference).</item>
/// <item><c>Component.getChildren()</c> of the tree row (<c>treeItem.getTreerow().getChildren().get(0)</c>) â†’ the
/// ported <see cref="org.adempiere.webui.component.Treerow"/>'s children list (null target when the row has no
/// child).</item>
/// <item>The port keeps the previous partial port's <c>Tree</c> and <c>windowNo</c> properties as read-only views of the
/// tree/window number.</item>
/// </list>
/// </remarks>
public class TreeSearchPanel : Component.Panel, TreeDataListener
{
    private readonly SortedDictionary<string, object?> treeNodeItemMap = new(StringComparer.Ordinal);

    private string?[]? treeValues;

    private string?[]? treeDescription;

    private Component.Label? lblSearch;

    private Component.AutoComplete? cmbSearch;

    private Component.Tree? tree;

    private string? eventToFire;

    private int m_windowno = 0;

    private int m_tabno = 0;

    private const string PREFIX_DOCUMENT_SEARCH = "/";

    /// <summary>The tree (port-compatibility view of the Java field).</summary>
    public object? Tree => tree;

    /// <summary>The window number (port-compatibility view of the Java field).</summary>
    public int windowNo => m_windowno;

    /// <summary>Java <c>TreeSearchPanel(Tree tree)</c>: delegates with the onClick event.</summary>
    public TreeSearchPanel(object? tree) : this(tree, Events.ON_CLICK)
    {
    }

    /// <summary>Java <c>TreeSearchPanel(Tree tree, String event)</c>.</summary>
    public TreeSearchPanel(object? tree, string? eventName)
    {
        this.tree = tree as Component.Tree;
        this.eventToFire = eventName;
        init();
    }

    /// <summary>Java <c>TreeSearchPanel(Tree tree, String event, int windowno, int tabno)</c>.</summary>
    public TreeSearchPanel(object? tree, string? eventName, int windowno, int tabno)
    {
        this.tree = tree as Component.Tree;
        this.eventToFire = eventName;
        m_windowno = windowno;
        m_tabno = tabno;
        init();
    }

    /// <summary>Java private <c>init()</c>: the label ("TreeSearch:" translated with '&amp;' removed, tooltip
    /// TreeSearchText) in a styled Div and the autodrop AutoComplete combo (onChange listener, 200px width for IE);
    /// the panel style for non-IE.</summary>
    private void init()
    {
        var div = new Component.Div();
        lblSearch = new Component.Label();
        //  [ #1118 ] Remove Class
        //  LayoutUtils.addSclass("desktop-header-font", lblSearch);

        lblSearch.setValue(Msg.GetMsg(Env.GetCtx(), "TreeSearch").Replace("&", string.Empty) + ":");
        lblSearch.setTooltiptext(Msg.GetMsg(Env.GetCtx(), "TreeSearchText"));
        div.appendChild(lblSearch);
        var divStyle = " height: 20px; vertical-align: middle;";
        if (!AEnv.isInternetExplorer())
        {
            divStyle += "margin-bottom: 10px; display: inline-block;";
        }

        div.setStyle(divStyle);

        cmbSearch = new Component.AutoComplete();
        cmbSearch.setAutodrop(true);
        cmbSearch.addEventListener(Events.ON_CHANGE, this);
        if (AEnv.isInternetExplorer())
        {
            cmbSearch.setWidth("200px");
        }

        this.appendChild(div);
        this.appendChild(cmbSearch);
        if (!AEnv.isInternetExplorer())
        {
            this.setStyle("height: 20px; padding: 7px;");
        }
    }

    /// <summary>Java private <c>addTreeItem(Treeitem treeItem)</c>: puts the item under its label.</summary>
    private void addTreeItem(Component.Treeitem treeItem)
    {
        var key = treeItem.getLabel() ?? string.Empty;
        treeNodeItemMap[key] = treeItem;
    }

    /// <summary>Java private <c>addTreeItem(SimpleTreeNode node)</c>: puts the node under its MTreeNode name.</summary>
    private void addTreeItem(SimpleTreeNode node)
    {
        var data = node.Data;
        if (data is MTreeNode mNode)
        {
            treeNodeItemMap[mNode.GetName()] = node;
        }
    }

    /// <summary>Java <c>initialise()</c>: populates the searchable list and registers this panel as a tree data listener
    /// when the tree has a model.</summary>
    public void initialise()
    {
        refreshSearchList();

        if (tree?.getModel() is SimpleTreeModel model)
        {
            model.addTreeDataListener(this);
        }
    }

    /// <summary>
    /// Java private <c>refreshSearchList()</c>: clears the map and traverses the tree items (when the tree has no
    /// model, visible items only) or the tree model's simple nodes; then builds the combo dictionary (names/labels) and
    /// description arrays (tooltip/description).
    /// </summary>
    private void refreshSearchList()
    {
        treeNodeItemMap.Clear();
        if (tree != null && tree.getModel() == null)
        {
            TreeUtils.traverse(tree, new TreeSearchItemAction(this));
            _ = tree;
        }
        else if (tree?.getModel() is SimpleTreeModel model)
        {
            TreeUtils.traverse(model, new TreeSearchNodeAction(this));
        }

        treeValues = new string?[treeNodeItemMap.Count];
        treeDescription = new string?[treeNodeItemMap.Count];

        var i = -1;

        foreach (var value in treeNodeItemMap.Values)
        {
            i++;
            if (value is Component.Treeitem treeItem)
            {
                treeValues[i] = treeItem.getLabel();
                treeDescription[i] = treeItem.getTooltiptext();
            }
            else if (value is SimpleTreeNode sNode)
            {
                var mNode = sNode.Data as MTreeNode;
                treeValues[i] = mNode?.GetName();
                treeDescription[i] = mNode?.GetDescription();
            }
        }

        cmbSearch!.setDescription(treeDescription);
        cmbSearch.setDict(treeValues);
    }

    /// <summary>A <see cref="TreeItemAction"/> adding the visible ported tree items to the search map.</summary>
    private sealed class TreeSearchItemAction : TreeItemAction
    {
        private readonly TreeSearchPanel owner;

        public TreeSearchItemAction(TreeSearchPanel owner) => this.owner = owner;

        public void run(object? treeItem)
        {
            if (treeItem is Component.Treeitem item && item.isVisible())
            {
                owner.addTreeItem(item);
            }
        }
    }

    /// <summary>A <see cref="TreeNodeAction"/> adding the ported simple tree nodes to the search map.</summary>
    private sealed class TreeSearchNodeAction : TreeNodeAction
    {
        private readonly TreeSearchPanel owner;

        public TreeSearchNodeAction(TreeSearchPanel owner) => this.owner = owner;

        public void run(SimpleTreeNode treeNode) => owner.addTreeItem(treeNode);
    }

    /// <summary>
    /// Java <c>onEvent(Event event)</c>: a change on the search combo: a "/" prefix runs the DocumentSearch by the
    /// document number (clearing the combo when opened); otherwise a matching name selects/expands the tree item,
    /// shows the Loading busy message, echoes onPostSelect and posts the configured event on the row/tree, and clears
    /// the combo.
    /// </summary>
    public void onEvent(object? eventArg)
    {
        var zkEvent = eventArg as ZkEvent;
        var target = zkEvent?.getTarget() ?? eventArg;
        var eventName = zkEvent?.getName() ?? (eventArg as Event)?.getName();

        if (ReferenceEquals(cmbSearch, target) && eventName == Events.ON_CHANGE)
        {
            var value = cmbSearch!.getValue();

            if (value != null && value.Trim().Length > 0
                && value.Substring(0, 1).Equals(PREFIX_DOCUMENT_SEARCH))
            {
                var search = new DocumentSearch();
                if (search.OpenDocumentsByDocumentNo(value.Substring(1)))
                {
                    cmbSearch.setText(null);
                }

                return;
            }

            if (value is null || !treeNodeItemMap.TryGetValue(value, out var node))
            {
                return;
            }

            Component.Treeitem? treeItem = null;
            if (node is Component.Treeitem item)
            {
                treeItem = item;
            }
            else if (node is SimpleTreeNode sNode && tree != null)
            {
                var model = tree.getModel() as SimpleTreeModel;
                var path = model?.getPath(model.getRoot(), sNode);
                treeItem = tree.renderItemByPath(path);
                tree.setSelectedItem(treeItem);
            }

            if (treeItem != null)
            {
                select(treeItem);
                Clients.showBusy(Msg.GetMsg(Env.GetCtx(), "Loading"), true);
                Events.echoEvent("onPostSelect", this, null);
                var row = treeItem.getTreerow();
                object? cellTarget = row is not null && row.getChildren().Count > 0 ? row.getChildren()[0] : null;
                var event2 = new Event(Events.ON_CLICK, cellTarget);
                Events.postEvent(event2);
                cmbSearch.setText(null);
            }
        }
    }

    /// <summary>
    /// Java <c>onPostSelect()</c>: hides the busy message and posts the configured event â€” for the onClick event on
    /// the selected tree item's tree row (returns when nothing is selected), otherwise the configured event on the tree.
    /// </summary>
    public void onPostSelect()
    {
        Clients.showBusy(null, false);
        Event? evt = null;
        if (tree!.getSelectedItem() == null && eventToFire == Events.ON_CLICK)
        {
            return;
        }

        if (eventToFire == Events.ON_CLICK)
        {
            evt = new Event(Events.ON_CLICK, tree.getSelectedItem()!.getTreerow());
        }
        else
        {
            evt = new Event(eventToFire, tree);
        }

        Events.postEvent(evt);
    }

    /// <summary>Java private <c>select(Treeitem selectedItem)</c>: opens every parent item (so the selected item is
    /// visible) and selects the item in its tree when it belongs to one.</summary>
    private void select(Component.Treeitem selectedItem)
    {
        var parent = selectedItem.getParentItem();
        while (parent != null)
        {
            if (!parent.isOpen())
            {
                parent.setOpen(true);
            }

            parent = parent.getParentItem();
        }

        if (selectedItem.getTree() != null)
        {
            selectedItem.getTree()!.setSelectedItem(selectedItem);
        }
    }

    /// <summary>Java <c>onChange(TreeDataEvent event)</c>: refreshes the search list on tree model changes.</summary>
    public void onChange(TreeDataEvent evt)
    {
        _ = evt;
        refreshSearchList();
    }
}
