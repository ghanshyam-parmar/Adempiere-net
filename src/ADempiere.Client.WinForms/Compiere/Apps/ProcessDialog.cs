using Compiere.Process;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps;

/// <summary>
/// Standalone process dialog: a frame that hosts a <see cref="ProcessPanel"/> for a single process id and acts as its own
/// <see cref="IProcessDialog"/> and <see cref="ASyncProcess"/>. Port of <c>org.compiere.apps.ProcessDialog</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>java.awt.GraphicsConfiguration</c> → <see cref="object"/>? and forwarded to the ported <see cref="CFrame"/>
/// constructor, which keeps the Java <c>super(gc)</c> parameter (the port has no graphics-configuration type).</item>
/// <item><c>enableEvents(AWTEvent.WINDOW_EVENT_MASK)</c> has no WinForms counterpart (the port reacts through the form's
/// events), so the call is not reproduced.</item>
/// <item><c>setVisible(boolean)</c> (focus the parameter panel when shown) → <see cref="Form.OnShown"/>, the WinForms
/// counterpart of the Java override.</item>
/// <item><c>dispose()</c> → <see cref="Dispose(bool)"/>: <c>Env.clearWinContext(windowNo)</c> →
/// <see cref="Env.ClearWinContext(int)"/> on the managed-dispose path, because <see cref="Form.Dispose()"/> is the public
/// counterpart the <see cref="IProcessDialog"/> contract requires.</item>
/// <item><c>setIconImage(Env.getImage("mProcess.gif"))</c> → the <see cref="AIcon"/> glyph (no <c>mProcess.gif</c> in the
/// client resources).</item>
/// <item><c>validate()</c>/<c>getRootPane().setDefaultButton(...)</c> → <see cref="Control.PerformLayout"/> and
/// <see cref="Form.AcceptButton"/>.</item>
/// <item><c>PrintScreenPainter.printScreen(this)</c> → <see cref="PrintScreenPainter.PrintScreen"/>;
/// <c>AEnv.showCenterScreen(this)</c> → <see cref="AEnv.ShowCenterScreen"/>.</item>
/// <item><c>ProcessInfo.INTERFACE_TYPE_SWING</c> and
/// <c>ProcessPanel.COLUMNS_1</c> are the ported constants; <c>parameterPanel.getPanel()</c> →
/// <see cref="ProcessPanel.GetPanel"/>.</item>
/// </list>
/// <para>All Java members are ported: the constructor, <c>processId</c>, <c>windowNo</c>, <c>parameterPanel</c>,
/// <c>jbInit</c>, <c>setVisible</c> (as <see cref="OnShown"/>), <c>dispose</c>, <c>init</c>, <c>printScreen</c>,
/// <c>validateScreen</c>, <c>showCenterScreen</c>, <c>lockUI</c>, <c>unlockUI</c>, <c>isUILocked</c>,
/// <c>executeASync</c>, <c>getParentContainer</c>, <c>isEmbedded</c> and <c>getParentProcess</c>.</para>
/// </remarks>
public class ProcessDialog : CFrame, IProcessDialog, ASyncProcess
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = 790447068287846414L;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(ProcessDialog));

    /// <summary>The process id (Java <c>processId</c>).</summary>
    private readonly int m_processId;

    /// <summary>The window number (Java <c>windowNo</c>).</summary>
    private readonly int m_windowNo;

    /// <summary>The parameter panel (Java <c>parameterPanel</c>).</summary>
    private ProcessPanel? m_parameterPanel;

    /// <summary>
    /// Creates the dialog for a process (Java <c>ProcessDialog(GraphicsConfiguration, int, boolean)</c>).
    /// </summary>
    /// <param name="graphicsConfiguration">the graphics configuration, or <see langword="null"/>.</param>
    /// <param name="AD_Process_ID">the process id.</param>
    /// <param name="isSOTrx">whether the transaction is a sales transaction.</param>
    public ProcessDialog(object? graphicsConfiguration, int AD_Process_ID, bool isSOTrx)
        : base(graphicsConfiguration)
    {
        Log.Info("Process=" + AD_Process_ID + "; SOTrx=" + isSOTrx);
        m_processId = AD_Process_ID;
        m_windowNo = Env.CreateWindowNo(this);
        Env.SetContext(Env.GetCtx(), m_windowNo, "IsSOTrx", isSOTrx ? "Y" : "N");
        try
        {
            InitComponents();
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, string.Empty, ex);
        }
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

    /// <summary>Focuses the parameter panel when the dialog opens (Java <c>setVisible</c>).</summary>
    /// <param name="e">the event arguments.</param>
    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        m_parameterPanel?.GetPanel().Focus();
    }

    /// <summary>Disposes the dialog, clearing its window context (Java <c>dispose</c>).</summary>
    /// <param name="disposing">whether managed resources are released.</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Env.ClearWinContext(m_windowNo);
        }

        base.Dispose(disposing);
    }

    /// <summary>Initialises the parameter panel (Java <c>init</c>).</summary>
    /// <returns>always <see langword="true"/>.</returns>
    public bool Init()
    {
        Log.Config("");
        //	Similar to APanel.actionButton.
        var pi = new ProcessInfo(null, m_processId);
        pi.SetAD_User_ID(Env.GetAD_User_ID(Env.GetCtx()));
        pi.SetAD_Client_ID(Env.GetAD_Client_ID(Env.GetCtx()));
        pi.SetInterfaceType(ProcessInfo.INTERFACE_TYPE_SWING);
        m_parameterPanel = new ProcessPanel(this, m_windowNo, pi, ProcessController.COLUMNS_1);
        //	Set default
        _ = m_parameterPanel.CreateFieldsAndEditors();
        var panel = m_parameterPanel.GetPanel();
        panel.Dock = DockStyle.Fill;
        Controls.Add(panel);

        //	Java pack()s the dialog from its preferred sizes; WinForms needs the size set explicitly (the default 300x300
        //	squeezes the panel and hides the buttons).
        ClientSize = new Size(720, 520);
        MinimumSize = new Size(560, 400);
        StartPosition = FormStartPosition.CenterParent;
        Text = m_parameterPanel.GetName();
        //	Revalidate
        ValidateScreen();
        return true;
    }

    /// <summary>Prints the dialog (Java <c>printScreen</c>).</summary>
    public void PrintScreen() => PrintScreenPainter.PrintScreen(this);

    /// <summary>Validates and lays out the dialog (Java <c>validateScreen</c>).</summary>
    public void ValidateScreen()
    {
        PerformLayout();
        AcceptButton = m_parameterPanel?.GetDefaultButton();
    }

    /// <summary>Shows the dialog centred on the screen (Java <c>showCenterScreen</c>).</summary>
    public void ShowCenterScreen() => AEnv.ShowCenterScreen(this);

    /// <summary>Locks the UI through the parameter panel (Java <c>lockUI</c>).</summary>
    /// <param name="pi">the process info.</param>
    public void LockUI(ProcessInfo pi) => m_parameterPanel?.LockUI(pi);

    /// <summary>Unlocks the UI through the parameter panel (Java <c>unlockUI</c>).</summary>
    /// <param name="pi">the process info.</param>
    public void UnlockUI(ProcessInfo pi) => m_parameterPanel?.UnlockUI(pi);

    /// <summary>Whether the UI is locked (Java <c>isUILocked</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsUILocked() => m_parameterPanel?.IsUILocked() ?? false;

    /// <summary>Executes the process asynchronously (Java <c>executeASync</c>).</summary>
    /// <param name="pi">the process info.</param>
    public void ExecuteASync(ProcessInfo pi) => m_parameterPanel?.ExecuteASync(pi);

    /// <summary>The parent container (Java <c>getParentContainer</c>).</summary>
    /// <returns>this dialog.</returns>
    public object GetParentContainer() => this;

    /// <summary>Whether the dialog is embedded (Java <c>isEmbedded</c>; a standalone dialog is not).</summary>
    /// <returns><see langword="false"/>.</returns>
    public bool IsEmbedded() => false;

    /// <summary>The parent process (Java <c>getParentProcess</c>).</summary>
    /// <returns>this dialog.</returns>
    public ASyncProcess GetParentProcess() => this;
}
