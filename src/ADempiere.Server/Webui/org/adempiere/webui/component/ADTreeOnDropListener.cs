using System.Text;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Util;
using org.adempiere.webui.@event;
using org.adempiere.webui.window;
using org.zkoss.zk.ui.@event;
using ZkEvent = org.adempiere.webui.@event.ZkEvent;

namespace org.adempiere.webui.component;

/// <summary>
/// Port of <c>org.adempiere.webui.component.ADTreeOnDropListener</c> (Java 263 lines): the tree drop listener. On a
/// drop event between two tree rows it moves the dragged node to the target node: dropping on a non-summary node moves
/// the node after the target; dropping on a summary node shows the "insert.after"/"move.into" menu popup at the target
/// row. The move removes the node from its old parent, inserts it at the new position in the model, selects the moved
/// item, sends the tree onSelect event and persists the new order: it updates the parent column rows of the moved
/// node's table (when the tree has a Parent_Column_ID), rewrites Parent_ID/SeqNo/Updated of the old parent's children,
/// and does the same for the new parent's children when the parent changed; the whole update runs in an ADTree
/// transaction and reports "TreeUpdateError" through FDialog on failure.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item>The ported <see cref="Tree"/> renderer takes the node path as <c>int[]</c> (<see cref="Tree.renderItemByPath(int[])"/>)
/// and <see cref="Tree.setSelectedItem(Treeitem?)"/> records the selection; the browser rendering is not ported.</item>
/// <item><see cref="DropEvent"/> is the ported stand-in carrying the dragged/target components; the rows are
/// <see cref="Treerow"/> children of their <see cref="Treeitem"/> and the values are <see cref="SimpleTreeNode"/>
/// instances holding the <see cref="MTreeNode"/> data.</item>
/// <item><c>SimpleTreeNode.getChildAt(i)</c>/<c>getChildCount()</c> are the port helpers on the node (the ported
/// model keeps the children in a list); the Java <c>MTreeNode.getChildAt(i)</c> loop becomes
/// <see cref="SimpleTreeNode.getChildAt"/> over the simple-tree children (the ported MTreeNode has no child-at
/// accessor).</item>
/// <item><c>MTable.getPO(whereClause, trx.getTrxName())</c> → <see cref="MTable.GetPO(string, string?)"/>;
/// <c>PO.get_ID()</c> → <see cref="PO.GetID"/>; <c>table.set_ValueOfColumn</c> →
/// <see cref="PO.Set_ValueOfColumn"/>; <c>table.saveEx()</c> → <see cref="PO.SaveEx()"/>; <c>trx.getTrxName()</c> →
/// <see cref="Trx.TrxName"/>; <c>DB.executeUpdate(sql, trxName)</c> →
/// <see cref="DB.ExecuteUpdate(string, IReadOnlyList{object?}?, string?, int)"/>.</item>
/// <item><c>MTree.getParent_Column_ID()/getAD_Table_ID()/getAD_Tree_ID()/getNodeTableName()</c> are the generated
/// <see cref="MTree.Parent_Column_ID"/>/<see cref="MTree.AD_Table_ID"/>/<see cref="MTree.AD_Tree_ID"/> and
/// <see cref="MTree.GetNodeTableName()"/>; <c>MColumn.get</c> → <see cref="MColumn.Get"/>; <c>MTable.get</c> →
/// <see cref="MTable.Get(IDictionary{string, object?}, int)"/>; <c>MTable.getTableName</c> →
/// <see cref="MTable.GetTableName"/>; <c>MTable.getKeyColumns</c> → <see cref="MTable.GetKeyColumns"/>.</item>
/// <item><c>Menupopup</c> is the ported stand-in (<see cref="Menupopup"/>) recording the opened target; the
/// <see cref="Menuitem"/> carries the value ("InsertAfter"/"MoveInto") and the click listener.</item>
/// </list>
/// </remarks>
public class ADTreeOnDropListener
{
    /// <summary>The tree (Java <c>tree</c>).</summary>
    private readonly Tree? tree;

    /// <summary>The tree model (Java <c>treeModel</c>).</summary>
    private readonly SimpleTreeModel? treeModel;

    /// <summary>The MTree (Java <c>mTree</c>).</summary>
    private readonly MTree? mTree;

    /// <summary>The window number (Java <c>windowNo</c>).</summary>
    public int windowNo { get; }

    /// <summary>Logger (Java static logger).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(ADTreeOnDropListener));

    /// <summary>The tree (Java ZK Tree; compatibility property).</summary>
    public object? Tree => tree;

    /// <summary>The tree model (compatibility property).</summary>
    public SimpleTreeModel? Model => treeModel;

    /// <summary>The MTree (compatibility property).</summary>
    public MTree? MTree => mTree;

    /// <summary>Java ctor <c>ADTreeOnDropListener(Tree, SimpleTreeModel, MTree, int)</c>.</summary>
    public ADTreeOnDropListener(object? tree, SimpleTreeModel model, MTree mTree, int windowNo)
    {
        this.tree = tree as Tree;
        treeModel = model;
        this.mTree = mTree;
        this.windowNo = windowNo;
    }

    /// <summary>Java <c>onEvent(Event event)</c>: a drop between different rows moves the dragged node to the target
    /// node.</summary>
    public void onEvent(object? eventArg)
    {
        if (eventArg is DropEvent de)
        {
            log.Fine("Source=" + de.getDragged() + " Target=" + de.getTarget());
            if (!ReferenceEquals(de.getDragged(), de.getTarget()))
            {
                Treeitem? src = (de.getDragged() as Treerow)?.getParent();
                Treeitem? target = (de.getTarget() as Treerow)?.getParent();
                if (src != null && target != null)
                {
                    moveNode(src.getValue() as SimpleTreeNode, target.getValue() as SimpleTreeNode);
                }
            }
        }
    }

    /// <summary>Java <c>moveNode(SimpleTreeNode movingNode, SimpleTreeNode toNode)</c>: moves the node after a
    /// non-summary target, or opens the insert-after/move-into menu for a summary target.</summary>
    private void moveNode(SimpleTreeNode? movingNode, SimpleTreeNode? toNode)
    {
        if (movingNode == null || toNode == null)
        {
            return;
        }

        log.Info(movingNode + " to " + toNode);

        if (ReferenceEquals(movingNode, toNode))
        {
            return;
        }

        MTreeNode? toMNode = toNode.Data as MTreeNode;
        if (toMNode == null)
        {
            return;
        }

        if (!toMNode.IsSummary()) //	drop on a child node
        {
            moveNode(movingNode, toNode, false);
        }
        else //	drop on a summary node
        {
            //	prompt user to select insert after or drop into the summary node
            int[]? path = treeModel?.getPath(treeModel.getRoot(), toNode);
            Treeitem? toItem = tree?.renderItemByPath(path);

            tree?.setSelectedItem(toItem);

            var listener = new MenuListener(this, movingNode, toNode);

            var popup = new Menupopup();
            var menuItem = new Menuitem(Msg.Translate(Env.GetCtx(), "insert.after"));
            menuItem.setValue("InsertAfter");
            menuItem.setParent(popup);
            menuItem.addEventListener(Events.ON_CLICK, listener);

            menuItem = new Menuitem(Msg.Translate(Env.GetCtx(), "move.into"));
            menuItem.setValue("MoveInto");
            menuItem.setParent(popup);
            menuItem.addEventListener(Events.ON_CLICK, listener);

            popup.setPage(tree?.getPage());
            popup.open(toItem?.getTreerow());
        }
    }

    /// <summary>Java <c>moveNode(SimpleTreeNode movingNode, SimpleTreeNode toNode, boolean moveInto)</c>: moves the
    /// node in the model, selects it, sends the tree onSelect event, and persists the old (and new) parent order.</summary>
    private void moveNode(SimpleTreeNode? movingNode, SimpleTreeNode? toNode, bool moveInto)
    {
        if (movingNode == null || toNode == null)
        {
            return;
        }

        SimpleTreeNode? newParent;
        int index;

        //	FR [ 729 ]
        MColumn? parentColumn = null;
        MTable? treeTable = null;
        string[]? keyColumns = null;

        if (mTree != null && mTree.Parent_Column_ID != 0)
        {
            parentColumn = MColumn.Get(Env.GetCtx(), mTree.Parent_Column_ID);
        }

        if (mTree != null)
        {
            treeTable = MTable.Get(Env.GetCtx(), mTree.AD_Table_ID);
        }

        if (treeTable != null && treeTable.GetID() != 0)
        {
            keyColumns = treeTable.GetKeyColumns();
        }

        //	remove
        SimpleTreeNode? oldParent = treeModel?.getParent(movingNode);
        treeModel?.removeNode(movingNode);

        //	get new index
        if (!moveInto)
        {
            newParent = treeModel?.getParent(toNode);
            index = (newParent?.Children.IndexOf(toNode) ?? -1) + 1; //	the next node
        }
        else //	drop on a summary node
        {
            newParent = toNode;
            index = 0; //	the first node
        }

        //	insert
        if (newParent != null)
        {
            treeModel?.addNode(newParent, movingNode, index);
        }

        int[]? path = treeModel?.getPath(treeModel.getRoot(), movingNode);
        Treeitem? movingItem = tree?.renderItemByPath(path);
        tree?.setSelectedItem(movingItem);
        if (tree != null)
        {
            Events.sendEvent(tree, new Event(Events.ON_SELECT, tree));
        }

        //	***	Save changes to disk
        Trx? trx = Trx.Get(Trx.CreateTrxName("ADTree"), true);
        int no = 0;
        try
        {
            MTreeNode? oldMParent = oldParent?.Data as MTreeNode;
            if (oldParent != null && oldMParent != null)
            {
                for (int i = 0; i < oldParent.getChildCount(); i++)
                {
                    SimpleTreeNode? nd = oldParent.getChildAt(i);
                    MTreeNode? md = nd?.Data as MTreeNode;
                    if (md == null)
                    {
                        continue;
                    }

                    if (parentColumn != null && keyColumns != null && mTree != null)
                    {
                        if (keyColumns.Length > 0)
                        {
                            string whereClause = keyColumns[0] + "=" + md.GetNode_ID();
                            var table = MTable.Get(Env.GetCtx(), MTable.GetTableName(Env.GetCtx(), mTree.AD_Table_ID))
                                ?.GetPO(whereClause, trx?.TrxName);
                            if (table != null && table.GetID() > 0)
                            {
                                if (oldMParent.GetNode_ID() > 0)
                                {
                                    table.Set_ValueOfColumn(parentColumn.GetColumnName(), oldMParent.GetNode_ID());
                                }
                                else
                                {
                                    table.Set_ValueOfColumn(parentColumn.GetColumnName(), null);
                                }

                                table.SaveEx();
                            }
                        }
                    }

                    var sql = new StringBuilder("UPDATE ");
                    sql.Append(mTree?.GetNodeTableName())
                        .Append(" SET Parent_ID=").Append(oldMParent.GetNode_ID())
                        .Append(", SeqNo=").Append(i)
                        .Append(", Updated=SysDate")
                        .Append(" WHERE AD_Tree_ID=").Append(mTree?.AD_Tree_ID)
                        .Append(" AND Node_ID=").Append(md.GetNode_ID());
                    log.Fine(sql.ToString());
                    no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trx?.TrxName);
                }
            }

            if (!ReferenceEquals(oldParent, newParent) && newParent != null)
            {
                MTreeNode? newMParent = newParent.Data as MTreeNode;
                if (newMParent != null)
                {
                    for (int i = 0; i < newParent.getChildCount(); i++)
                    {
                        SimpleTreeNode? nd = newParent.getChildAt(i);
                        MTreeNode? md = nd?.Data as MTreeNode;
                        if (md == null)
                        {
                            continue;
                        }

                        if (parentColumn != null && keyColumns != null && mTree != null)
                        {
                            if (keyColumns.Length > 0)
                            {
                                string whereClause = keyColumns[0] + "=" + md.GetNode_ID();
                                var table = MTable.Get(Env.GetCtx(), MTable.GetTableName(Env.GetCtx(), mTree.AD_Table_ID))
                                    ?.GetPO(whereClause, trx?.TrxName);
                                if (table != null && table.GetID() > 0)
                                {
                                    if (newMParent.GetNode_ID() > 0)
                                    {
                                        table.Set_ValueOfColumn(parentColumn.GetColumnName(), newMParent.GetNode_ID());
                                    }
                                    else
                                    {
                                        table.Set_ValueOfColumn(parentColumn.GetColumnName(), null);
                                    }

                                    table.SaveEx();
                                }
                            }
                        }

                        var sql = new StringBuilder("UPDATE ");
                        sql.Append(mTree?.GetNodeTableName())
                            .Append(" SET Parent_ID=").Append(newMParent.GetNode_ID())
                            .Append(", SeqNo=").Append(i)
                            .Append(", Updated=SysDate")
                            .Append(" WHERE AD_Tree_ID=").Append(mTree?.AD_Tree_ID)
                            .Append(" AND Node_ID=").Append(md.GetNode_ID());
                        log.Fine(sql.ToString());
                        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trx?.TrxName);
                    }
                }
            }

            //	COMMIT          *********************
            trx?.Commit(true);
        }
        catch (Exception e)
        {
            trx?.Rollback();
            FDialog.error(windowNo, tree, "TreeUpdateError", e.Message);
        }

        trx?.Close();
    }

    /// <summary>Java inner class <c>MenuListener</c>: handles the insert-after/move-into menu item clicks.</summary>
    private sealed class MenuListener
    {
        private readonly ADTreeOnDropListener owner;
        private readonly SimpleTreeNode? movingNode;
        private readonly SimpleTreeNode? toNode;

        /// <summary>Java ctor.</summary>
        public MenuListener(ADTreeOnDropListener owner, SimpleTreeNode? movingNode, SimpleTreeNode? toNode)
        {
            this.owner = owner;
            this.movingNode = movingNode;
            this.toNode = toNode;
        }

        /// <summary>Java <c>onEvent(Event event)</c>: on a click on a menu item, moves after or into the target.</summary>
        public void onEvent(object? eventArg)
        {
            string? name = null;
            object? target = null;
            if (eventArg is ZkEvent zkEvent)
            {
                name = zkEvent.getName();
                target = zkEvent.getTarget();
            }
            else if (eventArg is Event zkUiEvent)
            {
                name = zkUiEvent.getName();
                target = zkUiEvent.getTarget();
            }
            else if (eventArg is string eventName)
            {
                name = eventName;
                target = eventArg;
            }

            if (Events.ON_CLICK.Equals(name))
            {
                Menuitem? menuItem = target as Menuitem;
                if (menuItem == null)
                {
                    return;
                }

                if ("InsertAfter".Equals(menuItem.getValue()))
                {
                    owner.moveNode(movingNode, toNode, false);
                }
                else if ("MoveInto".Equals(menuItem.getValue()))
                {
                    owner.moveNode(movingNode, toNode, true);
                }
            }
        }
    }
}
