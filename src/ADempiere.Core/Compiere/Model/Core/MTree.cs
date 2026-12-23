using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Util;

namespace Compiere.Model.Core;

/// <summary>
/// Tree of nodes of a dictionary table (menu, organization, product, ...).
/// Port of <c>org.compiere.model.MTree</c>.
/// </summary>
/// <remarks>
/// Substitutions:
/// <list type="bullet">
/// <item>Java's <c>RowSet</c> is replaced by an in-memory list of rows with an index cursor
/// (<see cref="LoadRows"/>, <see cref="RowAbsolute"/>) — ADO.NET readers are forward-only.</item>
/// <item>The <c>io.vavr</c> <c>Try</c>/<c>Tuple4</c>/<c>ResultSetIterable</c> pipeline in <c>loadNodes</c> becomes a plain
/// reader loop with the same filter and ordering.</item>
/// <item><c>java.awt.Color</c> → <see cref="Rgb"/> (as in <see cref="MPrintColor"/>).</item>
/// <item>The <c>TREETYPE_*</c> (<c>X_AD_Tree</c>) and <c>ACTION_*</c> (<c>X_AD_Menu</c>) reference-list constants are not
/// emitted by the generator, so they are declared here with the Java values.</item>
/// </list>
/// </remarks>
public class MTree : X_AD_Tree
{
    /// <summary>Tree type: menu.</summary>
    public const string TREETYPE_Menu = "MM";

    /// <summary>Tree type: element value.</summary>
    public const string TREETYPE_ElementValue = "EV";

    /// <summary>Tree type: product.</summary>
    public const string TREETYPE_Product = "PR";

    /// <summary>Tree type: business partner.</summary>
    public const string TREETYPE_BPartner = "BP";

    /// <summary>Tree type: organization.</summary>
    public const string TREETYPE_Organization = "OO";

    /// <summary>Tree type: bill of materials.</summary>
    public const string TREETYPE_BoM = "BB";

    /// <summary>Tree type: project.</summary>
    public const string TREETYPE_Project = "PJ";

    /// <summary>Tree type: sales region.</summary>
    public const string TREETYPE_SalesRegion = "SR";

    /// <summary>Tree type: product category.</summary>
    public const string TREETYPE_ProductCategory = "PC";

    /// <summary>Tree type: campaign.</summary>
    public const string TREETYPE_Campaign = "MC";

    /// <summary>Tree type: activity.</summary>
    public const string TREETYPE_Activity = "AY";

    /// <summary>Tree type: user 1.</summary>
    public const string TREETYPE_User1 = "U1";

    /// <summary>Tree type: user 2.</summary>
    public const string TREETYPE_User2 = "U2";

    /// <summary>Tree type: user 3.</summary>
    public const string TREETYPE_User3 = "U3";

    /// <summary>Tree type: user 4.</summary>
    public const string TREETYPE_User4 = "U4";

    /// <summary>Tree type: CM container.</summary>
    public const string TREETYPE_CMContainer = "CC";

    /// <summary>Tree type: CM container stage.</summary>
    public const string TREETYPE_CMContainerStage = "CS";

    /// <summary>Tree type: CM template.</summary>
    public const string TREETYPE_CMTemplate = "CT";

    /// <summary>Tree type: CM media.</summary>
    public const string TREETYPE_CMMedia = "CM";

    /// <summary>Tree type: custom tree.</summary>
    public const string TREETYPE_CustomTree = "CU";

    /// <summary>Menu action: window (<c>X_AD_Menu.ACTION_Window</c>).</summary>
    public const string ACTION_Window = "W";

    /// <summary>Menu action: task (<c>X_AD_Menu.ACTION_Task</c>).</summary>
    public const string ACTION_Task = "T";

    /// <summary>Menu action: workflow (<c>X_AD_Menu.ACTION_WorkFlow</c>).</summary>
    public const string ACTION_WorkFlow = "F";

    /// <summary>Menu action: process (<c>X_AD_Menu.ACTION_Process</c>).</summary>
    public const string ACTION_Process = "P";

    /// <summary>Menu action: report (<c>X_AD_Menu.ACTION_Report</c>).</summary>
    public const string ACTION_Report = "R";

    /// <summary>Menu action: form (<c>X_AD_Menu.ACTION_Form</c>).</summary>
    public const string ACTION_Form = "X";

    /// <summary>Menu action: workbench (<c>X_AD_Menu.ACTION_Workbench</c>).</summary>
    public const string ACTION_Workbench = "B";

    /// <summary>Menu action: smart browse (<c>X_AD_Menu.ACTION_SmartBrowse</c>).</summary>
    public const string ACTION_SmartBrowse = "S";

    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MTree));
    private static readonly CCache<int, MTree> s_cache = new("AD_Tree", 10);
    private static readonly CCache<string, int> treeIdFromStringKey = new("AD_Tree_Table_ID", 10);

    private bool isTreeEditable;
    private readonly List<MTreeNode> treeNodes = [];
    private MTreeNode? rootNode;
    private Dictionary<int, List<int>>? nodeIdMap;
    private List<object?[]>? nodeRows;

    private static List<string>? s_TableNames;
    private static List<int>? s_TableIDs;
    private static List<int>? s_TableIDs_U1;
    private static List<int>? s_TableIDs_U2;
    private static List<int>? s_TableIDs_U3;
    private static List<int>? s_TableIDs_U4;

    private static readonly string[] TREETYPES =
    [
        TREETYPE_Activity, TREETYPE_BoM, TREETYPE_BPartner, TREETYPE_CMContainer, TREETYPE_CMMedia,
        TREETYPE_CMContainerStage, TREETYPE_CMTemplate, TREETYPE_ElementValue, TREETYPE_Campaign,
        TREETYPE_Menu, TREETYPE_Organization, TREETYPE_ProductCategory, TREETYPE_Project, TREETYPE_Product,
        TREETYPE_SalesRegion, TREETYPE_User1, TREETYPE_User2, TREETYPE_User3, TREETYPE_User4, TREETYPE_CustomTree
    ];

    private static readonly int[] TABLEIDS =
    [
        X_C_Activity.Table_ID, X_M_BOM.Table_ID, X_C_BPartner.Table_ID, X_CM_Container.Table_ID,
        X_CM_Media.Table_ID, X_CM_CStage.Table_ID, X_CM_Template.Table_ID, X_C_ElementValue.Table_ID,
        X_C_Campaign.Table_ID, X_AD_Menu.Table_ID, X_AD_Org.Table_ID, X_M_Product_Category.Table_ID,
        X_C_Project.Table_ID, X_M_Product.Table_ID, X_C_SalesRegion.Table_ID, 0, 0, 0, 0, 0
    ];

    /// <summary>Loads a tree by ID.</summary>
    public MTree(IDictionary<string, object?> ctx, int adTreeId, string? trxName = null)
        : base(ctx, adTreeId, trxName)
    {
        if (adTreeId == 0)
        {
            IsAllNodes = "Y"; // complete tree
            IsDefault = "N";
        }
    }

    /// <summary>Creates a tree from the current reader row.</summary>
    public MTree(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Creates a tree for a client.</summary>
    public MTree(MClient client, string? name, string? treeType)
        : this(client.GetCtx(), 0, client.Get_TrxName())
    {
        SetClientOrg(client);
        Name = name;
        SetTreeType(treeType);
    }

    /// <summary>Creates a named tree.</summary>
    public MTree(IDictionary<string, object?> ctx, string? name, string? treeType, string? trxName)
        : base(ctx, 0, trxName)
    {
        Name = name;
        SetTreeType(treeType);
        IsAllNodes = "Y"; // complete tree
        IsDefault = "N";
    }

    /// <summary>Loads a tree read-only/editable.</summary>
    public MTree(IDictionary<string, object?> ctx, int treeId, bool editable, string? trxName)
        : this(ctx, treeId, editable, false, trxName)
    {
    }

    /// <summary>Loads a tree with all nodes.</summary>
    public MTree(IDictionary<string, object?> ctx, int treeId, bool editable, bool allNodes, string? trxName)
        : this(ctx, treeId, editable, allNodes, null, trxName)
    {
    }

    /// <summary>Loads a tree with all nodes and an extra where clause.</summary>
    public MTree(IDictionary<string, object?> ctx, int treeId, bool editable, bool allNodes, string? whereClause,
        string? trxName)
        : this(ctx, treeId, trxName)
    {
        isTreeEditable = editable;
        var userId = allNodes ? -1 : Env.GetContextAsInt(ctx, "AD_User_ID");
        Log.Info("AD_Tree_ID=" + treeId + ", AD_User_ID=" + userId + ", Editable=" + editable);
        LoadNodes(userId, whereClause);
    }

    /// <summary>Sets the tree type and derives the table id.</summary>
    public void SetTreeType(string? treeType)
    {
        Set_ValueNoCheck("TreeType", treeType);
        SetTable_ID(treeType);
    }

    /// <summary>The table id of a tree type.</summary>
    public static int GetTableIdFromTreeType(string? treeType)
    {
        var tableId = 0;
        if (TREETYPE_Activity.Equals(treeType)) tableId = X_C_Activity.Table_ID;
        else if (TREETYPE_BPartner.Equals(treeType)) tableId = X_C_BPartner.Table_ID;
        else if (TREETYPE_Campaign.Equals(treeType)) tableId = X_C_Campaign.Table_ID;
        else if (TREETYPE_CMContainer.Equals(treeType)) tableId = X_CM_Container.Table_ID;
        else if (TREETYPE_CMContainerStage.Equals(treeType)) tableId = X_CM_CStage.Table_ID;
        else if (TREETYPE_CMMedia.Equals(treeType)) tableId = X_CM_Media.Table_ID;
        else if (TREETYPE_CMTemplate.Equals(treeType)) tableId = X_CM_Template.Table_ID;
        else if (TREETYPE_ElementValue.Equals(treeType) || TREETYPE_User1.Equals(treeType)
                 || TREETYPE_User2.Equals(treeType) || TREETYPE_User3.Equals(treeType)
                 || TREETYPE_User4.Equals(treeType)) tableId = X_C_ElementValue.Table_ID;
        else if (TREETYPE_Organization.Equals(treeType)) tableId = X_AD_Org.Table_ID;
        else if (TREETYPE_Product.Equals(treeType)) tableId = X_M_Product.Table_ID;
        else if (TREETYPE_ProductCategory.Equals(treeType)) tableId = X_M_Product_Category.Table_ID;
        else if (TREETYPE_BoM.Equals(treeType)) tableId = X_M_BOM.Table_ID;
        else if (TREETYPE_Project.Equals(treeType)) tableId = X_C_Project.Table_ID;
        else if (TREETYPE_SalesRegion.Equals(treeType)) tableId = X_C_SalesRegion.Table_ID;
        if (TREETYPE_Menu.Equals(treeType)) tableId = X_AD_Menu.Table_ID;
        return tableId;
    }

    /// <summary>The source table name of a tree type.</summary>
    public static string? GetSourceTableName(string? treeType)
    {
        if (treeType is null)
        {
            return null;
        }

        if (treeType == TREETYPE_Menu) return X_AD_Menu.Table_Name;
        if (treeType == TREETYPE_Organization) return X_AD_Org.Table_Name;
        if (treeType == TREETYPE_Product) return X_M_Product.Table_Name;
        if (treeType == TREETYPE_ProductCategory) return X_M_Product_Category.Table_Name;
        if (treeType == TREETYPE_BoM) return X_M_BOM.Table_Name;
        if (treeType == TREETYPE_BPartner) return X_C_BPartner.Table_Name;
        if (treeType == TREETYPE_Campaign) return X_C_Campaign.Table_Name;
        if (treeType == TREETYPE_Project) return X_C_Project.Table_Name;
        if (treeType == TREETYPE_Activity) return X_C_Activity.Table_Name;
        if (treeType == TREETYPE_SalesRegion) return X_C_SalesRegion.Table_Name;
        if (treeType == TREETYPE_CMContainer) return X_CM_Container.Table_Name;
        if (treeType == TREETYPE_CMContainerStage) return X_CM_CStage.Table_Name;
        if (treeType == TREETYPE_CMMedia) return X_CM_Media.Table_Name;
        if (treeType == TREETYPE_CMTemplate) return X_CM_Template.Table_Name;
        // User trees (afalcone [Bugs #1837219]).
        if (treeType is TREETYPE_ElementValue or TREETYPE_User1 or TREETYPE_User2 or TREETYPE_User3 or TREETYPE_User4)
        {
            return X_C_ElementValue.Table_Name;
        }

        return null;
    }

    /// <summary>The source table name of this tree.</summary>
    public string? GetSourceTableName()
    {
        if (TreeType == TREETYPE_CustomTree)
        {
            var tableId = Get_ValueAsInt(GetColumnIndex("AD_Table_ID"));
            if (tableId == 0)
            {
                throw new AdempiereException("@AD_Table_ID@ @NotFound@");
            }

            var table = MTable.Get(GetCtx(), tableId);
            if (table is null)
            {
                throw new AdempiereException("@AD_Table_ID@ @NotFound@");
            }

            return table.GetTableName();
        }

        return GetSourceTableName(TreeType);
    }

    /// <summary>The node table name of a table id.</summary>
    public static string? GetNodeTableName(int tableId)
    {
        var nodeTableName = tableId == 0 ? null : "AD_TreeNode";
        if (X_AD_Menu.Table_ID == tableId) nodeTableName += "MM";
        else if (X_C_BPartner.Table_ID == tableId) nodeTableName += "BP";
        else if (X_M_Product.Table_ID == tableId) nodeTableName += "PR";
        else if (X_CM_Container.Table_ID == tableId) nodeTableName += "CMC";
        else if (X_CM_CStage.Table_ID == tableId) nodeTableName += "CMS";
        else if (X_CM_Media.Table_ID == tableId) nodeTableName += "CMM";
        else if (X_CM_Template.Table_ID == tableId) nodeTableName += "CMT";
        else
        {
            // Add support to tables.
            if (s_TableIDs is null)
            {
                FillUserTables(null);
            }

            if (s_TableIDs!.Contains(tableId))
            {
                if (s_TableIDs_U1!.Contains(tableId)) nodeTableName += "U1";
                else if (s_TableIDs_U2!.Contains(tableId)) nodeTableName += "U2";
                else if (s_TableIDs_U3!.Contains(tableId)) nodeTableName += "U3";
                else if (s_TableIDs_U4!.Contains(tableId)) nodeTableName += "U4";
            }
        }

        return nodeTableName;
    }

    /// <summary>The node table name of a tree type.</summary>
    public static string GetNodeTableName(string? treeType)
    {
        var nodeTableName = "AD_TreeNode";
        if (treeType == TREETYPE_Menu) nodeTableName += "MM";
        else if (treeType == TREETYPE_BPartner) nodeTableName += "BP";
        else if (treeType == TREETYPE_Product) nodeTableName += "PR";
        else if (treeType == TREETYPE_CMContainer) nodeTableName += "CMC";
        else if (treeType == TREETYPE_CMContainerStage) nodeTableName += "CMS";
        else if (treeType == TREETYPE_CMMedia) nodeTableName += "CMM";
        else if (treeType == TREETYPE_CMTemplate) nodeTableName += "CMT";
        else if (treeType == TREETYPE_User1) nodeTableName += "U1";
        else if (treeType == TREETYPE_User2) nodeTableName += "U2";
        else if (treeType == TREETYPE_User3) nodeTableName += "U3";
        else if (treeType == TREETYPE_User4) nodeTableName += "U4";
        return nodeTableName;
    }

    private void SetTable_ID(string? treeType)
    {
        if (Get_ValueAsInt(GetColumnIndex("AD_Table_ID")) > 0)
        {
            return;
        }

        Set_ValueNoCheck("AD_Table_ID", GetTableIdFromTreeType(treeType));
    }

    /// <summary>Fills the user-table caches (Java's synchronized loader).</summary>
    private static void FillUserTables(string? trxName)
    {
        s_TableNames = [];
        s_TableIDs = [];
        s_TableIDs_U1 = [];
        s_TableIDs_U2 = [];
        s_TableIDs_U3 = [];
        s_TableIDs_U4 = [];
        //
        var withTable = MColumn.GetColumn_ID(I_AD_Tree.Table_Name, I_AD_Tree.COLUMNNAME_AD_Table_ID) > 0;
        if (!withTable)
        {
            return;
        }

        var treeArray = DB.GetKeyNamePairs("SELECT DISTINCT AD_Table_ID, TreeType FROM AD_Tree", false);
        foreach (var pair in treeArray)
        {
            var tableId = pair.Key;
            var treeType = pair.Name;
            if (tableId <= 0)
            {
                continue;
            }

            s_TableIDs.Add(tableId); // all
            if (treeType == "U1") s_TableIDs_U1.Add(tableId);
            else if (treeType == "U2") s_TableIDs_U2.Add(tableId);
            else if (treeType == "U3") s_TableIDs_U3.Add(tableId);
            else if (treeType == "U4") s_TableIDs_U4.Add(tableId);
        }

        // Not updated.
        if (s_TableIDs.Count < 3)
        {
            var xx = Get(Env.GetCtx(), 10, trxName);
            xx.UpdateTrees();
            FillUserTables(null);
        }
    }

    /// <summary>Fills the table id of all trees from the tree type.</summary>
    public void UpdateTrees()
    {
        SetAD_Table_ID();
        for (var i = 0; i < TREETYPES.Length; i++)
        {
            if (!UpdateTrees(TREETYPES[i], TABLEIDS[i]))
            {
                break;
            }
        }
    }

    private bool UpdateTrees(string treeType, int tableId)
    {
        if (tableId == 0)
        {
            return true;
        }

        const string Sql = "UPDATE AD_Tree SET AD_Table_ID=? WHERE TreeType=? AND AD_Table_ID IS NULL";
        var no = DB.ExecuteUpdateEx(Sql, [tableId, treeType], Get_TrxName());
        Log.Fine(treeType + " #" + no);
        return no >= 0;
    }

    private int SetAD_Table_ID()
    {
        var tableId = 0;
        var type = TreeType;
        if (type is null || type.StartsWith('U') || type == TREETYPE_CustomTree)
        {
            return 0;
        }

        for (var i = 0; i < TREETYPES.Length; i++)
        {
            if (type == TREETYPES[i])
            {
                tableId = TABLEIDS[i];
                break;
            }
        }

        if (tableId != 0)
        {
            Set_ValueNoCheck("AD_Table_ID", tableId);
        }

        if (tableId == 0)
        {
            Log.Warning("Did not find Table for TreeType=" + type);
        }

        return tableId;
    }

    /// <summary>Whether a table has a tree.</summary>
    public static bool HasTree(int testTableId)
    {
        foreach (var tableId in TABLEIDS)
        {
            if (tableId == testTableId)
            {
                return true;
            }
        }

        s_TableIDs ??= LoadTableIds();
        return s_TableIDs.Contains(testTableId);
    }

    private static List<int> LoadTableIds()
    {
        FillUserTables(null);
        return s_TableIDs ?? [];
    }

    /// <summary>Whether a table name has a tree.</summary>
    public static bool HasTree(string? tableName)
    {
        if (s_TableNames is null)
        {
            FillUserTables(null);
        }

        return s_TableNames!.Contains(tableName ?? "");
    }

    /// <summary>The default tree id of a table.</summary>
    public static int GetDefaultTreeIdFromTableId(int clientId, int tableId)
        => GetDefaultTreeIdFromTableId(clientId, tableId, 0);

    /// <summary>The default tree id of a table, restricted to an element.</summary>
    public static int GetDefaultTreeIdFromTableId(int clientId, int tableId, int elementId)
    {
        if (tableId <= 0)
        {
            return -1;
        }

        Log.Finer("TableId=" + tableId);
        var key = "TableId" + "|" + clientId + "|" + tableId;
        var treeId = treeIdFromStringKey.Get(key);
        var whereClause = "";
        // Valid element.
        if (elementId != 0)
        {
            whereClause = " AND EXISTS (SELECT 1 FROM C_Element ae WHERE ae.C_Element_ID="
                          + elementId + " AND tr.AD_Tree_ID=ae.AD_Tree_ID) ";
        }

        if (treeId == 0)
        {
            var sql = "SELECT tr.AD_Tree_ID "
                      + "FROM AD_Tree tr "
                      + "WHERE tr.AD_Client_ID = ? "
                      + "AND tr.AD_Table_ID = ? "
                      + "AND tr.IsActive='Y' "
                      + "AND tr.IsAllNodes='Y' "
                      + whereClause
                      + "ORDER BY tr.IsDefault DESC";
            treeId = DB.GetSQLValue(null, sql, clientId, tableId);
            if (treeId > 0)
            {
                treeIdFromStringKey.Put(key, treeId);
            }
        }

        return treeId;
    }

    /// <summary>The default tree id of a table name.</summary>
    public static int GetDefaultTreeIdFromTableName(int clientId, string? tableName)
        => GetDefaultTreeIdFromTableName(clientId, tableName, 0);

    /// <summary>The default tree id of a table name, restricted to an element.</summary>
    public static int GetDefaultTreeIdFromTableName(int clientId, string? tableName, int elementId)
    {
        if (Compiere.Util.Util.IsEmpty(tableName))
        {
            return -1;
        }

        Log.Finer("TableName=" + tableName);
        var key = "TableName|" + tableName;
        var treeId = treeIdFromStringKey.Get(key);
        var whereClause = "";
        // Valid element.
        if (elementId != 0)
        {
            whereClause = " AND EXISTS (SELECT 1 FROM C_Element ae WHERE ae.C_Element_ID="
                          + elementId + " AND tr.AD_Tree_ID=ae.AD_Tree_ID) ";
        }

        if (treeId == 0)
        {
            var sql = "SELECT tr.AD_Tree_ID "
                      + "FROM AD_Tree tr "
                      + "INNER JOIN AD_Table tb ON (tr.AD_Table_ID=tb.AD_Table_ID) "
                      + "WHERE tr.AD_Client_ID IN(0, ?) "
                      + "AND tb.TableName=? "
                      + "AND tr.IsActive='Y' "
                      + "AND tr.IsAllNodes='Y' "
                      + whereClause
                      + "ORDER BY tr.IsDefault DESC, tr.AD_Tree_ID";
            treeId = DB.GetSQLValue(null, sql, clientId, tableName);
            if (treeId > 0)
            {
                treeIdFromStringKey.Put(key, treeId);
            }
        }

        return treeId;
    }

    private void LoadNodes(int userId, string? whereClause)
    {
        var parameters = new List<object?>();
        var fromClause = GetSourceTableName();
        var sql = new System.Text.StringBuilder("SELECT tn.Node_ID,tn.Parent_ID,tn.SeqNo,tb.IsActive FROM ")
            .Append(GetNodeTableName());
        sql.Append(" tn ")
            .Append("LEFT JOIN ")
            .Append(fromClause).Append(" ON(")
            .Append(fromClause).Append('.').Append(fromClause).Append("_ID").Append(" = tn.Node_ID) ")
            .Append(" LEFT OUTER JOIN AD_TreeBar tb ON (tn.AD_Tree_ID=tb.AD_Tree_ID AND tn.Node_ID=tb.Node_ID ")
            .Append(userId != -1 ? " AND tb.AD_User_ID=? " : "").Append(") ").Append("WHERE tn.AD_Tree_ID=?");
        if (userId != -1)
        {
            parameters.Add(userId);
        }

        parameters.Add(Get_ValueAsInt(GetColumnIndex("AD_Tree_ID")));
        if (!isTreeEditable)
        {
            sql.Append(" AND tn.IsActive=?");
            parameters.Add(true);
        }

        if (!string.IsNullOrEmpty(whereClause))
        {
            sql.Append(" AND ").Append(whereClause);
        }

        // Suppress duplicated items.
        sql.Append(" GROUP BY tn.Node_ID,tn.Parent_ID,tn.SeqNo,tb.IsActive ");
        sql.Append(" ORDER BY COALESCE(tn.Parent_ID, -1), tn.SeqNo");
        Log.Finest(sql.ToString());

        // Load node details - addToTree -> getNodeDetail.
        GetNodeDetails();
        rootNode = new MTreeNode(0, 0, Name, Description, 0, true, null, false, null);
        // The node loop (Java's vavr pipeline replaced by a plain reader loop).
        try
        {
            using var statement = DB.PrepareStatement(sql.ToString(), parameters, Get_TrxName());
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                var nodeId = reader.IsDBNull(0) ? 0 : reader.GetInt32(0);
                var parentId = reader.IsDBNull(1) ? 0 : reader.GetInt32(1);
                var seqNo = reader.IsDBNull(2) ? 0 : reader.GetInt32(2);
                var onBar = !reader.IsDBNull(3);
                if (nodeId != 0 || parentId != 0)
                {
                    AddToTree(nodeId, parentId, seqNo, onBar);
                }
            }
        }
        catch (Exception throwable)
        {
            Log.Log(LogLevel.Severe, sql.ToString(), throwable);
            return;
        }
        finally
        {
            nodeRows = null;
            nodeIdMap = null;
        }

        // Done with loading - add remainder from buffer.
        if (treeNodes.Count != 0)
        {
            Log.Finest("clearing buffer - Adding to: " + rootNode);
            for (var i = 0; i < treeNodes.Count; i++)
            {
                var node = treeNodes[i];
                var parent = rootNode!.FindNode(node.GetParent_ID());
                if (parent is not null && parent.GetAllowsChildren())
                {
                    parent.Add(node);
                    var sizeBeforeCheckBuffer = treeNodes.Count;
                    CheckBuffer(node);
                    if (sizeBeforeCheckBuffer == treeNodes.Count)
                    {
                        treeNodes.RemoveAt(i);
                    }

                    i = -1; // start again with i=0
                    if (i < -1)
                    {
                        break;
                    }
                }
            }
        }

        // Nodes without parent.
        if (treeNodes.Count != 0)
        {
            Log.Severe("Nodes w/o parent - adding to root - " + treeNodes);
            for (var i = 0; i < treeNodes.Count; i++)
            {
                var node = treeNodes[i];
                rootNode!.Add(node);
                var sizeBeforeCheckBuffer = treeNodes.Count;
                CheckBuffer(node);
                if (sizeBeforeCheckBuffer == treeNodes.Count)
                {
                    treeNodes.RemoveAt(i);
                }

                i = -1;
                if (i < -1)
                {
                    break;
                }
            }

            if (treeNodes.Count != 0)
            {
                Log.Severe("Still nodes in Buffer - " + treeNodes);
            }
        }

        // Clean up.
        if (!isTreeEditable && rootNode!.GetChildCount() > 0)
        {
            TrimTree();
        }

        if (CLogMgt.IsLevelFinest() || rootNode!.GetChildCount() == 0)
        {
            Log.Fine("ChildCount=" + rootNode.GetChildCount());
        }
    }

    private void AddToTree(int nodeId, int parentId, int seqNo, bool onBar)
    {
        // Create new node.
        var child = GetNodeDetail(nodeId, parentId, seqNo, onBar);
        if (child is null)
        {
            return;
        }

        // Add to tree.
        var parent = rootNode?.FindNode(parentId);
        if (parent is not null && parent.GetAllowsChildren())
        {
            parent.Add(child);
            // See whether nodes from the buffer can be added.
            if (treeNodes.Count > 0)
            {
                CheckBuffer(child);
            }
        }
        else
        {
            treeNodes.Add(child);
        }
    }

    private void CheckBuffer(MTreeNode newNode)
    {
        // Ability to add nodes.
        if (!newNode.IsSummary() || !newNode.GetAllowsChildren())
        {
            return;
        }

        for (var i = 0; i < treeNodes.Count; i++)
        {
            var node = treeNodes[i];
            if (node.GetParent_ID() == newNode.GetNode_ID())
            {
                try
                {
                    newNode.Add(node);
                }
                catch (Exception e)
                {
                    Log.Severe("Adding " + node.Name + " to " + newNode.Name + ": " + e.Message);
                }

                treeNodes.RemoveAt(i);
                i--;
            }
        }
    }

    /// <summary>The cached tree.</summary>
    public static MTree Get(IDictionary<string, object?> ctx, int adTreeId, string? trxName)
    {
        var cached = s_cache.Get(adTreeId);
        if (cached is not null)
        {
            return cached;
        }

        var retValue = new MTree(ctx, adTreeId, trxName);
        if (retValue.GetID() != 0)
        {
            s_cache.Put(adTreeId, retValue);
        }

        return retValue;
    }

    /// <summary>The node table name of this tree.</summary>
    public string? GetNodeTableName()
    {
        var tableName = GetNodeTableName(TreeType);
        tableName ??= GetNodeTableName(Get_ValueAsInt(GetColumnIndex("AD_Table_ID")));
        return tableName;
    }

    /// <summary>The action/color SQL expression.</summary>
    public string GetActionColorName()
    {
        var tableName = GetSourceTableName();
        return "AD_Menu".Equals(tableName) ? "t.Action" : "NULL";
    }

    private void GetNodeDetails()
    {
        // SQL for node info.
        var sqlNode = new System.Text.StringBuilder();
        var sourceTable = "t";
        var fromClause = GetSourceTableName();
        var color = GetActionColorName();
        if (TreeType == TREETYPE_Menu)
        {
            var isBase = Env.IsBaseLanguage(GetCtx(), "AD_Menu");
            sourceTable = "m";
            if (isBase)
            {
                sqlNode.Append("SELECT m.AD_Menu_ID, m.Name,m.Description,m.IsSummary,m.Action, "
                               + "m.AD_Window_ID, m.AD_Process_ID, m.AD_Form_ID, m.AD_Workflow_ID, m.AD_Task_ID, m.AD_Workbench_ID "
                               + ", m.AD_Browse_ID "
                               + "FROM AD_Menu m");
            }
            else
            {
                sqlNode.Append("SELECT m.AD_Menu_ID,  t.Name,t.Description,m.IsSummary,m.Action, "
                               + "m.AD_Window_ID, m.AD_Process_ID, m.AD_Form_ID, m.AD_Workflow_ID, m.AD_Task_ID, m.AD_Workbench_ID "
                               + ", m.AD_Browse_ID "
                               + "FROM AD_Menu m "
                               + "LEFT JOIN AD_Menu_Trl t ON(t.AD_Menu_ID = m.AD_Menu_ID AND t.AD_Language='")
                    .Append(Env.GetAD_Language(GetCtx())).Append("') ");
            }

            if (!isTreeEditable)
            {
                var hasWhere = sqlNode.ToString().Contains(" WHERE ", StringComparison.Ordinal);
                sqlNode.Append(hasWhere ? " AND " : " WHERE ").Append("m.IsActive='Y' ");
            }

            // Do not show beta.
            if (MClient.Get(GetCtx()).IsUseBetaFunctions != "Y")
            {
                var hasWhere = sqlNode.ToString().Contains(" WHERE ", StringComparison.Ordinal);
                sqlNode.Append(hasWhere ? " AND " : " WHERE ");
                sqlNode.Append("(m.AD_Window_ID IS NULL OR EXISTS (SELECT 1 FROM AD_Window w WHERE m.AD_Window_ID=w.AD_Window_ID AND w.IsBetaFunctionality='N'))")
                    .Append(" AND (m.AD_Process_ID IS NULL OR EXISTS (SELECT 1 FROM AD_Process p WHERE m.AD_Process_ID=p.AD_Process_ID AND p.IsBetaFunctionality='N'))")
                    .Append(" AND (m.AD_Workflow_ID IS NULL OR EXISTS (SELECT 1 FROM AD_Workflow wf WHERE m.AD_Workflow_ID=wf.AD_Workflow_ID AND wf.IsBetaFunctionality='N'))")
                    .Append(" AND (m.AD_Form_ID IS NULL OR EXISTS (SELECT 1 FROM AD_Form f WHERE m.AD_Form_ID=f.AD_Form_ID AND f.IsBetaFunctionality='N'))")
                    .Append(" AND (m.AD_Browse_ID IS NULL OR EXISTS (SELECT 1 FROM AD_Browse b WHERE m.AD_Browse_ID=b.AD_Browse_ID AND b.IsBetaFunctionality='N'))");
            }

            // In read-only menu, show only defined forms.
            if (!isTreeEditable)
            {
                var hasWhere = sqlNode.ToString().Contains(" WHERE ", StringComparison.Ordinal);
                sqlNode.Append(hasWhere ? " AND " : " WHERE ");
                sqlNode.Append("(m.AD_Form_ID IS NULL OR EXISTS (SELECT 1 FROM AD_Form f WHERE m.AD_Form_ID=f.AD_Form_ID AND (f.Classname IS NOT NULL OR f.JSPURL IS NOT NULL)))");
            }
        }
        else if (TreeType == TREETYPE_CustomTree)
        {
            var isBase = Env.IsBaseLanguage(GetCtx(), fromClause);
            var translation = !isBase && (MTable.Get(GetCtx(), fromClause!)?.HasTranslation() ?? false);
            sourceTable = "t";
            const string RecordClause = "";
            if (!translation)
            {
                sqlNode.Append("SELECT t." + fromClause + "_ID, ")
                    .Append("COALESCE(t.Name, '') AS Name, COALESCE(t.Description, '') AS Description, t.IsSummary, " + color + " AS Action ")
                    .Append(RecordClause.Length > 0 ? ", " + RecordClause : "")
                    .Append(" FROM ").Append(fromClause).Append(" AS t ");
            }
            else
            {
                sqlNode.Append("SELECT t." + fromClause + "_ID, ")
                    .Append("COALESCE(tt.Name, t.Name, '') AS Name, COALESCE(tt.Description, t.Description, '') AS Description, t.IsSummary,  ")
                    .Append(color + " AS Action ")
                    .Append(RecordClause.Length > 0 ? ", " + RecordClause : "")
                    .Append(" FROM ").Append(fromClause).Append(" AS t ")
                    .Append(" LEFT JOIN " + fromClause + "_Trl tt ON (t. " + fromClause + "_ID = t." + fromClause + "_ID AND tt.AD_Language='")
                    .Append(Env.GetAD_Language(GetCtx())).Append("')");
            }

            if (!isTreeEditable)
            {
                var hasWhere = sqlNode.ToString().Contains(" WHERE ", StringComparison.Ordinal);
                sqlNode.Append(hasWhere ? " AND " : " WHERE ").Append("t.IsActive='Y' ");
            }
        }
        else
        {
            if (fromClause is null)
            {
                throw new ArgumentException("Unknown TreeType=" + TreeType);
            }

            sqlNode.Append("SELECT t.").Append(fromClause)
                .Append("_ID,t.Name,t.Description,t.IsSummary,").Append(color);
            if (ContainsValueColumn(fromClause))
            {
                sqlNode.Append(", t.Value"); // @Trifon
            }

            sqlNode.Append(" FROM ").Append(fromClause).Append(" t ");
            if (!isTreeEditable)
            {
                sqlNode.Append(" WHERE t.IsActive='Y'");
            }
        }

        var sql = sqlNode.ToString();
        if (!isTreeEditable) // editable = menu/etc. window
        {
            sql = MRole.GetDefault(GetCtx(), false)
                .AddAccessSQL(sql, sourceTable!, MRole.SQL_FULLYQUALIFIED, isTreeEditable);
        }

        Log.Fine(sql);
        nodeRows = LoadRowSet(sql, null);
        nodeIdMap = new Dictionary<int, List<int>>(50);
        for (var i = 0; i < nodeRows.Count; i++)
        {
            var node = Convert.ToInt32(nodeRows[i][0]);
            if (!nodeIdMap.TryGetValue(node, out var list))
            {
                list = [];
                nodeIdMap[node] = list;
            }

            list.Add(i + 1); // 1-based, as RowSet.absolute
        }
    }

    /// <summary>Whether the source table has a Value column.</summary>
    public bool ContainsValueColumn(string? sourceTableName)
    {
        var treeTable = MTable.Get(GetCtx(), sourceTableName);
        var valueColumn = treeTable?.GetColumn("Value");
        return valueColumn is not null && valueColumn.Get_ValueAsInt(valueColumn.GetColumnIndex("AD_Column_ID")) > 0;
    }

    private MTreeNode? GetNodeDetail(int nodeId, int parentId, int seqNo, bool onBar)
    {
        MTreeNode? retValue = null;
        try
        {
            var nodeList = nodeIdMap?.GetValueOrDefault(nodeId);
            var size = nodeList?.Count ?? 0;
            var i = 0;
            while (i < size)
            {
                var rowIndex = nodeList![i];
                i++;
                var row = RowAbsolute(rowIndex);
                if (row is null)
                {
                    continue;
                }

                var node = Convert.ToInt32(row[0]);
                if (nodeId != node) // search for the correct one
                {
                    continue;
                }

                // ID, Name, Description, IsSummary, Action/Color, Value // @Trifon
                var index = 1;
                var name = row[index++]?.ToString();
                var description = row[index++]?.ToString();
                var isSummary = "Y".Equals(row[index++]?.ToString());
                var actionColor = row[index++]?.ToString();
                // Menu only.
                if (TreeType == TREETYPE_Menu && !isSummary)
                {
                    var adWindowId = Convert.ToInt32(row[index++]);
                    var adProcessId = Convert.ToInt32(row[index++]);
                    var adFormId = Convert.ToInt32(row[index++]);
                    var adWorkflowId = Convert.ToInt32(row[index++]);
                    // ReSharper disable UnusedVariable
                    var adTaskId = Convert.ToInt32(row[index++]);
                    var adWorkbenchId = Convert.ToInt32(row[index++]);
                    var adBrowseId = Convert.ToInt32(row[index++]);
                    var role = MRole.GetDefault(GetCtx(), false);
                    bool? access = null;
                    if (ACTION_Window.Equals(actionColor)) access = role.GetWindowAccess(adWindowId);
                    else if (ACTION_Process.Equals(actionColor) || ACTION_Report.Equals(actionColor))
                    {
                        access = role.GetProcessAccess(adProcessId);
                    }
                    else if (ACTION_Form.Equals(actionColor)) access = role.GetFormAccess(adFormId);
                    else if (ACTION_SmartBrowse.Equals(actionColor)) access = role.GetBrowseAccess(adBrowseId);
                    else if (ACTION_WorkFlow.Equals(actionColor)) access = role.GetWorkflowAccess(adWorkflowId);
                    else if (ACTION_Task.Equals(actionColor)) access = role.GetTaskAccess(adTaskId);
                    //
                    if (access is not null || isTreeEditable) // read-only or read-write for role; menu window sees all
                    {
                        retValue = new MTreeNode(nodeId, seqNo, name, description, parentId, isSummary,
                            actionColor, onBar, null); // menu has no color
                    }
                }
                else if (TreeType == TREETYPE_CustomTree)
                {
                    retValue = new MTreeNode(nodeId, seqNo, name, description, parentId, isSummary,
                        actionColor, onBar, null); // menu has no color
                }
                else // always add
                {
                    Rgb? color = null; // action
                    if (actionColor is not null && TreeType != TREETYPE_Menu)
                    {
                        var printColor = MPrintColor.Get(GetCtx(), actionColor);
                        if (printColor is not null)
                        {
                            color = printColor.GetColor();
                        }
                    }

                    // @Trifon-begin
                    if (TreeType == TREETYPE_ElementValue)
                    {
                        var value = row[index]?.ToString();
                        name = value + " - " + name;
                    }

                    retValue = new MTreeNode(nodeId, seqNo, name, description, parentId, isSummary,
                        null, onBar, color); // no action
                }
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "", e);
        }

        return retValue;
    }

    /// <summary>Removes empty summary nodes.</summary>
    public void TrimTree()
    {
        var needsTrim = rootNode is not null;
        while (needsTrim)
        {
            needsTrim = false;
            var enumeration = rootNode!.PreorderEnumeration();
            foreach (var nd in enumeration)
            {
                if (nd.IsSummary() && nd.GetChildCount() == 0)
                {
                    nd.RemoveFromParent();
                    needsTrim = true;
                }
            }
        }
    }

    /// <summary>Prints the tree to the console (diagnostics).</summary>
    private void DumpTree()
    {
        var count = 0;
        foreach (var nd in rootNode!.PreorderEnumeration())
        {
            var sb = new System.Text.StringBuilder();
            for (var i = 0; i < nd.GetLevel(); i++)
            {
                sb.Append(' ');
            }

            sb.Append("ID=").Append(nd.GetNode_ID())
                .Append(", SeqNo=").Append(nd.GetSeqNo())
                .Append(' ').Append(nd.Name);
            Console.WriteLine(sb.ToString());
            count++;
        }
    }

    /// <summary>The root node.</summary>
    public MTreeNode? GetRoot() => rootNode;

    /// <summary>Whether this is the menu tree.</summary>
    public bool IsMenu() => TREETYPE_Menu == TreeType;

    /// <summary>Whether this is the product tree.</summary>
    public bool IsProduct() => TREETYPE_Product == TreeType;

    /// <summary>Whether this is the business-partner tree.</summary>
    public bool IsBPartner() => TREETYPE_BPartner == TreeType;

    /// <inheritdoc />
    public override string ToString()
        => "MTree[" + "AD_Tree_ID=" + Get_ValueAsInt(GetColumnIndex("AD_Tree_ID"))
           + ", Name=" + Name
           + "]";

    /// <summary>Loads all rows of a SQL statement into memory (RowSet substitute).</summary>
    private List<object?[]> LoadRowSet(string sql, IReadOnlyList<object?>? parameters)
    {
        var rows = new List<object?[]>();
        using var statement = DB.PrepareStatement(sql, parameters, Get_TrxName());
        using var reader = statement.ExecuteReader();
        while (reader.Read())
        {
            var values = new object?[reader.FieldCount];
            for (var i = 0; i < reader.FieldCount; i++)
            {
                values[i] = reader.IsDBNull(i) ? null : reader.GetValue(i);
            }

            rows.Add(values);
        }

        return rows;
    }

    /// <summary>Returns the row at a 1-based index (RowSet substitute).</summary>
    private object?[]? RowAbsolute(int oneBasedIndex)
        => nodeRows is null || oneBasedIndex < 1 || oneBasedIndex > nodeRows.Count
            ? null
            : nodeRows[oneBasedIndex - 1];
}
