using Component = org.adempiere.webui.component;
using Compiere.Model;
using org.adempiere.webui.desktop;
using org.adempiere.webui.util;

namespace org.adempiere.webui.dashboard;

/// <summary>Port of <c>org.adempiere.webui.dashboard.DashboardRunnable</c> (172 J, partial): the dashboard refresh thread.</summary>
public class DashboardRunnable
{
    /// <summary>The desktop.</summary>
    public object? desktop { get; }

    /// <summary>The application desktop.</summary>
    public object? applicationDesktop { get; }

    /// <summary>running (Java isRunning).</summary>
    public bool running { get; private set; }

    /// <summary>stopped (Java isStopped).</summary>
    public bool stopped { get; private set; }

    /// <summary>Java ZK_DASHBOARD_REFRESH_INTERVAL (default 60000 ms).</summary>
    private const string ZK_DASHBOARD_REFRESH_INTERVAL = "ZK_DASHBOARD_REFRESH_INTERVAL";

    private readonly int interval = MSysConfig.GetIntValue(ZK_DASHBOARD_REFRESH_INTERVAL, 60000);

    private readonly List<DashboardPanel> dashboardPanels = [];

    private Thread? worker;

    /// <summary>Java ctor.</summary>
    public DashboardRunnable(object? desktop, object? applicationDesktop)
    {
        this.desktop = desktop;
        this.applicationDesktop = applicationDesktop;
    }

    /// <summary>Java <c>DashboardRunnable(DashboardRunnable tmp, Desktop desktop, IDesktop applicationDesktop)</c>: takes
    /// over the panel list of a stopped runnable.</summary>
    public DashboardRunnable(DashboardRunnable tmp, object? desktop, object? applicationDesktop)
        : this(desktop, applicationDesktop)
    {
        dashboardPanels = tmp.dashboardPanels;
    }

    /// <summary>Java <c>add(DashboardPanel)</c>: add a panel to the auto refresh list.</summary>
    public void add(DashboardPanel dashboardPanel) => dashboardPanels.Add(dashboardPanel);

    /// <summary>Java <c>start()</c>: start the daemon worker thread running <c>run()</c>.</summary>
    public void start()
    {
        worker = new Thread(run) { IsBackground = true };
        worker.Start();
    }

    /// <summary>Java <c>stop()</c>.</summary>
    public void stop() => running = false;

    /// <summary>Java <c>interrupt()</c>.</summary>
    public void interrupt()
    {
        running = false;
        worker?.Interrupt();
    }

    /// <summary>Java <c>run()</c>: refresh the dashboard panels every interval until stopped.</summary>
    public void run()
    {
        running = true;
        stopped = false;
        while (running)
        {
            try
            {
                Thread.Sleep(interval);
            }
            catch (ThreadInterruptedException interruptedException)
            {
                Console.Error.WriteLine("[DashboardRunnable] Thread was interrupted ..." + interruptedException.Message);
                break;
            }

            if (applicationDesktop is not null && desktop is not null)
            {
                try
                {
                    refreshDashboard();
                }
                catch (Exception exception)
                {
                    Console.Error.WriteLine("[DashboardRunnable] Refresh Dashboard stop execution ..." + exception.Message);
                    running = false;
                }
            }
        }

        cleanup();
        stopped = true;
    }

    /// <summary>Java <c>refreshDashboard()</c>: refresh the panels with a ServerPushTemplate and push.</summary>
    public void refreshDashboard()
    {
        if (applicationDesktop is not IDesktop appDesktop || desktop is null)
        {
            return;
        }

        var template = new ServerPushTemplate(desktop);
        foreach (var panel in dashboardPanels)
        {
            panel.refresh(template);
        }

        appDesktop.onServerPush(template);
    }

    /// <summary>Java <c>cleanup()</c>.</summary>
    public void cleanup()
    {
        dashboardPanels.Clear();
    }

    /// <summary>Java <c>isRunning()</c>.</summary>
    public bool isRunning() => running;

    /// <summary>Java <c>isStopped()</c>.</summary>
    public bool isStopped() => stopped;
}
