using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// POS key (touch-screen terminal key).
/// Port of <c>org.compiere.model.MPOSKey</c>.
/// </summary>
public class MPOSKey : X_C_POSKey
{
    /// <summary>Loads a POS key by ID.</summary>
    public MPOSKey(IDictionary<string, object?> ctx, int cPosKeyId, string? trxName = null)
        : base(ctx, cPosKeyId, trxName)
    {
    }

    /// <summary>Creates a POS key from the current reader row.</summary>
    public MPOSKey(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        // A sub-key layout and a product are mutually exclusive; the product wins as -1 (Java's marker).
        if (Get_ValueAsInt(GetColumnIndex("SubKeyLayout_ID")) > 0
            && Get_ValueAsInt(GetColumnIndex("M_Product_ID")) > 0)
        {
            Set_ValueNoCheck("M_Product_ID", -1);
        }

        return base.BeforeSave(newRecord);
    }
}
