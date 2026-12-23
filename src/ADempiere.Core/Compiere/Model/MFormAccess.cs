using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model for FormAccess.
/// Port of <c>org.compiere.model.MFormAccess</c>.
/// </summary>
public class MFormAccess : X_AD_Form_Access
{
    /// <summary>Loads the record by ID.</summary>
    public MFormAccess(IDictionary<string, object?> ctx, int mFormAccessId, string? trxName = null)
        : base(ctx, mFormAccessId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MFormAccess(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Sets the form id (cross-instance write helper).</summary>
    public void SetAD_Form_ID(int adFormId) => Set_ValueNoCheck("AD_Form_ID", adFormId);

    /// <summary>Sets the role id (cross-instance write helper).</summary>
    public void SetAD_Role_ID(int adRoleId) => Set_ValueNoCheck("AD_Role_ID", adRoleId);
}