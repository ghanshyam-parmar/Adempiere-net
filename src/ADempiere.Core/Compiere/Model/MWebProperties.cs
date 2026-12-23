using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model for WebProperties.
/// Port of <c>org.compiere.model.MWebProperties</c>.
/// </summary>
public class MWebProperties : X_U_Web_Properties
{
    /// <summary>Loads the record by ID.</summary>
    public MWebProperties(IDictionary<string, object?> ctx, int mWebPropertiesId, string? trxName = null)
        : base(ctx, mWebPropertiesId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MWebProperties(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}