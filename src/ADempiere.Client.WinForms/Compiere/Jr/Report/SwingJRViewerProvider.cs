namespace Compiere.Jr.Report;

/// <summary>
/// Swing (WinForms) JasperReports viewer provider: opens the ported <see cref="JasperViewer"/> maximized.
/// Port of <c>org.compiere.jr.report.SwingJRViewerProvider</c>.
/// </summary>
/// <remarks>
/// <para><b>Absent library — JasperReports.</b> The Java method signature is
/// <c>openViewer(JasperPrint jasperPrint, String title) throws JRException</c>; <c>JasperPrint</c>/<c>JRException</c> do not
/// exist in this port (see <see cref="JRViewerProvider"/>), so the parameter keeps Java's untyped position as
/// <see cref="object"/>? and the <c>throws</c> clause has no counterpart.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JasperViewer jasperViewer = new JasperViewer(jasperPrint, title)</c> → the ported
/// <see cref="JasperViewer"/> constructor (its <c>protected internal</c> access is Java's package visibility).</item>
/// <item><c>setExtendedState(getExtendedState() | JFrame.MAXIMIZED_BOTH)</c> → <see cref="Form.WindowState"/> set to
/// <see cref="FormWindowState.Maximized"/>; WinForms has no bit-mask extended state, the maximized value is the
/// <c>MAXIMIZED_BOTH</c> counterpart.</item>
/// <item><c>setVisible(true)</c> → <see cref="Control.Visible"/>.</item>
/// </list>
/// <para><b>NOT reproduced:</b> the content of the opened viewer (the JasperReports page view) — see
/// <see cref="JasperReportViewer"/> for the precise list.</para>
/// </remarks>
public class SwingJRViewerProvider : JRViewerProvider
{
    /// <summary>
    /// Opens a JasperReports print in a maximized <see cref="JasperViewer"/> (Java <c>openViewer(JasperPrint, String)</c>).
    /// </summary>
    /// <param name="jasperPrint">the opaque JasperReports print handle (Java <c>JasperPrint</c>, absent in the port).</param>
    /// <param name="title">the viewer title.</param>
    public void OpenViewer(object? jasperPrint, string? title)
    {
        var jasperViewer = new JasperViewer(jasperPrint, title);
        //	Java: jasperViewer.setExtendedState(jasperViewer.getExtendedState() | JFrame.MAXIMIZED_BOTH);
        jasperViewer.WindowState = FormWindowState.Maximized;
        //	Java: jasperViewer.setVisible(true);
        jasperViewer.Visible = true;
    }
}
