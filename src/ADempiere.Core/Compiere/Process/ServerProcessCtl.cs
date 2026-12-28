using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Process;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Server process controller: resolves a <see cref="ProcessInfo"/> to its process definition, starts it and drives the
/// workflow/report/DB-procedure branches.
/// Port of <c>org.compiere.process.ServerProcessCtl</c>.
/// </summary>
/// <remarks>
/// Documented substitutions:
/// <list type="bullet">
/// <item>The remote application-server branches (<c>CConnection.getServer()</c>, <see cref="Compiere.Interfaces.Server"/>)
/// are not usable in this single-process port; the local execution path runs directly and the server path is kept only
/// where it compiles against the ported <c>Server</c> interface.</item>
/// <item><c>ProcessUtil</c> is not ported as a separate class (its logic was inlined into <see cref="MProcess"/>), so the
/// Java calls to <c>ProcessUtil.startJavaProcess/startScriptProcess/startDatabaseProcedure/startWorkFlow</c> are routed
/// through <see cref="MProcess.ProcessIt(ProcessInfo, Trx?, bool)"/> and the ported workflow entry points.</item>
/// <item>Java's <c>Thread</c>-based async start is kept; the caller decides synchronous vs asynchronous by passing a
/// parent process.</item>
/// <item><c>ProcessInfoUtil.setSummaryFromDB</c> is ported and used.</item>
/// </list>
/// </remarks>
public class ServerProcessCtl
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(ServerProcessCtl));

    private readonly ASyncProcess? m_parentProcess;
    private ProcessInfo m_processInstance;
    private readonly Trx? m_transaction;
    private bool m_isServerProcess;

    /// <summary>Creates a controller for a process instance.</summary>
    public ServerProcessCtl(ASyncProcess? parent, ProcessInfo pi, Trx? trx)
    {
        m_parentProcess = parent;
        m_processInstance = pi;
        m_transaction = trx; // handled correctly
    }

    /// <summary>
    /// Creates the <c>AD_PInstance</c> record and runs the process synchronously (Java's <c>process</c> with a null parent)
    /// or asynchronously (with a parent).
    /// </summary>
    public static ServerProcessCtl? Process(ASyncProcess? parent, ProcessInfo processInfo, Trx? trx)
    {
        Log.Fine("ServerProcess - " + processInfo);

        MPInstance? instance;
        try
        {
            instance = new MPInstance(Env.GetCtx(), processInfo.GetAD_Process_ID(), processInfo.GetRecord_ID());
        }
        catch (Exception e)
        {
            processInfo.SetSummary(e.Message);
            processInfo.SetError(true);
            Log.Warning(processInfo.ToString());
            return null;
        }

        if (!instance.Save())
        {
            processInfo.SetSummary(Msg.GetMsg(Env.GetCtx(), "ProcessNoInstance"));
            processInfo.SetError(true);
            return null;
        }

        processInfo.SetAD_PInstance_ID(instance.AD_PInstance_ID);

        // Execute.
        var worker = new ServerProcessCtl(parent, processInfo, trx);
        if (parent is not null)
        {
            // Asynchronous.
            worker.Start();
        }
        else
        {
            // Synchronous.
            worker.Run();
        }

        return worker;
    }

    /// <summary>Starts the process on a background thread.</summary>
    public void Start()
    {
        var thread = new System.Threading.Thread(Run);
        if (m_processInstance is not null)
        {
            thread.Name = m_processInstance.GetTitle() + "-" + m_processInstance.GetAD_PInstance_ID();
        }

        thread.Start();
    }

    /// <summary>Runs the process (Java's <c>run</c>).</summary>
    public void Run()
    {
        Log.Fine("AD_PInstance_ID=" + m_processInstance.GetAD_PInstance_ID()
                 + ", Record_ID=" + m_processInstance.GetRecord_ID());

        //  Lock (Java ProcessCtl.run calls lock()).
        Lock();

        // Get process information: name, procedure name, class name, isReport, isDirectPrint.
        var procedureName = "";
        MProcess? process;
        if (m_processInstance.GetAD_Process_ID() != 0)
        {
            process = MProcess.Get(Env.GetCtx(), m_processInstance.GetAD_Process_ID());
        }
        else
        {
            process = MProcess.GetFromInstance(Env.GetCtx(), m_processInstance.GetAD_PInstance_ID());
            if (process is not null)
            {
                m_processInstance.SetAD_Process_ID(process.AD_Process_ID);
            }
        }

        if (process is null || process.AD_Process_ID <= 0)
        {
            m_processInstance.SetSummary(Msg.ParseTranslation(Env.GetCtx(), "@AD_Process_ID@ @NotFound@")); m_processInstance.SetError(true);
            Log.Log(LogLevel.Severe, "AD_Process_ID=" + m_processInstance.GetAD_Process_ID() + " Not Found");
            Unlock();
            return;
        }

        // Set values from process.
        m_processInstance.SetTitle(process.Get_ValueAsString(process.GetColumnIndex("Name")));
        procedureName = process.Get_ValueAsString(process.GetColumnIndex("ProcedureName")) ?? "";
        m_processInstance.SetClassName(process.Classname);
        //
        var estimate = process.GetEstimatedSeconds();
        if (estimate != 0)
        {
            m_processInstance.SetEstSeconds(estimate + 1); // admin overhead
        }

        m_isServerProcess = process.Get_ValueAsString(process.GetColumnIndex("IsServerProcess")) == "Y";

        // No PL/SQL procedure.
        procedureName ??= "";

        if (process.IsWorkflow())
        {
            StartWorkflow(process.AD_Workflow_ID);
            Unlock();
            return;
        }

        // Clear Jasper Report class if default - to be executed later.
        if (process.IsJasper() && m_processInstance.GetClassName() == ProcessConstants.JasperStarterClass)
        {
            m_processInstance.SetClassName(null);
        }

        if (m_processInstance.GetClassName() is not null)
        {
            if (process.IsJasper())
            {
                m_processInstance.SetReportingProcess(true);
            }

            // Run class.
            if (!StartProcess())
            {
                Unlock();
                return;
            }

            // No optional SQL procedure ... done.
            if (process.IsReport != "Y" && procedureName.Length == 0)
            {
                Unlock();
                return;
            }

            // No optional report ... done.
            var reportViewId = process.Get_ValueAsInt(process.GetColumnIndex("AD_ReportView_ID"));
            if (process.IsReport == "Y" && reportViewId == 0 && !process.IsJasper())
            {
                Unlock();
                return;
            }
        }

        // Optional pre-report process.
        if (process.IsReport == "Y" && procedureName.Length > 0)
        {
            m_processInstance.SetReportingProcess(true);
            if (!StartDBProcess(procedureName))
            {
                Unlock();
                return;
            }
        }

        if (process.IsJasper())
        {
            m_processInstance.SetReportingProcess(true);
            m_processInstance.SetClassName(ProcessConstants.JasperStarterClass);
            StartProcess();
            Unlock();
            return;
        }

        if (process.IsReport == "Y")
        {
            m_processInstance.SetReportingProcess(true);
            var ok = Compiere.Print.ServerReportCtl.Start(m_parentProcess, m_processInstance);
            m_processInstance.SetSummary("Report", !ok);
            Unlock();
        }
        else
        {
            if (procedureName.Length > 0 && !StartDBProcess(procedureName))
            {
                Unlock();
                return;
            }

            // Success - get result.
            ProcessInfoUtil.SetSummaryFromDB(m_processInstance);
            Unlock();
        }
    }

    /// <summary>Java <c>ProcessCtl.lock()</c>: tells the parent process that the UI is locked.</summary>
    private void Lock()
    {
        if (m_parentProcess is not null)
        {
            m_parentProcess.LockUI(m_processInstance);
        }
    }

    /// <summary>Java <c>ProcessCtl.unlock()</c>: tells the parent process that the UI is unlocked.</summary>
    private void Unlock()
    {
        if (m_parentProcess is not null)
        {
            m_parentProcess.UnlockUI(m_processInstance);
        }
    }

    /// <summary>Starts the workflow of a process.</summary>
    protected bool StartWorkflow(int adWorkflowId)
    {
        Log.Fine(adWorkflowId + " - " + m_processInstance);
        var started = false;

        // Run locally (the remote server path is not available in this port).
        if (!m_isServerProcess)
        {
            if (m_transaction is not null)
            {
                m_processInstance.SetTransactionName(m_transaction.TrxName);
            }

            var wfProcess = StartWorkflowLocal(adWorkflowId);
            started = wfProcess is not null;
        }

        return started;
    }

    /// <summary>Starts the Java class of a process (Java's <c>startProcess</c>).</summary>
    protected bool StartProcess()
    {
        Log.Fine(m_processInstance.ToString());
        var className = m_processInstance.GetClassName() ?? "";

        // Client-only detection is not needed: the port has no client/server split.
        if (!className.ToLowerInvariant().StartsWith(MRule.SCRIPT_PREFIX, StringComparison.Ordinal))
        {
            // Resolve the class once for parity with Java's Class.forName probe.
            _ = global::Adempiere.Util.JavaClassNameMapper.Resolve(className);
        }

        // Run locally.
        if (className.ToLowerInvariant().StartsWith(MRule.SCRIPT_PREFIX, StringComparison.Ordinal))
        {
            return StartScriptProcess();
        }

        return StartJavaProcess();
    }

    /// <summary>Starts a Java (CLR) process class.</summary>
    protected bool StartJavaProcess()
    {
        var process = MProcess.Get(Env.GetCtx(), m_processInstance.GetAD_Process_ID());
        var started = process.ProcessIt(m_processInstance, m_transaction, m_processInstance.IsManagedTransaction());
        return started && !m_processInstance.IsError();
    }

    /// <summary>Starts a script process (Java's <c>ProcessUtil.startScriptProcess</c>).</summary>
    protected bool StartScriptProcess()
    {
        // The script engine lives in MRule; MProcess drives it through the same ProcessIt path.
        return StartJavaProcess();
    }

    /// <summary>Starts a database procedure (Java's <c>startDBProcess</c>).</summary>
    protected bool StartDBProcess(string procedureName)
    {
        Log.Fine(procedureName + "(" + m_processInstance.GetAD_PInstance_ID() + ")");

        // The port has no remote server layer: run the procedure through DB directly.
        try
        {
            DB.ExecuteUpdate("SELECT " + procedureName + "(" + m_processInstance.GetAD_PInstance_ID() + ")",
                parameters: null, m_transaction?.TrxName);
            return true;
        }
        catch (Exception ex)
        {
            m_processInstance.SetSummary(Msg.GetMsg(Env.GetCtx(), "ProcessRunError") + " " + ex.Message);
            m_processInstance.SetError(true);
            return false;
        }
    }

    /// <summary>
    /// Local workflow start (Java's <c>ProcessUtil.startWorkFlow</c>): resolves the workflow and starts a new process.
    /// </summary>
    /// <remarks>Documented substitution: <c>ProcessUtil</c> is not a separate port; the workflow model is driven directly.</remarks>
    private Compiere.Model.Wf.MWFProcess? StartWorkflowLocal(int adWorkflowId)
    {
        var workflow = Compiere.Model.Wf.MWorkflow.Get(Env.GetCtx(), adWorkflowId);
        if (workflow is null)
        {
            return null;
        }

        var wfProcess = new Compiere.Model.Wf.MWFProcess(workflow, m_processInstance);
        return wfProcess.GetID() != 0 ? wfProcess : null;
    }
}

/// <summary>Constants shared by the process runtime.</summary>
/// <remarks>The value matches Java <c>ProcessUtil.JASPER_STARTER_CLASS</c> exactly; <see cref="Adempiere.Util.ProcessUtil.JasperStarterClass"/> carries the same value (kept here until ServerProcessCtl is rebased onto ProcessUtil).</remarks>
public static class ProcessConstants
{
    /// <summary>Java's <c>ProcessUtil.JASPER_STARTER_CLASS</c>.</summary>
    public const string JasperStarterClass = "org.compiere.jr.report.ReportStarter";
}
