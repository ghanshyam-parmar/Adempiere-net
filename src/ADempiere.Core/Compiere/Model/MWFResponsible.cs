using Adempiere.Core.Domains.Models;
using Compiere.Model.Core;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Workflow responsible (invoker, role, human or organization).
/// Port of <c>org.compiere.model.MWFResponsible</c>.
/// </summary>
public class MWFResponsible : X_AD_WF_Responsible
{
    /// <summary>Responsible type: organization.</summary>
    public const string RESPONSIBLETYPE_Organization = "O";

    /// <summary>Responsible type: human.</summary>
    public const string RESPONSIBLETYPE_Human = "H";

    /// <summary>Responsible type: role.</summary>
    public const string RESPONSIBLETYPE_Role = "R";

    /// <summary>Responsible type: system resource.</summary>
    public const string RESPONSIBLETYPE_SystemResource = "S";

    private static readonly CCache<int, MWFResponsible> s_cache = new("AD_WF_Responsible", 10);
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MWFResponsible));

    /// <summary>The cached responsible, or <see langword="null"/>.</summary>
    public static MWFResponsible? Get(IDictionary<string, object?> ctx, int adWfResponsibleId)
    {
        var cached = s_cache.Get(adWfResponsibleId);
        if (cached is not null)
        {
            return cached;
        }

        var retValue = new MWFResponsible(ctx, adWfResponsibleId, null);
        if (retValue.GetID() != 0)
        {
            s_cache.Put(adWfResponsibleId, retValue);
        }

        return retValue;
    }

    /// <summary>Loads a responsible by ID.</summary>
    public MWFResponsible(IDictionary<string, object?> ctx, int adWfResponsibleId, string? trxName = null)
        : base(ctx, adWfResponsibleId, trxName)
    {
    }

    /// <summary>Creates a responsible from the current reader row.</summary>
    public MWFResponsible(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader,
        string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Whether the responsible is the invoker (no user, no role).</summary>
    public bool IsInvoker()
        => Get_ValueAsInt(GetColumnIndex("AD_User_ID")) == 0
           && Get_ValueAsInt(GetColumnIndex("AD_Role_ID")) == 0;

    /// <summary>Whether the responsible is a role.</summary>
    public bool IsRole()
        => RESPONSIBLETYPE_Role.Equals(ResponsibleType)
           && Get_ValueAsInt(GetColumnIndex("AD_Role_ID")) != 0;

    /// <summary>The role of the responsible, or <see langword="null"/>.</summary>
    public MRole? GetRole()
    {
        if (!IsRole())
        {
            return null;
        }

        return MRole.Get(GetCtx(), Get_ValueAsInt(GetColumnIndex("AD_Role_ID")));
    }

    /// <summary>Whether the responsible is a human.</summary>
    public bool IsHuman()
        => RESPONSIBLETYPE_Human.Equals(ResponsibleType)
           && Get_ValueAsInt(GetColumnIndex("AD_User_ID")) != 0;

    /// <summary>Whether the responsible is an organization.</summary>
    public bool IsOrganization()
        => RESPONSIBLETYPE_Organization.Equals(ResponsibleType)
           && AD_Org_ID != 0;

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        if (RESPONSIBLETYPE_Role.Equals(ResponsibleType)
            && Get_ValueAsInt(GetColumnIndex("AD_Role_ID")) == 0
            && AD_Client_ID > 0)
        {
            Log.SaveError("Error", Msg.ParseTranslation(GetCtx(), "@RequiredEnter@ @AD_Role_ID@"));
            return false;
        }

        // User not used.
        if (!RESPONSIBLETYPE_Human.Equals(ResponsibleType)
            && Get_ValueAsInt(GetColumnIndex("AD_User_ID")) > 0)
        {
            Set_ValueNoCheck("AD_User_ID", 0);
        }

        // Role not used.
        if (!RESPONSIBLETYPE_Role.Equals(ResponsibleType)
            && Get_ValueAsInt(GetColumnIndex("AD_Role_ID")) > 0)
        {
            Set_ValueNoCheck("AD_Role_ID", 0);
        }

        return true;
    }

    /// <inheritdoc />
    public override string ToString()
    {
        var sb = new System.Text.StringBuilder("MWFResponsible[");
        sb.Append(GetID())
            .Append('-').Append(Name)
            .Append(",Type=").Append(ResponsibleType);
        if (Get_ValueAsInt(GetColumnIndex("AD_User_ID")) != 0)
        {
            sb.Append(",AD_User_ID=").Append(Get_ValueAsInt(GetColumnIndex("AD_User_ID")));
        }

        if (Get_ValueAsInt(GetColumnIndex("AD_Role_ID")) != 0)
        {
            sb.Append(",AD_Role_ID=").Append(Get_ValueAsInt(GetColumnIndex("AD_Role_ID")));
        }

        sb.Append(']');
        return sb.ToString();
    }
}
