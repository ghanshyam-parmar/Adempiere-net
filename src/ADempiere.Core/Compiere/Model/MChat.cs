using Adempiere.Core.Domains.Models;
using Compiere.Model.Core;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Chat Model.
/// Line-for-line port of <c>org.compiere.model.MChat</c> (248 Java lines), Java package <c>org.compiere.model</c> →
/// C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere.Model.Staging</c> (compile-isolated staging folder); the lead relocates
/// the file at integration.</para>
/// <para><b>Type substitutions</b> (house rules): <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> → <see cref="System.Data.Common.DbDataReader"/> (inferred reader);
/// <c>ArrayList</c> → <see cref="List{T}"/>; <c>java.text.SimpleDateFormat</c> →
/// <see cref="Compiere.Util.SimpleDateFormat"/> (the ported class returned by
/// <see cref="DisplayType.GetDateFormat(int)"/>); <c>java.util.logging.Level</c> → <see cref="LogLevel"/>; the Java
/// <c>finally { DB.close(rs, pstmt); }</c> blocks → <c>using</c> disposal of the ported
/// <see cref="SqlStatement"/> and reader; <c>Util.maskHTML</c> → <see cref="Compiere.Util.Util.MaskHtml(string?, bool)"/>
/// (fully qualified, house rule).</para>
/// <para><b>Generated-base substitutions:</b> the C# generator does not emit the Java reference-list constants, so
/// <c>CONFIDENTIALTYPE_PublicInformation</c> (<c>"A"</c>), <c>CONFIDENTIALTYPE_PartnerConfidential</c> (<c>"C"</c>),
/// <c>CONFIDENTIALTYPE_Internal</c> (<c>"I"</c>), <c>CONFIDENTIALTYPE_PrivateInformation</c> (<c>"P"</c>) and
/// <c>MODERATIONTYPE_NotModerated</c> (<c>"N"</c>) are declared here with the identical Java values. Java's generated
/// <c>X_CM_Chat.AD_Table_ID</c> and <c>X_CM_Chat.Record_ID</c> are getter-only in C# (the generator maps <c>Record_ID</c>
/// to a string getter), so their setters are written through the instance
/// <see cref="PO.Set_ValueOfColumn(string, object?)"/>; <c>Record_ID</c> keeps Java's <c>int</c> constructor parameter.
/// Java overrides the generated <c>setDescription(String)</c> with the table#record fallback; C# cannot override the
/// generated property with a method, so the fallback is exposed as <see cref="SetDescription(string?)"/> (called by the
/// full constructor): direct writes to the <c>Description</c> property do not apply the fallback.</para>
/// <para><b>Absent dependency — <c>MChatEntry</c>:</b> the chat-entry model is not ported. Like
/// <c>MAlertProcessor.GetAlerts</c>, <see cref="GetEntries"/> returns the generated <see cref="X_CM_ChatEntry"/> rows of
/// the same table, query, transaction and <c>ORDER BY Created</c>; the cache therefore stores
/// <see cref="X_CM_ChatEntry"/> arrays. Java's <c>MChatEntry.isConfidentialType(String)</c> is inlined as the private
/// <see cref="IsConfidentialType(X_CM_ChatEntry, string?)"/> with the identical branch logic and constants, so the
/// history filter is unchanged. Java's <c>MChatEntry(MChat, String)</c>/thread constructors are not needed here.</para>
/// <para><b>Absent dependency — Apache ECS (<c>org.adempiere.legacy.apache.ecs.xhtml.p/hr/b</c>):</b> the ECS tag
/// library is not ported (see <see cref="WebDoc"/>). Java's <c>getHistory</c> returns an ECS <c>p</c> tree; the port
/// keeps the same element sequence (paragraph, <c>b</c> user+date, <c>hr</c> separators, masked data paragraph) but
/// returns it as the ported ECS stand-in <see cref="WebDoc.Element"/> so no HTML library is invented. The
/// <c>p</c>/<c>b</c>/<c>hr</c> tags are reproduced by the private nested elements
/// <see cref="Paragraph"/>/<see cref="Bold"/>/<see cref="HorizontalRule"/>; <see cref="WebDoc.Element.ToString"/> renders
/// the identical markup. Callers that need the markup convert it with <c>ToString()</c>.</para>
/// <para><b>Omitted Java members:</b> <c>serialVersionUID</c> (no Java serialization). No other member is omitted; the
/// declared-but-unused Java <c>s_log</c> is used by <see cref="GetOfTable"/> and is kept (the two Java log statements
/// share it).</para>
/// </remarks>
public class MChat : X_CM_Chat
{
    /// <summary>Confidential type: public information ("A"); Java's generated <c>X_CM_Chat</c> declares it.</summary>
    private const string CONFIDENTIALTYPE_PublicInformation = "A";

    /// <summary>Confidential type: partner confidential ("C"); Java's generated <c>X_CM_Chat</c> declares it.</summary>
    private const string CONFIDENTIALTYPE_PartnerConfidential = "C";

    /// <summary>Confidential type: internal ("I"); Java's generated <c>X_CM_Chat</c> declares it.</summary>
    private const string CONFIDENTIALTYPE_Internal = "I";

    /// <summary>Confidential type: private information ("P"); Java's generated <c>X_CM_Chat</c> declares it.</summary>
    private const string CONFIDENTIALTYPE_PrivateInformation = "P";

    /// <summary>Moderation type: not moderated ("N"); Java's generated <c>X_CM_Chat</c> declares it.</summary>
    private const string MODERATIONTYPE_NotModerated = "N";

    /// <summary>Logger (Java <c>s_log</c>).</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MChat));

    /// <summary>
    /// Get Chats Of Table - of client in context.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="AD_Table_ID">table.</param>
    /// <returns>array of chats.</returns>
    public static MChat[] GetOfTable(IDictionary<string, object?> ctx, int AD_Table_ID)
    {
        var adClientId = Env.GetAD_Client_ID(ctx);
        var list = new List<MChat>();
        //
        const string Sql = "SELECT * FROM CM_Chat "
                           + "WHERE AD_Client_ID=? AND AD_Table_ID=? ORDER BY Record_ID";
        try
        {
            using var statement = DB.PrepareStatement(Sql, [adClientId, AD_Table_ID]);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new MChat(ctx, reader, null));
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, Sql, e);
        }

        //
        return list.ToArray();
    }	//	get

    /// <summary>
    /// Standard Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="CM_Chat_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    public MChat(IDictionary<string, object?> ctx, int CM_Chat_ID, string? trxName)
        : base(ctx, CM_Chat_ID, trxName)
    {
        if (CM_Chat_ID == 0)
        {
            //	setAD_Table_ID (0);
            //	setRecord_ID (0);
            ConfidentialType = CONFIDENTIALTYPE_PublicInformation;
            ModerationType = MODERATIONTYPE_NotModerated;
            //	setDescription (null);
        }
    }	//	MChat

    /// <summary>
    /// Full Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="AD_Table_ID">table.</param>
    /// <param name="Record_ID">record.</param>
    /// <param name="Description">description.</param>
    /// <param name="trxName">transaction.</param>
    public MChat(IDictionary<string, object?> ctx, int AD_Table_ID, int Record_ID,
        string? Description, string? trxName)
        : this(ctx, 0, trxName)
    {
        Set_ValueOfColumn(COLUMNNAME_AD_Table_ID, AD_Table_ID); //	setAD_Table_ID (getter-only in the generated base)
        Set_ValueOfColumn(COLUMNNAME_Record_ID, Record_ID); //	setRecord_ID (getter-only in the generated base)
        SetDescription(Description);
    }	//	MChat

    /// <summary>
    /// Load Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MChat(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }	//	MChat

    /// <summary>The entries.</summary>
    private X_CM_ChatEntry[]? m_entries;

    /// <summary>Date format.</summary>
    private SimpleDateFormat? m_format;

    /// <summary>
    /// Get Entries.
    /// </summary>
    /// <param name="reload">reload data.</param>
    /// <returns>array of entries (generated rows; <c>MChatEntry</c> is not ported).</returns>
    public X_CM_ChatEntry[] GetEntries(bool reload)
    {
        if (m_entries is not null && !reload)
        {
            return m_entries;
        }

        var list = new List<X_CM_ChatEntry>();
        const string Sql = "SELECT * FROM CM_ChatEntry WHERE CM_Chat_ID=? ORDER BY Created";
        try
        {
            using var statement = DB.PrepareStatement(Sql, [CM_Chat_ID]);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new X_CM_ChatEntry(GetCtx(), reader, Get_TrxName()));
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, Sql, e);
        }

        //
        var entries = list.ToArray();
        m_entries = entries;
        return entries;
    }	//	getEntries

    /// <summary>
    /// Set Description.
    /// </summary>
    /// <param name="Description">description.</param>
    public void SetDescription(string? Description)
    {
        if (!string.IsNullOrEmpty(Description))
        {
            this.Description = Description;
        }
        else
        {
            this.Description = AD_Table_ID + "#" + Record_ID;
        }
    }	//	setDescription

    /// <summary>
    /// Get History as HTML paragraph.
    /// </summary>
    /// <param name="ConfidentialType">minimum confidentiality.</param>
    /// <returns>HTML paragraph (the ported ECS <c>p</c> stand-in; see the type remarks).</returns>
    public WebDoc.Element GetHistory(string? ConfidentialType)
    {
        var history = new Paragraph();
        var entries = GetEntries(false);
        var first = true;
        for (var i = 0; i < entries.Length; i++)
        {
            var entry = entries[i];
            if (entry.IsActive != "Y" || !IsConfidentialType(entry, ConfidentialType))
            {
                continue;
            }

            if (first)
            {
                first = false;
            }
            else
            {
                history.AddElement(new HorizontalRule());
            }

            //	User & Date
            var b = new Bold();
            var user = MUser.Get(GetCtx(), entry.CreatedBy);
            b.AddElement(user.Name);
            b.AddElement(" \t");
            var created = entry.Created;
            var format = m_format ??= DisplayType.GetDateFormat(DisplayType.DateTime);
            b.AddElement(format.Format(created.GetValueOrDefault()));
            history.AddElement(b);
            //	history.addElement(new br());
            //
            var p = new Paragraph();
            var data = entry.CharacterData;
            data = global::Compiere.Util.Util.MaskHtml(data, true);
            p.AddElement(data);
            history.AddElement(p);
        }	//	entry

        //
        return history;
    }	//	getHistory

    /// <summary>
    /// Substitution for <c>MChatEntry.isConfidentialType(String)</c> (the entry model is not ported): the same
    /// confidentiality ranking over the generated row's <c>ConfidentialType</c> column.
    /// </summary>
    /// <param name="entry">chat entry row.</param>
    /// <param name="ConfidentialType">minimum confidential type.</param>
    /// <returns>whether the entry can be published at that confidentiality.</returns>
    private static bool IsConfidentialType(X_CM_ChatEntry entry, string? ConfidentialType)
    {
        var ct = entry.ConfidentialType;
        if (ConfidentialType is null
            || CONFIDENTIALTYPE_PublicInformation.Equals(ct))
        {
            return true;
        }

        if (CONFIDENTIALTYPE_PartnerConfidential.Equals(ct))
        {
            return CONFIDENTIALTYPE_PartnerConfidential.Equals(ConfidentialType);
        }

        if (CONFIDENTIALTYPE_PrivateInformation.Equals(ct))
        {
            return CONFIDENTIALTYPE_Internal.Equals(ConfidentialType)
                   || CONFIDENTIALTYPE_PrivateInformation.Equals(ConfidentialType);
        }

        if (CONFIDENTIALTYPE_Internal.Equals(ct))
        {
            return CONFIDENTIALTYPE_Internal.Equals(ConfidentialType);
        }

        return false;
    }

    /// <summary>ECS <c>xhtml.p</c> stand-in (the ECS library is not ported; <see cref="WebDoc.Element"/> is its contract).</summary>
    private sealed class Paragraph : WebDoc.Element
    {
        /// <summary>Creates the paragraph.</summary>
        public Paragraph()
            : base("p")
        {
        }
    }

    /// <summary>ECS <c>xhtml.b</c> stand-in.</summary>
    private sealed class Bold : WebDoc.Element
    {
        /// <summary>Creates the bold element.</summary>
        public Bold()
            : base("b")
        {
        }
    }

    /// <summary>ECS <c>xhtml.hr</c> stand-in (single-part element, no closing tag).</summary>
    private sealed class HorizontalRule : WebDoc.Element
    {
        /// <summary>Creates the horizontal rule.</summary>
        public HorizontalRule()
            : base("hr", needClosingTag: false)
        {
        }
    }
}	//	MChat
