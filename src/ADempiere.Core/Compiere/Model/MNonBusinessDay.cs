using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Non-business day (calendar exception).
/// Port of <c>org.compiere.model.MNonBusinessDay</c>.
/// </summary>
public class MNonBusinessDay : X_C_NonBusinessDay
{
    /// <summary>Loads a non-business day by ID.</summary>
    public MNonBusinessDay(IDictionary<string, object?> ctx, int cNonBusinessDayId, string? trxName = null)
        : base(ctx, cNonBusinessDayId, trxName)
    {
    }

    /// <summary>Creates a non-business day from the current reader row.</summary>
    public MNonBusinessDay(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}
