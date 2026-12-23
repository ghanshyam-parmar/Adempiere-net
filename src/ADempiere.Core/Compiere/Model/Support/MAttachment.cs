using System.IO.Compression;
using System.Text;
using System.Xml;
using Adempiere.Core.Domains.Models;
using Adempiere.Spin.Util;
using Compiere.Util;

namespace Compiere.Model.Support;

/// <summary>
/// Attachment model: one attachment can have multiple entries.
/// Port of <c>org.compiere.model.MAttachment</c>.
/// </summary>
/// <remarks>
/// Java extends the generated <c>X_AD_Attachment</c>; this port extends
/// <see cref="Adempiere.Core.Domains.Models.X_AD_Attachment"/>, the generated base that exists on disk. Java reads the
/// column-name constants from <c>I_AD_Attachment</c>; the generated C# base exposes the same constants.
/// <para>The generated C# class only emits setters for updateable columns, so the setters Java inherits for
/// <c>AD_Table_ID</c>, <c>Record_ID</c> and <c>BinaryData</c> are supplied here through <c>PO.Set_ValueNoCheck</c> (which
/// is what Java's generated setters do internally).</para>
/// <para>Documented substitutions / deviations:</para>
/// <list type="bullet">
/// <item><c>javax.xml.parsers</c>/<c>javax.xml.transform</c> (<c>DocumentBuilder</c>, <c>Element</c>, <c>NodeList</c>,
/// <c>Transformer</c>) and <c>org.spin.util.XMLUtils</c> are replaced by <see cref="XmlDocument"/>. The XMLUtils feature
/// hardening is not ported: .NET's XmlDocument defaults to a null resolver and prohibits DTDs.</item>
/// <item><c>java.nio.channels.FileChannel.transferTo</c> is replaced by <c>File.Copy</c>.
/// Java's <c>File.deleteOnExit</c> fallback has no .NET counterpart, so the failure is logged and the copy is used.</item>
/// <item><c>java.util.zip.ZipOutputStream</c> is replaced by <see cref="ZipArchive"/>: an archive comment cannot be
/// written through <see cref="ZipArchive"/>, and the per-entry compressed-size/ratio logging is replaced by the data
/// length because a ZIP entry's compressed size is not final until the archive is flushed.</item>
/// <item><c>java.util.Optional</c> is replaced by null checks. Where Java would dereference a null list or file
/// (throwing <c>NullPointerException</c>) the port fails gracefully (null/false) instead. <c>deleteEntry</c> and
/// <c>beforeDelete</c> load the entries first; Java dereferences their unguarded <c>items</c> field.</item>
/// <item>Java's <c>setClientOrg</c> override only calls <c>super</c>, so it is not repeated: PO's non-virtual
/// <c>SetClientOrg(int, int)</c> has the same behaviour.</item>
/// <item>Java's <c>getTextMsg</c> overrides the generated getter to trim the value. The generated C# value is a
/// non-virtual property, so the trimming is exposed as <see cref="GetTextMsg"/> instead.</item>
/// <item>The <c>main</c> test method is not ported.</item>
/// <item>PO's write path still skips LOB columns, so the payload is set on the object (as Java does) but its database
/// persistence waits for PO's LOB write support. The file-system and external-store paths are unaffected.</item>
/// </list>
/// </remarks>
public class MAttachment : X_AD_Attachment
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MAttachment));

    /// <summary>Indicator for no data.</summary>
    public const string NONE = ".";

    /// <summary>Indicator for zip data.</summary>
    public const string ZIP = "zip";

    /// <summary>Indicator for xml data (stored on the file system).</summary>
    public const string XML = "xml";

    /// <summary>Replaces the attachment root in the stored XML, so the root can be changed later.</summary>
    private const string ATTACHMENT_FOLDER_PLACEHOLDER = "%ATTACHMENT_FOLDER%";

    /// <summary>List of entry data.</summary>
    private List<MAttachmentEntry>? items;

    /// <summary>Whether this client stores attachments on the file system.</summary>
    private bool isStoreAttachmentsOnFileSystem;

    /// <summary>Attachment (root) path - used when the file system is used.</summary>
    private string? m_attachmentPathRoot = "";

    /// <summary>
    /// Gets the attachment for a table/record (the first one, in no specific order).
    /// </summary>
    /// <returns>The attachment or null.</returns>
    public static MAttachment? Get(IDictionary<string, object?> ctx, int adTableId, int recordId)
    {
        const string whereClause = COLUMNNAME_AD_Table_ID + "=? AND " + COLUMNNAME_Record_ID + "=?";
        return new Query(ctx, Table_Name, whereClause, null)
            .SetParameters(adTableId, recordId)
            .First<MAttachment>();
    }

    /// <summary>Standard constructor (Java's <c>MAttachment(Properties, int, String)</c>).</summary>
    public MAttachment(IDictionary<string, object?> ctx, int adAttachmentId, string? trxName = null)
        : base(ctx, adAttachmentId, trxName)
    {
        InitAttachmentStoreDetails(ctx, trxName);
    }

    /// <summary>New constructor for a table/record (Java's <c>MAttachment(Properties, int, int, String)</c>).</summary>
    public MAttachment(IDictionary<string, object?> ctx, int adTableId, int recordId, string? trxName = null)
        : this(ctx, Get(ctx, adTableId, recordId)?.GetID() ?? 0, trxName)
    {
        if (GetID() == 0)
        {
            SetAD_Table_ID(adTableId);
            SetRecord_ID(recordId);
        }
    }

    /// <summary>Load constructor (Java's <c>MAttachment(Properties, ResultSet, String)</c>).</summary>
    public MAttachment(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
        InitAttachmentStoreDetails(ctx, trxName);
    }

    /// <summary>
    /// Sets <c>AD_Table_ID</c> (Java's generated setter, omitted from the generated C# class because the column is not
    /// updateable).
    /// </summary>
    public void SetAD_Table_ID(int adTableId)
    {
        if (adTableId < 1)
        {
            Set_ValueNoCheck(COLUMNNAME_AD_Table_ID, null);
        }
        else
        {
            Set_ValueNoCheck(COLUMNNAME_AD_Table_ID, adTableId);
        }
    }

    /// <summary>
    /// Sets <c>Record_ID</c> (Java's generated setter, omitted from the generated C# class because the column is not
    /// updateable).
    /// </summary>
    public void SetRecord_ID(int recordId)
    {
        if (recordId < 0)
        {
            Set_ValueNoCheck(COLUMNNAME_Record_ID, null);
        }
        else
        {
            Set_ValueNoCheck(COLUMNNAME_Record_ID, recordId);
        }
    }

    /// <summary>Sets <c>BinaryData</c> (Java's generated setter; the generated C# property is read-only).</summary>
    private void SetBinaryData(byte[]? data) => Set_ValueNoCheck(COLUMNNAME_BinaryData, data);

    /// <summary>
    /// Reads whether the client stores attachments on the file system, and the attachment path root.
    /// </summary>
    /// <remarks>
    /// Java calls <c>MClient.isStoreAttachmentsOnFileSystem()</c>/<c>getWindowsAttachmentPath()</c>/
    /// <c>getUnixAttachmentPath()</c>. Those MClient methods are not on disk; the same generated AD_Client columns are
    /// read instead. The flag is read through <c>PO.Get_ValueAsBool</c> because a Yes/No column can materialize as either
    /// <c>"Y"</c>/<c>"N"</c> or a <c>bool</c>.
    /// </remarks>
    private void InitAttachmentStoreDetails(IDictionary<string, object?> ctx, string? trxName)
    {
        var client = new MClient(ctx, AD_Client_ID, trxName);
        isStoreAttachmentsOnFileSystem = client.Get_ValueAsBool(
            client.GetColumnIndex(X_AD_Client.COLUMNNAME_StoreAttachmentsOnFileSystem));
        if (!isStoreAttachmentsOnFileSystem)
        {
            return;
        }

        var pathRoot = Path.DirectorySeparatorChar == '\\'
            ? client.WindowsAttachmentPath
            : client.UnixAttachmentPath;
        if (string.IsNullOrEmpty(pathRoot))
        {
            Log.Severe("no attachmentPath defined");
            m_attachmentPathRoot = pathRoot;
            return;
        }

        if (!pathRoot.EndsWith(Path.DirectorySeparatorChar))
        {
            Log.Warning("attachment path doesn't end with " + Path.DirectorySeparatorChar);
            pathRoot += Path.DirectorySeparatorChar;
            Log.Fine(pathRoot);
        }

        m_attachmentPathRoot = pathRoot;
    }

    /// <summary>Adds to the text message (Java's <c>addTextMsg</c>).</summary>
    public void AddTextMsg(string? added)
    {
        var oldTextMsg = GetTextMsg();
        if (oldTextMsg is null)
        {
            TextMsg = added;
        }
        else if (added is not null)
        {
            TextMsg = oldTextMsg + added;
        }
    }

    /// <summary>The trimmed text message (port of Java's <c>getTextMsg</c> override).</summary>
    public string? GetTextMsg()
    {
        var msg = TextMsg;
        return msg?.Trim();
    }

    /// <summary>String representation (Java's <c>toString</c>).</summary>
    public override string ToString()
    {
        var sb = new StringBuilder("MAttachment[");
        sb.Append(AD_Attachment_ID).Append(",Title=").Append(Title)
            .Append(",Entries=").Append(GetEntryCount());
        for (var i = 0; i < GetEntryCount(); i++)
        {
            if (i == 0)
            {
                sb.Append(':');
            }
            else
            {
                sb.Append(',');
            }

            sb.Append(GetEntryName(i));
        }

        sb.Append(']');
        return sb.ToString();
    }

    /// <summary>Adds a file (Java's <c>addEntry(File)</c>).</summary>
    public bool AddEntry(FileInfo? file)
    {
        if (file is null)
        {
            Log.Warning("No File");
            return false;
        }

        var isDirectory = Directory.Exists(file.FullName);
        if (!file.Exists || isDirectory || !CanRead(file))
        {
            Log.Warning("not added - " + file.FullName
                + ", Exists=" + (file.Exists || isDirectory) + ", Directory=" + isDirectory);
            return false;
        }

        Log.Fine("addEntry - " + file.FullName);
        //
        var name = file.Name;
        // Validate Mime Type.
        if (!MimeType.IsValidMimeType(name))
        {
            Log.Severe("Invalid Mime Type for " + name + " only is allowed " + MimeType.GetAllowedFileTypes());
            Log.Severe("Restricted files " + MimeType.GetRestrictedFileTypes());
            return false;
        }

        var data = ReadFile(file);
        return AddEntry(name, data);
    }

    /// <summary>Adds binary data under a name (Java's <c>addEntry(String, byte[])</c>).</summary>
    public bool AddEntry(string? name, byte[]? data)
    {
        if (name is null || data is null)
        {
            return false;
        }

        return AddEntry(new MAttachmentEntry(name, data)); // random index
    }

    /// <summary>Adds an entry, replacing an existing entry with the same name (Java's <c>addEntry(MAttachmentEntry)</c>).</summary>
    public bool AddEntry(MAttachmentEntry? item)
    {
        var replaced = false;
        var retValue = false;
        if (item is null)
        {
            return false;
        }

        if (items is null)
        {
            LoadLOBData();
        }

        var list = items;
        if (list is null)
        {
            // Java would throw a NullPointerException here.
            return false;
        }

        for (var i = 0; i < list.Count; i++)
        {
            if (string.Equals(list[i].GetName(), item.GetName(), StringComparison.Ordinal))
            {
                list[i] = item;
                replaced = true;
            }
        }

        if (!replaced)
        {
            list.Add(item);
            retValue = true;
        }

        Log.Fine(item.ToStringX());
        SetBinaryData(Array.Empty<byte>()); // ATTENTION! HEAVY HACK HERE... Else it will not save :(
        return retValue || replaced;
    }

    /// <summary>Gets the entry at <paramref name="index"/>, or null (Java's <c>getEntry</c>).</summary>
    public MAttachmentEntry? GetEntry(int index)
    {
        if (items is null)
        {
            LoadLOBData();
        }

        var list = items;
        if (list is null || index < 0 || index >= list.Count)
        {
            return null;
        }

        return list[index];
    }

    /// <summary>Gets the entries as an array (Java's <c>getEntries</c>).</summary>
    public MAttachmentEntry[] GetEntries()
    {
        if (items is null)
        {
            LoadLOBData();
        }

        return items?.ToArray() ?? Array.Empty<MAttachmentEntry>();
    }

    /// <summary>Deletes the entry at <paramref name="index"/> (Java's <c>deleteEntry</c>).</summary>
    public bool DeleteEntry(int index)
    {
        if (items is null)
        {
            LoadLOBData();
        }

        var list = items;
        if (list is not null && index >= 0 && index < list.Count)
        {
            if (AttachmentUtil.GetInstance(GetCtx()).IsValidForClient(AD_Client_ID))
            {
                try
                {
                    var item = list[index];
                    AttachmentUtil.GetInstance(GetCtx())
                        .Clear()
                        .WithAttachmentId(AD_Attachment_ID)
                        .WithFileName(item.GetName())
                        .WithClientId(AD_Client_ID)
                        .DeleteAttachment();
                }
                catch (Exception e)
                {
                    Log.Warning("Error deleting attachment: " + e.Message);
                }
            }
            else if (isStoreAttachmentsOnFileSystem)
            {
                // Remove the files.
                var entry = list[index];
                var file = entry.GetFile();
                if (file is not null)
                {
                    Log.Fine("delete: " + file.FullName);
                    DeleteAttachmentFile(file);
                }
            }

            list.RemoveAt(index);
            Log.Config("Index=" + index + " - NewSize=" + list.Count);
            return true;
        }

        Log.Warning("Not deleted Index=" + index + " - Size=" + (items?.Count ?? 0));
        return false;
    }

    /// <summary>The number of entries (Java's <c>getEntryCount</c>).</summary>
    public int GetEntryCount()
    {
        if (items is null)
        {
            LoadLOBData();
        }

        return items?.Count ?? 0;
    }

    /// <summary>The entry name, with the attachment root stripped when the file system is used (Java's <c>getEntryName</c>).</summary>
    public string? GetEntryName(int index)
    {
        var item = GetEntry(index);
        if (item is null)
        {
            return null;
        }

        // Strip the path.
        var name = item.GetName();
        if (isStoreAttachmentsOnFileSystem)
        {
            name = name[(name.LastIndexOf(Path.DirectorySeparatorChar) + 1)..];
        }

        return name;
    }

    /// <summary>Dumps the entry names to the console (Java's <c>dumpEntryNames</c>).</summary>
    public void DumpEntryNames()
    {
        if (items is null)
        {
            LoadLOBData();
        }

        var list = items;
        if (list is null || list.Count == 0)
        {
            Console.WriteLine("- no entries -");
            return;
        }

        Console.WriteLine("- entries: " + list.Count);
        for (var i = 0; i < list.Count; i++)
        {
            Console.WriteLine("  - " + GetEntryName(i));
        }
    }

    /// <summary>The entry data, or null (Java's <c>getEntryData</c>).</summary>
    public byte[]? GetEntryData(int index) => GetEntry(index)?.GetData();

    /// <summary>Gets the entry file with the given name (Java's <c>getEntryFile(int, String)</c>).</summary>
    public FileInfo? GetEntryFile(int index, string? fileName) => GetEntry(index)?.GetFile(fileName);

    /// <summary>Gets the entry file with the given file (Java's <c>getEntryFile(int, File)</c>).</summary>
    public FileInfo? GetEntryFile(int index, FileInfo file) => GetEntry(index)?.GetFile(file);

    /// <summary>
    /// Saves the entry data into the external attachment store when the client uses one; otherwise nothing is saved here.
    /// (Java's <c>saveLOBData</c>.)
    /// </summary>
    private bool SaveLOBData()
    {
        var list = items;
        if (list is null || list.Count == 0)
        {
            SetBinaryData(null);
            return true;
        }

        if (AttachmentUtil.GetInstance(GetCtx()).IsValidForClient(AD_Client_ID))
        {
            foreach (var item in list)
            {
                try
                {
                    AttachmentUtil.GetInstance(GetCtx())
                        .Clear()
                        .WithAttachmentId(AD_Attachment_ID)
                        .WithFileName(item.GetName())
                        .WithClientId(AD_Client_ID)
                        .WithData(item.GetData())
                        .WithTansactionName(Get_TrxName())
                        .SaveAttachment();
                }
                catch (Exception e)
                {
                    Log.Warning("Error saving attachment: " + e.Message);
                }
            }

            return true;
        }

        return true;
    }

    /// <summary>Saves the entry data in zip format into the database (Java's <c>saveLOBDataToDB</c>).</summary>
    private bool SaveLOBDataToDB()
    {
        var list = items;
        if (list is null || list.Count == 0)
        {
            SetBinaryData(null);
            return true;
        }

        try
        {
            using var outStream = new MemoryStream();
            using (var zip = new ZipArchive(outStream, ZipArchiveMode.Create, leaveOpen: true))
            {
                foreach (var item in list)
                {
                    var entry = zip.CreateEntry(item.GetName(), CompressionLevel.SmallestSize);
                    entry.LastWriteTime = DateTimeOffset.Now;
                    var data = item.GetData();
                    if (data is null)
                    {
                        // Java dereferences the null array; the exception aborts the save with no binary data.
                        Log.Severe("No data for " + item.GetName());
                        SetBinaryData(null);
                        return false;
                    }

                    using var entryStream = entry.Open();
                    entryStream.Write(data, 0, data.Length);
                    Log.Fine(entry.FullName + " - " + data.Length + " B");
                }
            }

            var zipData = outStream.ToArray();
            Log.Fine("Length=" + zipData.Length);
            SetBinaryData(zipData);
            return true;
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "saveLOBData", e);
        }

        SetBinaryData(null);
        return false;
    }

    /// <summary>Saves the entry data to the file system as an XML descriptor (Java's <c>saveLOBDataToFileSystem</c>).</summary>
    private bool SaveLOBDataToFileSystem()
    {
        var pathRoot = m_attachmentPathRoot;
        if (string.IsNullOrEmpty(pathRoot))
        {
            Log.Severe("no attachmentPath defined");
            return false;
        }

        var list = items;
        if (list is null || list.Count == 0)
        {
            SetBinaryData(null);
            return true;
        }

        try
        {
            var document = new XmlDocument();
            var declaration = document.CreateXmlDeclaration("1.0", "UTF-8", "yes");
            document.AppendChild(declaration);
            var root = document.CreateElement("attachments");
            document.AppendChild(root);
            // Create the XML entries.
            for (var i = 0; i < list.Count; i++)
            {
                Log.Fine(list[i].ToString());
                var entryFile = list[i].GetFile();
                if (entryFile is null)
                {
                    // Java dereferences the null File; the failure aborts the save with no binary data.
                    Log.Severe("no data for attachment entry " + i);
                    SetBinaryData(null);
                    return false;
                }

                var path = entryFile.FullName;
                var storedFilePath = path;
                // If local file - copy to central attachment folder.
                Log.Fine(path + " - " + pathRoot);
                if (!path.StartsWith(pathRoot, StringComparison.Ordinal))
                {
                    Log.Fine("move file: " + path);
                    try
                    {
                        // Create the destination folder.
                        var destFolderPath = pathRoot + Path.DirectorySeparatorChar + GetAttachmentPathSnippet();
                        if (!Directory.Exists(destFolderPath))
                        {
                            try
                            {
                                Directory.CreateDirectory(destFolderPath);
                            }
                            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
                            {
                                Log.Warning("unable to create folder: " + destFolderPath);
                            }
                        }

                        var destFilePath = pathRoot + Path.DirectorySeparatorChar
                            + GetAttachmentPathSnippet() + Path.DirectorySeparatorChar + entryFile.Name;

                        File.Copy(entryFile.FullName, destFilePath, overwrite: true);
                        if (entryFile.Exists)
                        {
                            try
                            {
                                entryFile.Delete();
                            }
                            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
                            {
                                // Java falls back to deleteOnExit, which has no .NET equivalent.
                                Log.Warning("unable to delete " + entryFile.FullName);
                            }
                        }

                        entryFile = new FileInfo(destFilePath);
                        storedFilePath = entryFile.FullName;
                    }
                    catch (IOException)
                    {
                        Log.Severe("unable to copy file " + path + " to " + pathRoot
                            + Path.DirectorySeparatorChar + GetAttachmentPathSnippet());
                    }
                }

                var entry = document.CreateElement("entry");
                entry.SetAttribute("name", GetEntryName(i) ?? string.Empty);
                // Java uses entryFile.getAbsolutePath() here; storedFilePath tracks the post-copy destination.
                var filePathToStore = storedFilePath.Replace(pathRoot, ATTACHMENT_FOLDER_PLACEHOLDER);
                Log.Fine(filePathToStore);
                entry.SetAttribute("file", filePathToStore);
                root.AppendChild(entry);
            }

            using var bos = new MemoryStream();
            document.Save(bos);
            var xmlData = bos.ToArray();
            Log.Fine(Encoding.UTF8.GetString(xmlData));
            SetBinaryData(xmlData);
            return true;
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "saveLOBData", e);
        }

        SetBinaryData(null);
        return false;
    }

    /// <summary>Loads the data into the local entry list (Java's <c>loadLOBData</c>).</summary>
    private bool LoadLOBData()
    {
        // Reset.
        var list = new List<MAttachmentEntry>();
        items = list;
        var attachmentUtil = AttachmentUtil.GetInstance(GetCtx());
        if (attachmentUtil.IsValidForClient(AD_Client_ID))
        {
            try
            {
                foreach (var fileName in attachmentUtil
                             .Clear()
                             .WithAttachmentId(AD_Attachment_ID)
                             .WithClientId(AD_Client_ID)
                             .GetFileNameListFromAttachment())
                {
                    try
                    {
                        var data = AttachmentUtil.GetInstance(GetCtx())
                            .Clear()
                            .WithAttachmentId(AD_Attachment_ID)
                            .WithFileName(fileName)
                            .WithClientId(AD_Client_ID)
                            .GetAttachment();
                        if (data is not null)
                        {
                            var entry = new MAttachmentEntry(fileName, data, list.Count + 1);
                            list.Add(entry);
                        }
                    }
                    catch (Exception e)
                    {
                        Log.Warning("Error Loading attachment: " + e.Message);
                    }
                }
            }
            catch (Exception e)
            {
                Log.Warning("Error loading attachment: " + e.Message);
            }

            return true;
        }

        if (isStoreAttachmentsOnFileSystem)
        {
            return LoadLOBDataFromFileSystem();
        }

        return LoadLOBDataFromDB();
    }

    /// <summary>Loads the data from the database (Java's <c>loadLOBDataFromDB</c>).</summary>
    private bool LoadLOBDataFromDB()
    {
        // Reset.
        var list = new List<MAttachmentEntry>();
        items = list;
        //
        var data = BinaryData;
        if (data is null)
        {
            return true;
        }

        Log.Fine("ZipSize=" + data.Length);
        if (data.Length == 0)
        {
            return true;
        }

        // Old format - single file.
        if (!ZIP.Equals(Title))
        {
            list.Add(new MAttachmentEntry(Title, data, 1));
            return true;
        }

        try
        {
            using var input = new MemoryStream(data);
            using var zip = new ZipArchive(input, ZipArchiveMode.Read);
            foreach (var entry in zip.Entries)
            {
                var name = entry.FullName;
                using var outStream = new MemoryStream();
                using (var zipStream = entry.Open())
                {
                    var buffer = new byte[2048];
                    var length = zipStream.Read(buffer, 0, buffer.Length);
                    while (length > 0)
                    {
                        outStream.Write(buffer, 0, length);
                        length = zipStream.Read(buffer, 0, buffer.Length);
                    }
                }

                //
                var dataEntry = outStream.ToArray();
                var compressedSize = entry.CompressedLength;
                var size = entry.Length;
                var percent = size == 0 ? 0 : compressedSize * 100 / size;
                Log.Fine(name + " - size=" + dataEntry.Length + " - zip="
                    + compressedSize + "(" + size + ") " + percent + "%");
                //
                list.Add(new MAttachmentEntry(name, dataEntry, list.Count + 1));
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "loadLOBData", e);
            items = null;
            return false;
        }

        return true;
    }

    /// <summary>Loads the data from the file system XML descriptor (Java's <c>loadLOBDataFromFileSystem</c>).</summary>
    private bool LoadLOBDataFromFileSystem()
    {
        var pathRoot = m_attachmentPathRoot;
        if (string.IsNullOrEmpty(pathRoot))
        {
            Log.Severe("no attachmentPath defined");
            return false;
        }

        // Reset.
        var list = new List<MAttachmentEntry>();
        items = list;
        //
        var data = BinaryData;
        if (data is null)
        {
            return true;
        }

        Log.Fine("TextFileSize=" + data.Length);
        if (data.Length == 0)
        {
            return true;
        }

        try
        {
            using var input = new MemoryStream(data);
            var document = new XmlDocument { XmlResolver = null };
            document.Load(input);
            var entries = document.GetElementsByTagName("entry");
            for (var i = 0; i < entries.Count; i++)
            {
                var entryNode = entries.Item(i);
                if (entryNode is null)
                {
                    Log.Severe("no filename for entry " + i);
                    items = null;
                    return false;
                }

                var attributes = entryNode.Attributes;
                var fileNode = attributes?.GetNamedItem("file");
                var nameNode = attributes?.GetNamedItem("name");
                if (fileNode is null || nameNode is null)
                {
                    Log.Severe("no filename for entry " + i);
                    items = null;
                    return false;
                }

                Log.Fine("name: " + nameNode.Value);
                var filePath = fileNode.Value;
                Log.Fine("filePath: " + filePath);
                if (filePath is not null)
                {
                    // Java uses replaceFirst with the regex-escaped root; the placeholder occurs once.
                    filePath = filePath.Replace(ATTACHMENT_FOLDER_PLACEHOLDER, pathRoot);
                    // Just to be sure...
                    var replaceSeparator = Path.DirectorySeparatorChar;
                    if (replaceSeparator != '/')
                    {
                        replaceSeparator = '\\';
                    }

                    filePath = filePath.Replace('/', replaceSeparator).Replace('\\', replaceSeparator);
                }

                Log.Fine("filePath: " + filePath);
                if (filePath is null || !File.Exists(filePath))
                {
                    Log.Severe("file not found: " + (filePath ?? string.Empty));
                    continue;
                }

                // Read files into byte[].
                var dataEntry = new byte[(int)new FileInfo(filePath).Length];
                try
                {
                    using var fileInputStream = new FileStream(filePath, FileMode.Open, FileAccess.Read);
                    fileInputStream.Read(dataEntry, 0, dataEntry.Length);
                }
                catch (FileNotFoundException)
                {
                    Log.Severe("File Not Found.");
                }
                catch (IOException e)
                {
                    Log.Severe("Error Reading The File." + e.Message);
                }

                var entry = new MAttachmentEntry(filePath, dataEntry, list.Count + 1);
                list.Add(entry);
            }
        }
        catch (XmlException sxe)
        {
            // Java unwraps SAXException.getException() and logs its message; XmlException carries the parse detail.
            Log.Severe(sxe.Message);
        }
        catch (IOException ioe)
        {
            Log.Severe(ioe.Message);
        }

        return true;
    }

    /// <summary>
    /// Returns a path snippet containing client, organization, table and record id (Java's
    /// <c>getAttachmentPathSnippet</c>).
    /// </summary>
    private string GetAttachmentPathSnippet()
    {
        var separator = Path.DirectorySeparatorChar.ToString();
        return AD_Client_ID + separator
            + AD_Org_ID + separator
            + AD_Table_ID + separator
            + Get_ValueAsInt(GetColumnIndex(COLUMNNAME_Record_ID));
    }

    /// <summary>Before Save (Java's <c>beforeSave</c>).</summary>
    protected override bool BeforeSave(bool newRecord)
    {
        if (isStoreAttachmentsOnFileSystem)
        {
            if (Title is null || Title != XML)
            {
                Title = XML;
            }
        }
        else
        {
            if (Title is null || Title != ZIP)
            {
                Title = ZIP;
            }
        }

        if (!AttachmentUtil.GetInstance(GetCtx()).IsValidForClient(AD_Client_ID))
        {
            if (isStoreAttachmentsOnFileSystem)
            {
                return SaveLOBDataToFileSystem();
            }

            return SaveLOBDataToDB();
        }

        return base.BeforeSave(newRecord);
    }

    /// <inheritdoc />
    protected override bool AfterSave(bool newRecord, bool success) => SaveLOBData(); // save in BinaryData

    /// <summary>Before Delete (Java's <c>beforeDelete</c>).</summary>
    protected override bool BeforeDelete()
    {
        if (AttachmentUtil.GetInstance(GetCtx()).IsValidForClient(AD_Client_ID))
        {
            if (items is null)
            {
                LoadLOBData();
            }

            var list = items;
            if (list is not null)
            {
                foreach (var item in list)
                {
                    try
                    {
                        AttachmentUtil.GetInstance(GetCtx())
                            .Clear()
                            .WithAttachmentId(AD_Attachment_ID)
                            .WithFileName(item.GetName())
                            .WithClientId(AD_Client_ID)
                            .WithTansactionName(Get_TrxName())
                            .DeleteAttachment();
                    }
                    catch (Exception e)
                    {
                        Log.Warning("Error deleting attachment: " + e.Message);
                    }
                }
            }

            return true;
        }

        if (isStoreAttachmentsOnFileSystem)
        {
            // Delete all attachment files and folder.
            if (items is null)
            {
                LoadLOBData();
            }

            var list = items;
            if (list is not null)
            {
                foreach (var entry in list)
                {
                    DeleteAttachmentFile(entry.GetFile());
                }
            }

            var folderPath = (m_attachmentPathRoot ?? "") + GetAttachmentPathSnippet();
            if (Directory.Exists(folderPath))
            {
                try
                {
                    Directory.Delete(folderPath);
                }
                catch (IOException)
                {
                    Log.Warning("unable to delete " + folderPath);
                }
                catch (UnauthorizedAccessException)
                {
                    Log.Warning("unable to delete " + folderPath);
                }
            }
        }

        return true;
    }

    /// <summary>Updates an existing entry from a file (Java's <c>updateEntry(int, File)</c>).</summary>
    public bool UpdateEntry(int i, FileInfo? file)
    {
        if (file is null)
        {
            Log.Warning("No File");
            return false;
        }

        var isDirectory = Directory.Exists(file.FullName);
        if (!file.Exists || isDirectory || !CanRead(file))
        {
            Log.Warning("not added - " + file.FullName
                + ", Exists=" + (file.Exists || isDirectory) + ", Directory=" + isDirectory);
            return false;
        }

        Log.Fine("updateEntry - " + file.FullName);
        //
        var data = ReadFile(file);
        return UpdateEntry(i, data);
    }

    /// <summary>Updates an existing entry's data (Java's <c>updateEntry(int, byte[])</c>).</summary>
    public bool UpdateEntry(int i, byte[]? data)
    {
        var entry = GetEntry(i);
        if (entry is null)
        {
            return false;
        }

        entry.SetData(data);
        return true;
    }

    /// <summary>Reads a file into a byte array, logging and returning null on I/O failure.</summary>
    /// <remarks>
    /// Java uses <c>FileInputStream.read</c> and checks for <c>-1</c>; a .NET <c>Stream.Read</c>
    /// returns 0 at end of stream, so the loop tests for a positive count.
    /// </remarks>
    private static byte[]? ReadFile(FileInfo file)
    {
        try
        {
            using var input = new FileStream(file.FullName, FileMode.Open, FileAccess.Read);
            using var output = new MemoryStream();
            var buffer = new byte[1024 * 8]; // 8kB
            int length;
            while ((length = input.Read(buffer, 0, buffer.Length)) > 0)
            {
                output.Write(buffer, 0, length);
            }

            return output.ToArray();
        }
        catch (IOException ioe)
        {
            Log.Log(LogLevel.Severe, "(file)", ioe);
            return null;
        }
    }

    /// <summary>Whether the file can be opened for reading (Java's <c>File.canRead</c>).</summary>
    private static bool CanRead(FileInfo file)
    {
        try
        {
            using var stream = new FileStream(file.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            return true;
        }
        catch (IOException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>Deletes an attachment file, logging failures the way Java logs a failed <c>File.delete()</c>.</summary>
    private static void DeleteAttachmentFile(FileInfo? file)
    {
        if (file is null || !file.Exists)
        {
            return;
        }

        try
        {
            file.Delete();
        }
        catch (IOException e)
        {
            Log.Warning("unable to delete " + file.FullName + ": " + e.Message);
        }
        catch (UnauthorizedAccessException e)
        {
            Log.Warning("unable to delete " + file.FullName + ": " + e.Message);
        }
    }
}
