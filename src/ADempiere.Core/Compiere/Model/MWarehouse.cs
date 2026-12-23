using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Warehouse, its locators and its accounting.
/// Port of <c>org.compiere.model.MWarehouse</c>.
/// </summary>
public class MWarehouse : X_M_Warehouse
{
    private static readonly CCache<int, MWarehouse> s_cache = new("M_Warehouse", 50);
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MWarehouse));

    private MLocator[]? m_locators;

    /// <summary>The cached warehouse, or <see langword="null"/>.</summary>
    public static MWarehouse? Get(IDictionary<string, object?> ctx, int mWarehouseId)
        => Get(ctx, mWarehouseId, null);

    /// <summary>The cached warehouse, or <see langword="null"/>.</summary>
    public static MWarehouse? Get(IDictionary<string, object?> ctx, int mWarehouseId, string? trxName)
    {
        var cached = s_cache.Get(mWarehouseId);
        if (cached is not null)
        {
            return cached;
        }

        //
        var retValue = new MWarehouse(ctx, mWarehouseId, trxName);
        s_cache.Put(mWarehouseId, retValue);
        return retValue;
    }

    /// <summary>The warehouses of an organization, ordered by id.</summary>
    public static MWarehouse[] GetForOrg(IDictionary<string, object?> ctx, int adOrgId)
    {
        const string WhereClause = "AD_Org_ID=?";
        var list = new Query(ctx, Table_Name, WhereClause, null)
            .SetParameters(adOrgId)
            .SetOnlyActiveRecords(true)
            .SetOrderBy(COLUMNNAME_M_Warehouse_ID)
            .List<MWarehouse>();
        return [.. list];
    }

    /// <summary>The in-transit warehouses of an organization, ordered by id.</summary>
    public static MWarehouse[] GetInTransitForOrg(IDictionary<string, object?> ctx, int adOrgId)
    {
        const string WhereClause = "IsInTransit=? AND AD_Org_ID=?";
        var list = new Query(ctx, Table_Name, WhereClause, null)
            .SetParameters("Y", adOrgId)
            .SetOnlyActiveRecords(true)
            .SetOrderBy(COLUMNNAME_M_Warehouse_ID)
            .List<MWarehouse>();
        return [.. list];
    }

    /// <summary>Loads a warehouse by ID.</summary>
    public MWarehouse(IDictionary<string, object?> ctx, int mWarehouseId, string? trxName = null)
        : base(ctx, mWarehouseId, trxName)
    {
        if (mWarehouseId == 0)
        {
            Separator = "*"; // *
        }
    }

    /// <summary>Creates a warehouse from the current reader row.</summary>
    public MWarehouse(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Creates a warehouse from an organization.</summary>
    public MWarehouse(MOrg org)
        : this(org.GetCtx(), 0, org.Get_TrxName())
    {
        SetClientOrg(org);
        Value = org.Value;
        Name = org.Name;
        var info = org.GetInfo();
        if (info is not null)
        {
            Set_ValueNoCheck("C_Location_ID", info.Get_ValueAsInt(info.GetColumnIndex("C_Location_ID")));
        }
    }

    /// <summary>The locators of the warehouse, ordered by X,Y,Z.</summary>
    public MLocator[] GetLocators(bool reload)
    {
        if (!reload && m_locators is not null)
        {
            return m_locators;
        }

        //
        const string WhereClause = "M_Warehouse_ID=?";
        var list = new Query(GetCtx(), I_M_Locator.Table_Name, WhereClause, null)
            .SetParameters(Get_ValueAsInt(GetColumnIndex("M_Warehouse_ID")))
            .SetOnlyActiveRecords(true)
            .SetOrderBy("X,Y,Z")
            .List<MLocator>();
        m_locators = [.. list];
        return m_locators;
    }

    /// <summary>The default locator (created when missing).</summary>
    public MLocator GetDefaultLocator()
    {
        var locators = GetLocators(false);
        foreach (var locator in locators)
        {
            if (locator.IsDefault == "Y" && locator.IsActive == "Y")
            {
                return locator;
            }
        }

        // No default - first one.
        if (locators.Length > 0)
        {
            Log.Warning("No default locator for " + Name);
            return locators[0];
        }

        // No locator - create one.
        var loc = new MLocator(this, "Standard");
        loc.IsDefault = "Y";
        loc.SaveEx();
        Log.Info("Created default locator for " + Name);
        return loc;
    }

    /// <inheritdoc />
    protected override bool AfterSave(bool newRecord, bool success)
    {
        if (newRecord && success)
        {
            Insert_Accounting("M_Warehouse_Acct", "C_AcctSchema_Default", null);
        }

        return success;
    }

    /// <inheritdoc />
    protected override bool BeforeDelete() => Delete_Accounting("M_Warehouse_Acct");
}
