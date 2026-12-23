using System.Data.Common;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Core;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Session Model. Maintained in AMenu.
/// Line-for-line port of <c>org.compiere.model.MSession</c> (400 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Java -&gt; C# substitutions</b> (house rules): <c>java.util.Properties</c> -&gt;
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> -&gt; <see cref="DbDataReader"/>; <c>java.sql.Timestamp</c> -&gt;
/// <see cref="DateTime"/>?; <c>Integer.valueOf</c> keys -&gt; <c>int</c> keys of the
/// <see cref="CCache{K,V}"/>; <c>Trx.run(TrxRunnable)</c> -&gt; <see cref="Trx.Run(Action{string})"/>;
/// <c>System.currentTimeMillis()</c> -&gt; <see cref="DateTime.Now"/>.</para>
/// <para><b>Version constants:</b> the ported <c>Compiere.Adempiere</c> slice deliberately exposes no version
/// constants, so Java's <c>Adempiere.MAIN_VERSION</c>/<c>Adempiere.DATE_VERSION</c> are declared here with the values
/// of the Java source (<c>Release 3.9.4</c> / <c>2023-01-24</c>) — the same substitution
/// <c>CodeSnipitElementHandler</c>, <c>DistFileElementHandler</c>, <c>GenerateModelJPA</c> and
/// <c>SignDatabaseBuild</c> document. <c>Adempiere.getImplementationVersion()</c> (the jar manifest entry) has no C#
/// counterpart; the executing assembly's informational version is used instead, as <c>ExportHelper</c>/
/// <c>SignDatabaseBuild</c> do.</para>
/// <para><b>Missing members of the ported <c>Env</c> slice:</b> <c>Env.setContext(ctx, key, int)</c> and
/// <c>Env.getContextAsDate(ctx, key)</c> are not part of the C# <c>Env</c>; the private <see cref="SetContext"/> and
/// <see cref="GetContextAsDate"/> helpers reproduce them (the first writes the string form into the context, exactly
/// what Java's context <c>Properties</c> hold; the second parses with
/// <see cref="DisplayType.GetTimestampFormat_Default"/> and keeps Java's fallbacks: <see cref="DateTime.Now"/> when
/// the context value is empty and <see langword="null"/> when it cannot be parsed, where Java prints the stack
/// trace).</para>
/// <para><b>Generated-base substitutions</b> (the generated <see cref="X_AD_Session"/> cannot be edited): its
/// <c>Processed</c>, <c>Remote_Addr</c>, <c>Remote_Host</c> and <c>WebSession</c> properties are getter-only, so Java's
/// generated setters (<c>set_ValueNoCheck</c> in the Java source) are written through the protected
/// <see cref="PO.Set_ValueNoCheck(string, object?)"/> on <em>this</em> instance; for the freshly loaded session inside
/// <see cref="KeepAlive"/> the public <see cref="PO.Set_ValueOfColumn(string, object?)"/> value layer is used because
/// it is another instance. Flags are <c>"Y"</c>/<c>"N"</c> strings (Java passes <see cref="bool"/> objects to
/// <c>set_ValueNoCheck</c>).</para>
/// <para><b>Local constructor:</b> <c>InetAddress.getLocalHost()</c> (Java catches <c>UnknownHostException</c>) becomes
/// a <see cref="Dns"/> lookup in the same try block, catching <see cref="SocketException"/> — .NET's resolution
/// failure — so the description/role/login-date assignments keep Java's "only when the host resolves" behaviour.</para>
/// <para><b>Signature substitution:</b> Java's private <c>void createMigration(Properties)</c> returns the new
/// <see cref="MMigration"/> here. Java keeps it in the <c>m_migration</c> field and dereferences that field
/// afterwards; returning the value lets <see cref="LogMigration"/> stay null-safe without the null-forgiving operator,
/// with the same field assignment and the same side effects.</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization). <see cref="ChangeLog(string, int, int,
/// int, int, int, int, object?, object?)"/> carries <see cref="ObsoleteAttribute"/> because the Java method is
/// <c>@deprecated</c>.</para>
/// </remarks>
public class MSession : X_AD_Session
{
    /// <summary>Main version string (Java <c>Adempiere.MAIN_VERSION</c>).</summary>
    private const string MAIN_VERSION = "Release 3.9.4";

    /// <summary>Detail version as date (Java <c>Adempiere.DATE_VERSION</c>).</summary>
    private const string DATE_VERSION = "2023-01-24";

    /// <summary>Logger.</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MSession));

    /// <summary>Sessions.</summary>
    private static readonly CCache<int, MSession> s_sessions = Ini.IsClient()
        ? new CCache<int, MSession>("AD_Session_ID", 1, 0) //	one client session
        : new CCache<int, MSession>("AD_Session_ID", 30, 0); //	no time-out

    /// <summary>
    /// Get existing or create local session.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="createNew">Create if not found.</param>
    /// <returns>Session.</returns>
    public static MSession? Get(IDictionary<string, object?> ctx, bool createNew)
    {
        return Get(ctx, createNew, true);
    }

    /// <summary>
    /// Get existing or create local session.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="createNew">Create if not found.</param>
    /// <param name="keepAlive">Keep active session.</param>
    /// <returns>Session.</returns>
    public static MSession? Get(IDictionary<string, object?> ctx, bool createNew, bool keepAlive)
    {
        var adSessionId = Env.GetContextAsInt(ctx, "#AD_Session_ID");
        MSession? session = null;
        if (adSessionId > 0)
        {
            session = s_sessions.Get(adSessionId);
        }

        // Try to load
        if (session is null && adSessionId > 0)
        {
            session = new MSession(ctx, adSessionId, null);
            if (session.GetID() != adSessionId)
            {
                SetContext(ctx, "#AD_Session_ID", adSessionId);
            }

            s_sessions.Put(adSessionId, session);
        }

        // Create New
        if (session is null && createNew)
        {
            session = new MSession(ctx, (string?)null); //	local session
            session.SaveEx();
            adSessionId = session.AD_Session_ID;
            SetContext(ctx, "#AD_Session_ID", adSessionId);
            s_sessions.Put(adSessionId, session);
        }

        if (session is not null && keepAlive)
        {
            session.KeepAlive();
        }

        return session;
    } //	get

    /// <summary>
    /// Get existing or create remote session.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="Remote_Addr">Remote address.</param>
    /// <param name="Remote_Host">Remote host.</param>
    /// <param name="WebSession">Web session.</param>
    /// <returns>Session.</returns>
    public static MSession Get(IDictionary<string, object?> ctx, string? Remote_Addr, string? Remote_Host,
        string? WebSession)
    {
        var adSessionId = Env.GetContextAsInt(ctx, "#AD_Session_ID");
        MSession? session = null;
        if (adSessionId > 0)
        {
            session = s_sessions.Get(adSessionId);
        }

        if (session is null)
        {
            session = new MSession(ctx, Remote_Addr, Remote_Host, WebSession, null); //	remote session
            session.SaveEx();
            adSessionId = session.AD_Session_ID;
            SetContext(ctx, "#AD_Session_ID", adSessionId);
            s_sessions.Put(adSessionId, session);
        }

        return session;
    } //	get

    /// <summary>
    /// Standard Constructor.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="adSessionId">AD_Session_ID.</param>
    /// <param name="trxName">Transaction.</param>
    public MSession(IDictionary<string, object?> ctx, int adSessionId, string? trxName)
        : base(ctx, adSessionId, trxName)
    {
        if (adSessionId == 0)
        {
            //	Java's generated setProcessed(false): set_ValueNoCheck(Processed, Boolean.FALSE)
            Set_ValueNoCheck(COLUMNNAME_Processed, "N");
        }
    } //	MSession

    /// <summary>
    /// Load Constructor.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="rs">Result set.</param>
    /// <param name="trxName">Transaction.</param>
    public MSession(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    } //	MSession

    /// <summary>
    /// New (remote) Constructor.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="Remote_Addr">Remote address.</param>
    /// <param name="Remote_Host">Remote host.</param>
    /// <param name="WebSession">Web session.</param>
    /// <param name="trxName">Transaction.</param>
    public MSession(IDictionary<string, object?> ctx, string? Remote_Addr, string? Remote_Host, string? WebSession,
        string? trxName)
        : this(ctx, 0, trxName)
    {
        if (Remote_Addr is not null)
        {
            //	Java's generated setRemote_Addr (set_ValueNoCheck)
            Set_ValueNoCheck(COLUMNNAME_Remote_Addr, Remote_Addr);
        }

        if (Remote_Host is not null)
        {
            //	Java's generated setRemote_Host (set_ValueNoCheck)
            Set_ValueNoCheck(COLUMNNAME_Remote_Host, Remote_Host);
        }

        if (WebSession is not null)
        {
            //	Java's generated setWebSession (set_ValueNoCheck)
            Set_ValueNoCheck(COLUMNNAME_WebSession, WebSession);
        }

        Description = MAIN_VERSION + "_" + DATE_VERSION + " " + GetImplementationVersion();
        AD_Role_ID = Env.GetContextAsInt(ctx, "#AD_Role_ID");
        LoginDate = GetContextAsDate(ctx, "#Date");
    } //	MSession

    /// <summary>
    /// New (local) Constructor.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="trxName">Transaction.</param>
    public MSession(IDictionary<string, object?> ctx, string? trxName)
        : this(ctx, 0, trxName)
    {
        try
        {
            var localHost = Dns.GetHostEntry(Dns.GetHostName());
            //	Java: InetAddress.getLocalHost().getHostAddress() / getHostName()
            Set_ValueNoCheck(COLUMNNAME_Remote_Addr,
                localHost.AddressList.Length > 0 ? localHost.AddressList[0].ToString() : "");
            Set_ValueNoCheck(COLUMNNAME_Remote_Host, localHost.HostName);
            Description = MAIN_VERSION + "_" + DATE_VERSION + " " + GetImplementationVersion();
            AD_Role_ID = Env.GetContextAsInt(ctx, "#AD_Role_ID");
            LoginDate = GetContextAsDate(ctx, "#Date");
        }
        catch (SocketException e)
        {
            Log.Log(LogLevel.Severe, "No Local Host", e);
        }
    } //	MSession

    /// <summary>Web Store Session.</summary>
    private bool m_webStoreSession;

    /// <summary>Migration used for the dictionary log.</summary>
    private MMigration? m_migration;

    /// <summary>
    /// Is it a Web Store Session.
    /// </summary>
    /// <returns>Returns true if Web Store Session.</returns>
    public bool IsWebStoreSession()
    {
        return m_webStoreSession;
    } //	isWebStoreSession

    /// <summary>
    /// Set Web Store Session.
    /// </summary>
    /// <param name="webStoreSession">The webStoreSession to set.</param>
    public void SetWebStoreSession(bool webStoreSession)
    {
        m_webStoreSession = webStoreSession;
    } //	setWebStoreSession

    /// <summary>
    /// String Representation.
    /// </summary>
    /// <returns>Info.</returns>
    /// <remarks>Timestamps/text use .NET's default formatting, where Java prints <c>Timestamp.toString()</c>.</remarks>
    public override string ToString()
    {
        var sb = new System.Text.StringBuilder("MSession[")
            .Append(AD_Session_ID)
            .Append(",AD_User_ID=").Append(CreatedBy)
            .Append(",").Append(Created)
            .Append(",Remote=").Append(Remote_Addr);
        var s = Remote_Host;
        if (!string.IsNullOrEmpty(s))
        {
            sb.Append(",").Append(s);
        }

        if (m_webStoreSession)
        {
            sb.Append(",WebStoreSession");
        }

        sb.Append("]");
        return sb.ToString();
    } //	toString

    /// <summary>
    /// Session Logout.
    /// </summary>
    public void Logout()
    {
        //	Java's generated setProcessed(true): set_ValueNoCheck(Processed, Boolean.TRUE)
        Set_ValueNoCheck(COLUMNNAME_Processed, "Y");
        SaveEx();
        s_sessions.Remove(AD_Session_ID);
        Log.Info(TimeUtil.FormatElapsed(Created, Updated));
    } //	logout

    /// <summary>
    /// Keep Alive Session.
    /// </summary>
    public void KeepAlive()
    {
        Trx.Run(trxName =>
        {
            var session = new MSession(GetCtx(), AD_Session_ID, trxName);
            var lastAlive = DateTime.Now;
            //	Java's set_ValueNoCheck(COLUMNNAME_Updated, lastAlive) on the freshly loaded session; the public value
            //	layer is the equivalent write on another instance.
            session.Set_ValueOfColumn(COLUMNNAME_Updated, lastAlive);
            session.Description = Msg.ParseTranslation(GetCtx(), "@LastConnection@: ")
                                  + DisplayType.GetDateFormat(DisplayType.DateTime).Format(lastAlive);
            session.SaveEx();
        });
    }

    /// <summary>
    /// Preserved for backward compatibility.
    /// </summary>
    /// <param name="TrxName">Transaction name.</param>
    /// <param name="AD_ChangeLog_ID">0 for new change log.</param>
    /// <param name="AD_Table_ID">Table.</param>
    /// <param name="AD_Column_ID">Column.</param>
    /// <param name="Record_ID">Record.</param>
    /// <param name="AD_Client_ID">Client.</param>
    /// <param name="AD_Org_ID">Organization.</param>
    /// <param name="OldValue">Old value.</param>
    /// <param name="NewValue">New value.</param>
    /// <returns>Saved change log or null.</returns>
    [Obsolete("Deprecated in Java.")]
    public MChangeLog? ChangeLog(
        string? TrxName, int AD_ChangeLog_ID,
        int AD_Table_ID, int AD_Column_ID, int Record_ID,
        int AD_Client_ID, int AD_Org_ID,
        object? OldValue, object? NewValue)
    {
        return ChangeLog(TrxName, AD_ChangeLog_ID, AD_Table_ID, AD_Column_ID,
            Record_ID, AD_Client_ID, AD_Org_ID, OldValue, NewValue,
            null);
    } // changeLog

    /// <summary>
    /// Create Change Log only if table is logged.
    /// </summary>
    /// <param name="TrxName">Transaction name.</param>
    /// <param name="AD_ChangeLog_ID">0 for new change log.</param>
    /// <param name="AD_Table_ID">Table.</param>
    /// <param name="AD_Column_ID">Column.</param>
    /// <param name="Record_ID">Record.</param>
    /// <param name="AD_Client_ID">Client.</param>
    /// <param name="AD_Org_ID">Organization.</param>
    /// <param name="OldValue">Old value.</param>
    /// <param name="NewValue">New value.</param>
    /// <param name="eventName">Event.</param>
    /// <returns>Saved change log or null.</returns>
    public MChangeLog? ChangeLog(
        string? TrxName, int AD_ChangeLog_ID,
        int AD_Table_ID, int AD_Column_ID, int Record_ID,
        int AD_Client_ID, int AD_Org_ID,
        object? OldValue, object? NewValue, string? eventName)
    {
        //	Null handling
        if (OldValue is null && NewValue is null)
        {
            return null;
        }

        //	Equal Value
        if (OldValue is not null && NewValue is not null && OldValue.Equals(NewValue))
        {
            return null;
        }

        //	Role Logging
        var role = MRole.GetDefault(GetCtx(), false);
        //	Do we need to log
        if (!m_webStoreSession                     //	log if WebStore
            && !MChangeLog.IsLogged(AD_Table_ID)   //	im/explicit log
            && role.IsChangeLog != "Y")            //	Role Logging
        {
            return null;
        }

        //
        Log.Finest("AD_ChangeLog_ID=" + AD_ChangeLog_ID
                   + ", AD_Session_ID=" + AD_Session_ID
                   + ", AD_Table_ID=" + AD_Table_ID + ", AD_Column_ID=" + AD_Column_ID
                   + ": " + OldValue + " -> " + NewValue);
        try
        {
            var cl = new MChangeLog(GetCtx(),
                AD_ChangeLog_ID, TrxName, AD_Session_ID,
                AD_Table_ID, AD_Column_ID, Record_ID, AD_Client_ID, AD_Org_ID,
                OldValue, NewValue, eventName);
            if (cl.Save())
            {
                return cl;
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "AD_ChangeLog_ID=" + AD_ChangeLog_ID
                                     + ", AD_Session_ID=" + AD_Session_ID
                                     + ", AD_Table_ID=" + AD_Table_ID + ", AD_Column_ID=" + AD_Column_ID, e);
            return null;
        }

        Log.Log(LogLevel.Severe, "AD_ChangeLog_ID=" + AD_ChangeLog_ID
                                 + ", AD_Session_ID=" + AD_Session_ID
                                 + ", AD_Table_ID=" + AD_Table_ID + ", AD_Column_ID=" + AD_Column_ID);
        return null;
    } //	changeLog

    /// <summary>
    /// Save in Log migration.
    /// </summary>
    /// <param name="po">Persistent object.</param>
    /// <param name="pinfo">PO info.</param>
    /// <param name="eventType">Event type.</param>
    public void LogMigration(PO po, POInfo pinfo, string eventType)
    {
        //	Valid from Meta Data
        if (pinfo.IsIgnoreMigration())
        {
            return;
        }

        // ignore statistic updates
        if (string.Equals(pinfo.GetTableName(), "AD_Process", StringComparison.OrdinalIgnoreCase)
            && !po.Is_New() && po.Is_ValueChanged("Statistic_Count"))
        {
            return;
        }

        // Check that m_migration still points to a valid migration.  A merge during the session
        // may have deleted the current migration.  If needed, create a new one.
        var migration = m_migration;
        if (migration is null)
        {
            migration = CreateMigration(po.GetCtx());
        }
        else
        {
            var mig = new MMigration(po.GetCtx(), migration.GetID(), null);
            if (mig.GetID() == 0) // Couldn't find the migration - it may have been deleted/merged.  Create another one.
            {
                migration = CreateMigration(po.GetCtx());
            }
        }

        var step = new MMigrationStep(migration, po, pinfo, eventType);
        step.SaveEx();
    }

    /// <summary>
    /// Creates the migration row used by the dictionary log.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <returns>The new migration (also stored in the field, as in Java).</returns>
    private MMigration CreateMigration(IDictionary<string, object?> ctx)
    {
        m_migration = new MMigration(ctx, 0, null);
        m_migration.Name = MSysConfig.GetValue("DICTIONARY_ID_COMMENTS");
        var dict = Ini.IsPropertyBool(Ini.P_ADEMPIERESYS);
        m_migration.EntityType = dict ? "D" : "U";
        const string Sql = "SELECT max(SeqNo)+10 FROM AD_Migration";
        var seqNo = DB.GetSQLValue(null, Sql);
        m_migration.SeqNo = seqNo;
        m_migration.StatusCode = MMigration.STATUSCODE_Applied;
        m_migration.Apply = MMigration.APPLY_Rollback;
        m_migration.SaveEx();
        return m_migration;
    }

    /// <summary>
    /// Writes an integer context value.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="context">Context key.</param>
    /// <param name="value">Value.</param>
    /// <remarks>Java's <c>Env.setContext(ctx, key, int)</c>, which is not part of the ported <c>Env</c> slice; the
    /// context <c>Properties</c> store the string form, so the string form is written here.</remarks>
    private static void SetContext(IDictionary<string, object?> ctx, string context, int value)
        => ctx[context] = value.ToString(CultureInfo.InvariantCulture);

    /// <summary>
    /// Reads a context value as a timestamp.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="context">Context key.</param>
    /// <returns>Timestamp, or <see langword="null"/> when the value cannot be parsed.</returns>
    /// <remarks>Java's <c>Env.getContextAsDate</c>, which is not part of the ported <c>Env</c> slice: same fallback to
    /// the current time for an empty value and same <see langword="null"/> for a parse failure (Java prints the stack
    /// trace there).</remarks>
    private static DateTime? GetContextAsDate(IDictionary<string, object?> ctx, string context)
    {
        var s = Env.GetContext(ctx, 0, context, onlyWindow: false);
        //	JDBC Format YYYY-MM-DD	example 2000-09-11 00:00:00.0
        if (string.IsNullOrEmpty(s))
        {
            Log.Severe("No value for: " + context);
            return DateTime.Now;
        }

        try
        {
            return DisplayType.GetTimestampFormat_Default().Parse(s);
        }
        catch (FormatException e)
        {
            Log.Log(LogLevel.Warning, "(" + context + ") = " + s, e);
            return null;
        }
    }

    /// <summary>
    /// Reads the implementation version of the executing assembly.
    /// </summary>
    /// <returns>The informational version, or "unknown".</returns>
    /// <remarks>Substitution for <c>org.compiere.Adempiere.getImplementationVersion()</c> (the bootstrap class member
    /// is not ported), following the substitution used by <c>ExportHelper</c>/<c>SignDatabaseBuild</c>.</remarks>
    private static string GetImplementationVersion()
        => typeof(MSession).Assembly
               .GetCustomAttributes(typeof(AssemblyInformationalVersionAttribute), false)
               .OfType<AssemblyInformationalVersionAttribute>()
               .FirstOrDefault()?.InformationalVersion
           ?? "unknown";
} //	MSession
