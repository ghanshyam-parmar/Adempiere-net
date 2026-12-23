using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model over <c>X_C_ProjectGroup</c>.
/// Port of <c>org.compiere.model.MProjectGroup</c>.
/// </summary>
public class MProjectGroup : X_C_ProjectGroup
{
    /// <summary>Loads the record by ID.</summary>
    public MProjectGroup(IDictionary<string, object?> ctx, int mProjectGroupId, string? trxName = null)
        : base(ctx, mProjectGroupId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MProjectGroup(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}