using Adempiere.Apps;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Util;

namespace Adempiere.Spin.Util;

/// <summary>
/// Fluent helper that stores and retrieves attachments, images and archives through the client's WebDAV handler.
/// Port of <c>org.spin.util.AttachmentUtil</c>.
/// </summary>
/// <remarks>
/// The handler is resolved through <see cref="AppSupportHandler"/> and must implement <see cref="IWebDav"/>; Java casts the
/// support object and throws the same <c>@AD_AppSupport_ID@ @Unsupported@</c> error when it does not.
/// </remarks>
public class AttachmentUtil
{
    private static AttachmentUtil? instance;

    private const string BASE_FOLDER_PARAMETER = "BaseFolder";
    private const string IMAGE_FOLDER_PARAMETER = "ImageFolder";
    private const string ATTACHMENT_FOLDER_PARAMETER = "AttachmentFolder";
    private const string ARCHIVE_FOLDER_PARAMETER = "ArchiveFolder";
    private const string TMP_FOLDER_PARAMETER = "TmpFolder";

    private readonly IDictionary<string, object?> context;
    private int clientId;
    private IWebDav? fileHandler;
    private int fileHandlerId;
    private string? fileName;
    private byte[]? data;
    private string? note;
    private string? description;
    private int attachmentId;
    private int attachmentReferenceId;
    private int imageId;
    private int archiveId;
    private string? transactionName;
    private string? baseFolder;
    private string? imageFolder;
    private string? attachmentFolder;
    private string? archiveFolder;
    private string? tmpFolder;

    private AttachmentUtil(IDictionary<string, object?>? context)
    {
        if (context is null)
        {
            throw new AdempiereException("@ContextIsMandatory@");
        }

        this.context = context;
        clientId = Env.GetAD_Client_ID(context);
    }

    /// <summary>The singleton helper for a context.</summary>
    public static AttachmentUtil GetInstance(IDictionary<string, object?> context)
        => instance ??= new AttachmentUtil(context);

    /// <summary>The singleton helper for the current context.</summary>
    public static AttachmentUtil GetInstance() => GetInstance(Env.GetCtx());

    /// <summary>Sets the file-handler (registration) id.</summary>
    public AttachmentUtil WithFileHandlerId(int fileHandlerId)
    {
        this.fileHandlerId = fileHandlerId;
        fileHandler = null;
        return this;
    }

    /// <summary>Whether the client has a file handler configured.</summary>
    public bool IsValidForClient(int clientId)
    {
        var clientInfo = MClientInfo.Get(context, clientId, transactionName);
        return clientInfo.Get_ValueAsInt(clientInfo.GetColumnIndex("FileHandler_ID")) > 0;
    }

    /// <summary>Sets the file name.</summary>
    public AttachmentUtil WithFileName(string? fileName)
    {
        this.fileName = fileName;
        return this;
    }

    /// <summary>The cleaned file name.</summary>
    public string? GetFileName() => GetValidFileName(fileName);

    private static string? GetValidFileName(string? fileName)
    {
        if (Compiere.Util.Util.IsEmpty(fileName))
        {
            return fileName;
        }

        var index = fileName!.LastIndexOf('/');
        if (index == -1)
        {
            index = fileName.LastIndexOf('\\');
        }

        if (index != -1)
        {
            fileName = fileName[(index + 1)..];
        }

        fileName = System.Text.RegularExpressions.Regex.Replace(fileName,
            "[+^:&áàäéèëíìïóòöúùüñÁÀÄÉÈËÍÌÏÓÒÖÚÙÜÑçÇ$()*#/><]", "");
        return fileName.Replace(" ", "-");
    }

    /// <summary>Sets the data to store.</summary>
    public AttachmentUtil WithData(byte[]? data)
    {
        this.data = data;
        return this;
    }

    /// <summary>Sets the client id.</summary>
    public AttachmentUtil WithClientId(int clientId)
    {
        this.clientId = clientId;
        fileHandlerId = 0;
        fileHandler = null;
        return this;
    }

    /// <summary>Sets the note.</summary>
    public AttachmentUtil WithNote(string? note)
    {
        this.note = note;
        return this;
    }

    /// <summary>The note.</summary>
    public string? GetNote() => note;

    /// <summary>Sets the description.</summary>
    public AttachmentUtil WithDescription(string? description)
    {
        this.description = description;
        return this;
    }

    /// <summary>The description.</summary>
    public string? GetDescription() => description;

    /// <summary>Sets the transaction name (Java's <c>withTansactionName</c> typo preserved).</summary>
    public AttachmentUtil WithTansactionName(string? transactionName)
    {
        this.transactionName = transactionName;
        return this;
    }

    /// <summary>Targets an attachment id.</summary>
    public AttachmentUtil WithAttachmentId(int attachmentId)
    {
        this.attachmentId = attachmentId;
        imageId = 0;
        archiveId = 0;
        attachmentReferenceId = 0;
        return this;
    }

    /// <summary>Targets an attachment-reference id.</summary>
    public AttachmentUtil WithAttachmentReferenceId(int attachmentReferenceId)
    {
        this.attachmentReferenceId = attachmentReferenceId;
        attachmentId = 0;
        imageId = 0;
        archiveId = 0;
        return this;
    }

    /// <summary>Targets an image id.</summary>
    public AttachmentUtil WithImageId(int imageId)
    {
        this.imageId = imageId;
        archiveId = 0;
        attachmentId = 0;
        attachmentReferenceId = 0;
        return this;
    }

    /// <summary>Targets an archive id.</summary>
    public AttachmentUtil WithArchiveId(int archiveId)
    {
        this.archiveId = archiveId;
        imageId = 0;
        attachmentId = 0;
        attachmentReferenceId = 0;
        return this;
    }

    /// <summary>Resets the builder state.</summary>
    public AttachmentUtil Clear()
    {
        archiveId = 0;
        imageId = 0;
        attachmentId = 0;
        attachmentReferenceId = 0;
        fileName = null;
        description = null;
        note = null;
        transactionName = null;
        fileHandlerId = 0;
        fileHandler = null;
        return this;
    }

    private MADAttachmentReference? GetAttachmentReference()
    {
        MADAttachmentReference? attachmentReference = null;
        if (attachmentReferenceId > 0)
        {
            attachmentReference = MADAttachmentReference.GetById(context, attachmentReferenceId, transactionName);
        }
        else if (attachmentId > 0)
        {
            attachmentReference = MADAttachmentReference.GetByAttachmentId(context, fileHandlerId, attachmentId,
                GetFileName(), transactionName);
        }
        else if (imageId > 0)
        {
            attachmentReference = MADAttachmentReference.GetByImageId(context, fileHandlerId, imageId, transactionName);
        }
        else if (archiveId > 0)
        {
            attachmentReference = MADAttachmentReference.GetByArchiveId(context, fileHandlerId, archiveId,
                transactionName);
        }

        return attachmentReference;
    }

    /// <summary>Reads the attachment data from the handler.</summary>
    public byte[] GetAttachment()
    {
        var handler = GetFileHandler();
        var attachmentReference = GetAttachmentReference();
        // Validate.
        if (attachmentReference is null)
        {
            throw new AdempiereException("@AD_AttachmentReference_ID@ @NotFound@");
        }

        // Populate attributes.
        fileName = attachmentReference.FileName;
        description = attachmentReference.Description;
        note = attachmentReference.Get_ValueAsString(attachmentReference.GetColumnIndex("TextMsg"));
        // Get data.
        var inputStream = handler.GetResource(GetCompleteFileName(attachmentReference));
        if (inputStream is null)
        {
            throw new AdempiereException("@FileName@ @NotFound@");
        }

        return ReadBytesFromAttachment(inputStream);
    }

    /// <summary>The file names registered for the attachment.</summary>
    public List<string?> GetFileNameListFromAttachment()
    {
        try
        {
            _ = GetFileHandler();
        }
        catch (Exception e)
        {
            throw new AdempiereException(e);
        }

        var list = MADAttachmentReference.GetListByAttachmentId(context, fileHandlerId, attachmentId, transactionName);
        var fileNameList = new List<string?>();
        if (list is not null)
        {
            foreach (var attachmentReference in list)
            {
                fileNameList.Add(attachmentReference.FileName);
            }
        }

        return fileNameList;
    }

    private static byte[] ReadBytesFromAttachment(Stream? stream)
    {
        if (stream is null)
        {
            return [];
        }

        var buffer = new byte[1024];
        using var attachmentToWrite = new MemoryStream();
        var error = false;
        try
        {
            int numRead;
            while ((numRead = stream.Read(buffer, 0, buffer.Length)) > -1)
            {
                attachmentToWrite.Write(buffer, 0, numRead);
            }
        }
        catch
        {
            error = true;
            throw;
        }
        finally
        {
            try
            {
                stream.Close();
            }
            catch when (!error)
            {
                throw;
            }
        }

        attachmentToWrite.Flush();
        return attachmentToWrite.ToArray();
    }

    /// <summary>Stores the attachment through the handler.</summary>
    public void SaveAttachment()
    {
        var handler = GetFileHandler();
        var attachmentReference = GetAttachmentReference();
        if (attachmentReference is null || attachmentReference.GetID() <= 0)
        {
            attachmentReference = new MADAttachmentReference(context, 0, transactionName);
        }

        try
        {
            attachmentReference.SetFileHandler_ID(fileHandlerId);
            attachmentReference.SetFileName(GetFileName());
            // Reference.
            if (attachmentId > 0)
            {
                attachmentReference.SetAD_Attachment_ID(attachmentId);
            }

            if (imageId > 0)
            {
                attachmentReference.SetAD_Image_ID(imageId);
            }

            if (archiveId > 0)
            {
                attachmentReference.SetAD_Archive_ID(archiveId);
            }

            // Note.
            if (!Compiere.Util.Util.IsEmpty(note))
            {
                attachmentReference.SetTextMsg(note);
            }

            // Description.
            if (!Compiere.Util.Util.IsEmpty(description))
            {
                attachmentReference.Description = description;
            }

            // Save reference.
            attachmentReference.SaveEx();
            // Remove from cache.
            MADAttachmentReference.ResetAttachmentCacheFromId(fileHandlerId, attachmentId);
            if (data is null)
            {
                return;
            }

            // Set file size.
            attachmentReference.SetFileSize((decimal)data.Length);
            // Save.
            attachmentReference.SaveEx();
            // Save.
            var validFolder = GetValidFolder(attachmentReference);
            if (!Compiere.Util.Util.IsEmpty(baseFolder))
            {
                // Validate whether it exists.
                if (!handler.Exists(baseFolder!))
                {
                    handler.CreateDirectory(baseFolder!);
                }
            }

            if (!Compiere.Util.Util.IsEmpty(validFolder))
            {
                // Validate whether it exists.
                if (!handler.Exists(validFolder))
                {
                    handler.CreateDirectory(validFolder);
                }
            }

            handler.PutResource(GetCompleteFileName(attachmentReference), data!);
        }
        catch (Exception e)
        {
            if (attachmentReference.GetID() > 0)
            {
                attachmentReference.DeleteEx(true, transactionName);
            }

            throw new AdempiereException(e);
        }
    }

    /// <summary>Deletes the attachment from the handler.</summary>
    public void DeleteAttachment()
    {
        var handler = GetFileHandler();
        var attachmentReference = GetAttachmentReference();
        if (attachmentReference is null || attachmentReference.GetID() <= 0)
        {
            return;
        }

        try
        {
            handler.DeleteResource(GetCompleteFileName(attachmentReference));
            // Remove from cache.
            MADAttachmentReference.ResetAttachmentReferenceCache(fileHandlerId, attachmentReference);
            // Delete reference.
            attachmentReference.DeleteEx(true, transactionName);
        }
        catch (Exception e)
        {
            throw new AdempiereException(e);
        }
    }

    private string GetCompleteFileName(MADAttachmentReference attachmentReference)
    {
        var fileName = attachmentReference.GetValidFileName();
        var validFolder = GetValidFolder(attachmentReference);
        var completePath = fileName;
        if (!Compiere.Util.Util.IsEmpty(validFolder))
        {
            completePath = AddSubFolder(validFolder, fileName!);
        }

        return completePath;
    }

    private string GetValidFolder(MADAttachmentReference attachmentReference)
    {
        var validFolder = "";
        // For attachment.
        var adAttachmentId = attachmentReference.Get_ValueAsInt(attachmentReference.GetColumnIndex("AD_Attachment_ID"));
        var adImageId = attachmentReference.Get_ValueAsInt(attachmentReference.GetColumnIndex("AD_Image_ID"));
        var adArchiveId = attachmentReference.Get_ValueAsInt(attachmentReference.GetColumnIndex("AD_Archive_ID"));
        if (adAttachmentId > 0)
        {
            validFolder = AddSubFolder(baseFolder, attachmentFolder!);
        }
        else if (adImageId > 0)
        {
            validFolder = AddSubFolder(baseFolder, imageFolder!);
        }
        else if (adArchiveId > 0)
        {
            validFolder = AddSubFolder(baseFolder, archiveFolder!);
        }

        return Compiere.Util.Util.IsEmpty(validFolder) ? "" : validFolder;
    }

    private static string AddSubFolder(string? baseFolder, string? subFolder)
    {
        var completePath = "";
        if (!Compiere.Util.Util.IsEmpty(baseFolder))
        {
            completePath = baseFolder!;
        }

        // Sub-folder.
        if (!Compiere.Util.Util.IsEmpty(completePath))
        {
            completePath = completePath + "/" + subFolder;
        }
        else
        {
            completePath = subFolder ?? "";
        }

        return completePath;
    }

    private MADAppRegistration? GetFileHandlerFromClient()
    {
        var clientInfo = MClientInfo.Get(context, clientId, transactionName);
        fileHandlerId = clientInfo.Get_ValueAsInt(clientInfo.GetColumnIndex("FileHandler_ID"));
        return MADAppRegistration.GetById(context, fileHandlerId, transactionName);
    }

    private IWebDav GetFileHandler()
    {
        if (fileHandler is not null)
        {
            return fileHandler;
        }

        MADAppRegistration? registration = null;
        if (fileHandlerId > 0)
        {
            registration = MADAppRegistration.GetById(context, fileHandlerId, transactionName);
        }
        else if (clientId >= 0)
        {
            if (IsValidForClient(clientId))
            {
                registration = GetFileHandlerFromClient();
            }
        }

        if (registration is null)
        {
            throw new AdempiereException("@AD_AppRegistration_ID@ @NotFound@");
        }

        // Process folders.
        ProcessFolder(registration);
        // Load.
        var supportedApi = AppSupportHandler.GetInstance()
            .GetAppSupport(MADAppRegistration.GetById(context, fileHandlerId, transactionName));
        if (supportedApi is null)
        {
            throw new AdempiereException("@AD_AppSupport_ID@ @NotFound@");
        }

        if (supportedApi is not IWebDav webDav)
        {
            throw new AdempiereException("@AD_AppSupport_ID@ @Unsupported@");
        }

        fileHandler = webDav;
        return fileHandler;
    }

    private void ProcessFolder(MADAppRegistration registration)
    {
        baseFolder = GetValidFolder(registration.GetParameterValue(BASE_FOLDER_PARAMETER));
        imageFolder = GetValidFolder(registration.GetParameterValue(IMAGE_FOLDER_PARAMETER));
        if (Compiere.Util.Util.IsEmpty(imageFolder))
        {
            imageFolder = "Images";
        }

        attachmentFolder = GetValidFolder(registration.GetParameterValue(ATTACHMENT_FOLDER_PARAMETER));
        if (Compiere.Util.Util.IsEmpty(attachmentFolder))
        {
            attachmentFolder = "Attachments";
        }

        archiveFolder = GetValidFolder(registration.GetParameterValue(ARCHIVE_FOLDER_PARAMETER));
        if (Compiere.Util.Util.IsEmpty(archiveFolder))
        {
            archiveFolder = "Archives";
        }

        tmpFolder = GetValidFolder(registration.GetParameterValue(TMP_FOLDER_PARAMETER));
        if (Compiere.Util.Util.IsEmpty(tmpFolder))
        {
            tmpFolder = "Tmp";
        }
    }

    private static string? GetValidFolder(string? folder)
    {
        if (Compiere.Util.Util.IsEmpty(folder))
        {
            return "";
        }

        // Java computes the trimmed value but discards it (upstream bug preserved).
        if (folder!.EndsWith('/'))
        {
            _ = folder[..^1];
        }

        return folder;
    }
}
