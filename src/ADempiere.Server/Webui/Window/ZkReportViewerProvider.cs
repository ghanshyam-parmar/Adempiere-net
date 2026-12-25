using Component = org.adempiere.webui.component;
namespace org.adempiere.webui.window;

/// <summary>Port of <c>org.adempiere.webui.window.ZkReportViewerProvider</c> (125 J, partial): the report viewer provider.</summary>
public class ZkReportViewerProvider
{
    /// <summary>Java <c>openViewer(ReportEngine)</c>.</summary>
    public void OpenViewer(object? report)
    {
    }

    /// <summary>Java <c>openViewer(ReportEngine, Object desktop)</c>.</summary>
    public void OpenViewer(object? report, object? desktop)
    {
    }

    /// <summary>Java <c>openViewer(String title, FileInputStream input)</c>.</summary>
    public void OpenViewer(string? title, Stream? input)
    {
        _ = new SimplePDFViewer(title, input);
    }
}
