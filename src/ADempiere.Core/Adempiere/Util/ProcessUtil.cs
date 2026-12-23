using Compiere.Model;
using Compiere.Model.Process;
using Compiere.Model.Wf;
using Compiere.Process;
using Compiere.Util;

namespace Adempiere.Util;

/// <summary>
/// Static helpers that start a process: a database (PL/SQL) procedure, a Java (CLR) process class, a JSR-223 script or
/// a workflow.
/// Port of <c>org.adempiere.util.ProcessUtil</c> (336 Java lines).
/// </summary>
/// <remarks>
/// <para>Java-to-C# substitutions used by this file:</para>
/// <list type="bullet">
/// <item><description><c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/> to
/// <see cref="object"/> (nullable values); <c>ProcessInfo</c>, <c>Trx</c>, <c>DB</c>, <c>Msg</c>, <c>Env</c>,
/// <c>CLogger</c>, <c>MProcess</c>, <c>MRule</c>, <c>MWorkflow</c> and <c>MWFProcess</c> are the already-ported
/// types.</description></item>
/// <item><description><c>java.util.logging.Level</c> → <see cref="LogLevel"/>; <c>log.log(Level.X, msg, ex)</c> →
/// <see cref="CLogger.Log(LogLevel, string, Exception)"/> and <c>log.log(Level.X, msg)</c> →
/// <see cref="CLogger.Warning(string)"/>/<see cref="CLogger.Severe(string)"/>.</description></item>
/// <item><description><c>DB.prepareCall(sql, ResultSet.CONCUR_UPDATABLE, trxName)</c> plus
/// <c>cstmt.setInt(1, …)</c> → <c>DB.PrepareStatement(sql, parameters, trxName)</c> with the port's positional
/// <c>?</c> binding, then <c>ExecuteUpdate()</c>; <c>DB.close(cstmt)</c> → the statement's <c>using</c> scope. The
/// updatable-result-set hint has no ADO.NET counterpart and is not needed for a procedure call.</description></item>
/// <item><description><c>Class&lt;?&gt;</c> → <see cref="Type"/>; <c>Class.forName/getClassLoader().loadClass</c> →
/// <see cref="Type.GetType(string, bool)"/> plus an assembly lookup of this type (the port has no context class
/// loader, so the branch that falls back to <c>ProcessUtil.class.getClassLoader()</c> is folded into that lookup, as in
/// the ported <c>MProcess.StartJavaProcess</c>). <c>getDeclaredConstructor().newInstance()</c> →
/// <see cref="Activator.CreateInstance(Type)"/>. Because <see cref="Type.GetType(string, bool)"/> returns
/// <see langword="null"/> instead of throwing <c>ClassNotFoundException</c>, the class-not-found branch is reported
/// from the null result. When no class name can be derived at all, Java's <c>loadClass(null)</c> throws a
/// <c>NullPointerException</c> out of the method; the port's lookup throws <see cref="ArgumentNullException"/> for the
/// null argument, which the same guard reports as <c>ClassNotFound</c> (identical to the inlined copy in
/// <c>MProcess</c>).</description></item>
/// <item><description><c>e.getLocalizedMessage()</c> → <see cref="Exception.Message"/>.</description></item>
/// <item><description>Java's <c>@Deprecated</c> → <see cref="ObsoleteAttribute"/>; Java's <c>public final class</c> with
/// a private constructor and only static members → a C# <c>static class</c> (a static class cannot declare the private
/// instance constructor, which existed only to prevent instantiation).</description></item>
/// <item><description>Java's <c>trx = null</c> at the end of the <c>finally</c> block of <c>startJavaProcess</c> is a
/// dead assignment to a parameter (nothing reads it afterwards) and is omitted.</description></item>
/// </list>
/// <para>
/// Java line coverage: 39-336. Ported in full except the JSR-223 script evaluation block (Java 220-279) and the
/// deferred workflow start calls (Java 315-319); both are recorded below with their substitutes.
/// </para>
/// <para>
/// <b>Script process gap.</b> <c>startScriptProcess</c> (Java 201-310) obtains a <c>javax.script.ScriptEngine</c> from
/// <c>MRule.getScriptEngine()</c>, fills it through <c>MRule.setContext(engine, ctx, 0)</c> and
/// <c>engine.put(MRule.ARGUMENTS_PREFIX + …, value)</c>, and evaluates it with <c>engine.eval(rule.getScript())</c>.
/// The ported <see cref="MRule"/> declares <c>getScriptEngine()</c> and <c>setContext(ScriptEngine, …)</c> as documented
/// gaps (they need <c>javax.script</c>, which has no .NET counterpart in this port), so the engine binding and
/// evaluation block cannot compile. The rule lookup, the "must be JSR 223 and event Process" validation and the failure
/// post-processing (<c>rollback</c> + <c>close</c>, Java 302-308) are ported; evaluation reports <c>ScriptError</c> and
/// returns <see langword="false"/>, exactly like the ported <c>MProcess</c> script branch. Since the engine is never
/// reached, the parameter loading and mapping of Java 238-268 (the <c>ProcessInfoUtil.setParameterFromDB</c> call and
/// the <c>engine.put</c> loop, including <c>BigDecimal</c> → <c>decimal</c> for <c>_ID</c> parameters, which Java
/// narrows with <c>intValue()</c>) and the <c>Trx.get(...)</c> created when no transaction is passed (Java 229-230) are
/// not reached either.
/// </para>
/// <para>
/// <b>Workflow gap.</b> <c>startWorkFlow</c> (Java 312-322) calls <c>MWorkflow.start(pi)</c> when
/// <c>pi.isBatch()</c> and <c>MWorkflow.startWait(pi)</c> otherwise. Both are documented gaps of the ported
/// <see cref="MWorkflow"/> (they are deferred with the <c>MWFActivity</c> batch, whose port explicitly asks for that
/// deferral). The substitute is the same one used by the ported <c>ServerProcessCtl</c>: resolve the workflow and
/// create the <see cref="MWFProcess"/> through its new-record constructor, which is what Java's <c>start</c> does before
/// it starts work. The returned process is therefore created but not started, and the <c>isBatch</c> branch selection
/// collapses. Java's <c>start</c> returns <see langword="null"/> for an invalid workflow; the ported
/// <see cref="MWFProcess"/> constructor throws <see cref="InvalidOperationException"/> instead.
/// </para>
/// <para>
/// <b>Rebasing note.</b> <c>ServerProcessCtl</c> and <c>MProcess</c> currently inline private copies of
/// <c>startJavaProcess</c>, <c>startDatabaseProcedure</c> and <c>startScriptProcess</c> (and <c>ServerProcessCtl</c>
/// inlines the workflow start) because this class did not exist yet. Once this staged class is integrated they can
/// rebase onto <see cref="StartJavaProcess(IDictionary{string, object?}, ProcessInfo, Trx?, bool)"/>,
/// <see cref="StartDatabaseProcedure(ProcessInfo, string, Trx?, bool)"/>,
/// <see cref="StartScriptProcess(IDictionary{string, object?}, ProcessInfo, Trx?)"/> and
/// <see cref="StartWorkFlow(IDictionary{string, object?}, ProcessInfo, int)"/>; the private duplicates then become
/// redundant. <c>MProcess</c> inlines the same Java constant privately; it can use
/// <see cref="JASPER_STARTER_CLASS"/> instead. The ported <c>ProcessConstants.JasperStarterClass</c> carries
/// <c>"org.compiere.report.ReportStarter"</c>, whereas Java's <c>ProcessUtil</c> value (kept here) is
/// <c>"org.compiere.jr.report.ReportStarter"</c>.
/// </para>
/// </remarks>
public static class ProcessUtil
{
    /// <summary>Jasper starter class (Java <c>JASPER_STARTER_CLASS</c>).</summary>
    public const string JASPER_STARTER_CLASS = "org.compiere.jr.report.ReportStarter";

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(ProcessUtil));

    /// <summary>Starts a database procedure with a managed transaction.</summary>
    /// <param name="processInfo">Process info (its <c>AD_PInstance_ID</c> is the procedure argument).</param>
    /// <param name="procedureName">Procedure name.</param>
    /// <param name="trx">Transaction, or <see langword="null"/>.</param>
    /// <returns><see langword="true"/> when the procedure ran successfully.</returns>
    public static bool StartDatabaseProcedure(ProcessInfo processInfo, string procedureName, Trx? trx)
        => StartDatabaseProcedure(processInfo, procedureName, trx, true);

    /// <summary>Starts a database procedure.</summary>
    /// <param name="processInfo">Process info (its <c>AD_PInstance_ID</c> is the procedure argument).</param>
    /// <param name="procedureName">Procedure name.</param>
    /// <param name="trx">Transaction, or <see langword="null"/>.</param>
    /// <param name="managedTrx"><see langword="false"/> when the transaction is managed by the caller (it is then not
    /// committed, rolled back or closed here).</param>
    /// <returns><see langword="true"/> when the procedure ran successfully.</returns>
    public static bool StartDatabaseProcedure(ProcessInfo processInfo, string procedureName, Trx? trx, bool managedTrx)
    {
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
            // Java: DB.prepareCall(sql, ResultSet.CONCUR_UPDATABLE, trxName); cstmt.setInt(1, …); executeUpdate().
            using var cstmt = DB.PrepareStatement(
                sql, new object?[] { processInfo.GetAD_PInstance_ID() }, trxName);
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
            // Java closes the statement first (DB.close(cstmt)) and then the transaction; the using declaration above
            // closes the statement when its scope ends, before this block runs.
            if (trx is not null && managedTrx)
            {
                trx.Close();
            }
        }

        return true;
    }

    /// <summary>Starts a Java class process using the current context.</summary>
    /// <param name="pi">Process info.</param>
    /// <param name="trx">Transaction, or <see langword="null"/>.</param>
    /// <returns><see langword="true"/> when the process succeeded.</returns>
    [Obsolete("Use the overload that takes an explicit context.")]
    public static bool StartJavaProcess(ProcessInfo pi, Trx? trx)
        => StartJavaProcess(Env.GetCtx(), pi, trx);

    /// <summary>Starts a Java class process with a managed transaction.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="pi">Process info (its class name selects the process).</param>
    /// <param name="trx">Transaction, or <see langword="null"/>.</param>
    /// <returns><see langword="true"/> when the process succeeded.</returns>
    public static bool StartJavaProcess(IDictionary<string, object?> ctx, ProcessInfo pi, Trx? trx)
        => StartJavaProcess(ctx, pi, trx, true);

    /// <summary>Starts a Java class process.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="pi">Process info (its class name selects the process).</param>
    /// <param name="trx">Transaction, or <see langword="null"/>.</param>
    /// <param name="managedTrx"><see langword="false"/> when the transaction is managed by the caller (it is then not
    /// committed, rolled back or closed here).</param>
    /// <returns><see langword="true"/> when the process succeeded.</returns>
    public static bool StartJavaProcess(
        IDictionary<string, object?> ctx, ProcessInfo pi, Trx? trx, bool managedTrx)
    {
        var className = pi.GetClassName();
        if (className is null)
        {
            // Java: new MProcess(ctx, pi.getAD_Process_ID(), trx.getTrxName()).
            var proc = new MProcess(ctx, pi.GetAD_Process_ID(), trx?.TrxName);
            if (proc.JasperReport is not null)
            {
                className = JASPER_STARTER_CLASS;
            }
        }

        // Get class (Java: context class loader, falling back to this class' loader).
        Type? processClass;
        try
        {
            //	The dictionary stores the Java class name (org.compiere.process.X); the ported type lives in the C# namespace
            //	Compiere.Process.X. JavaClassNameMapper performs that mapping — Type.GetType alone can never find it.
            processClass = JavaClassNameMapper.Resolve(className, typeof(ProcessUtil).Assembly);
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Warning, className ?? "", ex);
            pi.SetSummary("ClassNotFound", true);
            return false;
        }

        // Get process.
        if (processClass is null)
        {
            pi.SetSummary("No Instance for " + pi.GetClassName(), true);
            return false;
        }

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
            // The ported ProcessCall declares a non-nullable Trx; Java passes the (possibly null) transaction through.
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
            }
        }

        return success;
    }

    /// <summary>Validates and starts a JSR-223 script process.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="pi">Process info (its class name is the script prefix followed by the <c>AD_Rule</c> value).</param>
    /// <param name="trx">Transaction, or <see langword="null"/>.</param>
    /// <returns>Always <see langword="false"/>: the script engine is a documented gap of the ported
    /// <see cref="MRule"/>, so the script cannot be evaluated (see the type remarks).</returns>
    public static bool StartScriptProcess(IDictionary<string, object?> ctx, ProcessInfo pi, Trx? trx)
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

        // GAP: engine.put(...) for the context, arguments and parameters plus engine.eval(rule.getScript()) (Java
        // 220-279) need MRule.getScriptEngine()/MRule.setContext(ScriptEngine, …) and javax.script.
        Log.Severe(pi.GetClassName() + " - JSR-223 scripting engine not ported");
        pi.SetSummary("ScriptError", true);

        // Java's failure post-processing (302-308): roll back and close the transaction.
        if (trx is not null)
        {
            trx.Rollback();
            trx.Close();
        }

        return false;
    }

    /// <summary>Starts the workflow of a process.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="pi">Process info.</param>
    /// <param name="adWorkflowId"><c>AD_Workflow_ID</c>.</param>
    /// <returns>The created workflow process, or <see langword="null"/> when the workflow was not found.</returns>
    /// <remarks>Java's <c>start</c>/<c>startWait</c> are documented gaps of the ported <see cref="MWorkflow"/>; the
    /// process is created but not started (see the type remarks).</remarks>
    public static MWFProcess? StartWorkFlow(IDictionary<string, object?> ctx, ProcessInfo pi, int adWorkflowId)
    {
        var wf = MWorkflow.Get(ctx, adWorkflowId);

        // Java: if (pi.isBatch()) wfProcess = wf.start(pi); else wfProcess = wf.startWait(pi);
        MWFProcess? wfProcess = null;
        if (wf is not null)
        {
            wfProcess = new MWFProcess(wf, pi);
        }

        Log.Fine(pi.ToString());
        return wfProcess;
    }

    /// <summary>Starts a Java class process without closing the given transaction (used from the workflow engine).</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="pi">Process info.</param>
    /// <param name="trx">Transaction.</param>
    /// <returns><see langword="true"/> when the process succeeded.</returns>
    public static bool StartJavaProcessWithoutTrxClose(IDictionary<string, object?> ctx, ProcessInfo pi, Trx? trx)
        => StartJavaProcess(ctx, pi, trx, false);
}
