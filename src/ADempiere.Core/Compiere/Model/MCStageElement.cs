using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model for CStageElement.
/// Port of <c>org.compiere.model.MCStageElement</c>.
/// </summary>
public class MCStageElement : X_CM_CStage_Element
{
    /// <summary>Loads the record by ID.</summary>
    public MCStageElement(IDictionary<string, object?> ctx, int mCStageElementId, string? trxName = null)
        : base(ctx, mCStageElementId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MCStageElement(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}