using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model for StandardResponse.
/// Port of <c>org.compiere.model.MStandardResponse</c>.
/// </summary>
public class MStandardResponse : X_R_StandardResponse
{
    /// <summary>Loads the record by ID.</summary>
    public MStandardResponse(IDictionary<string, object?> ctx, int mStandardResponseId, string? trxName = null)
        : base(ctx, mStandardResponseId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MStandardResponse(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}