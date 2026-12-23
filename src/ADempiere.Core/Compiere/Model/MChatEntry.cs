using System.Data.Common;
using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Chat Entry Model.
/// Port of <c>org.compiere.model.MChatEntry</c> (120 Java lines); Java package <c>org.compiere.model</c> →
/// C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Process\Staging</c> (staging folders are excluded from compilation by
/// <c>ADempiere.Core.csproj</c>); the file is relocated to the folder that matches its namespace at integration.</para>
/// <para>Line-for-line port. Language mappings (house rules): <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?; <c>java.sql.ResultSet</c> →
/// <see cref="DbDataReader"/>; <c>serialVersionUID</c> is omitted; <c>getCtx()</c>/<c>get_TrxName()</c> →
/// <see cref="PO.GetCtx"/>/<see cref="PO.Get_TrxName"/>.</para>
/// <para><b>Substitution for the generated list constants</b>: Java's <c>CHATENTRYTYPE_*</c> and
/// <c>CONFIDENTIALTYPE_*</c> constants are inherited from the generated <c>X_CM_ChatEntry</c>, whose port declares
/// neither group (it keeps only the columns). The constants are therefore declared privately with the unchanged Java
/// values — the same convention the ported <c>MChat</c> and <c>MRequestType</c> document for their missing generated
/// constants.</para>
/// <para><b>Getter-only generated columns</b>: <c>CM_Chat_ID</c> and <c>CharacterData</c> have no setter in
/// <see cref="X_CM_ChatEntry"/>, so Java's <c>setCM_Chat_ID</c>/<c>setCharacterData</c> are written through
/// <see cref="PO.Set_ValueOfColumn(string?,object?)"/> with the generated column-name constants. The settable
/// <c>ChatEntryType</c>, <c>ConfidentialType</c>, <c>CM_ChatEntryParent_ID</c> and
/// <c>CM_ChatEntryGrandParent_ID</c> columns map one-to-one to their generated properties.</para>
/// <para>The parent/thread constructors take the ported <see cref="MChat"/>/<see cref="MChatEntry"/> models exactly as in
/// Java; <c>MChat.getCM_Chat_ID()</c>/<c>getConfidentialType()</c> are the generated columns of
/// <c>X_CM_Chat</c>.</para>
/// </remarks>
public class MChatEntry : X_CM_ChatEntry
{
    /// <summary>Chat entry type: note, flat (<c>CHATENTRYTYPE_NoteFlat</c> = "N").</summary>
    private const string CHATENTRYTYPE_NoteFlat = "N";

    /// <summary>Chat entry type: forum, threaded (<c>CHATENTRYTYPE_ForumThreaded</c> = "F").</summary>
    private const string CHATENTRYTYPE_ForumThreaded = "F";

    /// <summary>Confidential type: public information (<c>CONFIDENTIALTYPE_PublicInformation</c> = "A").</summary>
    private const string CONFIDENTIALTYPE_PublicInformation = "A";

    /// <summary>Confidential type: partner confidential (<c>CONFIDENTIALTYPE_PartnerConfidential</c> = "C").</summary>
    private const string CONFIDENTIALTYPE_PartnerConfidential = "C";

    /// <summary>Confidential type: internal (<c>CONFIDENTIALTYPE_Internal</c> = "I").</summary>
    private const string CONFIDENTIALTYPE_Internal = "I";

    /// <summary>Confidential type: private information (<c>CONFIDENTIALTYPE_PrivateInformation</c> = "P").</summary>
    private const string CONFIDENTIALTYPE_PrivateInformation = "P";

    /// <summary>
    /// Standard Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="cmChatEntryId">CM_ChatEntry_ID.</param>
    /// <param name="trxName">transaction.</param>
    public MChatEntry(IDictionary<string, object?> ctx, int cmChatEntryId, string? trxName)
        : base(ctx, cmChatEntryId, trxName)
    {
        if (cmChatEntryId == 0)
        {
            ChatEntryType = CHATENTRYTYPE_NoteFlat;	// N
            ConfidentialType = CONFIDENTIALTYPE_PublicInformation;
        }
    }

    /// <summary>
    /// Parent Constructor.
    /// </summary>
    /// <param name="chat">parent.</param>
    /// <param name="data">text.</param>
    public MChatEntry(MChat chat, string? data)
        : this(chat.GetCtx(), 0, chat.Get_TrxName())
    {
        Set_ValueOfColumn(COLUMNNAME_CM_Chat_ID, chat.CM_Chat_ID);
        ConfidentialType = chat.ConfidentialType;
        Set_ValueOfColumn(COLUMNNAME_CharacterData, data);
        ChatEntryType = CHATENTRYTYPE_NoteFlat;	// N
    }

    /// <summary>
    /// Thread Constructor.
    /// </summary>
    /// <param name="peer">peer.</param>
    /// <param name="data">text.</param>
    public MChatEntry(MChatEntry peer, string? data)
        : this(peer.GetCtx(), 0, peer.Get_TrxName())
    {
        Set_ValueOfColumn(COLUMNNAME_CM_Chat_ID, peer.CM_Chat_ID);
        CM_ChatEntryParent_ID = peer.CM_ChatEntryParent_ID;
        //	Set GrandParent
        int id = peer.CM_ChatEntryGrandParent_ID;
        if (id == 0)
        {
            id = peer.CM_ChatEntryParent_ID;
        }
        CM_ChatEntryGrandParent_ID = id;
        ConfidentialType = peer.ConfidentialType;
        Set_ValueOfColumn(COLUMNNAME_CharacterData, data);
        ChatEntryType = CHATENTRYTYPE_ForumThreaded;
    }

    /// <summary>
    /// Load Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="reader">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MChatEntry(IDictionary<string, object?> ctx, DbDataReader reader, string? trxName)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>
    /// Can be published.
    /// </summary>
    /// <param name="ConfidentialType">minimum confidential type.</param>
    /// <returns>true if within confidentiality.</returns>
    public bool IsConfidentialType(string? ConfidentialType)
    {
        string? ct = this.ConfidentialType;
        if (ConfidentialType is null
            || CONFIDENTIALTYPE_PublicInformation.Equals(ct))
        {
            return true;
        }
        if (CONFIDENTIALTYPE_PartnerConfidential.Equals(ct))
        {
            return CONFIDENTIALTYPE_PartnerConfidential.Equals(ConfidentialType);
        }
        else if (CONFIDENTIALTYPE_PrivateInformation.Equals(ct))
        {
            return CONFIDENTIALTYPE_Internal.Equals(ConfidentialType)
                   || CONFIDENTIALTYPE_PrivateInformation.Equals(ConfidentialType);
        }
        else if (CONFIDENTIALTYPE_Internal.Equals(ct))
        {
            return CONFIDENTIALTYPE_Internal.Equals(ConfidentialType);
        }
        return false;
    }
}
