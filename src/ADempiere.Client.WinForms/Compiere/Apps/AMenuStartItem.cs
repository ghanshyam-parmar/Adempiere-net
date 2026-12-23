using Compiere.Apps.Forms;
using Compiere.Model;
using Compiere.Model.Wf;
using Compiere.Swing;
using Compiere.Util;
using Eevolution.Form;

namespace Compiere.Apps;

/// <summary>
/// Starts the application of a menu item (<c>AD_Menu</c>) or of a workflow node (<c>AD_WF_Node</c>): window, form, process,
/// report, workflow, OS task or smart browser. Port of <c>org.compiere.apps.AMenuStartItem</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <see cref="Thread"/>: the constructor only records the item and <c>start()</c> runs <c>run()</c> on a
/// new thread, which sets the menu busy, shows/tickes its progress bar, dispatches the action and reports a failure through
/// <c>ADialog.error</c> before clearing the busy state.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>Thread.start()</c>/<c>run()</c> → <see cref="Start"/> (a background <see cref="Thread"/> running
/// <see cref="Run"/>) and <see cref="Run"/>; the existing ported callers that invoke <see cref="Run"/> directly keep
/// working (it then runs inline on the UI thread).</item>
/// <item><c>SwingUtilities.invokeLater</c> → <see cref="OnUi"/>, which marshals a delegate onto the UI thread with
/// <see cref="Control.BeginInvoke(Delegate)"/>. Java created its windows on the worker thread and only re-entered the EDT
/// for the progress bar; WinForms may only create controls on the UI thread, so every window/dialog/control operation of
/// this class is routed through <see cref="OnUi"/> (the calls stay in Java's order because the queued delegates run
/// FIFO).</item>
/// <item><c>menu.setBusy</c>/<c>progressBar</c>/<c>startWorkFlow</c> are the main window's; the ported <see cref="AMenu"/>
/// exposes them as <see cref="AMenu.SetBusy"/>, <see cref="AMenu.GetProgressValue"/>,
/// <see cref="AMenu.SetProgressValue"/>, <see cref="AMenu.GetProgressMaximum"/>, <see cref="AMenu.GetProgressMinimum"/> and
/// <see cref="AMenu.StartWorkFlow"/> so this class can perform Java's calls.</item>
/// <item><c>menu.getWindowManager().add(frame)</c> → <see cref="AEnv.AddToWindowManager(CFrame)"/>: the port owns the
/// <see cref="WindowManager"/> in <see cref="AEnv"/> (see its remarks). The ported shell also hosts dictionary windows as
/// document tabs, so <see cref="AEnv.GetAMenu"/> uses <see cref="AMenu.OpenWindowTab"/> when a menu is open — that is the
/// port's <c>WindowManager.add</c> for an <see cref="AWindow"/>.</item>
/// <item><c>menu.getWindowManager().find(AD_Window_ID)</c> → <see cref="AEnv.FindWindow"/> for the ported
/// <see cref="AWindow"/> (not a <see cref="CFrame"/> in the port, so the manager cannot see it).</item>
/// <item><c>menu.getWindowManager().findForm(AD_Form_ID)</c> → <see cref="WindowManager.FindForm"/>, ported.</item>
/// <item><c>menu.getWindowManager().findBrowse(AD_Browse_ID).getFrame()</c> → <see cref="WindowManager.FindBrowse"/>: Java's
/// own body is commented out and always returns <see langword="null"/>, so the single-instance branch is dead in Java too and
/// the port reproduces the same call.</item>
/// <item><c>AWindow(GraphicsConfiguration)</c> → <see cref="AWindow"/>; <c>frame.initWorkbench(AD_Workbench_ID)</c> is
/// <c>protected</c> in the ported <see cref="AWindow"/> (owned by another slice), so <see cref="InitWorkbench"/> repeats its
/// body here (panel init + the title/menu/icon copy of Java's <c>commonInit</c>). <b>Reported gap</b>: make
/// <c>AWindow.InitWorkbench</c> public and this local copy disappears. The ported <see cref="APanel.InitPanel"/> also
/// ignores the workbench id today, so a workbench action reports the panel's own load error.</item>
/// <item><c>new ProcessDialog(gc, AD_Process_ID, isSOTrx)</c> → the ported <see cref="ProcessDialog"/> (which takes the
/// graphics configuration as an <see cref="object"/>), <c>pd.init()</c> → <see cref="ProcessDialog.Init"/>,
/// <c>pd.getContentPane().invalidate/validate</c> → <see cref="Control.PerformLayout"/>, <c>AEnv.showCenterScreen(pd)</c> →
/// <see cref="AEnv.ShowCenterScreen(Form)"/>.</item>
/// <item><c>new FormFrame(0)</c>/<c>ff.openForm</c>/<c>ff.getCFrame()</c>/<c>AEnv.showCenterScreen(ff)</c> → the ported
/// <see cref="FormFrame"/> members of the same Java names.</item>
/// <item><c>VBrowser.openBrowse(0, AD_Browse_ID, "", isSOTrx)</c> → the ported <see cref="VBrowser.OpenBrowse"/>;
/// <c>ff.setVisible(true)</c>/<c>ff.pack()</c> → <see cref="Control.Visible"/>/<see cref="Control.PerformLayout"/>.</item>
/// <item><c>new ATask(name, task)</c> → the ported <see cref="ATask"/>, which shows itself in its constructor as in Java.</item>
/// <item><c>Ini.P_SINGLE_INSTANCE_PER_WINDOW</c> is not declared by the ported <see cref="Ini"/>; the property is read with
/// its Java name through <see cref="SingleInstancePerWindowProperty"/> (the same substitute the ported <c>Preference</c>
/// uses).</item>
/// <item>The Swing <c>Timer</c> (every 1/2 second ticks the progress bar) → a <see cref="System.Windows.Forms.Timer"/>
/// created on the UI thread; <c>ActionListener.actionPerformed</c> → <see cref="ActionPerformed"/>. The timer only ticks
/// while the UI message loop is free, which is the WinForms counterpart of Java's <c>invokeLater</c> tick.</item>
/// <item>The trailing <c>Thread.sleep(1000)</c> ("ready for next") stays on the background path; it is skipped when
/// <see cref="Run"/> executes inline on the UI thread (the ported direct callers), because Java's sleep never blocked the
/// EDT either.</item>
/// <item><c>Msg.parseTranslation(ctx, e.getMessage())</c> → <see cref="Msg.ParseTranslation"/>.</item>
/// </list>
/// <para>All Java members are ported: the constructor, <c>id</c>/<c>isMenu</c>/<c>name</c>/<c>menu</c>, the three progress
/// <c>Runnable</c>s (as <see cref="ResetProgressBar"/>/<see cref="TickProgressBar"/>/<see cref="UpdateProgressBar"/>),
/// <c>m_value</c>/<c>m_increment</c>/<c>timer</c>, <c>run</c>, <c>startOption</c>, <c>actionPerformed</c>, <c>startWindow</c>,
/// <c>startProcess</c>, <c>startTask</c>, <c>startForm</c> and <c>startSmartBrowse</c>.</para>
/// </remarks>
public class AMenuStartItem
{
    /// <summary>Java <c>Ini.P_SINGLE_INSTANCE_PER_WINDOW</c>, which the ported <see cref="Ini"/> does not declare.</summary>
    private const string SingleInstancePerWindowProperty = "SingleInstancePerWindow";

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(AMenuStartItem));

    /// <summary>The ID (Java <c>id</c>).</summary>
    private readonly int m_id;

    /// <summary>Whether the id is an <c>AD_Menu_ID</c>; otherwise it is an <c>AD_WF_Node_ID</c> (Java <c>isMenu</c>).</summary>
    private readonly bool m_isMenu;

    /// <summary>The name (Java <c>name</c>).</summary>
    private readonly string? m_name;

    /// <summary>The main frame (Java <c>menu</c>).</summary>
    private readonly AMenu? m_menu;

    /// <summary>The progress value (Java <c>m_value</c>).</summary>
    private int m_value;

    /// <summary>The progress increment (Java <c>m_increment</c>).</summary>
    private readonly int m_increment;

    /// <summary>The progress ticker (Java <c>timer</c>; created on the UI thread, see the type remarks).</summary>
    private System.Windows.Forms.Timer? m_timer;

    /// <summary>Creates the start item (Java <c>AMenuStartItem(int, boolean, String, AMenu)</c>).</summary>
    /// <param name="id">the <c>AD_Menu_ID</c>, or the <c>AD_WF_Node_ID</c> when <paramref name="isMenu"/> is
    /// <see langword="false"/>.</param>
    /// <param name="isMenu">whether the id is a menu id.</param>
    /// <param name="name">the display name.</param>
    /// <param name="menu">the main frame, or <see langword="null"/>.</param>
    public AMenuStartItem(int id, bool isMenu, string? name, AMenu? menu)
    {
        m_id = id;
        m_isMenu = isMenu;
        m_name = name;
        m_menu = menu;

        //	Java: m_increment = (menu.progressBar.getMaximum() - menu.progressBar.getMinimum()) / 5;
        m_increment = m_menu is null
            ? 20
            : Math.Max(1, (m_menu.GetProgressMaximum() - m_menu.GetProgressMinimum()) / 5);
    }

    /// <summary>Creates the start item for a menu id (port overload kept for the existing callers).</summary>
    /// <param name="AD_Menu_ID">the menu id.</param>
    public AMenuStartItem(int AD_Menu_ID)
        : this(AD_Menu_ID, true, null, AEnv.GetAMenu())
    {
    }

    /// <summary>Starts the item asynchronously (Java <c>Thread.start()</c>).</summary>
    public void Start()
    {
        var thread = new Thread(Run)
        {
            IsBackground = true,
            Name = "AMenuStartItem",
        };
        thread.Start();
    }

    /// <summary>Runs the item (Java <c>run</c>).</summary>
    /// <remarks>When called inline on the UI thread (the ported direct callers in <see cref="AMenu"/> and
    /// <c>VTreePanel</c>) the whole body runs there; <see cref="Start"/> runs it on a background thread and marshals the UI
    /// work with <see cref="OnUi"/>.</remarks>
    public void Run()
    {
        var onUiThread = IsOnUiThread;

        //	Java: menu.setBusy(true); SwingUtilities.invokeLater(resetProgressBar); timer.start();
        OnUi(() => m_menu?.SetBusy(true));
        OnUi(ResetProgressBar);
        OnUi(StartTimer);
        string? errmsg = null;
        try
        {
            OnUi(UpdateProgressBar);

            //	For menu.
            if (m_isMenu)
            {
                var menu = MMenu.GetFromId(Env.GetCtx(), m_id);
                if (menu is null)
                {
                    throw new InvalidOperationException("No AD_Menu with ID=" + m_id);
                }

                StartOption(menu.Action, menu.GetOptionId(), menu.IsSOTrx == "Y");

                //	Add to recent items — FR [ 884 ].
                MRecentItem.AddMenuOption(Env.GetCtx(), menu.AD_Menu_ID, menu.AD_Window_ID);
            }
            else
            {
                var workflowNode = MWFNode.Get(Env.GetCtx(), m_id);
                if (workflowNode is null)
                {
                    throw new InvalidOperationException("No AD_WF_Node with ID=" + m_id);
                }

                StartOption(workflowNode.Action, workflowNode.GetOptionId(), false);
            }

            //	Run.
            OnUi(UpdateProgressBar);
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "ID=" + m_id, e);
            errmsg = Msg.ParseTranslation(Env.GetCtx(), e.Message);
        }

        //	Show error if any.
        if (errmsg is not null)
        {
            var error = errmsg;
            OnUi(() => ADialog.Error(0, null, "Error", error));
        }

        //	Java: Thread.sleep(1000) — "ready for next". Skipped on the UI thread, where it would freeze the window.
        if (!onUiThread)
        {
            try
            {
                Thread.Sleep(1000);
            }
            catch (ThreadInterruptedException)
            {
                //	As in Java's empty InterruptedException handler.
            }
        }

        //	Ready for next.
        OnUi(StopTimer);
        OnUi(ResetProgressBar);
        OnUi(() => m_menu?.SetBusy(false));
    }

    /// <summary>Starts the option of the action (Java <c>startOption</c>).</summary>
    /// <param name="action">the <c>AD_Menu.Action</c>/<c>AD_WF_Node.Action</c>.</param>
    /// <param name="optionId">the referenced id.</param>
    /// <param name="isSOTrx">whether the transaction is a sales transaction.</param>
    private void StartOption(string? action, int optionId, bool isSOTrx)
    {
        if (action == MMenu.ACTION_Window)	//	Window
        {
            StartWindow(0, optionId);
        }
        else if (action == MMenu.ACTION_Process || action == MMenu.ACTION_Report)	//	Process & Report
        {
            StartProcess(optionId, isSOTrx);
        }
        else if (action == MMenu.ACTION_Workbench)	//	Workbench
        {
            StartWindow(optionId, 0);
        }
        else if (action == MMenu.ACTION_WorkFlow)	//	WorkFlow
        {
            if (m_menu is not { } menu)
            {
                //	Java: menu.startWorkFlow(optionId) — a NullPointerException, reported by the caller's catch.
                throw new InvalidOperationException("No main window to show the workflow in");
            }

            var workflowId = optionId;
            OnUi(() => menu.StartWorkFlow(workflowId));
        }
        else if (action == MMenu.ACTION_Task)	//	Task
        {
            StartTask(optionId);
        }
        else if (action == MMenu.ACTION_Form)	//	Form
        {
            StartForm(optionId);
        }
        else if (action == MMenu.ACTION_SmartBrowse)	//	Smart Browse
        {
            StartSmartBrowse(optionId, isSOTrx);
        }
        else
        {
            Log.Log(LogLevel.Severe, "No valid Action in ID=" + optionId);
        }
    }

    /// <summary>Action listener of the progress timer (Java <c>actionPerformed</c>).</summary>
    public void ActionPerformed() => OnUi(TickProgressBar);

    /// <summary>Resets the progress bar (Java <c>resetProgressBar</c>).</summary>
    private void ResetProgressBar()
    {
        m_value = 0;
        m_menu?.SetProgressValue(0);
    }

    /// <summary>Ticks the progress bar while the item loads (Java <c>m_tickPB</c>).</summary>
    private void TickProgressBar()
    {
        if (m_menu is null)
        {
            return;
        }

        //	100/5 => 20 ticks - every .5 sec => 10 seconds loadtime.
        const int Tick = 5;
        if (m_menu.GetProgressValue() < m_menu.GetProgressMaximum() - Tick)
        {
            m_menu.SetProgressValue(m_menu.GetProgressValue() + Tick);
        }
    }

    /// <summary>Advances the progress bar to the next stage (Java <c>updateProgressBar</c>).</summary>
    private void UpdateProgressBar()
    {
        if (m_menu is null)
        {
            return;
        }

        m_value += m_increment;
        if (m_menu.GetProgressValue() > m_value)	//	max value
        {
            m_menu.SetProgressValue(m_value);
        }
    }

    /// <summary>Starts the progress timer (Java <c>timer.start()</c>).</summary>
    private void StartTimer()
    {
        m_timer ??= new System.Windows.Forms.Timer { Interval = 500 };	//	every 1/2 second
        m_timer.Tick -= OnTimerTick;
        m_timer.Tick += OnTimerTick;
        m_timer.Start();
    }

    /// <summary>Stops the progress timer (Java <c>timer.stop()</c>).</summary>
    private void StopTimer() => m_timer?.Stop();

    /// <summary>Timer event (Java <c>actionPerformed(ActionEvent)</c>).</summary>
    /// <param name="sender">the timer.</param>
    /// <param name="e">the event arguments.</param>
    private void OnTimerTick(object? sender, EventArgs e) => ActionPerformed();

    /// <summary>
    /// Starts a window or a workbench (Java <c>startWindow</c>).
    /// </summary>
    /// <param name="AD_Workbench_ID">the workbench id, or 0.</param>
    /// <param name="AD_Window_ID">the window id, or 0.</param>
    private void StartWindow(int AD_Workbench_ID, int AD_Window_ID) => OnUi(() =>
    {
        if (AD_Workbench_ID == 0)
        {
            //	Java: AWindow frame = (AWindow)AEnv.showWindow(AD_Window_ID) — re-show a hidden window.
            if (AEnv.ShowWindow(AD_Window_ID) is { } hidden)
            {
                AEnv.AddToWindowManager(hidden);
                return;
            }
        }


        //	Single instance per window (Java: menu.getWindowManager().find(AD_Window_ID)).
        if (AD_Workbench_ID == 0 && Ini.IsPropertyBool(SingleInstancePerWindowProperty)
            && AEnv.FindWindow(AD_Window_ID) is { } existing)
        {
            existing.Activate();
            return;
        }

        UpdateProgressBar();	//	1
        var frame = new AWindow();
        var ok = AD_Workbench_ID != 0
            ? InitWorkbench(frame, AD_Workbench_ID)
            : frame.InitWindow(AD_Window_ID, null);	//	No Query Value
        if (!ok)
        {
            frame.Dispose();
            return;
        }

        UpdateProgressBar();	//	2
        var maximized = Ini.IsPropertyBool(Ini.P_OPEN_WINDOW_MAXIMIZED);
        if (maximized)
        {
            AEnv.ShowMaximized(frame);
        }

        //	Center the window.
        UpdateProgressBar();	//	3
        if (!maximized)
        {
            frame.PerformLayout();
            AEnv.ShowCenterScreen(frame);
        }

        AEnv.AddToWindowManager(frame);
    });

    /// <summary>
    /// Initializes a window for a workbench (Java <c>AWindow.initWorkbench</c>).
    /// </summary>
    /// <param name="frame">the window.</param>
    /// <param name="AD_Workbench_ID">the workbench id.</param>
    /// <returns><see langword="true"/> when loaded.</returns>
    /// <remarks>The ported <see cref="AWindow.InitWorkbench"/> is protected (the class is owned by another slice), so its
    /// body — panel init and the title/menu/icon copy of Java's <c>commonInit</c> — is repeated here. Reported gap: make it
    /// public and delete this method. <see cref="APanel.InitPanel"/> currently ignores the workbench id, so the load fails
    /// and the panel's own error is shown.</remarks>
    private static bool InitWorkbench(AWindow frame, int AD_Workbench_ID)
    {
        frame.Name = "AWindow_WB_" + AD_Workbench_ID;
        frame.SetAD_Window_ID(0);
        if (!frame.GetAPanel().InitPanel(AD_Workbench_ID, 0, null))
        {
            if (frame.GetAPanel().GetLoadError() is { } error)
            {
                ADialog.Warn(0, frame, error);
            }

            return false;
        }

        frame.Text = frame.GetAPanel().GetTitle();
        frame.MainMenuStrip = frame.GetAPanel().GetMenuStrip();
        if (frame.GetAPanel().GetImage() is { } image)
        {
            frame.Icon = image;
        }

        return true;
    }

    /// <summary>
    /// Starts a process or report in its own dialog (Java <c>startProcess</c>).
    /// </summary>
    /// <param name="AD_Process_ID">the process id.</param>
    /// <param name="isSOTrx">whether the transaction is a sales transaction.</param>
    private void StartProcess(int AD_Process_ID, bool isSOTrx) => OnUi(() =>
    {
        UpdateProgressBar();	//	1
        StopTimer();
        var dialog = new ProcessDialog(null, AD_Process_ID, isSOTrx);
        if (!dialog.Init())
        {
            //	Java returned without disposing (a leak); the port releases the unused dialog.
            dialog.Dispose();
            return;
        }

        StartTimer();
        AEnv.AddToWindowManager(dialog);

        UpdateProgressBar();	//	2
        dialog.PerformLayout();

        //	Center the window.
        UpdateProgressBar();	//	3
        AEnv.ShowCenterScreen(dialog);
    });

    /// <summary>Starts an OS task (Java <c>startTask</c>).</summary>
    /// <param name="AD_Task_ID">the task id.</param>
    private void StartTask(int AD_Task_ID) => OnUi(() =>
    {
        UpdateProgressBar();	//	1

        //	Get Command.
        MTask? task = null;
        if (AD_Task_ID > 0)
        {
            task = new MTask(Env.GetCtx(), AD_Task_ID, null);
        }

        //	Java: if (task.get_ID() != AD_Task_ID) task = null; — the ported models expose the key as a property.
        if (task is null || task.AD_Task_ID != AD_Task_ID)
        {
            return;
        }

        UpdateProgressBar();	//	2
        AEnv.AddToWindowManager(new ATask(m_name, task));
    });

    /// <summary>Starts a form (Java <c>startForm</c>).</summary>
    /// <param name="AD_Form_ID">the form id.</param>
    private void StartForm(int AD_Form_ID) => OnUi(() =>
    {
        if (Ini.IsPropertyBool(SingleInstancePerWindowProperty))
        {
            var found = AEnv.GetWindowManager().FindForm(AD_Form_ID);
            if (found is not null)
            {
                found.ToFront();
                return;
            }
        }

        var ff = new FormFrame(0);
        UpdateProgressBar();	//	1
        if (!ff.OpenForm(AD_Form_ID))
        {
            ff.Dispose();
            return;
        }

        //	Add menu.
        AEnv.AddToWindowManager(ff);
        UpdateProgressBar();	//	2

        //	Center the window.
        UpdateProgressBar();	//	3
        if (Ini.IsPropertyBool(Ini.P_OPEN_WINDOW_MAXIMIZED) && ff.GetCFrame() is { } cframe)
        {
            AEnv.ShowMaximized(cframe);
        }
        else
        {
            AEnv.ShowCenterScreen(ff);
        }
    });

    /// <summary>Starts a smart browser (Java <c>startSmartBrowse</c>).</summary>
    /// <param name="AD_Browse_ID">the browse id.</param>
    /// <param name="isSOTrx">whether the transaction is a sales transaction.</param>
    private void StartSmartBrowse(int AD_Browse_ID, bool isSOTrx) => OnUi(() =>
    {
        if (Ini.IsPropertyBool(SingleInstancePerWindowProperty)
            && AEnv.GetWindowManager().FindBrowse(AD_Browse_ID) is CFrame existing)
        {
            existing.Activate();
            return;
        }

        UpdateProgressBar();	//	1
        var frame = VBrowser.OpenBrowse(0, AD_Browse_ID, "", isSOTrx);
        if (frame is null)
        {
            Log.Severe("No frame for AD_Browse_ID=" + AD_Browse_ID);
            return;
        }

        frame.Visible = true;
        frame.PerformLayout();
        AEnv.AddToWindowManager(frame);
        UpdateProgressBar();	//	2

        //	Center the window.
        UpdateProgressBar();	//	3
        if (Ini.IsPropertyBool(Ini.P_OPEN_WINDOW_MAXIMIZED))
        {
            AEnv.ShowMaximized(frame);
        }
        else
        {
            AEnv.ShowCenterScreen(frame);
        }
    });

    /// <summary>Whether the caller already runs on the UI thread.</summary>
    private bool IsOnUiThread => m_menu is null || !m_menu.InvokeRequired;

    /// <summary>Runs a UI operation on the UI thread (Java <c>SwingUtilities.invokeLater</c>).</summary>
    /// <param name="action">the operation.</param>
    private void OnUi(Action action)
    {
        if (m_menu is { IsHandleCreated: true } menu && menu.InvokeRequired)
        {
            //	Java's run() caught a failure of the whole dispatch; a queued delegate runs after run() returned, so the same
            //	reporting is done inside the delegate (see Guard).
            menu.BeginInvoke(new Action(() => Guard(action)));
            return;
        }

        action();
    }

    /// <summary>Runs a queued UI operation and reports its failure like Java's <c>run</c> catch block.</summary>
    /// <param name="action">the operation.</param>
    private void Guard(Action action)
    {
        try
        {
            action();
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "ID=" + m_id, e);
            ADialog.Error(0, null, "Error", Msg.ParseTranslation(Env.GetCtx(), e.Message));
        }
    }
}
