using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model for LdapAccess.
/// Port of <c>org.compiere.model.MLdapAccess</c>.
/// </summary>
public class MLdapAccess : X_AD_LdapAccess
{
    /// <summary>Loads the record by ID.</summary>
    public MLdapAccess(IDictionary<string, object?> ctx, int mLdapAccessId, string? trxName = null)
        : base(ctx, mLdapAccessId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MLdapAccess(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}