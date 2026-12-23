using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model for ReplicationDocument.
/// Port of <c>org.compiere.model.MReplicationDocument</c>.
/// </summary>
public class MReplicationDocument : X_AD_ReplicationDocument
{
    /// <summary>Loads the record by ID.</summary>
    public MReplicationDocument(IDictionary<string, object?> ctx, int mReplicationDocumentId, string? trxName = null)
        : base(ctx, mReplicationDocumentId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MReplicationDocument(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}