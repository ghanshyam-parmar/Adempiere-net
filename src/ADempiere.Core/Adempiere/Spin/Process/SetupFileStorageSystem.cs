using Adempiere.Spin.Util;
using Compiere.Model;
using Compiere.Model.Support;
using Compiere.Util;

namespace Adempiere.Spin.Process;

/// <summary>
/// Setup External Storage for Files.
/// Port of <c>org.spin.process.SetupFileStorageSystem</c> (178 lines) plus its generated parent
/// <c>org.spin.process.SetupFileStorageSystemAbstract</c> (82 lines, ported in
/// <see cref="SetupFileStorageSystemAbstract"/>).
/// </summary>
/// <remarks>
/// <para>Line-for-line port. Language mappings: <c>AtomicInteger</c> → <see cref="int"/> (single-threaded:
/// <see cref="Trx.Run(Action{string})"/> executes the callback synchronously);
/// <c>java.util.Arrays.asList(...).forEach</c> → <c>foreach</c>;
/// <c>java.io.File</c>-free here; <c>e.getLocalizedMessage()</c> → <see cref="Exception.Message"/>.</para>
/// <para>Substitutions and gaps:</para>
/// <list type="bullet">
/// <item><c>org.spin.util.AttachmentUtil</c> is the ported <see cref="AttachmentUtil"/>; its fluent
/// <c>withData/withAttachmentId/withImageId/withArchiveId/withFileName/withDescription/withFileHandlerId</c> calls
/// become the ported <c>With*</c> members and <c>saveAttachment()</c> becomes <see cref="AttachmentUtil.SaveAttachment"/>.</item>
/// <item><c>DB.getKeyNamePairs(sql, false, params...)</c> → <see cref="DB.GetKeyNamePairs"/> returning
/// <see cref="KeyNamePair"/>[]; <c>KeyNamePair.getKey()</c> → the ported <c>Key</c> property.</item>
/// <item><c>Trx.run(new TrxRunnable(){...})</c> → the ported <see cref="Trx.Run(Action{string})"/> overload; the
/// callback's <c>trxName</c> is the same value Java passes to <c>run(String trxName)</c>.</item>
/// <item><c>MAttachment.getEntries()</c>/<c>MAttachmentEntry.getName()/getData()</c> → the ported
/// <see cref="MAttachment.GetEntries"/>/<see cref="MAttachmentEntry.GetName"/>/<see cref="MAttachmentEntry.GetData"/>.
/// <c>MImage.get</c>/<c>getName</c>/<c>getData</c> and <c>MArchive</c> construction/name/binary data use the ported
/// members; the generated <c>AD_Image_ID</c>/<c>AD_Archive_ID</c> column properties replace the Java getters.</item>
/// <item><c>MClientInfo.get(ctx, clientId, trxName)</c> → <see cref="MClientInfo.Get(IDictionary{string,object?},int,string?)"/>;
/// <c>setFileHandler_ID</c> → the generated <c>FileHandler_ID</c> column property, <c>saveEx()</c> →
/// <see cref="Compiere.Model.PO.SaveEx()"/>.</item>
/// <item><c>Msg.getMsg(ctx, ...)</c> → <see cref="Msg.GetMsg(IDictionary{string,object?},string?)"/>;
/// <c>log.warning</c> → <see cref="CLogger.Warning"/>; <c>addLog(String)</c> →
/// <see cref="Compiere.Process.SvrProcess.AddLog(string?)"/>.</item>
/// </list>
/// </remarks>
public class SetupFileStorageSystem : SetupFileStorageSystemAbstract
{
    /// <summary>Processed Files.</summary>
    private int processed;

    /// <summary>Ignored Files.</summary>
    private int ignored;

    /// <summary>Errors.</summary>
    private int errors;

    /// <inheritdoc />
    protected override string? DoIt()
    {
        //	Add Attachment
        MigrateAttachment();
        //	Add Image
        MigrateImage();
        //	Add Archive
        MigrateArchive();
        //	Set App Registration to Client Info
        if (errors == 0)
        {
            var clientInfo = MClientInfo.Get(GetCtx(), GetAD_Client_ID(), Get_TrxName());
            clientInfo.FileHandler_ID = GetFileHandlerId();
            clientInfo.SaveEx();
        }

        return "@Processed@ (" + processed + ") @Ignored@ (" + ignored + ") @Errors@ (" + errors + ")";
    }

    /// <summary>
    /// Add attachment.
    /// </summary>
    private void MigrateAttachment()
    {
        AddLog("@AD_Attachment_ID@");
        var attachmentArray = DB.GetKeyNamePairs("SELECT AD_Attachment_ID, UUID "
                                                + "FROM AD_Attachment "
                                                + "WHERE AD_Client_ID = ?", false, GetAD_Client_ID());
        foreach (var attachmentPair in attachmentArray)
        {
            Trx.Run(trxName =>
            {
                foreach (var entry in new MAttachment(GetCtx(), attachmentPair.Key, trxName).GetEntries())
                {
                    //	Find existing reference
                    var attachmentReferenceId = DB.GetSQLValue(trxName, "SELECT AD_AttachmentReference_ID "
                                                                     + "FROM AD_AttachmentReference "
                                                                     + "WHERE AD_Attachment_ID = ? "
                                                                     + "AND FileName = ? "
                                                                     + "AND FileHandler_ID = ?",
                        attachmentPair.Key, entry.GetName(), GetAppSupportId());
                    if (attachmentReferenceId < 0)
                    {
                        try
                        {
                            AttachmentUtil.GetInstance(GetCtx())
                                .WithData(entry.GetData())
                                .WithAttachmentId(attachmentPair.Key)
                                .WithFileName(entry.GetName())
                                .WithDescription(Msg.GetMsg(GetCtx(), "CreatedFromSetupExternalStorage"))
                                .WithFileHandlerId(GetFileHandlerId())
                                .SaveAttachment();
                            AddLog(entry.GetName() + ": @Ok@");
                            processed = processed + 1;
                        }
                        catch (Exception e)
                        {
                            log.Warning("Error: " + e.Message);
                            AddLog("@ErrorProcessingFile@ " + entry.GetName() + ": " + e.Message);
                            errors = errors + 1;
                        }
                    }
                    else
                    {
                        AddLog(entry.GetName() + ": @Ignored@");
                        ignored = ignored + 1;
                    }
                }
            });
        }
    }

    /// <summary>
    /// Add images.
    /// </summary>
    private void MigrateImage()
    {
        AddLog("@AD_Image_ID@");
        var imageArray = DB.GetKeyNamePairs("SELECT AD_Image_ID, Name "
                                            + "FROM AD_Image "
                                            + "WHERE AD_Client_ID = ? "
                                            + "AND NOT EXISTS(SELECT 1 FROM AD_AttachmentReference ar WHERE ar.AD_Image_ID = AD_Image.AD_Image_ID AND ar.FileHandler_ID = ?)",
            false, GetAD_Client_ID(), GetAppSupportId());
        foreach (var imagePair in imageArray)
        {
            Trx.Run(trxName =>
            {
                var image = MImage.Get(GetCtx(), imagePair.Key);
                try
                {
                    AttachmentUtil.GetInstance(GetCtx())
                        .WithData(image.GetData())
                        .WithImageId(image.AD_Image_ID)
                        .WithFileName(image.Name)
                        .WithDescription(Msg.GetMsg(GetCtx(), "CreatedFromSetupExternalStorage"))
                        .WithFileHandlerId(GetFileHandlerId())
                        .SaveAttachment();
                    AddLog(image.Name + ": @Ok@");
                    processed = processed + 1;
                }
                catch (Exception e)
                {
                    log.Warning("Error: " + e.Message);
                    AddLog("@ErrorProcessingFile@ " + image.Name + ": " + e.Message);
                    errors = errors + 1;
                }
            });
        }
    }

    /// <summary>
    /// Add archive.
    /// </summary>
    private void MigrateArchive()
    {
        AddLog("@AD_Archive_ID@");
        var archiveArray = DB.GetKeyNamePairs("SELECT AD_Archive_ID, Name "
                                              + "FROM AD_Archive "
                                              + "WHERE AD_Client_ID = ? "
                                              + "AND NOT EXISTS(SELECT 1 FROM AD_AttachmentReference ar WHERE ar.AD_Archive_ID = AD_Archive.AD_Archive_ID AND ar.FileHandler_ID = ?)",
            false, GetAD_Client_ID(), GetAppSupportId());
        foreach (var archivePair in archiveArray)
        {
            Trx.Run(trxName =>
            {
                var archive = new MArchive(GetCtx(), archivePair.Key, trxName);
                try
                {
                    var fileName = archive.Name + ".pdf";
                    AttachmentUtil.GetInstance(GetCtx())
                        .WithData(archive.GetBinaryData())
                        .WithArchiveId(archive.AD_Archive_ID)
                        .WithFileName(fileName)
                        .WithDescription(Msg.GetMsg(GetCtx(), "CreatedFromSetupExternalStorage"))
                        .WithFileHandlerId(GetFileHandlerId())
                        .SaveAttachment();
                    AddLog(fileName + ": @Ok@");
                    processed = processed + 1;
                }
                catch (Exception e)
                {
                    log.Warning("Error: " + e.Message);
                    AddLog("@ErrorProcessingFile@ " + archive.Name + ": " + e.Message);
                    errors = errors + 1;
                }
            });
        }
    }
}
