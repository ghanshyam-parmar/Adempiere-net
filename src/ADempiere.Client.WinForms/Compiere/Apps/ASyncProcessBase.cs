using Compiere.Process;
using Compiere.Util;

namespace Compiere.Apps;

/// <summary>
/// Base class for an <see cref="ASyncProcess"/> that shows a splash window while the process runs: the worker locks the UI
/// (splash up), calls <see cref="ExecuteASync"/> and unlocks it again (splash down). Port of
/// <c>org.compiere.apps.ASyncProcessBase</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>org.compiere.util.Splash</c> → the ported <see cref="Splash"/>; <c>new Splash(Msg.getMsg(...))</c> →
/// <see cref="Splash(string)"/>, and <c>toFront()</c> → <see cref="Form.BringToFront"/>.</item>
/// <item><c>ASyncWorker</c> → the ported <see cref="ASyncWorker"/>; <c>worker.start()</c> →
/// <see cref="ASyncWorker.Start"/>, which keeps Java's lockUI → executeASync → unlockUI order.</item>
/// <item><c>void start()</c> is package-private in Java; the port keeps it <see langword="internal"/> so the class contract is
/// unchanged (only the apps package can start the worker).</item>
/// </list>
/// <para>All Java members are ported: the constructor, <c>m_pi</c>, <c>m_isLocked</c>, <c>m_splash</c>, <c>start</c>,
/// <c>lockUI</c>, <c>unlockUI</c>, <c>isUILocked</c> and the abstract <c>executeASync</c>.</para>
/// </remarks>
public abstract class ASyncProcessBase : ASyncProcess
{
    /// <summary>The process info (Java <c>m_pi</c>).</summary>
    private readonly ProcessInfo m_pi;

    /// <summary>Whether the UI is locked (Java <c>m_isLocked</c>).</summary>
    private bool m_isLocked;

    /// <summary>The splash shown while locked (Java <c>m_splash</c>).</summary>
    private Splash? m_splash;

    /// <summary>Creates the base class (Java <c>ASyncProcessBase(ProcessInfo)</c>).</summary>
    /// <param name="pi">the process info.</param>
    protected ASyncProcessBase(ProcessInfo pi) => m_pi = pi;

    /// <summary>Starts the asynchronous worker (Java <c>start</c>).</summary>
    internal void Start()
    {
        if (IsUILocked())	//	don't start twice
        {
            return;
        }

        var worker = new ASyncWorker(this, m_pi);
        worker.Start();		//	calls lockUI, executeASync, unlockUI
    }

    /// <summary>Locks the UI and shows the splash, called by the worker before processing (Java <c>lockUI</c>).</summary>
    /// <param name="pi">the process info.</param>
    public void LockUI(ProcessInfo pi)
    {
        _ = pi;
        m_isLocked = true;
        m_splash = new Splash(Msg.GetMsg(Env.GetCtx(), "Processing"));
        m_splash.BringToFront();
    }

    /// <summary>Unlocks the UI and disposes the splash, called by the worker when processing is done (Java <c>unlockUI</c>).</summary>
    /// <param name="pi">the process info.</param>
    public void UnlockUI(ProcessInfo pi)
    {
        _ = pi;
        m_isLocked = false;
        m_splash?.Dispose();
        m_splash = null;
    }

    /// <summary>Whether the UI is locked (Java <c>isUILocked</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsUILocked() => m_isLocked;

    /// <summary>The method executed asynchronously, called by the worker (Java abstract <c>executeASync</c>).</summary>
    /// <param name="pi">the process info.</param>
    public abstract void ExecuteASync(ProcessInfo pi);
}
