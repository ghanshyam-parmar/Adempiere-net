using Compiere.Apps;
using Compiere.Model.Core;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Jr.Report;

/// <summary>
/// JasperReports report viewer: the Java class extends the JasperReports <c>JRViewer</c> (the page view plus its toolbar) and
/// adds e-mail and export buttons and a format combo box. Port of <c>org.compiere.jr.report.JasperReportViewer</c>.
/// </summary>
/// <remarks>
/// <para><b>Absent library — JasperReports (documented gap, not a faked report engine).</b> The Java class extends
/// <c>net.sf.jasperreports.swing.JRViewer</c>, takes a <c>JasperPrint</c> and uses <c>JasperExportManager</c>,
/// <c>JRXlsExporter</c>, <c>JRRtfExporter</c> and <c>JRExporterParameter</c>. None of those types exists in this port, so no
/// report is rendered and no file is written by the engine. What <i>is</i> ported is this class's own surface and logic:
/// the constructor's toolbar additions (two separators, the "Send mail" and "Export" buttons with their sizes, tooltips and
/// texts, the format combo box with <c>PDF/HTML/XLS/RTF</c>), the e-mail/export listeners, <see cref="GetJasperPrint"/> and
/// <see cref="GetFormat"/>.</para>
/// <para><b>JasperReports behaviours NOT reproduced (explicit list):</b></para>
/// <list type="bullet">
/// <item><b>Page rendering and navigation</b> — the inherited <c>JRViewer</c> (page viewer, zoom, page counter, print button,
/// <c>setFitWidthZoomRatio</c>/<c>setFitPageZoomRatio</c>) has no counterpart. The port's class is a
/// <see cref="CPanel"/> that owns only the toolbar that this class contributes; <see cref="JasperReportViewer"/> instances
/// therefore show Java's added controls and no report surface.</item>
/// <item><b>PDF export</b> — <c>JasperExportManager.exportReportToPdfFile(print, path)</c> is not available; no PDF is
/// produced.</item>
/// <item><b>HTML export</b> — <c>JasperExportManager.exportReportToHtmlFile(print, path)</c> is not available; no HTML is
/// produced.</item>
/// <item><b>XLS export</b> — <c>JRXlsExporter</c> with its nine parameters (<c>JASPER_PRINT</c>, <c>OUTPUT_STREAM</c>,
/// <c>OUTPUT_FILE</c>, <c>IS_DETECT_CELL_TYPE</c>, <c>IS_WHITE_PAGE_BACKGROUND</c>,
/// <c>IS_REMOVE_EMPTY_SPACE_BETWEEN_ROWS</c>, <c>IS_REMOVE_EMPTY_SPACE_BETWEEN_COLUMNS</c>, <c>IS_COLLAPSE_ROW_SPAN</c>,
/// <c>IS_IGNORE_GRAPHICS</c>) is not available; no workbook is produced.</item>
/// <item><b>RTF export</b> — <c>JRRtfExporter</c> (<c>JASPER_PRINT</c>, <c>OUTPUT_STREAM</c>, <c>CHARACTER_ENCODING</c>
/// <c>"UTF-8"</c>) is not available; no RTF is produced.</item>
/// <item><b>Report name</b> — <c>JasperPrint.getName()</c> has no counterpart because there is no <c>JasperPrint</c>; the
/// export listeners use <see cref="GetPrintName"/>, a documented port-only accessor (see there).</item>
/// </list>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JRViewer</c> (superclass) → <see cref="CPanel"/>: the class keeps its own members; the inherited page view is the
/// gap above.</item>
/// <item><c>JButton</c> → <see cref="CButton"/> (hosted in the tool strip through <see cref="ToolStripControlHost"/>, the
/// port's idiom for a Swing toolbar button); <c>JComboBox</c> → <see cref="CComboBox"/>; <c>JSeparator(VERTICAL)</c> →
/// <see cref="ToolStripSeparator"/>; <c>java.awt.Dimension</c> preferred/maximum/minimum sizes → <see cref="Control.Size"/>,
/// <see cref="Control.MaximumSize"/> and <see cref="Control.MinimumSize"/>.</item>
/// <item><c>tlbToolBar</c> (a protected <c>JToolBar</c> field of <c>JRViewer</c>) → the port's own
/// <see cref="ToolStrip"/> under the same name, because the inherited toolbar does not exist here.</item>
/// <item><c>ActionListener</c> → the listeners keep Java's class shape (<see cref="ReportView"/>,
/// <see cref="ExportListener"/>, <see cref="SendByEmailListener"/>) with an <c>ActionPerformed()</c> method wired to the
/// controls' events, as the port does for the other Java listeners.</item>
/// <item><c>JFileChooser.showSaveDialog</c> → <see cref="SaveFileDialog"/>; <c>new File(...)</c> →
/// <see cref="FileInfo"/>.</item>
/// <item><c>JRException</c>/<c>IOException</c> catch clauses → the single <see cref="Exception"/> catch that the port keeps
/// where Java's checked exceptions were distinct; the Java log message ("Failed to generate Excel report : ...") is
/// preserved.</item>
/// <item><b>Gap — <c>EMailDialog</c>.</b> <see cref="SendByEmailListener"/> built an <c>org.compiere.apps.EMailDialog</c>,
/// which is not ported: the attachment attempt is kept, and the missing dialog is reported through
/// <see cref="ADialog"/> with the same message the Java code passed.</item>
/// </list>
/// </remarks>
public class JasperReportViewer : CPanel
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = -7988455595896562947L;

    /// <summary>The print handle (Java <c>jasperPrint</c>; Java type <c>JasperPrint</c>, absent here).</summary>
    private readonly object? jasperPrint;

    /// <summary>The export format combo box (Java <c>comboBox</c>).</summary>
    private readonly CComboBox comboBox;

    /// <summary>The tool strip holding the added controls (Java <c>tlbToolBar</c>, inherited from <c>JRViewer</c>).</summary>
    private readonly ToolStrip tlbToolBar = new() { GripStyle = ToolStripGripStyle.Hidden };

    /// <summary>
    /// Creates the viewer for a JasperReports print (Java <c>JasperReportViewer(JasperViewer, JasperPrint)</c>): keeps the
    /// print, adds the vertical separator, the "Send mail" and "Export" buttons and the format combo box to the tool bar.
    /// </summary>
    /// <param name="jasperViewer">the frame that owns the viewer (used as the mail dialog owner in Java).</param>
    /// <param name="jasperPrint">the opaque JasperReports print handle (Java <c>JasperPrint</c>).</param>
    public JasperReportViewer(JasperViewer jasperViewer, object? jasperPrint)
    {
        this.jasperPrint = jasperPrint;

        //	Java: super(jasperPrint) — JRViewer is not ported (see the class remarks).

        //	The tool strip takes the place of the inherited JRViewer tool bar.
        tlbToolBar.Dock = DockStyle.Top;
        Controls.Add(tlbToolBar);

        _ = tlbToolBar.Items.Add(new ToolStripSeparator());

        var btnSendByEmail = new CButton();
        btnSendByEmail.ToolTipText = Msg.GetMsg(Env.GetCtx(), "SendMail");
        btnSendByEmail.Text = Msg.GetMsg(Env.GetCtx(), "SendMail");
        btnSendByEmail.Size = new Size(85, 23);
        btnSendByEmail.MaximumSize = new Size(85, 23);
        btnSendByEmail.MinimumSize = new Size(85, 23);
        btnSendByEmail.Click += (_, _) => new SendByEmailListener(jasperViewer, this).ActionPerformed();
        _ = tlbToolBar.Items.Add(new ToolStripControlHost(btnSendByEmail));

        _ = tlbToolBar.Items.Add(new ToolStripSeparator());

        var btnExport = new CButton();
        btnExport.ToolTipText = Msg.GetMsg(Env.GetCtx(), "Export");
        btnExport.Text = Msg.GetMsg(Env.GetCtx(), "Export");
        btnExport.Size = new Size(85, 23);
        btnExport.MaximumSize = new Size(85, 23);
        btnExport.MinimumSize = new Size(85, 23);
        btnExport.Click += (_, _) => new ExportListener(this).ActionPerformed();
        _ = tlbToolBar.Items.Add(new ToolStripControlHost(btnExport));

        comboBox = new CComboBox(new object?[] { "PDF", "HTML", "XLS", "RTF" });
        comboBox.Size = new Size(80, 23);
        comboBox.MaximumSize = new Size(80, 23);
        comboBox.MinimumSize = new Size(80, 23);
        //	Java's JComboBox selects the first item when its model is set, so getFormat() answers "PDF" initially.
        comboBox.SelectedIndex = 0;
        var reportView = new ReportView(this, comboBox);
        comboBox.SelectedIndexChanged += (_, _) => reportView.ActionPerformed();
        _ = tlbToolBar.Items.Add(new ToolStripControlHost(comboBox));

        //	Java: setFitWidthZoomRatio(); setFitPageZoomRatio(); — JRViewer's zoom helpers are part of the absent page
        //	viewer (see the class remarks).
    }

    /// <summary>
    /// Returns the print handle (Java <c>getJasperPrint</c>).
    /// </summary>
    /// <returns>the opaque JasperReports print handle (Java type <c>JasperPrint</c>, absent in the port).</returns>
    public object? GetJasperPrint() => jasperPrint;

    /// <summary>
    /// Returns the selected export format (Java <c>getFormat</c>).
    /// </summary>
    /// <returns>the selected format text (<c>PDF</c>, <c>HTML</c>, <c>XLS</c> or <c>RTF</c>).</returns>
    public string? GetFormat() => comboBox.SelectedItem as string;

    /// <summary>
    /// Returns the name used for the default export file name (port-only accessor).
    /// </summary>
    /// <returns>the print handle's name when it has one, else its type name, else <c>"report"</c>.</returns>
    /// <remarks>Java used <c>getJasperPrint().getName()</c>. There is no <c>JasperPrint</c> type in the port and the opaque
    /// handle is whatever the caller supplied, so the name is read from the handle's own <see cref="object.ToString"/>
    /// (a caller that needs Java's name can pass an object whose <c>ToString</c> is that name).</remarks>
    internal string GetPrintName()
    {
        if (jasperPrint is null)
        {
            return "report";
        }

        var name = jasperPrint.ToString();
        return string.IsNullOrEmpty(name) ? jasperPrint.GetType().Name : name;
    }

    /// <summary>
    /// Replacement for the absent JasperReports export managers (see the class remarks): reports precisely which export is
    /// not reproduced and throws, so the Java-shaped callers keep their exception path.
    /// </summary>
    /// <param name="format">the export format (<c>PDF</c>, <c>HTML</c>, <c>XLS</c> or <c>RTF</c>).</param>
    /// <param name="file">the target file.</param>
    /// <exception cref="NotSupportedException">always: no JasperReports engine ships with this port.</exception>
    internal static void ExportReport(string? format, FileInfo file)
        => throw new NotSupportedException(
            "JasperReports export to " + (format ?? "?") + " for " + file.FullName
            + " is not reproduced: JasperExportManager/JRXlsExporter/JRRtfExporter are not part of this port.");
}

/// <summary>
/// Export listener of the format combo box. Port of the Java package class <c>org.compiere.jr.report.ReportView</c>.
/// </summary>
/// <remarks>
/// The Java class opens a save dialog whose default file name is <c>JasperPrint.getName() + "." + format</c> and then calls
/// the JasperReports exporter for the selected format. The dialog interaction, the default name and the format switch are
/// ported; the export itself is <see cref="JasperReportViewer.ExportReport"/>'s documented gap.
/// </remarks>
internal sealed class ReportView
{
    /// <summary>The viewer (Java <c>viewer</c>).</summary>
    private readonly JasperReportViewer viewer;

    /// <summary>The format combo box (Java <c>comboBox</c>).</summary>
    private readonly CComboBox comboBox;

    /// <summary>Logger (Java <c>s_log</c>).</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(ReportView));

    /// <summary>Creates the listener (Java <c>ReportView(JasperReportViewer, JComboBox)</c>).</summary>
    /// <param name="viewer">the viewer.</param>
    /// <param name="comboBox">the format combo box.</param>
    public ReportView(JasperReportViewer viewer, CComboBox comboBox)
    {
        this.viewer = viewer;
        this.comboBox = comboBox;
    }

    /// <summary>
    /// Shows the save dialog and exports the report in the selected format (Java <c>actionPerformed</c>).
    /// </summary>
    public void ActionPerformed()
    {
        using var fileChooser = new SaveFileDialog
        {
            FileName = viewer.GetPrintName() + "." + (viewer.GetFormat() ?? string.Empty).ToLowerInvariant(),
        };
        if (fileChooser.ShowDialog(viewer) != DialogResult.OK)
        {
            return;
        }

        var file = new FileInfo(fileChooser.FileName);

        try
        {
            //	Java: PDF -> JasperExportManager.exportReportToPdfFile; HTML -> exportReportToHtmlFile;
            //	      XLS -> JRXlsExporter (nine parameters); RTF -> JRRtfExporter (JASPER_PRINT/OUTPUT_STREAM/UTF-8).
            //	None of those classes ships with the port — see JasperReportViewer's remarks.
            JasperReportViewer.ExportReport(comboBox.SelectedItem as string, file);
        }
        catch (Exception e)
        {
            //	Java: catch (JRException|IOException e) { s_log.severe("Failed to generate Excel report : " + e.getMessage()); }
            s_log.Severe("Failed to generate Excel report : " + e.Message);
        }
    }
}

/// <summary>
/// Export listener of the "Export" button. Port of the Java package class
/// <c>org.compiere.jr.report.ExportListener</c>.
/// </summary>
/// <remarks>
/// Java opened a save dialog and exported PDF/HTML/XLS through the JasperReports managers; the dialog and the format switch
/// are ported, the export itself is <see cref="JasperReportViewer.ExportReport"/>'s documented gap (Java's
/// <c>e.printStackTrace()</c> in the catch becomes the port's console/log write).
/// </remarks>
internal sealed class ExportListener
{
    /// <summary>The viewer (Java <c>viewer</c>).</summary>
    private readonly JasperReportViewer viewer;

    /// <summary>Creates the listener (Java <c>ExportListener(JasperReportViewer)</c>).</summary>
    /// <param name="viewer">the viewer.</param>
    public ExportListener(JasperReportViewer viewer)
    {
        this.viewer = viewer;
    }

    /// <summary>
    /// Shows the save dialog and exports the report (Java <c>actionPerformed</c>).
    /// </summary>
    public void ActionPerformed()
    {
        using var fileChooser = new SaveFileDialog
        {
            FileName = viewer.GetPrintName() + "." + (viewer.GetFormat() ?? string.Empty).ToLowerInvariant(),
        };
        if (fileChooser.ShowDialog(viewer) != DialogResult.OK)
        {
            return;
        }

        var file = new FileInfo(fileChooser.FileName);
        try
        {
            //	Java: PDF -> JasperExportManager.exportReportToPdfFile; HTML -> exportReportToHtmlFile;
            //	      XLS -> JRXlsExporter (OUTPUT_FILE_NAME/JASPER_PRINT); see JasperReportViewer's remarks.
            JasperReportViewer.ExportReport(viewer.GetFormat(), file);
        }
        catch (Exception e)
        {
            //	Java: e.printStackTrace();
            Console.Error.WriteLine(e);
        }
    }
}

/// <summary>
/// Sends the report by e-mail. Port of the Java package class
/// <c>org.compiere.jr.report.SendByEmailListener</c>.
/// </summary>
/// <remarks>
/// <para>Java created a temporary PDF through <c>JasperExportManager.exportReportToPdfFile</c> and then opened
/// <c>org.compiere.apps.EMailDialog</c>. Two documented gaps:</para>
/// <list type="bullet">
/// <item>the PDF is not produced (JasperReports absent, see <see cref="JasperReportViewer"/>); the temporary file is still
/// created so Java's step is visible, and the export gap is reported through the Java catch/log path;</item>
/// <item><c>EMailDialog</c> is not ported; the Java call is recorded and the missing dialog is reported through
/// <see cref="ADialog"/> with the mail subject, so no message is silently dropped.</item>
/// </list>
/// </remarks>
internal sealed class SendByEmailListener
{
    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(SendByEmailListener));

    /// <summary>The viewer frame (Java <c>jasperViewer</c>).</summary>
    private readonly JasperViewer jasperViewer;

    /// <summary>The report viewer (Java <c>viewer</c>).</summary>
    private readonly JasperReportViewer viewer;

    /// <summary>Creates the listener (Java <c>SendByEmailListener(JasperViewer, JasperReportViewer)</c>).</summary>
    /// <param name="jasperViewer">the viewer frame (the Java mail-dialog owner).</param>
    /// <param name="viewer">the report viewer.</param>
    public SendByEmailListener(JasperViewer jasperViewer, JasperReportViewer viewer)
    {
        this.jasperViewer = jasperViewer;
        this.viewer = viewer;
    }

    /// <summary>
    /// Creates the PDF attachment and sends the report by e-mail (Java <c>actionPerformed</c>).
    /// </summary>
    public void ActionPerformed()
    {
        var to = "";
        var from = MUser.Get(Env.GetCtx(), Env.GetAD_User_ID(Env.GetCtx()));
        var subject = viewer.GetPrintName();
        var message = "";
        FileInfo? attachment = null;

        try
        {
            //	Java: attachment = File.createTempFile("mail", ".pdf");
            attachment = new FileInfo(Path.Combine(Path.GetTempPath(), "mail" + Guid.NewGuid().ToString("N") + ".pdf"));
            //	Java: JasperExportManager.exportReportToPdfFile(viewer.getJasperPrint(), attachment.getAbsolutePath());
            JasperReportViewer.ExportReport("PDF", attachment);
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "", e);
        }

        //	Java: EMailDialog emd = new EMailDialog((JFrame)jasperViewer, Msg.getMsg(Env.GetCtx(), "SendMail"), from,
        //	       to, subject, message, attachment); — EMailDialog is not ported (see the class remarks).
        var text = Msg.GetMsg(Env.GetCtx(), "SendMail") + ": " + subject
                   + Environment.NewLine
                   + "EMailDialog is not ported; the report was not sent.";
        ADialog.Info(0, jasperViewer, text);
        _ = to;
        _ = from;
        _ = message;
        _ = attachment;
    }
}
