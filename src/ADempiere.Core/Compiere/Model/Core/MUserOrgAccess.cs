using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model.Core;

/// <summary>
/// Organization access of a user.
/// Port of <c>org.compiere.model.MUserOrgAccess</c>.
/// </summary>
public class MUserOrgAccess : X_AD_User_OrgAccess
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MUserOrgAccess));

    private string? m_clientName;
    private string? m_orgName;

    /// <summary>The access records of a user.</summary>
    public static MUserOrgAccess[] GetOfUser(IDictionary<string, object?> ctx, int adUserId)
        => Get(ctx, "SELECT * FROM AD_User_OrgAccess WHERE AD_User_ID=?", adUserId);

    private static MUserOrgAccess[] Get(IDictionary<string, object?> ctx, string sql, int id)
    {
        var list = new List<MUserOrgAccess>();
        try
        {
            using var statement = DB.PrepareStatement(sql, [id]);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new MUserOrgAccess(ctx, reader, null));
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, sql, e);
        }

        return [.. list];
    }

    /// <summary>Creates a user-organization access record from the current reader row.</summary>
    public MUserOrgAccess(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader,
        string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Creates a new access record (multi-key table, so an id other than 0 is rejected).</summary>
    public MUserOrgAccess(IDictionary<string, object?> ctx, int ignored, string? trxName = null)
        : base(ctx, 0, trxName)
    {
        if (ignored != 0)
        {
            throw new ArgumentException("Multi-Key");
        }

        IsReadOnly = "N";
    }

    /// <summary>Creates the access record for an organization and user.</summary>
    public MUserOrgAccess(MOrg org, int adUserId)
        : this(org.GetCtx(), 0, org.Get_TrxName())
    {
        SetClientOrg(org);
        Set_ValueNoCheck("AD_User_ID", adUserId);
    }

    /// <summary>Creates the access record for a user and organization.</summary>
    public MUserOrgAccess(MUser user, int adOrgId)
        : this(user.GetCtx(), 0, user.Get_TrxName())
    {
        SetClientOrg(user.AD_Client_ID, adOrgId);
        Set_ValueNoCheck("AD_User_ID", user.Get_ValueAsInt(user.GetColumnIndex("AD_User_ID")));
    }

    /// <inheritdoc />
    public override string ToString()
        => "MUserOrgAccess[" + "AD_User_ID=" + Get_ValueAsInt(GetColumnIndex("AD_User_ID"))
           + ",AD_Client_ID=" + AD_Client_ID
           + ",AD_Org_ID=" + AD_Org_ID
           + ",RO=" + IsReadOnly
           + "]";

    /// <summary>The translated client/organization description.</summary>
    public string ToStringX(IDictionary<string, object?> ctx)
        => Msg.Translate(ctx, "AD_Client_ID") + "=" + GetClientName() + " - "
           + Msg.Translate(ctx, "AD_Org_ID") + "=" + GetOrgName();

    /// <summary>The client name (cached).</summary>
    public string? GetClientName()
    {
        if (m_clientName is null)
        {
            const string Sql = "SELECT c.Name, o.Name "
                               + "FROM AD_Client c INNER JOIN AD_Org o ON (c.AD_Client_ID=o.AD_Client_ID) "
                               + "WHERE o.AD_Org_ID=?";
            try
            {
                using var statement = DB.PrepareStatement(Sql, [AD_Org_ID]);
                using var reader = statement.ExecuteReader();
                if (reader.Read())
                {
                    m_clientName = reader.IsDBNull(0) ? null : reader.GetString(0);
                    m_orgName = reader.IsDBNull(1) ? null : reader.GetString(1);
                }
            }
            catch (Exception e)
            {
                Log.Log(LogLevel.Severe, Sql, e);
            }
        }

        return m_clientName;
    }

    /// <summary>The organization name (cached, loaded with the client name).</summary>
    public string? GetOrgName()
    {
        if (m_orgName is null)
        {
            _ = GetClientName();
        }

        return m_orgName;
    }
}
