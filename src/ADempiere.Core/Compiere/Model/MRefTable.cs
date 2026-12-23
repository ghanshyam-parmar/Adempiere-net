using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Table reference (defines the key/display columns of a lookup).
/// Port of <c>org.compiere.model.MRefTable</c>.
/// </summary>
public class MRefTable : X_AD_Ref_Table
{
    private static readonly CCache<int, MRefTable> Cache = new(Table_Name, 20);

    /// <summary>Loads a table reference by reference ID.</summary>
    public MRefTable(IDictionary<string, object?> ctx, int adReferenceId, string? trxName = null)
        : base(ctx, adReferenceId, trxName)
    {
        if (adReferenceId == 0)
        {
            EntityType = "U"; // UserMaintained
            IsValueDisplayed = "N";
        }
    }

    /// <summary>Creates a table reference from the current reader row.</summary>
    public MRefTable(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Returns the cached table reference for a reference ID.</summary>
    public static MRefTable? GetById(IDictionary<string, object?> ctx, int referenceId)
    {
        var cached = Cache.Get(referenceId);
        if (cached is not null)
        {
            return cached;
        }

        var retValue = new Query(ctx, Table_Name, "AD_Reference_ID=?", null)
            .SetParameters(referenceId)
            .First<MRefTable>();

        if (retValue is not null && retValue.AD_Reference_ID > 0)
        {
            Cache.Put(referenceId, retValue);
        }

        return retValue;
    }

    /// <summary>Clears the cache.</summary>
    public static void ResetCache() => Cache.Clear();

    /// <inheritdoc />
    public override string ToString()
        => "MRefTable [getAD_Disp()=" + Get_ValueAsInt(GetColumnIndex("AD_Display"))
           + ", getAD_Key()=" + Get_ValueAsInt(GetColumnIndex("AD_Key"))
           + ", getAD_Reference_ID()=" + Get_ValueAsInt(GetColumnIndex("AD_Reference_ID"))
           + ", getAD_Table()=" + Get_ValueAsInt(GetColumnIndex("AD_Table_ID")) + "]";
}
