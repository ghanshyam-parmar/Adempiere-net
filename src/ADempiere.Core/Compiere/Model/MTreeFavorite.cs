using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model.Core;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// User's favourite tree (menu shortcuts).
/// Port of <c>org.compiere.model.MTreeFavorite</c>.
/// </summary>
public class MTreeFavorite : X_AD_Tree_Favorite
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MTreeFavorite));
    private MTreeNode? mroot;
    private readonly List<MTreeNode> m_buffer = [];

    /// <summary>Creates the favourite tree from the current reader row.</summary>
    public MTreeFavorite(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader,
        string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Loads the favourite tree by ID.</summary>
    public MTreeFavorite(IDictionary<string, object?> ctx, int adTreeFavoriteId, string? trxName = null)
        : base(ctx, adTreeFavoriteId, trxName)
    {
        if (adTreeFavoriteId != 0)
        {
            LoadNode(adTreeFavoriteId);
        }
    }

    /// <summary>The tree id of a role/user/client favourite.</summary>
    public int GetTreeID(int roleId, int userId, int clientId)
    {
        const string Query = "SELECT ad_tree_favorite_id FROM ad_tree_favorite  WHERE ad_role_id = ? AND ad_user_id = ? AND ad_client_id = ?";
        object?[] parameters = [roleId, userId, clientId];
        return DB.GetSQLValue(null, Query, parameters);
    }

    /// <summary>The root node.</summary>
    public MTreeNode? GetRoot() => mroot;

    /// <summary>Loads the favourite nodes.</summary>
    public void LoadNode(int adTreeFavoriteId)
    {
        var displayQuery = "SELECT fn.ad_tree_favorite_node_id, fn.parent_id, fn.seqno, fn.nodename,  fn.issummary, fn.ad_menu_id, iscollapsible,"
                           + " coalesce(t.name, m.name) as menuTrl "
                           + " FROM ad_tree_favorite_node fn  "
                           + " LEFT JOIN AD_Menu m on (m.AD_Menu_ID = fn.ad_menu_ID)"
                           + " LEFT JOIN AD_Menu_Trl t ON(t.AD_Menu_ID = fn.AD_Menu_ID AND t.AD_Language='"
                           + Env.GetAD_Language(GetCtx()) + "')"
                           + " WHERE ad_tree_favorite_id = ? "
                           + " ORDER BY COALESCE(parent_id,-1), seqno, nodename";
        try
        {
            using var statement = DB.PrepareStatement(displayQuery, [adTreeFavoriteId], Get_TrxName());
            using var reader = statement.ExecuteReader();
            mroot = new MTreeNode(0, 0, "User Favourite Root", "User Favourite Root", 0, true, 0, null, false);

            while (reader.Read())
            {
                var nodeId = reader.GetInt32(0);
                var parentId = reader.GetInt32(1);
                var seqno = reader.GetInt32(2);
                var name = reader.GetString(3);
                var isSummary = reader.GetString(4) == "Y";
                var isCollapsible = reader.GetString(6) == "Y";
                string? img = null;
                var menuId = 0;
                if (!isSummary)
                {
                    menuId = reader.GetInt32(5);
                    var mMenu = new MMenu(Env.GetCtx(), menuId, null);
                    if (Env.GetLanguage(Env.GetCtx()).IsBaseLanguage())
                    {
                        name = mMenu.Name ?? "";
                    }
                    else
                    {
                        name = reader.GetString(7);
                    }

                    img = mMenu.Action;
                }

                if (adTreeFavoriteId == 0 && (parentId == 0 || nodeId == 0))
                {
                    // no-op (upstream empty branch)
                }
                else
                {
                    AddToTree(nodeId, parentId, seqno, name, isSummary, menuId, img, isCollapsible);
                }
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, displayQuery, e);
            throw new AdempiereException(e);
        }
    }

    private void AddToTree(int favNodeId, int parentId, int seqno, string? name, bool isSummary, int menuId,
        string? img, bool isCollapsible)
    {
        var child = new MTreeNode(favNodeId, seqno, name, name, parentId, isSummary, menuId, img, isCollapsible);

        MTreeNode? parent = null;
        if (mroot is not null)
        {
            parent = mroot.FindNode(parentId);
        }

        // Parent found.
        if (parent is not null && parent.GetAllowsChildren())
        {
            parent.Add(child);
            if (m_buffer.Count > 0)
            {
                CheckBuffer(child);
            }
        }
        else
        {
            m_buffer.Add(child);
        }
    }

    private void CheckBuffer(MTreeNode child)
    {
        // Ability to add nodes.
        if (!child.IsSummary() || !child.GetAllowsChildren())
        {
            return;
        }

        for (var i = 0; i < m_buffer.Count; i++)
        {
            var node = m_buffer[i];
            if (node.GetParent_ID() == child.GetParent_ID() || node.GetParent_ID() == child.GetNode_ID())
            {
                try
                {
                    child.Add(node);
                }
                catch (Exception e)
                {
                    Log.Log(LogLevel.Severe, "Adding node " + node.GetNode_ID() + " to " + child.GetNode_ID() + ": " + e.Message);
                }

                m_buffer.RemoveAt(i);
                i--;
            }
        }
    }

    /// <summary>Whether a menu is already present under a parent.</summary>
    public bool IsMenuAvailable(int mId, int parentId, int treeFavoriteId)
    {
        const string Query = "SELECT ad_menu_id FROM ad_tree_favorite_node "
                             + " WHERE ad_tree_favorite_id = ? AND parent_id = ? AND ad_menu_id IS NOT NULL";
        var flag = false;
        try
        {
            using var statement = DB.PrepareStatement(Query, [treeFavoriteId, parentId]);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                if (reader.GetInt32(0) == mId)
                {
                    flag = true;
                }
            }
        }
        catch (Exception e)
        {
            throw new AdempiereException(e);
        }

        return flag;
    }
}
