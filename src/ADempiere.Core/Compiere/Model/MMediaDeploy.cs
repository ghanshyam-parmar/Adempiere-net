using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model for MediaDeploy.
/// Port of <c>org.compiere.model.MMediaDeploy</c>.
/// </summary>
public class MMediaDeploy : X_CM_MediaDeploy
{
    /// <summary>Loads the record by ID.</summary>
    public MMediaDeploy(IDictionary<string, object?> ctx, int mMediaDeployId, string? trxName = null)
        : base(ctx, mMediaDeployId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MMediaDeploy(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}