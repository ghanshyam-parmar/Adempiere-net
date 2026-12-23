using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Core;
using Compiere.Process;
using Compiere.Util;

namespace Compiere.Model.Process;

/// <summary>
/// Process model (<c>AD_Process</c>).
/// Port of <c>org.compiere.model.MProcess</c>.
/// </summary>
/// <remarks>
/// Substitutions and gaps:
/// <list type="bullet">
/// <item><c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of string/object; <c>ResultSet</c> →
/// <see cref="DbDataReader"/>; <c>List</c>/array conversions use collection expressions.</item>
/// <item><c>getUsingJavaClass(Class&lt;?&gt;)</c> → <c>GetUsingJavaClass(Type?)</c>; Java's
/// <c>Class.getCanonicalName()</c> becomes <see cref="Type.FullName"/> (nested classes are separated by <c>+</c>
/// instead of <c>.</c>).</item>
/// <item><c>getFromInstance</c> keeps Java's use of <c>Env.getCtx()</c> instead of the passed context (the Java
/// method ignores its <c>ctx</c> argument; the argument is kept for API parity).</item>
/// <item><c>Query.firstOnly()</c> → <see cref="Query.First{T}"/> in <c>getFromMenu</c> (the port's query has no
/// firstOnly; a single row is returned).</item>
/// <item><c>ProcessUtil</c> is not ported, so <c>startClass</c>/<c>startProcess</c> inline private ports of
/// <c>ProcessUtil.startJavaProcess</c> and <c>ProcessUtil.startDatabaseProcedure</c> (including
/// <c>JASPER_STARTER_CLASS</c>). Class names are resolved with <see cref="Type.GetType(string, bool)"/> and the
/// assembly of this class, matching the convention used elsewhere in the port for generated/configured class names.
/// The script branch (<c>ProcessUtil.startScriptProcess</c>) is not usable: <c>MRule.getScriptEngine()</c> needs
/// JSR-223, which is not ported. The rule lookup and its type validation are ported, then the call fails with
/// <c>ScriptError</c>.</item>
/// <item><c>MProcessAccess(parent, role)</c> is not ported as a constructor; <c>afterSave</c> builds the record with
/// the ported <c>(ctx, 0, trxName)</c> constructor and writes the non-updateable key columns through
/// <c>Set_ValueOfColumn</c> (the Java parent constructor uses the generated <c>set_ValueNoCheck</c> setters).</item>
/// <item><c>MWindow.getWFNodes</c> is not part of this task's ported-helper set, so its exact body (a plain
/// <c>AD_WF_Node</c> query) is inlined here, returning the generated <c>X_AD_WF_Node</c> records instead of
/// <c>MWFNode</c>; the columns used are identical.</item>
/// <item>The <c>ACCESSLEVEL_All</c> and <c>ENTITYTYPE_UserMaintained</c> reference-list constants are not emitted by
/// the generator; the literals <c>"7"</c> and <c>"U"</c> (their Java values) are used.</item>
/// <item><c>getDuplicated</c> uses <see cref="PO.ShallowClone"/>; Java's <c>PO.clone()</c> deep-copies the value and
/// key arrays, which the shallow clone does not.</item>
/// <item>Placement: the Java class lives in <c>org.compiere.model</c>; it is placed in
/// <c>Compiere.Model.Process</c> as requested. Because <c>MTable.GetClass</c> resolves the conventional
/// <c>Compiere.Model.M&lt;Table&gt;</c> name, this class is not found for the <c>AD_Process</c> table; callers use
/// <c>Get</c> and <c>GetUsingJavaClass</c> explicitly.</item>
/// </list>
/// </remarks>
public class MProcess : X_AD_Process
{
    /// <summary>Java's <c>ProcessUtil.JASPER_STARTER_CLASS</c>, inlined with the start-class helper.</summary>
    private const string JASPER_STARTER_CLASS = "org.compiere.jr.report.ReportStarter";

    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MProcess));

    /// <summary>Cache of processes by <c>AD_Process_ID</c>.</summary>
    private static readonly CCache<int, MProcess> s_cache = new(Table_Name, 20);

    /// <summary>Cache of the ASP-filtered parameter lists.</summary>
    private static readonly CCache<string, List<MProcessPara>> cacheASPParameters = new(I_AD_Process_Para.Table_Name, 20);

    /// <summary>Parameters of this process, loaded on first access.</summary>
    private List<MProcessPara>? parameters;

    /// <summary>Returns the process whose <c>Classname</c> is the given .NET type name.</summary>
    /// <param name="processClass">The process class, or <see langword="null"/>.</param>
    /// <returns>The process, or <see langword="null"/>.</returns>
    /// <remarks>Java's <c>getCanonicalName()</c> → <see cref="Type.FullName"/>.</remarks>
    public static MProcess? GetUsingJavaClass(Type? processClass)
    {
        var className = processClass?.FullName;
        if (className is null)
        {
            return null;
        }

        return new Query(Env.GetCtx(), Table_Name, COLUMNNAME_Classname + "=?", null)
            .SetParameters(className)
            .First<MProcess>();
    }

    /// <summary>Returns the cached process, loading it from the database when necessary.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="adProcessId">AD_Process_ID.</param>
    /// <returns>The process (a new, unsaved instance when the ID does not exist).</returns>
    public static MProcess Get(IDictionary<string, object?> ctx, int adProcessId)
    {
        var key = adProcessId;
        var retValue = s_cache.Get(key);
        if (retValue is not null)
        {
            return retValue;
        }

        retValue = new MProcess(ctx, adProcessId, null);
        if (retValue.GetID() != 0)
        {
            s_cache.Put(key, retValue);
        }

        return retValue;
    }

    /// <summary>Returns the process of a process instance.</summary>
    /// <param name="ctx">Context (unused by the Java implementation, which reads <c>Env.getCtx()</c>).</param>
    /// <param name="processInstanceId">AD_PInstance_ID.</param>
    /// <returns>The process, or <see langword="null"/>.</returns>
    /// <remarks>The <c>ctx</c> argument is unused, exactly as in Java, which calls <c>Env.getCtx()</c>.</remarks>
    public static MProcess? GetFromInstance(IDictionary<string, object?> ctx, int processInstanceId)
    {
        return new Query(Env.GetCtx(), Table_Name,
                "EXISTS(SELECT 1 FROM AD_PInstance pi "
                + "WHERE pi.AD_Process_ID = AD_Process.AD_Process_ID "
                + "AND pi.AD_PInstance_ID = ?)", null)
            .SetParameters(processInstanceId)
            .First<MProcess>();
    }

    /// <summary>Returns the process attached to a menu entry.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="adMenuId">AD_Menu_ID.</param>
    /// <returns>The process, or <see langword="null"/>.</returns>
    public static MProcess? GetFromMenu(IDictionary<string, object?> ctx, int adMenuId)
    {
        const string whereClause = "EXISTS (SELECT 1 FROM AD_Menu m"
                                   + " WHERE m.AD_Process_ID=AD_Process.AD_Process_ID AND m.AD_Menu_ID=?)";
        var p = new Query(ctx, I_AD_Process.Table_Name, whereClause, null)
            .SetParameters(adMenuId)
            .First<MProcess>();
        if (p is not null)
        {
            s_cache.Put(p.GetID(), p);
        }

        return p;
    }

    /// <summary>Standard constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="adProcessId">AD_Process_ID, or 0 for a new process.</param>
    /// <param name="trxName">Transaction name.</param>
    public MProcess(IDictionary<string, object?> ctx, int adProcessId, string? trxName)
        : base(ctx, adProcessId, trxName)
    {
        if (adProcessId == 0)
        {
            IsReport = "N";
            IsServerProcess = "N";
            AccessLevel = "7"; // ACCESSLEVEL_All
            EntityType = "U"; // ENTITYTYPE_UserMaintained
            IsBetaFunctionality = "N";
        }
    }

    /// <summary>Load constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="reader">Result set positioned on the row.</param>
    /// <param name="trxName">Transaction name.</param>
    public MProcess(IDictionary<string, object?> ctx, DbDataReader reader, string? trxName)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Returns the parameters of this process.</summary>
    /// <returns>The parameter list (cached).</returns>
    public List<MProcessPara> GetParametersAsList()
    {
        if (parameters is not null)
        {
            return parameters;
        }

        var list = GetParametersAsList(null);
        parameters = list;
        return list;
    }

    /// <summary>Returns the parameters of this process as an array (old compatibility API).</summary>
    /// <returns>The parameter array.</returns>
    public MProcessPara[] GetParameters() => [.. GetParametersAsList()];

    /// <summary>Returns the parameters of this process as an array, filtered by an optional where clause.</summary>
    /// <param name="optionalWhereClause">Additional where clause, or <see langword="null"/>.</param>
    /// <returns>The parameter array.</returns>
    public MProcessPara[] GetParameters(string? optionalWhereClause) => [.. GetParametersAsList(optionalWhereClause)];

    /// <summary>Returns the parameters visible through the client's Application Support (ASP) subscription.</summary>
    /// <returns>The parameter list (cached when non-empty).</returns>
    public List<MProcessPara> GetASPParameters()
    {
        var client = MClient.Get(Env.GetCtx());
        var key = AD_Process_ID + "|" + client.GetAD_Client_ID() + "|" + Env.GetAD_Language(GetCtx());
        var retValue = cacheASPParameters.Get(key);
        if (retValue is not null)
        {
            return retValue;
        }

        // Get where clause.
        string? aSPFilter = null;
        if (client.IsUseASP == "Y")
        {
            aSPFilter =
                // Just ASP subscribed process parameters for client.
                "("
                + "	EXISTS(SELECT 1 FROM ASP_Process p "
                + "					INNER JOIN ASP_Process_Para pp ON(pp.ASP_Process_ID = p.ASP_Process_ID) "
                + "					INNER JOIN ASP_Level l ON(l.ASP_Level_ID = p.ASP_Level_ID) "
                + "					INNER JOIN ASP_ClientLevel cl ON(cl.ASP_Level_ID = l.ASP_Level_ID) "
                + "				WHERE pp.AD_Process_Para_ID = AD_Process_Para.AD_Process_Para_ID "
                + "				AND cl.AD_Client_ID = " + client.GetAD_Client_ID()
                + "				AND pp.IsActive = 'Y' "
                + "				AND p.IsActive = 'Y' "
                + "				AND l.IsActive = 'Y' "
                + "				AND cl.IsActive = 'Y' "
                + "				AND pp.ASP_Status = 'S') " // Show
                + "OR "
                // + show ASP exceptions for client
                + "	EXISTS(SELECT 1 FROM ASP_ClientException ce "
                + "				WHERE ce.AD_Process_Para_ID = AD_Process_Para.AD_Process_Para_ID "
                + "				AND ce.AD_Client_ID = " + client.GetAD_Client_ID()
                + "				AND ce.IsActive = 'Y' "
                + "				AND ce.AD_Process_Para_ID IS NOT NULL "
                + "				AND ce.AD_Tab_ID IS NULL "
                + "				AND ce.AD_Field_ID IS NULL "
                + "				AND ce.ASP_Status = 'S') " // Show
                // minus hide ASP exceptions for client
                + "AND EXISTS(SELECT 1 FROM ASP_ClientException ce "
                + "				WHERE ce.AD_Process_Para_ID = AD_Process_Para.AD_Process_Para_ID "
                + "				AND ce.AD_Client_ID = " + client.GetAD_Client_ID()
                + "				AND ce.IsActive = 'Y' "
                + "				AND ce.AD_Process_Para_ID IS NOT NULL "
                + "				AND ce.AD_Tab_ID IS NULL "
                + "				AND ce.AD_Field_ID IS NULL "
                + "				AND ce.ASP_Status = 'H')" // Hide
                + " OR EXISTS(SELECT 1 FROM ASP_Level l "
                + "					INNER JOIN ASP_ClientLevel cl ON(cl.ASP_Level_ID = l.ASP_Level_ID) "
                + "				WHERE cl.AD_Client_ID = " + client.GetAD_Client_ID()
                + "				AND l.IsActive = 'Y' "
                + "				AND cl.IsActive = 'Y' "
                + "				AND l.Type = 'C') " // Show
                + ") ";
        }

        retValue = GetParametersAsList(aSPFilter);
        if (retValue.Count > 0)
        {
            cacheASPParameters.Put(key, retValue);
        }

        // Default return.
        return retValue;
    }

    /// <summary>Returns the parameters of this process, filtered by an optional where clause.</summary>
    /// <param name="optionalWhereClause">Additional where clause, or <see langword="null"/>.</param>
    /// <returns>The parameter list, ordered by <c>SeqNo</c>.</returns>
    public List<MProcessPara> GetParametersAsList(string? optionalWhereClause)
    {
        var whereClause = new StringBuilder(MProcessPara.COLUMNNAME_AD_Process_ID + "=?");

        // Validate where.
        if (!string.IsNullOrWhiteSpace(optionalWhereClause))
        {
            whereClause.Append(" AND ").Append(optionalWhereClause);
        }

        return new Query(GetCtx(), I_AD_Process_Para.Table_Name, whereClause.ToString(), Get_TrxName())
            .SetParameters(GetID())
            .SetOnlyActiveRecords(true)
            .SetOrderBy(MProcessPara.COLUMNNAME_SeqNo)
            .List<MProcessPara>();
    }

    /// <summary>Returns the parameter with the given column name.</summary>
    /// <param name="name">Column name.</param>
    /// <returns>The parameter, or <see langword="null"/>.</returns>
    public MProcessPara? GetParameter(string name)
    {
        GetParameters();
        foreach (var parameter in parameters!)
        {
            if (string.Equals(parameter.ColumnName, name, StringComparison.Ordinal))
            {
                return parameter;
            }
        }

        return null;
    }

    /// <inheritdoc />
    public override string ToString()
    {
        var sb = new StringBuilder("MProcess[")
            .Append(GetID())
            .Append('-').Append(Name)
            .Append(']');
        return sb.ToString();
    }

    /// <summary>Runs the process without parameters.</summary>
    /// <param name="recordId">Record ID.</param>
    /// <param name="trx">Transaction.</param>
    /// <returns>The process instance.</returns>
    public MPInstance ProcessIt(int recordId, Trx? trx) => ProcessIt(recordId, trx, true);

    /// <summary>Runs the process without parameters.</summary>
    /// <param name="recordId">Record ID.</param>
    /// <param name="trx">Transaction.</param>
    /// <param name="managedTrx">Whether this call manages (commits/closes) the transaction.</param>
    /// <returns>The process instance.</returns>
    public MPInstance ProcessIt(int recordId, Trx? trx, bool managedTrx)
    {
        var pInstance = new MPInstance(this, recordId);
        // Lock.
        pInstance.IsProcessing = "Y";
        pInstance.SaveEx();

        var processInfo = new ProcessInfo("", AD_Process_ID);
        processInfo.SetAD_PInstance_ID(pInstance.AD_PInstance_ID);
        processInfo.SetRecord_ID(recordId); // Pass Record_ID to ProcessInfo.
        var ok = ProcessIt(processInfo, trx, managedTrx);

        // Unlock.
        pInstance.Result = ok ? MPInstance.RESULT_OK : MPInstance.RESULT_ERROR;
        pInstance.ErrorMsg = processInfo.GetSummary();
        pInstance.IsProcessing = "N";
        pInstance.SaveEx();
        //
        pInstance.Log();
        return pInstance;
    }

    /// <summary>Runs the process (synchronously).</summary>
    /// <param name="pi">Process info.</param>
    /// <param name="trx">Transaction.</param>
    /// <returns><see langword="true"/> when the process succeeded.</returns>
    public bool ProcessIt(ProcessInfo pi, Trx? trx) => ProcessIt(pi, trx, true);

    /// <summary>Runs the process (synchronously).</summary>
    /// <param name="pi">Process info.</param>
    /// <param name="trx">Transaction.</param>
    /// <param name="managedTrx">Whether this call manages (commits/closes) the transaction.</param>
    /// <returns><see langword="true"/> when the process succeeded.</returns>
    public bool ProcessIt(ProcessInfo pi, Trx? trx, bool managedTrx)
    {
        if (pi.GetAD_PInstance_ID() == 0)
        {
            var pInstance = new MPInstance(this, pi.GetRecord_ID());
            // Lock.
            pInstance.IsProcessing = "Y";
            pInstance.SaveEx();
        }

        var ok = false;

        // Java class.
        var className = Classname;
        if (!string.IsNullOrEmpty(className)
            && className.ToLowerInvariant().StartsWith(MRule.SCRIPT_PREFIX, StringComparison.Ordinal))
        {
            pi.SetClassName(className);
            ok = StartScriptProcess(Env.GetCtx(), pi, trx);
        }
        else if (!string.IsNullOrEmpty(className)
                 && !className.ToLowerInvariant().StartsWith(MRule.SCRIPT_PREFIX, StringComparison.Ordinal))
        {
            pi.SetClassName(className);
            ok = StartClass(pi, trx, managedTrx);
        }
        else
        {
            // PL/SQL procedure.
            var procedureName = ProcedureName;
            if (!string.IsNullOrEmpty(procedureName))
            {
                ok = StartProcess(procedureName, pi, trx, managedTrx);
            }
            else
            {
                // BF3038385, ADEMPIERE-50.
                if (Get_ValueAsBoolean(COLUMNNAME_IsReport))
                {
                    ok = true;
                }
                else
                {
                    var msg = "No Classname or ProcedureName for " + Name;
                    pi.SetSummary(msg, ok);
                    Log.Warning(msg);
                }
            }
        }

        return ok;
    }

    /// <summary>Whether this is a Java process (it has a class name).</summary>
    /// <returns><see langword="true"/> when a class name is configured.</returns>
    public bool IsJavaProcess()
    {
        var className = Classname;
        return !string.IsNullOrEmpty(className);
    }

    /// <summary>Whether this is a Jasper report process.</summary>
    /// <returns><see langword="true"/> when a Jasper report is configured.</returns>
    public bool IsJasper() => !string.IsNullOrEmpty(JasperReport?.Trim());

    /// <summary>
    /// Starts a database (PL/SQL) process.
    /// </summary>
    /// <param name="procedureName">PL/SQL procedure name.</param>
    /// <param name="processInfo">Process info.</param>
    /// <param name="trx">Transaction.</param>
    /// <param name="managedTrx">Whether this call manages (commits/closes) the transaction.</param>
    /// <returns><see langword="true"/> when the procedure ran successfully.</returns>
    /// <remarks>Inlined port of <c>ProcessUtil.startDatabaseProcedure</c> (ProcessUtil is not ported).</remarks>
    private bool StartProcess(string procedureName, ProcessInfo processInfo, Trx? trx, bool managedTrx)
    {
        var adPInstanceId = processInfo.GetAD_PInstance_ID();
        // Execute on this thread/connection.
        Log.Info(procedureName + "(" + adPInstanceId + ")");

        string sql;
        if (DB.IsPostgreSQL())
        {
            sql = "call " + procedureName + "(?)";
        }
        else if (DB.IsOracle())
        {
            sql = "{call " + procedureName + "(?)}";
        }
        else
        {
            sql = "{call " + procedureName + "(?)}";
        }

        var trxName = trx?.TrxName;
        try
        {
            using var cstmt = DB.PrepareStatement(sql, new object?[] { adPInstanceId }, trxName);
            cstmt.ExecuteUpdate();
            if (trx is not null && trx.IsActive && managedTrx)
            {
                trx.Commit(true);
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, sql, e);
            if (trx is not null && trx.IsActive && managedTrx)
            {
                trx.Rollback();
            }

            processInfo.SetSummary(Msg.GetMsg(Env.GetCtx(), "ProcessRunError") + " " + e.Message);
            processInfo.SetError(true);
            return false;
        }
        finally
        {
            if (trx is not null && managedTrx)
            {
                trx.Close();
            }
        }

        return true;
    }

    /// <summary>
    /// Starts a Java class process.
    /// </summary>
    /// <param name="pi">Process info.</param>
    /// <param name="trx">Transaction.</param>
    /// <param name="managedTrx">Whether this call manages (commits/closes) the transaction.</param>
    /// <returns><see langword="true"/> when the process succeeded.</returns>
    /// <remarks>Inlined port of <c>ProcessUtil.startJavaProcess</c> (ProcessUtil is not ported).</remarks>
    private bool StartClass(ProcessInfo pi, Trx? trx, bool managedTrx)
    {
        Log.Info(pi.GetClassName() ?? "");

        return StartJavaProcess(GetCtx(), pi, trx, managedTrx);
    }

    /// <summary>
    /// Instantiates and runs the <see cref="ProcessCall"/> named by the process info.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="pi">Process info.</param>
    /// <param name="trx">Transaction.</param>
    /// <param name="managedTrx">Whether this call manages (commits/closes) the transaction.</param>
    /// <returns><see langword="true"/> when the process succeeded.</returns>
    /// <remarks>
    /// Inlined port of <c>ProcessUtil.startJavaProcess</c>. <c>Class.forName</c> →
    /// <see cref="Type.GetType(string, bool)"/> plus an assembly lookup of this class;
    /// <c>getDeclaredConstructor().newInstance()</c> → <see cref="Activator.CreateInstance(Type)"/>.
    /// </remarks>
    private static bool StartJavaProcess(
        IDictionary<string, object?> ctx, ProcessInfo pi, Trx? trx, bool managedTrx)
    {
        var className = pi.GetClassName();
        if (className is null)
        {
            var proc = new MProcess(ctx, pi.GetAD_Process_ID(), trx?.TrxName);
            if (proc.JasperReport is not null)
            {
                className = JASPER_STARTER_CLASS;
            }
        }

        // Get class.
        Type? processClass;
        try
        {
            //	The dictionary stores the Java class name (org.compiere.process.X); the ported type lives in the C# namespace
            //	Compiere.Process.X. JavaClassNameMapper performs that mapping — Type.GetType alone can never find it.
            processClass = global::Adempiere.Util.JavaClassNameMapper.Resolve(className, typeof(MProcess).Assembly);
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Warning, className ?? "", ex);
            pi.SetSummary("ClassNotFound", true);
            return false;
        }

        if (processClass is null)
        {
            pi.SetSummary("No Instance for " + pi.GetClassName(), true);
            return false;
        }

        // Get process.
        ProcessCall? process;
        try
        {
            process = (ProcessCall?)Activator.CreateInstance(processClass);
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Warning, "Instance for " + className, ex);
            pi.SetSummary("InstanceError", true);
            return false;
        }

        if (process is null)
        {
            pi.SetSummary("No Instance for " + pi.GetClassName(), true);
            return false;
        }

        var success = false;
        try
        {
            success = process.StartProcess(ctx, pi, trx!);
            if (success && trx is not null && managedTrx)
            {
                trx.Commit(true);
            }
        }
        catch (Exception e)
        {
            pi.SetSummary(Msg.GetMsg(Env.GetCtx(), "ProcessError") + " " + e.Message, true);
            Log.Log(LogLevel.Severe, pi.GetClassName() ?? "", e);
            return false;
        }
        finally
        {
            if (trx is not null && managedTrx)
            {
                if (!success)
                {
                    trx.Rollback();
                }

                trx.Close();
                trx = null;
            }
        }

        return success;
    }

    /// <summary>
    /// Validates and starts a JSR-223 script process.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="pi">Process info.</param>
    /// <param name="trx">Transaction (unused: the evaluation gap precedes its use).</param>
    /// <returns>Always <see langword="false"/>: the script engine is not ported.</returns>
    /// <remarks>
    /// Gap: <c>ProcessUtil.startScriptProcess</c> evaluates the rule through <c>MRule.getScriptEngine()</c>, which needs
    /// the JSR-223 scripting API (<c>javax.script</c>) and is declared as a gap by the ported <c>MRule</c>. The rule
    /// lookup and its "must be JSR 223 and event Process" validation are ported; evaluation then reports
    /// <c>ScriptError</c> and fails.
    /// </remarks>
    private static bool StartScriptProcess(
        IDictionary<string, object?> ctx, ProcessInfo pi, Trx? trx)
    {
        var cmd = pi.GetClassName();
        if (cmd is null)
        {
            pi.SetSummary("ScriptNotFound", true);
            return false;
        }

        var rule = MRule.Get(ctx, cmd.Substring(MRule.SCRIPT_PREFIX.Length));
        if (rule is null)
        {
            Log.Warning(cmd + " not found");
            pi.SetSummary("ScriptNotFound", true);
            return false;
        }

        if (!(rule.EventType == MRule.EVENTTYPE_Process
              && rule.RuleType == MRule.RULETYPE_JSR223ScriptingAPIs))
        {
            Log.Warning(cmd + " must be of type JSR 223 and event Process");
            pi.SetSummary("ScriptNotFound", true);
            return false;
        }

        // GAP: ScriptEngine evaluation (MRule.getScriptEngine / MRule.setContext) is not ported.
        Log.Severe(pi.GetClassName() + " - JSR-223 scripting engine not ported");
        pi.SetSummary("ScriptError", true);
        return false;
    }

    /// <summary>Whether this process is a workflow.</summary>
    /// <returns><see langword="true"/> when an <c>AD_Workflow_ID</c> is set.</returns>
    public bool IsWorkflow() => AD_Workflow_ID > 0;

    /// <summary>Adds a run and its duration to the process statistics.</summary>
    /// <param name="seconds">Duration in seconds.</param>
    public void AddStatistics(int seconds)
    {
        Statistic_Count = Statistic_Count + 1;
        Statistic_Seconds = Statistic_Seconds + seconds;
    }

    /// <summary>Maintains process access and menu/workflow entries after a save.</summary>
    /// <param name="newRecord">Whether this is a new record.</param>
    /// <param name="success">Save success so far.</param>
    /// <returns>The save success.</returns>
    protected override bool AfterSave(bool newRecord, bool success)
    {
        if (newRecord) // Add to all automatic roles.
        {
            var roles = MRole.GetOf(GetCtx(), "IsManual='N'");
            foreach (var role in roles)
            {
                // Java: new MProcessAccess(this, role.getAD_Role_ID()).
                var pa = new MProcessAccess(GetCtx(), 0, Get_TrxName());
                pa.IsReadWrite = "Y"; // MProcessAccess(ctx, 0, trx) default
                pa.SetClientOrg(role);
                pa.Set_ValueOfColumn(X_AD_Process_Access.COLUMNNAME_AD_Process_ID, AD_Process_ID);
                pa.Set_ValueOfColumn(X_AD_Process_Access.COLUMNNAME_AD_Role_ID, role.AD_Role_ID);
                pa.SaveEx();
            }
        }
        // Menu/workflow.
        else if (Is_ValueChanged("IsActive") || Is_ValueChanged("Name")
                 || Is_ValueChanged("Description") || Is_ValueChanged("Help"))
        {
            var isActive = Get_ValueAsBoolean(COLUMNNAME_IsActive);
            var menues = MMenu.Get(GetCtx(), "AD_Process_ID=" + AD_Process_ID, Get_TrxName());
            foreach (var menu in menues)
            {
                menu.IsActive = isActive ? "Y" : "N";
                menu.Name = Name;
                menu.Description = Description;
                menu.SaveEx();
            }

            // MWindow.getWFNodes, inlined: the same generic AD_WF_Node query (returns X_AD_WF_Node records).
            var nodes = new Query(GetCtx(), I_AD_WF_Node.Table_Name, "AD_Process_ID=" + AD_Process_ID, Get_TrxName())
                .List<X_AD_WF_Node>();
            foreach (var node in nodes)
            {
                var changed = false;
                if (node.Get_ValueAsBoolean(X_AD_WF_Node.COLUMNNAME_IsActive) != isActive)
                {
                    node.IsActive = isActive ? "Y" : "N";
                    changed = true;
                }

                if (node.Get_ValueAsBoolean(X_AD_WF_Node.COLUMNNAME_IsCentrallyMaintained))
                {
                    node.Name = Name;
                    node.Description = Description;
                    node.Help = Help;
                    changed = true;
                }

                if (changed)
                {
                    node.SaveEx();
                }
            }
        }

        return success;
    }

    /// <summary>Returns the AD_Process_ID of the process with the given <c>Value</c>.</summary>
    /// <param name="value">Process value.</param>
    /// <param name="trxName">Transaction name.</param>
    /// <returns>The ID, or <c>-1</c> when not found.</returns>
    public static int GetProcess_ID(string value, string? trxName)
        => DB.GetSQLValueEx(trxName, "SELECT AD_Process_ID FROM AD_Process WHERE Value=?", value);

    /// <summary>Copies every setting from <paramref name="source"/> (not name, value or entity type) and saves.</summary>
    /// <param name="source">The process to copy from.</param>
    public void CopyFrom(MProcess source)
    {
        ArgumentNullException.ThrowIfNull(source);

        Log.Log(LogLevel.Fine, "Copying from:" + source + ", to: " + this);
        AccessLevel = source.AccessLevel;
        AD_Form_ID = source.AD_Form_ID;
        AD_PrintFormat_ID = source.AD_PrintFormat_ID;
        AD_ReportView_ID = source.AD_ReportView_ID;
        AD_Workflow_ID = source.AD_Workflow_ID;
        Classname = source.Classname;
        Description = source.Description;
        Help = source.Help;
        IsBetaFunctionality = source.Get_ValueAsBoolean(COLUMNNAME_IsBetaFunctionality) ? "Y" : "N";
        IsDirectPrint = source.Get_ValueAsBoolean(COLUMNNAME_IsDirectPrint) ? "Y" : "N";
        IsReport = source.Get_ValueAsBoolean(COLUMNNAME_IsReport) ? "Y" : "N";
        IsServerProcess = source.Get_ValueAsBoolean(COLUMNNAME_IsServerProcess) ? "Y" : "N";
        JasperReport = source.JasperReport;
        ProcedureName = source.ProcedureName;
        ShowHelp = source.ShowHelp;

        SaveEx();

        // Copy parameters.
        // TODO? Perhaps should delete existing first?
        foreach (var sourcePara in source.GetParametersAsList())
        {
            var targetPara = new MProcessPara(this);
            targetPara.CopyFrom(sourcePara); // Saves automatically
        }
    }

    /// <summary>Runs the process without closing the given transaction (used by the workflow engine).</summary>
    /// <param name="pi">Process info.</param>
    /// <param name="trx">Transaction.</param>
    /// <returns><see langword="true"/> when the process succeeded.</returns>
    public bool ProcessItWithoutTrxClose(ProcessInfo pi, Trx? trx) => ProcessIt(pi, trx, false);

    /// <summary>Returns the average duration of the process in seconds.</summary>
    /// <returns>The estimated seconds, or 0 when the process has never run.</returns>
    public int GetEstimatedSeconds()
    {
        if (Statistic_Count == 0)
        {
            return 0;
        }

        // Else.
        return Statistic_Seconds / Statistic_Count;
    }

    /// <summary>Returns a duplicate of this process.</summary>
    /// <returns>The duplicate, or <see langword="null"/> when the copy failed.</returns>
    /// <remarks>
    /// Java's <c>super.clone()</c> → <see cref="PO.ShallowClone"/>, which clears the transaction but does not deep-copy
    /// the value layers (see the type remarks).
    /// </remarks>
    public MProcess? GetDuplicated()
    {
        try
        {
            return (MProcess)ShallowClone();
        }
        catch (Exception e)
        {
            Log.Warning("Error " + e.Message);
        }

        return null;
    }
}
