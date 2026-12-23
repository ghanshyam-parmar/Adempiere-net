using System.Data.Common;
using Compiere.Model;
using Compiere.Process;
using Compiere.Util;

namespace Adempiere.Process;

/// <summary>
/// Update Role Menu.
/// Port of <c>org.adempiere.process.UpdateRoleMenu</c> (119 Java lines); the Java package
/// <c>org.adempiere.process</c> maps to the C# namespace <c>Adempiere.Process</c>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Process\Staging</c>; <c>ADempiere.Core.csproj</c> excludes
/// <c>Adempiere\Process\Staging\**\*.cs</c> from compilation, so this file is staged rather than built.</para>
/// <para><b>Line-for-line port</b>: the same <c>p_role_id</c> field, the same <c>prepare()</c> parameter loop
/// (including the empty <c>if (parameter == null) ;</c> statement and the "Unknown Parameter" log), the same
/// <c>addUpdateRole()</c> helper (where-clause, one/zero/many ID branches, the two <c>IllegalStateException</c>
/// messages) and the same <c>doIt()</c> body (<c>U_WebMenu</c> scan, <c>commitEx()</c>, rollback-and-rethrow on
/// error, prepared statement closed in <c>finally</c>, same return string).</para>
/// <para><b>Substitutions</b> (house rules): <c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// string/object?; <c>MRoleMenu.getAllIDs(Table_Name, whereClause, trxName)</c> → the inherited
/// <see cref="PO.GetAllIDs(string, string?, string?)"/> (same table-name constant, same ids); the generated
/// <c>X_U_RoleMenu</c> accessors <c>setAD_Role_ID</c>/<c>setU_WebMenu_ID</c> → the same-named settable properties;
/// <c>setIsActive(boolean)</c> → the generated Y/N string property (house rule: Y/N flags), written as
/// <c>active ? "Y" : "N"</c> like the rest of the port; <c>roleMenu.save()</c> →
/// <see cref="PO.Save(string?)"/>; <c>roleMenu.get_ID()</c> → <see cref="PO.GetID"/>; <c>IllegalStateException</c>
/// → <see cref="InvalidOperationException"/> (the port's convention for that state exception); <c>DB.prepareStatement</c>
/// → <see cref="DB.PrepareStatement(string, string?)"/>; <c>ResultSet</c> → <see cref="DbDataReader"/>;
/// <c>pstmt.close()</c> → <see cref="SqlStatement.Dispose"/>; <c>commitEx()</c>/<c>rollback()</c> → the
/// <see cref="SvrProcess"/> members.</para>
/// </remarks>
public class UpdateRoleMenu : SvrProcess
{
    /// <summary>Role id parameter value.</summary>
    private int p_role_id;

    /// <inheritdoc />
    protected override void Prepare()
    {
        ProcessInfoParameter[] para = GetParameter();
        for (int i = 0; i < para.Length; i++)
        {
            string? name = para[i].GetParameterName();

            if (para[i].GetParameter() is null)
            {
                //	Java keeps an empty statement here.
            }
            else if (string.Equals(name, "AD_Role_ID", StringComparison.Ordinal))
            {
                p_role_id = para[i].GetParameterAsInt();
            }
            else
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }
    }

    /// <summary>
    /// Create or update the role menu for a web menu.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="roleId">Role id.</param>
    /// <param name="menuId">Web menu id.</param>
    /// <param name="active">Whether the menu is active.</param>
    /// <param name="trxName">Transaction name.</param>
    /// <returns>The role menu.</returns>
    private MRoleMenu AddUpdateRole(IDictionary<string, object?> ctx, int roleId, int menuId, bool active,
        string? trxName)
    {
        string whereClause = "AD_Role_ID=" + roleId + " AND U_WebMenu_ID=" + menuId;

        int[] roleMenuIds = PO.GetAllIDs(MRoleMenu.Table_Name, whereClause, trxName);

        MRoleMenu roleMenu;
        if (roleMenuIds.Length == 1)
        {
            roleMenu = new MRoleMenu(ctx, roleMenuIds[0], trxName);
        }
        else if (roleMenuIds.Length == 0)
        {
            roleMenu = new MRoleMenu(ctx, 0, trxName);
        }
        else
        {
            throw new InvalidOperationException("More than one role menu defined.");
        }

        roleMenu.AD_Role_ID = roleId;
        roleMenu.U_WebMenu_ID = menuId;
        roleMenu.IsActive = active ? "Y" : "N";

        if (!roleMenu.Save(trxName))
        {
            throw new InvalidOperationException("Could not create/update role menu, RoleMenuId: " + roleMenu.GetID());
        }

        return roleMenu;
    }

    /// <inheritdoc />
    protected override string? DoIt()
    {
        if (p_role_id == 0)
        {
            throw new Exception("No Role defined or cannot assign menus to System Administrator");
        }

        const string sqlStmt = "SELECT U_WebMenu_ID, IsActive FROM U_WebMenu";

        SqlStatement? pstmt = null;

        try
        {
            pstmt = DB.PrepareStatement(sqlStmt, Get_TrxName());
            DbDataReader rs = pstmt.ExecuteReader();

            while (rs.Read())
            {
                int menuId = rs.GetInt32(0);
                bool active = "Y".Equals(rs.GetString(1), StringComparison.Ordinal);
                AddUpdateRole(GetCtx(), p_role_id, menuId, active, Get_TrxName());
            }

            CommitEx();
        }
        catch (Exception)
        {
            Rollback();
            throw;
        }
        finally
        {
            if (pstmt is not null)
            {
                try
                {
                    pstmt.Dispose();
                }
                catch (Exception)
                {
                    log.Log(LogLevel.Severe, "Could not close prepared statement");
                }
            }
        }

        return "Role updated successfully";
    }
}
