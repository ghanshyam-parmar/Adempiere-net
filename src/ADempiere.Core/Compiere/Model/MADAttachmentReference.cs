using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Reference from an attachment/archive/image to a stored file, with caches by id, UUID and external call.
/// Port of <c>org.compiere.model.MADAttachmentReference</c>.
/// </summary>
public class MADAttachmentReference : X_AD_AttachmentReference
{
    private static readonly CCache<int, MADAttachmentReference> attachmentReferenceCacheIds = new(Table_Name, 30);
    private static readonly CCache<string, MADAttachmentReference> attachmentReferenceCacheUuids = new(Table_Name, 30);
    private static readonly CCache<string, MADAttachmentReference> attachmentReferenceCacheExternCall = new(Table_Name, 30);
    private static readonly CCache<string, List<MADAttachmentReference>> attachmentReferenceCache = new(Table_Name + "_List", 30);

    /// <summary>Loads a reference by ID.</summary>
    public MADAttachmentReference(IDictionary<string, object?> ctx, int adAttachmentReferenceId, string? trxName = null)
        : base(ctx, adAttachmentReferenceId, trxName)
    {
    }

    /// <summary>Creates a reference from the current reader row.</summary>
    public MADAttachmentReference(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Clears all attachment reference caches.</summary>
    public static void ResetCache()
    {
        attachmentReferenceCacheIds.Clear();
        attachmentReferenceCacheUuids.Clear();
        attachmentReferenceCacheExternCall.Clear();
        attachmentReferenceCache.Clear();
    }

    /// <summary>The sanitised file name (UUID + sanitised name).</summary>
    public string GetValidFileName()
    {
        var uuid = Get_UUID();
        if (Compiere.Util.Util.IsEmpty(uuid))
        {
            throw new AdempiereException("@UUID@ @NotFound@");
        }

        var sanitized = System.Text.RegularExpressions.Regex.Replace(
            uuid + "-" + FileName,
            "[+^:&áàäéèëíìïóòöúùüñÁÀÄÉÈËÍÌÏÓÒÖÚÙÜÑçÇ$()*#/><]", "");
        return sanitized.Replace(" ", "-", StringComparison.Ordinal);
    }

    /// <summary>Returns the cached reference by ID, or <see langword="null"/>.</summary>
    public static MADAttachmentReference? GetById(IDictionary<string, object?> ctx, int attachmentReferenceId, string? trxName)
    {
        if (attachmentReferenceId <= 0)
        {
            return null;
        }

        var cached = attachmentReferenceCacheIds.Get(attachmentReferenceId);
        if (cached is not null && cached.GetID() > 0)
        {
            return cached;
        }

        var attachmentReference = new Query(ctx, Table_Name,
                COLUMNNAME_AD_AttachmentReference_ID + "=?", trxName)
            .SetClient_ID()
            .SetParameters(attachmentReferenceId)
            .First<MADAttachmentReference>();

        if (attachmentReference is not null && attachmentReference.GetID() > 0)
        {
            attachmentReferenceCacheUuids.Put(attachmentReference.Get_UUID() ?? "", attachmentReference);
            attachmentReferenceCacheIds.Put(attachmentReference.GetID(), attachmentReference);
        }

        return attachmentReference;
    }

    /// <summary>Returns the reference of an image, or <see langword="null"/>.</summary>
    public static MADAttachmentReference? GetByImageId(IDictionary<string, object?> ctx, int fileHandlerId, int imageId,
        string? trxName)
    {
        if (imageId <= 0)
        {
            return null;
        }

        var key = "Image#" + fileHandlerId + "|" + imageId;
        var cached = attachmentReferenceCacheExternCall.Get(key);
        if (cached is not null && cached.GetID() > 0)
        {
            return cached;
        }

        var attachmentReference = new Query(ctx, Table_Name,
                COLUMNNAME_FileHandler_ID + " = ? AND " + COLUMNNAME_AD_Image_ID + " = ?", trxName)
            .SetClient_ID()
            .SetParameters(fileHandlerId, imageId)
            .First<MADAttachmentReference>();

        CacheExtern(attachmentReference, key);
        return attachmentReference;
    }

    /// <summary>Returns the reference of an archive, or <see langword="null"/>.</summary>
    public static MADAttachmentReference? GetByArchiveId(IDictionary<string, object?> ctx, int fileHandlerId, int archiveId,
        string? trxName)
    {
        if (archiveId <= 0)
        {
            return null;
        }

        var key = "Archive#" + fileHandlerId + "|" + archiveId;
        var cached = attachmentReferenceCacheExternCall.Get(key);
        if (cached is not null && cached.GetID() > 0)
        {
            return cached;
        }

        var attachmentReference = new Query(ctx, Table_Name,
                COLUMNNAME_FileHandler_ID + " = ? AND " + COLUMNNAME_AD_Archive_ID + " = ?", trxName)
            .SetClient_ID()
            .SetParameters(fileHandlerId, archiveId)
            .First<MADAttachmentReference>();

        CacheExtern(attachmentReference, key);
        return attachmentReference;
    }

    /// <summary>Returns the reference of an attachment file, or <see langword="null"/>.</summary>
    public static MADAttachmentReference? GetByAttachmentId(IDictionary<string, object?> ctx, int fileHandlerId,
        int attachmentId, string? fileName, string? trxName)
    {
        if (attachmentId <= 0)
        {
            return null;
        }

        var key = "Attachment#" + fileHandlerId + "|" + attachmentId + "|" + fileName;
        var cached = attachmentReferenceCacheExternCall.Get(key);
        if (cached is not null && cached.GetID() > 0)
        {
            return cached;
        }

        var attachmentReference = new Query(ctx, Table_Name,
                COLUMNNAME_FileHandler_ID + " = ? AND " + COLUMNNAME_AD_Attachment_ID + " = ? AND " + COLUMNNAME_FileName + " = ?",
                trxName)
            .SetClient_ID()
            .SetParameters(fileHandlerId, attachmentId, fileName)
            .First<MADAttachmentReference>();

        CacheExtern(attachmentReference, key);
        return attachmentReference;
    }

    /// <summary>Removes the cached attachment list for an attachment.</summary>
    public static void ResetAttachmentCacheFromId(int fileHandlerId, int attachmentId)
    {
        if (attachmentId <= 0)
        {
            return;
        }

        attachmentReferenceCache.Remove("AttachmentList#" + fileHandlerId + "|" + attachmentId);
    }

    /// <summary>Removes all cached entries for a reference.</summary>
    public static void ResetAttachmentReferenceCache(int fileHandlerId, MADAttachmentReference? attachmentReference)
    {
        if (attachmentReference is null)
        {
            return;
        }

        var attachmentId = attachmentReference.Get_ValueAsInt(
            attachmentReference.GetColumnIndex(COLUMNNAME_AD_Attachment_ID));
        attachmentReferenceCache.Remove("AttachmentList#" + fileHandlerId + "|" + attachmentId);
        attachmentReferenceCacheExternCall.Remove(
            "Attachment#" + fileHandlerId + "|" + attachmentId + "|" + attachmentReference.FileName);
        attachmentReferenceCacheUuids.Remove(attachmentReference.Get_UUID() ?? "");
        attachmentReferenceCacheIds.Remove(attachmentReference.GetID());
    }

    /// <summary>The cached references of an attachment.</summary>
    public static List<MADAttachmentReference>? GetListByAttachmentId(IDictionary<string, object?> ctx, int fileHandlerId,
        int attachmentId, string? trxName)
    {
        if (attachmentId <= 0)
        {
            return null;
        }

        var key = "AttachmentList#" + fileHandlerId + "|" + attachmentId;
        var cached = attachmentReferenceCache.Get(key);
        if (cached is not null && cached.Count > 0)
        {
            return cached;
        }

        var list = new Query(ctx, Table_Name,
                COLUMNNAME_FileHandler_ID + " = ? AND " + COLUMNNAME_AD_Attachment_ID + " = ? ", trxName)
            .SetClient_ID()
            .SetParameters(fileHandlerId, attachmentId)
            .List<MADAttachmentReference>();

        if (list.Count > 0)
        {
            attachmentReferenceCache.Put(key, list);
        }

        return list;
    }

    /// <summary>Returns the reference with the given UUID, or <see langword="null"/>.</summary>
    public static MADAttachmentReference? GetByUuid(IDictionary<string, object?> ctx, string? attachmentReferenceUuid,
        string? trxName)
    {
        if (attachmentReferenceUuid is null)
        {
            return null;
        }

        if (attachmentReferenceCacheUuids.Size() == 0)
        {
            GetAll(ctx, true, trxName);
        }

        var cached = attachmentReferenceCacheUuids.Get(attachmentReferenceUuid);
        if (cached is not null && cached.GetID() > 0)
        {
            return cached;
        }

        var attachmentReference = new Query(ctx, Table_Name, COLUMNNAME_UUID + "=?", trxName)
            .SetClient_ID()
            .SetParameters(attachmentReferenceUuid)
            .First<MADAttachmentReference>();

        if (attachmentReference is not null && attachmentReference.GetID() > 0)
        {
            attachmentReferenceCacheUuids.Put(attachmentReferenceUuid, attachmentReference);
            attachmentReferenceCacheIds.Put(attachmentReference.GetID(), attachmentReference);
        }

        return attachmentReference;
    }

    /// <summary>Loads (or returns) all references.</summary>
    public static List<MADAttachmentReference> GetAll(IDictionary<string, object?> ctx, bool resetCache, string? trxName)
    {
        if (resetCache || attachmentReferenceCacheIds.Size() > 0)
        {
            var list = new Query(Env.GetCtx(), Table_Name, null, trxName)
                .SetClient_ID()
                .List<MADAttachmentReference>();

            foreach (var attachmentReference in list)
            {
                attachmentReferenceCacheIds.Put(attachmentReference.GetID(), attachmentReference);
                attachmentReferenceCacheUuids.Put(attachmentReference.Get_UUID() ?? "", attachmentReference);
            }

            return list;
        }

        return [.. attachmentReferenceCacheIds.Values()];
    }

    /// <summary>Stores a reference in the id/uuid/external caches.</summary>
    private static void CacheExtern(MADAttachmentReference? attachmentReference, string key)
    {
        if (attachmentReference is null || attachmentReference.GetID() <= 0)
        {
            return;
        }

        attachmentReferenceCacheUuids.Put(attachmentReference.Get_UUID() ?? "", attachmentReference);
        attachmentReferenceCacheIds.Put(attachmentReference.GetID(), attachmentReference);
        attachmentReferenceCacheExternCall.Put(key, attachmentReference);
    }

    /// <inheritdoc />
    public override string ToString()
        => "MADAttachmentReference [getFileName()=" + FileName + ", getUUID()=" + Get_UUID() + "]";

    /// <summary>Sets the file-handler id (cross-instance write helper).</summary>
    public void SetFileHandler_ID(int fileHandlerId) => Set_ValueNoCheck("FileHandler_ID", fileHandlerId);

    /// <summary>Sets the file name (cross-instance write helper).</summary>
    public void SetFileName(string? fileName) => Set_ValueNoCheck("FileName", fileName);

    /// <summary>Sets the attachment id (cross-instance write helper).</summary>
    public void SetAD_Attachment_ID(int adAttachmentId) => Set_ValueNoCheck("AD_Attachment_ID", adAttachmentId);

    /// <summary>Sets the image id (cross-instance write helper).</summary>
    public void SetAD_Image_ID(int adImageId) => Set_ValueNoCheck("AD_Image_ID", adImageId);

    /// <summary>Sets the archive id (cross-instance write helper).</summary>
    public void SetAD_Archive_ID(int adArchiveId) => Set_ValueNoCheck("AD_Archive_ID", adArchiveId);

    /// <summary>Sets the message text (cross-instance write helper).</summary>
    public void SetTextMsg(string? textMsg) => Set_ValueNoCheck("TextMsg", textMsg);

    /// <summary>Sets the file size (cross-instance write helper).</summary>
    public void SetFileSize(decimal fileSize) => Set_ValueNoCheck("FileSize", fileSize);
}
