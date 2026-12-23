using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Tax category.
/// Port of <c>org.compiere.model.MTaxCategory</c>.
/// </summary>
public class MTaxCategory : X_C_TaxCategory
{
    /// <summary>Loads a tax category by ID.</summary>
    public MTaxCategory(IDictionary<string, object?> ctx, int cTaxCategoryId, string? trxName = null)
        : base(ctx, cTaxCategoryId, trxName)
    {
        if (cTaxCategoryId == 0)
        {
            IsDefault = "N";
        }
    }

    /// <summary>Creates a tax category from the current reader row.</summary>
    public MTaxCategory(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>The default tax of the category; throws when there is none or more than one.</summary>
    public MTax GetDefaultTax()
    {
        var whereClause = COLUMNNAME_C_TaxCategory_ID + "=? AND " + COLUMNNAME_IsDefault + "='Y'";
        var list = new Query(GetCtx(), I_C_Tax.Table_Name, whereClause, Get_TrxName())
            .SetParameters(Get_ValueAsInt(GetColumnIndex("C_TaxCategory_ID")))
            .SetOnlyActiveRecords(true)
            .List<MTax>();

        return list.Count switch
        {
            0 => throw new AdempiereException("NoDefaultTaxRate"),
            1 => list[0],
            _ => throw new AdempiereException("TooManyDefaults")
        };
    }

    /// <inheritdoc />
    public override string ToString()
        => "MTaxCategory[" + GetID()
           + ", Name=" + Name
           + ", IsDefault=" + IsDefault
           + ", IsActive=" + IsActive
           + "]";
}
