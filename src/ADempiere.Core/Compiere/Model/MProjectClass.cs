using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model over <c>X_C_ProjectClass</c>.
/// Port of <c>org.compiere.model.MProjectClass</c>.
/// </summary>
public class MProjectClass : X_C_ProjectClass
{
    /// <summary>Loads the record by ID.</summary>
    public MProjectClass(IDictionary<string, object?> ctx, int mProjectClassId, string? trxName = null)
        : base(ctx, mProjectClassId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MProjectClass(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}