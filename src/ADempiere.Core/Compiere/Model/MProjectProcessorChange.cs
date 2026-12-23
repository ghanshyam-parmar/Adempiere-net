using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model for ProjectProcessorChange.
/// Port of <c>org.compiere.model.MProjectProcessorChange</c>.
/// </summary>
public class MProjectProcessorChange : X_C_ProjectProcessorChange
{
    /// <summary>Loads the record by ID.</summary>
    public MProjectProcessorChange(IDictionary<string, object?> ctx, int mProjectProcessorChangeId, string? trxName = null)
        : base(ctx, mProjectProcessorChangeId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MProjectProcessorChange(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}