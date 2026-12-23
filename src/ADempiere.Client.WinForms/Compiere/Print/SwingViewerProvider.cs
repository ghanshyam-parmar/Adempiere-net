using Compiere.Apps;
using Compiere.Util;

namespace Compiere.Print;

/// <summary>
/// Swing (WinForms) report viewer provider: opens the ported <see cref="Viewer"/> for a report engine.
/// Port of <c>org.compiere.print.SwingViewerProvider</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>Env.getWindow(0)</c> (the main frame) → <see cref="AEnv.GetAMenu"/>: the ported <see cref="Env"/> keeps no
/// window registry, the main frame is the registered <see cref="AMenu"/>. <c>top instanceof AMenu</c> becomes a
/// <see langword="null"/> test, so the viewer is only added to a window manager when a main frame exists — the same
/// condition Java has.</item>
/// <item><c>AMenu.getWindowManager().add(viewer)</c> → the port's window-manager surface is the document tab strip of
/// <see cref="AMenu"/> (see <see cref="AMenu.GetDocumentPane"/>): the viewer frame is shown without a border and hosted in
/// a new document tab. Java added the frame to its internal-frame desktop; the tab strip is that desktop in this port.</item>
/// <item><c>ReportEngine</c> is the ported <see cref="ReportEngine"/>; the <see cref="ReportViewerProvider"/> contract is the
/// ported one (including the <see cref="FileStream"/> overload and the untyped desktop parameter).</item>
/// </list>
/// <para>No Java member is omitted: <c>openViewer(ReportEngine)</c> is the live method, and the two remaining contract
/// members are empty or delegate exactly as their Java bodies do.</para>
/// </remarks>
public class SwingViewerProvider : ReportViewerProvider
{
    /// <summary>
    /// Opens the viewer for a report (Java <c>openViewer(ReportEngine)</c>): creates the <see cref="Viewer"/> and adds it to
    /// the main frame's window manager when a main frame is open.
    /// </summary>
    /// <param name="re">the report engine.</param>
    public void OpenViewer(ReportEngine re)
    {
        ArgumentNullException.ThrowIfNull(re);

        //	Java: Viewer viewer = new Viewer(null, re).
        var viewer = new Viewer(null, re);
        //	Java: JFrame top = Env.getWindow(0); if (top instanceof AMenu) ((AMenu)top).getWindowManager().add(viewer).
        if (AEnv.GetAMenu() is { } top)
        {
            AddToWindowManager(top, viewer);
        }
    }

    /// <summary>
    /// Empty in Java: a report file is not opened by the Swing provider (Java has an empty body).
    /// </summary>
    /// <param name="reportFileName">the report/file identifier.</param>
    /// <param name="fileInputStream">stream over the report file.</param>
    public void OpenViewer(string reportFileName, FileStream fileInputStream)
    {
        //	Java: empty body (the Swing provider only opens a ReportEngine).
        _ = reportFileName;
        _ = fileInputStream;
    }

    /// <summary>
    /// Opens the viewer for a report bound to a desktop (Java <c>openViewer(ReportEngine, Object)</c>: "not needed only for
    /// ZK"), which delegates to <see cref="OpenViewer(ReportEngine)"/>.
    /// </summary>
    /// <param name="re">the report engine.</param>
    /// <param name="desktop">the desktop handle (unused, as in Java).</param>
    public void OpenViewer(ReportEngine re, object? desktop)
    {
        //	Java: //not needed only for ZK — openViewer(re);
        _ = desktop;
        OpenViewer(re);
    }

    /// <summary>
    /// Adds a viewer to the main frame's document strip (the port's replacement for
    /// <c>WindowManager.add(CFrame)</c>, see the class remarks).
    /// </summary>
    /// <param name="menu">the main frame.</param>
    /// <param name="viewer">the viewer to host.</param>
    private static void AddToWindowManager(AMenu menu, Viewer viewer)
    {
        var pane = menu.GetDocumentPane();
        var title = string.IsNullOrEmpty(viewer.Text) ? Msg.GetMsg(Env.GetCtx(), "Report") : viewer.Text;
        var page = new TabPage(title) { ToolTipText = title };
        //	The viewer was shown as a top-level frame by its constructor (as in Java); hosting it in a tab turns it into a
        //	child control, so it is hidden first, its frame chrome is removed and it fills the page.
        viewer.Hide();
        viewer.TopLevel = false;
        viewer.FormBorderStyle = FormBorderStyle.None;
        viewer.Dock = DockStyle.Fill;
        page.Controls.Add(viewer);
        pane.TabPages.Add(page);
        pane.SelectedTab = page;
    }
}
