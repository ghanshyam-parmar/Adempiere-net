using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Support;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Web Media Model.
/// Line-for-line port of <c>org.compiere.model.MMedia</c> (307 Java lines), Java package
/// <c>org.compiere.model</c> → C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere\Model\Stage15</c>; <c>ADempiere.Core.csproj</c> excludes
/// <c>Compiere\Model\Stage15\**\*.cs</c> from compilation, so this file is staged rather than built.</para>
/// <para><b>Java → C# substitutions</b> (house rules): <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> → <see cref="System.Data.Common.DbDataReader"/>; <c>java.sql.PreparedStatement</c> →
/// <see cref="SqlStatement"/> from <see cref="DB.PrepareStatement(string,IReadOnlyList{object?}?,string?,int)"/> and
/// <c>rs.close()/pstmt.close()</c> → <c>using</c> (the Java defensive second close block is therefore not reproduced);
/// <c>ArrayList</c>/<c>List</c> → <see cref="List{T}"/>; <c>StringBuffer</c> →
/// <see cref="StringBuilder"/>; <c>java.io.ByteArrayInputStream</c> →
/// <see cref="MemoryStream"/> and <c>InputStream</c> → <see cref="Stream"/>;
/// <c>java.util.logging.Level.SEVERE</c> → <see cref="LogLevel.Severe"/>; <c>log.fine/warning/config</c> →
/// <see cref="CLogger.Fine"/>/<see cref="CLogger.Warning"/>/<see cref="CLogger.Config"/>; the inherited Java
/// <c>log</c> field → the private <see cref="s_log"/> logger; <c>serialVersionUID</c> is omitted (no Java serialization
/// in the port).</para>
/// <para><b>Generated getter/setter mapping</b>: <c>getCM_WebProject_ID()</c>, <c>getMediaType()</c>,
/// <c>setMediaType(…)</c>, <c>isSummary()</c>, <c>getName()</c> are the generated <see cref="X_CM_Media"/>
/// properties; <c>get_ID()</c> → <see cref="PO.GetID"/>, <c>get_IDOld()</c> → <see cref="PO.Get_IDOld"/>,
/// <c>getAD_Client_ID()</c> → <see cref="PO.GetAD_Client_ID"/>.</para>
/// <para><b>Reference-list constants</b>: <c>MEDIATYPE_*</c> are declared by the generated Java <c>X_CM_Media</c>
/// interface; the C# generator does not emit <c>AD_Reference</c> constants, so the five used by
/// <see cref="GetExtension"/> are redeclared privately with the same reference values (<c>PDF</c>, <c>GIF</c>,
/// <c>JPG</c>, <c>PNG</c>, <c>CSS</c>) — the unused Java <c>MEDIATYPE_TextJs</c> is not emitted.</para>
/// <para><b>Absent PO member — <c>getAttachment()</c></b>: the ported <see cref="PO"/> has no attachment cache, so the
/// Java inherited <c>getAttachment()</c> is reproduced by the private <see cref="GetAttachment"/> over
/// <see cref="MAttachment.Get"/> with the same one-entry cache field the Java <c>PO</c> keeps; no query behaviour
/// changes.</para>
/// <para><b>Dictionary mistype — <c>AD_Image_ID</c></b>: the generated <see cref="X_CM_Media.AD_Image_ID"/> property is
/// typed <c>byte[]</c> (display type 32 by the dictionary generator) although the column is an integer foreign key to
/// <c>AD_Image</c>. As in <c>MMediaServer</c>, the id is read with
/// <c>Get_ValueAsInt(GetColumnIndex(COLUMNNAME_AD_Image_ID))</c> and written with
/// <c>Set_Value(COLUMNNAME_AD_Image_ID, 0)</c> (Java's <c>setAD_Image_ID(0)</c>, i.e. "no image").</para>
/// <para><b>Omitted Java members</b>: <c>serialVersionUID</c>, and the "close the statement twice" defensive block of
/// <see cref="GetMedia"/> (the <c>using</c> statement disposes the statement). Java's
/// <c>new ByteArrayInputStream(getData())</c> throws <c>NullPointerException</c> for missing data; the port preserves
/// that with the null-forgiving operator on <see cref="GetData"/> (the <see cref="MemoryStream(byte[])"/> constructor
/// throws <see cref="ArgumentNullException"/> instead). The Java local <c>is</c> is not a legal C# identifier and is
/// called <c>inputStream</c>.</para>
/// <para><b>Rebase note</b>: <c>MMediaServer.Deploy</c>/<c>MWebProject</c>/<c>MMediaDeploy</c> currently document
/// <c>MMedia</c> as missing and take the generated <see cref="X_CM_Media"/> rows; they can now use this model for
/// <c>getExtension()</c>, <c>getImage()</c>/<c>getData()</c> and the tree maintenance below (no persisted-column
/// change).</para>
/// </remarks>
public class MMedia : X_CM_Media
{
    /// <summary>Media type: application/pdf (Java's generated <c>X_CM_Media.MEDIATYPE_ApplicationPdf</c>).</summary>
    private const string MEDIATYPE_ApplicationPdf = "PDF";

    /// <summary>Media type: image/gif (Java's <c>MEDIATYPE_ImageGif</c>).</summary>
    private const string MEDIATYPE_ImageGif = "GIF";

    /// <summary>Media type: image/jpeg (Java's <c>MEDIATYPE_ImageJpeg</c>).</summary>
    private const string MEDIATYPE_ImageJpeg = "JPG";

    /// <summary>Media type: image/png (Java's <c>MEDIATYPE_ImagePng</c>).</summary>
    private const string MEDIATYPE_ImagePng = "PNG";

    /// <summary>Media type: text/css (Java's <c>MEDIATYPE_TextCss</c>).</summary>
    private const string MEDIATYPE_TextCss = "CSS";

    /// <summary>Logger.</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MMedia));

    /// <summary>Web Project.</summary>
    private MWebProject? m_project;

    /// <summary>Attachment (Java's cached <c>PO.m_attachment</c>).</summary>
    private MAttachment? m_attachment;

    /// <summary>Gets the media of a web project.</summary>
    /// <param name="project">web project.</param>
    /// <returns>server list.</returns>
    public static MMedia[] GetMedia(MWebProject project)
    {
        List<MMedia> list = new List<MMedia>();
        string sql = "SELECT * FROM CM_Media WHERE CM_WebProject_ID=? ORDER BY CM_Media_ID";
        try
        {
            using SqlStatement pstmt = DB.PrepareStatement(sql,
                new object?[] { project.CM_WebProject_ID }, project.Get_TrxName());
            using System.Data.Common.DbDataReader rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                list.Add(new MMedia(project.GetCtx(), rs, project.Get_TrxName()));
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, sql, e);
        }

        MMedia[] retValue = new MMedia[list.Count];
        list.CopyTo(retValue);
        return retValue;
    }	//	getMedia

    /// <summary>Standard Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="CM_Media_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    public MMedia(IDictionary<string, object?> ctx, int CM_Media_ID, string? trxName)
        : base(ctx, CM_Media_ID, trxName)
    {
    }	//	MMedia

    /// <summary>Load Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MMedia(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }	//	MMedia

    /// <summary>Gets the web project.</summary>
    /// <returns>web project.</returns>
    public MWebProject GetWebProject()
    {
        if (m_project is null)
        {
            m_project = MWebProject.Get(GetCtx(), CM_WebProject_ID);
        }

        return m_project;
    }	//	getWebProject

    /// <summary>Gets the AD_Tree_ID.</summary>
    /// <returns>tree.</returns>
    public int GetAD_Tree_ID()
        => GetWebProject().AD_TreeCMM_ID;	//	getAD_Tree_ID;

    /// <summary>Before Save.</summary>
    /// <param name="newRecord">new.</param>
    /// <returns><see langword="true"/>.</returns>
    protected override bool BeforeSave(bool newRecord)
    {
        if (IsSummary == "Y")
        {
            MediaType = null;
            Set_Value(COLUMNNAME_AD_Image_ID, 0);
        }

        return true;
    }	//	beforeSave

    /// <summary>
    /// After Save: insert the CMM tree node for a new media.
    /// </summary>
    /// <param name="newRecord">insert.</param>
    /// <param name="success">save success.</param>
    /// <returns><see langword="true"/> if saved.</returns>
    protected override bool AfterSave(bool newRecord, bool success)
    {
        if (!success)
        {
            return success;
        }

        if (newRecord)
        {
            StringBuilder sb = new StringBuilder("INSERT INTO AD_TreeNodeCMM "
                                                 + "(AD_Client_ID,AD_Org_ID, IsActive,Created,CreatedBy,Updated,UpdatedBy, "
                                                 + "AD_Tree_ID, Node_ID, Parent_ID, SeqNo) "
                                                 + "VALUES (")
                .Append(GetAD_Client_ID()).Append(",0, 'Y', SysDate, 0, SysDate, 0,")
                .Append(GetAD_Tree_ID()).Append(",").Append(GetID())
                .Append(", 0, 999)");
            int no = DB.ExecuteUpdate(sb.ToString(), parameters: null, Get_TrxName());
            if (no > 0)
            {
                s_log.Fine("#" + no + " - TreeType=CMM");
            }
            else
            {
                s_log.Warning("#" + no + " - TreeType=CMM");
            }

            return no > 0;
        }

        return success;
    }	//	afterSave

    /// <summary>After Delete.</summary>
    /// <param name="success">success.</param>
    /// <returns>deleted.</returns>
    protected override bool AfterDelete(bool success)
    {
        if (!success)
        {
            return success;
        }

        //
        StringBuilder sb = new StringBuilder("DELETE FROM AD_TreeNodeCMM ")
            .Append(" WHERE Node_ID=").Append(Get_IDOld())
            .Append(" AND AD_Tree_ID=").Append(GetAD_Tree_ID());
        int no = DB.ExecuteUpdate(sb.ToString(), parameters: null, Get_TrxName());
        if (no > 0)
        {
            s_log.Fine("#" + no + " - TreeType=CMM");
        }
        else
        {
            s_log.Warning("#" + no + " - TreeType=CMM");
        }

        return no > 0;
    }	//	afterDelete

    /// <summary>Gets the file name.</summary>
    /// <returns>file name return id.</returns>
    public string GetFileName()
        => GetID() + GetExtension();	//	getFileName

    /// <summary>Gets the extension with the leading dot.</summary>
    /// <returns>extension.</returns>
    public string GetExtension()
    {
        string? mt = MediaType;
        if (MEDIATYPE_ApplicationPdf.Equals(mt))
        {
            return ".pdf";
        }

        if (MEDIATYPE_ImageGif.Equals(mt))
        {
            return ".gif";
        }

        if (MEDIATYPE_ImageJpeg.Equals(mt))
        {
            return ".jpg";
        }

        if (MEDIATYPE_ImagePng.Equals(mt))
        {
            return ".png";
        }

        if (MEDIATYPE_TextCss.Equals(mt))
        {
            return ".css";
        }

        //	Unknown
        return ".dat";
    }	//	getExtension

    /// <summary>Gets the image.</summary>
    /// <returns>image or <see langword="null"/>.</returns>
    public MImage? GetImage()
    {
        int adImageId = Get_ValueAsInt(GetColumnIndex(COLUMNNAME_AD_Image_ID));
        if (adImageId != 0)
        {
            return MImage.Get(GetCtx(), adImageId);
        }

        return null;
    }	//	getImage

    /// <summary>Gets the data as a byte array.</summary>
    /// <returns>data or <see langword="null"/>.</returns>
    public byte[]? GetData()
    {
        MImage? image = GetImage();
        if (image is not null)
        {
            byte[]? data = image.GetData();
            if (data is null || data.Length == 0)
            {
                s_log.Config("No Image Data");
            }
        }

        //	Attachment
        MAttachment? att = GetAttachment();
        if (att is null || att.GetEntryCount() == 0)
        {
            s_log.Config("No Attachment");
            return null;
        }

        if (att.GetEntryCount() > 1)
        {
            s_log.Warning(Name + " - more then one attachment - " + att.GetEntryCount());
        }

        //
        MAttachmentEntry? entry = att.GetEntry(0);
        if (entry is null)
        {
            s_log.Config("No Attachment Entry");
            return null;
        }

        byte[]? buffer = entry.GetData();
        if (buffer is null || buffer.Length == 0)
        {
            s_log.Config("No Attachment Entry Data");
            return null;
        }

        return buffer;
    }	//	getData

    /// <summary>Gets the input stream.</summary>
    /// <returns>input stream (throws when there is no data, as Java's <c>ByteArrayInputStream(null)</c> does).</returns>
    public Stream GetInputStream()
    {
        byte[] buffer = GetData()!;
        MemoryStream inputStream = new MemoryStream(buffer);
        return inputStream;
    }	//	getInputStream

    /// <summary>Gets the updated timestamp of the attachment.</summary>
    /// <returns>updated, or <see langword="null"/> if no attachment.</returns>
    public DateTime? GetAttachmentUpdated()
    {
        MAttachment? att = GetAttachment();
        if (att is null)
        {
            return null;
        }

        return att.Updated;
    }	//	getAttachmentUpdated

    /// <summary>
    /// Returns the attachment of this record (Java's inherited <c>PO.getAttachment()</c>, cached like the Java
    /// <c>m_attachment</c> field).
    /// </summary>
    /// <returns>attachment or <see langword="null"/>.</returns>
    private MAttachment? GetAttachment()
    {
        m_attachment ??= MAttachment.Get(GetCtx(), Get_Table_ID(), GetID());
        return m_attachment;
    }
}	//	MMedia
