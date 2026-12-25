using Component = org.adempiere.webui.component;
using org.adempiere.webui.util;

namespace org.adempiere.webui.dashboard;

/// <summary>Port of <c>org.adempiere.webui.dashboard.DashboardRunnable</c> (172 J, partial): the dashboard refresh thread.</summary>
public class DashboardRunnable
{
    /// <summary>The desktop.</summary>
    public object? Desktop { get; }

    /// <summary>The application desktop.</summary>
    public object? ApplicationDesktop { get; }

    /// <summary>Running (Java isRunning).</summary>
    public bool Running { get; private set; }

    /// <summary>Stopped (Java isStopped).</summary>
    public bool Stopped { get; private set; }

    /// <summary>Java ctor.</summary>
    public DashboardRunnable(object? desktop, object? applicationDesktop)
    {
        Desktop = desktop;
        ApplicationDesktop = applicationDesktop;
    }

    /// <summary>Java <c>start()</c>.</summary>
    public void Start()
    {
        Running = true;
        Stopped = false;
    }

    /// <summary>Java <c>stop()</c>.</summary>
    public void Stop()
    {
        Running = false;
        Stopped = true;
    }

    /// <summary>Java <c>interrupt()</c>.</summary>
    public void Interrupt() => Running = false;

    /// <summary>Java <c>isRunning()</c>.</summary>
    public bool IsRunning() => Running;

    /// <summary>Java <c>isStopped()</c>.</summary>
    public bool IsStopped() => Stopped;
}
