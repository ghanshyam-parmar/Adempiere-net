using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// A system note/message addressed to a user, optionally linked to a record.
/// Port of <c>org.compiere.model.MNote</c>.
/// </summary>
public class MNote : X_AD_Note
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MNote));

    /// <summary>Loads a note by ID.</summary>
    public MNote(IDictionary<string, object?> ctx, int adNoteId, string? trxName = null)
        : base(ctx, adNoteId, trxName)
    {
        if (adNoteId == 0)
        {
            Processed = "N";
            Processing = "N";
        }
    }

    /// <summary>Creates a note from the current reader row.</summary>
    public MNote(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Creates a note for a message and a user.</summary>
    public MNote(IDictionary<string, object?> ctx, int adMessageId, int adUserId, string? trxName = null)
        : this(ctx, 0, trxName)
    {
        SetAD_Message_ID(adMessageId);
        Set_ValueNoCheck("AD_User_ID", adUserId);
    }

    /// <summary>Creates a note for a message value and a user.</summary>
    public MNote(IDictionary<string, object?> ctx, string? adMessageValue, int adUserId, string? trxName = null)
        : this(ctx, MMessage.GetAD_Message_ID(ctx, adMessageValue), adUserId, trxName)
    {
    }

    /// <summary>Creates a note with a record reference and text.</summary>
    public MNote(IDictionary<string, object?> ctx, int adMessageId, int adUserId, int adTableId, int recordId,
        string? reference, string? textMsg, string? trxName = null)
        : this(ctx, adMessageId, adUserId, trxName)
    {
        SetRecord(adTableId, recordId);
        Set_ValueNoCheck("Reference", reference);
        Set_ValueNoCheck("TextMsg", textMsg);
    }

    /// <summary>Creates a note for a client/organization.</summary>
    public MNote(IDictionary<string, object?> ctx, string? adMessageValue, int adUserId, int adClientId, int adOrgId,
        string? trxName = null)
        : this(ctx, MMessage.GetAD_Message_ID(ctx, adMessageValue), adUserId, trxName)
    {
        SetClientOrg(adClientId, adOrgId);
    }

    /// <summary>Sets the message by value (falling back to the error message id 240).</summary>
    public void SetAD_Message_ID(string? adMessage)
    {
        var adMessageId = DB.GetSQLValue(null, "SELECT AD_Message_ID FROM AD_Message WHERE Value=?", adMessage);
        if (adMessageId != -1)
        {
            Set_ValueNoCheck("AD_Message_ID", adMessageId);
        }
        else
        {
            Set_ValueNoCheck("AD_Message_ID", 240); // Error
            Log.Log(LogLevel.Severe, "setAD_Message_ID - ID not found for '" + adMessage + "'");
        }
    }

    /// <summary>Sets the message by id (0 resolves to "NoMessageFound").</summary>
    public void SetAD_Message_ID(int adMessageId)
    {
        if (adMessageId == 0)
        {
            Set_ValueNoCheck("AD_Message_ID", MMessage.GetAD_Message_ID(GetCtx(), "NoMessageFound"));
        }
        else
        {
            Set_ValueNoCheck("AD_Message_ID", adMessageId);
        }
    }

    /// <summary>The translated text of the note's message.</summary>
    public string? GetMessage()
        => MMessage.Get(GetCtx(), Get_ValueAsInt(GetColumnIndex("AD_Message_ID"))).MsgText;


    /// <summary>Sets the table and record reference.</summary>
    public void SetRecord(int adTableId, int recordId)
    {
        Set_ValueNoCheck("AD_Table_ID", adTableId);
        Set_ValueNoCheck("Record_ID", recordId);
    }

    /// <inheritdoc />
    public override string ToString()
        => "MNote[" + GetID()
           + ",AD_Message_ID=" + Get_ValueAsInt(GetColumnIndex("AD_Message_ID"))
           + "," + Get_ValueAsString(GetColumnIndex("Reference"))
           + ",Processed=" + (Processed == "Y")
           + "]";
}
