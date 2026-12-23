using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model for AttachmentNote.
/// Port of <c>org.compiere.model.MAttachmentNote</c>.
/// </summary>
public class MAttachmentNote : X_AD_AttachmentNote
{
    /// <summary>Loads the record by ID.</summary>
    public MAttachmentNote(IDictionary<string, object?> ctx, int mAttachmentNoteId, string? trxName = null)
        : base(ctx, mAttachmentNoteId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MAttachmentNote(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}