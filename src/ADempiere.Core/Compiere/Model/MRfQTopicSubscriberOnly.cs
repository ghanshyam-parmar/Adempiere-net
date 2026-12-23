using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model for RfQTopicSubscriberOnly.
/// Port of <c>org.compiere.model.MRfQTopicSubscriberOnly</c>.
/// </summary>
public class MRfQTopicSubscriberOnly : X_C_RfQ_TopicSubscriberOnly
{
    /// <summary>Loads the record by ID.</summary>
    public MRfQTopicSubscriberOnly(IDictionary<string, object?> ctx, int mRfQTopicSubscriberOnlyId, string? trxName = null)
        : base(ctx, mRfQTopicSubscriberOnlyId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MRfQTopicSubscriberOnly(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}