using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Tree Maintenance.
/// Line-for-line port of <c>org.compiere.process.TreeMaintenance</c> (287 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Java -&gt; C# substitutions</b> (house rules): <c>getCtx()</c>/<c>getRecord_ID()</c>/<c>get_TrxName()</c> →
/// <see cref="SvrProcess.GetCtx"/> / <see cref="SvrProcess.GetRecord_ID"/> / <see cref="SvrProcess.Get_TrxName"/>;
/// <c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>StringBuffer</c> → <see cref="StringBuilder"/>; <c>java.math.BigDecimal</c> → <see cref="decimal"/>;
/// <c>java.sql.PreparedStatement</c>/<c>ResultSet</c> →
/// <see cref="DB.PrepareStatement(string,IReadOnlyList{object?}?,string?)"/> over
/// <see cref="System.Data.Common.DbDataReader"/> (disposed with <c>using</c>, which is the Java
/// <c>finally { close() }</c>); <c>ArrayList</c> → <see cref="List{T}"/>; <c>AtomicReference&lt;Boolean&gt;</c> → a plain
/// <see cref="bool"/> local (Java uses the reference only because its lambda captures it; the C# loop is a
/// <c>foreach</c>); <c>list.stream().forEach(lambda)</c> → <c>foreach</c>;
/// <c>IllegalArgumentException</c> → <see cref="ArgumentException"/>,
/// <c>IllegalStateException</c> → <see cref="InvalidOperationException"/> (the port's house rules for those Java
/// types); <c>log.info</c>/<c>log.finer</c>/<c>log.log(Level.SEVERE, …)</c> →
/// <see cref="CLogger.Info(string)"/>/<see cref="CLogger.Finer(string)"/>/<see cref="CLogger.Log(LogLevel,string)"/>.</para>
/// <para><b>Generated-base substitutions</b>: the Java getters of the <c>AD_Tree</c> row are the generated
/// <c>PascalCase</c> properties (<c>getTreeType()</c> → <c>TreeType</c>, <c>getParent_Column_ID()</c> →
/// <c>Parent_Column_ID</c>, <c>getAD_Table_ID()</c> → <c>AD_Table_ID</c>, <c>isAllNodes()</c> → <c>IsAllNodes == "Y"</c>,
/// <c>getName()</c> → <c>Name</c>, <c>getAD_Tree_ID()</c> → <c>AD_Tree_ID</c>); <c>DB.executeUpdate(sql, trx)</c> →
/// <see cref="DB.ExecuteUpdate(string,IReadOnlyList{object?}?,string?,int)"/> with <c>parameters: null</c>;
/// <c>DB.getIDsEx</c> → <see cref="DB.GetIDsEx(string?,string,object?[])"/>; <c>addLog</c> →
/// <see cref="SvrProcess.AddLog(int,DateTime?,decimal?,string?)"/>; <c>PO.get_ValueAsInt(String)</c> (column-name
/// overload) → <c>Get_ValueAsInt(GetColumnIndex(name))</c>, because the ported <see cref="PO"/> only exposes the
/// index-based value accessor; <c>MTable.get(ctx, id|name)</c> →
/// <see cref="MTable.Get(IDictionary{string,object?},int)"/> /
/// <see cref="MTable.Get(IDictionary{string,object?},string?)"/> and <c>table.getPO(whereClause, trxName)</c> →
/// <see cref="MTable.GetPO(string?,string?)"/>.</para>
/// <para><b>Absent dependencies — <c>MTree_Node</c>/<c>MTree_NodeBP</c>/<c>MTree_NodePR</c>/<c>MTree_NodeMM</c>/
/// <c>MTree_NodeU1</c>–<c>MTree_NodeU4</c>:</b> those disk-tree-node model classes are not ported. Java instantiates
/// them with <c>new MTree_NodeX(tree, Node_ID)</c>, whose body is reproduced by <see cref="NewTreeNode"/>: the same
/// <c>setClientOrg(tree)</c>, <c>AD_Tree_ID</c>, <c>Node_ID</c>, <c>Parent_ID=0</c> and <c>SeqNo=0</c> assignments, written
/// through the public <see cref="PO.Set_ValueOfColumn"/> because the generated rows expose those key columns as
/// getter-only. The Java <c>instanceof</c>-like <c>if (nodeTableName.equals("…"))</c> chain therefore creates the
/// generated rows <see cref="X_AD_TreeNode"/>, <see cref="X_AD_TreeNodeBP"/>, <see cref="X_AD_TreeNodePR"/>,
/// <see cref="X_AD_TreeNodeMM"/>, <see cref="X_AD_TreeNodeU1"/>–<see cref="X_AD_TreeNodeU4"/>; the row that comes back
/// is a <see cref="PO"/>, exactly the Java variable's static type. <see cref="GetNodes"/> issues the same
/// <c>Query</c> Java runs, but the ported <see cref="Query.List{T}"/> needs a static row type, so the node table name
/// selects the matching generated type.</para>
/// <para><b>MTree accessors</b>: <c>tree.getNodeTableName()</c> → <see cref="MTree.GetNodeTableName"/> only, and
/// <c>tree.getSourceTableName()</c> → <see cref="MTree.GetSourceTableName"/>; both are declared nullable in the port,
/// so they are unwrapped with <c>?? string.Empty</c> before being concatenated (Java's non-null contract is documented
/// on those accessors).</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization). Java's redundant second
/// <c>try { pstmt.close(); }</c> block and the <c>sql = new StringBuilder();</c> dead assignment are dropped: the ported
/// statement is disposed by <c>using</c>, so the second close has nothing to do (the <c>log.finer(sql)</c> calls are
/// kept).</para>
/// </remarks>
public class TreeMaintenance : SvrProcess
{
    /// <summary>Tree.</summary>
    private int adTreeId;

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        var para = GetParameter();
        for (var i = 0; i < para.Length; i++)
        {
            var name = para[i].GetParameterName();
            //	Java: `if (getParameter() == null) ; else log(...)`. The empty statement is inverted here because a bare
            //	`if (x) ;` is a C# error (CS0642): only a non-null parameter is an unknown parameter.
            if (para[i].GetParameter() is not null)
            {
                log.Log(LogLevel.Severe, "prepare - Unknown Parameter: " + name);
            }
        }

        adTreeId = GetRecord_ID(); //	from Window
    } //	prepare

    /// <summary>
    /// Perform process.
    /// </summary>
    /// <returns>Message (clear text).</returns>
    protected override string? DoIt()
    {
        log.Info("AD_Tree_ID=" + adTreeId);
        if (adTreeId == 0)
        {
            throw new ArgumentException("Tree_ID = 0");
        }

        var tree = new MTree(GetCtx(), adTreeId, Get_TrxName());
        if (tree.AD_Tree_ID == 0)
        {
            throw new ArgumentException("No Tree -" + tree);
        }

        //
        if (MTree.TREETYPE_BoM == tree.TreeType)
        {
            return "BOM Trees not implemented";
        }

        return VerifyTree(tree);
    } //	doIt

    /// <summary>
    /// Verify Tree.
    /// </summary>
    /// <param name="tree">tree.</param>
    /// <returns>message.</returns>
    private string VerifyTree(MTree tree)
    {
        var nodeTableName = tree.GetNodeTableName() ?? string.Empty;
        var sourceTableName = tree.GetSourceTableName() ?? string.Empty;
        var sourceTableKey = sourceTableName + "_ID";
        var adClientId = tree.GetAD_Client_ID();
        //	int C_Element_ID = 0;

        var treeElements = new List<int>();

        if (MTree.TREETYPE_ElementValue == tree.TreeType
            || MTree.TREETYPE_User1 == tree.TreeType
            || MTree.TREETYPE_User2 == tree.TreeType
            || MTree.TREETYPE_User3 == tree.TreeType
            || MTree.TREETYPE_User4 == tree.TreeType)
        {
            var sql = "SELECT C_Element_ID FROM C_Element "
                      + "WHERE AD_Tree_ID= ?";

            var elements = DB.GetIDsEx(null, sql, tree.AD_Tree_ID);
            foreach (var i in elements)
            {
                treeElements.Add(i);
            }

            if (elements.Length <= 0)
            {
                throw new InvalidOperationException("No Account Element found");
            }
        }
        else
        {
            treeElements.Add(0);
        }

        var ok = true;

        foreach (var treeElement in treeElements)
        {
            MColumn? parentColumn = null;
            MTable? sourceTable = null;
            string[]? keyColumns = null;
            if (tree.Parent_Column_ID > 0)
            {
                parentColumn = MColumn.Get(Env.GetCtx(), tree.Parent_Column_ID);
                sourceTable = MTable.Get(Env.GetCtx(), tree.AD_Table_ID);
                keyColumns = sourceTable!.GetKeyColumns();
            }

            var c_Element_ID = treeElement;
            //	Delete unused
            var sql = new StringBuilder();
            sql.Append("DELETE ").Append(nodeTableName)
                .Append(" WHERE AD_Tree_ID=").Append(tree.AD_Tree_ID)
                .Append(" AND Node_ID NOT IN (SELECT ").Append(sourceTableKey)
                .Append(" FROM ").Append(sourceTableName)
                .Append(" st WHERE st.AD_Client_ID=").Append(adClientId);
            if (c_Element_ID > 0)
            {
                sql.Append(" AND EXISTS (SELECT 1 FROM C_Element WHERE ")
                    .Append(" C_Element_ID=").Append(c_Element_ID)
                    .Append(" AND C_Element.AD_Tree_ID = ").Append(nodeTableName)
                    .Append(".AD_Tree_ID)");
            }

            sql.Append(")");
            log.Finer(sql.ToString());
            //
            var deletes = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
            AddLog(0, null, deletes, tree.Name + " Deleted");
            if (tree.IsAllNodes == "Y")
            {
                //	Insert new
                var inserts = 0;
                sql = new StringBuilder();
                sql.Append("SELECT ").Append(sourceTableKey)
                    .Append(" FROM ").Append(sourceTableName)
                    .Append(" WHERE AD_Client_ID=").Append(adClientId);
                if (c_Element_ID > 0)
                {
                    sql.Append(" AND C_Element_ID=").Append(c_Element_ID);
                }

                sql.Append(" AND ").Append(sourceTableKey)
                    .Append("  NOT IN (SELECT Node_ID FROM ").Append(nodeTableName)
                    .Append(" WHERE AD_Tree_ID=").Append(tree.AD_Tree_ID).Append(")");
                log.Finer(sql.ToString());
                //
                try
                {
                    using var pstmt = DB.PrepareStatement(sql.ToString(), parameters: null,
                        trxName: Get_TrxName());
                    using var rs = pstmt.ExecuteReader();
                    while (rs.Read())
                    {
                        var nodeId = rs.GetInt32(0);
                        PO? node = null;
                        if (nodeTableName == "AD_TreeNode")
                        {
                            node = NewTreeNode(new X_AD_TreeNode(GetCtx(), 0, Get_TrxName()), tree, nodeId);
                        }
                        else if (nodeTableName == "AD_TreeNodeBP")
                        {
                            node = NewTreeNode(new X_AD_TreeNodeBP(GetCtx(), 0, Get_TrxName()), tree, nodeId);
                        }
                        else if (nodeTableName == "AD_TreeNodePR")
                        {
                            node = NewTreeNode(new X_AD_TreeNodePR(GetCtx(), 0, Get_TrxName()), tree, nodeId);
                        }
                        else if (nodeTableName == "AD_TreeNodeMM")
                        {
                            node = NewTreeNode(new X_AD_TreeNodeMM(GetCtx(), 0, Get_TrxName()), tree, nodeId);
                        }
                        else if (nodeTableName == "AD_TreeNodeU1")
                        {
                            node = NewTreeNode(new X_AD_TreeNodeU1(GetCtx(), 0, Get_TrxName()), tree, nodeId);
                        }
                        else if (nodeTableName == "AD_TreeNodeU2")
                        {
                            node = NewTreeNode(new X_AD_TreeNodeU2(GetCtx(), 0, Get_TrxName()), tree, nodeId);
                        }
                        else if (nodeTableName == "AD_TreeNodeU3")
                        {
                            node = NewTreeNode(new X_AD_TreeNodeU3(GetCtx(), 0, Get_TrxName()), tree, nodeId);
                        }
                        else if (nodeTableName == "AD_TreeNodeU4")
                        {
                            node = NewTreeNode(new X_AD_TreeNodeU4(GetCtx(), 0, Get_TrxName()), tree, nodeId);
                        }

                        //
                        if (node is null)
                        {
                            log.Log(LogLevel.Severe, "No Model for " + nodeTableName);
                        }
                        else
                        {
                            //FR [ 729 ]
                            if (keyColumns is not null
                                && keyColumns.Length > 0
                                && parentColumn is not null)
                            {
                                var whereClause = keyColumns[0] + "=" + node.GetID();
                                var table = MTable.Get(Env.GetCtx(), sourceTableName)!
                                    .GetPO(whereClause, node.Get_TrxName());
                                if (table!.GetID() > 0)
                                {
                                    if (node.GetID() > 0)
                                    {
                                        node.Set_ValueOfColumn("Parent_ID",
                                            table.Get_ValueAsInt(
                                                table.GetColumnIndex(parentColumn.GetColumnName())));
                                    }
                                    else
                                    {
                                        node.Set_ValueOfColumn("Parent_ID", null);
                                    }
                                }
                            }

                            if (node.Save())
                            {
                                inserts++;
                            }
                            else
                            {
                                log.Log(LogLevel.Severe, "Could not add to " + tree + " Node_ID=" + nodeId);
                            }
                        }
                    }
                }
                catch (Exception e)
                {
                    log.Log(LogLevel.Severe, "verifyTree", e);
                    ok = false;
                }

                //	Java's second try/catch only closes the statement; the `using` above already disposes it.
                //FR [ 729 ]
                if (keyColumns is not null
                    && keyColumns.Length > 0
                    && parentColumn is not null)
                {
                    var elementFilter = "";
                    if (c_Element_ID > 0)
                    {
                        elementFilter = " AND st.C_Element_ID=" + c_Element_ID;
                    }

                    var whereClause = "NOT EXISTS (SELECT 1 FROM " + sourceTableName + " st "
                                      + "WHERE " + nodeTableName + ".Node_ID = st." + keyColumns[0] + " "
                                      + "AND " + nodeTableName + ".Parent_ID = COALESCE(st."
                                      + parentColumn.GetColumnName() + ",0) "
                                      + elementFilter
                                      + ") " +
                                      "AND EXISTS (SELECT 1 FROM " + sourceTableName + " st "
                                      + "WHERE " + nodeTableName + ".Parent_ID = st." + keyColumns[0]
                                      + elementFilter + ") "
                                      + "AND AD_Tree_ID = ? ";
                    var parentNodes = GetNodes(nodeTableName, whereClause, tree.AD_Tree_ID);
                    var updated = 0;
                    foreach (var node in parentNodes)
                    {
                        whereClause = keyColumns[0] + "=" + node.GetID();
                        var table = MTable.Get(Env.GetCtx(), sourceTableName)!
                            .GetPO(whereClause, node.Get_TrxName())!;
                        if (table.GetID() > 0)
                        {
                            if (node.GetID() > 0)
                            {
                                var parentId = node.Get_ValueAsInt(node.GetColumnIndex("Parent_ID"));
                                if (parentId > 0)
                                {
                                    table.Set_ValueOfColumn(parentColumn.GetColumnName(), parentId);
                                }
                                else
                                {
                                    table.Set_ValueOfColumn(parentColumn.GetColumnName(), null);
                                }

                                table.SaveEx();
                            }
                        }

                        updated += 1;
                    }

                    AddLog(0, null, updated, tree.Name + " Updated");
                }

                AddLog(0, null, inserts, tree.Name + " Inserted");
            }
        }

        return tree.Name + (ok ? " OK" : " Error");
    } //	verifyTree

    /// <summary>
    /// Creates a disk tree-node row the way the absent <c>MTree_Node*</c> full constructors do
    /// (<c>setClientOrg(tree); setAD_Tree_ID(...); setNode_ID(...); setParent_ID(0); setSeqNo(0)</c>).
    /// </summary>
    /// <param name="node">new generated node row.</param>
    /// <param name="tree">tree.</param>
    /// <param name="nodeId">node id.</param>
    /// <returns>the prepared row.</returns>
    private static PO NewTreeNode(PO node, MTree tree, int nodeId)
    {
        node.SetClientOrg(tree);
        //	The generated rows expose the tree/node key columns as getter-only, so the Java generated setters are the
        //	public PO.Set_ValueOfColumn (never the protected Set_ValueNoCheck on another instance).
        node.Set_ValueOfColumn("AD_Tree_ID", tree.AD_Tree_ID);
        node.Set_ValueOfColumn("Node_ID", nodeId);
        node.Set_ValueOfColumn("Parent_ID", 0);
        node.Set_ValueOfColumn("SeqNo", 0);
        return node;
    }

    /// <summary>
    /// Runs Java's <c>Query … .list()</c> over the generated row type that matches the node table name.
    /// </summary>
    /// <param name="nodeTableName">node table name.</param>
    /// <param name="whereClause">where clause with one <c>?</c>.</param>
    /// <param name="treeId">tree id.</param>
    /// <returns>the node rows.</returns>
    private List<PO> GetNodes(string nodeTableName, string whereClause, int treeId)
    {
        var query = new Query(GetCtx(), nodeTableName, whereClause, Get_TrxName())
            .SetParameters(treeId);
        if (nodeTableName == "AD_TreeNode")
        {
            return [.. query.List<X_AD_TreeNode>()];
        }

        if (nodeTableName == "AD_TreeNodeBP")
        {
            return [.. query.List<X_AD_TreeNodeBP>()];
        }

        if (nodeTableName == "AD_TreeNodePR")
        {
            return [.. query.List<X_AD_TreeNodePR>()];
        }

        if (nodeTableName == "AD_TreeNodeMM")
        {
            return [.. query.List<X_AD_TreeNodeMM>()];
        }

        if (nodeTableName == "AD_TreeNodeU1")
        {
            return [.. query.List<X_AD_TreeNodeU1>()];
        }

        if (nodeTableName == "AD_TreeNodeU2")
        {
            return [.. query.List<X_AD_TreeNodeU2>()];
        }

        if (nodeTableName == "AD_TreeNodeU3")
        {
            return [.. query.List<X_AD_TreeNodeU3>()];
        }

        if (nodeTableName == "AD_TreeNodeU4")
        {
            return [.. query.List<X_AD_TreeNodeU4>()];
        }

        return [];
    }
} //	TreeMaintenence
