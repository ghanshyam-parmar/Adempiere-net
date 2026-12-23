using Adempiere.Core.Domains.Models;
using Compiere.Model.Core;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Reporting hierarchy (which tree to use per dimension).
/// Port of <c>org.compiere.model.MHierarchy</c>.
/// </summary>
public class MHierarchy : X_PA_Hierarchy
{
    private static readonly CCache<int, MHierarchy> s_cache = new("PA_Hierarchy_ID", 20);
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MHierarchy));

    /// <summary>The cached hierarchy.</summary>
    public static MHierarchy Get(IDictionary<string, object?> ctx, int paHierarchyId)
    {
        var cached = s_cache.Get(paHierarchyId);
        if (cached is not null)
        {
            return cached;
        }

        var retValue = new MHierarchy(ctx, paHierarchyId, null);
        if (retValue.GetID() != 0)
        {
            s_cache.Put(paHierarchyId, retValue);
        }

        return retValue;
    }

    /// <summary>Loads a hierarchy by ID.</summary>
    public MHierarchy(IDictionary<string, object?> ctx, int paHierarchyId, string? trxName = null)
        : base(ctx, paHierarchyId, trxName)
    {
    }

    /// <summary>Creates a hierarchy from the current reader row.</summary>
    public MHierarchy(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>The tree id of a dimension.</summary>
    public int GetAD_Tree_ID(string? treeType)
    {
        if (MTree.TREETYPE_Activity == treeType) return AD_Tree_Activity_ID;
        if (MTree.TREETYPE_BPartner == treeType) return AD_Tree_BPartner_ID;
        if (MTree.TREETYPE_Campaign == treeType) return AD_Tree_Campaign_ID;
        if (MTree.TREETYPE_ElementValue == treeType) return AD_Tree_Account_ID;
        if (MTree.TREETYPE_Organization == treeType) return AD_Tree_Org_ID;
        if (MTree.TREETYPE_Product == treeType) return AD_Tree_Product_ID;
        if (MTree.TREETYPE_Project == treeType) return AD_Tree_Project_ID;
        if (MTree.TREETYPE_SalesRegion == treeType) return AD_Tree_SalesRegion_ID;
        //
        Log.Warning("Not supported: " + treeType);
        return 0;
    }
}
