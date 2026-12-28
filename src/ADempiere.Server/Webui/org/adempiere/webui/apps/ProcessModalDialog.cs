using Component = org.adempiere.webui.component;
using Compiere.Model;
using Compiere.Process;
using Compiere.Util;

namespace org.adempiere.webui.apps;

/// <summary>
/// Port of <c>org.adempiere.webui.apps.ProcessModalDialog</c> (Java 267 lines): the modal process dialog. It hosts a
/// <see cref="ProcessPanel"/> for the process parameters, sizes itself from the panel's row count, forwards the
/// UI-lock/async callbacks of the <see cref="ASyncProcess"/> contract to the caller's async process and exposes the
/// OK-pressed state of the panel.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item>The ZK Page bindings (<c>setPage</c>/<c>doModal</c>) are not ported; the four-argument constructor takes the
/// <see cref="ProcessInfo"/> the port's callers build themselves (Java builds it from process/table/record IDs).</item>
/// <item><c>getFirstChild().setVisible(false)</c> in <see cref="isValidDialog"/> cannot be expressed (the port's
/// <see cref="Component.Window"/> has no first-child accessor); the rest of the auto-start branch is kept.</item>
/// <item><c>processPanel.isOkPressed()</c> is the ported Pascal <see cref="ProcessController.IsOkPressed"/>.</item>
/// </list>
/// </remarks>
public class ProcessModalDialog : Component.Window, IZKProcessDialog, ASyncProcess
{
    /// <summary>Minimum height (Java <c>MINHEIGHT</c>).</summary>
    private const int MINHEIGHT = 170;

    /// <summary>Row height (Java <c>ROWHEIGHT</c>).</summary>
    private const int ROWHEIGHT = 36;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(ProcessModalDialog));

    /// <summary>The window number.</summary>
    public int windowNo { get; }

    /// <summary>The process info (Java <c>processInfo</c>).</summary>
    public ProcessInfo? processInfo { get; }

    /// <summary>Auto start.</summary>
    public bool autoStart { get; }

    /// <summary>Java <c>onlyPanel</c>.</summary>
    private readonly bool onlyPanel = true;

    /// <summary>Java <c>aSyncProcess</c> (the ASyncProcess passed to the ctor).</summary>
    private readonly ASyncProcess? aSyncProcess;

    /// <summary>Java <c>processPanel</c>.</summary>
    private ProcessPanel? processPanel;

    /// <summary>Java <c>boolean isValid</c>: whether the fields/editors were created successfully.</summary>
    private bool isValid = true;

    /// <summary>Java ctor (the port's four-argument form of <c>ProcessModalDialog(ASyncProcess, int, ProcessInfo,
    /// boolean)</c>, with <c>onlyPanel = false</c> like Java's explicit four-argument constructor).</summary>
    public ProcessModalDialog(object? asyncProcess, int windowNo, object? pi, bool autoStart)
    {
        this.windowNo = windowNo;
        processInfo = pi as ProcessInfo;
        this.autoStart = autoStart;
        this.onlyPanel = false;
        aSyncProcess = asyncProcess as ASyncProcess;
        log.Info("Process=" + (processInfo?.GetAD_Process_ID() ?? 0));
        try
        {
            _ = init();
        }
        catch (Exception ex)
        {
            log.Log(Compiere.Util.LogLevel.Severe, "", ex);
        }
    }

    /// <summary>Java <c>init()</c>: builds the process panel, fills it, sizes the dialog and appends the panel (or the
    /// busy dialog when auto-starting).</summary>
    private bool init()
    {
        log.Config("");
        if (processInfo is null)
        {
            isValid = false;
            return false;
        }

        //  Move from APanel.actionButton.
        processInfo.SetAD_User_ID(Env.GetAD_User_ID(Env.GetCtx()));
        processInfo.SetAD_Client_ID(Env.GetAD_Client_ID(Env.GetCtx()));
        processPanel = new ProcessPanel(this, windowNo, processInfo, "100%");
        processPanel.SetIsOnlyPanel(onlyPanel);
        isValid = processPanel.CreateFieldsAndEditors();
        Title = processPanel.GetName();

        //  BR [ 1004 ].
        if (!autoStart)
        {
            setAttribute("modal", true);
            setBorder("normal");
            setSizable(true);
            setClosable(true);
            setMaximizable(true);
            setPosition("center");
            //  FR [ 1051 ].
            setWidth("55%");

            appendChild(processPanel.getPanel());
        }
        else
        {
            Title = null;
            appendChild(new BusyDialog());
            processPanel.process();
        }

        //  FR [ 1061 ].
        var height = ROWHEIGHT * processPanel.getQtyRow() + MINHEIGHT;
        setStyle("max-height:90%; height:" + height + "px");
        return true;
    }

    /// <summary>Java <c>setVisible(boolean)</c>.</summary>
    public new bool setVisible(bool visible) => visible;

    /// <summary>Java <c>isValidDialog()</c>.</summary>
    public bool isValidDialog()
    {
        if (autoStart)
        {
            setStyle("");
            //  Java: getFirstChild().setVisible(false); - the port's Window has no first-child accessor.
            Title = null;
            setBorder("none");
            _ = setVisible(false);
            appendChild(new BusyDialog());
            processPanel?.process();
        }

        return isValid;
    }

    /// <summary>Java <c>isOK()</c>: whether the panel's OK button was pressed.</summary>
    public bool isOK() => processPanel?.IsOkPressed() ?? false;

    /// <summary>Java <c>showCenterScreen()</c>.</summary>
    public void showCenterScreen()
    {
    }

    /// <summary>Java <c>validateScreen()</c>: super.invalidate() (ZK re-layout - the port's Window has no invalidate).
    /// </summary>
    public void validateScreen()
    {
    }

    /// <summary>Java <c>printScreen()</c>.</summary>
    public void printScreen()
    {
    }

    /// <inheritdoc />
    public void runProcess() => processPanel?.runProcess();

    /// <summary>Java <c>dispose()</c>: restores the panel context and detaches the dialog.</summary>
    public new void dispose()
    {
        processPanel?.RestoreContext();
        detach();
    }

    /// <summary>Java <c>getParentContainer()</c> - this dialog.</summary>
    public object? getParentContainer() => this;

    /// <summary>Java <c>getParentProcess()</c> - this dialog acts as the async process.</summary>
    public object? getParentProcess() => this;

    /// <summary>Java <c>isEmbedded()</c> - true.</summary>
    public bool isEmbedded() => true;

    /// <summary>Java <c>lockUI(ProcessInfo pi)</c>: forwards to the ASyncProcess.</summary>
    public void lockUI(ProcessInfo pi)
    {
        aSyncProcess?.LockUI(pi);
    }

    /// <summary>Java <c>unlockUI(ProcessInfo pi)</c>: forwards to the ASyncProcess and opens the result.</summary>
    public void unlockUI(ProcessInfo pi)
    {
        aSyncProcess?.UnlockUI(pi);
        //  Java: processPanel.openResult() - the no-argument controller method.
        processPanel?.OpenResult();
    }

    /// <summary>Java <c>isUILocked()</c>: the ASyncProcess lock state.</summary>
    public bool isUILocked() => aSyncProcess?.IsUILocked() ?? false;

    /// <summary>Java <c>executeASync(ProcessInfo pi)</c>: forwards to the ASyncProcess.</summary>
    public void executeASync(ProcessInfo pi)
    {
        aSyncProcess?.ExecuteASync(pi);
    }

    //  ---- ASyncProcess (Compiere.Util.ASyncProcess, Java compiere.util.ASyncProcess) ----

    /// <inheritdoc />
    public void LockUI(ProcessInfo pi) => lockUI(pi);

    /// <inheritdoc />
    public void UnlockUI(ProcessInfo pi) => unlockUI(pi);

    /// <inheritdoc />
    bool ASyncProcess.IsUILocked() => isUILocked();

    /// <inheritdoc />
    public void ExecuteASync(ProcessInfo pi) => executeASync(pi);
}
