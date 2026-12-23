using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model.Core;

/// <summary>
/// Organization access of a role.
/// Port of <c>org.compiere.model.MRoleOrgAccess</c>.
/// </summary>
public class MRoleOrgAccess : X_AD_Role_OrgAccess
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MRoleOrgAccess));

    private string? m_clientName;
    private string? m_orgName;

    /// <summary>The access records of a role.</summary>
    public static MRoleOrgAccess[] GetOfRole(IDictionary<string, object?> ctx, int adRoleId)
        => Get(ctx, "SELECT * FROM AD_Role_OrgAccess WHERE AD_Role_ID=?", adRoleId);

    /// <summary>The access records of a client.</summary>
    public static MRoleOrgAccess[] GetOfClient(IDictionary<string, object?> ctx, int adClientId)
        => Get(ctx, "SELECT * FROM AD_Role_OrgAccess WHERE AD_Client_ID=?", adClientId);

    /// <summary>The access records of an organization.</summary>
    public static MRoleOrgAccess[] GetOfOrg(IDictionary<string, object?> ctx, int adOrgId)
        => Get(ctx, "SELECT * FROM AD_Role_OrgAccess WHERE AD_Org_ID=?", adOrgId);

    private static MRoleOrgAccess[] Get(IDictionary<string, object?> ctx, string sql, int id)
    {
        var list = new List<MRoleOrgAccess>();
        try
        {
            using var statement = DB.PrepareStatement(sql, [id]);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new MRoleOrgAccess(ctx, reader, null));
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "get", e);
        }

        return [.. list];
    }

    /// <summary>Creates the access records of a new organization for every non-manual role.</summary>
    public static bool CreateForOrg(MOrg org)
    {
        var counter = 0;
        var roles = MRole.GetOfClient(org.GetCtx());
        foreach (var role in roles)
        {
            if (role.IsManual != "Y")
            {
                var orgAccess = new MRoleOrgAccess(org, role.Get_ValueAsInt(role.GetColumnIndex("AD_Role_ID")));
                if (orgAccess.Save())
                {
                    counter++;
                }
            }
        }

        Log.Info(org + " - created #" + counter);
        return counter != 0;
    }

    /// <summary>Creates a role-organization access record from the current reader row.</summary>
    public MRoleOrgAccess(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader,
        string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Creates a new access record (multi-key table, so an id other than 0 is rejected).</summary>
    public MRoleOrgAccess(IDictionary<string, object?> ctx, int ignored, string? trxName = null)
        : base(ctx, 0, trxName)
    {
        if (ignored != 0)
        {
            throw new ArgumentException("Multi-Key");
        }

        IsReadOnly = "N";
    }

    /// <summary>Creates the access record for an organization and role.</summary>
    public MRoleOrgAccess(MOrg org, int adRoleId)
        : this(org.GetCtx(), 0, org.Get_TrxName())
    {
        SetClientOrg(org);
        Set_ValueNoCheck("AD_Role_ID", adRoleId);
    }

    /// <summary>Creates the access record for a role and organization.</summary>
    public MRoleOrgAccess(MRole role, int adOrgId)
        : this(role.GetCtx(), 0, role.Get_TrxName())
    {
        SetClientOrg(role.AD_Client_ID, adOrgId);
        Set_ValueNoCheck("AD_Role_ID", role.Get_ValueAsInt(role.GetColumnIndex("AD_Role_ID")));
    }

    /// <inheritdoc />
    public override string ToString()
        => "MRoleOrgAccess[" + "AD_Role_ID=" + Get_ValueAsInt(GetColumnIndex("AD_Role_ID"))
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
                Log.Log(LogLevel.Severe, "getClientName", e);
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
