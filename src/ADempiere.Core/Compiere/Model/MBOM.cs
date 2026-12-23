using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Bill of material header.
/// Port of <c>org.compiere.model.MBOM</c>.
/// </summary>
/// <remarks>
/// The BOM type/use constants are declared here because the generator does not emit reference-list constants for
/// <c>M_BOM</c>; the values match Java's <c>X_M_BOM</c>.
/// </remarks>
public class MBOM : X_M_BOM
{
    /// <summary>BOM type: current active.</summary>
    public const string BOMTYPE_CurrentActive = "A";

    /// <summary>BOM type: make to order.</summary>
    public const string BOMTYPE_Make_To_Order = "M";

    /// <summary>BOM use: master.</summary>
    public const string BOMUSE_Master = "A";

    private static readonly CCache<int, MBOM> s_cache = new("M_BOM", 20);
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MBOM));

    /// <summary>Returns the cached BOM, loading it when needed.</summary>
    public static MBOM Get(IDictionary<string, object?> ctx, int mBomId)
    {
        var cached = s_cache.Get(mBomId);
        if (cached is not null)
        {
            return cached;
        }

        var retValue = new MBOM(ctx, mBomId, null);
        if (retValue.GetID() != 0)
        {
            s_cache.Put(mBomId, retValue);
        }

        return retValue;
    }

    /// <summary>The BOMs of a product.</summary>
    public static MBOM[] GetOfProduct(IDictionary<string, object?> ctx, int mProductId, string? trxName,
        string? whereClause)
    {
        var where = "M_Product_ID=?";
        if (!string.IsNullOrEmpty(whereClause))
        {
            where += " AND " + whereClause;
        }

        return [.. new Query(ctx, I_M_BOM.Table_Name, where, trxName)
            .SetParameters(mProductId)
            .List<MBOM>()];
    }

    /// <summary>Loads a BOM by ID.</summary>
    public MBOM(IDictionary<string, object?> ctx, int mBomId, string? trxName = null)
        : base(ctx, mBomId, trxName)
    {
        if (mBomId == 0)
        {
            BOMType = BOMTYPE_CurrentActive; // A
            BOMUse = BOMUSE_Master; // A
        }
    }

    /// <summary>Creates a BOM from the current reader row.</summary>
    public MBOM(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        // BOM type.
        if (newRecord || Is_ValueChanged("BOMType"))
        {
            // Only one current active.
            if (BOMType == BOMTYPE_CurrentActive)
            {
                var boms = GetOfProduct(GetCtx(), Get_ValueAsInt(GetColumnIndex("M_Product_ID")), Get_TrxName(),
                    "BOMType='A' AND BOMUse='" + BOMUse + "' AND IsActive='Y'");
                if (boms.Length != 0 && (boms.Length != 1 || boms[0].GetID() != GetID()))
                {
                    Log.SaveError("Error", Msg.ParseTranslation(GetCtx(),
                        "Can only have one Current Active BOM for Product BOM Use (" + BOMType + ")"));
                    return false;
                }
            }
            // Only one MTO.
            else if (BOMType == BOMTYPE_Make_To_Order)
            {
                var boms = GetOfProduct(GetCtx(), Get_ValueAsInt(GetColumnIndex("M_Product_ID")), Get_TrxName(),
                    "IsActive='Y'");
                if (boms.Length != 0 && (boms.Length != 1 || boms[0].GetID() != GetID()))
                {
                    Log.SaveError("Error", Msg.ParseTranslation(GetCtx(),
                        "Can only have single Make-to-Order BOM for Product"));
                    return false;
                }
            }
        }

        return true;
    }
}
