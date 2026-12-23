using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Alert recipient.
/// Port of <c>org.compiere.model.MAlertRecipient</c>.
/// </summary>
public class MAlertRecipient : X_AD_AlertRecipient
{
    /// <summary>Loads an alert recipient by ID.</summary>
    public MAlertRecipient(IDictionary<string, object?> ctx, int adAlertRecipientId, string? trxName = null)
        : base(ctx, adAlertRecipientId, trxName)
    {
    }

    /// <summary>Creates an alert recipient from the current reader row.</summary>
    public MAlertRecipient(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>The user, or -1 when the alert is addressed to a role only.</summary>
    public int GetAD_User_ID()
        => Get_Value("AD_User_ID") is int value ? value : -1;

    /// <summary>The role, or -1 when the alert is addressed to a user only.</summary>
    public int GetAD_Role_ID()
        => Get_Value("AD_Role_ID") is int value ? value : -1;

    /// <inheritdoc />
    public override string ToString()
        => "MAlertRecipient[" + GetID()
           + ",AD_User_ID=" + GetAD_User_ID()
           + ",AD_Role_ID=" + GetAD_Role_ID()
           + "]";
}
