using Compiere.Model;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps;

/// <summary>
/// Application window frame: hosts an <see cref="APanel"/> and takes its title, menu and icon. Port of
/// <c>org.compiere.apps.AWindow</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>CFrame</c>, adds a glass pane for the busy state and delegates everything else to
/// <c>APanel</c> (<c>initWindow</c> → <c>m_APanel.initPanel(0, AD_Window_ID, query)</c>, then <c>commonInit()</c> copies
/// title/menu/icon). The port reproduces that flow on a <see cref="Form"/>.</para>
/// <para><b>Documented substitution</b>: Java's <c>AGlassPane</c> (a translucent overlay with a busy timer) is not ported;
/// <see cref="SetBusy"/> toggles the wait cursor instead, which is the same user-visible state without the custom
/// painting.</para>
/// </remarks>
public class AWindow : CFrame
{
    /// <summary>Application panel (Java <c>m_APanel</c>).</summary>
    private readonly APanel m_APanel;

    /// <summary>The busy overlay (Java <c>m_glassPane</c>).</summary>
    private readonly AGlassPane m_glassPane = new();

    private int m_AD_Window_ID;
    private bool m_busy;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(AWindow));

    /// <summary>Busy timer seconds (Java <c>AGlassPane.m_busyTimer</c>).</summary>
    private int m_busyTimer;

    /// <summary>Creates the window (Java <c>AWindow(GraphicsConfiguration)</c>).</summary>
    public AWindow()
    {
        //	Set UI Components.
        m_APanel = new APanel(this);
        Controls.Add(m_APanel);
        m_APanel.Dock = DockStyle.Fill;

        //	Java: this.setGlassPane(m_glassPane) — the overlay is above the panel and only shown while the window is busy.
        m_glassPane.Dock = DockStyle.Fill;
        m_glassPane.Visible = false;
        Controls.Add(m_glassPane);
        m_glassPane.BringToFront();
        Icon = EnvImages.WindowIcon();
        MinimumSize = new Size(640, 400);
        Size = new Size(1000, 700);
    }

    /// <summary>The application panel (Java <c>getAPanel</c>).</summary>
    /// <returns>the panel.</returns>
    public APanel GetAPanel() => m_APanel;

    /// <summary>The window number used for the context keys (Java <c>getWindowNo</c>).</summary>
    /// <returns>the window number.</returns>
    public int GetWindowNo() => m_APanel?.GetWindowNo() ?? 0;

    /// <summary>The <c>AD_Window_ID</c> (Java <c>CFrame.getAD_Window_ID</c>).</summary>
    /// <returns>the window id.</returns>
    public new int GetAD_Window_ID() => m_AD_Window_ID;

    /// <summary>Sets the <c>AD_Window_ID</c>.</summary>
    /// <param name="adWindowId">the window id.</param>
    public new void SetAD_Window_ID(int adWindowId) => m_AD_Window_ID = adWindowId;

    /// <summary>
    /// Initializes the window for one dictionary window (Java <c>AWindow.initWindow(AD_Window_ID, MQuery)</c>).
    /// </summary>
    /// <param name="AD_Window_ID">the window id.</param>
    /// <param name="query">the query, or <see langword="null"/>.</param>
    /// <returns><see langword="true"/> when loaded.</returns>
    public bool InitWindow(int AD_Window_ID, object? query) => InitWindow(AD_Window_ID, query, true);

    /// <summary>Initializes the window, optionally reporting the load error (Java overload).</summary>
    /// <param name="AD_Window_ID">the window id.</param>
    /// <param name="query">the query, or <see langword="null"/>.</param>
    /// <param name="showError">whether to show a warning dialog on failure.</param>
    /// <returns><see langword="true"/> when loaded.</returns>
    public bool InitWindow(int AD_Window_ID, object? query, bool showError)
    {
        Name = "AWindow_" + AD_Window_ID;
        SetAD_Window_ID(AD_Window_ID);
        //	Stage logging around the panel load: a window that never finishes has to be traceable in the client log instead of looking like a
        //	silent hang (the log is the only diagnostic a WinForms process offers in that state).
        Log.Config("InitWindow: start AD_Window_ID=" + AD_Window_ID + " query=" + (query is null ? "<null>" : query.GetType().Name));
        var loadedOk = m_APanel.InitPanel(0, AD_Window_ID, query);
        Log.Config("InitWindow: panel loaded=" + loadedOk + " error=" + (m_APanel.GetLoadError() ?? "<none>"));
        if (loadedOk)
        {
            CommonInit();
        }
        else if (showError && m_APanel.GetLoadError() is { } error)
        {
            ADialog.Warn(0, this, error);
        }

        return loadedOk;
    }

    /// <summary>Initializes the window for a workbench (Java <c>initWorkbench</c>).</summary>
    /// <param name="AD_Workbench_ID">the workbench id.</param>
    /// <returns><see langword="true"/> when loaded.</returns>
    public bool InitWorkbench(int AD_Workbench_ID)
    {
        Name = "AWindow_WB_" + AD_Workbench_ID;
        var loadedOk = m_APanel.InitPanel(AD_Workbench_ID, 0, null);
        if (loadedOk)
        {
            CommonInit();
        }
        else if (m_APanel.GetLoadError() is { } error)
        {
            ADialog.Warn(0, this, error);
        }

        return loadedOk;
    }

    /// <summary>Copies title, menu and icon from the panel (Java <c>commonInit</c>).</summary>
    private void CommonInit()
    {
        Text = m_APanel.GetTitle();
        //	Java: this.setJMenuBar(m_APanel.getMenuBar()) — the window owns the menu bar (File/Edit/View/Go/Tools/Window/Help).
        //	WinForms needs the strip in the form's control collection as well: assigning MainMenuStrip alone does not parent it, so the
        //	window menu never appeared.
        if (m_APanel.GetMenuStrip() is { } menuBar)
        {
            MainMenuStrip = menuBar;
            if (!Controls.Contains(menuBar))
            {
                Controls.Add(menuBar);
            }
        }

        if (m_APanel.GetImage() is { } image)
        {
            Icon = image;
        }
    }

    /// <summary>Sets the busy state (Java <c>setBusy</c>).</summary>
    /// <param name="busy">busy flag.</param>
    public void SetBusy(bool busy)
    {
        //	Compare against the intended state, not Control.Visible: while the window is still hidden (InitPanel runs before the
        //	window is shown) the getter reports false even after Visible=true was set, so a busy-clearing call returned early and the
        //	"Processing ..." overlay stayed up for good.
        if (busy == m_busy)
        {
            return;
        }

        m_busy = busy;
        Log.Config(Name + " - " + busy);
        m_glassPane.SetMessage(null);
        m_glassPane.Visible = busy;
        if (busy)
        {
            m_glassPane.BringToFront();
            _ = m_glassPane.Focus();
        }
    }

    /// <summary>Sets the busy message (Java <c>setBusyMessage</c>).</summary>
    /// <param name="adMessage">message text.</param>
    public void SetBusyMessage(string? adMessage) => m_glassPane.SetMessage(adMessage);

    /// <summary>
    /// Sets the busy timer (Java <c>setBusyTimer</c>): Java forwarded the seconds to the glass pane, which aborted the busy
    /// state after that time. The port has no glass pane (see the type remarks), so the same user-visible behaviour is kept by
    /// showing the status line text and letting the caller's own completion clear the busy state.
    /// </summary>
    /// <param name="time">seconds.</param>
    public void SetBusyTimer(int time)
    {
        m_busyTimer = time <= 0 ? 0 : time;
        m_glassPane.SetBusyTimer(m_busyTimer);
    }

    /// <summary>The busy timer seconds set by <see cref="SetBusyTimer"/> (Java's <c>AGlassPane.m_busyTimer</c>).</summary>
    public int GetBusyTimer() => m_busyTimer;


    /// <summary>Initializes the window for a workbench, optionally reporting the load error (Java overload).</summary>
    /// <param name="AD_Workbench_ID">the workbench id.</param>
    /// <param name="showError">whether to show a warning dialog on failure.</param>
    /// <returns><see langword="true"/> when loaded.</returns>
    public bool InitWorkbench(int AD_Workbench_ID, bool showError)
    {
        Name = "AWindow_WB_" + AD_Workbench_ID;
        var loadedOk = m_APanel.InitPanel(AD_Workbench_ID, 0, null);
        if (!loadedOk && showError && m_APanel.GetLoadError() is { } error)
        {
            ADialog.Warn(0, this, error);
        }

        CommonInit();
        return loadedOk;
    }

    /// <summary>String representation (Java <c>toString</c>: name + "_" + window number).</summary>
    /// <returns>the text.</returns>
    public override string ToString() => Name + "_" + GetWindowNo();

    /// <summary>Disposes the window, hiding it first when the window cache is on (Java <c>AWindow.dispose</c>).</summary>
    /// <param name="disposing">whether managed resources are being disposed.</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing && AEnv.HideWindow(this))
        {
            return;
        }


        //	Java AWindow.dispose(): the panel releases its grid tabs and controllers before the frame goes away.
        if (disposing)
        {
            m_APanel.Dispose();
        }

        base.Dispose(disposing);
    }
}
