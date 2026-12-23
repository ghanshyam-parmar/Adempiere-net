using System.Globalization;
using System.Security.Principal;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Db.Core;
using Compiere.Model;
using Compiere.Model.Acct.Core;
using Compiere.Model.Core;

namespace Compiere.Util;

/// <summary>
/// Login Manager.
/// Port of <c>org.compiere.util.Login</c>.
/// </summary>
/// <remarks>
/// Line-for-line port. Language mappings: <c>Properties ctx</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of string/object; <c>java.sql.Timestamp</c> → <see cref="DateTime"/>?;
/// <c>Integer</c> → <see cref="int"/>?; <c>ArrayList</c> → <see cref="List{T}"/>; <c>java.security.Principal</c> →
/// <see cref="IPrincipal"/> (<c>getName()</c> → <see cref="IIdentity.Name"/>); <c>IllegalArgumentException</c> →
/// <see cref="ArgumentException"/>; <c>UnsupportedOperationException</c> → <see cref="NotSupportedException"/>;
/// <c>IllegalStateException</c> → <see cref="InvalidOperationException"/>.
/// <para>
/// Substitutions for members that are not on disk:
/// <list type="bullet">
/// <item><c>DB.runResultSetFunction</c> and the Vavr <c>Try</c> success/failure checks — not ported. Every query is a
/// <see cref="DB.PrepareStatement(string, IReadOnlyList{object}, string)"/>/<c>ExecuteReader</c> pair; a thrown
/// exception is the Java failure branch, which logs and returns the same <see langword="null"/> or error string.
/// <c>ResultSet.getInt/getString/getBoolean</c> → <see cref="JdbcRead"/> (JDBC NULL semantics).</item>
/// <item><c>DB.setDBTarget(CConnection)</c> in <see cref="GetRoles(CConnection, string, string, bool)"/> — not ported
/// (the port's <see cref="DB"/> is provider-neutral and configured once by the host through
/// <c>DB.SetConnectionProvider</c>), so the method keeps the context values and the "can a connection be opened"
/// check that Java performs with <c>DB.getConnectionRO() == null</c>.</item>
/// <item><c>MSystem</c> — not ported. <c>MSystem.get(ctx).isLDAP()</c> becomes the same two-column read
/// (<c>LDAPHost</c>/<c>LDAPDomain</c>) of the first <c>AD_System</c> row, and the Swing "remember me" switches become
/// <see cref="MSysConfig"/> reads with the Java defaults. <c>MSystem.isLDAP(user, pwd)</c> delegates to the unported
/// <c>LDAP</c> class, so no LDAP authentication is performed: <c>authenticated</c> stays <see langword="false"/> and the
/// <c>AD_User</c> password check runs — exactly the documented Java fallback ("if not authenticated, use AD_User as
/// backup").</item>
/// <item><c>M_Element.get(ctx, "IsLoginUser")</c> — the element model is not ported; the same existence check is a read
/// of <c>AD_Element.ColumnName</c> (Java queries <c>UPPER(ColumnName)</c>, reproduced here).</item>
/// <item><c>MColumn.isEncrypted(417)</c> — only the instance property is ported; Java's static SQL is reproduced
/// verbatim in <see cref="IsEncryptedColumn"/>.</item>
/// <item><c>ModelValidationEngine</c> — not ported. <see cref="ValidateLogin"/> keeps the contract (no validator can
/// refuse the login, which is what Java returns when none does) and <c>afterLoadPreferences</c> is a documented
/// no-op.</item>
/// <item>The ported <see cref="Env"/> has no <c>setContext</c>, <c>parseContext</c>, <c>setAutoCommit</c> or
/// <c>setAutoNew</c>; the private reproductions at the end of this class carry the Java bodies (the same temporary
/// pattern as <c>MLookupFactory</c>/<c>LayoutEngine</c>) and should be deleted once <see cref="Env"/> gains them.
/// <c>Env.verifyLanguage</c> is omitted (it only validates the language against <c>AD_Language</c>), exactly as
/// <c>MClient.GetLanguage</c> documents.</item>
/// <item><c>Ini.P_ROLE/P_CLIENT/P_ORG/P_WAREHOUSE/P_PRINTER/P_STORE_PWD/P_A_COMMIT/P_A_NEW/P_SHOW_ACCT/
/// P_SHOW_TRL/P_SHOW_ADVANCED</c> — the ported <see cref="Ini"/> declares only the properties it currently uses, so
/// the same Java literal values are private constants here.</item>
/// <item>Java's <c>DB.setParameter</c> binds a <see cref="bool"/> parameter as the string <c>"Y"</c>/<c>"N"</c>; the
/// port passes that same string through <see cref="FlagText"/> (as <c>ImportOrder</c> does), because the C# binder
/// would otherwise send a native boolean.</item>
/// <item><c>Locale.setDefault(loc)</c> → <see cref="CultureInfo.DefaultThreadCurrentCulture"/> and
/// <see cref="CultureInfo.DefaultThreadCurrentUICulture"/>.</item>
/// <item>Java locals that are never read are omitted (unused members): <c>userId</c> in <c>loadPreferences</c>,
/// <c>AD_Client_ID</c> in <c>getOrgsAddSummary</c>, and the <c>whs</c>/<c>isClient</c> values in <c>initTest</c> (the
/// <c>getWarehouses</c> call itself is kept for its side effects).</item>
/// <item><c>isJavaOK</c> is omitted: it inspects <c>System.getProperty("java.version")</c> and reports through
/// <c>javax.swing.JOptionPane</c>; neither the JVM check nor Swing has a counterpart.</item>
/// <item><c>Adempiere.startupEnvironment(true)</c> and <c>System.exit(1)</c> in <see cref="InitTest"/> are omitted: the
/// ported <see cref="Adempiere"/> only resolves the home directory, so the host initialises the environment first.</item>
/// </list>
/// </para>
/// </remarks>
public class Login
{
    /// <summary>Authenticated user ID (Java's protected <c>authenticatedUserId</c>).</summary>
    protected int? AuthenticatedUserId;

    private static readonly CLogger Log = CLogger.GetCLogger(typeof(Login));

    //	Java's Ini property names that the ported Ini does not (yet) declare.
    private const string P_ROLE = "Role";
    private const string P_CLIENT = "Client";
    private const string P_ORG = "Organization";
    private const string P_WAREHOUSE = "Warehouse";
    private const string P_PRINTER = "Printer";
    private const string P_STORE_PWD = "StorePassword";
    private const string P_A_COMMIT = "AutoCommit";
    private const string P_A_NEW = "AutoNew";
    private const string P_SHOW_ACCT = "ShowAcct";
    private const string P_SHOW_TRL = "ShowTrl";
    private const string P_SHOW_ADVANCED = "ShowAdvanced";

    /// <summary>Context.</summary>
    private readonly IDictionary<string, object?> m_ctx;

    /// <summary>Connection profile (Java's <c>m_connectionProfile</c>).</summary>
    private string? m_connectionProfile;

    /// <summary>
    /// Test Init - Set Environment for tests.
    /// </summary>
    /// <param name="isClient">Client session (unused, exactly as in Java).</param>
    /// <returns>Context.</returns>
    /// <remarks>
    /// GAP: Java first calls <c>Adempiere.startupEnvironment(true)</c> and <c>System.exit(1)</c> when that fails;
    /// neither is ported (the ported <see cref="Adempiere"/> only resolves the home directory), so the host must have
    /// initialised the environment (connection provider, Ini properties) before calling this method.
    /// </remarks>
    public static IDictionary<string, object?> InitTest(bool isClient)
    {
        //	logger.entering("Env", "initTest");
        //  Test Context
        var ctx = Env.GetCtx();
        var login = new Login(ctx);
        var roles = login.GetRoles(CConnection.Get(), "System", "System", true);
        //  load role
        if (roles is not null && roles.Length > 0)
        {
            var clients = login.GetClients(roles[0]);
            //  load client
            if (clients is not null && clients.Length > 0)
            {
                var orgs = login.GetOrgs(clients[0]);
                //  load org
                if (orgs is not null && orgs.Length > 0)
                {
                    //	Java stores the warehouses in a local it never reads; the call is kept for its side effects
                    //	and the value is discarded.
                    login.GetWarehouses(orgs[0]);
                    //
                    login.LoadPreferences(orgs[0], null, null, null);
                }
            }
        }

        //
        SetContext(ctx, "#Date", "2000-01-01");
        //	logger.exiting("Env", "initTest");
        return ctx;
    }   //  initTest

    /// <summary>
    /// Login.
    /// </summary>
    /// <param name="ctx">Context.</param>
    public Login(IDictionary<string, object?> ctx)
    {
        if (ctx is null)
        {
            throw new ArgumentException("Context missing");
        }

        m_ctx = ctx;
    }   //	Login

    /// <summary>
    /// (Test) Client Login.
    /// <para>
    /// - Get Connection - Compare User info
    /// </para>
    /// <para>
    /// Sets Context with login info.
    /// </para>
    /// </summary>
    /// <param name="cc">Connection.</param>
    /// <param name="appUser">User.</param>
    /// <param name="appPwd">Password.</param>
    /// <param name="force">Ignore password.</param>
    /// <returns>Array of Role KeyNamePair or null if error. The error (NoDatabase, UserPwdError, DBLogin) is saved in
    /// the log.</returns>
    protected KeyNamePair[]? GetRoles(CConnection cc, string? appUser, string? appPwd, bool force)
    {
        //	Establish connection
        //	GAP: DB.setDBTarget(cc) is not ported (see the type remarks); the profile values still go into the context
        //	exactly as Java does.
        SetContext(m_ctx, "#Host", cc.GetAppsHost());
        SetContext(m_ctx, "#Database", cc.GetDbName());

        //	Java: DB.getConnectionRO() — a null connection is reported as NoDatabase; the port's DB throws when no
        //	connection provider is configured, which is the same condition.
        if (!DB.IsConfigured)
        {
            Log.SaveError("NoDatabase", "");
            return null;
        }

        var conn = DB.GetConnectionRO();
        conn.Close();

        if (appPwd is null)
        {
            return null;
        }

        //
        return GetRoles(appUser, appPwd, force);
    }   //  getRoles

    /// <summary>
    /// (Web) Client Login.
    /// <para>
    /// Compare User Info
    /// </para>
    /// <para>
    /// Sets Context with login info.
    /// </para>
    /// </summary>
    /// <param name="appUser">Principal.</param>
    /// <returns>Role array or null if in error. The error (NoDatabase, UserPwdError, DBLogin) is saved in the log.
    /// </returns>
    /// <remarks>
    /// Java takes <c>java.security.Principal</c>; the port takes <see cref="IPrincipal"/> and uses
    /// <see cref="IIdentity.Name"/> where Java calls <c>getName()</c>. A null <see cref="IPrincipal.Identity"/> yields a
    /// null user name, which <see cref="GetRoles(string, string, bool)"/> rejects like Java rejects an empty one.
    /// </remarks>
    public KeyNamePair[]? GetRoles(IPrincipal? appUser)
    {
        if (appUser is null)
        {
            return null;
        }

        //  login w/o password as previously authorized
        return GetRoles(appUser.Identity?.Name, null, false);
    }   //  getRoles

    /// <summary>
    /// Client Login.
    /// <para>
    /// Compare User Info
    /// </para>
    /// <para>
    /// Sets Context with login info.
    /// </para>
    /// </summary>
    /// <param name="appUser">User ID.</param>
    /// <param name="appPwd">Password.</param>
    /// <returns>Role array or null if in error. The error (NoDatabase, UserPwdError, DBLogin) is saved in the log.
    /// </returns>
    public KeyNamePair[]? GetRoles(string? appUser, string? appPwd)
    {
        return GetRoles(appUser, appPwd, false);
    }   //  login

    /// <summary>
    /// Get Authenticated User ID.
    /// </summary>
    /// <param name="appUser">User.</param>
    /// <param name="appPwd">Password.</param>
    /// <returns>User ID if exist else return -1.</returns>
    public int GetAuthenticatedUserId(string? appUser, string? appPwd)
    {
        AuthenticatedUserId = null;
        Log.Info("User=" + appUser);
        var userId = -1;
        string? userPwd = null;
        string? userSalt = null;
        if (appUser is null || appUser.Length == 0)
        {
            Log.Warning("No Apps User");
            AuthenticatedUserId = userId;
            return userId;
        }

        if (appPwd is null || appPwd.Length == 0)
        {
            Log.Warning("No Apps Password");
            AuthenticatedUserId = userId;
            return userId;
        }

        //	Authentication
        var authenticated = false;
        if (Ini.IsClient())
        {
            CConnection.Get().SetAppServerCredential(appUser, appPwd);
        }

        //	Java: MSystem.get(m_ctx); the port reads the same AD_System row (MSystem is not ported).
        var systemId = DB.GetSQLValue(null, "SELECT AD_System_ID FROM AD_System ORDER BY AD_System_ID");
        if (systemId == -1)
        {
            throw new InvalidOperationException("No System Info");
        }

        //	For LDAP
        if (IsLdapConfigured(systemId))
        {
            //	GAP: system.isLDAP(app_user, app_pwd) → LDAP.validate(host, domain, user, pwd) is not ported, so LDAP
            //	authentication is not performed; the AD_User password check below is the Java backup path.
        }

        var loginWithValue = IsLoginUserColumnPresent();
        var userLogin = "Name";
        if (loginWithValue)
        {
            userLogin = "Value";
        }

        // adaxa-pb: try to authenticate using hashed password -- falls back to plain text/encrypted
        var sql = new StringBuilder("SELECT AD_User_ID, Password, Salt FROM AD_User " +
                "WHERE COALESCE(LDAPUser, " + userLogin + " ) = ? AND" +
                " EXISTS (SELECT 1 FROM AD_User_Roles ur" +
                "         INNER JOIN AD_Role r ON (ur.AD_Role_ID=r.AD_Role_ID)" +
                "         WHERE ur.AD_User_ID=AD_User.AD_User_ID AND ur.IsActive = ? AND r.IsActive = ? ) AND " +
                " EXISTS (SELECT 1 FROM AD_Client c" +
                "         WHERE c.AD_Client_ID=AD_User.AD_Client_ID" +
                "         AND c.IsActive = ? ) " +
                "AND AD_User.IsActive = ? ");
        var parameters = new List<object?> { appUser, FlagText(true), FlagText(true), FlagText(true), FlagText(true) };
        if (loginWithValue)
        {
            sql.Append("AND IsLoginUser = ? ");
            parameters.Add(FlagText(true));
        }

        //	Java keeps the row in an AtomicReference and returns -1 when the query fails; the port reads it directly and
        //	returns -1 from the catch block.
        try
        {
            using var statement = DB.PrepareStatement(sql.ToString(), parameters, null);
            using var reader = statement.ExecuteReader();
            if (reader.Read())
            {
                userId = JdbcRead.GetInt(reader, "AD_User_ID");
                userPwd = JdbcRead.GetString(reader, "Password");
                userSalt = JdbcRead.GetString(reader, "Salt");
            }
        }
        catch (Exception throwable)
        {
            Log.Severe(throwable.Message);
            //if Failure return -1
            return -1;
        }

        //	
        if (!authenticated)
        {
            //Validate if password column is encrypted
            var isEncrypted = IsEncryptedColumn(417);
            //Validate  password hash
            if (isEncrypted)
            {
                appPwd = SecureEngine.Encrypt(appPwd);
            }

            //	Bad password
            if (appPwd is null)
            {
                return -1;
            }

            //	
            if (userSalt is null)
            {
                if (string.Equals(appPwd, userPwd, StringComparison.Ordinal))
                {
                    AuthenticatedUserId = userId;
                    return userId;
                }
            }

            //	Match Password
            if (userSalt is not null && MUser.AuthenticateHash(appPwd, userPwd, userSalt))
            {
                AuthenticatedUserId = userId;
                return userId;
            }

            //	
            return -1;
        }

        AuthenticatedUserId = userId;
        return userId;
    }

    /// <summary>
    /// Actual DB login procedure.
    /// </summary>
    /// <param name="appUser">User.</param>
    /// <param name="appPwd">Password.</param>
    /// <param name="force">Ignore password.</param>
    /// <returns>Role array or null if in error. The error (NoDatabase, UserPwdError, DBLogin) is saved in the log.
    /// </returns>
    public KeyNamePair[]? GetRoles(string? appUser, string? appPwd, bool force)
    {
        var start = Environment.TickCount64;

        if (GetAuthenticatedUserId() is null)
        {
            AuthenticatedUserId = GetAuthenticatedUserId(appUser, appPwd);
        }

        //	Fail authentication
        if (GetAuthenticatedUserId() == -1)
        {
            return null;
        }

        var list = new List<KeyNamePair>();
        //	Validate if exist column
        //	Support to old compatibility
        var isDefaultId = MColumn.GetColumn_ID(I_AD_User_Roles.Table_Name, I_AD_User_Roles.COLUMNNAME_IsDefault);
        var orderBy = "";
        if (isDefaultId > 0)
        {
            orderBy = "COALESCE(ur.IsDefault,'N') Desc,";
        }

        //
        var sql = new StringBuilder("SELECT u.AD_User_ID, r.AD_Role_ID,r.Name,")
            .Append(" u.ConnectionProfile ")
            .Append("FROM AD_User u")
            .Append(" INNER JOIN AD_User_Roles ur ON (u.AD_User_ID=ur.AD_User_ID AND ur.IsActive = 'Y' )")
            .Append(" INNER JOIN AD_Role r ON (ur.AD_Role_ID=r.AD_Role_ID AND r.IsActive = 'Y' ) ")
            .Append("WHERE u.AD_User_ID = ?")
            .Append(" AND u.IsActive = ? ")
            .Append(" AND EXISTS (SELECT 1 FROM AD_Client c "
                    + "WHERE u.AD_Client_ID=c.AD_Client_ID AND c.IsActive = ? )");
        sql.Append(" ORDER BY ").Append(orderBy).Append("r.Name");  // #1935 Show the default role, if defined, first
        //	Java binds the Integer authenticatedUserId; it is never null after a successful authentication, so the
        //	unreachable null is bound as -1.
        var parameters = new object?[] { AuthenticatedUserId ?? -1, FlagText(true), FlagText(true) };

        var roles = new List<(int UserId, int RoleId, string? Name, string? ConnectionProfile)>();
        try
        {
            using var statement = DB.PrepareStatement(sql.ToString(), parameters, null);
            using var reader = statement.ExecuteReader();
            roles.AddRange(new ResultSetIterable<(int UserId, int RoleId, string? Name, string? ConnectionProfile)>(reader,
                row => (
                    JdbcRead.GetInt(row, "AD_User_ID"),
                    JdbcRead.GetInt(row, "AD_Role_ID"),
                    JdbcRead.GetString(row, "Name"),
                    JdbcRead.GetString(row, "ConnectionProfile"))).ToList());
        }
        catch (Exception throwable)
        {
            Log.Log(LogLevel.Severe, sql.ToString(), throwable);
            Log.SaveError("DBLogin", throwable);
            return null;
        }

        if (roles.Count == 0)
        {
            if (force)
            {
                SetContext(m_ctx, "#AD_User_Name", "System");
                SetContext(m_ctx, "#AD_User_ID", "0");
                SetContext(m_ctx, "#AD_User_Description", "System Forced Login");
                SetContext(m_ctx, "#User_Level", "S  ");  	//	Format 'SCO'
                SetContext(m_ctx, "#User_Client", "0");		//	Format c1, c2, ...
                SetContext(m_ctx, "#User_Org", "0"); 		//	Format o1, o2, ...
                list.Add(new KeyNamePair(0, "System Administrator"));
                //retValue = new KeyNamePair[] {new KeyNamePair(0, "System Administrator")};
            }
            else
            {
                Log.SaveError("UserPwdError", appUser ?? "", false);
            }
        }
        else
        {
            foreach (var user in roles)
            {
                SetContext(m_ctx, "#AD_User_Name", appUser);
                SetContext(m_ctx, "#AD_User_ID", user.UserId);
                SetContext(m_ctx, "#SalesRep_ID", user.UserId);

                if (Ini.IsClient())
                {
                    if (IsSwingRememberUserAllowed())
                    {
                        Ini.SetProperty(Ini.P_UID, appUser);
                    }
                    else
                    {
                        Ini.SetProperty(Ini.P_UID, "");
                    }

                    if (Ini.IsPropertyBool(P_STORE_PWD) && IsSwingRememberPasswordAllowed())
                    {
                        Ini.SetProperty(Ini.P_PWD, appPwd);
                    }

                    m_connectionProfile = user.ConnectionProfile;		//	User Based
                    if (m_connectionProfile is not null)
                    {
                        var cc = CConnection.Get();
                        if (!string.Equals(cc.GetConnectionProfile(), m_connectionProfile, StringComparison.Ordinal))
                        {
                            cc.SetConnectionProfile(m_connectionProfile);
                            Ini.SetProperty(Ini.P_CONNECTION, cc.ToStringLong());
                            Ini.SaveProperties(false);
                        }
                    }
                }

                var adRoleId = user.RoleId;
                if (adRoleId == 0)
                {
                    SetContext(m_ctx, "#SysAdmin", "Y");
                }

                var name = user.Name;
                var keyNamePair = new KeyNamePair(adRoleId, name);
                list.Add(keyNamePair);
            }
        }

        var retValue = list.ToArray();
        var ms = Environment.TickCount64 - start;
        Log.Fine("User=" + appUser + " - roles #" + retValue.Length + " Start : " + start + " Time  : " + ms);
        return retValue;
    }	//	getRoles

    /// <summary>
    /// Get User Roles from MUser.
    /// </summary>
    /// <param name="userLogin">User.</param>
    /// <returns>Role array, or null.</returns>
    public KeyNamePair[]? GetRoles(MUser userLogin)
    {
        var start = Environment.TickCount64;
        var appUser = userLogin.Value;

        if (GetAuthenticatedUserId() is null)
        {
            AuthenticatedUserId = userLogin.GetID();
        }

        //	Fail authentication
        if (GetAuthenticatedUserId() == -1)
        {
            return null;
        }

        var list = new List<KeyNamePair>();
        //	Validate if exist column
        //	Support to old compatibility
        var isDefaultId = MColumn.GetColumn_ID(I_AD_User_Roles.Table_Name, I_AD_User_Roles.COLUMNNAME_IsDefault);
        var orderBy = "";
        if (isDefaultId > 0)
        {
            orderBy = "COALESCE(ur.IsDefault,'N') Desc,";
        }

        //
        var sql = new StringBuilder("SELECT u.AD_User_ID, r.AD_Role_ID,r.Name,")
            .Append(" u.ConnectionProfile ")
            .Append("FROM AD_User u")
            .Append(" INNER JOIN AD_User_Roles ur ON (u.AD_User_ID=ur.AD_User_ID AND ur.IsActive = 'Y' )")
            .Append(" INNER JOIN AD_Role r ON (ur.AD_Role_ID=r.AD_Role_ID AND r.IsActive = 'Y' ) ")
            .Append("WHERE u.AD_User_ID = ?")
            .Append(" AND u.IsActive = ? ")
            .Append(" AND EXISTS (SELECT 1 FROM AD_Client c "
                    + "WHERE u.AD_Client_ID=c.AD_Client_ID AND c.IsActive = ? )");
        sql.Append(" ORDER BY ").Append(orderBy).Append("r.Name");  // #1935 Show the default role, if defined, first
        var parameters = new object?[] { AuthenticatedUserId ?? -1, FlagText(true), FlagText(true) };

        var roles = new List<(int UserId, int RoleId, string? Name, string? ConnectionProfile)>();
        try
        {
            using var statement = DB.PrepareStatement(sql.ToString(), parameters, null);
            using var reader = statement.ExecuteReader();
            roles.AddRange(new ResultSetIterable<(int UserId, int RoleId, string? Name, string? ConnectionProfile)>(reader,
                row => (
                    JdbcRead.GetInt(row, "AD_User_ID"),
                    JdbcRead.GetInt(row, "AD_Role_ID"),
                    JdbcRead.GetString(row, "Name"),
                    JdbcRead.GetString(row, "ConnectionProfile"))).ToList());
        }
        catch (Exception throwable)
        {
            Log.Log(LogLevel.Severe, sql.ToString(), throwable);
            Log.SaveError("DBLogin", throwable);
            return null;
        }

        foreach (var user in roles)
        {
            SetContext(m_ctx, "#AD_User_Name", appUser);
            SetContext(m_ctx, "#AD_User_ID", user.UserId);
            SetContext(m_ctx, "#SalesRep_ID", user.UserId);

            if (Ini.IsClient())
            {
                if (IsSwingRememberUserAllowed())
                {
                    Ini.SetProperty(Ini.P_UID, appUser);
                }
                else
                {
                    Ini.SetProperty(Ini.P_UID, "");
                }

                m_connectionProfile = user.ConnectionProfile;		//	User Based
                if (m_connectionProfile is not null)
                {
                    var cc = CConnection.Get();
                    if (!string.Equals(cc.GetConnectionProfile(), m_connectionProfile, StringComparison.Ordinal))
                    {
                        cc.SetConnectionProfile(m_connectionProfile);
                        Ini.SetProperty(Ini.P_CONNECTION, cc.ToStringLong());
                        Ini.SaveProperties(false);
                    }
                }
            }

            var adRoleId = user.RoleId;
            if (adRoleId == 0)
            {
                SetContext(m_ctx, "#SysAdmin", "Y");
            }

            var name = user.Name;
            var keyNamePair = new KeyNamePair(adRoleId, name);
            list.Add(keyNamePair);
        }

        var retValue = list.ToArray();
        var ms = Environment.TickCount64 - start;
        Log.Fine("User=" + appUser + " - roles #" + retValue.Length + " Start : " + start + " Time  : " + ms);
        return retValue;
    }	//	getRoles

    /// <summary>
    /// Load Clients.
    /// <para>
    /// Sets Role info in context and loads its clients.
    /// </para>
    /// </summary>
    /// <param name="role">Role information.</param>
    /// <returns>List of valid client KeyNamePairs or null if in error.</returns>
    public KeyNamePair[]? GetClients(KeyNamePair? role)
    {
        if (role is null)
        {
            throw new ArgumentException("Role missing");
        }

        //	s_log.fine("loadClients - Role: " + role.toStringX());

        var list = new List<KeyNamePair>();
        const string sql = "SELECT DISTINCT r.UserLevel, r.ConnectionProfile, "	//	1/2
            + " c.AD_Client_ID,c.Name "						//	3/4
            + "FROM AD_Role r"
            + " INNER JOIN AD_Client c ON (r.AD_Client_ID=c.AD_Client_ID) "
            + "WHERE r.AD_Role_ID = ? "		//	#1
            + " AND r.IsActive = ? AND c.IsActive = ? ";
        var parameters = new object?[] { role.Key, FlagText(true), FlagText(true) };

        var rows = new List<(string? UserLevel, string? ConnectionProfile, int ClientId, string? Name)>();
        try
        {
            using var statement = DB.PrepareStatement(sql, parameters, null);
            using var reader = statement.ExecuteReader();
            rows.AddRange(new ResultSetIterable<(string? UserLevel, string? ConnectionProfile, int ClientId, string? Name)>(reader,
                row => (
                    JdbcRead.GetString(row, "UserLevel"),
                    JdbcRead.GetString(row, "ConnectionProfile"),
                    JdbcRead.GetInt(row, "AD_Client_ID"),
                    JdbcRead.GetString(row, "Name"))).ToList());
        }
        catch (Exception throwable)
        {
            Log.Log(LogLevel.Severe, sql, throwable);
            return null;
        }

        if (rows.Count == 0)
        {
            Log.Log(LogLevel.Severe, "No Clients for Role: " + role.ToStringX());
        }
        else
        {
            foreach (var row in rows)
            {
                //  Role Info
                SetContext(m_ctx, "#AD_Role_ID", role.Key);
                SetContext(m_ctx, "#AD_Role_Name", role.Name);
                Ini.SetProperty(P_ROLE, role.Name);
                //	User Level
                SetContext(m_ctx, "#User_Level", row.UserLevel);  	//	Format 'SCO'

                //	ConnectionProfile
                var cc = CConnection.Get();
                if (m_connectionProfile is null)			//	No User Based
                {
                    m_connectionProfile = row.ConnectionProfile;	//	Role Based
                    if (m_connectionProfile is not null
                            && !string.Equals(cc.GetConnectionProfile(), m_connectionProfile, StringComparison.Ordinal))
                    {
                        cc.SetConnectionProfile(m_connectionProfile);
                        Ini.SetProperty(Ini.P_CONNECTION, cc.ToStringLong());
                        Ini.SaveProperties(false);
                    }
                }

                var adClientId = row.ClientId;
                var name = row.Name;
                var keyNamePair = new KeyNamePair(adClientId, name);
                list.Add(keyNamePair);
            }
        }

        var retValue = list.ToArray();
        Log.Fine("Role: " + role.ToStringX() + " - clients #" + retValue.Length);
        return retValue;
    }   //  getClients

    /// <summary>
    /// Load Organizations.
    /// <para>
    /// Sets Client info in context and loads its organization, the role has access to.
    /// </para>
    /// </summary>
    /// <param name="client">Client information.</param>
    /// <returns>List of valid Org KeyNamePairs or null if in error.</returns>
    public KeyNamePair[]? GetOrgs(KeyNamePair? client)
    {
        if (client is null)
        {
            throw new ArgumentException("Client missing");
        }

        if (Env.GetContext(m_ctx, "#AD_Role_ID").Length == 0)	//	could be number 0
        {
            throw new NotSupportedException("Missing Context #AD_Role_ID");
        }

        var adRoleId = Env.GetContextAsInt(m_ctx, "#AD_Role_ID");
        var adUserId = Env.GetContextAsInt(m_ctx, "#AD_User_ID");
        //	s_log.fine("Client: " + client.toStringX() + ", AD_Role_ID=" + AD_Role_ID);

        //	get Client details for role
        var list = new List<KeyNamePair>();
        //
        const string sql = "SELECT o.AD_Org_ID,o.Name,o.IsSummary "	//	1..3
            + "FROM AD_Role r, AD_Client c"
            + " INNER JOIN AD_Org o ON (c.AD_Client_ID=o.AD_Client_ID OR o.AD_Org_ID=0) "
            + "WHERE r.AD_Role_ID = ?" 	//	#1
            + " AND c.AD_Client_ID = ?"	//	#2
            + " AND o.IsActive = ? AND o.IsSummary = ? "
            + " AND (r.IsAccessAllOrgs = ? "
                + "OR (r.IsUseUserOrgAccess = ?  AND o.AD_Org_ID IN (SELECT AD_Org_ID FROM AD_Role_OrgAccess ra "
                    + "WHERE ra.AD_Role_ID=r.AD_Role_ID AND ra.IsActive = ? )) "
                + "OR (r.IsUseUserOrgAccess = ? AND o.AD_Org_ID IN (SELECT AD_Org_ID FROM AD_User_OrgAccess ua "
                    + "WHERE ua.AD_User_ID = ? AND ua.IsActive = ? ))"		//	#3
                + ") "
            + "ORDER BY o.Name";
        var parameters = new object?[]
        {
            adRoleId, client.Key, FlagText(true), FlagText(false), FlagText(true), FlagText(false), FlagText(true),
            FlagText(true), adUserId, FlagText(true)
        };

        var rows = new List<(int OrgId, string? Name, bool IsSummary)>();
        try
        {
            using var statement = DB.PrepareStatement(sql.ToString(), parameters, null);
            using var reader = statement.ExecuteReader();
            rows.AddRange(new ResultSetIterable<(int OrgId, string? Name, bool IsSummary)>(reader,
                row => (
                    JdbcRead.GetInt(row, "AD_Org_ID"),
                    JdbcRead.GetString(row, "Name"),
                    string.Equals(JdbcRead.GetString(row, "IsSummary"), "Y", StringComparison.Ordinal))).ToList());
        }
        catch (Exception throwable)
        {
            Log.Log(LogLevel.Severe, sql, throwable);
            return null;
        }

        if (rows.Count == 0)
        {
            Log.Log(LogLevel.Warning, "No Org for Client: " + client.ToStringX()
                    + ", AD_Role_ID=" + adRoleId
                    + ", AD_User_ID=" + adUserId);
        }

        foreach (var row in rows)
        {
            var adOrgId = row.OrgId;
            var name = row.Name;
            var summary = row.IsSummary;
            if (summary)
            {
                var role = MRole.Get(m_ctx, adRoleId);
                GetOrgsAddSummary(list, adOrgId, name, role);
            }
            else
            {
                var keyNamePair = new KeyNamePair(adOrgId, name);
                if (!list.Contains(keyNamePair))
                {
                    list.Add(keyNamePair);
                }
            }
        }

        //  Client Info
        SetContext(m_ctx, "#AD_Client_ID", client.Key);
        SetContext(m_ctx, "#AD_Client_Name", client.Name);
        Ini.SetProperty(P_CLIENT, client.Name);

        var retValue = list.ToArray();
        Log.Fine("Client: " + client.ToStringX()
                + ", AD_Role_ID=" + adRoleId
                + ", AD_User_ID=" + adUserId
                + " - orgs #" + retValue.Length);

        return retValue;
    }   //  getOrgs

    /// <summary>
    /// Get Orgs - Add Summary Org.
    /// </summary>
    /// <param name="list">List.</param>
    /// <param name="summaryOrgId">Summary org.</param>
    /// <param name="summaryName">Name.</param>
    /// <param name="role">Role.</param>
    /// <seealso cref="MRole.LoadOrgAccess(bool)"/>
    private void GetOrgsAddSummary(List<KeyNamePair> list, int summaryOrgId, string? summaryName, MRole? role)
    {
        if (role is null)
        {
            Log.Warning("Summary Org=" + summaryName + "(" + summaryOrgId + ") - No Role");
            return;
        }

        //	Do we look for trees?
        if (role.AD_Tree_Org_ID == 0)
        {
            Log.Config("Summary Org=" + summaryName + "(" + summaryOrgId + ") - No Org Tree: " + role);
            return;
        }

        //	Summary Org - Get Dependents
        var tree = MTree.Get(m_ctx, role.AD_Tree_Org_ID, null);
        var sql = "SELECT AD_Client_ID, AD_Org_ID, Name, IsSummary FROM AD_Org "
            + "WHERE IsActive = ?  AND AD_Org_ID IN (SELECT Node_ID FROM "
            + tree.GetNodeTableName()
            + " WHERE AD_Tree_ID=? AND Parent_ID=? AND IsActive = ? ) "
            + "ORDER BY Name";
        var parameters = new object?[] { FlagText(true), tree.AD_Tree_ID, summaryOrgId, FlagText(true) };

        try
        {
            using var statement = DB.PrepareStatement(sql.ToString(), parameters, null);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                var adOrgId = JdbcRead.GetInt(reader, "AD_Org_ID");
                var name = JdbcRead.GetString(reader, "Name");
                var summary = string.Equals(JdbcRead.GetString(reader, "IsSummary"), "Y", StringComparison.Ordinal);
                //
                if (summary)
                {
                    GetOrgsAddSummary(list, adOrgId, name, role);
                }
                else
                {
                    var keyNamePair = new KeyNamePair(adOrgId, name);
                    if (!list.Contains(keyNamePair))
                    {
                        list.Add(keyNamePair);
                    }
                }
            }
        }
        catch (Exception throwable)
        {
            Log.Log(LogLevel.Severe, sql, throwable);
        }
    }	//	getOrgAddSummary

    /// <summary>
    /// Load Warehouses.
    /// </summary>
    /// <param name="organization">Organization.</param>
    /// <returns>Array of Warehouse Info.</returns>
    public KeyNamePair[]? GetWarehouses(KeyNamePair? organization)
    {
        if (organization is null)
        {
            throw new ArgumentException("Org missing");
        }

        //	s_log.info("loadWarehouses - Org: " + org.toStringX());

        var list = new List<KeyNamePair>();
        var sql = "SELECT M_Warehouse_ID, Name FROM M_Warehouse "
            + "WHERE AD_Org_ID=? AND IsActive = ? "
            + " AND " + I_M_Warehouse.COLUMNNAME_IsInTransit + " = ? " // do not show in tranzit warehouses - teo_sarca [ 2867246 ]
            + "ORDER BY Name";
        var parameters = new object?[] { organization.Key, FlagText(true), FlagText(false) };

        var warehouses = new List<(int WarehouseId, string? Name)>();
        try
        {
            using var statement = DB.PrepareStatement(sql.ToString(), parameters, null);
            using var reader = statement.ExecuteReader();
            warehouses.AddRange(new ResultSetIterable<(int WarehouseId, string? Name)>(reader,
                row => (
                    JdbcRead.GetInt(row, "M_Warehouse_ID"),
                    JdbcRead.GetString(row, "Name"))).ToList());
        }
        catch (Exception throwable)
        {
            Log.Log(LogLevel.Severe, "getWarehouses", throwable);
            return null;
        }

        if (warehouses.Count == 0)
        {
            Log.Info("No Warehouses for Org: " + organization.ToStringX());
        }

        foreach (var warehouse in warehouses)
        {
            var adWarehouseId = warehouse.WarehouseId;
            var name = warehouse.Name;
            var keyNamePair = new KeyNamePair(adWarehouseId, name);
            list.Add(keyNamePair);
        }

        var retValue = list.ToArray();
        Log.Fine("Org: " + organization.ToStringX()
                + " - warehouses #" + retValue.Length);
        return retValue;
    }   //  getWarehouses

    /// <summary>
    /// Validate Login.
    /// </summary>
    /// <param name="org">Log-in org.</param>
    /// <returns>Error message, or <see langword="null"/>.</returns>
    /// <remarks>
    /// GAP: Java resolves <c>AD_Client_ID</c>/<c>AD_Role_ID</c>/<c>AD_User_ID</c> and returns
    /// <c>ModelValidationEngine.get().loginComplete(client, org, role, user)</c>; the engine is not ported, so no
    /// validator can refuse the login. Java returns <see langword="null"/> when no validator refuses, which is what the
    /// port returns (the IDs are consequently not read).
    /// </remarks>
    public string? ValidateLogin(KeyNamePair? org)
    {
        //	ModelValidationEngine.get().loginComplete(AD_Client_ID, org.getKey(), AD_Role_ID, AD_User_ID) — not ported.
        return null;
    }	//	validateLogin

    /// <summary>
    /// Load Preferences into Context for selected client.
    /// <para>
    /// Sets Org info in context and loads relevant field from - AD_Client/Info, - C_AcctSchema, -
    /// C_AcctSchema_Elements - AD_Preference.
    /// </para>
    /// <para>
    /// Assumes that the context is set for #AD_Client_ID, #AD_User_ID, #AD_Role_ID.
    /// </para>
    /// </summary>
    /// <param name="org">Org information.</param>
    /// <param name="warehouse">Optional warehouse information.</param>
    /// <param name="timestamp">Optional date.</param>
    /// <param name="printerName">Optional printer info.</param>
    /// <returns>AD_Message of error (NoValidAcctInfo) or "".</returns>
    public string LoadPreferences(KeyNamePair? org, KeyNamePair? warehouse, DateTime? timestamp, string? printerName)
    {
        //	Java dereferences org in this log line before its null check (a NullPointerException); the port logs
        //	null-safely and then throws the documented IllegalArgumentException.
        Log.Info("Org: " + org?.ToStringX());

        if (m_ctx is null || org is null)
        {
            throw new ArgumentException("Required parameter missing");
        }

        if (Env.GetContext(m_ctx, "#AD_Client_ID").Length == 0)
        {
            throw new NotSupportedException("Missing Context #AD_Client_ID");
        }

        if (Env.GetContext(m_ctx, "#AD_User_ID").Length == 0)
        {
            throw new NotSupportedException("Missing Context #AD_User_ID");
        }

        if (Env.GetContext(m_ctx, "#AD_Role_ID").Length == 0)
        {
            throw new NotSupportedException("Missing Context #AD_Role_ID");
        }

        //  Org Info - assumes that it is valid
        SetContext(m_ctx, "#AD_Org_ID", org.Key);
        SetContext(m_ctx, "#AD_Org_Name", org.Name);
        Ini.SetProperty(P_ORG, org.Name);

        //  Warehouse Info
        if (warehouse is not null)
        {
            SetContext(m_ctx, "#M_Warehouse_ID", warehouse.Key);
            Ini.SetProperty(P_WAREHOUSE, warehouse.Name);
        }

        //	Date (default today)
        var today = timestamp ?? DateTime.Now;
        SetContext(m_ctx, "#Date", today);

        //	Optional Printer
        if (printerName is null)
        {
            printerName = "";
        }

        SetContext(m_ctx, "#Printer", printerName);
        Ini.SetProperty(P_PRINTER, printerName);

        //	Load Role Info
        MRole.GetDefault(m_ctx, true);

        //	Other
        SetAutoCommit(m_ctx, Ini.IsPropertyBool(P_A_COMMIT));
        SetAutoNew(m_ctx, Ini.IsPropertyBool(P_A_NEW));
        if (MRole.GetDefault(m_ctx, false).IsShowAcct == "Y")
        {
            SetContext(m_ctx, "#ShowAcct", Ini.GetProperty(P_SHOW_ACCT));
        }
        else
        {
            SetContext(m_ctx, "#ShowAcct", "N");
        }

        SetContext(m_ctx, "#ShowTrl", Ini.GetProperty(P_SHOW_TRL));
        SetContext(m_ctx, "#ShowAdvanced", Ini.GetProperty(P_SHOW_ADVANCED));

        var retValue = "";
        var clientId = Env.GetContextAsInt(m_ctx, "#AD_Client_ID");
        var organizationId = org.Key;
        //	Java also reads userId here but never uses it; omitted (unused local).
        var roleId = Env.GetContextAsInt(m_ctx, "#AD_Role_ID");

        //	Other Settings
        SetContext(m_ctx, "#YYYY", "Y");
        SetContext(m_ctx, "#StdPrecision", 2);

        //	AccountSchema Info (first)
        const string sql = "SELECT C_AcctSchema_ID , C_Currency_ID , HasAlias "
            + "FROM C_AcctSchema a, AD_ClientInfo c "
            + "WHERE a.C_AcctSchema_ID=c.C_AcctSchema1_ID "
            + "AND c.AD_Client_ID=?";
        var parameters = new object?[] { clientId };
        var acctSchemas = new List<(int AcctSchemaId, int CurrencyId, string? HasAlias)>();
        var acctSchemaSucceeded = false;
        try
        {
            using var statement = DB.PrepareStatement(sql.ToString(), parameters, null);
            using var reader = statement.ExecuteReader();
            acctSchemas.AddRange(new ResultSetIterable<(int AcctSchemaId, int CurrencyId, string? HasAlias)>(reader,
                row => (
                    JdbcRead.GetInt(row, "C_AcctSchema_ID"),
                    JdbcRead.GetInt(row, "C_Currency_ID"),
                    JdbcRead.GetString(row, "HasAlias"))).ToList());
            acctSchemaSucceeded = true;
        }
        catch (Exception throwable)
        {
            Log.Log(LogLevel.Severe, "loadPreferences", throwable);
            retValue = throwable.Message;
        }

        if (acctSchemaSucceeded)
        {
            try
            {
                if (acctSchemas.Count == 0)
                {
                    //  No Warning for System
                    if (roleId != 0)
                    {
                        retValue = "NoValidAcctInfo";
                    }
                }
                else
                {
                    //	Accounting Info
                    foreach (var acctSchema in acctSchemas)
                    {
                        var acctSchemaId = acctSchema.AcctSchemaId;
                        SetContext(m_ctx, "$C_AcctSchema_ID", acctSchemaId);
                        SetContext(m_ctx, "$C_Currency_ID", acctSchema.CurrencyId);
                        SetContext(m_ctx, "$HasAlias", acctSchema.HasAlias);
                        //Define AcctSchema , Currency, HasAlias for Multi AcctSchema
                        var clientAcctSchemes = MAcctSchema.GetClientAcctSchema(Env.GetCtx(), clientId);
                        if (clientAcctSchemes is not null && clientAcctSchemes.Length > 1)
                        {
                            //	Java: List.of(...).filter(...).map(...).getOrElse(MClientInfo...); Vavr's map is lazy, so
                            //	only the first matching schema has its context values set.
                            var orgOnly = clientAcctSchemes.FirstOrDefault(accountSchema =>
                                accountSchema.AD_OrgOnly_ID != 0 && !accountSchema.IsSkipOrg(organizationId));
                            if (orgOnly is not null)
                            {
                                SetContext(m_ctx, "$C_AcctSchema_ID", orgOnly.C_AcctSchema_ID);
                                SetContext(m_ctx, "$C_Currency_ID", orgOnly.C_Currency_ID);
                                SetContext(m_ctx, "$HasAlias", orgOnly.HasAlias == "Y");
                                acctSchemaId = orgOnly.C_AcctSchema_ID;
                            }
                            else
                            {
                                acctSchemaId = MClientInfo.Get(Env.GetCtx(), clientId).C_AcctSchema1_ID;
                            }
                        }

                        //	Accounting Elements
                        var acctSchemaElements = new Query(m_ctx, MAcctSchemaElement.Table_Name, " C_AcctSchema_ID = ?", null)
                            .SetOnlyActiveRecords(true)
                            .SetParameters(acctSchemaId)
                            .List<MAcctSchemaElement>();

                        foreach (var acctSchemaElement in acctSchemaElements)
                        {
                            SetContext(m_ctx, "$Element_" + acctSchemaElement.ElementType, "Y");
                        }

                        const string whereClause = "AD_Client_ID IN (0, @#AD_Client_ID@)"
                                + " AND AD_Org_ID IN (0, @#AD_Org_ID@)"
                                + " AND (AD_User_ID IS NULL OR AD_User_ID=0 OR AD_User_ID=@#AD_User_ID@)";

                        var whereClauseFinal = ParseContext(m_ctx, 0, whereClause, false);
                        if (whereClauseFinal.Length == 0)
                        {
                            Log.Log(LogLevel.Severe, "loadPreferences - Missing Environment");
                        }
                        else
                        {
                            var preferences = new Query(m_ctx, MPreference.Table_Name, whereClauseFinal, null)
                                .SetOnlyActiveRecords(true)
                                .SetOrderBy("Attribute, AD_Client_ID, AD_User_ID DESC, AD_Org_ID")
                                .List<MPreference>();
                            //	This reads all relevant window neutral defaults
                            //	overwriting superseded ones.  Window specific is read in Maintain
                            foreach (var preference in preferences)
                            {
                                //sql = "SELECT Attribute, Value, AD_Window_ID "
                                var windowId = preference.AD_Window_ID;
                                var at = "";
                                if (windowId == 0)
                                {
                                    at = "P|" + preference.Attribute;
                                }
                                else
                                {
                                    at = "P" + windowId + "|" + preference.Attribute;
                                }

                                var value = preference.Value;
                                SetContext(m_ctx, at, value);
                            }
                        }
                    }

                    //	Default Values
                    //	Loaded once per login after the schema loop: this query is not
                    //	accounting-schema specific, so repeating it per schema only adds
                    //	round trips and open connections during sign-in.
                    const string columnsSelect = "SELECT t.TableName, c.ColumnName "
                            + "FROM AD_Column c "
                            + " INNER JOIN AD_Table t ON (c.AD_Table_ID=t.AD_Table_ID) "
                            + "WHERE c.IsKey = ? AND t.IsActive = ? "
                            + " AND EXISTS (SELECT * FROM AD_Column cc "
                            + " WHERE ColumnName = 'IsDefault' AND t.AD_Table_ID=cc.AD_Table_ID AND cc.IsActive = ? )";
                    var parametersColumnsSelect = new object?[] { FlagText(true), FlagText(true), FlagText(true) };
                    var defaultColumns = new List<(string? TableName, string? ColumnName)>();
                    try
                    {
                        using var statement = DB.PrepareStatement(columnsSelect, parametersColumnsSelect, null);
                        using var statementReader = statement.ExecuteReader();
                        var pairs = new ResultSetIterable<(string? TableName, string? ColumnName)>(statementReader,
                            row => (
                                JdbcRead.GetString(row, "TableName"),
                                JdbcRead.GetString(row, "ColumnName")));
                        defaultColumns.AddRange(pairs.ToList());
                    }
                    catch (Exception throwable)
                    {
                        Log.Log(LogLevel.Severe, "loadPreferences", throwable);
                    }

                    foreach (var pair in defaultColumns)
                    {
                        //	Java passes the two result-set strings straight through; a null name throws in loadDefault.
                        LoadDefault(pair.TableName!, pair.ColumnName!);
                    }
                }
            }
            catch (Exception exception)
            {
                Log.Log(LogLevel.Severe, "loadPreferences", exception);
                retValue = exception.Message;
            }
        }

        //
        Ini.SaveProperties(Ini.IsClient());
        //	Country
        SetContext(m_ctx, "#C_Country_ID", MCountry.GetDefault(m_ctx)?.C_Country_ID ?? 0);
        // Call ModelValidators afterLoadPreferences - teo_sarca FR [ 1670025 ]
        //	GAP: ModelValidationEngine.get().afterLoadPreferences(m_ctx) is not ported.
        return retValue;
    }	//	loadPreferences

    /// <summary>
    /// Load Default Value for Table into Context.
    /// </summary>
    /// <param name="tableName">Table name.</param>
    /// <param name="columnName">Column name.</param>
    /// <remarks>
    /// Java dereferences both names unconditionally (a null name throws a <c>NullPointerException</c>); the port takes
    /// them non-nullable, which is the same contract.
    /// </remarks>
    private void LoadDefault(string tableName, string columnName)
    {
        if (tableName.StartsWith("AD_Window", StringComparison.Ordinal)
            || tableName.StartsWith("AD_PrintFormat", StringComparison.Ordinal)
            || tableName.StartsWith("AD_Workflow", StringComparison.Ordinal))
        {
            return;
        }

        //String value = null;
        //
        var sql = "SELECT " + columnName + " FROM " + tableName	//	most specific first
            + " WHERE IsDefault = ? AND IsActive = ? ORDER BY AD_Client_ID DESC, AD_Org_ID DESC";
        var sqlAccess = MRole.GetDefault(m_ctx, false).AddAccessSQL(sql,
            tableName, MRole.SQL_NOTQUALIFIED, MRole.SQL_RO);

        var parameters = new object?[] { FlagText(true), FlagText(true) };
        try
        {
            using var statement = DB.PrepareStatement(sqlAccess, parameters, null);
            using var reader = statement.ExecuteReader();
            if (reader.Read())
            {
                var value = JdbcRead.GetString(reader, columnName);
                if (!string.IsNullOrEmpty(value))
                {
                    if (tableName.Equals("C_DocType", StringComparison.Ordinal))
                    {
                        SetContext(m_ctx, "#C_DocTypeTarget_ID", value);
                    }
                    else
                    {
                        SetContext(m_ctx, "#" + columnName, value);
                    }
                }
            }
        }
        catch (Exception throwable)
        {
            Log.Log(LogLevel.Severe, "loadPreferences", throwable);
        }
    }	//	loadDefault

    /// <summary>
    /// Batch Login using Ini values.
    /// <code>
    /// Adempiere.startup(true);
    /// Ini.setProperty(Ini.P_UID,"SuperUser");
    /// Ini.setProperty(Ini.P_PWD,"System");
    /// Ini.setProperty(Ini.P_ROLE,"GardenAdmin");
    /// Ini.setProperty(Ini.P_CLIENT, "Garden World");
    /// Ini.setProperty(Ini.P_ORG,"HQ");
    /// Ini.setProperty(Ini.P_WAREHOUSE,"HQ");
    /// Ini.setProperty(Ini.P_LANGUAGE,"English");
    /// Ini.setProperty(Ini.P_PRINTER,"MyPrinter");
    /// Login login = new Login(Env.getCtx());
    /// login.batchLogin();
    /// </code>
    /// </summary>
    /// <param name="loginDate">Optional login date.</param>
    /// <returns>True if logged in using Ini values.</returns>
    public bool BatchLogin(DateTime? loginDate)
    {
        //	User Login
        var uid = Ini.GetProperty(Ini.P_UID);
        var pwd = Ini.GetProperty(Ini.P_PWD);
        var roles = GetRoles(uid, pwd);
        if (roles is null || roles.Length == 0)
        {
            Log.Severe("User/Password invalid: " + uid);
            return false;
        }

        Log.Info("User: " + uid);

        //	Role
        var role = Ini.GetProperty(P_ROLE);
        KeyNamePair? rolePP = null;
        foreach (var pair in roles)
        {
            if (string.Equals(pair.Name, role, StringComparison.OrdinalIgnoreCase))
            {
                rolePP = pair;
                break;
            }
        }

        if (rolePP is null)
        {
            Log.Severe("Role invalid: " + role);
            foreach (var pair in roles)
            {
                Log.Info("Option: " + pair);
            }

            return false;
        }

        Log.Info("Role: " + role);

        //	Clients
        var client = Ini.GetProperty(P_CLIENT);
        var clients = GetClients(rolePP);
        if (clients is null || clients.Length == 0)
        {
            Log.Severe("No Clients for Role: " + role);
            return false;
        }

        KeyNamePair? clientPP = null;
        foreach (var pair in clients)
        {
            if (string.Equals(pair.Name, client, StringComparison.OrdinalIgnoreCase))
            {
                clientPP = pair;
                break;
            }
        }

        if (clientPP is null)
        {
            Log.Severe("Client invalid: " + client);
            foreach (var pair in clients)
            {
                Log.Info("Option: " + pair);
            }

            return false;
        }

        //	Organization
        var org = Ini.GetProperty(P_ORG);
        var orgs = GetOrgs(clientPP);
        if (orgs is null || orgs.Length == 0)
        {
            Log.Severe("No Orgs for Client: " + client);
            return false;
        }

        KeyNamePair? orgPP = null;
        foreach (var pair in orgs)
        {
            if (string.Equals(pair.Name, org, StringComparison.OrdinalIgnoreCase))
            {
                orgPP = pair;
                break;
            }
        }

        if (orgPP is null)
        {
            Log.Severe("Org invalid: " + org);
            foreach (var pair in orgs)
            {
                Log.Info("Option: " + pair);
            }

            return false;
        }

        var error = ValidateLogin(orgPP);
        if (error is not null && error.Length > 0)
        {
            return false;
        }

        //	Warehouse
        var wh = Ini.GetProperty(P_WAREHOUSE);
        var whs = GetWarehouses(orgPP);
        if (whs is null || whs.Length == 0)
        {
            Log.Severe("No Warehouses for Org: " + org);
            return false;
        }

        KeyNamePair? whPP = null;
        foreach (var pair in whs)
        {
            if (string.Equals(pair.Name, wh, StringComparison.OrdinalIgnoreCase))
            {
                whPP = pair;
                break;
            }
        }

        if (whPP is null)
        {
            Log.Severe("Warehouse invalid: " + wh);
            foreach (var pair in whs)
            {
                Log.Info("Option: " + pair);
            }

            return false;
        }

        //	Language
        var langName = Ini.GetProperty(Ini.P_LANGUAGE);
        var language = Language.GetLanguage(langName);
        Language.SetLoginLanguage(language);
        //	GAP: Env.verifyLanguage(m_ctx, language) is not ported (it only validates the language against
        //	AD_Language); the language is still set in the context, exactly as Java does after that call.
        SetContext(m_ctx, Env.LANGUAGE, language.GetAD_Language());
        var loc = language.GetLocale();
        //	Java: Locale.setDefault(loc)
        CultureInfo.DefaultThreadCurrentCulture = loc;
        CultureInfo.DefaultThreadCurrentUICulture = loc;
        Msg.GetMsg(m_ctx, "0");

        //	Preferences
        var printerName = Ini.GetProperty(P_PRINTER);
        loginDate ??= DateTime.Now;
        LoadPreferences(orgPP, whPP, loginDate, printerName);
        //
        Log.Info("complete");
        return true;
    }	//	batchLogin

    /// <summary>
    /// Batch Login with system date.
    /// </summary>
    /// <returns>True if logged in.</returns>
    public bool BatchLogin()
    {
        return BatchLogin(DateTime.Now);
    }	//	batchLogin

    /// <summary>
    /// Get SSO Principal.
    /// </summary>
    /// <returns>Principal.</returns>
    /// <remarks>
    /// Java returns <see langword="null"/>; <c>java.security.Principal</c> is mapped to <see cref="IPrincipal"/>.
    /// </remarks>
    public IPrincipal? GetPrincipal()
    {
        return null;
    }	//	getPrincipal

    /// <summary>Returns the authenticated user ID, or <see langword="null"/>.</summary>
    public int? GetAuthenticatedUserId() => AuthenticatedUserId;

    /**************************************************************************
     * 	Helper reproductions of the unported Env / MSystem / M_Element / MColumn members
     *************************************************************************/

    /// <summary>
    /// Set a context value (Java <c>Env.setContext(Properties, String, String)</c>).
    /// </summary>
    /// <remarks>
    /// Java removes the key when the value is null or empty, which is what the port does; the caller's context is an
    /// <see cref="IDictionary{TKey,TValue}"/> rather than a <c>Properties</c>.
    /// </remarks>
    private static void SetContext(IDictionary<string, object?>? ctx, string? context, string? value)
    {
        if (ctx is null || context is null)
        {
            return;
        }

        if (string.IsNullOrEmpty(value))
        {
            ctx.Remove(context);
        }
        else
        {
            ctx[context] = value;
        }
    }   //	setContext

    /// <summary>Set a context value from an <see cref="int"/> (Java <c>Env.setContext(Properties, String, int)</c>).</summary>
    private static void SetContext(IDictionary<string, object?>? ctx, string? context, int value)
    {
        if (ctx is null || context is null)
        {
            return;
        }

        ctx[context] = value.ToString(CultureInfo.InvariantCulture);
    }   //	setContext

    /// <summary>Set a context value from a <see cref="bool"/> (Java <c>Env.setContext(Properties, String, boolean)</c>).</summary>
    private static void SetContext(IDictionary<string, object?>? ctx, string? context, bool value)
        => SetContext(ctx, context, value ? "Y" : "N");   //	setContext

    /// <summary>
    /// Set a context value from a <see cref="DateTime"/> (Java <c>Env.setContext(Properties, String, Timestamp)</c>).
    /// </summary>
    /// <remarks>
    /// Java stores the value formatted with <c>DisplayType.getTimestampFormat_Default()</c> ("yyyy-MM-dd HH:mm:ss"), not
    /// the timestamp object, which is reproduced here.
    /// </remarks>
    private static void SetContext(IDictionary<string, object?>? ctx, string? context, DateTime value)
        => SetContext(ctx, context, DisplayType.GetTimestampFormat_Default().Format(value));   //	setContext

    /// <summary>Java <c>Env.setAutoCommit(Properties, boolean)</c>.</summary>
    private static void SetAutoCommit(IDictionary<string, object?>? ctx, bool autoCommit)
    {
        if (ctx is null)
        {
            return;
        }

        ctx["AutoCommit"] = autoCommit ? "Y" : "N";
    }   //	setAutoCommit

    /// <summary>Java <c>Env.setAutoNew(Properties, boolean)</c>.</summary>
    private static void SetAutoNew(IDictionary<string, object?>? ctx, bool autoNew)
    {
        if (ctx is null)
        {
            return;
        }

        ctx["AutoNew"] = autoNew ? "Y" : "N";
    }   //	setAutoNew

    /// <summary>
    /// Replaces global or window <c>@tag@</c> context variables in <paramref name="value"/> (Java
    /// <c>Env.parseContext(ctx, windowNo, value, onlyWindow)</c> with <c>ignoreUnparsable = false</c>, the only variant
    /// used here).
    /// </summary>
    private static string ParseContext(IDictionary<string, object?> ctx, int windowNo, string? value, bool onlyWindow)
    {
        if (value is null || value.Length == 0)
        {
            return "";
        }

        //jobriant
        var instances = value.Length - value.Replace("@", "", StringComparison.Ordinal).Length;
        if (instances > 0 && instances % 2 != 0)
        { //odd - could be an email address
            return value;
        }

        var inStr = value;
        var outStr = new StringBuilder();

        var i = inStr.IndexOf('@');
        while (i != -1)
        {
            outStr.Append(inStr[..i]); // up to @
            inStr = inStr[(i + 1)..]; // from first @

            var j = inStr.IndexOf('@'); // next @
            if (j < 0)
            {
                Log.Severe("No second tag: " + inStr);
                return ""; //	no second tag
            }

            var token = inStr[..j];

            var ctxInfo = Env.GetContext(ctx, windowNo, token, onlyWindow); // get context
            if (ctxInfo.Length == 0 && (token.StartsWith('#') || token.StartsWith('$')))
            {
                ctxInfo = Env.GetContext(ctx, token); // get global context
            }

            if (ctxInfo.Length == 0)
            {
                Log.Config("No Context Win=" + windowNo + " for: " + token);
                return ""; //	token not found (Java's ignoreUnparsable = false)
            }

            outStr.Append(ctxInfo); // replace context with Context
            inStr = inStr[(j + 1)..]; // from second @
            i = inStr.IndexOf('@');
        }

        outStr.Append(inStr); // add the rest of the string

        return outStr.ToString();
    } //	parseContext

    /// <summary>
    /// Java's <c>DB.setParameter</c> binds a boolean parameter as <c>"Y"</c>/<c>"N"</c>; the port passes that string
    /// because the C# binder would send a native boolean.
    /// </summary>
    private static string FlagText(bool value) => value ? "Y" : "N";

    /// <summary>Reproduction of <c>MSystem.isSwingRememberUserAllowed()</c> (MSystem is not ported).</summary>
    private static bool IsSwingRememberUserAllowed()
    {
        var ca = MSysConfig.GetValue("SWING_LOGIN_ALLOW_REMEMBER_ME", "P");
        return string.Equals(ca, "U", StringComparison.OrdinalIgnoreCase)
               || string.Equals(ca, "P", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Reproduction of <c>MSystem.isSwingRememberPasswordAllowed()</c> (MSystem is not ported).</summary>
    private static bool IsSwingRememberPasswordAllowed()
    {
        var ca = MSysConfig.GetValue("SWING_LOGIN_ALLOW_REMEMBER_ME", "P");
        return string.Equals(ca, "P", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Reproduction of <c>MSystem.isLDAP()</c> for the first <c>AD_System</c> row (MSystem is not ported).</summary>
    private static bool IsLdapConfigured(int systemId)
    {
        const string hostSql = "SELECT LDAPHost FROM AD_System WHERE AD_System_ID = ?";
        var host = DB.GetSQLValueStringEx(null, hostSql, systemId);
        if (host is null || host.Length == 0)
        {
            return false;
        }

        const string domainSql = "SELECT LDAPDomain FROM AD_System WHERE AD_System_ID = ?";
        var domain = DB.GetSQLValueStringEx(null, domainSql, systemId);
        return domain is not null && domain.Length > 0;
    }	//	isLDAP

    /// <summary>Reproduction of <c>M_Element.get(ctx, columnName) != null</c> for the AD_User login column.</summary>
    private static bool IsLoginUserColumnPresent()
    {
        const string sql = "SELECT ColumnName FROM AD_Element WHERE UPPER(ColumnName)=?";
        var columnName = I_AD_User.COLUMNNAME_IsLoginUser.ToUpperInvariant();
        return DB.GetSQLValueStringEx(null, sql, columnName) is not null;
    }	//	get

    /// <summary>Reproduction of <c>MColumn.isEncrypted(int)</c> (only the instance property is ported).</summary>
    private static bool IsEncryptedColumn(int columnId)
    {
        const string sql = "SELECT IsEncrypted FROM AD_Column WHERE AD_Column_ID = ?";
        return string.Equals(DB.GetSQLValueStringEx(null, sql, columnId), "Y", StringComparison.Ordinal);
    }	//	isEncrypted
}	//	Login
