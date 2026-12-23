using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Db.Core;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// System Record (just one).
/// Port of <c>org.compiere.model.MSystem</c> (518 lines), Java package <c>org.compiere.model</c>
/// → C# namespace <see cref="Compiere.Model"/>. Extends the generated <see cref="X_AD_System"/> row.
/// </summary>
/// <remarks>
/// <para><b>Covered Java members</b>: <c>get</c> (61-82), the four constructors (87-121), <c>isLDAP()</c>
/// (123-135), <c>isLDAP(user,pwd)</c> (137-146), <c>getDBAddress</c> (148-158), <c>getStatisticsInfo</c>
/// (160-193), <c>getProfileInfo</c> (195-231), <c>beforeSave</c> (233-271), <c>toString</c> (284-294),
/// <c>isValid</c> (297-319), <c>isPDFLicense</c> (321-329), <c>setInfo</c> (332-357), <c>setInternalUsers</c>
/// (359-371), <c>setDBInfo</c> (373-413), <c>getDBInfoSQL</c> (415-429), the remember-me switches (477-507).</para>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><description><b>Properties → <see cref="IDictionary{TKey,TValue}"/></b>: <c>java.util.Properties ctx</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?,
/// <c>new Properties()</c> → a new <see cref="Dictionary{TKey,TValue}"/>.</description></item>
/// <item><description><b>Result set ctor</b>: <c>java.sql.ResultSet</c> → <see cref="DbDataReader"/> (the generated
/// <see cref="X_AD_System"/> ctor takes the reader).</description></item>
/// <item><description><b>Query</b>: <c>Query.firstOnly()</c> is <see cref="Query.First{T}"/>; the ported
/// <c>Query</c> has no "more than one row" check, so the first ordered row is returned instead of throwing.</description></item>
/// <item><description><b>Generated accessors</b>: the C# generator emits some columns as getter-only properties
/// (<c>Info</c>, <c>ProfileInfo</c>, <c>StatisticsInfo</c>, <c>SupportUnits</c>), where Java has generated
/// <c>set…</c> methods. Those writes are made with the protected <c>PO.Set_Value</c> on this instance (the same call
/// the C# generated setters make); <c>setInfo(String)</c> is kept as the public overload <see cref="SetInfo(string)"/>.
/// Y/N flags stay text: Java's <c>setIsAutoErrorReport(true)</c> → <c>IsAutoErrorReport = "Y"</c>.</description></item>
/// <item><description><b>save()</b>: omitted. Java overrides <c>PO.save()</c> to run <c>beforeSave(false)</c> and then
/// the private <c>saveUpdate()</c>; the ported <see cref="PO.Save"/> already runs <c>BeforeSave</c> followed by
/// <c>SaveNew</c>/<c>SaveUpdate</c>, and <c>SaveUpdate</c> is private, so a second override could only duplicate it.
/// <c>saveEx()</c> is the ported <see cref="PO.SaveEx()"/>.</description></item>
/// <item><description><b>Exception types</b>: <c>org.adempiere.exceptions.AdempiereException</c> →
/// <see cref="AdempiereException"/>; <c>org.adempiere.exceptions.DBException</c> → <see cref="DBException"/>
/// (thrown from the JDBC catch). <c>e.getLocalizedMessage()</c> → <see cref="GetLocalizedMessage"/> below, which uses
/// <see cref="AdempiereException.GetLocalizedMessage"/> for that type and <see cref="Exception.Message"/> otherwise
/// (exactly Java's override behaviour).</description></item>
/// <item><description><b>JDBC</b>: <c>DB.prepareStatement</c>/<c>ResultSet</c> → <c>DB.PrepareStatement(sql, null,
/// null)</c>/<see cref="DbDataReader"/> with <see cref="JdbcRead"/>'s accessors; <c>DB.getSQLValueString</c> →
/// <see cref="DB.GetSQLValueStringEx"/>; <c>DB.getSQLValue</c> → <see cref="DB.GetSQLValue"/>.
/// <c>SQLException</c> → <see cref="DbException"/> (the provider exception ADO.NET surfaces).</description></item>
/// <item><description><b>DB.TO_CHAR</b>: not part of the ported <see cref="DB"/> slice; <see cref="ToChar"/>
/// reproduces it (same parameter guard, then <c>Database.TO_CHAR</c> through
/// <see cref="CConnection.Get"/>'s database, which the ported <see cref="AdempiereDatabase"/> interface declares).
/// <c>Env.getAD_Language(Env.getCtx())</c> and <c>DisplayType.Number</c> are ported unchanged.</description></item>
/// <item><description><b>CConnection</b>: <c>CConnection.get().getConnectionURL()</c> →
/// <see cref="CConnection.Get"/>().<c>GetConnectionURL()</c>; <c>getDatabase().getName()</c> →
/// <c>GetDatabase()!.GetName()</c>; <c>Database.DB_ORACLE</c> is the ported constant.</description></item>
/// <item><description><b>Runtime / JMX</b>: <c>Runtime.availableProcessors()</c> →
/// <see cref="Environment.ProcessorCount"/>; <c>toLowerCase()</c> → <c>ToLowerInvariant()</c> (culture-independent,
/// where Java used the default locale).</description></item>
/// <item><description><b>info()</b>: omitted. Every statement in its body is commented out in Java (the
/// <c>RuntimeMXBean</c>/<c>MemoryPoolMXBean</c>/<c>MemoryMXBean</c>/<c>ThreadMXBean</c> probes only feed commented
/// <c>log.fine</c> calls), the name would hide the inherited <c>Info</c> column property, and there is no JMX port to
/// wire in. It has no observable behaviour.</description></item>
/// <item><description><b>JNDI-free</b>: <c>LDAP.validate</c> is the ported <see cref="LDAP.Validate"/>, which takes
/// non-nullable strings and treats an empty value as unauthenticated; the possibly-null
/// <c>LDAPHost</c>/<c>LDAPDomain</c> are therefore passed as <c>""</c> (Java would append the literal
/// <c>"null"</c> and fail the lookup, i.e. also return false).</description></item>
/// <item><description><b>main(String[])</b> and <c>serialVersionUID</c> are omitted (console harness / no .NET
/// counterpart).</description></item>
/// </list>
/// <para><b>Call sites that can be rebased onto this class</b> (they currently read <c>AD_System</c> directly):
/// <c>Compiere/Util/Login.cs</c> (<c>MSystem.get(ctx).isLDAP()</c>, remember-me switches, <c>isLDAP(user,pwd)</c>),
/// <c>Compiere/Util/CLogErrorBuffer.cs</c> (<c>isAutoErrorReport</c>), <c>Compiere/Model/Stage6/MIssue.cs</c>
/// (<c>isAutoErrorReport</c>/<c>isAllowStatistics</c>/system info), <c>Compiere/Model/Stage5/ModelValidationEngine.cs</c>
/// and <c>Compiere/Process/Next/ReplicationLocal.cs</c>.</para>
/// </remarks>
public class MSystem : X_AD_System
{
    /// <summary>
    /// Load System Record (Java <c>get</c>).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <returns>System, or <see langword="null"/> when no <c>AD_System</c> row exists.</returns>
    public static MSystem? Get(IDictionary<string, object?> ctx)
    {
        if (s_system is not null)
        {
            return s_system;
        }

        //
        s_system = new Query(ctx, Table_Name, null, null)
            .SetOrderBy(COLUMNNAME_AD_System_ID)
            .First<MSystem>();
        if (s_system is null)
        {
            return null;
        }

        //
        if (!Ini.IsClient() && s_system.SetInfo())
        {
            s_system.SaveEx();
        }

        return s_system;
    }	//	get

    /// <summary>System - cached (Java <c>s_system</c>).</summary>
    private static MSystem? s_system;

    /// <summary>Logger (Java <c>X_*</c>/<c>PO</c> derived <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MSystem));

    /**************************************************************************
     * 	Default Constructor (Java <c>MSystem(Properties, int ignored, String)</c>)
     *	@param ctx context
     *	@param ignored id
     *	@param mtrxName transaction
     *************************************************************************/
    /// <summary>Default Constructor (Java <c>MSystem(Properties, int, String)</c>).</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="ignored">Ignored id.</param>
    /// <param name="mtrxName">Transaction.</param>
    public MSystem(IDictionary<string, object?> ctx, int ignored, string? mtrxName)
        : base(ctx, 0, mtrxName)
    {
        string? trxName = null;
        Load(trxName);	//	load ID=0
        if (s_system is null)
        {
            s_system = this;
        }
    }	//	MSystem

    /// <summary>
    /// Load Constructor (Java <c>MSystem(Properties, ResultSet, String)</c>).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="rs">Result set.</param>
    /// <param name="trxName">Transaction.</param>
    public MSystem(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
        if (s_system is null)
        {
            s_system = this;
        }
    }	//	MSystem

    /// <summary>
    /// Constructor (Java <c>MSystem()</c>).
    /// </summary>
    public MSystem()
        : this(new Dictionary<string, object?>(), 0, null)
    {
    }	//	MSystem

    /// <summary>
    /// Is LDAP Authentification defined (Java <c>isLDAP</c>).
    /// </summary>
    /// <returns><see langword="true"/> if ldap defined.</returns>
    public bool IsLDAP()
    {
        var host = LDAPHost;
        if (host is null || host.Length == 0)
        {
            return false;
        }

        var domain = LDAPDomain;
        return domain is not null
               && domain.Length > 0;
    }	//	isLDAP

    /// <summary>
    /// LDAP Authentification (Java <c>isLDAP(String, String)</c>). Assumes that LDAP is defined.
    /// </summary>
    /// <param name="userName">User name.</param>
    /// <param name="password">Password.</param>
    /// <returns><see langword="true"/> if ldap authenticated.</returns>
    public bool IsLDAP(string? userName, string? password)
    {
        return LDAP.Validate(LDAPHost ?? "", LDAPDomain ?? "", userName ?? "", password ?? "");
    }	//	isLDAP

    /// <summary>
    /// Get DB Address (Java <c>getDBAddress</c>).
    /// </summary>
    /// <returns>Address.</returns>
    public string GetDBAddress()
    {
        var s = DBAddress;
        if (s is null || s.Length == 0)
        {
            s = CConnection.Get().GetConnectionURL();
        }

        return s;
    }	//	getDBAddress

    /// <summary>
    /// Get Statistics Info (Java <c>getStatisticsInfo</c>).
    /// </summary>
    /// <remarks>
    /// Java switches to a <c>CONCAT(...)</c> statement on MySQL; MySQL/MariaDB were dropped at the user's request (Java
    /// supports them), so only the Oracle/PostgreSQL <c>||</c> concatenation remains and the result is unchanged for
    /// both supported databases.
    /// </remarks>
    /// <param name="recalc">Recalculate.</param>
    /// <returns>Statistics.</returns>
    public string? GetStatisticsInfo(bool recalc)
    {
        var s = StatisticsInfo;
        if (s is null || recalc)
        {
            var sql = "SELECT 'C'||(SELECT " + ToChar("COUNT(*)", DisplayType.Number, Env.GetAD_Language(Env.GetCtx())) + " FROM AD_Client)"
                      + "||'U'|| (SELECT " + ToChar("COUNT(*)", DisplayType.Number, Env.GetAD_Language(Env.GetCtx())) + " FROM AD_User)"
                      + "||'B'|| (SELECT " + ToChar("COUNT(*)", DisplayType.Number, Env.GetAD_Language(Env.GetCtx())) + " FROM C_BPartner)"
                      + "||'P'|| (SELECT " + ToChar("COUNT(*)", DisplayType.Number, Env.GetAD_Language(Env.GetCtx())) + " FROM M_Product)"
                      + "||'I'|| (SELECT " + ToChar("COUNT(*)", DisplayType.Number, Env.GetAD_Language(Env.GetCtx())) + " FROM C_Invoice)"
                      + "||'L'|| (SELECT " + ToChar("COUNT(*)", DisplayType.Number, Env.GetAD_Language(Env.GetCtx())) + " FROM C_InvoiceLine)"
                      + "||'M'|| (SELECT " + ToChar("COUNT(*)", DisplayType.Number, Env.GetAD_Language(Env.GetCtx())) + " FROM M_Transaction)"
                      + " FROM AD_System";

            s = DB.GetSQLValueStringEx(null, sql);
        }

        return s;
    }	//	getStatisticsInfo

    /// <summary>
    /// Get Profile Info (Java <c>getProfileInfo</c>).
    /// </summary>
    /// <param name="recalc">Recalculate.</param>
    /// <returns>Profile.</returns>
    public string? GetProfileInfo(bool recalc)
    {
        var s = ProfileInfo;
        if (s is null || recalc)
        {
            const string Sql = "SELECT Value FROM AD_Client "
                               + " WHERE IsActive='Y' ORDER BY AD_Client_ID DESC";
            var sb = new StringBuilder();
            try
            {
                using var pstmt = DB.PrepareStatement(Sql, null, null);
                using var rs = pstmt.ExecuteReader();
                while (rs.Read())
                {
                    sb.Append(JdbcRead.GetString(rs, 0)).Append('|');
                }
            }
            catch (DbException e)
            {
                throw new DBException(e, Sql);
            }

            s = sb.ToString();
        }

        return s;
    }	//	getProfileInfo

    /// <summary>
    /// Before Save (Java <c>beforeSave</c>).
    /// </summary>
    /// <param name="newRecord">New.</param>
    /// <returns>true/false.</returns>
    protected override bool BeforeSave(bool newRecord)
    {
        //	Mandatory Values
        if (Get_Value(COLUMNNAME_IsAutoErrorReport) is null)
        {
            IsAutoErrorReport = "Y";
        }

        //
        var userChange = Ini.IsClient() &&
                         (Is_ValueChanged(COLUMNNAME_Name)
                          || Is_ValueChanged(COLUMNNAME_UserName)
                          || Is_ValueChanged(COLUMNNAME_Password)
                          || Is_ValueChanged(COLUMNNAME_LDAPHost)
                          || Is_ValueChanged(COLUMNNAME_LDAPDomain)
                          || Is_ValueChanged(COLUMNNAME_CustomPrefix)
                         );
        if (userChange)
        {
            var name = Name;
            if (name is null || name.Equals("?") || name.Length < 2)
            {
                throw new AdempiereException("Define a unique System name (e.g. Company name) not " + name);
            }

            var userName = UserName;
            if (userName is null || userName.Equals("?") || userName.Length < 2)
            {
                throw new AdempiereException("Use the same EMail address as in the Adempiere Web Store");
            }

            var password = Password;
            if (password is null || password.Equals("?") || password.Length < 2)
            {
                throw new AdempiereException("Use the same Password as in the Adempiere Web Store");
            }
        }

        //
        SetInfo();
        return true;
    }	//	beforeSave

    /// <summary>
    /// String Representation (Java <c>toString</c>).
    /// </summary>
    /// <returns>Info.</returns>
    public override string ToString()
        => "MSystem[" + Name
           + ",User=" + UserName
           + ",ReleaseNo=" + ReleaseNo
           + "]";

    /**************************************************************************
     * 	Check validity (Java <c>isValid</c>)
     *************************************************************************/

    /// <summary>
    /// Check validity (Java <c>isValid</c>).
    /// </summary>
    /// <returns><see langword="true"/> if valid.</returns>
    public bool IsValid()
    {
        var name = Name;
        if (name is null || name.Length < 2)
        {
            Log.Log(LogLevel.Warning, "Name not valid: " + name);
            return false;
        }

        var password = Password;
        if (password is null || password.Length < 2)
        {
            Log.Log(LogLevel.Warning, "Password not valid: " + password);
            return false;
        }

        var info = Info;
        if (info is null || info.Length < 2)
        {
            Log.Log(LogLevel.Warning, "Need to run Migration once");
            return false;
        }

        return true;
    }	//	isValid

    /// <summary>
    /// Is there a PDF License (Java <c>isPDFLicense</c>).
    /// </summary>
    /// <returns><see langword="true"/> if there is a PDF License.</returns>
    public bool IsPDFLicense()
    {
        var key = Summary;
        return key is not null && key.Length > 25;
    }	//	isPDFLicense

    /**************************************************************************
     * 	Set/Derive Info if more then a day old (Java <c>setInfo</c>)
     *************************************************************************/

    /// <summary>
    /// Set/Derive Info if more then a day old (Java <c>setInfo</c>).
    /// </summary>
    /// <returns><see langword="true"/> if set.</returns>
    public bool SetInfo()
    {
        if (TimeUtil.GetDay(Updated) >= TimeUtil.GetDay((DateTime?)null))
        {
            return false;
        }

        try
        {
            SetDBInfo();
            SetInternalUsers();
            if (IsAllowStatistics == "Y")
            {
                Set_Value(COLUMNNAME_StatisticsInfo, GetStatisticsInfo(true));
                Set_Value(COLUMNNAME_ProfileInfo, GetProfileInfo(true));
            }
        }
        catch (Exception e)
        {
            Set_Value(COLUMNNAME_SupportUnits, 9999);
            SetInfo(GetLocalizedMessage(e));
            Log.Log(LogLevel.Severe, "", e);
        }

        return true;
    }	//	setInfo

    /// <summary>
    /// Sets the <c>Info</c> column (Java's generated <c>setInfo(String)</c>; the C# generated <c>Info</c> property is
    /// getter-only).
    /// </summary>
    /// <param name="info">Info.</param>
    public void SetInfo(string? info)
    {
        Set_Value(COLUMNNAME_Info, info);
    }

    /// <summary>
    /// Set Internal User Count (Java <c>setInternalUsers</c>).
    /// </summary>
    private void SetInternalUsers()
    {
        const string Sql = "SELECT COUNT(DISTINCT (u.AD_User_ID)) AS iu "
                           + "FROM AD_User u"
                           + " INNER JOIN AD_User_Roles ur ON (u.AD_User_ID=ur.AD_User_ID) "
                           + "WHERE u.AD_Client_ID<>11"			//	no Demo
                           + " AND u.AD_User_ID NOT IN (0,100)";	//	no System/SuperUser
        var internalUsers = DB.GetSQLValue(null, Sql);
        Set_Value(COLUMNNAME_SupportUnits, internalUsers);
    }	//	setInternalUsers

    /// <summary>
    /// Set DB Info (Java <c>setDBInfo</c>).
    /// </summary>
    private void SetDBInfo()
    {
        var dbAddress = CConnection.Get().GetConnectionURL();
        DBAddress = dbAddress.ToLowerInvariant();
        //
        if (!Ini.IsClient())
        {
            NoProcessors = Environment.ProcessorCount;
        }

        //
        string? dbName = null;
        //	The database type and the SQL are resolved before the try so the typed catch can name the SQL; Java assigns
        //	them inside it, where only SQLException is caught and neither call throws that.
        var dbType = CConnection.Get().GetDatabase()!.GetName();
        var sql = GetDBInfoSQL(dbType);
        try
        {
            using var pstmt = DB.PrepareStatement(sql, null, null);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                //	dbAddress = rs.getString(1);
                dbName = JdbcRead.GetString(rs, 1);
                DBInstance = dbName!.ToLowerInvariant();
            }
        }
        catch (DbException e)
        {
            throw new DBException(e, sql);
        }
    }	//	setDBInfo

    /// <summary>
    /// Get DB Info SQL (Java <c>getDBInfoSQL</c>).
    /// </summary>
    /// <param name="dbType">Database type.</param>
    /// <returns>SQL.</returns>
    public static string GetDBInfoSQL(string? dbType)
    {
        if (Database.DB_ORACLE.Equals(dbType))
        {
            return "SELECT SYS_CONTEXT('USERENV','HOST') || '/' || SYS_CONTEXT('USERENV','IP_ADDRESS') AS DBAddress,"
                   + "	SYS_CONTEXT('USERENV','CURRENT_USER') || '.' || SYS_CONTEXT('USERENV','DB_NAME')"
                   + " || '.' || SYS_CONTEXT('USERENV','DB_DOMAIN') AS DBName "
                   + "FROM DUAL";
        }

        //
        return "SELECT NULL,NULL FROM AD_System WHERE AD_System_ID=-1";
    }	//	getDBInfoSQL

    /*
     * Allow remember me feature
     * ZK_LOGIN_ALLOW_REMEMBER_ME and SWING_ALLOW_REMEMBER_ME parameter allow the next values
     *   U - Allow remember the username (default for zk)
     *   P - Allow remember the username and password (default for swing)
     *   N - None
     */

    /// <summary>Remember me - user (Java <c>SYSTEM_ALLOW_REMEMBER_USER</c>).</summary>
    private const string SYSTEM_ALLOW_REMEMBER_USER = "U";

    /// <summary>Remember me - password (Java <c>SYSTEM_ALLOW_REMEMBER_PASSWORD</c>).</summary>
    private const string SYSTEM_ALLOW_REMEMBER_PASSWORD = "P";

    /// <summary>
    /// Boolean representing if ZK remember-user feature is allowed (Java <c>isZKRememberUserAllowed</c>).
    /// </summary>
    /// <returns>true when allowed.</returns>
    public static bool IsZKRememberUserAllowed()
    {
        var ca = MSysConfig.GetValue("ZK_LOGIN_ALLOW_REMEMBER_ME", SYSTEM_ALLOW_REMEMBER_USER);
        return (string.Equals(ca, SYSTEM_ALLOW_REMEMBER_USER, StringComparison.OrdinalIgnoreCase)
                || string.Equals(ca, SYSTEM_ALLOW_REMEMBER_PASSWORD, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Boolean representing if ZK remember-password feature is allowed (Java <c>isZKRememberPasswordAllowed</c>).
    /// </summary>
    /// <returns>true when allowed.</returns>
    public static bool IsZKRememberPasswordAllowed()
    {
        var ca = MSysConfig.GetValue("ZK_LOGIN_ALLOW_REMEMBER_ME", SYSTEM_ALLOW_REMEMBER_USER);
        return (string.Equals(ca, SYSTEM_ALLOW_REMEMBER_PASSWORD, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Boolean representing if Swing remember-user feature is allowed (Java <c>isSwingRememberUserAllowed</c>).
    /// </summary>
    /// <returns>true when allowed.</returns>
    public static bool IsSwingRememberUserAllowed()
    {
        var ca = MSysConfig.GetValue("SWING_LOGIN_ALLOW_REMEMBER_ME", SYSTEM_ALLOW_REMEMBER_PASSWORD);
        return (string.Equals(ca, SYSTEM_ALLOW_REMEMBER_USER, StringComparison.OrdinalIgnoreCase)
                || string.Equals(ca, SYSTEM_ALLOW_REMEMBER_PASSWORD, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Boolean representing if Swing remember-password feature is allowed (Java <c>isSwingRememberPasswordAllowed</c>).
    /// </summary>
    /// <returns>true when allowed.</returns>
    public static bool IsSwingRememberPasswordAllowed()
    {
        var ca = MSysConfig.GetValue("SWING_LOGIN_ALLOW_REMEMBER_ME", SYSTEM_ALLOW_REMEMBER_PASSWORD);
        return (string.Equals(ca, SYSTEM_ALLOW_REMEMBER_PASSWORD, StringComparison.OrdinalIgnoreCase));
    }

    /**************************************************************************
     *  Helpers
     *************************************************************************/

    /// <summary>
    /// Reproduces the unported <c>DB.TO_CHAR(columnName, displayType, AD_Language)</c> (Java throws
    /// <c>IllegalArgumentException</c> when a required parameter is missing, then delegates to the database).
    /// </summary>
    /// <param name="columnName">Column name.</param>
    /// <param name="displayType">Display type.</param>
    /// <param name="adLanguage">Language.</param>
    /// <returns>The <c>TO_CHAR</c> expression.</returns>
    private static string ToChar(string? columnName, int displayType, string? adLanguage)
    {
        if (columnName is null || adLanguage is null || columnName.Length == 0)
        {
            throw new ArgumentException("Required parameter missing");
        }

        //	Java: DB.TO_CHAR -> s_cc.getDatabase().TO_CHAR (an NPE when no connection is configured).
        return CConnection.Get().GetDatabase()!.TO_CHAR(columnName, displayType, adLanguage);
    }

    /// <summary>Java <c>e.getLocalizedMessage()</c> (for the ported exception types).</summary>
    /// <param name="e">Exception.</param>
    /// <returns>The localized message, or <see cref="Exception.Message"/>.</returns>
    private static string? GetLocalizedMessage(Exception e)
        => e is AdempiereException adempiereException
            ? adempiereException.GetLocalizedMessage()
            : e.Message;
}
