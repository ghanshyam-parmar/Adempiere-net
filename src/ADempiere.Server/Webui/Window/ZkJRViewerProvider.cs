using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.window;

/// <summary>Port of <c>org.adempiere.webui.window.ZkJRViewerProvider</c> (21 J, partial): opens the Jasper viewer window.</summary>
public class ZkJRViewerProvider
{
    /// <summary>Java <c>openViewer(jasperPrint, String)</c>: embeds a ZkJRViewer next to the desktop.</summary>
    public void openViewer(object? jasperPrint, string? title)
    {
        var viewer = new ZkJRViewer(jasperPrint, title);
        viewer.setAttribute(Component.Window.MODE_KEY, Component.Window.MODE_EMBEDDED);
        viewer.setAttribute(Component.Window.INSERT_POSITION_KEY, Component.Window.INSERT_NEXT);
        _ = viewer;
    }
}
