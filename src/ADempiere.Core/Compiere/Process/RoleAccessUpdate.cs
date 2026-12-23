using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Update Role Access.
/// Port of <c>org.compiere.process.RoleAccessUpdate</c> (127 Java lines).
/// </summary>
/// <remarks>
/// <para>The Java class extends the generated <c>RoleAccessUpdateAbstract</c>. That abstract class is not on disk as a
/// separate type in the port: its parameter constants, fields, getters/setters and <c>prepare()</c> are folded into this
/// class (same parameter names) and <see cref="Prepare"/> reads them with the ported
/// <see cref="SvrProcess.GetParameterAsInt(string)"/> / <see cref="SvrProcess.GetParameterAsBigDecimal(string)"/>
/// accessors. The generated process-id/value/name constants are not reproduced (the Java class never calls them); the
/// unused setters are omitted as well.</para>
/// <para>Language mappings (house rules): <c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>BigDecimal roleId</c> → <see cref="decimal"/>?;
/// <c>getRoleId()</c> returns <c>-1</c> when the "to" parameter is <see langword="null"/>, reproduced here with a
/// pattern test (no nullable <c>.Value</c>); <c>List&lt;Object&gt;</c> query parameters →
/// <see cref="List{T}"/> of <see cref="object"/>?; <c>Stream&lt;MRole&gt;</c> → <see cref="List{T}"/> plus a
/// <c>foreach</c>; <c>Query.setOnlyActiveRecords/setParameters/setOrderBy/list</c> →
/// <see cref="Query.SetOnlyActiveRecords(bool)"/> / <see cref="Query.SetParameters(object?[])"/> /
/// <see cref="Query.SetOrderBy(string?)"/> / <see cref="Query.List{T}"/>; <c>MRole.updateAccessRecords()</c> →
/// <see cref="MRole.UpdateAccessRecords"/>; <c>log</c>/<c>getProcessLog()</c> →
/// <see cref="SvrProcess.AddLog(int, DateTime?, decimal?, string?)"/> and the inherited <see cref="CLogger"/>.</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization); the static <c>logger</c> and
/// <c>main()</c> test harness (only <c>main</c> uses the logger, it drives the removed <c>ProcessBuilder</c> DSL and
/// <c>Adempiere.startupEnvironment</c>, and no ported process class keeps a <c>main</c>); Java's <c>throws Exception</c>
/// declaration has no C# counterpart (no checked exceptions).</para>
/// </remarks>
public class RoleAccessUpdate : SvrProcess
{
    /// <summary>Parameter Name for Client.</summary>
    private const string AD_CLIENT_ID = "AD_Client_ID";

    /// <summary>Parameter Name for Role.</summary>
    private const string AD_ROLE_ID = "AD_Role_ID";

    /// <summary>Parameter Value for Client.</summary>
    private int clientId;

    /// <summary>Parameter Value for Role.</summary>
    private decimal? roleId;

    /// <inheritdoc />
    protected override void Prepare()
    {
        clientId = GetParameterAsInt(AD_CLIENT_ID);
        roleId = GetParameterAsBigDecimal(AD_ROLE_ID);
    }

    /// <summary>Getter Parameter Value for Client.</summary>
    /// <returns>Client id.</returns>
    private int GetClientId() => clientId;

    /// <summary>Getter Parameter Value for Role.</summary>
    /// <returns>Role id, or -1 when no role was passed.</returns>
    private int GetRoleId() => roleId is decimal value ? (int)value : -1;

    /// <inheritdoc />
    protected override string? DoIt()
    {
        GetProcessLog().Info("AD_Client_ID=" + GetClientId() + ", AD_Role_ID=" + GetRoleId());

        foreach (var role in GetRoles(GetClientId(), GetRoleId()))
        {
            UpdateRole(role);
        }

        return "";
    }

    /// <summary>Roles to update.</summary>
    /// <param name="clientId">Client id (0 = all).</param>
    /// <param name="roleId">Role id (-1 = all).</param>
    /// <returns>Active roles, ordered by client and name.</returns>
    private List<MRole> GetRoles(int clientId, int roleId)
    {
        List<object?> parameters = [];
        var whereClause = "";

        if (clientId > 0)
        {
            whereClause = "AD_Client_ID=?";
            parameters.Add(clientId);
        }

        if (roleId >= 0)
        {
            if (whereClause.Length != 0)
            {
                whereClause += " AND ";
            }

            whereClause += "AD_Role_ID=?";
            parameters.Add(roleId);
        }

        return GetRoleQuery(whereClause)
            .SetOnlyActiveRecords(true)
            .SetParameters(parameters.ToArray())
            .SetOrderBy("AD_Client_ID, Name")
            .List<MRole>();
    }

    /// <summary>Process logger.</summary>
    /// <returns>The inherited process logger.</returns>
    private CLogger GetProcessLog() => log;

    /// <summary>Role query.</summary>
    /// <param name="whereClause">Where clause.</param>
    /// <returns>The query over <c>AD_Role</c>.</returns>
    private Query GetRoleQuery(string whereClause)
        => new(GetCtx(), I_AD_Role.Table_Name, whereClause, Get_TrxName());

    /// <summary>Update one role's access records.</summary>
    /// <param name="role">Role.</param>
    private void UpdateRole(MRole role)
    {
        AddLog(0, null, null, role.Name + ": " + role.UpdateAccessRecords());
    }
}   //	RoleAccessUpdate
