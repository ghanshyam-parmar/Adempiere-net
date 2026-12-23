using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model for MailMsg.
/// Port of <c>org.compiere.model.MMailMsg</c>.
/// </summary>
public class MMailMsg : X_W_MailMsg
{
    /// <summary>Loads the record by ID.</summary>
    public MMailMsg(IDictionary<string, object?> ctx, int mMailMsgId, string? trxName = null)
        : base(ctx, mMailMsgId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MMailMsg(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}