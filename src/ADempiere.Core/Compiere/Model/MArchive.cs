using System.Data.Common;
using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Adempiere.Spin.Util;
using Compiere.Print;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Archive Model (attachments/archives of reports and documents).
/// Port of <c>org.compiere.model.MArchive</c> (606 lines).
/// </summary>
/// <remarks>
/// <para>Staged: written into <c>Compiere.Model.Stage6</c>; <c>ADempiere.Core.csproj</c> currently excludes
/// <c>Compiere/Model/Stage6/**</c> from compilation, so this file is staged rather than built.</para>
/// <para>Rebase note: the ported document/generated models that previously had to substitute this class with the
/// generated <see cref="X_AD_Archive"/> row can now be rebased onto this model (Java has a real <c>MArchive</c>;
/// this fills that gap).</para>
/// <para>Java -&gt; C# substitutions:</para>
/// <list type="bullet">
/// <item><description><c>java.util.Properties</c> -&gt; <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>java.sql.ResultSet</c> -&gt; <see cref="DbDataReader"/>;
/// <c>java.sql.PreparedStatement</c> -&gt; <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?)"/>;
/// <c>java.io.File</c>/<c>FileInputStream</c>/<c>FileOutputStream</c>/<c>BufferedOutputStream</c> -&gt;
/// <see cref="File"/>/<see cref="FileInfo"/>/<see cref="DirectoryInfo"/> and <see cref="File.WriteAllBytes(string, byte[])"/>;
/// <c>java.util.zip.ZipInputStream</c>/<c>ZipOutputStream</c> -&gt; <see cref="ZipArchive"/>.</description></item>
/// <item><description><c>org.spin.util.AttachmentUtil</c> is ported as <see cref="AttachmentUtil"/>; every
/// <c>AttachmentUtil.getInstance()</c> call maps to <see cref="AttachmentUtil.GetInstance()"/> exactly where Java
/// uses it.</description></item>
/// <item><description><c>org.spin.util.XMLUtils</c> (a thin wrapper that adds the secure-processing features to
/// <c>DocumentBuilderFactory</c>/<c>TransformerFactory</c>) and the <c>org.w3c.dom</c>/<c>javax.xml</c> DOM API are not
/// ported. The XML archive marker is read and written with <see cref="XDocument"/>/<see cref="XElement"/> (LINQ to
/// XML), which is the .NET equivalent; the secure-processing features have no .NET counterpart and are unnecessary
/// because <see cref="XDocument"/> does not resolve external entities by default. The generated XML declaration is
/// UTF-8 with <c>standalone="yes"</c> (Java sets <c>setXmlStandalone(true)</c>).</description></item>
/// <item><description><c>MClient.isStoreArchiveOnFileSystem()</c>/<c>getWindowsArchivePath()</c>/
/// <c>getUnixArchivePath()</c> are not methods of the ported <see cref="MClient"/>; the same values are read from the
/// generated client row (<c>StoreArchiveOnFileSystem</c>, <c>WindowsArchivePath</c>, <c>UnixArchivePath</c>).</description></item>
/// <item><description><c>java.util.zip</c>'s <c>ZipOutputStream.setComment("adempiere")</c> has no
/// <see cref="ZipArchive"/> counterpart in the targeted framework, so the zip comment is not written (the archive is
/// read back by entry index, as Java does, so the comment has no effect on the round trip). The log line that divides
/// by <c>entry.getSize()</c> guards the zero case instead of raising Java's <c>ArithmeticException</c>.</description></item>
/// <item><description>Java returns <c>java.io.File</c> nowhere in this class; <c>java.io.InputStream</c> -&gt;
/// <see cref="Stream"/>; <c>Integer</c> -&gt; <see cref="int"/>?; <c>IllegalArgumentException</c> -&gt;
/// <see cref="ArgumentException"/>; <c>serialVersionUID</c> is omitted.</description></item>
/// <item><description><c>getBinaryDataFromFileSystem</c> parses the XML entry with
/// <see cref="XDocument.Load(Stream)"/> and replaces the <c>%ARCHIVE_FOLDER%</c> placeholder with a
/// <see cref="MatchEvaluator"/> (Java's regex replacement escaping is unnecessary); separators are normalised with
/// <see cref="string.Replace(string, string)"/> exactly as Java does. Java throws an NPE when the XML has no
/// <c>entry</c> element; the port logs the same <c>severe</c> message and returns <see langword="null"/> so no
/// NullReferenceException escapes.</description></item>
/// </list>
/// <para>Gaps: <c>PrintInfo</c> is ported (<see cref="Compiere.Print.PrintInfo"/>), so the print-info constructor is
/// complete. <c>serialVersionUID</c> and the Java <c>File.createTempFile</c> calls do not exist in this class.</para>
/// <para>Attachment helpers: Java's <c>MArchive</c> does not use <c>MAttachment</c> (that is the <c>AD_Attachment</c>
/// model) — archives go through <see cref="AttachmentUtil"/> or the zip/file-system path below, and the ported
/// <see cref="Compiere.Model.Support.MAttachment"/> is therefore not involved, exactly as in Java. The ported
/// <see cref="ZipUtil"/> is a zip-*file* reader helper and is not used either, because Java's <c>MArchive</c> does an
/// in-memory <c>ZipInputStream</c>/<c>ZipOutputStream</c> round trip that <see cref="ZipArchive"/> reproduces without
/// touching disk.</para>
/// </remarks>
public class MArchive : X_AD_Archive
{
    /// <summary>Logger.</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MArchive));

    /// <summary>Inflated size.</summary>
    private int? m_inflated;

    /// <summary>Deflated size.</summary>
    private int? m_deflated;

    /// <summary>Binary data.</summary>
    private byte[]? data;

    /// <summary>Whether this client stores archives on the file system.</summary>
    private bool isStoreArchiveOnFileSystem;

    /// <summary>Archive (root) path - used when the file system is used.</summary>
    private string m_archivePathRoot = "";

    /// <summary>
    /// String that replaces the archive root in the stored xml file, to allow changing the attachment root.
    /// </summary>
    private const string ARCHIVE_FOLDER_PLACEHOLDER = "%ARCHIVE_FOLDER%";

    /// <summary>Gets the archives of the current client.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="whereClause">Optional where clause (starting with AND).</param>
    /// <returns>The archives.</returns>
    public static MArchive[] Get(IDictionary<string, object?> ctx, string? whereClause)
    {
        var list = new List<MArchive>();
        var sql = "SELECT * FROM AD_Archive WHERE AD_Client_ID=?";
        if (whereClause is not null && whereClause.Length > 0)
        {
            sql += whereClause;
        }

        sql += " ORDER BY Created";

        try
        {
            using var statement = DB.PrepareStatement(sql, [Env.GetAD_Client_ID(ctx)], null);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new MArchive(ctx, reader, null));
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, sql, e);
        }

        if (list.Count == 0)
        {
            s_log.Fine(sql);
        }
        else
        {
            s_log.Finer(sql);
        }

        //
        return [.. list];
    } // get

    /// <summary>Standard constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="adArchiveId">Archive id.</param>
    /// <param name="trxName">Transaction.</param>
    public MArchive(IDictionary<string, object?> ctx, int adArchiveId, string? trxName = null)
        : base(ctx, adArchiveId, trxName)
    {
        InitArchiveStoreDetails(ctx, trxName);
    } // MArchive

    /// <summary>Load constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="reader">Current reader row.</param>
    /// <param name="trxName">Transaction.</param>
    public MArchive(IDictionary<string, object?> ctx, DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
        InitArchiveStoreDetails(ctx, trxName);
    } // MArchive

    /// <summary>Creates an archive for print info.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="info">Print info.</param>
    /// <param name="trxName">Transaction.</param>
    public MArchive(IDictionary<string, object?> ctx, PrintInfo info, string? trxName)
        : this(ctx, 0, trxName)
    {
        Name = info.GetName();
        IsReport = info.IsReport() ? "Y" : "N";
        //
        AD_Process_ID = info.GetAD_Process_ID();
        AD_Table_ID = info.GetAD_Table_ID();
        Record_ID = info.GetRecord_ID();
        C_BPartner_ID = info.GetC_BPartner_ID();
        InitArchiveStoreDetails(ctx, trxName);
    } // MArchive

    /// <summary>Gets the file-system flag and archive path for the client.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="trxName">Transaction.</param>
    private void InitArchiveStoreDetails(IDictionary<string, object?> ctx, string? trxName)
    {
        var client = new MClient(ctx, GetAD_Client_ID(), trxName);
        isStoreArchiveOnFileSystem = client.StoreArchiveOnFileSystem == "Y";
        if (isStoreArchiveOnFileSystem)
        {
            if (Path.DirectorySeparatorChar == '\\')
            {
                m_archivePathRoot = client.WindowsArchivePath ?? "";
            }
            else
            {
                m_archivePathRoot = client.UnixArchivePath ?? "";
            }

            if (global::Compiere.Util.Util.IsEmpty(m_archivePathRoot))
            {
                s_log.Severe("no archivePath defined");
            }
            else if (!m_archivePathRoot.EndsWith(Path.DirectorySeparatorChar))
            {
                s_log.Warning("archive path doesn't end with " + Path.DirectorySeparatorChar);
                m_archivePathRoot += Path.DirectorySeparatorChar;
                s_log.Fine(m_archivePathRoot);
            }
        }
    }

    /// <inheritdoc />
    public override string ToString()
    {
        var sb = new StringBuilder("MArchive[");
        sb.Append(GetID()).Append(",Name=").Append(Name);
        if (m_inflated is not null)
        {
            sb.Append(",Inflated=" + m_inflated);
        }

        if (m_deflated is not null)
        {
            sb.Append(",Deflated=" + m_deflated);
        }

        sb.Append(']');
        return sb.ToString();
    } // toString

    /// <summary>Gets the binary data (inflated).</summary>
    /// <returns>The data, or <see langword="null"/>.</returns>
    public byte[]? GetBinaryData()
    {
        if (AttachmentUtil.GetInstance().IsValidForClient(GetAD_Client_ID()))
        {
            try
            {
                data = AttachmentUtil.GetInstance()
                    .Clear()
                    .WithArchiveId(AD_Archive_ID)
                    .WithClientId(GetAD_Client_ID())
                    .GetAttachment();
            }
            catch (Exception e)
            {
                s_log.Warning("Error loading archive: " + e.Message);
            }

            return data;
        }

        if (isStoreArchiveOnFileSystem)
        {
            return GetBinaryDataFromFileSystem();
        }

        return GetBinaryDataFromDB();
    }

    /// <summary>Gets the binary data from the file system.</summary>
    /// <returns>The data, or <see langword="null"/>.</returns>
    private byte[]? GetBinaryDataFromFileSystem()
    {
        if (global::Compiere.Util.Util.IsEmpty(m_archivePathRoot))
        {
            throw new ArgumentException("no attachmentPath defined");
        }

        var data = BinaryData;
        m_deflated = null;
        m_inflated = null;
        if (data is null)
        {
            return null;
        }

        try
        {
            var document = XDocument.Load(new MemoryStream(data));
            var entries = document.Descendants("entry").ToList();
            if (entries.Count != 1)
            {
                s_log.Severe("no archive entry found");
            }

            if (entries.Count == 0)
            {
                //	Java dereferences entries.item(0) and raises a NullPointerException here.
                return null;
            }

            var entryNode = entries[0];
            var fileNode = entryNode.Attribute("file");
            if (fileNode is null)
            {
                s_log.Severe("no filename for entry");
                return null;
            }

            var filePath = fileNode.Value;
            s_log.Fine("filePath: " + filePath);
            filePath = Regex.Replace(filePath, Regex.Escape(ARCHIVE_FOLDER_PLACEHOLDER), _ => m_archivePathRoot);
            //	just to be sure...
            var replaceSeparator = Path.DirectorySeparatorChar.ToString();
            if (replaceSeparator != "/")
            {
                replaceSeparator = "\\";
            }

            filePath = filePath.Replace("/", replaceSeparator);
            filePath = filePath.Replace("\\", replaceSeparator);
            s_log.Fine("filePath: " + filePath);
            if (File.Exists(filePath))
            {
                //	read files into byte[]
                return File.ReadAllBytes(filePath);
            }

            s_log.Severe("file not found: " + Path.GetFullPath(filePath));
            return null;
        }
        catch (Exception e)
        {
            //	Java prints the stack trace for SAX/ParserConfiguration/IO errors and logs the message.
            s_log.Severe(e.Message);
        }

        return null;
    }

    /// <summary>Gets the binary data from the database (inflate).</summary>
    /// <returns>The inflated data, or <see langword="null"/>.</returns>
    private byte[]? GetBinaryDataFromDB()
    {
        var deflatedData = BinaryData;
        m_deflated = null;
        m_inflated = null;
        if (deflatedData is null)
        {
            return null;
        }

        //
        s_log.Fine("ZipSize=" + deflatedData.Length);
        m_deflated = deflatedData.Length;
        if (deflatedData.Length == 0)
        {
            return null;
        }

        byte[]? inflatedData = null;
        try
        {
            using var inputStream = new MemoryStream(deflatedData);
            using var zip = new ZipArchive(inputStream, ZipArchiveMode.Read);
            if (zip.Entries.Count > 0) //	just one entry
            {
                var entry = zip.Entries[0];
                using var entryStream = entry.Open();
                using var outputStream = new MemoryStream();
                var buffer = new byte[2048];
                var length = entryStream.Read(buffer, 0, buffer.Length);
                while (length > 0)
                {
                    outputStream.Write(buffer, 0, length);
                    length = entryStream.Read(buffer, 0, buffer.Length);
                }

                //
                inflatedData = outputStream.ToArray();
                var percent = entry.Length > 0 ? entry.CompressedLength * 100 / entry.Length : 0;
                s_log.Fine("Size=" + inflatedData.Length + " - zip=" + entry.CompressedLength
                           + "(" + entry.Length + ") " + percent + "%");
                m_inflated = inflatedData.Length;
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, "", e);
            inflatedData = null;
        }

        return inflatedData;
    } // getBinaryData

    /// <summary>Gets the data as an input stream.</summary>
    /// <returns>The input stream, or <see langword="null"/>.</returns>
    public Stream? GetInputStream()
    {
        var inflatedData = GetBinaryData();
        if (inflatedData is null)
        {
            return null;
        }

        return new MemoryStream(inflatedData);
    } // getInputStream

    /// <summary>Saves the binary data to the file system or the database.</summary>
    /// <param name="inflatedData">Inflated data.</param>
    public void SetBinaryData(byte[]? inflatedData)
    {
        if (AttachmentUtil.GetInstance().IsValidForClient(GetAD_Client_ID()))
        {
            data = inflatedData;
        }
        else
        {
            if (isStoreArchiveOnFileSystem)
            {
                SaveBinaryDataIntoFileSystem(inflatedData);
            }
            else
            {
                SaveBinaryDataIntoDB(inflatedData);
            }
        }
    }

    /// <summary>
    /// Saves the data to the file system. If the archive is not saved yet (id == 0) it is saved first, because the id
    /// is part of the file name.
    /// </summary>
    /// <param name="inflatedData">Inflated data.</param>
    private void SaveBinaryDataIntoFileSystem(byte[]? inflatedData)
    {
        if (global::Compiere.Util.Util.IsEmpty(m_archivePathRoot))
        {
            throw new ArgumentException("no attachmentPath defined");
        }

        if (inflatedData is null || inflatedData.Length == 0)
        {
            throw new ArgumentException("InflatedData is NULL");
        }

        if (GetID() == 0)
        {
            //	set binary data otherwise save will fail (Java: new byte[]{'0'})
            BinaryData = new byte[] { 0x30 };
            if (!Save())
            {
                throw new ArgumentException("unable to save MArchive");
            }
        }

        try
        {
            //	create destination folder
            var destFolder = new DirectoryInfo(m_archivePathRoot + Path.DirectorySeparatorChar
                                                                 + GetArchivePathSnippet());
            if (!destFolder.Exists)
            {
                try
                {
                    destFolder.Create();
                }
                catch (Exception)
                {
                    s_log.Warning("unable to create folder: " + destFolder.FullName);
                }
            }

            //	write to pdf
            var destFile = m_archivePathRoot + Path.DirectorySeparatorChar
                                               + GetArchivePathSnippet() + GetID() + ".pdf";
            File.WriteAllBytes(destFile, inflatedData);

            //	create xml entry
            var document = new XDocument(
                new XDeclaration("1.0", "UTF-8", "yes"),
                new XElement("archive",
                    new XElement("entry",
                        new XAttribute("file", ARCHIVE_FOLDER_PLACEHOLDER + GetArchivePathSnippet() + GetID() + ".pdf"))));
            using var outputStream = new MemoryStream();
            document.Save(outputStream, SaveOptions.DisableFormatting);
            var xmlData = outputStream.ToArray();
            s_log.Fine(Encoding.UTF8.GetString(xmlData));
            //	store xml in db
            BinaryData = xmlData;
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, "saveLOBData", e);
            m_deflated = null;
            BinaryData = null;
        }
    }

    /// <summary>Saves the data to the database (deflate).</summary>
    /// <param name="inflatedData">Inflated data.</param>
    private void SaveBinaryDataIntoDB(byte[]? inflatedData)
    {
        if (inflatedData is null || inflatedData.Length == 0)
        {
            throw new ArgumentException("InflatedData is NULL");
        }

        m_inflated = inflatedData.Length;
        byte[]? deflatedData = null;
        try
        {
            using var outputStream = new MemoryStream();
            using (var zip = new ZipArchive(outputStream, ZipArchiveMode.Create, leaveOpen: true))
            {
                var entry = zip.CreateEntry("AdempiereArchive", CompressionLevel.SmallestSize);
                entry.LastWriteTime = DateTimeOffset.Now;
                using var entryStream = entry.Open();
                entryStream.Write(inflatedData, 0, inflatedData.Length);
            }

            //
            //	Java closes the zip (zip.finish() is commented out) before reading the deflated bytes.
            deflatedData = outputStream.ToArray();
            s_log.Fine("Length=" + inflatedData.Length);
            m_deflated = deflatedData.Length;
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, "saveLOBData", e);
            deflatedData = null;
            m_deflated = null;
        }

        BinaryData = deflatedData;
    } // setBinaryData

    /// <summary>Gets the name of the user that created the archive.</summary>
    /// <returns>The name, or <see langword="null"/>.</returns>
    public string? GetCreatedByName()
    {
        string? name = "?";
        const string Sql = "SELECT Name FROM AD_User WHERE AD_User_ID=?";
        try
        {
            using var statement = DB.PrepareStatement(Sql, [CreatedBy], null);
            using var reader = statement.ExecuteReader();
            if (reader.Read())
            {
                name = reader.IsDBNull(0) ? null : reader.GetString(0);
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, Sql, e);
        }

        return name;
    } // getCreatedByName

    /// <summary>
    /// Returns the archive path (snippet) containing client, organization and archive id. The process, table and
    /// record ids are only included when they are not zero.
    /// </summary>
    /// <returns>The snippet.</returns>
    private string GetArchivePathSnippet()
    {
        var path = GetAD_Client_ID() + Path.DirectorySeparatorChar.ToString() + GetAD_Org_ID()
                   + Path.DirectorySeparatorChar;
        if (AD_Process_ID > 0)
        {
            path = path + AD_Process_ID + Path.DirectorySeparatorChar;
        }

        if (AD_Table_ID > 0)
        {
            path = path + AD_Table_ID + Path.DirectorySeparatorChar;
        }

        var recordId = Get_ValueAsInt(GetColumnIndex(COLUMNNAME_Record_ID));
        if (recordId > 0)
        {
            path = path + recordId + Path.DirectorySeparatorChar;
        }

        // path = path + get_ID() + ".pdf";
        return path;
    }

    /// <summary>After save: hands the data to the external attachment handler when one is configured.</summary>
    /// <param name="newRecord">New record.</param>
    /// <param name="success">Save success.</param>
    /// <returns>Success.</returns>
    protected override bool AfterSave(bool newRecord, bool success)
    {
        //	Save from external
        if (AttachmentUtil.GetInstance().IsValidForClient(GetAD_Client_ID()))
        {
            try
            {
                AttachmentUtil.GetInstance()
                    .Clear()
                    .WithArchiveId(AD_Archive_ID)
                    .WithFileName(Name + ".pdf")
                    .WithDescription(Description)
                    .WithData(data)
                    .WithTansactionName(Get_TrxName())
                    .SaveAttachment();
            }
            catch (Exception e)
            {
                throw new AdempiereException(e);
            }
        }

        data = null;
        return base.AfterSave(newRecord, success);
    }
} // MArchive
