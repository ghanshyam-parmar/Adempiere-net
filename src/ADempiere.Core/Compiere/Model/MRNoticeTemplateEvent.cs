using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model over <c>X_R_NoticeTemplateEvent</c>.
/// Port of <c>org.compiere.model.MRNoticeTemplateEvent</c>.
/// </summary>
public class MRNoticeTemplateEvent : X_R_NoticeTemplateEvent
{
    /// <summary>Loads the record by ID.</summary>
    public MRNoticeTemplateEvent(IDictionary<string, object?> ctx, int mRNoticeTemplateEventId, string? trxName = null)
        : base(ctx, mRNoticeTemplateEventId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MRNoticeTemplateEvent(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}