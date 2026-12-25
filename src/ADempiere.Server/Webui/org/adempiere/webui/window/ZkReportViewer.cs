using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.window;

/// <summary>Port of <c>org.adempiere.webui.window.ZkReportViewer</c> (1319 J, partial): the report viewer window.</summary>
public class ZkReportViewer : Component.Window
{
    /// <summary>The report engine (Java ReportEngine).</summary>
    public object? Report { get; }

    /// <summary>Java ctor.</summary>
    public ZkReportViewer(object? re, string? title)
    {
        Report = re;
        Title = title;
    }

    /// <summary>Java <c>onClose()</c>.</summary>
    public void onClose()
    {
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void onEvent(object? e)
    {
    }

    /// <summary>Java <c>actionPerformed(Event)</c>.</summary>
    public void actionPerformed(object? e)
    {
    }
}
