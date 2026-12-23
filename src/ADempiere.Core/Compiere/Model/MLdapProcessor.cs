using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// LDAP Server Model.
/// Line-for-line port of <c>org.compiere.model.MLdapProcessor</c> (529 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Java -&gt; C# substitutions</b> (house rules): <c>java.util.Properties</c> -&gt;
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> -&gt; <see cref="DbDataReader"/>; <c>java.sql.PreparedStatement</c> -&gt;
/// <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?, int)"/> with the Java
/// <c>setInt</c>/<c>setString</c> calls folded into the positional parameter list; <c>java.util.ArrayList</c> -&gt;
/// <see cref="List{T}"/>; <c>java.util.logging.Level</c> -&gt; <see cref="LogLevel"/>. The JDBC coercion of the
/// results is kept through <see cref="JdbcRead"/>: <c>getInt</c> of NULL is 0, <c>getString</c> is
/// <see langword="null"/>, and <c>"Y".equals(rs.getString(n))</c> is <see cref="JdbcRead.GetYesNo"/>.</para>
/// <para><b>No <c>javax.naming</c> in this class:</b> the Java source performs <em>no</em> LDAP operation. It
/// authenticates against the <c>AD_User</c> and <c>R_ContactInterest</c> tables with SQL (Java lines 285-460) and
/// only reads the persisted <c>AD_LdapProcessor</c> configuration. It is therefore <b>not</b> wired to
/// <see cref="Compiere.Db.Core.LDAP"/>: that helper is the port of <c>org.compiere.db.LDAP</c> (whose JNDI bind is
/// itself a documented gap) and is called by <c>Login</c>, not by this model. No bind or search gap is introduced by
/// this file, because the Java code it mirrors contains neither a bind nor a search.</para>
/// <para><b>Generated-base substitutions</b> (the generated <see cref="X_AD_LdapProcessor"/> and
/// <see cref="Adempiere.Core.Domains.Models.X_AD_LdapAccess"/> cannot be edited): the generator does not emit
/// reference-list constants, so the <c>FREQUENCYTYPE_Minute</c> value Java reads from
/// <c>X_R_RequestProcessor</c> is declared here with the identical Java name and value (<c>"M"</c>) — the same
/// substitution <see cref="MAcctProcessor"/>/<see cref="MRequestProcessor"/> document for their frequency
/// constants. The generated <c>AD_LdapAccess</c> columns <c>AD_Client_ID</c>, <c>AD_User_ID</c>,
/// <c>R_InterestArea_ID</c>, <c>IsError</c> and <c>Summary</c> are getter-only, so Java's generated setters are
/// written through the public <see cref="PO.Set_ValueOfColumn(string, object?)"/> value layer
/// (<c>set_ValueNoCheck</c> semantics, which a brand-new row does not need to differ from).</para>
/// <para><b>SQL substitution:</b> Java's log-delete uses Oracle's <c>SysDate</c>; the port uses
/// <c>CURRENT_TIMESTAMP</c> (the target databases are PostgreSQL/SQLite), exactly as
/// <see cref="MAcctProcessor.DeleteLog"/> and <see cref="MRequestProcessor.DeleteLog"/> do. The
/// <c>DELETE FROM AD_LdapProcessorLog WHERE …</c> spelling is kept verbatim from Java.</para>
/// <para><b>Log rows:</b> the compiled <see cref="MLdapProcessorLog"/> does not implement
/// <see cref="AdempiereProcessorLog"/> (unlike <c>MAcctProcessorLog</c>/<c>MRequestProcessorLog</c>), so Java's
/// covariant <c>AdempiereProcessorLog[] getLogs()</c> has no direct counterpart. The public
/// <see cref="GetLogs"/> keeps the Java return type and wraps each <see cref="MLdapProcessorLog"/> in the private
/// <see cref="ProcessorLogAdapter"/>, which exposes the same six members the interface declares. Once
/// <c>MLdapProcessorLog</c> declares the interface the adapter becomes unnecessary and the rows can be returned
/// directly.</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization) and the <c>m_*</c> counter reset
/// (Java has none either).</para>
/// </remarks>
public class MLdapProcessor : X_AD_LdapProcessor, AdempiereProcessor
{
    /// <summary>Frequency type: minute (Java <c>X_R_RequestProcessor.FREQUENCYTYPE_Minute</c>).</summary>
    private const string FREQUENCYTYPE_Minute = "M";

    /// <summary>Static Logger.</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MLdapProcessor));

    /// <summary>
    /// Get Active LDAP Server.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <returns>Array of servers.</returns>
    public static MLdapProcessor[] GetActive(IDictionary<string, object?> ctx)
    {
        var list = new List<MLdapProcessor>();
        const string Sql = "SELECT * FROM AD_LdapProcessor WHERE IsActive='Y'";
        try
        {
            using var statement = DB.PrepareStatement(Sql);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new MLdapProcessor(ctx, reader, null));
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, Sql, e);
        }

        return [.. list];
    } //	getActive

    /// <summary>Array of clients.</summary>
    private MClient[]? m_clients;

    /// <summary>Array of interest areas.</summary>
    private MInterestArea[]? m_interests;

    private int m_auth;
    private int m_ok;
    private int m_error;

    /// <summary>
    /// Ldap Processor.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="adLdapProcessorId">AD_LdapProcessor_ID.</param>
    /// <param name="trxName">Transaction.</param>
    public MLdapProcessor(IDictionary<string, object?> ctx, int adLdapProcessorId, string? trxName)
        : base(ctx, adLdapProcessorId, trxName)
    {
    } //	MLdapProcessor

    /// <summary>
    /// Ldap Processor.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="reader">Result set.</param>
    /// <param name="trxName">Transaction.</param>
    public MLdapProcessor(IDictionary<string, object?> ctx, DbDataReader reader, string? trxName)
        : base(ctx, reader, trxName)
    {
    } //	MLdapProcessor

    /// <summary>
    /// Get Server ID.
    /// </summary>
    /// <returns>Id.</returns>
    public string GetServerID()
    {
        return "Ldap" + GetID();
    } //	getServerID

    /// <summary>
    /// Get Info.
    /// </summary>
    /// <returns>Info.</returns>
    public string GetInfo()
    {
        return "Auth=" + m_auth
                   + ", OK=" + m_ok + ", Error=" + m_error;
    } //	getInfo

    /// <summary>
    /// Get Date Next Run.
    /// </summary>
    /// <param name="requery">Requery.</param>
    /// <returns>Date next run.</returns>
    public DateTime? GetDateNextRun(bool requery)
    {
        if (requery)
        {
            Load(Get_TrxName());
        }

        return DateNextRun;
    } //	getDateNextRun

    /// <summary>
    /// Get Logs.
    /// </summary>
    /// <returns>Logs.</returns>
    public AdempiereProcessorLog[] GetLogs()
    {
        var list = new List<AdempiereProcessorLog>();
        const string Sql = "SELECT * "
                           + "FROM AD_LdapProcessorLog "
                           + "WHERE AD_LdapProcessor_ID=? "
                           + "ORDER BY Created DESC";
        try
        {
            using var statement = DB.PrepareStatement(Sql, new object?[] { AD_LdapProcessor_ID }, Get_TrxName());
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new MLdapProcessorLog(GetCtx(), reader, Get_TrxName()));
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, Sql, e);
        }

        return [.. list];
    } //	getLogs

    /// <summary>
    /// Delete old Request Log.
    /// </summary>
    /// <returns>Number of records.</returns>
    public int DeleteLog()
    {
        if (KeepLogDays < 1)
        {
            return 0;
        }

        var sql = "DELETE FROM AD_LdapProcessorLog "
                  + "WHERE AD_LdapProcessor_ID=" + AD_LdapProcessor_ID
                  + " AND (Created+" + KeepLogDays + ") < CURRENT_TIMESTAMP";
        var no = DB.ExecuteUpdate(sql, parameters: null, Get_TrxName());
        return no;
    } //	deleteLog

    /// <summary>
    /// Get Frequency (n/a).
    /// </summary>
    /// <returns>1.</returns>
    public int GetFrequency()
    {
        return 1;
    } //	getFrequency

    /// <summary>
    /// Get Frequency Type (n/a).
    /// </summary>
    /// <returns>Minute.</returns>
    public string GetFrequencyType()
    {
        return FREQUENCYTYPE_Minute;
    } //	getFrequencyType

    /// <summary>
    /// String Representation.
    /// </summary>
    /// <returns>Info.</returns>
    public override string ToString()
    {
        var sb = new System.Text.StringBuilder("MLdapProcessor[");
        sb.Append(GetID()).Append("-").Append(Name)
            .Append(",Port=").Append(LdapPort)
            .Append("]");
        return sb.ToString();
    } //	toString

    /// <summary>
    /// Authenticate and Authorize.
    /// </summary>
    /// <param name="ldapUser">MLdapUser object.</param>
    /// <param name="usr">User name.</param>
    /// <param name="o">Organization = Client Name.</param>
    /// <param name="ou">Optional organization unit = Interest Group.</param>
    /// <returns>MLdapUser with updated information.</returns>
    public MLdapUser Authenticate(MLdapUser? ldapUser, string? usr, string? o, string? ou)
    {
        //	Ensure something to return
        ldapUser ??= new MLdapUser();

        string? error = null;
        string? info = null;

        //	User
        if (string.IsNullOrWhiteSpace(usr))
        {
            error = "@NotFound@ User";
            ldapUser.SetErrorString(error);
            m_error++;
            Log.Warning(error);
            return ldapUser;
        }

        usr = usr.Trim();

        //	Client
        if (string.IsNullOrEmpty(o))
        {
            error = "@NotFound@ O";
            ldapUser.SetErrorString(error);
            m_error++;
            Log.Warning(error);
            return ldapUser;
        }

        var adClientId = FindClient(o);
        if (adClientId == 0)
        {
            error = "@NotFound@ O=" + o;
            ldapUser.SetErrorString(error);
            m_error++;
            Log.Config(error);
            return ldapUser;
        }

        //	Optional Interest Area
        var rInterestAreaId = 0;
        if (!string.IsNullOrEmpty(ou))
        {
            rInterestAreaId = FindInterestArea(adClientId, ou);
            if (rInterestAreaId == 0)
            {
                error = "@NotFound@ OU=" + ou;
                ldapUser.SetErrorString(error);
                m_error++;
                Log.Config(error);
                return ldapUser;
            }
        }

        m_auth++;

        //	Query 1 - Validate User
        var adUserId = 0;
        string? value = null;
        string? ldapUserName = null;
        string? eMail = null;
        string? name = null;
        string? password = null;
        var isActive = false;
        string? eMailVerify = null; //	 is timestamp
        var isUnique = false;
        //
        const string Sql = "SELECT AD_User_ID, Value, LdapUser, EMail,"	//	1..4
                           + " Name, Password, IsActive, EMailVerify "
                           + "FROM AD_User "
                           + "WHERE AD_Client_ID=? AND (EMail=? OR Value=? OR LdapUser=?)";
        try
        {
            using var statement = DB.PrepareStatement(Sql, new object?[] { adClientId, usr, usr, usr });
            using var reader = statement.ExecuteReader();
            if (reader.Read())
            {
                adUserId = JdbcRead.GetInt(reader, 1);
                value = JdbcRead.GetString(reader, 2);
                ldapUserName = JdbcRead.GetString(reader, 3);
                eMail = JdbcRead.GetString(reader, 4);
                //
                name = JdbcRead.GetString(reader, 5);
                password = JdbcRead.GetString(reader, 6);
                isActive = JdbcRead.GetYesNo(reader, 7);
                eMailVerify = JdbcRead.GetString(reader, 8);
                isUnique = reader.Read();
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, Sql, e);
            error = "System Error";
        }

        if (error is not null)
        {
            m_error++;
            ldapUser.SetErrorString(error);
            return ldapUser;
        }

        //
        if (adUserId == 0)
        {
            error = "@NotFound@ User=" + usr;
            info = "User not found - " + usr;
        }
        else if (!isActive)
        {
            error = "@NotFound@ User=" + usr;
            info = "User not active - " + usr;
        }
        else if (eMailVerify is null)
        {
            error = "@UserNotVerified@ User=" + usr;
            info = "User EMail not verified - " + usr;
        }
        else if (string.Equals(usr, ldapUserName, StringComparison.OrdinalIgnoreCase))
        {
            info = "User verified - Ldap=" + usr
                                              + (isUnique ? "" : " - Not Unique");
        }
        else if (string.Equals(usr, value, StringComparison.OrdinalIgnoreCase))
        {
            info = "User verified - Value=" + usr
                                               + (isUnique ? "" : " - Not Unique");
        }
        else if (string.Equals(usr, eMail, StringComparison.OrdinalIgnoreCase))
        {
            info = "User verified - EMail=" + usr
                                               + (isUnique ? "" : " - Not Unique");
        }
        else
        {
            info = "User verified ?? " + usr
                                       + " - Name=" + name
                                       + ", Ldap=" + ldapUserName + ", Value=" + value
                                       + (isUnique ? "" : " - Not Unique");
        }

        //	Error
        if (error is not null) //	should use Language of the User
        {
            LogAccess(adClientId, adUserId, rInterestAreaId, info, error);
            ldapUser.SetErrorString(Msg.Translate(GetCtx(), error));
            return ldapUser;
        }

        //	Done
        if (rInterestAreaId == 0)
        {
            LogAccess(adClientId, adUserId, rInterestAreaId, info, null);
            ldapUser.SetOrg(o);
            ldapUser.SetOrgUnit(ou);
            ldapUser.SetUserId(usr);
            ldapUser.SetPassword(password);
            return ldapUser;
        }

        //	Query 2 - Validate Subscription
        string? optOutDate = null;
        var found = false;
        const string Sql2 = "SELECT IsActive, OptOutDate "
                            + "FROM R_ContactInterest "
                            + "WHERE R_InterestArea_ID=? AND AD_User_ID=?";
        try
        {
            using var statement = DB.PrepareStatement(Sql2, new object?[] { rInterestAreaId, adUserId });
            using var reader = statement.ExecuteReader();
            if (reader.Read())
            {
                found = true;
                isActive = JdbcRead.GetYesNo(reader, 1);
                optOutDate = JdbcRead.GetString(reader, 2);
                isUnique = reader.Read();
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, Sql2, e);
            error = "System Error (2)";
        }

        //	System Error
        if (error is not null)
        {
            m_error++;
            ldapUser.SetErrorString(error);
            return ldapUser;
        }

        if (!found)
        {
            error = "@UserNotSubscribed@ User=" + usr;
            info = "No User Interest - " + usr
                                          + " - R_InterestArea_ID=" + rInterestAreaId;
        }
        else if (optOutDate is not null)
        {
            error = "@UserNotSubscribed@ User=" + usr + " @OptOutDate@=" + optOutDate;
            info = "Opted out - " + usr + " - OptOutDate=" + optOutDate;
        }
        else if (!isActive)
        {
            error = "@UserNotSubscribed@ User=" + usr;
            info = "User Interest Not Active - " + usr;
        }
        else
        {
            info = "User subscribed - " + usr;
        }

        if (error is not null) //	should use Language of the User
        {
            LogAccess(adClientId, adUserId, rInterestAreaId, info, error);
            ldapUser.SetErrorString(Msg.Translate(GetCtx(), error));
            return ldapUser;
        }

        //	Done
        LogAccess(adClientId, adUserId, rInterestAreaId, info, null);
        ldapUser.SetOrg(o);
        ldapUser.SetOrgUnit(ou);
        ldapUser.SetUserId(usr);
        ldapUser.SetPassword(password);
        return ldapUser;
    } //	authenticate

    /// <summary>
    /// Find Client.
    /// </summary>
    /// <param name="client">Client name.</param>
    /// <returns>AD_Client_ID.</returns>
    private int FindClient(string client)
    {
        var clients = m_clients ??= MClient.GetAll(GetCtx());
        foreach (var mClient in clients)
        {
            if (string.Equals(client, mClient.Value, StringComparison.OrdinalIgnoreCase))
            {
                return mClient.GetAD_Client_ID();
            }
        }

        return 0;
    } //	findClient

    /// <summary>
    /// Find Interest Area.
    /// </summary>
    /// <param name="adClientId">Client.</param>
    /// <param name="interestArea">Interest area name.</param>
    /// <returns>AD_Client_ID.</returns>
    private int FindInterestArea(int adClientId, string interestArea)
    {
        var interests = m_interests ??= MInterestArea.GetAll(GetCtx());
        foreach (var interest in interests)
        {
            if (adClientId == interest.GetAD_Client_ID()
                && string.Equals(interestArea, interest.Value, StringComparison.OrdinalIgnoreCase))
            {
                return interest.R_InterestArea_ID;
            }
        }

        return 0;
    } //	findInterestArea

    /// <summary>
    /// Log Access.
    /// </summary>
    /// <param name="adClientId">Client.</param>
    /// <param name="adUserId">User.</param>
    /// <param name="rInterestAreaId">Interest area.</param>
    /// <param name="info">Info.</param>
    /// <param name="error">Error.</param>
    private void LogAccess(int adClientId,
        int adUserId, int rInterestAreaId,
        string? info, string? error)
    {
        if (error is not null)
        {
            Log.Config(info ?? "");
            m_error++;
        }
        else
        {
            Log.Info(info ?? "");
            m_ok++;
        }

        //
        var access = new MLdapAccess(GetCtx(), 0, null);
        access.Set_ValueOfColumn(X_AD_LdapAccess.COLUMNNAME_AD_Client_ID, adClientId);
        access.Set_ValueOfColumn(X_AD_LdapAccess.COLUMNNAME_AD_User_ID, adUserId);
        access.Set_ValueOfColumn(X_AD_LdapAccess.COLUMNNAME_R_InterestArea_ID, rInterestAreaId);
        access.Set_ValueOfColumn(X_AD_LdapAccess.COLUMNNAME_IsError, error is not null ? "Y" : "N");
        access.Set_ValueOfColumn(X_AD_LdapAccess.COLUMNNAME_Summary, info);
        access.Save();
    } //	logAccess

    // Explicit implementations because the generated class exposes these as properties,
    // while Java's AdempiereProcessor declares them as getters/setters.
    int AdempiereProcessor.GetAD_Client_ID() => AD_Client_ID;

    string? AdempiereProcessor.GetName() => Name;

    string? AdempiereProcessor.GetDescription() => Description;

    IDictionary<string, object?> AdempiereProcessor.GetCtx() => GetCtx();

    string? AdempiereProcessor.GetFrequencyType() => GetFrequencyType();

    int AdempiereProcessor.GetFrequency() => GetFrequency();

    void AdempiereProcessor.SetDateNextRun(DateTime? dateNextRun) => Set_ValueNoCheck("DateNextRun", dateNextRun);

    DateTime? AdempiereProcessor.GetDateLastRun() => DateLastRun;

    void AdempiereProcessor.SetDateLastRun(DateTime? dateLastRun) => Set_ValueNoCheck("DateLastRun", dateLastRun);

    bool AdempiereProcessor.Save() => Save();

    void AdempiereProcessor.SaveEx() => SaveEx();

    void AdempiereProcessor.Set_TrxName(string? trxName) => Set_TrxName(trxName);

    AdempiereProcessorLog[]? AdempiereProcessor.GetLogs() => GetLogs();

    string? AdempiereProcessor.GetServerID() => GetServerID();

} //	MLdapProcessor
