using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Role to web-menu assignment.
/// Port of <c>org.compiere.model.MRoleMenu</c>.
/// </summary>
public class MRoleMenu : X_U_RoleMenu
{
    /// <summary>Loads the record by ID.</summary>
    public MRoleMenu(IDictionary<string, object?> ctx, int uRoleMenuId, string? trxName = null)
        : base(ctx, uRoleMenuId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MRoleMenu(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}