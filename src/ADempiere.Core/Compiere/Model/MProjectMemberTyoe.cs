using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model over <c>X_C_ProjectMemberType</c>.
/// Port of <c>org.compiere.model.MProjectMemberTyoe</c>.
/// </summary>
public class MProjectMemberTyoe : X_C_ProjectMemberType
{
    /// <summary>Loads the record by ID.</summary>
    public MProjectMemberTyoe(IDictionary<string, object?> ctx, int mProjectMemberTyoeId, string? trxName = null)
        : base(ctx, mProjectMemberTyoeId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MProjectMemberTyoe(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}