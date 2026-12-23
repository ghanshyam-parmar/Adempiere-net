using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model for InfoColumn.
/// Port of <c>org.compiere.model.MInfoColumn</c>.
/// </summary>
public class MInfoColumn : X_AD_InfoColumn
{
    /// <summary>Loads the record by ID.</summary>
    public MInfoColumn(IDictionary<string, object?> ctx, int mInfoColumnId, string? trxName = null)
        : base(ctx, mInfoColumnId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MInfoColumn(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}