using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Support;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// User Mail Model.
/// Line-for-line port of <c>org.compiere.model.MUserMail</c> (159 Java lines), Java package
/// <c>org.compiere.model</c> → C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere.Model.Staging</c> (compile-isolated staging folder); the lead relocates
/// the file at integration.</para>
/// <para><b>Type substitutions</b> (house rules): <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> → <see cref="DbDataReader"/>; <c>org.compiere.util.EMail</c> →
/// <see cref="Compiere.Util.EMail"/>.</para>
/// <para><b>Generated-base substitutions:</b> the Java generated <c>X_AD_UserMail</c> constants
/// <c>ISDELIVERED_No</c>/<c>ISDELIVERED_Yes</c> are not emitted by the C# generator, so they are declared here with the
/// Java values (<c>"N"</c>/<c>"Y"</c>). The generated <c>AD_User_ID</c>, <c>R_MailText_ID</c>, <c>W_MailMsg_ID</c>,
/// <c>MessageID</c> and <c>IsDelivered</c> columns are getter-only, so Java's generated setters are written through
/// <see cref="PO.Set_ValueOfColumn(string, object?)"/> (the same <c>set_ValueNoCheck</c> semantics);
/// <c>Subject</c> and <c>MailText</c> are settable generated properties and keep their setters.</para>
/// <para><b>Name collision:</b> Java's <c>isDelivered()</c> method has the same name as the generated
/// <c>IsDelivered</c> column property, which the method replaces. The C# method is declared with <c>new</c> (explicitly
/// hiding the inherited property) and reads the column through <c>base.IsDelivered</c>.</para>
/// <para><b>Compiled dependencies:</b> <see cref="Compiere.Util.EMail"/> supplies
/// <c>IsSentOK</c>/<c>GetMessageID</c>/<c>GetSentMsg</c>/<c>GetSubject</c>/<c>GetMessageCRLF</c>;
/// <see cref="MMailText"/> (namespace <c>Compiere.Model.Support</c>) and <see cref="MMailMsg"/> are ported, as
/// is <see cref="PO"/> (the third parent-constructor overload).</para>
/// <para><b>Omitted Java members:</b> <c>serialVersionUID</c> (no Java serialization). No other member is omitted.</para>
/// <para><b>Rebase note:</b> this real class removes the <c>MUserMail</c> gaps documented in
/// <see cref="MStore"/> and <c>Compiere.Util.WebUtil</c>/<see cref="Compiere.Util.WebLogin"/>; those files were not
/// edited by this port and can be rebased onto it without changing persisted columns.</para>
/// </remarks>
public class MUserMail : X_AD_UserMail
{
    /// <summary>Delivered flag: yes ("Y"); Java's generated <c>ISDELIVERED_Yes</c>.</summary>
    private const string ISDELIVERED_Yes = "Y";

    /// <summary>Delivered flag: no ("N"); Java's generated <c>ISDELIVERED_No</c>.</summary>
    private const string ISDELIVERED_No = "N";

    /// <summary>Standard Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="AD_UserMail_ID">id.</param>
    /// <param name="trxName">trx.</param>
    public MUserMail(IDictionary<string, object?> ctx, int AD_UserMail_ID, string? trxName)
        : base(ctx, AD_UserMail_ID, trxName)
    {
    }

    /// <summary>Load Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">trx.</param>
    public MUserMail(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>User Mail.</summary>
    /// <param name="parent">Request Mail Text.</param>
    /// <param name="AD_User_ID">recipient user.</param>
    /// <param name="mail">email.</param>
    public MUserMail(MMailText parent, int AD_User_ID, EMail mail)
        : this(parent.GetCtx(), 0, parent.Get_TrxName())
    {
        SetClientOrg(parent);
        Set_ValueOfColumn(COLUMNNAME_AD_User_ID, AD_User_ID);
        Set_ValueOfColumn(COLUMNNAME_R_MailText_ID, parent.R_MailText_ID);
        //
        if (mail.IsSentOK())
        {
            Set_ValueOfColumn(COLUMNNAME_MessageID, mail.GetMessageID());
        }
        else
        {
            Set_ValueOfColumn(COLUMNNAME_MessageID, mail.GetSentMsg());
            Set_ValueOfColumn(COLUMNNAME_IsDelivered, ISDELIVERED_No);
        }
    }

    /// <summary>Parent Constructor.</summary>
    /// <param name="parent">Mail message.</param>
    /// <param name="AD_User_ID">recipient user.</param>
    /// <param name="mail">email.</param>
    public MUserMail(MMailMsg parent, int AD_User_ID, EMail mail)
        : this(parent.GetCtx(), 0, parent.Get_TrxName())
    {
        SetClientOrg(parent);
        Set_ValueOfColumn(COLUMNNAME_AD_User_ID, AD_User_ID);
        Set_ValueOfColumn(COLUMNNAME_W_MailMsg_ID, parent.W_MailMsg_ID);
        //
        if (mail.IsSentOK())
        {
            Set_ValueOfColumn(COLUMNNAME_MessageID, mail.GetMessageID());
        }
        else
        {
            Set_ValueOfColumn(COLUMNNAME_MessageID, mail.GetSentMsg());
            Set_ValueOfColumn(COLUMNNAME_IsDelivered, ISDELIVERED_No);
        }
    }

    /// <summary>New User Mail (no trx).</summary>
    /// <param name="po">persistent object.</param>
    /// <param name="AD_User_ID">recipient user.</param>
    /// <param name="mail">email.</param>
    public MUserMail(PO po, int AD_User_ID, EMail mail)
        : this(po.GetCtx(), 0, null)
    {
        SetClientOrg(po);
        Set_ValueOfColumn(COLUMNNAME_AD_User_ID, AD_User_ID);
        Subject = mail.GetSubject();
        MailText = mail.GetMessageCRLF();
        //
        if (mail.IsSentOK())
        {
            Set_ValueOfColumn(COLUMNNAME_MessageID, mail.GetMessageID());
        }
        else
        {
            Set_ValueOfColumn(COLUMNNAME_MessageID, mail.GetSentMsg());
            Set_ValueOfColumn(COLUMNNAME_IsDelivered, ISDELIVERED_No);
        }
    }

    /// <summary>Is it Delivered.</summary>
    /// <returns>true if yes.</returns>
    public new bool IsDelivered()
    {
        var s = base.IsDelivered;
        return s is not null
               && ISDELIVERED_Yes == s;
    }

    /// <summary>Is it not Delivered.</summary>
    /// <returns>true if null or no.</returns>
    public bool IsDeliveredNo()
    {
        var s = base.IsDelivered;
        return s is null
               || ISDELIVERED_No == s;
    }

    /// <summary>Is Delivered unknown.</summary>
    /// <returns>true if null.</returns>
    public bool IsDeliveredUnknown()
    {
        var s = base.IsDelivered;
        return s is null;
    }
}
