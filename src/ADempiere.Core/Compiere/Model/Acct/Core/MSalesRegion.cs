using Adempiere.Core.Domains.Models;
using Compiere.Model.Core;
using Compiere.Util;

namespace Compiere.Model.Acct.Core;

/// <summary>
/// Sales-region dimension value, with tree-based sales-representative propagation.
/// Port of <c>org.compiere.model.MSalesRegion</c>.
/// </summary>
public class MSalesRegion : X_C_SalesRegion
{
    private static readonly CCache<int, MSalesRegion> salesRegionCacheIds = new(Table_Name, 30);
    private static readonly CCache<string, MSalesRegion> salesRegionCacheValues = new(Table_Name, 30);

    /// <summary>The sales region by id (deprecated form).</summary>
    [Obsolete("Use GetById")]
    public static MSalesRegion? Get(IDictionary<string, object?> ctx, int salesRegionId)
        => GetById(ctx, salesRegionId, null);

    /// <summary>The cached sales region by id, or <see langword="null"/>.</summary>
    public static MSalesRegion? GetById(IDictionary<string, object?> ctx, int salesRegionId, string? trxName)
    {
        if (salesRegionId <= 0)
        {
            return null;
        }

        var cached = salesRegionCacheIds.Get(salesRegionId);
        if (cached is not null && cached.GetID() > 0)
        {
            return cached;
        }

        var salesRegion = new Query(ctx, Table_Name, COLUMNNAME_C_SalesRegion_ID + "=?", trxName)
            .SetClient_ID()
            .SetParameters(salesRegionId)
            .First<MSalesRegion>();
        if (salesRegion is not null && salesRegion.GetID() > 0)
        {
            var clientId = Env.GetAD_Client_ID(ctx);
            var key = clientId + "#" + salesRegion.Value;
            salesRegionCacheValues.Put(key, salesRegion);
            salesRegionCacheIds.Put(salesRegion.GetID(), salesRegion);
        }

        return salesRegion;
    }

    /// <summary>The cached sales region by value, or <see langword="null"/>.</summary>
    public static MSalesRegion? GetByValue(IDictionary<string, object?> ctx, string? salesRegionValue,
        string? trxName)
    {
        if (salesRegionValue is null)
        {
            return null;
        }

        if (salesRegionCacheValues.Size() == 0)
        {
            GetAll(ctx, true, trxName);
        }

        var clientId = Env.GetAD_Client_ID(ctx);
        var key = clientId + "#" + salesRegionValue;
        var cached = salesRegionCacheValues.Get(key);
        if (cached is not null && cached.GetID() > 0)
        {
            return cached;
        }

        var salesRegion = new Query(ctx, Table_Name, COLUMNNAME_Value + "=?", trxName)
            .SetClient_ID()
            .SetParameters(salesRegionValue)
            .First<MSalesRegion>();

        if (salesRegion is not null && salesRegion.GetID() > 0)
        {
            salesRegionCacheValues.Put(key, salesRegion);
            salesRegionCacheIds.Put(salesRegion.GetID(), salesRegion);
        }

        return salesRegion;
    }

    /// <summary>All sales regions of the client (Java's cache condition preserved).</summary>
    public static List<MSalesRegion> GetAll(IDictionary<string, object?> ctx, bool resetCache, string? trxName)
    {
        if (resetCache || salesRegionCacheIds.Size() > 0)
        {
            var salesRegionList = new Query(Env.GetCtx(), Table_Name, null, trxName)
                .SetClient_ID()
                .SetOrderBy(COLUMNNAME_Name)
                .List<MSalesRegion>();
            foreach (var salesRegion in salesRegionList)
            {
                var clientId = Env.GetAD_Client_ID(ctx);
                var key = clientId + "#" + salesRegion.Value;
                salesRegionCacheIds.Put(salesRegion.Get_ValueAsInt(salesRegion.GetColumnIndex("C_SalesRegion_ID")),
                    salesRegion);
                salesRegionCacheValues.Put(key, salesRegion);
            }

            return salesRegionList;
        }

        return [.. salesRegionCacheIds.Values()];
    }

    /// <summary>Loads a sales region by ID.</summary>
    public MSalesRegion(IDictionary<string, object?> ctx, int cSalesRegionId, string? trxName = null)
        : base(ctx, cSalesRegionId, trxName)
    {
    }

    /// <summary>Creates a sales region from the current reader row.</summary>
    public MSalesRegion(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader,
        string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        if (AD_Org_ID != 0)
        {
            Set_ValueNoCheck("AD_Org_ID", 0);
        }

        return true;
    }

    /// <inheritdoc />
    protected override bool AfterSave(bool newRecord, bool success)
    {
        if (!success)
        {
            return success;
        }

        // Value/name change.
        if (!newRecord && (Is_ValueChanged("Value") || Is_ValueChanged("Name")))
        {
            MAccount.UpdateValueDescription(GetCtx(),
                "C_SalesRegion_ID=" + Get_ValueAsInt(GetColumnIndex("C_SalesRegion_ID")), Get_TrxName());
        }

        // Set sales representative.
        SetSalesRep(this);
        return true;
    }

    private void SetSalesRep(MSalesRegion parent)
    {
        if (parent.IsSummary != "Y")
        {
            return;
        }

        var treeId = MTree.GetDefaultTreeIdFromTableId(AD_Client_ID, Get_ValueAsInt(GetColumnIndex("AD_Table_ID")));
        const string Sql = "SELECT tn.Node_ID AS C_SalesRegion_ID "
                           + "FROM AD_Tree t "
                           + "INNER JOIN AD_TreeNode tn ON t.AD_Tree_ID = tn.AD_Tree_ID "
                           + "WHERE t.AD_Tree_ID=? "
                           + "AND tn.Parent_ID =?";
        var ids = DB.GetIDsEx(Get_TrxName(), Sql, treeId,
            parent.Get_ValueAsInt(parent.GetColumnIndex("C_SalesRegion_ID")));
        foreach (var salesRegionId in ids)
        {
            var salesRegion = new MSalesRegion(GetCtx(), salesRegionId, Get_TrxName());
            if (salesRegion.Get_ValueAsInt(salesRegion.GetColumnIndex("C_SalesRegion_ID")) != 0)
            {
                salesRegion.Set_ValueNoCheck("SalesRep_ID",
                    parent.Get_ValueAsInt(parent.GetColumnIndex("SalesRep_ID")));
                salesRegion.SaveEx();
                if (salesRegion.IsSummary == "Y")
                {
                    SetSalesRep(salesRegion);
                }
            }
        }
    }
}
