using Component = org.adempiere.webui.component;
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

    /// <summary>Java ctor.</summary>
    public DashboardRunnable(object? desktop, object? applicationDesktop)
    {
        this.desktop = desktop;
        this.applicationDesktop = applicationDesktop;
    }

    /// <summary>Java <c>start()</c>.</summary>
    public void start()
    {
        running = true;
        stopped = false;
    }

    /// <summary>Java <c>stop()</c>.</summary>
    public void stop()
    {
        running = false;
        stopped = true;
    }

    /// <summary>Java <c>interrupt()</c>.</summary>
    public void interrupt() => running = false;

    /// <summary>Java <c>isRunning()</c>.</summary>
    public bool isRunning() => running;

    /// <summary>Java <c>isStopped()</c>.</summary>
    public bool isStopped() => stopped;
}
