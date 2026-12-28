using Compiere.Apps.Forms;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Util;
using Component = org.adempiere.webui.component;
using org.adempiere.webui.component;
using org.adempiere.webui.desktop;
using org.adempiere.webui.panel;
using org.adempiere.webui.session;
using org.adempiere.webui.window;
using LogLevel = Compiere.Util.LogLevel;
using TreeListItem = Compiere.Apps.Forms.TreeMaintenance.ListItem;
using ZkEvent = org.adempiere.webui.@event.ZkEvent;

namespace org.adempiere.webui.apps.form;

/// <summary>
/// Port of <c>org.adempiere.webui.apps.form.WTreeMaintenance</c> (Java 415 lines): the tree-maintenance form. It extends
/// the ported <see cref="TreeMaintenance"/> controller (tree list, tree items, add/delete node) and adds the web UI: a
/// north panel with the tree selector, "all nodes" checkbox, info label and the Add-All/Add/Delete/Delete-All buttons;
/// a center tree; an east listbox of the tree's source items; selection handling (selecting an item selects its tree
/// item and enables Add when it is not in the tree; selecting a tree node selects its list item) and the add/delete
/// actions (single and all, with confirmation for delete-all).
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>TreeMaintenance</c> (Java <c>org.compiere.apps.form</c>) → the ported <see cref="TreeMaintenance"/> (moved
/// to the Core project, namespace <c>Compiere.Apps.Forms</c>); its public fields <c>m_WindowNo</c>/<c>m_tree</c> are
/// the ported <see cref="TreeMaintenance.WindowNo"/>/<see cref="TreeMaintenance.Tree"/> properties (set/read here),
/// and the controller methods are PascalCase (<see cref="TreeMaintenance.GetTreeData"/>,
/// <see cref="TreeMaintenance.GetTreeItemData"/>, <see cref="TreeMaintenance.AddNode"/>, <see cref="TreeMaintenance.DeleteNode"/>).
/// </item>
/// <item>ZK <c>Tree</c>/<c>Treechildren</c>/<c>Treecols</c>/<c>Treecol</c>/<c>Treeitem</c> and <c>East</c>/<c>North</c>/
/// <c>Center</c>/<c>Space</c> → the ported component stand-ins; the tree's model/renderer are set by the completed
/// <see cref="SimpleTreeModel.initADTree(object?, int, int, string?)"/> (which adds the default Treecols and
/// materialises the items in the ported Tree); <c>renderItemByPath</c> rebuilds the items from the model when they are
/// stale (the ZK tree data events are not ported), so after a node removal/addition the port refreshes the tree by
/// setting the model again.</item>
/// <item><c>new Listbox(getTreeData())</c> → the ported <see cref="Component.Listbox"/> KeyNamePair[] constructor
/// (label = name, value = integer key, so <c>getSelectedItem().toKeyNamePair()</c> returns the pair).</item>
/// <item><c>m_tree = new MTree(...)</c> → <see cref="TreeMaintenance.Tree"/> = new MTree; <c>m_tree.isAllNodes()</c> →
/// <see cref="MTree.IsAllNodes"/> == "Y".</item>
/// <item><c>ListItem</c> → the controller's nested <see cref="TreeMaintenance.ListItem"/> (aliased
/// <c>TreeListItem</c>; PascalCase members Id/Name/Description/IsSummary/ImageIndicator).</item>
/// <item><c>LayoutUtils.sendDeferLayoutEvent(mainLayout, 100)</c> → the ported
/// <see cref="LayoutUtils.sendDeferLayoutEvent(object?, int)"/> (returns the script text); <c>FDialog.ask</c>,
/// <c>Msg.translate</c> → <see cref="FDialog.ask(int, object?, string?)"/> and
/// <see cref="Msg.Translate(IDictionary{string,object?}, string?)"/>.</item>
/// </list>
/// </remarks>
public class WTreeMaintenance : TreeMaintenance, IFormController
{
    private CustomForm form = new();

    private readonly Component.Borderlayout mainLayout = new();

    private readonly Component.Panel northPanel = new();

    private readonly Component.Label treeLabel = new();

    private Component.Listbox? treeField;

    private readonly Component.Button bAddAll = new();

    private readonly Component.Button bAdd = new();

    private readonly Component.Button bDelete = new();

    private readonly Component.Button bDeleteAll = new();

    private readonly Component.Checkbox cbAllNodes = new();

    private readonly Component.Label treeInfo = new();

    //
    private Component.Tree? centerTree;

    private readonly Component.Listbox centerList = new();

    /// <summary>Java <c>WTreeMaintenance()</c>: preInit, jbInit, action_loadTree and the deferred-layout event, logging
    /// failures.</summary>
    public WTreeMaintenance()
    {
        try
        {
            preInit();
            jbInit();
            action_loadTree();
            _ = LayoutUtils.sendDeferLayoutEvent(mainLayout, 100);
        }
        catch (Exception ex)
        {
            log.Log(LogLevel.Severe, "VTreeMaintenance.init", ex);
        }
    }  //  init

    /// <summary>Java private <c>preInit()</c>: the tree selector listbox (select mold, action listener, first item
    /// selected) and the tree with its onSelect listener.</summary>
    private void preInit()
    {
        treeField = new Component.Listbox(GetTreeData());
        treeField.setMold("select");
        treeField.addActionListener(this);
        treeField.setSelectedIndex(0);
        //
        centerTree = new Component.Tree();
        centerTree.addEventListener("onSelect", this);
    }  //  preInit

    /// <summary>Java private <c>jbInit()</c>: button images/tooltips/listeners, form/layout sizes and styles, labels,
    /// the north panel (tree selector, all-nodes checkbox, info label, add/delete buttons with spacers), the center tree
    /// (flex, autoscroll) and the east 45% listbox (vflex, fixed layout, onSelect listener).</summary>
    private void jbInit()
    {
        bAddAll.setSrc("images/FastBack16.png");
        bAdd.setSrc("images/StepBack16.png");
        bDelete.setSrc("images/StepForward16.png");
        bDeleteAll.setSrc("images/FastForward16.png");

        form.setWidth("99%");
        form.setHeight("100%");
        form.setStyle("position: absolute; padding: 0; margin: 0");
        form.appendChild(mainLayout);
        mainLayout.setWidth("100%");
        mainLayout.setHeight("100%");
        mainLayout.setStyle("position: absolute");

        treeLabel.setText(Msg.Translate(Env.GetCtx(), "AD_Tree_ID"));
        cbAllNodes.setEnabled(false);
        cbAllNodes.setText(Msg.Translate(Env.GetCtx(), "IsAllNodes"));
        treeInfo.setText(" ");
        bAdd.setTooltiptext("Add to Tree");
        bAddAll.setTooltiptext("Add ALL to Tree");
        bDelete.setTooltiptext("Delete from Tree");
        bDeleteAll.setTooltiptext("Delete ALL from Tree");
        bAdd.addActionListener(this);
        bAddAll.addActionListener(this);
        bDelete.addActionListener(this);
        bDeleteAll.addActionListener(this);

        var north = new Component.North();
        mainLayout.appendChild(north);
        north.appendChild(northPanel);
        north.setHeight("28px");
        //
        northPanel.appendChild(treeLabel);
        northPanel.appendChild(new Component.Space());
        northPanel.appendChild(treeField);
        northPanel.appendChild(new Component.Space());
        northPanel.appendChild(cbAllNodes);
        northPanel.appendChild(new Component.Space());
        northPanel.appendChild(treeInfo);
        northPanel.appendChild(new Component.Space());
        northPanel.appendChild(bAddAll);
        northPanel.appendChild(new Component.Space());
        northPanel.appendChild(bAdd);
        northPanel.appendChild(new Component.Space());
        northPanel.appendChild(bDelete);
        northPanel.appendChild(new Component.Space());
        northPanel.appendChild(bDeleteAll);
        //
        var center = new Component.Center();
        mainLayout.appendChild(center);
        center.appendChild(centerTree);
        center.setFlex(true);
        center.setAutoscroll(true);

        var east = new Component.East();
        mainLayout.appendChild(east);
        east.appendChild(centerList);
        east.setCollapsible(false);
        east.setSplittable(true);
        east.setWidth("45%");
        centerList.setVflex(true);
        centerList.setFixedLayout(true);
        centerList.addEventListener("onSelect", this);
    }  //  jbInit

    /// <summary>Java <c>dispose()</c>: closes the active desktop window.</summary>
    public void dispose()
    {
        if (SessionManager.getAppDesktop() is IDesktop desktop)
        {
            _ = desktop.closeActiveWindow();
        }
    }  //  dispose

    /// <summary>Java <c>onEvent(Event e)</c>: tree selector reload, add-all/add/delete/delete-all buttons, list selection
    /// and tree selection.</summary>
    public void onEvent(object? eventArg)
    {
        var zkEvent = eventArg as ZkEvent;
        var target = zkEvent?.getTarget() ?? eventArg;

        if (ReferenceEquals(target, treeField))
        {
            action_loadTree();
            _ = LayoutUtils.sendDeferLayoutEvent(mainLayout, 100);
        }
        else if (ReferenceEquals(target, bAddAll))
        {
            action_treeAddAll();
        }
        else if (ReferenceEquals(target, bAdd))
        {
            var model = centerList.getModel() as SimpleListModel;
            var i = centerList.getSelectedIndex();
            if (i >= 0 && model?.getElementAt(i) is TreeListItem item)
            {
                action_treeAdd(item);
            }
        }
        else if (ReferenceEquals(target, bDelete))
        {
            var model = centerList.getModel() as SimpleListModel;
            var i = centerList.getSelectedIndex();
            if (i >= 0 && model?.getElementAt(i) is TreeListItem item)
            {
                action_treeDelete(item);
            }
        }
        else if (ReferenceEquals(target, bDeleteAll))
        {
            action_treeDeleteAll();
        }
        else if (ReferenceEquals(target, centerList))
        {
            onListSelection(eventArg);
        }
        else if (ReferenceEquals(target, centerTree))
        {
            onTreeSelection(eventArg);
        }
    }  //  actionPerformed

    /// <summary>Java private <c>action_loadTree()</c>: loads the selected tree (resetting the list/model when the
    /// selected key is &lt;= 0), sets the all-nodes checkbox/button states, loads the tree items into a
    /// SimpleListModel (renderer + model), clears the tree model/columns/foot/children and initialises the AD tree model
    /// on the center tree.</summary>
    private void action_loadTree()
    {
        var tree = treeField!.getSelectedItem()!.toKeyNamePair();
        log.Info("Tree=" + tree);
        if (tree.Key <= 0)
        {
            var tmp = new SimpleListModel();
            centerList.setItemRenderer(tmp);
            centerList.setModel(tmp);
            return;
        }

        //  Tree
        Tree = new MTree(Env.GetCtx(), tree.Key, null);
        var allNodes = "Y".Equals(Tree.IsAllNodes);
        cbAllNodes.setSelected(allNodes);
        bAddAll.setEnabled(!allNodes);
        bAdd.setEnabled(!allNodes);
        bDelete.setEnabled(!allNodes);
        bDeleteAll.setEnabled(!allNodes);

        //  List
        var model = new SimpleListModel();
        var items = GetTreeItemData();
        foreach (var item in items)
        {
            model.addElement(item);
        }

        log.Config("#" + model.getSize());
        centerList.setItemRenderer(model);
        centerList.setModel(model);

        //  Tree
        try
        {
            centerTree!.setModel(null);
        }
        catch (Exception)
        {
        }

        if (centerTree!.getTreecols() != null)
        {
            centerTree.getTreecols()!.detach();
        }

        if (centerTree.getTreefoot() is Component.HtmlBasedComponent treefoot)
        {
            treefoot.detach();
        }

        if (centerTree.getTreechildren() != null)
        {
            centerTree.getTreechildren()!.detach();
        }

        _ = SimpleTreeModel.initADTree(centerTree, Tree.AD_Tree_ID, WindowNo, null);
    }  //  action_fillTree

    /// <summary>Java private <c>onListSelection(Event e)</c>: finds the selected list item, selects its tree item (when
    /// present) and enables the Add button only when the item is not in the tree.</summary>
    private void onListSelection(object? e)
    {
        _ = e;
        TreeListItem? selected = null;
        try
        {
            var model = centerList.getModel() as SimpleListModel;
            var i = centerList.getSelectedIndex();
            selected = model?.getElementAt(i) as TreeListItem;
        }
        catch (Exception)
        {
        }

        log.Info("Selected=" + selected);
        if (selected != null)  //  allow add if not in tree
        {
            var tm = centerTree!.getModel() as SimpleTreeModel;
            var stn = tm?.find(tm.getRoot(), selected.Id);
            if (stn != null)
            {
                var path = tm!.getPath(tm.getRoot(), stn);
                var ti = centerTree.renderItemByPath(path);
                ti?.setSelected(true);
            }

            bAdd.setEnabled(stn == null);
        }
    }  //  valueChanged

    /// <summary>Java private <c>onTreeSelection(Event e)</c>: takes the selected tree item's MTreeNode and selects the
    /// corresponding item in the center list (by node id; no item found selects -1).</summary>
    private void onTreeSelection(object? e)
    {
        _ = e;
        var ti = centerTree!.getSelectedItem();
        var stn = ti?.getValue() as SimpleTreeNode;
        var tn = stn?.Data as MTreeNode;
        if (tn == null)
        {
            return;
        }

        log.Info(tn.ToString());
        var model = centerList.getModel() as SimpleListModel;
        var size = model?.getSize() ?? 0;
        var index = -1;
        for (index = 0; index < size; index++)
        {
            if (model!.getElementAt(index) is TreeListItem item && item.Id == tn.GetNode_ID())
            {
                break;
            }
        }

        centerList.setSelectedIndex(index);
    }  //  propertyChange

    /// <summary>Java private <c>action_treeAdd(ListItem item)</c>: updates the existing tree node (name, allows-children,
    /// image indicator, nodeUpdated, tooltip of the rendered item) or adds a new MTreeNode-backed node to the model (and
    /// refreshes the tree items), then adds the node in the controller (<c>addNode</c>).</summary>
    private void action_treeAdd(TreeListItem item)
    {
        log.Info("Item=" + item);
        if (item != null)
        {
            var model = centerTree!.getModel() as SimpleTreeModel;
            var stn = model?.find(model.getRoot(), item.Id);
            if (stn != null)
            {
                var tNode = (MTreeNode)stn.Data!;
                tNode.SetName(item.Name);
                tNode.SetAllowsChildren(item.IsSummary);
                tNode.SetImageIndicator(item.ImageIndicator);
                model!.nodeUpdated(stn);
                var path = model.getPath(model.getRoot(), stn);
                var ti = centerTree.renderItemByPath(path);
                ti?.setTooltiptext(item.Description);
            }
            else
            {
                stn = new SimpleTreeNode(new MTreeNode(item.Id, 0, item.Name, item.Description, 0, item.IsSummary,
                    item.ImageIndicator, false, null), null);
                model?.addNode(stn);
                //  The ZK tree data event refresh is ported by rebuilding the items from the model.
                centerTree.setModel(model);
            }

            //  May cause Error if in tree
            AddNode(item);
        }
    }  //  action_treeAdd

    /// <summary>Java private <c>action_treeDelete(ListItem item)</c>: removes the matching node from the tree model
    /// (refreshing the tree items) and deletes it in the controller (<c>deleteNode</c>).</summary>
    private void action_treeDelete(TreeListItem item)
    {
        log.Info("Item=" + item);
        if (item != null)
        {
            var model = centerTree!.getModel() as SimpleTreeModel;
            var stn = model?.find(model.getRoot(), item.Id);
            if (stn != null)
            {
                model!.removeNode(stn);
                //  The ZK tree data event refresh is ported by rebuilding the items from the model.
                centerTree.setModel(model);
            }

            //
            DeleteNode(item);
        }
    }  //  action_treeDelete

    /// <summary>Java private <c>action_treeAddAll()</c>: adds every item of the center list to the tree.</summary>
    private void action_treeAddAll()
    {
        log.Info("");
        var model = centerList.getModel() as SimpleListModel;
        var size = model?.getSize() ?? 0;
        for (var index = 0; index < size; index++)
        {
            if (model!.getElementAt(index) is TreeListItem item)
            {
                action_treeAdd(item);
            }
        }
    }  //  action_treeAddAll

    /// <summary>Java private <c>action_treeDeleteAll()</c>: after asking "Remove all item(s) from tree?", deletes every
    /// item of the center list from the tree.</summary>
    private void action_treeDeleteAll()
    {
        log.Info("");
        //TODO: translation
        if (FDialog.ask(WindowNo, null, "Remove all item(s) from tree?"))
        {
            var model = centerList.getModel() as SimpleListModel;
            var size = model?.getSize() ?? 0;
            for (var index = 0; index < size; index++)
            {
                if (model!.getElementAt(index) is TreeListItem item)
                {
                    action_treeDelete(item);
                }
            }
        }
    }  //  action_treeDeleteAll

    /// <summary>Java <c>getForm()</c>: the container form.</summary>
    public ADForm getForm()
    {
        return form;
    }

    /// <summary><see cref="IFormController"/> explicit member (the port interface uses <c>GetForm</c>).</summary>
    ADForm? IFormController.GetForm() => form;
}  //  VTreeMaintenance
