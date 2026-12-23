using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Tax declaration.
/// Port of <c>org.compiere.model.MTaxDeclaration</c>.
/// </summary>
public class MTaxDeclaration : X_C_TaxDeclaration
{
    /// <summary>Loads a tax declaration by ID.</summary>
    public MTaxDeclaration(IDictionary<string, object?> ctx, int cTaxDeclarationId, string? trxName = null)
        : base(ctx, cTaxDeclarationId, trxName)
    {
    }

    /// <summary>Creates a tax declaration from the current reader row.</summary>
    public MTaxDeclaration(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        if (Is_ValueChanged("DateFrom"))
        {
            DateFrom = TimeUtil.GetDay(DateFrom);
        }

        if (Is_ValueChanged("DateTo"))
        {
            DateTo = TimeUtil.GetDay(DateTo);
        }

        return true;
    }
}
