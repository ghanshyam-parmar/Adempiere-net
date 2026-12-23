using Compiere.Process;

namespace Compiere.Util;

/// <summary>
/// ASync Worker for starting methods in classes implementing <see cref="ASyncProcess"/>.
/// Port of <c>org.compiere.util.ASyncWorker</c> (106 Java lines).
/// </summary>
/// <remarks>
/// <para>
/// Java extends <c>java.lang.Thread</c>; .NET's <see cref="Thread"/> is sealed, so the worker owns a thread instead and
/// exposes Java's worker calls as <see cref="Start"/> and <see cref="Join"/>. <see cref="ExecuteSync"/> keeps Java's
/// start-then-join contract.
/// </para>
/// <para>Substitutions and gaps:</para>
/// <list type="bullet">
/// <item><c>SwingUtilities.invokeLater(Runnable)</c> has no counterpart: the port has no Swing event-dispatch thread, so
/// <see cref="ASyncProcess.LockUI"/> and <see cref="ASyncProcess.UnlockUI"/> run directly on the worker thread. A UI
/// layer, when ported, must dispatch them itself (documented gap).</item>
/// <item><c>m_parent.executeASync(m_pi)</c> — CONFLICT: the compiled <see cref="ASyncProcess"/> interface of this port
/// declares only <c>LockUI</c>, <c>UnlockUI</c> and <c>IsUILocked</c>; Java also declares
/// <c>executeASync(ProcessInfo)</c>. That member is missing from the interface and the interface file must not be edited
/// from this staging slice, so the Java call cannot be compiled. It is left as a precisely marked gap in
/// <see cref="Run"/> and reported as a conflict: add <c>void ExecuteASync(ProcessInfo pi);</c> to
/// <c>ASyncProcess.cs</c> and restore the one commented call.</item>
/// <item><c>InterruptedException</c> from <c>Thread.join()</c> → <see cref="ThreadInterruptedException"/>, logged at
/// <see cref="LogLevel.Severe"/> exactly as Java does (Java logs an <c>InterruptedException</c>, not an
/// <c>Exception</c>).</item>
/// <item><c>java.util.logging.Level</c> → <see cref="LogLevel"/>; <c>CLogger</c> is the port's logger.</item>
/// </list>
/// </remarks>
public class ASyncWorker
{
    /// <summary>
    /// Execute method Synchronously.
    /// </summary>
    /// <param name="parent">parent.</param>
    /// <param name="pi">process info.</param>
    /// <returns>result.</returns>
    public static ProcessInfo ExecuteSync(ASyncProcess parent, ProcessInfo pi)
    {
        var worker = new ASyncWorker(parent, pi);
        worker.Start();
        try
        {
            worker.Join();
        }
        catch (ThreadInterruptedException e)	//	Java: InterruptedException
        {
            Log.Log(LogLevel.Severe, "executeSync", e);
        }

        return worker.GetResult();
    }   //  executeSync

    /// <summary>Logger.</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(ASyncWorker));

    /// <summary>
    /// Constructor.
    /// </summary>
    /// <param name="parent">Parent Process.</param>
    /// <param name="pi">process info.</param>
    public ASyncWorker(ASyncProcess parent, ProcessInfo pi)
    {
        m_parent = parent;
        m_pi = pi;
        m_thread = new Thread(Run);
    }   //  ASuncWorker

    private readonly ProcessInfo m_pi;
    private readonly ASyncProcess m_parent;
    private readonly Thread m_thread;

    /// <summary>Starts the worker thread (Java <c>Thread.start()</c>).</summary>
    public void Start()
    {
        m_thread.Start();
    }

    /// <summary>Waits for the worker thread (Java <c>Thread.join()</c>).</summary>
    public void Join()
    {
        m_thread.Join();
    }

    /// <summary>
    /// The Worker Method.
    /// </summary>
    public void Run()
    {
        //	Java: SwingUtilities.invokeLater(new Runnable() { public void run() { m_parent.lockUI(m_pi); } });
        //	GAP: the port has no Swing event-dispatch thread; the call runs directly on this thread.
        m_parent.LockUI(m_pi);

        //	Java calls m_parent.executeASync(m_pi) here. ASyncProcess now declares ExecuteASync.
        m_parent.ExecuteASync(m_pi);

        //	Java: SwingUtilities.invokeLater(new Runnable() { public void run() { m_parent.unlockUI(m_pi); } });
        //	GAP: the port has no Swing event-dispatch thread; the call runs directly on this thread.
        m_parent.UnlockUI(m_pi);
    }   //  run

    /// <summary>
    /// Get Result (usually not used as result is returned via unlockUI).
    /// </summary>
    /// <returns>result.</returns>
    public ProcessInfo GetResult()
    {
        return m_pi;
    }   //  getResult
}   //  ASyncWorker
