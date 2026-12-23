using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Storage locator (coordinates X/Y/Z inside a warehouse).
/// Port of <c>org.compiere.model.MLocator</c>.
/// </summary>
public class MLocator : X_M_Locator
{
    private static CCache<int, MLocator>? s_cache;
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MLocator));

    /// <summary>The default locator of the warehouse containing a locator, or <see langword="null"/>.</summary>
    public static MLocator? GetDefault(IDictionary<string, object?> ctx, int mLocatorId)
    {
        string? trxName = null;
        MLocator? retValue = null;
        const string Sql = "SELECT * FROM M_Locator l "
                           + "WHERE IsActive = 'Y' AND  IsDefault='Y'"
                           + " AND EXISTS (SELECT * FROM M_Locator lx "
                           + "WHERE l.M_Warehouse_ID=lx.M_Warehouse_ID AND lx.M_Locator_ID=?) "
                           + "ORDER BY Created";
        try
        {
            using var statement = DB.PrepareStatement(Sql, [mLocatorId], trxName);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                retValue = new MLocator(ctx, reader, trxName);
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, Sql, e);
        }

        return retValue;
    }

    /// <summary>The default locator of a warehouse, or <see langword="null"/>.</summary>
    public static MLocator? GetDefault(MWarehouse warehouse)
    {
        string? trxName = null;
        MLocator? retValue = null;
        const string Sql = "SELECT * FROM M_Locator l "
                           + "WHERE IsActive = 'Y' AND IsDefault='Y' AND l.M_Warehouse_ID=? "
                           + "ORDER BY PriorityNo";
        try
        {
            using var statement = DB.PrepareStatement(Sql,
                [warehouse.Get_ValueAsInt(warehouse.GetColumnIndex("M_Warehouse_ID"))], trxName);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                retValue = new MLocator(warehouse.GetCtx(), reader, trxName);
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, Sql, e);
        }

        return retValue;
    }

    /// <summary>The locator with the given coordinates, created when missing.</summary>
    public static MLocator Get(IDictionary<string, object?> ctx, int mWarehouseId, string? value,
        string? x, string? y, string? z)
    {
        MLocator? retValue = null;
        const string Sql = "SELECT * FROM M_Locator WHERE IsActive = 'Y' AND M_Warehouse_ID=? AND X=? AND Y=? AND Z=?";
        try
        {
            using var statement = DB.PrepareStatement(Sql, [mWarehouseId, x, y, z]);
            using var reader = statement.ExecuteReader();
            if (reader.Read())
            {
                retValue = new MLocator(ctx, reader, null);
            }
        }
        catch (Exception ex)
        {
            s_log.Log(LogLevel.Severe, "get", ex);
        }

        //
        if (retValue is null)
        {
            var wh = MWarehouse.Get(ctx, mWarehouseId);
            retValue = new MLocator(wh!, value);
            retValue.SetXYZ(x, y, z);
            retValue.SaveEx();
        }

        return retValue;
    }

    /// <summary>The cached locator, or <see langword="null"/>.</summary>
    public static MLocator? Get(IDictionary<string, object?> ctx, int mLocatorId)
    {
        s_cache ??= new CCache<int, MLocator>("M_Locator", 20);
        var cached = s_cache.Get(mLocatorId);
        if (cached is not null)
        {
            return cached;
        }

        var retValue = new MLocator(ctx, mLocatorId, null);
        if (retValue.GetID() != 0)
        {
            s_cache.Put(mLocatorId, retValue);
        }

        return retValue;
    }

    /// <summary>Loads a locator by ID.</summary>
    public MLocator(IDictionary<string, object?> ctx, int mLocatorId, string? trxName = null)
        : base(ctx, mLocatorId, trxName)
    {
        if (mLocatorId == 0)
        {
            IsDefault = "N";
            PriorityNo = 50;
        }
    }

    /// <summary>Creates a locator for a warehouse.</summary>
    public MLocator(MWarehouse warehouse, string? value)
        : this(warehouse.GetCtx(), 0, warehouse.Get_TrxName())
    {
        SetClientOrg(warehouse);
        Set_ValueNoCheck("M_Warehouse_ID", warehouse.Get_ValueAsInt(warehouse.GetColumnIndex("M_Warehouse_ID")));
        Value = value;
        SetXYZ("0", "0", "0");
    }

    /// <summary>Creates a locator from the current reader row.</summary>
    public MLocator(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <inheritdoc />
    public override string ToString() => Value ?? "";

    /// <summary>Sets the three coordinates.</summary>
    public void SetXYZ(string? x, string? y, string? z)
    {
        X = x;
        Y = y;
        Z = z;
    }

    /// <summary>The warehouse name, or "&lt;id&gt;" when missing.</summary>
    public string GetWarehouseName()
    {
        var wh = MWarehouse.Get(GetCtx(), Get_ValueAsInt(GetColumnIndex("M_Warehouse_ID")));
        if (wh is null || wh.GetID() == 0)
        {
            return "<" + Get_ValueAsInt(GetColumnIndex("M_Warehouse_ID")) + ">";
        }

        return wh.Name ?? "";
    }

    /// <summary>
    /// Whether a product can be stored here. Java returns <see langword="true"/> unconditionally and keeps the original
    /// (buggy) algorithm as dead code - that dead code is preserved verbatim below for reference, so the port also returns
    /// <see langword="true"/>.
    /// </summary>
    public bool IsCanStoreProduct(int mProductId)
    {
        // BF [ 1759245 ] Locator field cleared in Physical Inventory.
        // CarlosRuiz - globalqss comments:
        // The algorithm to search if a product can be stored is wrong, it looks for:
        //  * M_Storage to see if the product is already in the locator
        //  * If the product has this locator defined as default
        // This implies that every time you create a new product you must create initial inventory zero for all locators
        // where the product can be stored. A good enhancement could be a new table for exclusive locators, but the current
        // approach is considered not working.
        return true;

        // Default locator.
#pragma warning disable CS0162 // dead code preserved from Java
        if (mProductId == 0 || IsDefault == "Y")
        {
            return true;
        }

        var count = 0;
        // Already stored.
        var sql = "SELECT COUNT(*) FROM M_Storage s WHERE s.M_Locator_ID=? AND s.M_Product_ID=?";
        try
        {
            using var statement = DB.PrepareStatement(sql,
                [Get_ValueAsInt(GetColumnIndex("M_Locator_ID")), mProductId]);
            using var reader = statement.ExecuteReader();
            if (reader.Read())
            {
                count = reader.GetInt32(0);
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, sql, e);
        }

        // Default product locator.
        if (count == 0)
        {
            sql = "SELECT COUNT(*) FROM M_Product s WHERE s.M_Locator_ID=? AND s.M_Product_ID=?";
            try
            {
                using var statement = DB.PrepareStatement(sql,
                    [Get_ValueAsInt(GetColumnIndex("M_Locator_ID")), mProductId]);
                using var reader = statement.ExecuteReader();
                if (reader.Read())
                {
                    count = reader.GetInt32(0);
                }
            }
            catch (Exception e)
            {
                s_log.Log(LogLevel.Severe, sql, e);
            }
        }

        return count != 0;
#pragma warning restore CS0162
    }
}
