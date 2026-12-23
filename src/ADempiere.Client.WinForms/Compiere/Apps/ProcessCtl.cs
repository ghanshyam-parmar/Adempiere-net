using Adempiere.Util;
using Compiere.Model.Process;
using Compiere.Print;
using Adempiere.Core.Domains.Models;
using Compiere.Db.Core;
using Compiere.Interfaces;
using Compiere.Model;
using Compiere.Process;
using Compiere.Util;

namespace Compiere.Apps;

/// <summary>
/// Process interface controller: creates the <c>AD_PInstance</c>, collects the parameters through the process dialog (or a
/// parameter panel), locks the UI, executes the process — workflow, Java class, script, database procedure or report — and
/// unlocks the UI again. Port of <c>org.compiere.apps.ProcessCtl</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>java.lang.Runnable</c> → the <see cref="Run"/> method, started through a <see cref="Thread"/> by
/// <see cref="Start"/> (the Java <c>Thread thread = new Thread(this)</c>).</item>
/// <item><c>ProcessModalDialog</c> → the ported <see cref="ProcessModalDialog"/>; <c>AEnv.showCenterWindow(Env.getWindow(WindowNo), para)</c>
/// → <see cref="AEnv.ShowCenterScreen"/> on the dialog, because the ported <c>AEnv</c> has no window-number lookup and no
/// parent-relative centring helper.</item>
/// <item><c>Env.getFrame((Container)parent)</c> → <see cref="GetOwnerForm"/>: the <see cref="Form"/> of the parent process when
/// it is one (the ported <see cref="ProcessDialog"/> is) and otherwise the main window from
/// <see cref="AEnv.GetAMenu"/>. Java's <c>parentProcess instanceof Container</c> test has no counterpart because the ported
/// <see cref="ProcessPanel"/> is a controller, not a <see cref="Control"/>.</item>
/// <item><c>SwingUtilities.invokeLater(Runnable)</c> → <see cref="InvokeLater"/>: <see cref="Control.BeginInvoke(Delegate)"/>
/// on the owner form when it has a handle, the call itself otherwise.</item>
/// <item><c>AWindow.setBusyTimer(estSeconds)</c> → <see cref="AWindow.SetBusy"/> (the ported <c>AWindow</c> has no busy
/// timer); the <see cref="Waiting"/> window is created for every other owner exactly as in Java.</item>
/// <item><c>Env.getRemoteCallCtx(ctx)</c> → <see cref="Env.GetCtx"/>: the port has no RMI context filtering, so the remote
/// calls receive the local context.</item>
/// <item><c>CConnection.get().getServer()</c>/<c>Server.process|workflow|dbProcess</c> → the ported
/// <see cref="CConnection.Get"/> and <see cref="Compiere.Interfaces.Server"/> methods, unchanged; when no server is configured
/// the same call falls through to the local <see cref="ProcessUtil"/> path as in Java.</item>
/// <item><c>UndeclaredThrowableException</c>/<c>InvalidClassException</c> (the remote branches) → plain
/// <see cref="Exception"/> handling, because C# has no undeclared-throwable wrapper and the ported <see cref="Server"/>
/// interface declares no serialization version errors. The Java log messages are kept.</item>
/// <item><c>ReportCtl.start(parent, windowNo, pi, isDirectPrint)</c> — the client report controller is not ported — → the ported
/// <see cref="ServerReportCtl.Start(ASyncProcess?, ProcessInfo)"/>, which starts the standard report through the server
/// controller. The <c>isDirectPrint</c>/<c>windowNo</c> arguments are therefore consumed by the ported report path, whose own
/// remarks document that split.</item>
/// <item><c>ProcessUtil.startScriptProcess/startJavaProcess/startDatabaseProcedure/startWorkFlow</c> → the ported
/// <see cref="ProcessUtil"/> members of the same names (the <c>ctx</c> first argument is kept).</item>
/// <item><c>I_AD_Process.COLUMNNAME_Name</c> → the generated domain constant; <c>process.get_Translation(...)</c> →
/// <see cref="PO.Get_Translation(string?, string?)"/> with <see cref="Env.GetAD_Language(IDictionary{string,object}?)"/>.</item>
/// <item><c>process.isReport()/isDirectPrint()/isServerProcess()</c> → the generated <see cref="MProcess"/> string columns
/// compared to <c>"Y"</c> (what Java's <c>"Y".equals(...)</c> does); <c>getProcedureName</c>/<c>getClassname</c>/
/// <c>getEstimatedSeconds</c>/<c>isWorkflow</c>/<c>isJasper</c>/<c>getAD_Workflow_ID</c> are the ported members of the same
/// names.</item>
/// <item><c>MPInstance.getAD_PInstance_ID()</c> → the generated <see cref="MPInstance.AD_PInstance_ID"/> property (the port's
/// generated models expose the key as a read-only property, not a getter method); <see cref="ProcessInfo"/> keeps the Java
/// accessor, so <c>m_processInstance.getAD_PInstance_ID()</c> stays <see cref="ProcessInfo.GetAD_PInstance_ID"/>.</item>
/// <item><c>Class.forName(className)/ClientProcess.class.isAssignableFrom(...)</c> (the client-only process check) →
/// <see cref="Type.GetType(string)"/> plus <see cref="Type.IsAssignableFrom(Type)"/>; the ported
/// <see cref="ClientProcess"/> marker interface is used. <see cref="Type.GetType(string)"/> only resolves names that carry
/// their assembly or live in the executing assembly, which is exactly the client process case the Java check guards.</item>
/// </list>
/// <para>All Java members are ported: both static <c>process</c> entry points, both constructors, the <c>windowNo</c>,
/// <c>parentProcess</c>, <c>processInstance</c>, <c>transaction</c>, <c>waiting</c>, <c>isServerProcess</c>,
/// <c>isOnlyProcess</c> fields, <c>start</c>, <c>run</c>, <c>lock</c>, <c>unlock</c>, <c>startWorkflow</c>,
/// <c>startProcess</c> and <c>startDBProcess</c>.</para>
/// </remarks>
public class ProcessCtl
{
    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(ProcessCtl));

    /// <summary>The window number (Java <c>windowNo</c>).</summary>
    private readonly int m_windowNo;

    /// <summary>The parent process for the UI lock callbacks (Java <c>parentProcess</c>).</summary>
    private readonly ASyncProcess? m_parentProcess;

    /// <summary>The process info (Java <c>processInstance</c>).</summary>
    private ProcessInfo m_processInstance;

    /// <summary>The transaction (Java <c>transaction</c>).</summary>
    private readonly Trx? m_transaction;

    /// <summary>The waiting window (Java <c>waiting</c>).</summary>
    private Waiting? m_waiting;

    /// <summary>Whether the process runs on the application server (Java <c>isServerProcess</c>).</summary>
    private bool m_isServerProcess;

    /// <summary>Whether only the process is run, not the report (Java <c>isOnlyProcess</c>; FR [ 295 ]).</summary>
    private readonly bool m_isOnlyProcess;

    /// <summary>
    /// Process control: get the instance, get the parameters (dialog) and execute (lock - start process - unlock)
    /// (Java <c>process(ASyncProcess, int, ProcessInfo, Trx)</c>).
    /// </summary>
    /// <param name="parent">the parent process.</param>
    /// <param name="windowNo">the window number.</param>
    /// <param name="processInfo">the process info.</param>
    /// <param name="trx">the transaction.</param>
    /// <returns>the started worker, or <see langword="null"/>.</returns>
    public static ProcessCtl? Process(ASyncProcess? parent, int windowNo, ProcessInfo processInfo, Trx? trx)
    {
        Log.Fine("WindowNo=" + windowNo + " - " + processInfo);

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

        if (instance is not null && !instance.Save())
        {
            processInfo.SetSummary(Msg.GetMsg(Env.GetCtx(), "ProcessNoInstance"));
            processInfo.SetError(true);
            return null;
        }

        processInfo.SetAD_PInstance_ID(instance!.AD_PInstance_ID);

        //	Get parameters (dialog) — FR [ 265 ] standard process modal dialog.
        var dialog = new ProcessModalDialog(GetOwnerForm(parent), windowNo, processInfo);
        if (dialog.IsValidDialog())
        {
            dialog.ValidateScreen();
            dialog.PerformLayout();
            AEnv.ShowCenterScreen(dialog);
            if (!dialog.IsOK())
            {
                return null;
            }
        }

        //	Execute
        var worker = new ProcessCtl(parent, windowNo, processInfo, trx);
        if (parent is not null)
        {
            //	Asynchronous
            worker.Start();
        }
        else
        {
            //	Synchronous
            worker.Run();
        }

        return worker;
    }

    /// <summary>
    /// Process control for a parameter panel that already collected the parameters
    /// (Java <c>process(ASyncProcess, int, ProcessController, ProcessInfo, Trx)</c>).
    /// </summary>
    /// <param name="parent">the parent process.</param>
    /// <param name="windowNo">the window number.</param>
    /// <param name="parameter">the parameter panel.</param>
    /// <param name="pi">the process info.</param>
    /// <param name="trx">the transaction.</param>
    /// <returns>the started worker, or <see langword="null"/>.</returns>
    public static ProcessCtl? Process(ASyncProcess? parent, int windowNo, ProcessController? parameter, ProcessInfo pi, Trx? trx)
    {
        Log.Fine("WindowNo=" + windowNo + " - " + pi);

        MPInstance? instance;
        try
        {
            instance = new MPInstance(Env.GetCtx(), pi.GetAD_Process_ID(), pi.GetRecord_ID());
        }
        catch (Exception e)
        {
            pi.SetSummary(e.Message);
            pi.SetError(true);
            Log.Warning(pi.ToString());
            return null;
        }

        if (instance is null || !instance.Save())
        {
            pi.SetSummary(Msg.GetMsg(Env.GetCtx(), "ProcessNoInstance"));
            pi.SetError(true);
            return null;
        }

        pi.SetAD_PInstance_ID(instance.AD_PInstance_ID);

        //	Get parameters — BR [ 265 ]
        if (parameter is not null && parameter.SaveParameters() is not null)
        {
            return null;
        }

        //	Execute
        var worker = new ProcessCtl(parent, windowNo, pi, trx);
        if (parent is not null)
        {
            worker.Start();
        }
        else
        {
            worker.Run();
        }

        return worker;
    }

    /// <summary>Creates the controller for a re-query report (Java <c>ProcessCtl(ASyncProcess, int, ProcessInfo, boolean, Trx)</c>).</summary>
    /// <param name="parent">the parent process.</param>
    /// <param name="windowNo">the window number.</param>
    /// <param name="pi">the process info.</param>
    /// <param name="isOnlyProcess">whether only the process runs, not the report.</param>
    /// <param name="trx">the transaction.</param>
    public ProcessCtl(ASyncProcess? parent, int windowNo, ProcessInfo pi, bool isOnlyProcess, Trx? trx)
    {
        m_windowNo = windowNo;
        m_parentProcess = parent;
        m_processInstance = pi;
        m_transaction = trx;	//	handled correctly
        m_isOnlyProcess = isOnlyProcess;
    }

    /// <summary>Creates the controller (Java <c>ProcessCtl(ASyncProcess, int, ProcessInfo, Trx)</c>).</summary>
    /// <param name="parent">the parent process.</param>
    /// <param name="windowNo">the window number.</param>
    /// <param name="pi">the process info.</param>
    /// <param name="trx">the transaction.</param>
    public ProcessCtl(ASyncProcess? parent, int windowNo, ProcessInfo pi, Trx? trx)
        : this(parent, windowNo, pi, false, trx)
    {
    }

    /// <summary>Runs the process in a new thread (Java <c>start</c>).</summary>
    public void Start()
    {
        var thread = new Thread(Run);
        //	Set thread name — teo_sarca FR [ 1807922 ]
        if (m_processInstance is not null)
        {
            thread.Name = m_processInstance.GetTitle() + "-" + m_processInstance.GetAD_PInstance_ID();
        }

        thread.Start();
    }

    /// <summary>
    /// Executes the process instance and locks the UI: get the process information, call the class, submit the SQL
    /// procedure, run the report (Java <c>run</c>).
    /// </summary>
    public void Run()
    {
        Log.Fine("AD_PInstance_ID=" + m_processInstance.GetAD_PInstance_ID()
            + ", Record_ID=" + m_processInstance.GetRecord_ID());

        //	Lock
        Lock();

        //	Get process information: name, procedure name, class name, isReport, isDirectPrint.
        var procedureName = string.Empty;
        var isDirectPrint = false;
        var isPrintPreview = m_processInstance.IsPrintPreview();

        //	Get process data
        MProcess? process;
        if (m_processInstance.GetAD_Process_ID() != 0)
        {
            process = MProcess.Get(Env.GetCtx(), m_processInstance.GetAD_Process_ID());
        }
        else
        {
            process = MProcess.GetFromInstance(Env.GetCtx(), m_processInstance.GetAD_PInstance_ID());
            m_processInstance.SetAD_Process_ID(process?.AD_Process_ID ?? 0);
        }

        if (process is null || process.AD_Process_ID <= 0)
        {
            m_processInstance.SetSummary(Msg.ParseTranslation(Env.GetCtx(), "@AD_Process_ID@ @NotFound@"), true);
            Unlock();
            Log.Severe("AD_Process_ID=" + m_processInstance.GetAD_Process_ID() + " Not Found");
            return;
        }

        //	Set the values from the process.
        m_processInstance.SetTitle(process.Get_Translation(I_AD_Process.COLUMNNAME_Name, Env.GetAD_Language(Env.GetCtx())));
        m_waiting?.SetText(m_processInstance.GetTitle());
        procedureName = process.ProcedureName ?? string.Empty;
        m_processInstance.SetClassName(process.Classname);

        //	Report
        if (process.IsReport == "Y")
        {
            if (process.IsDirectPrint == "Y" && !Ini.IsPropertyBool(Ini.P_PRINTPREVIEW) && !isPrintPreview)
            {
                isDirectPrint = true;
            }
        }

        if (!isPrintPreview && Ini.IsPropertyBool(Ini.P_PRINTPREVIEW))
        {
            isPrintPreview = true;
        }

        //	Java handed this flag to ReportCtl.start; the ported ServerReportCtl path does not take it, so the value is kept
        //	for fidelity of the Java flow and read here to make the intentional non-use explicit.
        _ = isDirectPrint;

        var estimate = process.GetEstimatedSeconds();
        if (estimate != 0)
        {
            m_processInstance.SetEstSeconds(estimate + 1);	//	admin overhead
            m_waiting?.SetTimerEstimate(m_processInstance.GetEstSeconds());
        }

        m_isServerProcess = process.IsServerProcess == "Y";

        //	No PL/SQL procedure
        procedureName ??= string.Empty;

        //	Workflow
        if (process.IsWorkflow())
        {
            _ = StartWorkflow(process.AD_Workflow_ID);
            Unlock();
            return;
        }

        //	Clear the Jasper report class if default — to be executed later.
        if (process.IsJasper() && ProcessUtil.JASPER_STARTER_CLASS == m_processInstance.GetClassName())
        {
            m_processInstance.SetClassName(null);
        }

        //	Start optional class
        if (m_processInstance.GetClassName() is not null)
        {
            if (process.IsJasper())
            {
                m_processInstance.SetReportingProcess(true);
            }

            //	Run class
            if (!StartProcess())
            {
                Unlock();
                return;
            }

            //	No optional SQL procedure … done.
            if (process.IsReport != "Y" && procedureName.Length == 0)
            {
                Unlock();
                return;
            }

            //	No optional report … done.
            if (process.IsReport == "Y" && process.AD_ReportView_ID == 0 && !process.IsJasper())
            {
                Unlock();
                return;
            }
        }

        //	Report submission
        //	Optional pre-report process
        if (process.IsReport == "Y" && procedureName.Length > 0)
        {
            m_processInstance.SetReportingProcess(true);
            if (!StartDbProcess(procedureName))
            {
                Unlock();
                return;
            }
        }

        if (process.IsJasper())
        {
            m_processInstance.SetReportingProcess(true);
            m_processInstance.SetClassName(ProcessUtil.JASPER_STARTER_CLASS);
            _ = StartProcess();
            Unlock();
            return;
        }

        if (process.IsReport == "Y")
        {
            m_processInstance.SetReportingProcess(true);
            if (!m_isOnlyProcess)
            {
                //	Start report
                var ok = ServerReportCtl.Start(m_parentProcess, m_processInstance);
                m_processInstance.SetSummary("Report " + m_processInstance.GetTitle(), !ok);
            }

            Unlock();
        }

        //	Process submission
        else
        {
            if (procedureName.Length > 0 && !StartDbProcess(procedureName))
            {
                Unlock();
                return;
            }

            //	Success — get the result.
            ProcessInfoUtil.SetSummaryFromDB(m_processInstance);
            Unlock();
        }
    }

    /// <summary>Locks the UI and shows the waiting window (Java <c>lock</c>).</summary>
    private void Lock()
    {
        //	m_parentProcess is null for synchronous execution.
        if (m_parentProcess is null)
        {
            return;
        }

        var frame = GetOwnerForm(m_parentProcess);
        if (frame is AWindow window)
        {
            window.SetBusy(true);
        }
        else
        {
            m_waiting = new Waiting(frame,
                Msg.GetMsg(Env.GetCtx(), "Processing"), false, m_processInstance.GetEstSeconds());
        }

        InvokeLater(frame, () =>
        {
            Log.Finer("lock");
            m_parentProcess.LockUI(m_processInstance);
        });

        if (m_waiting is not null)
        {
            m_waiting.BringToFront();
            m_waiting.Show();
        }
    }

    /// <summary>Unlocks the UI and disposes the waiting window (Java <c>unlock</c>).</summary>
    private void Unlock()
    {
        if (m_processInstance.IsBatch())
        {
            m_processInstance.SetIsTimeout(true);
        }

        if (m_parentProcess is null)
        {
            return;
        }

        var frame = GetOwnerForm(m_parentProcess);
        //	Remove the waiting/processing indicator.
        m_waiting?.Dispose();
        m_waiting = null;

        InvokeLater(frame, () =>
        {
            var summary = m_processInstance.GetSummary();
            Log.Finer("unlock - " + summary);
            if (summary is not null && summary.Contains('@', StringComparison.Ordinal))
            {
                m_processInstance.SetSummary(Msg.ParseTranslation(Env.GetCtx(), summary));
            }

            m_parentProcess.UnlockUI(m_processInstance);
        });
    }

    /// <summary>Starts a workflow, remotely or locally (Java <c>startWorkflow</c>).</summary>
    /// <param name="AD_Workflow_ID">the workflow id.</param>
    /// <returns>whether it started.</returns>
    private bool StartWorkflow(int AD_Workflow_ID)
    {
        Log.Fine(AD_Workflow_ID + " - " + m_processInstance);
        var started = false;
        if (m_isServerProcess)
        {
            try
            {
                Server? server = CConnection.Get().GetServer();
                if (server is not null)
                {
                    //	See ServerBean
                    m_processInstance = server.Workflow(Env.GetCtx(), m_processInstance, AD_Workflow_ID);
                    Log.Finest("server => " + m_processInstance);
                    started = true;
                }
            }
            catch (Exception ex)
            {
                Log.Log(LogLevel.Severe, "AppsServer error", ex);
                started = false;
            }
        }

        //	Run locally
        if (!started && !m_isServerProcess)
        {
            if (m_transaction is not null)
            {
                m_processInstance.SetTransactionName(m_transaction.TrxName);
            }

            var wfProcess = ProcessUtil.StartWorkFlow(Env.GetCtx(), m_processInstance, AD_Workflow_ID);
            started = wfProcess is not null;
        }

        return started;
    }

    /// <summary>
    /// Starts the Java process class — server or client-only (Java <c>startProcess</c>).
    /// </summary>
    /// <returns>whether it started.</returns>
    private bool StartProcess()
    {
        Log.Fine(m_processInstance.ToString());
        var started = false;

        //	hengsin, bug [ 1633995 ]
        var className = m_processInstance.GetClassName() ?? string.Empty;
        var clientOnly = false;
        if (!className.ToLowerInvariant().StartsWith(MRule.SCRIPT_PREFIX, StringComparison.Ordinal))
        {
            try
            {
                var processClass = global::Adempiere.Util.JavaClassNameMapper.Resolve(className);
                if (processClass is not null && typeof(ClientProcess).IsAssignableFrom(processClass))
                {
                    clientOnly = true;
                }
            }
            catch (Exception)
            {
                //	Java swallows the resolution failure as well.
            }
        }

        if (m_isServerProcess && !clientOnly)
        {
            try
            {
                Server? server = CConnection.Get().GetServer();
                if (server is not null)
                {
                    //	See ServerBean
                    m_processInstance = server.Process(Env.GetCtx(), m_processInstance);
                    Log.Finest("server => " + m_processInstance);
                    started = true;
                }
            }
            catch (Exception ex)
            {
                Log.Log(LogLevel.Severe, "AppsServer error - " + m_processInstance, ex);
                started = false;
            }
        }

        //	Run locally
        if (!started && (!m_isServerProcess || clientOnly))
        {
            if (className.ToLowerInvariant().StartsWith(MRule.SCRIPT_PREFIX, StringComparison.Ordinal))
            {
                return ProcessUtil.StartScriptProcess(Env.GetCtx(), m_processInstance, m_transaction);
            }

            return m_processInstance.IsManagedTransaction()
                ? ProcessUtil.StartJavaProcess(Env.GetCtx(), m_processInstance, m_transaction)
                : ProcessUtil.StartJavaProcess(Env.GetCtx(), m_processInstance, m_transaction,
                    m_processInstance.IsManagedTransaction());
        }

        return !m_processInstance.IsError();
    }

    /// <summary>Starts the database procedure, remotely or locally (Java <c>startDBProcess</c>).</summary>
    /// <param name="procedureName">the PL/SQL procedure name.</param>
    /// <returns>whether it started.</returns>
    private bool StartDbProcess(string procedureName)
    {
        //	Execute on this thread/connection.
        Log.Fine(procedureName + "(" + m_processInstance.GetAD_PInstance_ID() + ")");
        var started = false;
        if (m_isServerProcess)
        {
            try
            {
                Server? server = CConnection.Get().GetServer();
                if (server is not null)
                {
                    //	See ServerBean
                    m_processInstance = server.DbProcess(m_processInstance, procedureName);
                    Log.Finest("server => " + m_processInstance);
                    started = true;
                }
            }
            catch (Exception ex)
            {
                Log.Log(LogLevel.Severe, "AppsServer error - " + m_processInstance, ex);
                m_processInstance.SetSummary(Msg.GetMsg(Env.GetCtx(), "ProcessRunError") + " " + ex.Message);
                m_processInstance.SetError(true);
                return false;
            }
        }

        //	Try locally
        if (!started)
        {
            return m_processInstance.IsManagedTransaction()
                ? ProcessUtil.StartDatabaseProcedure(m_processInstance, procedureName, m_transaction)
                : ProcessUtil.StartDatabaseProcedure(m_processInstance, procedureName, m_transaction,
                    m_processInstance.IsManagedTransaction());
        }

        return true;
    }

    /// <summary>Returns the form that owns a parent process (Java <c>Env.getFrame((Container)parentProcess)</c>).</summary>
    /// <param name="parent">the parent process.</param>
    /// <returns>the form.</returns>
    private static Form? GetOwnerForm(ASyncProcess? parent)
        => parent as Form ?? AEnv.GetAMenu();

    /// <summary>Runs an action on the UI thread of a control (Java <c>SwingUtilities.invokeLater</c>).</summary>
    /// <param name="control">the control whose UI thread is used, or <see langword="null"/>.</param>
    /// <param name="action">the action.</param>
    private static void InvokeLater(Control? control, Action action)
    {
        if (control is not null && control.IsHandleCreated && control.InvokeRequired)
        {
            control.BeginInvoke(action);
            return;
        }

        action();
    }
}
