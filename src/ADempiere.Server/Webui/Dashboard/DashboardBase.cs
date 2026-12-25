using Component = org.adempiere.webui.component;
using org.adempiere.webui.util;

namespace Adempiere.Server.Webui.Dashboard;

/// <summary>Port of <c>org.adempiere.webui.dashboard.IDashboardPanel</c> (34 J).</summary>
public interface IDashboardPanel : IServerPushCallback
{
    /// <summary>Java <c>refresh(ServerPushTemplate)</c>.</summary>
    void Refresh(ServerPushTemplate template);
}

/// <summary>Port of <c>org.adempiere.webui.dashboard.DashboardPanel</c> (41 J): the abstract dashboard panel.</summary>
public abstract class DashboardPanel : Component.Window, IDashboardPanel
{
    /// <inheritdoc />
    public virtual void Refresh(ServerPushTemplate template)
    {
    }

    /// <inheritdoc />
    public void UpdateUI()
    {
    }
}

/// <summary>Port of <c>org.adempiere.webui.dashboard.DPCalendar</c> (39 J).</summary>
public class DPCalendar : DashboardPanel
{
    /// <summary>Java ctor.</summary>
    public DPCalendar()
    {
    }
}

/// <summary>Port of <c>org.adempiere.webui.dashboard.DPPerformance</c> (37 J).</summary>
public class DPPerformance : DashboardPanel
{
    /// <summary>Java ctor.</summary>
    public DPPerformance()
    {
    }
}

/// <summary>Port of <c>org.adempiere.webui.dashboard.DPDocumentStatus</c> (51 J).</summary>
public class DPDocumentStatus : DashboardPanel
{
    /// <summary>Java ctor.</summary>
    public DPDocumentStatus()
    {
    }

    /// <inheritdoc />
    public override void Refresh(ServerPushTemplate template)
    {
    }
}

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
