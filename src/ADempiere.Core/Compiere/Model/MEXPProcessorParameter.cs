using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model for EXPProcessorParameter.
/// Port of <c>org.compiere.model.MEXPProcessorParameter</c>.
/// </summary>
public class MEXPProcessorParameter : X_EXP_ProcessorParameter
{
    /// <summary>Loads the record by ID.</summary>
    public MEXPProcessorParameter(IDictionary<string, object?> ctx, int mEXPProcessorParameterId, string? trxName = null)
        : base(ctx, mEXPProcessorParameterId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MEXPProcessorParameter(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}