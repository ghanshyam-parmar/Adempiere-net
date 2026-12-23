namespace Compiere.Util;

/// <summary>File attachment with a comment (used by mail/import jobs).</summary>
/// <remarks>Port of <c>org.compiere.util.AttachmentStub</c>.</remarks>
public class AttachmentStub
{
    private readonly FileInfo? attachment;
    private readonly string? comment;

    /// <summary>Creates an attachment stub.</summary>
    public AttachmentStub(FileInfo? attachment, string? comment)
    {
        this.attachment = attachment;
        this.comment = comment;
    }

    /// <summary>The attachment file.</summary>
    public FileInfo? GetAttachment() => attachment;

    /// <summary>The comment.</summary>
    public string? GetComment() => comment;
}
