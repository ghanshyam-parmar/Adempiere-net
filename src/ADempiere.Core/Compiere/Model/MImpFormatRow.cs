using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model over <c>X_AD_ImpFormat_Row</c>.
/// Port of <c>org.compiere.model.MImpFormatRow</c>.
/// </summary>
public class MImpFormatRow : X_AD_ImpFormat_Row
{
    /// <summary>Loads the record by ID.</summary>
    public MImpFormatRow(IDictionary<string, object?> ctx, int mImpFormatRowId, string? trxName = null)
        : base(ctx, mImpFormatRowId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MImpFormatRow(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}