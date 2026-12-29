using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Util;
using System.Data.Common;
using System.Reflection;
using System.Xml.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Compiere.Model.Product;
using Compiere.Model.Cost;
using Compiere.Model.Acct.Core;
using Compiere.Process;
using DocActionInterface = Compiere.Process.DocAction;

namespace Compiere.Model.Core;

/// <summary>
/// Role with row/column/table/organization access control.
/// Port of <c>org.compiere.model.MRole</c>.
/// </summary>
/// <remarks>
/// The class is written as two partial files so the port could be staged; together they are the complete Java class.
/// Substitutions:
/// <list type="bullet">
/// <item><c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of string/object, as everywhere in this port.</item>
/// <item><c>Env.setContext(...)</c> has no port equivalent, so the <c>#User_Org</c> context value is written into the
/// context dictionary directly.</item>
/// <item>The <c>USERLEVEL_*</c>/<c>PREFERENCETYPE_*</c> (<c>X_AD_Role</c>) and <c>ACCESSLEVEL_*</c> (<c>X_AD_Table</c>)
/// reference-list constants are not emitted by the generator, so they are declared here with the Java values.</item>
/// <item><c>java.lang.reflect.Array.newInstance</c> in <c>mergeAccess</c> → <c>Enumerable.ToArray</c> on the merged list.</item>
/// </list>
/// </remarks>
public partial class MRole : X_AD_Role
{
    /// <summary>User level: system.</summary>
    public const string USERLEVEL_System = "S";

    /// <summary>User level: client.</summary>
    public const string USERLEVEL_Client = "C";

    /// <summary>User level: client plus organization.</summary>
    public const string USERLEVEL_ClientPlusOrganization = "CO";

    /// <summary>User level: organization.</summary>
    public const string USERLEVEL_Organization = "O";

    /// <summary>Preference type: none.</summary>
    public const string PREFERENCETYPE_None = "N";

    /// <summary>Preference type: organization.</summary>
    public const string PREFERENCETYPE_Organization = "O";

    /// <summary>Table access level: organization.</summary>
    public const string ACCESSLEVEL_Organization = "1";

    /// <summary>Table access level: client.</summary>
    public const string ACCESSLEVEL_ClientOnly = "2";

    /// <summary>Table access level: client plus organization.</summary>
    public const string ACCESSLEVEL_ClientPlusOrganization = "3";

    /// <summary>Table access level: system only.</summary>
    public const string ACCESSLEVEL_SystemOnly = "4";

    /// <summary>Table access level: system plus client.</summary>
    public const string ACCESSLEVEL_SystemPlusClient = "6";

    /// <summary>Table access level: all.</summary>
    public const string ACCESSLEVEL_All = "7";

    /// <summary>Read-write SQL flag.</summary>
    public const bool SQL_RW = true;

    /// <summary>Read-only SQL flag.</summary>
    public const bool SQL_RO = false;

    /// <summary>Fully-qualified SQL flag.</summary>
    public const bool SQL_FULLYQUALIFIED = true;

    /// <summary>Not-qualified SQL flag.</summary>
    public const bool SQL_NOTQUALIFIED = false;

    /// <summary>The super-user id.</summary>
    public const int SUPERUSER_USER_ID = 100;

    /// <summary>The system-user id.</summary>
    public const int SYSTEM_USER_ID = 0;

    private const string INCLUDE = "_Include";
    private const string EXCLUDE = "_Exclude";
    private const string ROLE_KEY = "org.compiere.model.DefaultRole";

    private static readonly CCache<string, MRole?> s_roles = new("AD_Role", 5);
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MRole));
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MRole));

    private int m_AD_User_ID = -1;
    private OrgAccess[]? m_orgAccess;
    private MTableAccess[]? m_tableAccess;
    private MColumnAccess[]? m_columnAccess;
    private MRecordAccess[]? m_recordAccess;
    private MRecordAccess[]? m_recordDependentAccess;
    private DependentRecordAccess? recordAccessTableDefinition;

    private Dictionary<int, string?>? m_tableAccessLevel;
    private Dictionary<string, int>? m_tableName;
    private HashSet<string>? m_viewName;
    private Dictionary<string, string>? m_tableIdName;

    private Dictionary<int, bool>? m_windowAccess;
    private Dictionary<int, bool>? m_processAccess;
    private Dictionary<int, bool>? m_taskAccess;
    private Dictionary<int, bool>? m_workflowAccess;
    private Dictionary<int, bool>? m_formAccess;
    private Dictionary<int, bool>? m_browseAccess;
    private Dictionary<int, bool>? m_dashboardAccess;

    private List<MRole>? m_includedRoles;
    private MRole? m_parent;
    private int m_includedSeqNo = -1;

    /// <summary>Sets the default role in the context.</summary>
    public static void SetDefaultRole(MRole? defaultRole)
    {
        if (defaultRole is null)
        {
            Env.GetCtx().Remove(ROLE_KEY);
            return;
        }

        Env.GetCtx().Remove(ROLE_KEY);
        Env.GetCtx()[ROLE_KEY] = defaultRole;
    }

    private static MRole? GetDefaultRole() => Env.GetCtx().TryGetValue(ROLE_KEY, out var role) ? role as MRole : null;

    /// <summary>The role of a user, optionally reloaded.</summary>
    public static MRole Get(IDictionary<string, object?> ctx, int roleId, int userId, bool reload)
    {
        s_log.Info("AD_Role_ID=" + roleId + ", AD_User_ID=" + userId + ", reload=" + reload);
        var key = roleId + "_" + userId;
        var role = s_roles.Get(key);
        if (role is null || reload)
        {
            role = new Query(ctx, Table_Name, "AD_Role_ID=?", null)
                .SetParameters(roleId)
                .First<MRole>();
            s_roles.Put(key, role);
            if (role is not null)
            {
                role.SetAD_User_ID(userId);
                role.LoadAccess(reload);
                s_log.Info(role.ToString());
            }
        }

        return role!;
    }

    /// <summary>The role of the current user.</summary>
    public static MRole Get(IDictionary<string, object?> ctx, int roleId)
        => Get(ctx, roleId, Env.GetAD_User_ID(ctx), false);

    /// <summary>The roles of the current client.</summary>
    public static MRole[] GetOfClient(IDictionary<string, object?> ctx)
        => [.. new Query(ctx, Table_Name, "AD_Client_ID=?", null)
            .SetParameters(Env.GetAD_Client_ID(ctx))
            .List<MRole>()];

    /// <summary>The roles matching a where clause.</summary>
    public static MRole[] GetOf(IDictionary<string, object?> ctx, string whereClause)
        => [.. new Query(ctx, Table_Name, whereClause, null).List<MRole>()];

    /// <summary>Loads a role by ID.</summary>
    public MRole(IDictionary<string, object?> ctx, int adRoleId, string? trxName = null)
        : base(ctx, adRoleId, trxName)
    {
        // ID=0 == System Administrator.
        if (adRoleId == 0)
        {
            IsCanExport = "Y";
            IsCanReport = "Y";
            IsManual = "N";
            IsPersonalAccess = "N";
            IsPersonalLock = "N";
            IsShowAcct = "N";
            IsAccessAllOrgs = "N";
            UserLevel = USERLEVEL_Organization;
            PreferenceType = PREFERENCETYPE_Organization;
            IsChangeLog = "N";
            OverwritePriceLimit = "N";
            IsUseUserOrgAccess = "N";
            MaxQueryRecords = 0;
            ConfirmQueryRecords = 0;
        }
    }

    /// <summary>Creates a role from the current reader row.</summary>
    public MRole(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>The confirm-query threshold (500 when unset).</summary>
    public int GetConfirmQueryRecords()
    {
        var no = ConfirmQueryRecords;
        return no == 0 ? 500 : no;
    }

    /// <summary>Whether a query needs confirmation.</summary>
    public bool IsQueryRequire(int noRecords)
    {
        if (noRecords < 2)
        {
            return false;
        }

        var max = MaxQueryRecords;
        if (max > 0 && noRecords > max)
        {
            return true;
        }

        var qu = GetConfirmQueryRecords();
        return noRecords > qu;
    }

    /// <summary>Whether a query exceeds the maximum.</summary>
    public bool IsQueryMax(int noRecords)
    {
        var max = MaxQueryRecords;
        return max > 0 && noRecords > max;
    }


    /// <inheritsdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        if (AD_Client_ID == 0)
        {
            UserLevel = USERLEVEL_System;
        }
        else if (UserLevel == USERLEVEL_System)
        {
            Log.SaveWarning("AccessTableNoUpdate", Msg.GetElement(GetCtx(), "UserLevel"));
            return false;
        }

        return true;
    }

    /// <inheritdoc />
    protected override bool AfterSave(bool newRecord, bool success)
    {
        if (newRecord && success)
        {
            // Add role to SuperUser.
            var su = new MUserRoles(GetCtx(), SUPERUSER_USER_ID, Get_ValueAsInt(GetColumnIndex("AD_Role_ID")),
                Get_TrxName());
            su.SaveEx();
            // Add role to the creating user.
            if (CreatedBy != SUPERUSER_USER_ID)
            {
                var ur = new MUserRoles(GetCtx(), CreatedBy, Get_ValueAsInt(GetColumnIndex("AD_Role_ID")),
                    Get_TrxName());
                ur.SaveEx();
            }

            UpdateAccessRecords();
        }
        else if (Is_ValueChanged("UserLevel"))
        {
            UpdateAccessRecords();
        }

        // Default role changed.
        var defaultRole = GetDefaultRole();
        if (defaultRole is not null && defaultRole.GetID() == GetID())
        {
            SetDefaultRole(this);
        }

        return success;
    }

    /// <inheritdoc />
    protected override bool AfterDelete(bool success)
    {
        if (success)
        {
            DeleteAccessRecords();
        }

        return success;
    }

    /// <summary>Creates the access records for all windows/processes/forms/browsers/workflows/dashboards.</summary>
    public string UpdateAccessRecords()
    {
        if (IsManual == "Y")
        {
            return "-";
        }

        var roleClientOrgUser = Get_ValueAsInt(GetColumnIndex("AD_Role_ID")) + ","
                                + AD_Client_ID + "," + AD_Org_ID + ",'Y', CURRENT_TIMESTAMP,"
                                + UpdatedBy + ", CURRENT_TIMESTAMP," + UpdatedBy
                                + ",'Y'"; // IsReadWrite

        const string SqlWindow = "INSERT INTO AD_Window_Access "
                                 + "(AD_Window_ID, AD_Role_ID,"
                                 + " AD_Client_ID,AD_Org_ID,IsActive,Created,CreatedBy,Updated,UpdatedBy,IsReadWrite) "
                                 + "SELECT DISTINCT w.AD_Window_ID, ";
        // roleClientOrgUser + " FROM AD_Window w ... " is appended below with the access-level filter.
        const string SqlProcess = "INSERT INTO AD_Process_Access "
                                  + "(AD_Process_ID, AD_Role_ID,"
                                  + " AD_Client_ID,AD_Org_ID,IsActive,Created,CreatedBy,Updated,UpdatedBy,IsReadWrite) "
                                  + "SELECT DISTINCT p.AD_Process_ID, ";
        const string SqlForm = "INSERT INTO AD_Form_Access "
                               + "(AD_Form_ID, AD_Role_ID,"
                               + " AD_Client_ID,AD_Org_ID,IsActive,Created,CreatedBy,Updated,UpdatedBy,IsReadWrite) "
                               + "SELECT f.AD_Form_ID, ";
        const string SqlBrowse = "INSERT INTO AD_Browse_Access "
                                 + "(AD_Browse_ID, AD_Role_ID,"
                                 + " AD_Client_ID,AD_Org_ID,IsActive,Created,CreatedBy,Updated,UpdatedBy,IsReadWrite) "
                                 + "SELECT b.AD_Browse_ID, ";
        const string SqlWorkflow = "INSERT INTO AD_WorkFlow_Access "
                                   + "(AD_WorkFlow_ID, AD_Role_ID,"
                                   + " AD_Client_ID,AD_Org_ID,IsActive,Created,CreatedBy,Updated,UpdatedBy,IsReadWrite) "
                                   + "SELECT w.AD_WorkFlow_ID, ";
        var sqlDocAction = "INSERT INTO AD_Document_Action_Access "
                           + "(AD_Client_ID,AD_Org_ID,IsActive,Created,CreatedBy,Updated,UpdatedBy,"
                           + "C_DocType_ID , AD_Ref_List_ID, AD_Role_ID) "
                           + "(SELECT "
                           + AD_Client_ID + ",0,'Y', CURRENT_TIMESTAMP,"
                           + UpdatedBy + ", CURRENT_TIMESTAMP," + UpdatedBy
                           + ", doctype.C_DocType_ID, action.AD_Ref_List_ID, rol.AD_Role_ID "
                           + "FROM AD_Client client "
                           + "INNER JOIN C_DocType doctype ON (doctype.AD_Client_ID=client.AD_Client_ID) "
                           + "INNER JOIN AD_Ref_List action ON (action.AD_Reference_ID=135) "
                           + "INNER JOIN AD_Role rol ON (rol.AD_Client_ID=client.AD_Client_ID "
                           + "AND rol.AD_Role_ID=" + Get_ValueAsInt(GetColumnIndex("AD_Role_ID"))
                           + ") )";
        const string SqlDashboard = "INSERT INTO AD_Dashboard_Access "
                                    + "(PA_DashboardContent_ID, AD_Role_ID,"
                                    + " AD_Client_ID,AD_Org_ID,IsActive,Created,CreatedBy,Updated,UpdatedBy) "
                                    + "SELECT b.PA_DashboardContent_ID, ";
        const string SqlAspAccess = "INSERT INTO ASP_Level_Access "
                                    + "(ASP_Level_ID, AD_Role_ID,"
                                    + " AD_Client_ID,AD_Org_ID,IsActive,Created,CreatedBy,Updated,UpdatedBy) "
                                    + "SELECT l.ASP_Level_ID, ";

        string roleAccessLevel;
        string? roleAccessLevelWin = null;
        if (USERLEVEL_System == UserLevel)
        {
            roleAccessLevel = "('4','7','6')";
        }
        else if (USERLEVEL_Client == UserLevel)
        {
            roleAccessLevel = "('7','6','3','2')";
        }
        else if (USERLEVEL_ClientPlusOrganization == UserLevel)
        {
            roleAccessLevel = "('7','6','3','2','1')";
        }
        else // USERLEVEL_Organization
        {
            roleAccessLevel = "('3','1','7')";
            roleAccessLevelWin = roleAccessLevel + " AND w.Name NOT LIKE '%(all)%'";
        }

        roleAccessLevelWin ??= roleAccessLevel;
        //
        var whereDel = " WHERE AD_Role_ID=" + Get_ValueAsInt(GetColumnIndex("AD_Role_ID"));
        //
        _ = DB.ExecuteUpdate("DELETE FROM AD_Window_Access" + whereDel, parameters: null, Get_TrxName());
        var win = DB.ExecuteUpdate(SqlWindow + roleClientOrgUser
                                        + " FROM AD_Window w"
                                        + " INNER JOIN AD_Tab t ON (w.AD_Window_ID=t.AD_Window_ID)"
                                        + " INNER JOIN AD_Table tt ON (t.AD_Table_ID=tt.AD_Table_ID) "
                                        + "WHERE t.SeqNo=(SELECT MIN(SeqNo) FROM AD_Tab xt "
                                        + "WHERE xt.AD_Window_ID=w.AD_Window_ID) "
                                        + "AND tt.AccessLevel IN " + roleAccessLevelWin,
            parameters: null, Get_TrxName());
        _ = DB.ExecuteUpdate("DELETE FROM AD_Process_Access" + whereDel, parameters: null, Get_TrxName());
        var proc = DB.ExecuteUpdate(SqlProcess + roleClientOrgUser
                                         + " FROM AD_Process p "
                                         + "WHERE AccessLevel IN " + roleAccessLevel,
            parameters: null, Get_TrxName());
        _ = DB.ExecuteUpdate("DELETE FROM AD_Form_Access" + whereDel, parameters: null, Get_TrxName());
        var form = DB.ExecuteUpdate(SqlForm + roleClientOrgUser
                                         + " FROM AD_Form f "
                                         + "WHERE AccessLevel IN " + roleAccessLevel,
            parameters: null, Get_TrxName());
        _ = DB.ExecuteUpdate("DELETE FROM AD_Browse_Access" + whereDel, parameters: null, Get_TrxName());
        var browse = DB.ExecuteUpdate(SqlBrowse + roleClientOrgUser
                                           + " FROM AD_Browse b "
                                           + "WHERE AccessLevel IN " + roleAccessLevel,
            parameters: null, Get_TrxName());
        _ = DB.ExecuteUpdate("DELETE FROM AD_WorkFlow_Access" + whereDel, parameters: null, Get_TrxName());
        var wf = DB.ExecuteUpdate(SqlWorkflow + roleClientOrgUser
                                       + " FROM AD_WorkFlow w "
                                       + "WHERE AccessLevel IN " + roleAccessLevel,
            parameters: null, Get_TrxName());
        _ = DB.ExecuteUpdate("DELETE FROM AD_Document_Action_Access" + whereDel, parameters: null, Get_TrxName());
        var docact = DB.ExecuteUpdate(sqlDocAction, parameters: null, Get_TrxName());
        _ = DB.ExecuteUpdate("DELETE FROM AD_Dashboard_Access" + whereDel, parameters: null, Get_TrxName());
        var dashboard = DB.ExecuteUpdate(SqlDashboard + Get_ValueAsInt(GetColumnIndex("AD_Role_ID")) + ","
                                         + AD_Client_ID + "," + AD_Org_ID + ",'Y', CURRENT_TIMESTAMP,"
                                         + UpdatedBy + ", CURRENT_TIMESTAMP," + UpdatedBy + " "
                                         + "FROM PA_DashboardContent b "
                                         + "WHERE AccessLevel IN " + roleAccessLevel,
            parameters: null, Get_TrxName());
        _ = DB.ExecuteUpdate("DELETE FROM ASP_Level_Access" + whereDel, parameters: null, Get_TrxName());
        var aspLevel = DB.ExecuteUpdate(SqlAspAccess + Get_ValueAsInt(GetColumnIndex("AD_Role_ID")) + ","
                                        + AD_Client_ID + "," + AD_Org_ID + ", l.IsActive, CURRENT_TIMESTAMP,"
                                        + UpdatedBy + ", CURRENT_TIMESTAMP," + UpdatedBy + " "
                                        + "FROM ASP_Level l "
                                        + "WHERE l.IsActive = 'Y'",
            parameters: null, Get_TrxName());

        Log.Fine("AD_Window_ID=" + win + ", AD_Process_ID=" + proc
                 + ", AD_Form_ID=" + form + ", AD_Browse_ID=" + browse
                 + ", AD_Workflow_ID=" + wf + ", AD_Document_Action_Access=" + docact
                 + ", PA_DashboardContent_ID=" + dashboard + ", ASP_Level_ID=" + aspLevel);

        LoadAccess(true);
        return "@AD_Window_ID@ #" + win
               + " -  @AD_Process_ID@ #" + proc
               + " -  @AD_Form_ID@ #" + form
               + " -  @AD_Browse_ID@ #" + browse
               + " -  @AD_Workflow_ID@ #" + wf
               + " -  @DocAction@ #" + docact
               + " -  @PA_DashboardContent_ID@ #" + dashboard
               + " -  @ASP_Level_ID@ #" + aspLevel;
    }

    private void DeleteAccessRecords()
    {
        var whereDel = " WHERE AD_Role_ID=" + Get_ValueAsInt(GetColumnIndex("AD_Role_ID"));
        var winDel = DB.ExecuteUpdate("DELETE FROM AD_Window_Access" + whereDel, parameters: null, Get_TrxName());
        var procDel = DB.ExecuteUpdate("DELETE FROM AD_Process_Access" + whereDel, parameters: null, Get_TrxName());
        var formDel = DB.ExecuteUpdate("DELETE FROM AD_Form_Access" + whereDel, parameters: null, Get_TrxName());
        var browseDel = DB.ExecuteUpdate("DELETE FROM AD_Browse_Access" + whereDel, parameters: null, Get_TrxName());
        var wfDel = DB.ExecuteUpdate("DELETE FROM AD_WorkFlow_Access" + whereDel, parameters: null, Get_TrxName());
        var docactDel = DB.ExecuteUpdate("DELETE FROM AD_Document_Action_Access" + whereDel, parameters: null,
            Get_TrxName());
        var dashboardDel = DB.ExecuteUpdate("DELETE FROM AD_Dashboard_Access" + whereDel, parameters: null,
            Get_TrxName());
        var aspLevelDel = DB.ExecuteUpdate("DELETE FROM ASP_Level_Access" + whereDel, parameters: null, Get_TrxName());
        Log.Fine("AD_Window_Access=" + winDel + ", AD_Process_Access=" + procDel
                 + ", AD_Form_Access=" + formDel + ", AD_Browse_Access=" + browseDel
                 + ", AD_Workflow_Access=" + wfDel + ", AD_Document_Action_Access=" + docactDel
                 + ", AD_Dashboard_Access=" + dashboardDel + ", ASP_Level_Access=" + aspLevelDel);
    }

    /// <inheritdoc />
    public override string ToString()
        => "MRole[" + Get_ValueAsInt(GetColumnIndex("AD_Role_ID")) + "," + Name
           + ",UserLevel=" + UserLevel
           + "," + GetClientWhere(false)
           + "," + GetOrgWhere(false)
           + "]";

    /// <summary>The translated role summary.</summary>
    public string ToStringX(IDictionary<string, object?> ctx)
    {
        var sb = new System.Text.StringBuilder();
        sb.Append(Msg.Translate(ctx, "AD_Role_ID")).Append('=').Append(Name)
            .Append(" - ").Append(Msg.Translate(ctx, "IsCanExport")).Append('=').Append(IsCanExport)
            .Append(" - ").Append(Msg.Translate(ctx, "IsCanReport")).Append('=').Append(IsCanReport)
            .Append(Env.NL).Append(Env.NL);
        //
        foreach (var access in m_orgAccess!)
        {
            sb.Append(access.ToString()).Append(Env.NL);
        }

        sb.Append(Env.NL);
        //
        LoadTableAccess(false);
        foreach (var access in m_tableAccess!)
        {
            sb.Append(access.ToStringX(ctx)).Append(Env.NL);
        }

        if (m_tableAccess!.Length > 0)
        {
            sb.Append(Env.NL);
        }

        //
        LoadColumnAccess(false);
        foreach (var access in m_columnAccess!)
        {
            sb.Append(access.ToStringX(ctx)).Append(Env.NL);
        }

        if (m_columnAccess!.Length > 0)
        {
            sb.Append(Env.NL);
        }

        //
        LoadRecordAccess(false);
        foreach (var access in m_recordAccess!)
        {
            sb.Append(access.ToStringX(ctx)).Append(Env.NL);
        }

        return sb.ToString();
    }

    /// <summary>Sets the user the role is loaded for.</summary>
    public void SetAD_User_ID(int adUserId) => m_AD_User_ID = adUserId;

    /// <summary>The user the role is loaded for.</summary>
    public int GetAD_User_ID() => m_AD_User_ID;

    /// <summary>Loads all access data.</summary>
    public void LoadAccess(bool reload)
    {
        LoadOrgAccess(reload);
        LoadTableAccess(reload);
        LoadTableInfo(reload);
        LoadColumnAccess(reload);
        LoadRecordAccess(reload);
        if (reload)
        {
            m_windowAccess = null;
            m_processAccess = null;
            m_taskAccess = null;
            m_workflowAccess = null;
            m_formAccess = null;
            m_browseAccess = null;
            m_dashboardAccess = null;
        }

        LoadIncludedRoles(reload); // metas-2009_0021_AP1_G94
    }

    private void LoadOrgAccess(bool reload)
    {
        if (!(reload || m_orgAccess is null))
        {
            return;
        }

        var list = new List<OrgAccess>();
        if (IsUseUserOrgAccess == "Y")
        {
            LoadOrgAccessUser(list);
        }
        else
        {
            LoadOrgAccessRole(list);
        }

        m_orgAccess = [.. list];
        Log.Fine("#" + m_orgAccess.Length + (reload ? " - reload" : ""));
        if (Ini.IsClient())
        {
            var sb = new System.Text.StringBuilder();
            for (var i = 0; i < m_orgAccess.Length; i++)
            {
                if (i > 0)
                {
                    sb.Append(',');
                }

                sb.Append(m_orgAccess[i].AD_Org_ID);
            }

            Env.GetCtx()["#User_Org"] = sb.ToString();
        }
    }

    private void LoadOrgAccessUser(List<OrgAccess> list)
    {
        var userOrgAccesses = new Query(GetCtx(), MUserOrgAccess.Table_Name, "AD_User_ID=?", null)
            .SetOnlyActiveRecords(true)
            .SetParameters(GetAD_User_ID())
            .List<MUserOrgAccess>();

        foreach (var userOrgAccess in userOrgAccesses)
        {
            LoadOrgAccessAdd(list, new OrgAccess(userOrgAccess.AD_Client_ID, userOrgAccess.AD_Org_ID,
                userOrgAccess.IsReadOnly == "Y"));
        }
    }

    private void LoadOrgAccessRole(List<OrgAccess> list)
    {
        var roleOrgAccesses = new Query(GetCtx(), MRoleOrgAccess.Table_Name, "AD_Role_ID=? ", null)
            .SetOnlyActiveRecords(true)
            .SetParameters(Get_ValueAsInt(GetColumnIndex("AD_Role_ID")))
            .List<MRoleOrgAccess>();

        foreach (var roleOrgAccess in roleOrgAccesses)
        {
            LoadOrgAccessAdd(list, new OrgAccess(roleOrgAccess.AD_Client_ID, roleOrgAccess.AD_Org_ID,
                roleOrgAccess.IsReadOnly == "Y"));
        }
    }

    private void LoadOrgAccessAdd(List<OrgAccess> list, OrgAccess oa)
    {
        if (list.Contains(oa))
        {
            return;
        }

        list.Add(oa);
        // Do we look for trees?
        var treeOrgId = Get_ValueAsInt(GetColumnIndex("AD_Tree_Org_ID"));
        if (treeOrgId == 0)
        {
            return;
        }

        var org = MOrg.Get(GetCtx(), oa.AD_Org_ID);
        if (org.IsSummary != "Y")
        {
            return;
        }

        // Summary org - get dependents.
        var tree = MTree.Get(GetCtx(), treeOrgId, Get_TrxName());
        var sql = "SELECT AD_Client_ID, AD_Org_ID FROM AD_Org "
                  + "WHERE IsActive='Y' AND AD_Org_ID IN (SELECT Node_ID FROM "
                  + tree.GetNodeTableName()
                  + " WHERE AD_Tree_ID=? AND Parent_ID=? AND IsActive='Y')";
        try
        {
            using var statement = DB.PrepareStatement(sql,
                [tree.Get_ValueAsInt(tree.GetColumnIndex("AD_Tree_ID")),
                    org.Get_ValueAsInt(org.GetColumnIndex("AD_Org_ID"))], Get_TrxName());
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                var adClientId = reader.GetInt32(0);
                var adOrgId = reader.GetInt32(1);
                LoadOrgAccessAdd(list, new OrgAccess(adClientId, adOrgId, oa.readOnly));
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, sql, e);
        }
    }

    private void LoadTableAccess(bool reload)
    {
        if (m_tableAccess is not null && !reload)
        {
            return;
        }

        m_tableAccess = [.. new Query(GetCtx(), MTableAccess.Table_Name, "AD_Role_ID=?", null)
            .SetOnlyActiveRecords(true)
            .SetParameters(Get_ValueAsInt(GetColumnIndex("AD_Role_ID")))
            .List<MTableAccess>()];

        Log.Fine("#" + m_tableAccess.Length);
    }

    private void LoadTableInfo(bool reload)
    {
        if (m_tableAccessLevel is not null && m_tableName is not null && !reload)
        {
            return;
        }

        m_tableAccessLevel = new Dictionary<int, string?>(300);
        m_tableName = new Dictionary<string, int>(300);
        m_viewName = new HashSet<string>(300);
        m_tableIdName = new Dictionary<string, string>(300);
        const string Sql = "SELECT AD_Table_ID, AccessLevel, TableName, IsView, "
                           + "(SELECT ColumnName FROM AD_COLUMN WHERE AD_COLUMN.AD_TABLE_ID = AD_TABLE.AD_TABLE_ID AND AD_COLUMN.COLUMNNAME = AD_TABLE.TABLENAME || '_ID') "
                           + "FROM AD_Table WHERE IsActive='Y'";
        try
        {
            using var statement = DB.PrepareStatement(Sql, null, Get_TrxName());
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                var tableId = reader.GetInt32(0);
                m_tableAccessLevel[tableId] = reader.IsDBNull(1) ? null : reader.GetString(1);
                var tableName = reader.IsDBNull(2) ? "" : reader.GetString(2);
                m_tableName[tableName] = tableId;
                var isView = reader.IsDBNull(3) ? null : reader.GetString(3);
                if ("Y".Equals(isView))
                {
                    m_viewName.Add(tableName.ToUpperInvariant());
                }

                var idColumn = reader.IsDBNull(4) ? null : reader.GetString(4);
                if (!string.IsNullOrWhiteSpace(idColumn))
                {
                    m_tableIdName[tableName.ToUpperInvariant()] = idColumn;
                }
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, Sql, e);
        }

        Log.Fine("#" + m_tableAccessLevel.Count);
    }

    private bool IsView(string tableName)
    {
        if (m_viewName is null)
        {
            LoadAccess(true);
        }

        return m_viewName!.Contains(tableName.ToUpperInvariant());
    }

    private string? GetIdColumnName(string tableName)
        => m_tableIdName?.GetValueOrDefault(tableName.ToUpperInvariant());

    private void LoadColumnAccess(bool reload)
    {
        if (m_columnAccess is not null && !reload)
        {
            return;
        }

        m_columnAccess = [.. new Query(GetCtx(), MColumnAccess.Table_Name, "AD_Role_ID=?", null)
            .SetOnlyActiveRecords(true)
            .SetParameters(Get_ValueAsInt(GetColumnIndex("AD_Role_ID")))
            .List<MColumnAccess>()];

        Log.Fine("#" + m_columnAccess.Length);
    }

    private void LoadRecordAccess(bool reload)
    {
        if (!(reload || m_recordAccess is null || m_recordDependentAccess is null))
        {
            return;
        }

        var list = new List<MRecordAccess>();
        var dependent = new List<MRecordAccess>();
        var whereClause = "AD_Role_ID=?";
        if (MColumn.GetColumn_ID("AD_Record_Access", "AD_User_ID") != 0)
        {
            whereClause = "(AD_Role_ID=? OR AD_User_ID = " + m_AD_User_ID + ")";
        }

        // Add standard access.
        foreach (var access in new Query(GetCtx(), I_AD_Record_Access.Table_Name, whereClause, Get_TrxName())
                     .SetParameters(Get_ValueAsInt(GetColumnIndex("AD_Role_ID")))
                     .SetOnlyActiveRecords(true)
                     .SetOrderBy(I_AD_Record_Access.COLUMNNAME_AD_Table_ID)
                     .List<MRecordAccess>())
        {
            list.Add(access);
            if (access.IsDependentEntities == "Y")
            {
                dependent.Add(access);
            }
        }

        m_recordAccess = [.. list];
        m_recordDependentAccess = [.. dependent];
        recordAccessTableDefinition = new DependentRecordAccess(GetCtx());
        Log.Fine("#" + m_recordAccess.Length + " - Dependent #" + m_recordDependentAccess.Length);
    }

    /// <summary>The client access where-clause.</summary>
    public string GetClientWhere(bool rw)
    {
        // All orgs - use client of role.
        if (IsAccessAllOrgs == "Y")
        {
            if (rw || AD_Client_ID == 0)
            {
                return "AD_Client_ID=" + AD_Client_ID;
            }

            return "AD_Client_ID IN (0," + AD_Client_ID + ")";
        }

        // Get client from org list.
        LoadOrgAccess(false);
        var set = new HashSet<string>();
        if (!rw)
        {
            set.Add("0");
        }

        // Positive list.
        foreach (var access in m_orgAccess!)
        {
            set.Add(access.AD_Client_ID.ToString());
        }

        var sb = new System.Text.StringBuilder();
        var oneOnly = true;
        foreach (var s in set)
        {
            if (sb.Length > 0)
            {
                sb.Append(',');
                oneOnly = false;
            }

            sb.Append(s);
        }

        if (oneOnly)
        {
            if (sb.Length > 0)
            {
                return "AD_Client_ID=" + sb;
            }

            Log.Log(LogLevel.Severe, "No Access Org records");
            return "AD_Client_ID=-1"; // no access record
        }

        return "AD_Client_ID IN(" + sb + ")";
    }

    /// <summary>Whether the role has client access.</summary>
    public bool IsClientAccess(int adClientId, bool rw)
    {
        if (adClientId == 0 && !rw) // can always read System
        {
            return true;
        }

        // Check access all orgs.
        if (IsAccessAllOrgs == "Y")
        {
            // User has access to the client when the role is defined on that client.
            return AD_Client_ID == adClientId;
        }

        LoadOrgAccess(false);
        // Positive list.
        foreach (var access in m_orgAccess!)
        {
            if (access.AD_Client_ID == adClientId)
            {
                if (!rw)
                {
                    return true;
                }

                if (!access.readOnly)
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>The organization access where-clause.</summary>
    public string? GetOrgWhere(bool rw)
    {
        if (IsAccessAllOrgs == "Y")
        {
            return null;
        }

        LoadOrgAccess(false);
        var set = new HashSet<string>();
        if (!rw)
        {
            set.Add("0");
        }

        // Positive list.
        foreach (var access in m_orgAccess!)
        {
            if (!rw)
            {
                set.Add(access.AD_Org_ID.ToString());
            }
            else if (!access.readOnly)
            {
                set.Add(access.AD_Org_ID.ToString());
            }
        }

        var sb = new System.Text.StringBuilder();
        var oneOnly = true;
        foreach (var s in set)
        {
            if (sb.Length > 0)
            {
                sb.Append(',');
                oneOnly = false;
            }

            sb.Append(s);
        }

        if (oneOnly)
        {
            if (sb.Length > 0)
            {
                return "AD_Org_ID=" + sb;
            }

            Log.Log(LogLevel.Severe, "No Access Org records");
            return "AD_Org_ID=-1"; // no access record
        }

        return "AD_Org_ID IN(" + sb + ")";
    }

    /// <summary>Whether the role has organization access.</summary>
    public bool IsOrgAccess(int adOrgId, bool rw)
    {
        if (IsAccessAllOrgs == "Y")
        {
            return true;
        }

        if (adOrgId == 0 && !rw) // can always read common org
        {
            return true;
        }

        LoadOrgAccess(false);
        // Positive list.
        foreach (var access in m_orgAccess!)
        {
            if (access.AD_Org_ID == adOrgId)
            {
                if (!rw)
                {
                    return true;
                }

                if (!access.readOnly)
                {
                    return true;
                }

                return false;
            }
        }

        return false;
    }
}

#nullable disable warnings


/// <summary>
/// Role with row/column/table/organization access control — part B (access maps, access SQL, merging).
/// Port of <c>org.compiere.model.MRole</c>.
/// </summary>
public partial class MRole
{
    /// <summary>The default role of the current context.</summary>
    public static MRole GetDefault() => GetDefault(Env.GetCtx(), false);

    /// <summary>The default role, optionally reloaded.</summary>
    public static MRole GetDefault(IDictionary<string, object?> ctx, bool reload)
    {
        var adRoleId = Env.GetContextAsInt(ctx, "#AD_Role_ID");
        var adUserId = Env.GetContextAsInt(ctx, "#AD_User_ID");
        var defaultRole = GetDefaultRole();
        if (reload || defaultRole is null)
        {
            defaultRole = Get(ctx, adRoleId, adUserId, reload);
            SetDefaultRole(defaultRole);
        }
        else if (defaultRole.Get_ValueAsInt(defaultRole.GetColumnIndex("AD_Role_ID")) != adRoleId
                 || defaultRole.GetAD_User_ID() != adUserId)
        {
            defaultRole = Get(ctx, adRoleId, adUserId, reload);
            SetDefaultRole(defaultRole);
        }

        return defaultRole;
    }

    /// <summary>The window access of the role, or <see langword="null"/> when not granted.</summary>
    public bool? GetWindowAccess(int adWindowId)
    {
        if (m_windowAccess is null)
        {
            m_windowAccess = new Dictionary<int, bool>(100);

            var client = MClient.Get(GetCtx(), AD_Client_ID);
            var aspFilter = "";
            if (client.IsUseASP == "Y")
            {
                aspFilter = BuildAspFilter("AD_Window_ID", "ASP_Window", "w", "AD_Window_ID",
                    client.AD_Client_ID, "AD_Tab_ID", "AD_Field_ID");
            }

            var sql = "SELECT AD_Window_ID, IsReadWrite FROM AD_Window_Access WHERE AD_Role_ID=? AND IsActive='Y'"
                      + aspFilter;
            try
            {
                using var statement = DB.PrepareStatement(sql,
                    [Get_ValueAsInt(GetColumnIndex("AD_Role_ID"))], Get_TrxName());
                using var reader = statement.ExecuteReader();
                while (reader.Read())
                {
                    m_windowAccess[reader.GetInt32(0)] = "Y".Equals(reader.IsDBNull(1) ? null : reader.GetString(1));
                }
            }
            catch (Exception e)
            {
                Log.Log(LogLevel.Severe, sql, e);
            }

            //
            Log.Fine("#" + m_windowAccess.Count);
            MergeIncludedAccess("m_windowAccess"); // metas-2009_0021_AP1_G94
        }

        var found = m_windowAccess.TryGetValue(adWindowId, out var cachedValue);
        bool? retValue = found ? cachedValue : null;

        // Check included roles - metas-2009_0021_AP1_G94
        if (!found)
        {
            foreach (var includedRole in GetIncludedRoles(false))
            {
                retValue = includedRole.GetWindowAccess(adWindowId);
                if (retValue is not null)
                {
                    break;
                }
            }
        }

        return retValue;
    }

    /// <summary>The process access of the role, or <see langword="null"/>.</summary>
    public bool? GetProcessAccess(int adProcessId) => CheckProcessAccess(adProcessId);

    /// <summary>The process access of the role (Java's <c>checkProcessAccess</c>).</summary>
    public bool? CheckProcessAccess(int adProcessId)
    {
        if (m_processAccess is null)
        {
            m_processAccess = new Dictionary<int, bool>(50);

            var client = MClient.Get(GetCtx(), AD_Client_ID);
            var aspFilter = "";
            if (client.IsUseASP == "Y")
            {
                aspFilter = BuildAspFilter("AD_Process_ID", "ASP_Process", "p", "AD_Process_ID",
                    client.AD_Client_ID, "AD_Process_Para_ID", null);
            }

            var sql = "SELECT AD_Process_ID, IsReadWrite FROM AD_Process_Access WHERE AD_Role_ID=? AND IsActive='Y'"
                      + aspFilter;
            try
            {
                using var statement = DB.PrepareStatement(sql,
                    [Get_ValueAsInt(GetColumnIndex("AD_Role_ID"))], Get_TrxName());
                using var reader = statement.ExecuteReader();
                while (reader.Read())
                {
                    m_processAccess[reader.GetInt32(0)] = "Y".Equals(reader.IsDBNull(1) ? null : reader.GetString(1));
                }
            }
            catch (Exception e)
            {
                Log.Log(LogLevel.Severe, sql, e);
            }

            MergeIncludedAccess("m_processAccess"); // metas-2009_0021_AP1_G94
        }

        return m_processAccess.ContainsKey(adProcessId) ? m_processAccess[adProcessId] : null;
    }

    /// <summary>The task access of the role, or <see langword="null"/>.</summary>
    public bool? GetTaskAccess(int adTaskId)
    {
        if (m_taskAccess is null)
        {
            m_taskAccess = new Dictionary<int, bool>(10);
            var client = MClient.Get(GetCtx(), AD_Client_ID);
            var aspFilter = "";
            if (client.IsUseASP == "Y")
            {
                aspFilter = BuildAspFilter("AD_Task_ID", "ASP_Task", "t", "AD_Task_ID",
                    client.AD_Client_ID, "AD_Task_ID", null);
            }

            var sql = "SELECT AD_Task_ID, IsReadWrite FROM AD_Task_Access WHERE AD_Role_ID=? AND IsActive='Y'"
                      + aspFilter;
            try
            {
                using var statement = DB.PrepareStatement(sql,
                    [Get_ValueAsInt(GetColumnIndex("AD_Role_ID"))], Get_TrxName());
                using var reader = statement.ExecuteReader();
                while (reader.Read())
                {
                    m_taskAccess[reader.GetInt32(0)] = "Y".Equals(reader.IsDBNull(1) ? null : reader.GetString(1));
                }
            }
            catch (Exception e)
            {
                Log.Log(LogLevel.Severe, sql, e);
            }

            MergeIncludedAccess("m_taskAccess"); // metas-2009_0021_AP1_G94
        }

        return m_taskAccess.ContainsKey(adTaskId) ? m_taskAccess[adTaskId] : null;
    }

    /// <summary>The form access of the role, or <see langword="null"/>.</summary>
    public bool? GetFormAccess(int adFormId)
    {
        if (m_formAccess is null)
        {
            m_formAccess = new Dictionary<int, bool>(20);
            var client = MClient.Get(GetCtx(), AD_Client_ID);
            var aspFilter = "";
            if (client.IsUseASP == "Y")
            {
                aspFilter = BuildAspFilter("AD_Form_ID", "ASP_Form", "f", "AD_Form_ID",
                    client.AD_Client_ID, "AD_Form_ID", null);
            }

            var sql = "SELECT AD_Form_ID, IsReadWrite FROM AD_Form_Access WHERE AD_Role_ID=? AND IsActive='Y'"
                      + aspFilter;
            try
            {
                using var statement = DB.PrepareStatement(sql,
                    [Get_ValueAsInt(GetColumnIndex("AD_Role_ID"))], Get_TrxName());
                using var reader = statement.ExecuteReader();
                while (reader.Read())
                {
                    m_formAccess[reader.GetInt32(0)] = "Y".Equals(reader.IsDBNull(1) ? null : reader.GetString(1));
                }
            }
            catch (Exception e)
            {
                Log.Log(LogLevel.Severe, sql, e);
            }

            MergeIncludedAccess("m_formAccess"); // metas-2009_0021_AP1_G94
        }

        var retValue = m_formAccess.ContainsKey(adFormId) ? m_formAccess[adFormId] : (bool?)null;
        // Check included roles - metas-2009_0021_AP1_G94
        if (retValue is null)
        {
            foreach (var includedRole in GetIncludedRoles(false))
            {
                retValue = includedRole.GetFormAccess(adFormId);
                if (retValue is not null)
                {
                    break;
                }
            }
        }

        return retValue;
    }

    /// <summary>The smart-browse access of the role, or <see langword="null"/>.</summary>
    public bool? GetBrowseAccess(int adBrowseId)
    {
        if (m_browseAccess is null)
        {
            m_browseAccess = new Dictionary<int, bool>(20);

            var client = MClient.Get(GetCtx(), AD_Client_ID);
            var aspFilter = "";
            if (client.IsUseASP == "Y")
            {
                aspFilter = BuildAspFilter("AD_Browse_ID", "ASP_Browse", "b", "AD_Browse_ID",
                    client.AD_Client_ID, "AD_Browse_ID", null);
            }

            var sql = "SELECT AD_Browse_ID, IsReadWrite FROM AD_Browse_Access WHERE AD_Role_ID=? AND IsActive='Y'"
                      + aspFilter;
            try
            {
                using var statement = DB.PrepareStatement(sql,
                    [Get_ValueAsInt(GetColumnIndex("AD_Role_ID"))], Get_TrxName());
                using var reader = statement.ExecuteReader();
                while (reader.Read())
                {
                    m_browseAccess[reader.GetInt32(0)] = "Y".Equals(reader.IsDBNull(1) ? null : reader.GetString(1));
                }
            }
            catch (Exception e)
            {
                Log.Log(LogLevel.Severe, sql, e);
            }
        }

        var retValue = m_browseAccess.ContainsKey(adBrowseId) ? m_browseAccess[adBrowseId] : (bool?)null;
        if (retValue is null)
        {
            foreach (var includedRole in GetIncludedRoles(false))
            {
                retValue = includedRole.GetBrowseAccess(adBrowseId);
                if (retValue is not null)
                {
                    break;
                }
            }
        }

        return retValue;
    }

    /// <summary>The workflow access of the role, or <see langword="null"/>.</summary>
    public bool? GetWorkflowAccess(int adWorkflowId)
    {
        if (m_workflowAccess is null)
        {
            m_workflowAccess = new Dictionary<int, bool>(20);
            var client = MClient.Get(GetCtx(), AD_Client_ID);
            var aspFilter = "";
            if (client.IsUseASP == "Y")
            {
                aspFilter = BuildAspFilter("AD_Workflow_ID", "ASP_Workflow", "w", "AD_Workflow_ID",
                    client.AD_Client_ID, "AD_Workflow_ID", null);
            }

            var sql = "SELECT AD_Workflow_ID, IsReadWrite FROM AD_Workflow_Access WHERE AD_Role_ID=? AND IsActive='Y'"
                      + aspFilter;
            try
            {
                using var statement = DB.PrepareStatement(sql,
                    [Get_ValueAsInt(GetColumnIndex("AD_Role_ID"))], Get_TrxName());
                using var reader = statement.ExecuteReader();
                while (reader.Read())
                {
                    m_workflowAccess[reader.GetInt32(0)] = "Y".Equals(reader.IsDBNull(1) ? null : reader.GetString(1));
                }
            }
            catch (Exception e)
            {
                Log.Log(LogLevel.Severe, sql, e);
            }

            MergeIncludedAccess("m_workflowAccess"); // metas-2009_0021_AP1_G94
        }

        return m_workflowAccess.ContainsKey(adWorkflowId) ? m_workflowAccess[adWorkflowId] : null;
    }

    /// <summary>The dashboard access of the role.</summary>
    public bool GetDashboardAccess(int paDashboardContentId)
    {
        if (m_dashboardAccess is null)
        {
            m_dashboardAccess = new Dictionary<int, bool>(50);
            var dashboardAccessList = new Query(GetCtx(), X_AD_Dashboard_Access.Table_Name, "AD_Role_ID=? ", null)
                .SetOnlyActiveRecords(true)
                .SetParameters(Get_ValueAsInt(GetColumnIndex("AD_Role_ID")))
                .List<X_AD_Dashboard_Access>();

            foreach (var dashboardAccess in dashboardAccessList)
            {
                m_dashboardAccess[dashboardAccess.PA_DashboardContent_ID] = dashboardAccess.IsActive == "Y";
            }

            MergeIncludedAccess("m_dashboardAccess"); // metas-2009_0021_AP1_G94
        }

        return m_dashboardAccess.ContainsKey(paDashboardContentId) && m_dashboardAccess[paDashboardContentId];
    }

    /// <summary>
    /// Builds the ASP filter used by the access loaders (Java repeats this block per access type).
    /// </summary>
    private static string BuildAspFilter(string idColumn, string aspTable, string alias, string aspIdColumn,
        int adClientId, string childColumn, string? grandChildColumn)
    {
        var grandChildIsNull = grandChildColumn is null ? "" : " AND ce." + grandChildColumn + " IS NULL ";
        return "   AND ((   " + idColumn + " IN ( "
               + "              SELECT w." + aspIdColumn + " "
               + "                FROM " + aspTable + " w, ASP_Level l, ASP_ClientLevel cl "
               + "               WHERE w.ASP_Level_ID = l.ASP_Level_ID "
               + "                 AND cl.AD_Client_ID = " + adClientId
               + "                 AND cl.ASP_Level_ID = l.ASP_Level_ID "
               + "                 AND w.IsActive = 'Y' "
               + "                 AND l.IsActive = 'Y' "
               + "                 AND cl.IsActive = 'Y' "
               + "                 AND w.ASP_Status = 'S') "
               + "        OR " + idColumn + " IN ( "
               + "              SELECT " + idColumn + " "
               + "                FROM ASP_ClientException ce "
               + "               WHERE ce.AD_Client_ID = " + adClientId
               + "                 AND ce.IsActive = 'Y' "
               + "                 AND ce." + idColumn + " IS NOT NULL "
               + grandChildIsNull
               + "                 AND ce.ASP_Status = 'S') "
               + "       ) "
               + "   AND " + idColumn + " NOT IN ( "
               + "          SELECT " + idColumn + " "
               + "            FROM ASP_ClientException ce "
               + "           WHERE ce.AD_Client_ID = " + adClientId
               + "             AND ce.IsActive = 'Y' "
               + "             AND ce." + idColumn + " IS NOT NULL "
               + grandChildIsNull
               + "             AND ce.ASP_Status = 'H')"
               + " OR EXISTS(SELECT 1 FROM ASP_Level l "
               + "					INNER JOIN ASP_ClientLevel cl ON(cl.ASP_Level_ID = l.ASP_Level_ID) "
               + "				WHERE cl.AD_Client_ID = " + adClientId
               + "				AND l.IsActive = 'Y' "
               + "				AND cl.IsActive = 'Y' "
               + "				AND l.Type = 'C') "
               + ")";
    }

    /// <summary>Adds the role's client/org/table/record access to a SQL statement.</summary>
    public string AddAccessSQL(string sql, string tableNameIn, bool fullyQualified, bool rw)
    {
        var retSql = new System.Text.StringBuilder();

        // Cut off the last ORDER BY clause.
        var orderBy = "";
        var posOrder = sql.LastIndexOf(" ORDER BY ", StringComparison.Ordinal);
        if (posOrder != -1)
        {
            orderBy = sql[posOrder..];
            retSql.Append(sql[..posOrder]);
        }
        else
        {
            retSql.Append(sql);
        }

        // Parse SQL.
        var asp = new AccessSqlParser(retSql.ToString());
        var ti = asp.GetTableInfo(asp.GetMainSqlIndex());

        // Do we have to add WHERE or AND?
        if (!asp.GetMainSql().Contains(" WHERE ", StringComparison.Ordinal))
        {
            retSql.Append(" WHERE ");
        }
        else
        {
            retSql.Append(" AND ");
        }

        // Use first table.
        var tableName = "";
        if (ti.Length > 0)
        {
            tableName = ti[0].GetSynonym();
            if (tableName.Length == 0)
            {
                tableName = ti[0].GetTableName();
            }
        }

        if (tableNameIn is not null && !tableName.Equals(tableNameIn, StringComparison.Ordinal))
        {
            var msg = "TableName not correctly parsed - TableNameIn=" + tableNameIn + " - " + asp;
            if (ti.Length > 0)
            {
                msg += " - #1 " + ti[0];
            }

            msg += "\n = " + sql;
            Log.Log(LogLevel.Severe, msg);
            tableName = tableNameIn;
        }

        if (tableName != X_AD_PInstance_Log.Table_Name) // globalqss, bug 1662433
        {
            // Client access.
            if (fullyQualified)
            {
                retSql.Append(tableName).Append('.');
            }

            retSql.Append(GetClientWhere(rw));

            // Org access.
            if (IsAccessAllOrgs != "Y")
            {
                retSql.Append(" AND ");
                if (fullyQualified)
                {
                    retSql.Append(tableName).Append('.');
                }

                retSql.Append(GetOrgWhere(rw));
            }
        }
        else
        {
            retSql.Append("1=1");
        }

        // ** Data access **
        foreach (var info in ti)
        {
            var currentTableName = info.GetTableName();

            // [ 1644310 ] Rev. 1292 hangs on start
            if (currentTableName.ToUpperInvariant().EndsWith("_TRL", StringComparison.Ordinal))
            {
                continue;
            }

            if (IsView(currentTableName))
            {
                continue;
            }

            var adTableId = GetAD_Table_ID(currentTableName);
            // Data table access.
            if (adTableId != 0 && !IsTableAccess(adTableId, !rw))
            {
                retSql.Append(" AND 1=3"); // prevent access at all
                Log.Fine("No access to AD_Table_ID=" + adTableId + " - " + currentTableName + " - " + retSql);
                break; // no need to check further
            }

            // Data record access.
            var keyColumnName = "";
            if (fullyQualified)
            {
                keyColumnName = info.GetSynonym(); // table synonym
                if (keyColumnName.Length == 0)
                {
                    keyColumnName = currentTableName;
                }

                keyColumnName += ".";
            }

            if (GetIdColumnName(currentTableName) is null)
            {
                continue;
            }

            keyColumnName += GetIdColumnName(currentTableName);
            var recordWhere = GetRecordWhere(adTableId, keyColumnName, rw);
            if (recordWhere.Length > 0)
            {
                retSql.Append(" AND ").Append(recordWhere);
                Log.Finest("Record access - " + recordWhere);
            }
        }

        // Dependent records (only for the main SQL).
        var mainSql = asp.GetMainSql();
        LoadRecordAccess(false);
        var adTable = 0;
        string? whereColumnName = null;
        var includes = new List<int>();
        var excludes = new List<int>();
        var foreignAccess = new Dictionary<string, List<int>>();
        foreach (var dependent in m_recordDependentAccess!)
        {
            var columnName = dependent.GetKeyColumnName(asp.GetTableInfo(asp.GetMainSqlIndex()));
            if (columnName is null)
            {
                continue; // no key column
            }

            if (mainSql.ToUpperInvariant().StartsWith("SELECT COUNT(*) FROM ", StringComparison.Ordinal))
            {
                // globalqss - Carlos Ruiz - [ 1965744 ] Dependent entities access problem.
                var table = MTable.Get(GetCtx(), tableName);
                if (table is null)
                {
                    continue;
                }

                var column = table.GetColumn(columnName);
                if (column is null || column.IsVirtualColumn() || column.Get_ValueAsString("IsActive") != "Y")
                {
                    continue;
                }
            }
            else
            {
                if (!recordAccessTableDefinition!.IsMatchedForTable(
                        MTable.GetTableName(GetCtx(), dependent.AD_Table_ID), tableName))
                {
                    // Find whole word for SQL instead of approximation.
                    var posColumn = GetIndexOfColumn(mainSql, columnName);
                    if (posColumn == -1)
                    {
                        continue;
                    }

                    // We found the column name - make sure it is a column name.
                    var charCheck = mainSql[posColumn - 1]; // before
                    if (charCheck is not (',' or '.' or ' ' or '('))
                    {
                        continue;
                    }

                    charCheck = mainSql[posColumn + columnName.Length]; // after
                    if (charCheck is not (',' or ' ' or ')'))
                    {
                        continue;
                    }
                }
                else
                {
                    var key = dependent.AD_Table_ID + (dependent.IsExclude == "Y" ? EXCLUDE : INCLUDE);
                    if (!foreignAccess.TryGetValue(key, out var currentRecords))
                    {
                        currentRecords = [];
                    }

                    currentRecords.Add(dependent.Get_ValueAsInt(dependent.GetColumnIndex("Record_ID")));
                    foreignAccess[key] = currentRecords;
                }
            }

            // All based on the reference of the column.
            if (foreignAccess.Count == 0)
            {
                if (adTable != 0 && adTable != dependent.AD_Table_ID)
                {
                    retSql.Append(GetDependentAccess(whereColumnName, includes, excludes));
                    // Yamel Senih - initialize values when the table is changed.
                    includes = [];
                    excludes = [];
                }

                adTable = dependent.AD_Table_ID;
                // *** we found the column in the main query.
                if (dependent.IsExclude == "Y")
                {
                    excludes.Add(dependent.Get_ValueAsInt(dependent.GetColumnIndex("Record_ID")));
                    Log.Fine("Exclude " + columnName + " - " + dependent);
                }
                else if (!rw || dependent.IsReadOnly != "Y")
                {
                    includes.Add(dependent.Get_ValueAsInt(dependent.GetColumnIndex("Record_ID")));
                    Log.Fine("Include " + columnName + " - " + dependent);
                }

                whereColumnName = GetDependentRecordWhereColumn(mainSql, columnName);
            }
        }

        retSql.Append(GetDependentAccess(whereColumnName, includes, excludes));
        retSql.Append(GetDependentAccessOfForeignTables(tableName, foreignAccess));
        //
        retSql.Append(orderBy);
        Log.Finest(retSql.ToString());
        return retSql.ToString();
    }

    private string GetDependentAccessOfForeignTables(string mainTableName,
        Dictionary<string, List<int>> foreignAccess)
    {
        if (foreignAccess.Count == 0)
        {
            return "";
        }

        var where = new System.Text.StringBuilder();
        foreach (var (tableKey, value) in foreignAccess)
        {
            var tableId = int.Parse(tableKey.Replace(EXCLUDE, "").Replace(INCLUDE, ""));
            var foreignColumnAccess = recordAccessTableDefinition!
                .GetColumnIds(MTable.GetTableName(GetCtx(), tableId), mainTableName);
            if (foreignColumnAccess is { Count: > 0 })
            {
                var include = tableKey.Contains(INCLUDE, StringComparison.Ordinal) ? value : [];
                var exclude = tableKey.Contains(EXCLUDE, StringComparison.Ordinal) ? value : [];
                foreach (var columnId in foreignColumnAccess)
                {
                    where.Append(GetDependentAccessBasedOnForeignTables(mainTableName, columnId, tableId, include,
                        exclude));
                }
            }
        }

        return where.ToString();
    }

    private string GetDependentAccessBasedOnForeignTables(string tableName, int columnId, int referencedTableId,
        List<int> includes, List<int> excludes)
    {
        if (includes.Count == 0 && excludes.Count == 0)
        {
            return "";
        }

        if (includes.Count != 0 && excludes.Count != 0)
        {
            Log.Warning("Mixing Include and Excluse rules - Will not return values");
        }

        var column = MColumn.Get(GetCtx(), columnId);
        MTable? table;
        if (DisplayType.IsLookup(column.GetAD_Reference_ID()) && column.GetAD_Reference_Value_ID() > 0)
        {
            var referenceToTable = MRefTable.GetById(GetCtx(), column.GetAD_Reference_Value_ID());
            table = MTable.Get(GetCtx(), referenceToTable.AD_Table_ID);
        }
        else
        {
            table = MTable.Get(GetCtx(), column.GetColumnName().Replace("_ID", ""));
        }

        // Reference.
        var referencedTable = MTable.Get(GetCtx(), referencedTableId);
        var referencedColumn = referencedTable?.GetColumn(referencedTable.GetTableName() + "_ID");
        if (referencedColumn is null || table is null)
        {
            return "";
        }

        // Get names.
        var referencedColumnName = tableName + "." + column.GetColumnName();
        var sourceColumnName = table.GetTableName() + "." + referencedColumn.GetColumnName();
        var sourceTableName = table.GetTableName();
        var isExclude = excludes.Count > 0;
        // Get the match clause for it.
        var matchClause = GetMatchClause(referencedColumnName, sourceTableName, sourceColumnName,
            isExclude ? excludes : includes);
        //
        var where = new System.Text.StringBuilder(" AND (").Append(referencedColumnName).Append(" IS NULL OR ");
        if (isExclude)
        {
            where.Append(" NOT ");
        }

        where.Append(matchClause);
        where.Append(')');
        Log.Finest(where.ToString());
        return where.ToString();
    }

    private static string GetMatchClause(string referencedColumnName, string sourceTableName, string sourceColumnName,
        List<int> ids)
    {
        var uniqAlias = Guid.NewGuid().ToString("N").Where(char.IsLetter).Aggregate("", (a, b) => a + b);
        uniqAlias = uniqAlias.Length >= 4 ? uniqAlias[..4].ToLowerInvariant() : "x";
        var sourceIdColumn = uniqAlias + "." + sourceTableName + "_ID";
        sourceColumnName = sourceColumnName.Replace(sourceTableName + ".", uniqAlias + ".");
        var whereClause = new System.Text.StringBuilder("EXISTS(SELECT 1 FROM " + sourceTableName + " AS " + uniqAlias
                                                       + " WHERE " + sourceIdColumn + " = " + referencedColumnName
                                                       + " AND ");
        if (ids.Count == 1)
        {
            whereClause.Append(sourceColumnName).Append('=').Append(ids[0]);
        }
        else if (ids.Count > 1)
        {
            whereClause.Append(sourceColumnName).Append(" IN (");
            var inClause = new System.Text.StringBuilder();
            foreach (var id in ids)
            {
                if (inClause.Length > 0)
                {
                    inClause.Append(", ");
                }

                inClause.Append(id);
            }

            whereClause.Append(inClause).Append(')');
        }

        //
        whereClause.Append(')');
        return whereClause.ToString();
    }

    private static int GetIndexOfColumn(string sql, string columnName)
    {
        var match = System.Text.RegularExpressions.Regex.Match(sql, "\\b" + columnName + "\\b");
        return match.Success ? match.Index : -1;
    }

    private static string GetDependentAccess(string? whereColumnName, List<int> includes, List<int> excludes)
    {
        if (includes.Count == 0 && excludes.Count == 0)
        {
            return "";
        }

        if (includes.Count != 0 && excludes.Count != 0)
        {
            Log.Warning("Mixing Include and Excluse rules - Will not return values");
        }

        var where = new System.Text.StringBuilder(" AND ");
        if (includes.Count == 1)
        {
            where.Append('(').Append(whereColumnName).Append(" IS NULL OR ");
            where.Append(whereColumnName).Append('=').Append(includes[0]).Append(')');
        }
        else if (includes.Count > 1)
        {
            where.Append('(').Append(whereColumnName).Append(" IS NULL OR "); // @Trifon
            where.Append(whereColumnName).Append(" IN (");
            for (var ii = 0; ii < includes.Count; ii++)
            {
                if (ii > 0)
                {
                    where.Append(',');
                }

                where.Append(includes[ii]);
            }

            where.Append(')').Append(')');
        }
        else if (excludes.Count == 1)
        {
            where.Append('(').Append(whereColumnName).Append(" IS NULL OR ");
            where.Append(whereColumnName).Append("<>").Append(excludes[0]).Append(')');
        }
        else if (excludes.Count > 1)
        {
            // @Trifon
            where.Append('(').Append(whereColumnName).Append(" IS NULL OR "); // @Trifon
            where.Append(whereColumnName).Append(" NOT IN (");
            for (var ii = 0; ii < excludes.Count; ii++)
            {
                if (ii > 0)
                {
                    where.Append(',');
                }

                where.Append(excludes[ii]);
            }

            where.Append(')').Append(')'); // @Trifon
        }

        Log.Finest(where.ToString());
        return where.ToString();
    }

    private static string GetDependentRecordWhereColumn(string mainSql, string columnName)
    {
        var retValue = columnName; // if nothing else found
        var index = GetIndexOfColumn(mainSql, columnName);
        if (index == -1)
        {
            return retValue;
        }

        // See whether there is a table synonym.
        var offset = index - 1;
        var c = mainSql[offset];
        if (c == '.')
        {
            var sb = new System.Text.StringBuilder();
            while (c != ' ' && c != ',' && c != '(') // delimiter
            {
                sb.Insert(0, c);
                c = mainSql[--offset];
            }

            sb.Append(columnName);
            return sb.ToString();
        }

        return retValue;
    }

    /// <summary>Whether the role can update a record.</summary>
    public bool CanUpdate(int adClientId, int adOrgId, int adTableId, int recordId, bool createError)
    {
        var userLevel = UserLevel; // format 'SCO'

        if (userLevel.Contains('S', StringComparison.Ordinal)) // System cannot change anything
        {
            return true;
        }

        var retValue = true;
        var whatMissing = "";

        // System == Client=0 & Org=0
        if (adClientId == 0 && adOrgId == 0 && userLevel[0] != 'S')
        {
            retValue = false;
            whatMissing += "S";
        }

        // Client == Client!=0 & Org=0
        else if (adClientId != 0 && adOrgId == 0 && userLevel[1] != 'C')
        {
            if (!(userLevel[2] == 'O' && IsOrgAccess(adOrgId, true))) // client+org with access to *
            {
                retValue = false;
                whatMissing += "C";
            }
        }

        // Organization == Client!=0 & Org!=0
        else if (adClientId != 0 && adOrgId != 0 && userLevel[2] != 'O')
        {
            retValue = false;
            whatMissing += "O";
        }

        // Client access - teo_sarca, BF [ 1982398 ]
        if (retValue)
        {
            retValue = IsClientAccess(adClientId, true); // r/w access
        }

        // Org access - teo_sarca, patch [ 1628050 ]
        if (retValue)
        {
            retValue = IsOrgAccess(adOrgId, true); // r/w access
            whatMissing = "W";
        }

        // Data access.
        if (retValue && adTableId != 0)
        {
            retValue = IsTableAccess(adTableId, false);
        }

        if (retValue && recordId != 0)
        {
            retValue = IsRecordAccess(adTableId, recordId, false);
        }

        if (!retValue && createError)
        {
            Log.SaveWarning("AccessTableNoUpdate",
                "AD_Client_ID=" + adClientId + ", AD_Org_ID=" + adOrgId + ", UserLevel=" + userLevel
                + " => missing=" + whatMissing);
            Log.Warning(ToString());
        }

        return retValue;
    }

    /// <summary>Whether the role can view records of a table level.</summary>
    public bool CanView(IDictionary<string, object?> ctx, string? tableLevel)
    {
        var userLevel = UserLevel; // format 'SCO'
        var retValue = true;

        // 7 - All
        if (ACCESSLEVEL_All == tableLevel)
        {
            retValue = true;
        }
        // 4 - System data requires S
        else if (ACCESSLEVEL_SystemOnly == tableLevel && userLevel[0] != 'S')
        {
            retValue = false;
        }
        // 2 - Client data requires C
        else if (ACCESSLEVEL_ClientOnly == tableLevel && userLevel[1] != 'C')
        {
            retValue = false;
        }
        // 1 - Organization data requires O
        else if (ACCESSLEVEL_Organization == tableLevel && userLevel[2] != 'O')
        {
            retValue = false;
        }
        // 3 - Client shared requires C or O
        else if (ACCESSLEVEL_ClientPlusOrganization == tableLevel && !(userLevel[1] == 'C' || userLevel[2] == 'O'))
        {
            retValue = false;
        }
        // 6 - System/client requires S or C
        else if (ACCESSLEVEL_SystemPlusClient == tableLevel && !(userLevel[0] == 'S' || userLevel[1] == 'C'))
        {
            retValue = false;
        }

        if (retValue)
        {
            return retValue;
        }

        // Notification.
        Log.SaveWarning("AccessTableNoView",
            "Required=" + tableLevel + "(" + GetTableLevelString(Env.GetAD_Language(ctx), tableLevel) + ") != UserLevel="
            + userLevel);
        Log.Info(ToString());
        return retValue;
    }

    private static string GetTableLevelString(string? adLanguage, string? tableLevel)
    {
        var level = tableLevel + "??";
        if (tableLevel == "1") level = "AccessOrg";
        else if (tableLevel == "2") level = "AccessClient";
        else if (tableLevel == "3") level = "AccessClientOrg";
        else if (tableLevel == "4") level = "AccessSystem";
        else if (tableLevel == "6") level = "AccessSystemClient";
        else if (tableLevel == "7") level = "AccessShared";
        return Msg.GetMsg(adLanguage, level);
    }

    private int GetAD_Table_ID(string tableName)
    {
        LoadTableInfo(false);
        return m_tableName is not null && m_tableName.TryGetValue(tableName, out var tableId) ? tableId : 0;
    }

    private string GetRecordWhere(int adTableId, string keyColumnName, bool rw)
    {
        LoadRecordAccess(false);
        var sbInclude = new System.Text.StringBuilder();
        var sbExclude = new System.Text.StringBuilder();
        // Role access.
        foreach (var access in m_recordAccess!)
        {
            if (access.AD_Table_ID != adTableId)
            {
                continue;
            }

            if (access.IsExclude == "Y")
            {
                if (sbExclude.Length == 0)
                {
                    sbExclude.Append(keyColumnName).Append(" NOT IN (");
                }
                else
                {
                    sbExclude.Append(',');
                }

                sbExclude.Append(access.Record_ID);
            }
            else if (!rw || access.IsReadOnly != "Y") // include
            {
                if (sbInclude.Length == 0)
                {
                    sbInclude.Append(keyColumnName).Append(" IN (");
                }
                else
                {
                    sbInclude.Append(',');
                }

                sbInclude.Append(access.Record_ID);
            }
        }

        var sb = new System.Text.StringBuilder();
        if (sbExclude.Length > 0)
        {
            sb.Append(sbExclude).Append(')');
        }

        if (sbInclude.Length > 0)
        {
            if (sb.Length > 0)
            {
                sb.Append(" AND ");
            }

            sb.Append(sbInclude).Append(')');
        }

        // Do not ignore privacy access.
        if (IsPersonalAccess != "Y")
        {
            var lockedIds = MPrivateAccess.GetLockedRecordWhere(adTableId, m_AD_User_ID);
            if (lockedIds is not null)
            {
                if (sb.Length > 0)
                {
                    sb.Append(" AND ");
                }

                // @Trifon
                sb.Append('(').Append(keyColumnName).Append(" IS NULL OR ");
                sb.Append(keyColumnName).Append(lockedIds);
                sb.Append(')');
            }
        }

        return sb.ToString();
    }

    /// <summary>Whether preferences are shown for the role.</summary>
    public bool IsShowPreference() => PREFERENCETYPE_None != PreferenceType;

    /// <summary>Whether the role allows the personal lock (Java <c>isPersonalLock()</c>).</summary>
    public bool isPersonalLock() => "Y".Equals(IsPersonalLock);

    /// <summary>Whether the role allows the product info (Java <c>isAllow_Info_Product()</c>). The ported generated
    /// role model has no IsAllow_Info_Product column, so the value is read by column name and defaults to allowed
    /// (not "N") when the column is absent.</summary>
    public bool isAllow_Info_Product() => Get_ValueAsString("IsAllow_Info_Product") != "N";

    /// <summary>An organization access entry.</summary>
    public class OrgAccess
    {
        /// <summary>The client id.</summary>
        public int AD_Client_ID;

        /// <summary>The organization id.</summary>
        public int AD_Org_ID;

        /// <summary>Whether the access is read-only.</summary>
        public bool readOnly = true;

        /// <summary>Creates an organization access entry.</summary>
        public OrgAccess(int adClientId, int adOrgId, bool readonlyAccess)
        {
            AD_Client_ID = adClientId;
            AD_Org_ID = adOrgId;
            readOnly = readonlyAccess;
        }

        /// <inheritdoc />
        public override bool Equals(object? obj)
        {
            if (obj is OrgAccess comp)
            {
                return comp.AD_Client_ID == AD_Client_ID && comp.AD_Org_ID == AD_Org_ID;
            }

            return false;
        }

        /// <inheritdoc />
        public override int GetHashCode() => (AD_Client_ID * 7) + AD_Org_ID;

        /// <inheritdoc />
        public override string ToString()
        {
            var clientName = "System";
            if (AD_Client_ID != 0)
            {
                clientName = MClient.Get(Env.GetCtx(), AD_Client_ID).Name ?? "";
            }

            var orgName = "*";
            if (AD_Org_ID != 0)
            {
                orgName = MOrg.Get(Env.GetCtx(), AD_Org_ID).Name ?? "";
            }

            var sb = new System.Text.StringBuilder();
            sb.Append(Msg.Translate(Env.GetCtx(), "AD_Client_ID")).Append('=')
                .Append(clientName).Append(" - ")
                .Append(Msg.Translate(Env.GetCtx(), "AD_Org_ID")).Append('=')
                .Append(orgName);
            if (readOnly)
            {
                sb.Append(" r/o");
            }

            return sb.ToString();
        }
    }

    /// <summary>Filters document-action options by the access records.</summary>
    public int CheckActionAccess(int clientId, int docTypeId, string?[] options, int maxIndex)
    {
        if (maxIndex <= 0)
        {
            return maxIndex;
        }

        var validOptions = new List<string>();
        var parameters = new List<object?> { clientId, docTypeId };
        //
        var sqlValues = new System.Text.StringBuilder();
        for (var i = 0; i < maxIndex; i++)
        {
            if (sqlValues.Length > 0)
            {
                sqlValues.Append(',');
            }

            sqlValues.Append('?');
            parameters.Add(options[i]);
        }

        var sql = "SELECT DISTINCT rl.Value FROM AD_Document_Action_Access a"
                  + " INNER JOIN AD_Ref_List rl ON (rl.AD_Reference_ID=135 and rl.AD_Ref_List_ID=a.AD_Ref_List_ID)"
                  + " WHERE a.IsActive='Y' AND a.AD_Client_ID=? AND a.C_DocType_ID=?"
                  + " AND rl.Value IN (" + sqlValues + ")"
                  + " AND " + GetIncludedRolesWhereClause("a.AD_Role_ID", parameters);
        try
        {
            using var statement = DB.PrepareStatement(sql, parameters, null);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                validOptions.Add(reader.GetString(0));
            }

            for (var i = 0; i < validOptions.Count && i < options.Length; i++)
            {
                options[i] = validOptions[i];
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, sql, e);
        }

        return validOptions.Count;
    }

    private void IncludeRole(MRole role, int seqNo)
    {
        if (Get_ValueAsInt(GetColumnIndex("AD_Role_ID"))
            == role.Get_ValueAsInt(role.GetColumnIndex("AD_Role_ID")))
        {
            return;
        }

        m_includedRoles ??= [];
        foreach (var r in m_includedRoles)
        {
            if (r.Get_ValueAsInt(r.GetColumnIndex("AD_Role_ID"))
                == role.Get_ValueAsInt(role.GetColumnIndex("AD_Role_ID")))
            {
                return;
            }
        }

        Console.WriteLine("Include " + role);
        m_includedRoles.Add(role);
        role.SetParentRole(this);
        role.m_includedSeqNo = seqNo;
    }

    /// <summary>The included roles (optionally recursive).</summary>
    public List<MRole> GetIncludedRoles(bool recursive)
    {
        if (!recursive)
        {
            return m_includedRoles ?? [];
        }

        var list = new List<MRole>();
        if (m_includedRoles is not null)
        {
            foreach (var role in m_includedRoles)
            {
                list.Add(role);
                list.AddRange(role.GetIncludedRoles(true));
            }
        }

        return list;
    }

    private void LoadIncludedRoles(bool reload)
    {
        LoadChildRoles(reload);
        LoadSubstitutedRoles(reload);
        //
        if (m_parent is null)
        {
            MergeAccesses(reload);
        }
    }

    private void MergeAccesses(bool reload)
    {
        var orgAccess = Array.Empty<OrgAccess>();
        var tableAccess = Array.Empty<MTableAccess>();
        var columnAccess = Array.Empty<MColumnAccess>();
        var recordAccess = Array.Empty<MRecordAccess>();
        var recordDependentAccess = Array.Empty<MRecordAccess>();
        //
        MRole? lastRole = null;
        foreach (var role in GetIncludedRoles(false))
        {
            var @override = false;
            // If roles have the same SeqNo, the second role overrides the permissions of the first.
            if (lastRole is not null && lastRole.m_includedSeqNo >= 0
                                     && role.m_includedSeqNo >= 0
                                     && lastRole.m_includedSeqNo == role.m_includedSeqNo)
            {
                @override = true;
            }

            role.LoadAccess(reload);
            role.MergeAccesses(reload);
            orgAccess = MergeAccess(orgAccess, role.m_orgAccess!, @override);
            tableAccess = MergeAccess(tableAccess, role.m_tableAccess!, @override);
            columnAccess = MergeAccess(columnAccess, role.m_columnAccess!, @override);
            recordAccess = MergeAccess(recordAccess, role.m_recordAccess!, @override);
            recordDependentAccess = MergeAccess(recordDependentAccess, role.m_recordDependentAccess!, @override);
            //
            lastRole = role;
        }

        // Merge permissions inside this role.
        m_orgAccess = MergeAccess(m_orgAccess, orgAccess, false);
        m_tableAccess = MergeAccess(m_tableAccess, tableAccess, false);
        m_columnAccess = MergeAccess(m_columnAccess, columnAccess, false);
        m_recordAccess = MergeAccess(m_recordAccess, recordAccess, false);
        m_recordDependentAccess = MergeAccess(m_recordDependentAccess, recordDependentAccess, false);
    }

    private void LoadChildRoles(bool reload)
    {
        m_includedRoles = null; // reset included roles
        var adUserId = GetAD_User_ID();
        if (adUserId < 0)
        {
            return;
        }

        var whereClause = X_AD_Role_Included.COLUMNNAME_AD_Role_ID + "=?";
        var list = new Query(GetCtx(), X_AD_Role_Included.Table_Name, whereClause, Get_TrxName())
            .SetParameters(Get_ValueAsInt(GetColumnIndex("AD_Role_ID")))
            .SetOnlyActiveRecords(true)
            .SetOrderBy(X_AD_Role_Included.COLUMNNAME_SeqNo + "," + X_AD_Role_Included.COLUMNNAME_Included_Role_ID)
            .List<X_AD_Role_Included>();
        foreach (var includedRole in list)
        {
            var role = Get(GetCtx(), includedRole.Included_Role_ID);
            IncludeRole(role, includedRole.SeqNo);
        }
    }

    private void LoadSubstitutedRoles(bool reload)
    {
        if (m_parent is not null)
        {
            // Load only when this is the logged role (no parent roles).
            return;
        }

        var adUserId = GetAD_User_ID();
        if (adUserId < 0)
        {
            return;
        }

        var whereClause = "EXISTS ("
                          + " SELECT 1 FROM AD_User_Roles ur"
                          + " INNER JOIN AD_User_Substitute us ON (us.AD_User_ID=ur.AD_User_ID)"
                          + " WHERE ur.AD_Role_ID=AD_Role.AD_Role_ID AND ur.IsActive='Y' AND us.IsActive='Y'"
                          + " AND (us.ValidFrom IS NULL OR us.ValidFrom <= getdate())"
                          + " AND (us.ValidTo IS NULL OR us.ValidTo >= getdate())"
                          + " AND us.Substitute_ID=?)";
        var list = new Query(GetCtx(), Table_Name, whereClause, Get_TrxName())
            .SetParameters(adUserId)
            .SetClient_ID()
            .SetOrderBy(COLUMNNAME_AD_Role_ID)
            .List<MRole>();
        foreach (var role in list)
        {
            IncludeRole(role, -1);
        }
    }

    private void SetParentRole(MRole parent)
    {
        SetAD_User_ID(parent.GetAD_User_ID());
        m_parent = parent;
    }

    private static T[] MergeAccess<T>(T[]? array1, T[] array2, bool @override)
    {
        var list = new List<T>();
        var first = array1 ?? [];
        list.AddRange(first);
        foreach (var o2 in array2)
        {
            var found = false;
            foreach (var o1 in first)
            {
                switch (o1)
                {
                    case OrgAccess oa1 when o2 is OrgAccess oa2:
                        found = oa1.Equals(oa2);
                        if (found && @override && !oa2.readOnly)
                        {
                            oa1.readOnly = false;
                        }

                        break;
                    case MTableAccess ta1 when o2 is MTableAccess ta2:
                        found = ta1.AD_Table_ID == ta2.AD_Table_ID;
                        if (found && @override)
                        {
                            // Stronger permissions first.
                            if (ta2.IsCanReport == "Y")
                            {
                                ta1.IsCanExport = "Y";
                            }

                            if (ta2.IsCanReport == "Y")
                            {
                                ta1.IsCanReport = "Y";
                            }

                            if (ta2.IsReadOnly != "Y")
                            {
                                ta1.IsCanExport = "N";
                            }

                            if (ta2.IsExclude != "Y")
                            {
                                ta1.IsExclude = "N";
                            }
                        }

                        break;
                    case MColumnAccess ca1 when o2 is MColumnAccess ca2:
                        found = ca1.AD_Column_ID == ca2.AD_Column_ID;
                        if (found && @override)
                        {
                            // Stronger permissions first.
                            if (ca2.IsReadOnly != "Y")
                            {
                                ca1.IsReadOnly = "N";
                            }

                            if (ca2.IsExclude != "Y")
                            {
                                ca1.IsExclude = "N";
                            }
                        }

                        break;
                    case MRecordAccess ra1 when o2 is MRecordAccess ra2:
                        found = ra1.AD_Table_ID == ra2.AD_Table_ID && ra1.Record_ID == ra2.Record_ID;
                        if (found && @override)
                        {
                            // Stronger permissions first.
                            if (ra2.IsReadOnly != "Y")
                            {
                                ra1.IsReadOnly = "N";
                            }

                            if (ra2.IsDependentEntities != "Y")
                            {
                                ra1.IsDependentEntities = "N";
                            }

                            if (ra2.IsExclude != "Y")
                            {
                                ra1.IsExclude = "N";
                            }
                        }

                        break;
                    default:
                        throw new AdempiereException("Not supported objects - " + o1 + ", " + o2);
                }

                if (found)
                {
                    break;
                }
            }

            if (!found)
            {
                list.Add(o2);
            }
        }

        return [.. list];
    }

    private static Dictionary<int, bool> MergeAccess(Dictionary<int, bool>? map1, Dictionary<int, bool> map2,
        bool @override)
    {
        var map = new Dictionary<int, bool>();
        if (map1 is not null)
        {
            foreach (var (key, value) in map1)
            {
                map[key] = value;
            }
        }

        foreach (var (key, b2) in map2)
        {
            if (!map.TryGetValue(key, out var b1))
            {
                map[key] = b2;
            }
            else if (@override && b2 && !b1)
            {
                map[key] = b2;
            }
        }

        return map;
    }

    private void MergeIncludedAccess(string varname)
    {
        var includedAccess = new Dictionary<int, bool>();
        MRole? lastRole = null;
        foreach (var role in GetIncludedRoles(false))
        {
            var @override = false;
            // If roles have the same SeqNo, the second role overrides the permissions of the first.
            if (lastRole is not null && lastRole.m_includedSeqNo >= 0
                                     && role.m_includedSeqNo >= 0
                                     && lastRole.m_includedSeqNo == role.m_includedSeqNo)
            {
                @override = true;
            }

            includedAccess = MergeAccess(includedAccess, role.GetAccessMap(varname), @override);
            lastRole = role;
        }

        SetAccessMap(varname, MergeAccess(GetAccessMap(varname), includedAccess, false));
    }

    private Dictionary<int, bool> GetAccessMap(string varname)
    {
        switch (varname)
        {
            case "m_windowAccess":
                GetWindowAccess(-1);
                return m_windowAccess!;
            case "m_processAccess":
                GetProcessAccess(-1);
                return m_processAccess!;
            case "m_taskAccess":
                GetTaskAccess(-1);
                return m_taskAccess!;
            case "m_workflowAccess":
                GetWorkflowAccess(-1);
                return m_workflowAccess!;
            case "m_formAccess":
                GetFormAccess(-1);
                return m_formAccess!;
            case "m_dashboardAccess":
                GetDashboardAccess(-1);
                return m_dashboardAccess!;
            default:
                throw new ArgumentException("varname not supported - " + varname);
        }
    }

    private void SetAccessMap(string varname, Dictionary<int, bool> map)
    {
        switch (varname)
        {
            case "m_windowAccess":
                m_windowAccess = map;
                break;
            case "m_processAccess":
                m_processAccess = map;
                break;
            case "m_taskAccess":
                m_taskAccess = map;
                break;
            case "m_workflowAccess":
                m_workflowAccess = map;
                break;
            case "m_formAccess":
                m_formAccess = map;
                break;
            case "m_dashboardAccess":
                m_dashboardAccess = map;
                break;
            default:
                throw new ArgumentException("varname not supported - " + varname);
        }
    }

    /// <summary>The where clause listing this role and its included roles.</summary>
    public string GetIncludedRolesWhereClause(string roleColumnSql, List<object?>? parameters)
    {
        var whereClause = new System.Text.StringBuilder();
        if (parameters is not null)
        {
            whereClause.Append('?');
            parameters.Add(Get_ValueAsInt(GetColumnIndex("AD_Role_ID")));
        }
        else
        {
            whereClause.Append(Get_ValueAsInt(GetColumnIndex("AD_Role_ID")));
        }

        foreach (var role in GetIncludedRoles(true))
        {
            if (parameters is not null)
            {
                whereClause.Append(",?");
                parameters.Add(role.Get_ValueAsInt(role.GetColumnIndex("AD_Role_ID")));
            }
            else
            {
                whereClause.Append(',').Append(role.Get_ValueAsInt(role.GetColumnIndex("AD_Role_ID")));
            }
        }

        whereClause.Insert(0, roleColumnSql + " IN (").Append(')');
        return whereClause.ToString();
    }
}

#nullable disable warnings


/// <summary>
/// Role access checks — part C (report/export/load and table/column/record access).
/// Port of <c>org.compiere.model.MRole</c>.
/// </summary>
public partial class MRole
{
    /// <summary>Whether the role can report on a table.</summary>
    public bool CanReportTable(int adTableId)
    {
        if (IsCanReport != "Y") // role level block
        {
            Log.Warning("Role denied");
            return false;
        }

        if (!IsTableAccess(adTableId, true)) // no read-only access to table
        {
            return false;
        }

        var canReport = true;
        foreach (var access in m_tableAccess!)
        {
            if (!MTableAccess.ACCESSTYPERULE_Reporting.Equals(access.AccessTypeRule))
            {
                continue;
            }

            if (access.IsExclude == "Y") // exclude
            {
                if (access.AD_Table_ID == adTableId)
                {
                    canReport = access.IsCanReport == "Y";
                    Log.Fine("Exclude " + adTableId + " - " + canReport);
                    return canReport;
                }
            }
            else // include
            {
                canReport = false;
                if (access.AD_Table_ID == adTableId)
                {
                    canReport = access.IsCanReport == "Y";
                    Log.Fine("Include " + adTableId + " - " + canReport);
                    return canReport;
                }
            }
        }

        Log.Fine(adTableId + " - " + canReport);
        return canReport;
    }

    /// <summary>Whether the role can export a table.</summary>
    public bool CanExportTable(int adTableId)
    {
        if (IsCanExport != "Y") // role level block
        {
            Log.Warning("Role denied");
            return false;
        }

        if (!IsTableAccess(adTableId, true)) // no read-only access to table
        {
            return false;
        }

        if (!CanReportTable(adTableId)) // cannot export if we cannot report
        {
            return false;
        }

        var canExport = true;
        foreach (var access in m_tableAccess!)
        {
            if (!MTableAccess.ACCESSTYPERULE_Exporting.Equals(access.AccessTypeRule))
            {
                continue;
            }

            if (access.IsExclude == "Y") // exclude
            {
                canExport = access.IsCanExport == "Y";
                Log.Fine("Exclude " + adTableId + " - " + canExport);
                return canExport;
            }

            // Include
            canExport = access.IsCanExport == "Y";
            Log.Fine("Include " + adTableId + " - " + canExport);
            return canExport;
        }

        Log.Fine(adTableId + " - " + canExport);
        return canExport;
    }

    /// <summary>Whether the role can load a table (BR [1019]).</summary>
    public bool CanLoadTable(int adTableId)
    {
        if (IsCanLoad != "Y") // role level block
        {
            Log.Warning("Role denied");
            return false;
        }

        if (!IsTableAccess(adTableId, true)) // no read-only access to table
        {
            return false;
        }

        if (!CanReportTable(adTableId)) // cannot load if we cannot report
        {
            return false;
        }

        var canLoad = true;
        foreach (var access in m_tableAccess!)
        {
            if (!MTableAccess.ACCESSTYPERULE_Exporting.Equals(access.AccessTypeRule))
            {
                continue;
            }

            if (access.IsExclude == "Y") // exclude
            {
                canLoad = access.IsCanExport == "Y";
                Log.Fine("Exclude " + adTableId + " - " + canLoad);
                return canLoad;
            }

            // Include
            canLoad = access.IsCanExport == "Y";
            Log.Fine("Include " + adTableId + " - " + canLoad);
            return canLoad;
        }

        Log.Fine(adTableId + " - " + canLoad);
        return canLoad;
    }

    /// <summary>Whether the role has access to a table.</summary>
    public bool IsTableAccess(int adTableId, bool ro)
    {
        if (!IsTableAccessLevel(adTableId, ro)) // role-based access
        {
            return false;
        }

        LoadTableAccess(false);
        //
        var hasAccess = true; // assuming exclusive rule
        foreach (var access in m_tableAccess!)
        {
            if (access.AD_Table_ID != adTableId)
            {
                continue;
            }

            if (!MTableAccess.ACCESSTYPERULE_Accessing.Equals(access.AccessTypeRule))
            {
                continue;
            }

            if (access.IsExclude == "Y") // exclude
            {
                // If you exclude access to a table and select read-only,
                // you can only read data (otherwise no access).
                hasAccess = ro ? access.IsReadOnly == "Y" : false;
                Log.Fine("Exclude AD_Table_ID=" + adTableId
                         + " (ro=" + ro + ",TableAccessRO=" + access.IsReadOnly + ") = " + hasAccess);
                return hasAccess;
            }

            // Include: if you include access and select read-only,
            // you can only read data (otherwise full access).
            hasAccess = !ro || true;
            if (!ro)
            {
                hasAccess = access.IsReadOnly != "Y";
            }

            Log.Fine("Include AD_Table_ID=" + adTableId
                     + " (ro=" + ro + ",TableAccessRO=" + access.IsReadOnly + ") = " + hasAccess);
            return hasAccess;
        }

        if (!hasAccess)
        {
            Log.Fine("AD_Table_ID=" + adTableId + "(ro=" + ro + ") = " + hasAccess);
        }

        return hasAccess;
    }

    /// <summary>Whether the role's user level allows access to the table's access level.</summary>
    public bool IsTableAccessLevel(int adTableId, bool ro)
    {
        if (ro) // role can always read
        {
            return true;
        }

        LoadTableInfo(false);
        // Access level: 1 = Org, 2 = Client, 4 = System, 3 = Org+Client, 6 = Client+System, 7 = All.
        var roleAccessLevel = m_tableAccessLevel!.GetValueOrDefault(adTableId);
        if (roleAccessLevel is null)
        {
            Log.Fine("NO - No AccessLevel - AD_Table_ID=" + adTableId);
            return false;
        }

        // Access to all user levels.
        if (roleAccessLevel == ACCESSLEVEL_All)
        {
            return true;
        }

        // User level = SCO.
        var userLevel = UserLevel;
        if (userLevel[0] == 'S'
            && (roleAccessLevel == ACCESSLEVEL_SystemOnly || roleAccessLevel == ACCESSLEVEL_SystemPlusClient))
        {
            return true;
        }

        if (userLevel[1] == 'C'
            && (roleAccessLevel == ACCESSLEVEL_ClientOnly || roleAccessLevel == ACCESSLEVEL_SystemPlusClient))
        {
            return true;
        }

        if (userLevel[2] == 'O'
            && (roleAccessLevel == ACCESSLEVEL_Organization || roleAccessLevel == ACCESSLEVEL_ClientPlusOrganization))
        {
            return true;
        }

        Log.Fine("NO - AD_Table_ID=" + adTableId + ", UserLevel=" + userLevel + ", AccessLevel=" + roleAccessLevel);
        return false;
    }

    /// <summary>Whether the role has access to a column.</summary>
    public bool IsColumnAccess(int adTableId, int adColumnId, bool ro)
    {
        if (!IsTableAccess(adTableId, ro)) // no access to table
        {
            return false;
        }

        LoadColumnAccess(false);
        var retValue = true; // assuming exclusive
        foreach (var access in m_columnAccess!)
        {
            if (access.IsExclude == "Y") // exclude
            {
                if (access.AD_Table_ID == adTableId && access.AD_Column_ID == adColumnId)
                {
                    retValue = ro ? access.IsReadOnly == "Y" : false;
                    if (!retValue)
                    {
                        Log.Fine("Exclude AD_Table_ID=" + adTableId + ", AD_Column_ID=" + adColumnId
                                 + " (ro=" + ro + ",ColumnAccessRO=" + access.IsReadOnly + ") = " + retValue);
                    }

                    return retValue;
                }
            }
            else // include
            {
                if (access.AD_Table_ID == adTableId)
                {
                    retValue = false;
                    if (access.AD_Column_ID == adColumnId)
                    {
                        retValue = !ro ? access.IsReadOnly != "Y" : true;
                        if (!retValue)
                        {
                            Log.Fine("Include AD_Table_ID=" + adTableId + ", AD_Column_ID=" + adColumnId
                                     + " (ro=" + ro + ",ColumnAccessRO=" + access.IsReadOnly + ") = " + retValue);
                        }

                        return retValue;
                    }
                }
            }
        }

        if (!retValue)
        {
            Log.Fine("AD_Table_ID=" + adTableId + ", AD_Column_ID=" + adColumnId + " (ro=" + ro + ") = " + retValue);
        }

        return retValue;
    }

    /// <summary>Whether the role has access to a record.</summary>
    public bool IsRecordAccess(int adTableId, int recordId, bool ro)
    {
        LoadRecordAccess(false);
        var negativeList = true;
        foreach (var ra in m_recordAccess!)
        {
            if (ra.AD_Table_ID != adTableId)
            {
                continue;
            }

            if (ra.IsExclude == "Y") // exclude
            {
                if (ra.Get_ValueAsInt(ra.GetColumnIndex("Record_ID")) == recordId)
                {
                    return ro ? ra.IsReadOnly == "Y" : false;
                }
            }
            else // include
            {
                negativeList = false; // has to be defined
                if (ra.Get_ValueAsInt(ra.GetColumnIndex("Record_ID")) == recordId)
                {
                    return !ro || true;
                }
            }
        }

        return negativeList;
    }
}
