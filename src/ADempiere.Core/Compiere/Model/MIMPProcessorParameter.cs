using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model for IMPProcessorParameter.
/// Port of <c>org.compiere.model.MIMPProcessorParameter</c>.
/// </summary>
public class MIMPProcessorParameter : X_IMP_ProcessorParameter
{
    /// <summary>Loads the record by ID.</summary>
    public MIMPProcessorParameter(IDictionary<string, object?> ctx, int mIMPProcessorParameterId, string? trxName = null)
        : base(ctx, mIMPProcessorParameterId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MIMPProcessorParameter(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}