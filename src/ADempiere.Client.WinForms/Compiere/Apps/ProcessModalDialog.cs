using Compiere.Process;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps;

/// <summary>
/// Modal dialog that starts a process or a report: it wraps a <see cref="ProcessPanel"/>, forwards the UI lock/unlock
/// callbacks to the process that opened it, and opens the process result when the run finishes. Port of
/// <c>org.compiere.apps.ProcessModalDialog</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>java.awt.Frame</c> → <see cref="Form"/>; <c>Properties</c> → <see cref="IDictionary{TKey,TValue}"/> over
/// <see cref="object"/> (the ported <c>Env.GetCtx()</c> shape).</item>
/// <item><c>CDialog</c> → the ported <see cref="CDialog"/>; <c>setIconImage(Env.getImage("mProcess.gif"))</c> →
/// the <see cref="AIcon"/> glyph, because the client ships no <c>mProcess.gif</c> (the same substitution the ported windows
/// use).</item>
/// <item><c>validate()</c>/<c>getRootPane().setDefaultButton(...)</c> → <see cref="Control.PerformLayout"/> and the form's
/// <see cref="Form.AcceptButton"/> (WinForms has no root pane).</item>
/// <item><c>AEnv.showCenterScreen(this)</c> → the ported <see cref="AEnv.ShowCenterScreen"/>.</item>
/// <item><c>PrintScreenPainter.printScreen(this)</c> → <see cref="PrintScreenPainter.PrintScreen"/>.</item>
/// <item><c>dispose()</c> → <see cref="Dispose(bool)"/>: the Java body (invalidate the dialog, restore the parameter
/// context, dispose) runs on the managed-dispose path, because <see cref="Form.Dispose()"/> is the public counterpart the
/// <see cref="IProcessDialog"/> contract requires.</item>
/// <item><c>processInfo.setInterfaceType(ProcessInfo.INTERFACE_TYPE_SWING)</c> → the ported
/// <see cref="ProcessInfo.SetInterfaceType"/> with the same constant.</item>
/// <item>Every member of <see cref="IProcessDialog"/> and <see cref="ASyncProcess"/> is implemented with the Java body; the
/// interface members carry the Java names (<c>printScreen</c> → <see cref="PrintScreen"/>, …).</item>
/// </list>
/// <para>All Java members are ported: the two public and the one private constructor, <c>aSyncProcess</c>, <c>windowNo</c>,
/// <c>isValid</c>, <c>isOnlyPanel</c>, <c>autoStart</c>, <c>processPanel</c>, <c>processInfo</c>, <c>jbInit</c>,
/// <c>dispose</c>, <c>isValidDialog</c>, <c>init</c>, <c>isOK</c>, <c>printScreen</c>, <c>validateScreen</c>,
/// <c>showCenterScreen</c>, <c>getParentProcess</c>, <c>isEmbedded</c>, <c>getParentContainer</c>, <c>isAutoStart</c>,
/// <c>lockUI</c>, <c>unlockUI</c>, <c>isUILocked</c> and <c>executeASync</c>.</para>
/// </remarks>
public class ProcessModalDialog : CDialog, IProcessDialog, ASyncProcess
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = 6613814452809135635L;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(ProcessModalDialog));

    /// <summary>The parent process that receives the lock/unlock callbacks (Java <c>aSyncProcess</c>).</summary>
    private readonly ASyncProcess? m_aSyncProcess;

    /// <summary>The window number (Java <c>windowNo</c>).</summary>
    private readonly int m_windowNo;

    /// <summary>Whether the dialog is still valid (Java <c>isValid</c>).</summary>
    private bool m_isValid = true;

    /// <summary>Whether the dialog only hosts the panel (Java <c>isOnlyPanel</c>).</summary>
    private readonly bool m_isOnlyPanel;

    /// <summary>Whether the process starts automatically (Java <c>autoStart</c>).</summary>
    private readonly bool m_autoStart;

    /// <summary>The parameter panel (Java <c>processPanel</c>).</summary>
    private ProcessPanel m_processPanel = null!;

    /// <summary>The process info (Java <c>processInfo</c>).</summary>
    private readonly ProcessInfo m_processInfo;

    /// <summary>
    /// Creates the dialog for a process (Java <c>ProcessModalDialog(Properties, Frame, String, ASyncProcess, int, int, int,
    /// int, boolean)</c>).
    /// </summary>
    /// <param name="ctx">the context.</param>
    /// <param name="parent">the parent form.</param>
    /// <param name="title">the title.</param>
    /// <param name="aProcess">the parent process.</param>
    /// <param name="windowNo">the window number.</param>
    /// <param name="AD_Process_ID">the process id.</param>
    /// <param name="tableId">the table id.</param>
    /// <param name="recordId">the record id.</param>
    /// <param name="autoStart">whether the process starts automatically.</param>
    public ProcessModalDialog(IDictionary<string, object?> ctx, Form? parent, string? title,
        ASyncProcess? aProcess, int windowNo, int AD_Process_ID, int tableId, int recordId, bool autoStart)
        : this(ctx, parent, title, aProcess, windowNo, AD_Process_ID, tableId, recordId, autoStart, null, false)
    {
    }

    /// <summary>
    /// Creates the dialog (Java private <c>ProcessModalDialog(…, ProcessInfo, boolean)</c>).
    /// </summary>
    /// <param name="ctx">the context.</param>
    /// <param name="parent">the parent form.</param>
    /// <param name="title">the title.</param>
    /// <param name="aProcess">the parent process.</param>
    /// <param name="WindowNo">the window number.</param>
    /// <param name="processId">the process id.</param>
    /// <param name="tableId">the table id.</param>
    /// <param name="recordId">the record id.</param>
    /// <param name="autoStart">whether the process starts automatically.</param>
    /// <param name="pi">an existing process info, or <see langword="null"/>.</param>
    /// <param name="isOnlyPanel">whether the dialog only hosts the panel.</param>
    private ProcessModalDialog(IDictionary<string, object?> ctx, Form? parent, string? title,
        ASyncProcess? aProcess, int WindowNo, int processId, int tableId, int recordId, bool autoStart,
        ProcessInfo? pi, bool isOnlyPanel)
        : base(parent, title, true)
    {
        _ = ctx;
        Log.Info("Process=" + processId);
        m_isOnlyPanel = isOnlyPanel;
        m_autoStart = autoStart;
        if (pi is null)
        {
            m_aSyncProcess = aProcess;
            m_processInfo = new ProcessInfo(title, processId, tableId, recordId);
        }
        else
        {
            m_processInfo = pi;
        }

        m_windowNo = WindowNo;

        try
        {
            InitComponents();
            _ = Init();
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, string.Empty, ex);
        }
    }

    /// <summary>
    /// Creates the dialog for a process info, as used by <see cref="ProcessCtl"/> (Java
    /// <c>ProcessModalDialog(Frame, int, ProcessInfo)</c>).
    /// </summary>
    /// <param name="frame">the parent frame.</param>
    /// <param name="WindowNo">the window number.</param>
    /// <param name="pi">the process info.</param>
    public ProcessModalDialog(Form? frame, int WindowNo, ProcessInfo pi)
        : this(Env.GetCtx(), frame, pi.GetTitle(), null, WindowNo, pi.GetAD_Process_ID(),
            pi.GetTable_ID(), pi.GetRecord_ID(), false, pi, true)
    {
    }

    /// <summary>Sets the window icon (Java <c>jbInit</c>).</summary>
    private void InitComponents()
    {
        var icon = AIcon.ToImage(AIcon.Next, 16);
        if (icon is not null)
        {
            using var bitmap = new Bitmap(icon);
            using var handle = Icon.FromHandle(bitmap.GetHicon());
            Icon = (Icon)handle.Clone();
        }
    }

    /// <summary>Disposes the dialog, restoring the parameter context first (Java <c>dispose</c>).</summary>
    /// <param name="disposing">whether managed resources are released.</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            m_isValid = false;
            m_processPanel?.RestoreContext();	//	teo_sarca [ 1699826 ]
        }

        base.Dispose(disposing);
    }

    /// <summary>Whether the dialog is still valid (Java <c>isValidDialog</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsValidDialog() => m_isValid;

    /// <summary>Initialises the parameter panel (Java <c>init</c>).</summary>
    /// <returns>always <see langword="true"/>.</returns>
    private bool Init()
    {
        Log.Config("");
        m_processInfo.SetAD_User_ID(Env.GetAD_User_ID(Env.GetCtx()));
        m_processInfo.SetAD_Client_ID(Env.GetAD_Client_ID(Env.GetCtx()));

        //	#1926 — let the process know which interface is used.
        m_processInfo.SetInterfaceType(ProcessInfo.INTERFACE_TYPE_SWING);

        m_processPanel = new ProcessPanel(this, m_windowNo, m_processInfo, ProcessController.COLUMNS_1);
        m_processPanel.SetAutoStart(m_autoStart);
        m_processPanel.SetIsOnlyPanel(m_isOnlyPanel);
        _ = m_processPanel.CreateFieldsAndEditors();

        //	Set default
        var panel = m_processPanel.GetPanel();
        panel.Dock = DockStyle.Fill;
        Controls.Add(panel);

        //	Java pack()s the dialog from its preferred sizes; WinForms needs the size set explicitly (the default 300x300
        //	squeezes the panel and hides the buttons).
        ClientSize = new Size(720, 520);
        MinimumSize = new Size(560, 400);
        StartPosition = FormStartPosition.CenterParent;
        Text = m_processPanel.GetName();
        //	Revalidate
        ValidateScreen();
        return true;
    }

    /// <summary>Whether the parameters were saved correctly (Java <c>isOK</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsOK() => m_processPanel.IsOkPressed();

    /// <summary>Prints the dialog (Java <c>printScreen</c>).</summary>
    public void PrintScreen() => PrintScreenPainter.PrintScreen(this);

    /// <summary>Validates and lays out the dialog (Java <c>validateScreen</c>).</summary>
    public void ValidateScreen()
    {
        PerformLayout();
        AcceptButton = m_processPanel.GetDefaultButton();
    }

    /// <summary>Shows the dialog centred on the screen (Java <c>showCenterScreen</c>).</summary>
    public void ShowCenterScreen() => AEnv.ShowCenterScreen(this);

    /// <summary>The parent process (Java <c>getParentProcess</c>).</summary>
    /// <returns>this dialog.</returns>
    public ASyncProcess GetParentProcess() => this;

    /// <summary>Whether the dialog is embedded (Java <c>isEmbedded</c>; a modal process dialog is).</summary>
    /// <returns><see langword="true"/>.</returns>
    public bool IsEmbedded() => true;

    /// <summary>The parent container (Java <c>getParentContainer</c>).</summary>
    /// <returns>this dialog.</returns>
    public object GetParentContainer() => this;

    /// <summary>Whether the process starts automatically (Java <c>isAutoStart</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsAutoStart() => m_processPanel.IsAutoStart();

    /// <summary>Locks the UI through the parent process (Java <c>lockUI</c>).</summary>
    /// <param name="pi">the process info.</param>
    public void LockUI(ProcessInfo pi) => m_aSyncProcess?.LockUI(pi);

    /// <summary>Unlocks the UI through the parent process and opens the result (Java <c>unlockUI</c>).</summary>
    /// <param name="pi">the process info.</param>
    public void UnlockUI(ProcessInfo pi)
    {
        m_aSyncProcess?.UnlockUI(pi);
        m_processPanel.OpenResult();
    }

    /// <summary>Whether the UI is locked (Java <c>isUILocked</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsUILocked() => m_aSyncProcess?.IsUILocked() ?? false;

    /// <summary>Executes the process asynchronously through the parent process (Java <c>executeASync</c>).</summary>
    /// <param name="pi">the process info.</param>
    public void ExecuteASync(ProcessInfo pi) => m_aSyncProcess?.ExecuteASync(pi);
}
