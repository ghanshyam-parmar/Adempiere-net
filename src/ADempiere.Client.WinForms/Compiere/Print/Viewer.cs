using System.Globalization;
using Adempiere.Core.Domains.Models;
using Adempiere.Pdf;
using Adempiere.Spin.Util;
using Compiere.Apps;
using Compiere.Apps.Search;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Process;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Print;

/// <summary>
/// Print view frame: shows the pages of a report layout with zoom, page navigation, drill-down/drill-across, report
/// selection, export, print, archive, translation and find. Port of <c>org.compiere.print.Viewer</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JFrame</c>/<c>CFrame</c> → <see cref="CFrame"/> (unchanged superclass); <c>JPanel</c> → <see cref="CPanel"/>;
/// <c>JScrollPane</c> → <see cref="CScrollPane"/>; <c>JButton</c> → <see cref="CButton"/> (hosted in the tool strip through
/// <see cref="ToolStripControlHost"/>, the port's idiom for a Swing toolbar button); <c>JComboBox</c> →
/// <see cref="CComboBox"/>; <c>CCheckBox</c> → <see cref="CCheckBox"/>; <c>CLabel</c> → <see cref="CLabel"/>.</item>
/// <item><c>JMenuBar</c> → <see cref="MenuStrip"/>; <c>JMenu</c> → the ported <see cref="CMenuItem"/> returned by
/// <see cref="AEnv.GetMenu(string)"/>; <c>JPopupMenu</c> → <see cref="ContextMenuStrip"/>. <c>AEnv.getMenu</c>/
/// <c>AEnv.addMenuItem</c> keep Java's menu construction (with <see cref="Keys"/> instead of <c>KeyStroke</c>).</item>
/// <item><c>JToolBar</c> → <see cref="ToolStrip"/>.</item>
/// <item><c>JSpinner</c> + <c>SpinnerNumberModel(1,1,100,1)</c> → <see cref="NumericUpDown"/> with
/// <see cref="NumericUpDown.Minimum"/>/<see cref="NumericUpDown.Maximum"/>/<see cref="NumericUpDown.Value"/>/
/// <see cref="NumericUpDown.Increment"/>; the ported Calendar class documents the same mapping. The Java
/// <c>spinnerModel</c> field has no separate counterpart — its <c>setMaximum</c>/<c>setValue</c>/<c>getValue</c> calls map to
/// the control's properties.</item>
/// <item><c>ActionListener</c> → <see cref="ActionPerformed(string?, Control?)"/> (the port's
/// <c>ActionPerformed(actionCommand, source)</c> idiom, as in <c>Find</c>/<c>AExport</c>); <c>ChangeListener</c> →
/// <see cref="StateChanged"/>; <c>WindowStateListener</c> → <see cref="WindowStateChanged"/> (wired through
/// <see cref="AWindowListener"/>).</item>
/// <item><c>BorderLayout</c> → <see cref="DockStyle"/>: NORTH → <see cref="DockStyle.Top"/>, CENTER →
/// <see cref="DockStyle.Fill"/>, SOUTH → <see cref="DockStyle.Bottom"/>; the tool bar docks top inside the north panel.</item>
/// <item><c>KeyStroke</c> + <c>InputMap</c>/<c>ActionMap</c> (<c>WHEN_IN_FOCUSED_WINDOW</c>) for PgUp/PgDn →
/// <see cref="Form.KeyPreview"/>/<see cref="Control.KeyDown"/> on the frame, which is the port's window-level key handler
/// (<see cref="CFrame.FrameInit"/> already enables the preview).</item>
/// <item><c>Cursor.getPredefinedCursor(WAIT_CURSOR)</c>/<c>HAND_CURSOR</c>/<c>DEFAULT_CURSOR</c> → <see cref="Cursors"/>.</item>
/// <item><c>JFileChooser</c> → <see cref="SaveFileDialog"/>/<see cref="OpenFileDialog"/> with <see cref="FileDialog.Filter"/>
/// built from the <c>ExtensionFileFilter</c> list; <c>chooser.getFileFilter().getDescription()</c> → the description of the
/// filter selected through <see cref="FileDialog.FilterIndex"/>.</item>
/// <item><c>JOptionPane.showOptionDialog</c> (the print-format translation dialog) → the private
/// <see cref="ShowOptionDialog"/> (a small modal <see cref="CDialog"/> with a list, the port's substitute for WinForms'
/// missing option dialog).</item>
/// <item><c>Icon</c>/<c>ImageIcon</c> → Font Awesome glyphs through <c>AIcon</c> (the port ships no GIF icon set, see
/// <c>AEnv</c>); the frame icon is <see cref="EnvImages.WindowIcon"/>.</item>
/// <item><c>Env.getImage</c>/<c>Env.getImageIcon</c> are not part of the ported <see cref="Env"/> — the same substitution
/// <c>AEnv</c>/<c>ALogin</c> document.</item>
/// <item><b>Gaps — unported members of the ported <see cref="ReportEngine"/>.</b> <c>setLayoutView</c>,
/// <c>showView</c>, <c>pageSetupDialog</c>, <c>createXLS</c> and <c>createHTML</c> are documented gaps of that class. The
/// viewer reproduces their behaviour from the public API instead of dropping the steps:
/// <see cref="ShowView"/> loads <see cref="ReportEngine.GetLayout"/> into the <see cref="View"/> (Java
/// <c>setLayoutView</c> + <c>showView</c>), <see cref="ReloadView"/> rebuilds the layout through the ported
/// <see cref="Compiere.Print.Layout.LayoutEngine"/> constructor after a format/query change (Java's layout re-creation
/// plus <c>layoutView.reloadVew()</c>), <see cref="CreateXLS"/> / <see cref="CreateHTML"/> call the ported
/// <see cref="ExportFormatXLS"/>/<see cref="ExportFormatHTML"/> (exactly what the Java <c>ReportEngine</c> one-liners do),
/// and <see cref="CmdPageSetup"/> reports the missing <c>pageSetupDialog</c> precisely (the page-setup dialog needs
/// <c>PrinterJob</c>/<c>PageFormat</c>, see the <see cref="CPaper"/> remarks).</item>
/// <item><b>Gap — <c>Env.getWindow</c>/<c>AEnv.zoom</c>.</b> The ported <see cref="Env"/> has no window registry, so the
/// "Window" menu uses <see cref="AMenu.ShowAllDocuments"/> (the port's window-manager surface) and <see cref="CmdWindow"/>
/// uses the private <see cref="Zoom"/> — a behaviour-verbatim copy of the unported <c>AEnv.zoom(MQuery)</c> built on the
/// ported <see cref="DB"/>/<see cref="AWindow"/> members (the same local substitution <c>VChart</c> documents).</item>
/// <item><b>Gap — <c>EMailDialog</c>.</b> <see cref="CmdSendMail"/> built an <c>org.compiere.apps.EMailDialog</c>, which is
/// not ported; the PDF attachment step is kept and the missing dialog is reported through <see cref="ADialog"/> (see the
/// method remarks).</item>
/// <item><b>Gap — <c>ProcessModalDialog</c>/<c>ProcessCtl</c>.</b> <see cref="LaunchProcessPara"/> opened the process
/// parameter dialog and ran the process through the Swing controller; neither is ported, so the process is started
/// synchronously through the ported <see cref="ServerProcessCtl"/> with the same <see cref="ProcessInfo"/> (the substitution
/// <c>AProcessAction</c>/<c>ProcessBuilder</c> document) and the parameter-dialog step is reported.</item>
/// <item><b>Gap — <c>WindowMenu</c>.</b> Java built a <c>WindowMenu</c> over the <c>WindowManager</c>; the port's window
/// manager is the document tab strip of <see cref="AMenu"/>, so the "Window" menu brings it to the front (the same
/// substitution <c>AMenu</c> documents for its own Window menu). The class now uses the ported <see cref="WindowMenu"/>
/// over <see cref="AEnv.GetWindowManager"/> (2026-12-16), so this bullet is historical.</item>
/// <item><c>ADialog.error(int, Component, String, String)</c> (the four-argument overload) is not declared by the ported
/// <see cref="ADialog"/>: the private <see cref="Error"/> helper composes the message and calls the three-argument
/// member, as <c>AExport</c> does.</item>
/// <item><c>instanceof</c>/casts → pattern matching; <c>StringBuffer</c> → <see cref="System.Text.StringBuilder"/>;
/// <c>File.createNewFile</c> → <see cref="FileInfo.Create"/> when the file does not exist; <c>System.currentTimeMillis</c> →
/// <see cref="DateTimeOffset.ToUnixTimeMilliseconds"/>.</item>
/// </list>
/// <para>The class has no nested type in Java; <c>main(String[])</c> is the Java test harness and is ported as the static
/// <see cref="Main"/> (it is not an entry point of the WinForms assembly, as in the ported <c>Adempiere.Main</c>).</para>
/// </remarks>
public class Viewer : CFrame
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = 7306392362119021781L;

    /// <summary>PDF output-type marker (Java <c>PDF</c>).</summary>
    private const string PDF = "P";

    /// <summary>XLS output-type marker (Java <c>XLS</c>).</summary>
    private const string XLS = "X";

    /// <summary>HTML output-type marker (Java <c>HTML</c>).</summary>
    private const string HTML = "H";

    /// <summary>Font Awesome <c>fa-print</c> glyph used for the print button (the port ships no GIF icons).</summary>
    private const char PrintGlyph = '\uf02f';

    /// <summary>Font Awesome <c>fa-sliders</c> glyph used for the page-setup button.</summary>
    private const char PageSetupGlyph = '\uf1de';

    /// <summary>Font Awesome <c>fa-box-archive</c> glyph used for the archive button.</summary>
    private const char ArchiveGlyph = '\uf187';

    /// <summary>Font Awesome <c>fa-file-export</c> glyph used for the export button.</summary>
    private const char ExportGlyph = '\uf56e';

    /// <summary>Font Awesome <c>fa-upload</c> glyph used for the load-format button.</summary>
    private const char LoadGlyph = '\uf093';

    /// <summary>Window number (Java <c>m_WindowNo</c>).</summary>
    private readonly int m_WindowNo;

    /// <summary>Print context (Java <c>m_ctx</c>; set to <see langword="null"/> on dispose, as in Java).</summary>
    private IDictionary<string, object?>? m_ctx;

    /// <summary>Page number (Java <c>m_pageNo</c>).</summary>
    private int m_pageNo = 1;

    /// <summary>Maximum page number (Java <c>m_pageMax</c>).</summary>
    private int m_pageMax = 1;

    /// <summary>View panel (Java <c>m_viewPanel</c>).</summary>
    private View? m_viewPanel;

    /// <summary>Whether the viewer is setting its own values (Java <c>m_setting</c>).</summary>
    private bool m_setting;

    /// <summary>Report engine (Java <c>m_reportEngine</c>).</summary>
    private ReportEngine? m_reportEngine;

    /// <summary>Whether a drill-down is active (Java <c>m_drillDown</c>).</summary>
    private bool m_drillDown = true;

    /// <summary>Table id (Java <c>m_AD_Table_ID</c>).</summary>
    private int m_AD_Table_ID;

    /// <summary>Whether the role may export (Java <c>m_isCanExport</c>).</summary>
    private bool m_isCanExport;

    /// <summary>Whether the role may load report definitions (Java <c>m_IsCanLoad</c>, BR [1019]).</summary>
    private bool m_IsCanLoad;

    /// <summary>Whether the role may view HTML output (Java <c>m_isAllowHTMLView</c>).</summary>
    private bool m_isAllowHTMLView;

    /// <summary>Whether the role may view XLS output (Java <c>m_isAllowXLSView</c>).</summary>
    private bool m_isAllowXLSView;

    /// <summary>Export handler (Java <c>exportHandler</c>).</summary>
    private ReportExportHandler? exportHandler;

    /// <summary>Drill-down query of the last right click (Java <c>m_ddQ</c>).</summary>
    private MQuery? m_ddQ;

    /// <summary>Drill-across query of the last right click (Java <c>m_daQ</c>).</summary>
    private MQuery? m_daQ;

    /// <summary>Drill-down menu item of the last right click (Java <c>m_ddM</c>).</summary>
    private CMenuItem? m_ddM;

    /// <summary>Drill-across menu item of the last right click (Java <c>m_daM</c>).</summary>
    private CMenuItem? m_daM;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(Viewer));

    //
    /// <summary>North panel holding the tool bar (Java <c>northPanel</c>).</summary>
    private readonly CPanel northPanel = new();

    /// <summary>Scroll pane around the view panel (Java <c>centerScrollPane</c>).</summary>
    private readonly CScrollPane centerScrollPane = new();

    /// <summary>Status bar (Java <c>statusBar</c>).</summary>
    private readonly StatusBar statusBar = new(false);

    /// <summary>Menu bar (Java <c>menuBar</c>).</summary>
    private readonly MenuStrip menuBar = new();

    /// <summary>Tool bar (Java <c>toolBar</c>).</summary>
    private readonly ToolStrip toolBar = new() { GripStyle = ToolStripGripStyle.Hidden };

    /// <summary>Tooltip provider for the controls that have no tooltip property of their own (combo boxes).</summary>
    private readonly ToolTip m_toolTip = new();

    /// <summary>The "Print" button (Java <c>bPrint</c>).</summary>
    private readonly CButton bPrint = new();

    /// <summary>The "Send mail" button (Java <c>bSendMail</c>).</summary>
    private readonly CButton bSendMail = new();

    /// <summary>The "Page setup" button (Java <c>bPageSetup</c>).</summary>
    private readonly CButton bPageSetup = new();

    /// <summary>The "Archive" button (Java <c>bArchive</c>).</summary>
    private readonly CButton bArchive = new();

    /// <summary>The "Customize" button (Java <c>bCustomize</c>).</summary>
    private readonly CButton bCustomize = new();

    /// <summary>The "End" button (Java <c>bEnd</c>).</summary>
    private readonly CButton bEnd = new();

    /// <summary>The "Find" button (Java <c>bFind</c>).</summary>
    private readonly CButton bFind = new();

    /// <summary>The "Export" button (Java <c>bExport</c>).</summary>
    private readonly CButton bExport = new();

    /// <summary>The report combo box (Java <c>comboReport</c>).</summary>
    private readonly CComboBox comboReport = new();

    /// <summary>The "Previous page" button (Java <c>bPrevious</c>).</summary>
    private readonly CButton bPrevious = new();

    /// <summary>The "Next page" button (Java <c>bNext</c>).</summary>
    private readonly CButton bNext = new();

    /// <summary>The "Load report definition" button (Java <c>bLoad</c>).</summary>
    private readonly CButton bLoad = new();

    /// <summary>The page spinner (Java <c>spinner</c> with <c>spinnerModel</c>, <c>SpinnerNumberModel(1,1,100,1)</c>).</summary>
    private readonly NumericUpDown spinner = new()
    {
        Minimum = 1,
        Maximum = 100,
        Value = 1,
        Increment = 1,
    };

    /// <summary>The drill label (Java <c>labelDrill</c>).</summary>
    private readonly CLabel labelDrill = new();

    /// <summary>The drill combo box (Java <c>comboDrill</c>).</summary>
    private readonly CComboBox comboDrill = new();

    /// <summary>The summary check box (Java <c>summary</c>, FR 201156).</summary>
    private readonly CCheckBox summary = new();

    /// <summary>The zoom combo box (Java <c>comboZoom</c>).</summary>
    /// <remarks>Java passed <c>View.ZOOM_OPTIONS</c> (a <c>String[]</c>) to <c>CComboBox</c>; the ported class has both an
    /// array and a list constructor, so the array is passed explicitly to select the array overload.</remarks>
    private readonly CComboBox comboZoom = new((object?[])View.ZOOM_OPTIONS);

    /// <summary>The report-view combo box (Java <c>comboReportView</c>, FR [ 237 ]).</summary>
    private readonly CComboBox comboReportView = new();

    /// <summary>
    /// Creates the viewer for a report engine (Java <c>Viewer(GraphicsConfiguration, ReportEngine)</c>): registers the
    /// window number, checks the role permissions, loads the report layout and shows the frame.
    /// </summary>
    /// <param name="gc">the graphics configuration (no counterpart; the screen follows the start position, see
    /// <see cref="CFrame"/>).</param>
    /// <param name="re">the report engine.</param>
    public Viewer(object? gc, ReportEngine re)
        : base(gc)
    {
        Log.Info("");
        m_WindowNo = Env.CreateWindowNo(this);
        Env.SetContext(re.GetCtx(), m_WindowNo, "_WinInfo_IsReportViewer", "Y");
        m_reportEngine = re;
        m_AD_Table_ID = re.GetPrintFormat().AD_Table_ID;
        if (!MRole.GetDefault().CanReportTable(m_AD_Table_ID))
        {
            Error(m_WindowNo, this, "AccessCannotReport", m_reportEngine!.GetName());
            Dispose();
        }

        m_isCanExport = MRole.GetDefault().CanExportTable(m_AD_Table_ID);
        //	BR [1019]
        m_IsCanLoad = MRole.GetDefault().CanLoadTable(m_AD_Table_ID);
        m_isAllowHTMLView = MRole.GetDefault().Allow_HTML_View == "Y";
        m_isAllowXLSView = MRole.GetDefault().Allow_XLS_View == "Y";
        try
        {
            m_viewPanel = new View();
            //	Java: re.setLayoutView(m_viewPanel); re.showView(); — see the class remarks (ShowView).
            ShowView();
            m_ctx = m_reportEngine!.GetCtx();
            var type = m_reportEngine!.GetReportType();
            if (type is null)
            {
                type = m_reportEngine!.GetPrintFormat().IsForm == "Y"
                    ? MSysConfig.GetValue("ZK_REPORT_FORM_OUTPUT_TYPE")
                    : MSysConfig.GetValue("ZK_REPORT_TABLE_OUTPUT_TYPE");
                //	Java's two following conditions assign the same value they test, so they are no-ops and are kept
                //	only as documentation of the upstream code.
            }

            if (HTML.Equals(type, StringComparison.Ordinal) && !m_isAllowHTMLView)
            {
                type = PDF;
            }

            if ((XLS.Equals(type, StringComparison.Ordinal) && !m_isAllowXLSView)
                || ("XX".Equals(type, StringComparison.Ordinal) && !m_isAllowXLSView))
            {
                type = PDF;
            }

            if (XLS.Equals(type, StringComparison.Ordinal) || HTML.Equals(type, StringComparison.Ordinal))
            {
                try
                {
                    var extension = "pdf";
                    if (XLS.Equals(type, StringComparison.Ordinal))
                    {
                        extension = "xls";
                    }

                    if (HTML.Equals(type, StringComparison.Ordinal))
                    {
                        extension = "html";
                    }

                    var outFile = new FileInfo(Path.Combine(".", m_reportEngine!.GetPrintFormat().Name + "_"
                        + DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + "." + extension));
                    //	Java: outFile.createNewFile() — create only when it does not exist.
                    if (!outFile.Exists)
                    {
                        outFile.Create().Dispose();
                    }

                    if (XLS.Equals(type, StringComparison.Ordinal))
                    {
                        CreateXLS(outFile);
                    }

                    if (HTML.Equals(type, StringComparison.Ordinal))
                    {
                        CreateHTML(outFile, false);
                    }

                    Dispose();
                    return;
                }
                catch (Exception e)
                {
                    Error(m_WindowNo, this, "Error", e is global::Adempiere.Exceptions.AdempiereException ae ? ae.GetLocalizedMessage() : e.Message);
                    if (CLogMgt.IsLevelFinest())
                    {
                        //	Java: e.printStackTrace();
                        Console.Error.WriteLine(e);
                    }

                    Dispose();
                    return;
                }
            }

            //	Load export
            exportHandler = new ReportExportHandler(Ctx, m_reportEngine!);
            JbInit();
            DynInit();
            if (!m_viewPanel!.IsArchivable())
            {
                Log.Warning("Cannot archive Document");
            }

            AEnv.ShowCenterScreen(this);
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "", e);
            Error(m_WindowNo, this, "LoadError", e is global::Adempiere.Exceptions.AdempiereException ae ? ae.GetLocalizedMessage() : e.Message);
            Dispose();
        }
    }   //	Viewer

    /// <summary>The print context, falling back to the environment context after disposal (Java <c>m_ctx</c>).</summary>
    private IDictionary<string, object?> Ctx => m_ctx ?? Env.GetCtx();

    /// <summary>
    /// Static layout (Java <c>jbInit</c>): menu bar, tool bar with the page, zoom, drill, format and print controls, the
    /// scroll pane around the view panel and the status bar.
    /// </summary>
    private void JbInit()
    {
        //	Java: this.setIconImage(Env.getImage("mReport.gif")) — the port ships no image set (EnvImages).
        Icon = EnvImages.WindowIcon();
        //	Java: this.setDefaultCloseOperation(JFrame.DISPOSE_ON_CLOSE) — WinForms disposes a closed form.
        //
        northPanel.Dock = DockStyle.Top;
        //
        //	Java: this.getContentPane().add(northPanel, BorderLayout.NORTH);
        //	      this.getContentPane().add(centerScrollPane, BorderLayout.CENTER);
        //	      this.getContentPane().add(statusBar, BorderLayout.SOUTH);
        //	WinForms docks in reverse add order: the fill child is added first so the top/bottom children keep their space.
        Controls.Add(centerScrollPane);
        centerScrollPane.Dock = DockStyle.Fill;
        Controls.Add(statusBar);
        statusBar.Dock = DockStyle.Bottom;
        Controls.Add(northPanel);
        //
        northPanel.Controls.Add(toolBar);
        toolBar.Dock = DockStyle.Top;
        //
        //	Java: centerScrollPane.getViewport().add(m_viewPanel, null);
        centerScrollPane.Controls.Add(m_viewPanel!);
        m_viewPanel!.Location = Point.Empty;
        m_viewPanel!.Size = m_viewPanel!.GetMaximumSize();
        //
        //	Java: centerScrollPane.getVerticalScrollBar().setUnitIncrement(20) and the horizontal one — a WinForms
        //	AutoScroll panel has no per-scrollbar unit increment; the mouse wheel and the scrollbars scroll.
        //
        //	Java: this.setJMenuBar(menuBar);
        MainMenuStrip = menuBar;
        Controls.Add(menuBar);
        menuBar.Dock = DockStyle.Top;

        //	ToolBar — Page Control
        _ = toolBar.Items.Add(new ToolStripControlHost(bPrevious));
        _ = toolBar.Items.Add(new ToolStripControlHost(spinner));
        m_toolTip.SetToolTip(spinner, Msg.GetMsg(Ctx, "GoToPage"));
        _ = toolBar.Items.Add(new ToolStripControlHost(bNext));

        //	Add PgUp and PgDown key handlers - teo_sarca FR [ 1779403 ]
        //	Java: m_viewPanel!.getInputMap(WHEN_IN_FOCUSED_WINDOW).put(KeyStroke.getKeyStroke(VK_PAGE_UP, 0), "PAGE_UP")
        //	      with an AbstractAction calling setPage(m_pageNo-1). Ported as the frame-level key handler.
        KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.PageUp)
            {
                SetPage(m_pageNo - 1);
            }
            else if (e.KeyCode == Keys.PageDown)
            {
                SetPage(m_pageNo + 1);
            }
        };

        //	Zoom Level
        _ = toolBar.Items.Add(new ToolStripSeparator());
        _ = toolBar.Items.Add(new ToolStripControlHost(comboZoom));
        m_toolTip.SetToolTip(comboZoom, Msg.GetMsg(Ctx, "Zoom"));
        //	Drill
        _ = toolBar.Items.Add(new ToolStripSeparator());
        labelDrill.Text = Msg.GetMsg(Ctx, "Drill") + ": ";
        _ = toolBar.Items.Add(new ToolStripControlHost(labelDrill));
        _ = toolBar.Items.Add(new ToolStripControlHost(comboDrill));
        m_toolTip.SetToolTip(comboDrill, Msg.GetMsg(Ctx, "Drill"));
        //	Format, Customize, Find
        _ = toolBar.Items.Add(new ToolStripSeparator());
        _ = toolBar.Items.Add(new ToolStripControlHost(comboReport));
        m_toolTip.SetToolTip(comboReport, Msg.Translate(Ctx, "AD_PrintFormat_ID"));
        //	FR [ 237 ]
        _ = toolBar.Items.Add(new ToolStripControlHost(comboReportView));
        m_toolTip.SetToolTip(comboReportView, Msg.Translate(Ctx, "AD_ReportView_ID"));
        //	FR 201156
        _ = toolBar.Items.Add(new ToolStripControlHost(summary));
        summary.Text = Msg.GetMsg(Ctx, "Summary");
        _ = toolBar.Items.Add(new ToolStripControlHost(bCustomize));
        m_toolTip.SetToolTip(bCustomize, Msg.GetMsg(Ctx, "PrintCustomize"));
        _ = toolBar.Items.Add(new ToolStripControlHost(bFind));
        m_toolTip.SetToolTip(bFind, Msg.GetMsg(Ctx, "Find"));
        _ = toolBar.Items.Add(new ToolStripSeparator());
        //	Print/Export
        _ = toolBar.Items.Add(new ToolStripControlHost(bPrint));
        _ = toolBar.Items.Add(new ToolStripSeparator());
        _ = toolBar.Items.Add(new ToolStripControlHost(bPageSetup));
        m_toolTip.SetToolTip(bPageSetup, Msg.GetMsg(Ctx, "PageSetup"));
        _ = toolBar.Items.Add(new ToolStripControlHost(bSendMail));
        _ = toolBar.Items.Add(new ToolStripControlHost(bArchive));
        if (m_isCanExport)
        {
            bExport.ToolTipText = Msg.GetMsg(Ctx, "Export");
            _ = toolBar.Items.Add(new ToolStripControlHost(bExport));
        }

        //	BR [1019]
        if (m_IsCanLoad)
        {
            bLoad.ToolTipText = "Load New Report Definition";
            _ = toolBar.Items.Add(new ToolStripControlHost(bLoad));
        }

        //	End
        _ = toolBar.Items.Add(new ToolStripSeparator());
        _ = toolBar.Items.Add(new ToolStripControlHost(bEnd));
        bEnd.ToolTipText = Msg.GetMsg(Ctx, "End");
    }   //	jbInit

    /// <summary>
    /// Dynamic initialisation (Java <c>dynInit</c>): menus, zoom, summary, page spinner, report combo boxes, the view
    /// panel's mouse listener and the drill options.
    /// </summary>
    private void DynInit()
    {
        CreateMenu();
        comboZoom.SelectedIndex = m_viewPanel!.GetZoomLevel();
        comboZoom.SelectedIndexChanged += (_, _) => ActionPerformed(string.Empty, comboZoom);
        //	Change Listener to set Page no
        //	pb comment this out so that scrolling works normally
        //	Java: centerScrollPane.getViewport().addChangeListener(this);
        //	Default summary from print format
        summary.Checked = m_reportEngine!.GetPrintFormat().IsSummary == "Y";
        //	FR 201156
        summary.CheckedChanged += (_, _) => ActionPerformed(string.Empty, summary);
        //	Max Page
        m_pageMax = m_viewPanel!.GetPageCount();
        spinner.Maximum = m_pageMax;
        spinner.ValueChanged += (_, _) => StateChanged(EventArgs.Empty);

        FillComboReport(m_reportEngine!.GetPrintFormat().GetID());

        //	View Panel Mouse Listener
        m_viewPanel!.MouseClick += ViewPanelMouseClick;

        //	fill Drill Options (Name, TableName)
        comboDrill.AddElement(new ValueNamePair(null, ""));
        var sql = "SELECT t.AD_Table_ID, t.TableName, e.PrintName, NULLIF(e.PO_PrintName,e.PrintName) "
                  + "FROM AD_Column c "
                  + " INNER JOIN AD_Column used ON (c.ColumnName=used.ColumnName)"
                  + " INNER JOIN AD_Table t ON (used.AD_Table_ID=t.AD_Table_ID AND t.IsView='N' AND t.AD_Table_ID <> c.AD_Table_ID)"
                  + " INNER JOIN AD_Column cKey ON (t.AD_Table_ID=cKey.AD_Table_ID AND cKey.IsKey='Y')"
                  + " INNER JOIN AD_Element e ON (cKey.ColumnName=e.ColumnName) "
                  + "WHERE c.AD_Table_ID=? AND c.IsKey='Y' "
                  + "ORDER BY 3";
        var trl = !Env.IsBaseLanguage(Ctx, "AD_Element");
        if (trl)
        {
            sql = "SELECT t.AD_Table_ID, t.TableName, et.PrintName, NULLIF(et.PO_PrintName,et.PrintName) "
                  + "FROM AD_Column c"
                  + " INNER JOIN AD_Column used ON (c.ColumnName=used.ColumnName)"
                  + " INNER JOIN AD_Table t ON (used.AD_Table_ID=t.AD_Table_ID AND t.IsView='N' AND t.AD_Table_ID <> c.AD_Table_ID)"
                  + " INNER JOIN AD_Column cKey ON (t.AD_Table_ID=cKey.AD_Table_ID AND cKey.IsKey='Y')"
                  + " INNER JOIN AD_Element e ON (cKey.ColumnName=e.ColumnName)"
                  + " INNER JOIN AD_Element_Trl et ON (e.AD_Element_ID=et.AD_Element_ID) "
                  + "WHERE c.AD_Table_ID=? AND c.IsKey='Y'"
                  + " AND et.AD_Language=? "
                  + "ORDER BY 3";
        }

        try
        {
            var parameters = trl
                ? new object?[] { m_reportEngine!.GetPrintFormat().AD_Table_ID, Env.GetAD_Language(Ctx) }
                : new object?[] { m_reportEngine!.GetPrintFormat().AD_Table_ID };
            using var pstmt = DB.PrepareStatement(sql, parameters);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var tableName = GetString(rs, 1);
                var name = GetString(rs, 2);
                var poName = GetString(rs, 3);
                if (poName is not null)
                {
                    name += "/" + poName;
                }

                comboDrill.AddElement(new ValueNamePair(tableName, name));
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, sql, e);
        }

        if (comboDrill.GetItemCount() == 1)
        {
            labelDrill.Visible = false;
            comboDrill.Visible = false;
        }
        else
        {
            comboDrill.SelectedIndexChanged += ComboDrillChanged;
        }

        Revalidate();
    }   //	dynInit

    /// <summary>
    /// Fills the report combo box with the print formats of the table (Java <c>fillComboReport</c>).
    /// </summary>
    /// <param name="AD_PrintFormat_ID">the print format to select.</param>
    private void FillComboReport(int AD_PrintFormat_ID)
    {
        comboReport.SelectedIndexChanged -= ComboReportChanged;
        comboReport.RemoveAllItems();
        KeyNamePair? selectValue = null;
        //	fill Report Options
        var sql = MRole.GetDefault().AddAccessSQL(
            "SELECT AD_PrintFormat_ID, Name, Description "
            + "FROM AD_PrintFormat "
            + "WHERE AD_Table_ID=? "
            //	Added Lines by Armen
            + "AND IsActive='Y' "
            + "AND AD_Client_ID=? "
            //	End of Added Lines
            + "ORDER BY Name",
            "AD_PrintFormat", MRole.SQL_NOTQUALIFIED, MRole.SQL_RO);
        var AD_Table_ID = m_reportEngine!.GetPrintFormat().AD_Table_ID;
        try
        {
            using var pstmt = DB.PrepareStatement(sql, new object?[] { AD_Table_ID, Env.GetAD_Client_ID(Ctx) });
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var pp = new KeyNamePair(GetInt(rs, 0), GetString(rs, 1));
                comboReport.AddElement(pp);
                if (GetInt(rs, 0) == AD_PrintFormat_ID)
                {
                    selectValue = pp;
                }
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, sql, e);
        }

        var sb = new System.Text.StringBuilder("** ").Append(Msg.GetMsg(Ctx, "NewReport")).Append(" **");
        var ppNew = new KeyNamePair(-1, sb.ToString());
        comboReport.AddElement(ppNew);

        sb = new System.Text.StringBuilder("** ").Append(Msg.GetMsg(Ctx, "CopyReport")).Append(" **");
        var ppCopy = new KeyNamePair(-2, sb.ToString());
        comboReport.AddElement(ppCopy);

        if (selectValue is not null)
        {
            comboReport.SetSelectedItem(selectValue);
        }

        comboReport.SelectedIndexChanged += ComboReportChanged;
        //	FR [ 237 ]
        FillComboReportView();
    }   //	fillComboReport

    /// <summary>
    /// Fills the report-view combo box with the report views of the table (Java <c>fillComboReportView</c>).
    /// </summary>
    private void FillComboReportView()
    {
        comboReportView.SelectedIndexChanged -= ComboReportViewChanged;
        comboReportView.RemoveAllItems();
        KeyNamePair? selectValue = null;
        //	fill Report View Options
        string sql;
        //	For base language
        if (Env.IsBaseLanguage(Ctx, "AD_ReportView"))
        {
            sql = MRole.GetDefault().AddAccessSQL(
                "SELECT AD_ReportView_ID, COALESCE(PrintName, Name) AS Name "
                + "FROM AD_ReportView "
                + "WHERE AD_Table_ID = ? "
                + "AND IsActive='Y' "
                + "ORDER BY Name",
                "AD_ReportView", MRole.SQL_NOTQUALIFIED, MRole.SQL_RO);
        }
        else
        {
            sql = MRole.GetDefault().AddAccessSQL(
                "SELECT rv.AD_ReportView_ID, COALESCE(rvt.PrintName, rv.PrintName, rvt.Name, rv.Name) AS Name "
                + "FROM AD_ReportView rv "
                + "LEFT JOIN AD_ReportView_Trl rvt ON(rvt.AD_ReportView_ID = rv.AD_ReportView_ID "
                + "										AND rvt.AD_Language = '" + Env.GetAD_Language(Ctx) + "') "
                + "WHERE rv.AD_Table_ID = ? "
                + "AND rv.IsActive='Y' "
                + "ORDER BY rvt.Name",
                "rv", MRole.SQL_FULLYQUALIFIED, MRole.SQL_RO);
        }

        //	Get Table
        var AD_Table_ID = m_reportEngine!.GetPrintFormat().AD_Table_ID;
        //	Get Default Report View
        var AD_ReportView_ID = m_reportEngine!.GetPrintFormat().AD_ReportView_ID;
        //	Get from DB
        var pairs = DB.GetKeyNamePairs(sql, true, AD_Table_ID);
        //	fill combo
        foreach (var view in pairs)
        {
            comboReportView.AddElement(view);
            if (view.Key == AD_ReportView_ID)
            {
                selectValue = view;
            }
        }

        //	Select Default
        if (selectValue is not null)
        {
            comboReportView.SetSelectedItem(selectValue);
        }

        //	Add Listener
        comboReportView.SelectedIndexChanged += ComboReportViewChanged;
    }   //	fillComboReport

    /// <summary>
    /// Selects a report view from its id (Java <c>selectReportView</c>).
    /// </summary>
    /// <param name="p_AD_ReportView_ID">the report-view id.</param>
    private void SelectReportView(int p_AD_ReportView_ID)
    {
        comboReportView.SelectedIndexChanged -= ComboReportViewChanged;
        //	Select
        KeyNamePair? selectValue = null;
        for (var i = 0; i < comboReportView.GetItemCount(); i++)
        {
            if (comboReportView.GetItemAt(i) is KeyNamePair pp && pp.Key == p_AD_ReportView_ID)
            {
                selectValue = pp;
                break;
            }
        }

        //	Set Value
        if (selectValue is not null)
        {
            comboReportView.SetSelectedItem(selectValue);
        }
        else
        {
            comboReportView.SelectedIndex = 0;
        }

        //	Add Listener
        comboReportView.SelectedIndexChanged += ComboReportViewChanged;
    }

    /// <summary>
    /// Revalidates the settings after an environment change (Java <c>revalidate</c>): page maximum, scroll area, report
    /// information and current page.
    /// </summary>
    /// <remarks>Java overrides <c>Container.revalidate</c> with this report logic; the port keeps the Java name and body.
    /// <c>getViewport().setViewSize(...)</c> is reproduced through the view's size: the port keeps the view at
    /// <see cref="View.GetMaximumSize"/> (all pages) so that every page can be scrolled to, and applies Java's one-page size
    /// as the scroll pane's minimum size (see the class remarks).</remarks>
    public void Revalidate()
    {
        m_pageMax = m_viewPanel!.GetPageCount();
        spinner.Maximum = m_pageMax;

        //	scroll area (page size dependent)
        centerScrollPane.MinimumSize = new Size(
            m_viewPanel!.GetPaperWidth() + 30, m_viewPanel!.GetPaperHeight() + 15);
        m_viewPanel!.Size = m_viewPanel!.GetMaximumSize();

        //	Report Info
        Text = Msg.GetMsg(Ctx, "Report") + ": " + m_reportEngine!.GetName() + "  " + Env.GetHeader(Ctx, 0);
        var sb = new System.Text.StringBuilder();
        _ = sb.Append(m_viewPanel!.GetPaper()?.ToString(Ctx) ?? string.Empty)
            .Append(" - ").Append(Msg.GetMsg(Ctx, "DataCols")).Append('=')
            .Append(m_reportEngine!.GetColumnCount())
            .Append(", ").Append(Msg.GetMsg(Ctx, "DataRows")).Append('=')
            .Append(m_reportEngine!.GetRowCount());
        statusBar.SetStatusLine(sb.ToString());
        //
        SetPage(m_pageNo);
    }   //	revalidate

    /// <summary>
    /// Creates the menu bar (Java <c>createMenu</c>): File, View, Go, Tools, Window and Help menus and the tool-bar buttons.
    /// </summary>
    private void CreateMenu()
    {
        //      File
        var mFile = AEnv.GetMenu("File");
        _ = menuBar.Items.Add(mFile);
        _ = AEnv.AddMenuItem("PrintScreen", null, Keys.PrintScreen, mFile, cmd => ActionPerformed(cmd, null));
        _ = AEnv.AddMenuItem("ScreenShot", null, Keys.Shift | Keys.PrintScreen, mFile,
            cmd => ActionPerformed(cmd, null));
        _ = AEnv.AddMenuItem("Report", null, Keys.Alt | Keys.P, mFile, cmd => ActionPerformed(cmd, null));
        _ = mFile.DropDownItems.Add(new ToolStripSeparator());
        _ = AEnv.AddMenuItem("PrintCustomize", "Preference", null, mFile, cmd => ActionPerformed(cmd, null));
        _ = AEnv.AddMenuItem("Translate", null, null, mFile, cmd => ActionPerformed(cmd, null));
        _ = AEnv.AddMenuItem("Find", null, Keys.Control | Keys.F, mFile, cmd => ActionPerformed(cmd, null));
        _ = mFile.DropDownItems.Add(new ToolStripSeparator());
        _ = AEnv.AddMenuItem("PageSetup", null, null, mFile, cmd => ActionPerformed(cmd, null));
        _ = AEnv.AddMenuItem("Print", null, Keys.Control | Keys.P, mFile, cmd => ActionPerformed(cmd, null));
        if (m_isCanExport)
        {
            _ = AEnv.AddMenuItem("Export", null, null, mFile, cmd => ActionPerformed(cmd, null));
        }

        //	BR [1019]
        if (m_IsCanLoad)
        {
            _ = AEnv.AddMenuItem("Load", "Import", null, mFile, cmd => ActionPerformed(cmd, null));
        }

        _ = mFile.DropDownItems.Add(new ToolStripSeparator());
        _ = AEnv.AddMenuItem("End", null, Keys.Alt | Keys.X, mFile, cmd => ActionPerformed(cmd, null));
        _ = AEnv.AddMenuItem("Logout", null, Keys.Shift | Keys.Alt | Keys.L, mFile,
            cmd => ActionPerformed(cmd, null));
        _ = AEnv.AddMenuItem("Exit", null, Keys.Shift | Keys.Alt | Keys.X, mFile,
            cmd => ActionPerformed(cmd, null));

        //      View
        var mView = AEnv.GetMenu("View");
        _ = menuBar.Items.Add(mView);

        var role = MRole.GetDefault();
        if (role.IsAllow_Info_Product())
        {
            _ = AEnv.AddMenuItem("InfoProduct", null, Keys.Alt | Keys.I, mView, cmd => ActionPerformed(cmd, null));
        }

        if (role.IsAllow_Info_BPartner())
        {
            _ = AEnv.AddMenuItem("InfoBPartner", null, Keys.Alt | Keys.Control | Keys.I, mView,
                cmd => ActionPerformed(cmd, null));
        }

        if (role.IsShowAcct == "Y" && role.IsAllow_Info_Account())
        {
            _ = AEnv.AddMenuItem("InfoAccount", null, Keys.Alt | Keys.Control | Keys.I, mView,
                cmd => ActionPerformed(cmd, null));
        }

        if (role.IsAllow_Info_Schedule())
        {
            _ = AEnv.AddMenuItem("InfoSchedule", null, null, mView, cmd => ActionPerformed(cmd, null));
        }

        //	FR [ 1966328 ]
        if (role.IsAllow_Info_MRP())
        {
            _ = AEnv.AddMenuItem("InfoMRP", "Info", null, mView, cmd => ActionPerformed(cmd, null));
        }

        if (role.IsAllow_Info_CRP())
        {
            _ = AEnv.AddMenuItem("InfoCRP", "Info", null, mView, cmd => ActionPerformed(cmd, null));
        }

        _ = mView.DropDownItems.Add(new ToolStripSeparator());
        if (role.IsAllow_Info_Order())
        {
            _ = AEnv.AddMenuItem("InfoOrder", "Info", null, mView, cmd => ActionPerformed(cmd, null));
        }

        if (role.IsAllow_Info_Invoice())
        {
            _ = AEnv.AddMenuItem("InfoInvoice", "Info", null, mView, cmd => ActionPerformed(cmd, null));
        }

        if (role.IsAllow_Info_InOut())
        {
            _ = AEnv.AddMenuItem("InfoInOut", "Info", null, mView, cmd => ActionPerformed(cmd, null));
        }

        if (role.IsAllow_Info_Payment())
        {
            _ = AEnv.AddMenuItem("InfoPayment", "Info", null, mView, cmd => ActionPerformed(cmd, null));
        }

        if (role.IsAllow_Info_CashJournal())
        {
            _ = AEnv.AddMenuItem("InfoCashLine", "Info", null, mView, cmd => ActionPerformed(cmd, null));
        }

        if (role.IsAllow_Info_Resource())
        {
            _ = AEnv.AddMenuItem("InfoAssignment", "Info", null, mView, cmd => ActionPerformed(cmd, null));
        }

        if (role.IsAllow_Info_Asset())
        {
            _ = AEnv.AddMenuItem("InfoAsset", "Info", null, mView, cmd => ActionPerformed(cmd, null));
        }

        //		Go
        var mGo = AEnv.GetMenu("Go");
        _ = menuBar.Items.Add(mGo);
        _ = AEnv.AddMenuItem("First", "First", Keys.Alt | Keys.PageUp, mGo, cmd => ActionPerformed(cmd, null));
        _ = AEnv.AddMenuItem("PreviousPage", "Previous", Keys.Alt | Keys.Up, mGo,
            cmd => ActionPerformed(cmd, null));
        _ = AEnv.AddMenuItem("NextPage", "Next", Keys.Alt | Keys.Down, mGo, cmd => ActionPerformed(cmd, null));
        _ = AEnv.AddMenuItem("Last", "Last", Keys.Alt | Keys.PageDown, mGo, cmd => ActionPerformed(cmd, null));

        //      Tools
        var mTools = AEnv.GetMenu("Tools");
        _ = menuBar.Items.Add(mTools);
        _ = AEnv.AddMenuItem("Calculator", null, null, mTools, cmd => ActionPerformed(cmd, null));
        _ = AEnv.AddMenuItem("Calendar", null, null, mTools, cmd => ActionPerformed(cmd, null));
        var user = MUser.Get(Env.GetCtx());
        if (user.IsAdministrator())
        {
            _ = AEnv.AddMenuItem("Editor", null, null, mTools, cmd => ActionPerformed(cmd, null));
        }

        _ = AEnv.AddMenuItem("Script", null, null, mTools, cmd => ActionPerformed(cmd, null));
        _ = mTools.DropDownItems.Add(new ToolStripSeparator());
        _ = AEnv.AddMenuItem("Preference", null, null, mTools, cmd => ActionPerformed(cmd, null));

        //		Window — Java: new WindowMenu(aMenu.getWindowManager(), this).
        //		(WindowMenu fills itself from AEnv.GetWindowManager()).
        var mWindow = new WindowMenu(AEnv.GetWindowManager(), this);
        _ = menuBar.Items.Add(mWindow);

        //      Help
        var mHelp = AEnv.GetMenu("Help");
        _ = menuBar.Items.Add(mHelp);
        _ = AEnv.AddMenuItem("Online", null, null, mHelp, cmd => ActionPerformed(cmd, null));
        _ = AEnv.AddMenuItem("SendMail", null, null, mHelp, cmd => ActionPerformed(cmd, null));
        _ = AEnv.AddMenuItem("About", null, null, mHelp, cmd => ActionPerformed(cmd, null));

        //	---- ToolBar ----
        //
        SetButton(bPrint, "Print", "Print");
        SetButton(bSendMail, "SendMail", "SendMail");
        SetButton(bPageSetup, "PageSetup", "PageSetup");
        SetButton(bArchive, "Archive", "Archive");
        if (m_isCanExport)
        {
            SetButton(bExport, "Export", "Export");
        }

        //
        SetButton(bNext, "NextPage", "Next");
        SetButton(bPrevious, "PreviousPage", "Previous");
        //
        SetButton(bFind, "Find", "Find");
        SetButton(bCustomize, "PrintCustomize", "Preference");
        //
        SetButton(bEnd, "End", "End");
        //	BR [1019]
        if (m_IsCanLoad)
        {
            SetButton(bLoad, "Load", "Import");
        }
    }   //  createMenu

    /// <summary>
    /// Sets a tool-bar button's text, tooltip, action command, icon and size (Java <c>setButton</c>).
    /// </summary>
    /// <param name="button">the button.</param>
    /// <param name="cmd">the action command.</param>
    /// <param name="file">the Java icon file name, mapped to the port's glyph.</param>
    private void SetButton(CButton button, string cmd, string file)
    {
        var text = Msg.GetMsg(Ctx, cmd);
        button.ToolTipText = text;
        button.Tag = cmd;
        //
        //	Java: ImageIcon ii24 = Env.getImageIcon(file+"24.gif") — the port renders a Font Awesome glyph instead (the GIF
        //	icon set is not shipped); an unmapped name stays without an icon, like Java's null icon.
        button.Image = GetGlyph(file, 24);
        button.Margin = AppsAction.BUTTON_INSETS;
        button.Size = AppsAction.BUTTON_SIZE;
        button.Click += (_, _) => ActionPerformed(cmd, button);
    }   //	setButton

    /// <summary>
    /// Maps a Java icon file name to a Font Awesome glyph image (Java <c>Env.getImageIcon(file + "24.gif")</c>).
    /// </summary>
    /// <param name="file">the Java icon name without size/extension.</param>
    /// <param name="size">the bitmap size.</param>
    /// <returns>the glyph image, or <see langword="null"/> when the name has no glyph.</returns>
    private static Image? GetGlyph(string file, int size)
    {
        var glyph = file switch
        {
            "Print" => PrintGlyph,
            "SendMail" => AIcon.Mail,
            "PageSetup" => PageSetupGlyph,
            "Archive" => ArchiveGlyph,
            "Export" => ExportGlyph,
            "Next" => AIcon.Next,
            "Previous" => AIcon.Previous,
            "Find" => AIcon.Query,
            "Preference" => AIcon.Editor,
            "End" => AIcon.Exit,
            "Import" => LoadGlyph,
            _ => '\0',
        };
        return glyph == '\0' ? null : AIcon.GetIcon(glyph, size);
    }

    /// <summary>
    /// Disposes the viewer: clears the window context and the report references (Java <c>dispose</c>).
    /// </summary>
    /// <param name="disposing">whether managed resources are being released.</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Env.ClearWinContext(Ctx, m_WindowNo);
            m_reportEngine = null;
            m_viewPanel = null;
            m_ctx = null;
        }

        base.Dispose(disposing);
    }   //	dispose

    /**************************************************************************
     * 	Action Listener
     */

    /// <summary>
    /// Action listener (Java <c>actionPerformed(ActionEvent)</c>): dispatches on the source control first and then on the
    /// action command, and falls back to <see cref="AEnv.ActionPerformed"/> for the shared menu commands.
    /// </summary>
    /// <param name="cmd">the action command (Java's <c>e.getActionCommand()</c>; may be empty for combo sources).</param>
    /// <param name="source">the control that raised the action, or <see langword="null"/> (Java's <c>e.getSource()</c>).</param>
    public void ActionPerformed(string? cmd, Control? source)
    {
        if (m_setting)
        {
            return;
        }

        cmd ??= string.Empty;
        Log.Config(cmd);
        Cursor = Cursors.WaitCursor;
        //
        if (ReferenceEquals(source, comboZoom))
        {
            CmdZoom();
        }
        else if (ReferenceEquals(source, comboReport))
        {
            CmdReport();
        }
        else if (ReferenceEquals(source, comboReportView))   //	FR [ 237 ]
        {
            CmdReportView();
        }
        else if (ReferenceEquals(source, comboDrill))
        {
            CmdDrill();
        }
        else if (ReferenceEquals(source, summary))   //	FR 201156
        {
            m_reportEngine!.SetSummary(summary.Checked);
            CmdIsSummary();
        }
        else if (cmd == "First")
        {
            SetPage(1);
        }
        else if (cmd is "PreviousPage" or "Previous")
        {
            SetPage(m_pageNo - 1);
        }
        else if (cmd is "NextPage" or "Next")
        {
            SetPage(m_pageNo + 1);
        }
        else if (cmd == "Last")
        {
            SetPage(m_pageMax);
        }
        else if (cmd == "Find")
        {
            CmdFind();
        }
        else if (cmd == "Export")
        {
            CmdExport();
        }
        else if (cmd == "Print")
        {
            CmdPrint();
        }
        else if (cmd == "SendMail")
        {
            CmdSendMail();
        }
        else if (cmd == "Archive")
        {
            CmdArchive();
        }
        else if (cmd == "PrintCustomize")
        {
            CmdCustomize();
        }
        else if (cmd == "PageSetup")
        {
            CmdPageSetup();
        }
        else if (cmd == "Translate")
        {
            CmdTranslate();
        }
        else if (cmd == "End")
        {
            Dispose();
        }
        else if (cmd == "Load")
        {
            CmdLoadFormat();
        }
        //
        else if (!AEnv.ActionPerformed(cmd, m_WindowNo, this))
        {
            Log.Log(LogLevel.Severe, "unknown action=" + cmd);
        }
        //
        Cursor = Cursors.Default;
    }   //	actionPerformed

    /// <summary>
    /// Change listener of the page spinner (Java <c>stateChanged(ChangeEvent)</c>).
    /// </summary>
    /// <param name="e">the event.</param>
    /// <remarks>Java compared <c>e.getSource()</c> with the spinner and, in the <c>else</c> branch, derived the page from the
    /// viewport position. The viewport change listener is commented out in Java (<c>centerScrollPane.getViewport()
    /// .addChangeListener(this)</c>), so that branch is unreachable there; in the port the only registration is
    /// <see cref="NumericUpDown.ValueChanged"/>, so the spinner value is the page (the Java <c>else</c> branch's formula is
    /// documented here: <c>Math.round(viewPanel.getPageNoAt(viewport.getViewPosition()))</c>, i.e.
    /// <see cref="View.GetPageNoAt"/> over the negated <see cref="ScrollableControl.AutoScrollPosition"/>).</remarks>
    public void StateChanged(EventArgs e)
    {
        _ = e;
        if (m_setting)
        {
            return;
        }

        m_setting = true;
        var newPage = (int)spinner.Value;
        SetPage(newPage);
        m_setting = false;
    }   //	stateChanged

    /// <summary>
    /// Sets the current page (Java <c>setPage</c>): clamps it, enables the page buttons, scrolls the view and updates the
    /// spinner and the status bar.
    /// </summary>
    /// <param name="page">the page number.</param>
    private void SetPage(int page)
    {
        m_setting = true;
        m_pageNo = page;
        if (m_pageNo < 1)
        {
            m_pageNo = 1;
        }

        if (page > m_pageMax)
        {
            m_pageNo = m_pageMax;
        }

        bPrevious.Enabled = m_pageNo != 1;
        bNext.Enabled = m_pageNo != m_pageMax;
        //
        var pageRectangle = m_viewPanel!.GetRectangleOfPage(m_pageNo);
        //	Java: pageRectangle.x -= getMarginSize(true); pageRectangle.y -= getMarginSize(true); ? the ported
        //	RectangleSpec is an immutable record struct, so the scroll location is computed instead of mutating it.
        var scrollLocation = new Point(
            pageRectangle.X - m_viewPanel.GetMarginSize(true),
            pageRectangle.Y - m_viewPanel.GetMarginSize(true));
        centerScrollPane.AutoScrollPosition = scrollLocation;
        //	Java: System.out.println("scrollTo " + pageRectangle);

        //	Set Page
        spinner.Value = m_pageNo;
        var sb = new System.Text.StringBuilder(Msg.GetMsg(Ctx, "Page"))
            .Append(' ').Append(m_pageNo)
            .Append(m_viewPanel!.GetPageInfo(m_pageNo))
            .Append(' ').Append(Msg.GetMsg(Ctx, "of")).Append(' ')
            .Append(m_pageMax)
            .Append(m_viewPanel!.GetPageInfoMax());
        statusBar.SetStatusDB(sb.ToString());
        m_setting = false;
    }   //	setPage

    /**************************************************************************
     * 	(Re)Set Drill Across Cursor
     */

    /// <summary>
    /// Switches between drill-down and drill-across and sets the matching cursor (Java <c>cmd_drill</c>).
    /// </summary>
    private void CmdDrill()
    {
        m_drillDown = comboDrill.SelectedIndex < 1;	//	-1 or 0
        if (m_drillDown)
        {
            Cursor = Cursors.Default;
        }
        else
        {
            Cursor = Cursors.Hand;
        }
    }   //	cmd_drill

    /// <summary>
    /// Mouse listener of the view panel (Java's anonymous <c>MouseAdapter.mouseClicked</c>).
    /// </summary>
    /// <param name="sender">the view panel.</param>
    /// <param name="e">the mouse event.</param>
    private void ViewPanelMouseClick(object? sender, MouseEventArgs e)
    {
        _ = sender;
        //	Java: SwingUtilities.isRightMouseButton(e) / e.getClickCount() > 1.
        if (e.Button == MouseButtons.Right)
        {
            MouseClicked(e, true);
        }
        else if (e.Clicks > 1)
        {
            MouseClicked(e, false);
        }
    }

    /// <summary>
    /// Handles a (right) click on the view panel (Java <c>mouse_clicked</c>): right click opens the drill popup, a double
    /// click executes the drill.
    /// </summary>
    /// <param name="e">the mouse event.</param>
    /// <param name="rightClick">whether the click was a right click.</param>
    private void MouseClicked(MouseEventArgs e, bool rightClick)
    {
        var point = e.Location;
        Log.Info("Right=" + rightClick + " - " + point);
        if (rightClick)
        {
            m_ddQ = m_viewPanel!.GetDrillDown(point);
            m_daQ = m_viewPanel!.GetDrillAcross(point);
            m_ddM = null;
            m_daM = null;
            if (m_ddQ is null && m_daQ is null)
            {
                return;
            }

            //	Create Menu
            var pop = new ContextMenuStrip();
            var wi = AIcon.GetIcon(AIcon.TreeLeaf, 16);
            if (m_ddQ is not null)
            {
                m_ddM = CreateMenuItem(m_ddQ, wi);
                m_ddM.ToolTipText = m_ddQ.ToString();
                //	Java: m_ddM.addActionListener(this), and actionPerformed dispatched on e.getSource() == m_ddM.
                var drillDownItem = m_ddM;
                drillDownItem.Click += (_, _) => MenuItemClicked(drillDownItem);
                _ = pop.Items.Add(drillDownItem);
            }

            if (m_daQ is not null)
            {
                m_daM = CreateMenuItem(m_daQ, wi);
                m_daM.ToolTipText = m_daQ.ToString();
                var drillAcrossItem = m_daM;
                drillAcrossItem.Click += (_, _) => MenuItemClicked(drillAcrossItem);
                _ = pop.Items.Add(drillAcrossItem);
            }

            var pp = e.Location;
            pop.Show(m_viewPanel, pp);
            return;
        }

        Cursor = Cursors.WaitCursor;
        if (m_drillDown)
        {
            var query = m_viewPanel!.GetDrillDown(point);
            if (query is not null)
            {
                Log.Info("Drill Down: " + query.GetWhereClause(true));
                ExecuteDrill(query);
            }
        }
        else if (comboDrill.SelectedItem is not null && comboDrill.SelectedIndex > 0)
        {
            var query = m_viewPanel!.GetDrillAcross(point);
            if (query is not null)
            {
                var pp = (NamePair)comboDrill.SelectedItem;
                query.SetTableName(pp.GetID());
                Log.Info("Drill Accross: " + query.GetWhereClause(true));
                ExecuteDrill(query);
            }
        }

        CmdDrill();	//	setCursor
    }   //	mouse_clicked

    /// <summary>
    /// Creates a drill popup menu item with Java's display name and (optional) window icon (Java
    /// <c>new CMenuItem(query.getDisplayName(ctx), wi)</c>).
    /// </summary>
    /// <param name="query">the drill query.</param>
    /// <param name="icon">the icon image, or <see langword="null"/> (Java's missing <c>mWindow.gif</c> case).</param>
    /// <returns>the menu item.</returns>
    private CMenuItem CreateMenuItem(MQuery query, Image? icon)
    {
        var text = query.GetDisplayName(Ctx) ?? string.Empty;
        return icon is null ? new CMenuItem(text) : new CMenuItem(text, icon);
    }

    /// <summary>
    /// Dispatches a drill popup click (Java's <c>actionPerformed</c> source test <c>e.getSource() == m_ddM</c> /
    /// <c>== m_daM</c>): a tool-strip item is not a <see cref="Control"/>, so the menu item is passed instead of being
    /// compared with the event source.
    /// </summary>
    /// <param name="item">the menu item that was clicked.</param>
    private void MenuItemClicked(CMenuItem item)
    {
        if (ReferenceEquals(item, m_ddM))
        {
            CmdWindow(m_ddQ);
        }
        else if (ReferenceEquals(item, m_daM))
        {
            CmdWindow(m_daQ);
        }
    }

    /// <summary>
    /// Executes the drill to a query (Java <c>executeDrill</c>): opens the report of the target table when the role allows it.
    /// </summary>
    /// <param name="query">the query.</param>
    private void ExecuteDrill(MQuery query)
    {
        var AD_Table_ID = AReport.GetAD_Table_ID(query.GetTableName());
        if (!MRole.GetDefault().CanReportTable(AD_Table_ID))
        {
            Error(m_WindowNo, this, "AccessCannotReport", query.GetTableName());
            return;
        }

        if (AD_Table_ID != 0)
        {
            _ = new AReport(AD_Table_ID, null, query);
        }
        else
        {
            Log.Warning("No Table found for " + query.GetWhereClause(true));
        }
    }   //	executeDrill

    /// <summary>
    /// Opens the window of a query (Java <c>cmd_window</c> → <c>AEnv.zoom(MQuery)</c>; see <see cref="Zoom"/>).
    /// </summary>
    /// <param name="query">the query.</param>
    private void CmdWindow(MQuery? query)
    {
        if (query is null)
        {
            return;
        }

        Zoom(query);
    }   //	cmd_window

    /**************************************************************************
     * 	Print Report
     */

    /// <summary>
    /// Prints the report with the print dialog flag set (Java <c>cmd_print</c>).
    /// </summary>
    private void CmdPrint()
    {
        Cursor = Cursors.WaitCursor;
        m_reportEngine!.GetPrintInfo().SetWithDialog(true);
        m_reportEngine!.Print();
        CmdDrill();	//	setCursor
    }   //	cmd_print

    /// <summary>
    /// Sends the report by e-mail (Java <c>cmd_sendMail</c>).
    /// </summary>
    /// <remarks><b>Gap</b>: Java created an <c>org.compiere.apps.EMailDialog</c> with the generated PDF attachment; that
    /// dialog is not ported, so the attachment is produced (the Java step) and the missing dialog is reported through
    /// <see cref="ADialog"/> with the mail subject.</remarks>
    private void CmdSendMail()
    {
        var to = "";
        var from = MUser.Get(Env.GetCtx(), Env.GetAD_User_ID(Env.GetCtx()));
        var subject = m_reportEngine!.GetName();
        var message = "";
        FileInfo? attachment = null;

        try
        {
            attachment = m_reportEngine!.GetPDF(null);
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "", e);
        }

        //	Send it — Java: new EMailDialog(this, Msg.getMsg(Env.getCtx(), "SendMail"), from, to, subject, message, attachment).
        _ = new EMailDialog(this, Msg.GetMsg(Env.GetCtx(), "SendMail"), from, to, subject, message, attachment);
    }   //	cmd_sendMail

    /// <summary>
    /// Archives the report directly (Java <c>cmd_archive</c>).
    /// </summary>
    private void CmdArchive()
    {
        var success = false;
        var data = new ITextDocument().GetPDFAsArray(m_reportEngine!.GetLayout().GetPageable(false)!);	//	No Copy
        if (data is not null)
        {
            var archive = new MArchive(Env.GetCtx(), m_reportEngine!.GetPrintInfo(), null);
            archive.SetBinaryData(data);
            success = archive.Save();
        }

        if (success)
        {
            ADialog.Info(m_WindowNo, this, "Archived");
        }
        else
        {
            ADialog.Error(m_WindowNo, this, "ArchiveError");
        }
    }   //	cmd_archive

    /// <summary>
    /// Shows the page-setup dialog (Java <c>cmd_pageSetup</c>).
    /// </summary>
    /// <remarks><b>Gap</b>: Java called <c>ReportEngine.pageSetupDialog()</c>, a documented gap of the ported
    /// <see cref="ReportEngine"/> (it needs <c>PrinterJob</c>/<c>PageFormat</c>; see the <see cref="CPaper"/> remarks). The
    /// step and the revalidation around it are kept and the missing dialog is reported; the layout keeps its paper.</remarks>
    private void CmdPageSetup()
    {
        Cursor = Cursors.WaitCursor;
        //	Java: m_reportEngine!.pageSetupDialog();
        Log.Warning("pageSetupDialog is not ported (PrinterJob/PageFormat absent)");
        ADialog.Info(m_WindowNo, this,
            Msg.GetMsg(Ctx, "PageSetup") + ": " + "pageSetupDialog is not ported; the paper of the layout is unchanged.");
        Revalidate();
        CmdDrill();	//	setCursor
    }   //	cmd_pageSetup

    /// <summary>
    /// Exports the report (Java <c>cmd_export</c>): builds the filter list from the export handler, asks for a file and runs the
    /// chosen exporter.
    /// </summary>
    private void CmdExport()
    {
        Log.Config("");
        if (!m_isCanExport)
        {
            Error(m_WindowNo, this, "AccessCannotExport", Text);
            return;
        }

        //
        //	Java: JFileChooser chooser = new JFileChooser(); setDialogType(SAVE_DIALOG); setFileSelectionMode(FILES_ONLY);
        //	      setDialogTitle(Msg.getMsg(m_ctx, "Export") + ": " + getTitle()).
        using var chooser = new SaveFileDialog
        {
            Title = Msg.GetMsg(Ctx, "Export") + ": " + Text,
            AddExtension = false,
        };
        //
        exportHandler = new ReportExportHandler(Ctx, m_reportEngine!);
        var filters = new List<ExtensionFileFilter>();
        var filterText = new System.Text.StringBuilder();
        if (exportHandler!.GetExportFormatList() is { } exportFormats)
        {
            foreach (var exportFormat in exportFormats)
            {
                if (exportFormat.GetExtension().Equals("arxml", StringComparison.Ordinal) && !m_IsCanLoad)
                {
                    continue;
                }

                //	For all
                var filter = new ExtensionFileFilter(exportFormat.GetExtension(), exportFormat.GetName());
                filters.Add(filter);
                if (filterText.Length > 0)
                {
                    _ = filterText.Append('|');
                }

                _ = filterText.Append(filter.GetDescription()).Append("|*.").Append(filter.GetExtension());
            }
        }

        chooser.Filter = filterText.ToString();
        //
        if (chooser.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        //	Java: String exportName = chooser.getFileFilter().getDescription();
        var selectedFilter = chooser.FilterIndex >= 1 && chooser.FilterIndex <= filters.Count
            ? filters[chooser.FilterIndex - 1]
            : null;
        var exportName = selectedFilter?.GetDescription();
        //	Create File
        var outFile = ExtensionFileFilter.GetFile(new FileInfo(chooser.FileName), selectedFilter);
        try
        {
            //	Java: outFile.createNewFile() — create only when it does not exist.
            if (!outFile.Exists)
            {
                outFile.Create().Dispose();
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "", e);
            Error(m_WindowNo, this, "FileCannotCreate", e is global::Adempiere.Exceptions.AdempiereException ae ? ae.GetLocalizedMessage() : e.Message);
            return;
        }

        var ext = outFile.FullName;
        //	no extension
        var lastDot = ext.LastIndexOf('.');
        if (lastDot == -1)
        {
            Error(m_WindowNo, this, "FileInvalidExtension", null);
            return;
        }

        ext = ext[(lastDot + 1)..].ToLowerInvariant();
        Log.Config("File=" + outFile.FullName + "; Type=" + ext);

        Cursor = Cursors.WaitCursor;
        var exporter = exportHandler!.GetExporter(exportName ?? string.Empty);
        if (exporter is null)
        {
            Error(m_WindowNo, this, "FileInvalidExtension", ext);
            CmdDrill();	//	setCursor
            return;
        }

        _ = exporter.ExportTo(outFile);
        CmdDrill();	//	setCursor
    }   //	cmd_export

    /// <summary>
    /// Report combo action: when a new format is selected, its default report view is selected too, then the report is
    /// called (Java <c>cmd_report</c>).
    /// </summary>
    private void CmdReport()
    {
        if (comboReport.SelectedItem is KeyNamePair pp && pp.Key >= 0)
        {
            //	Set Default Report View
            var pf = MPrintFormat.Get(Env.GetCtx(), pp.Key, true);
            if (pf is not null)
            {
                SelectReportView(pf.AD_ReportView_ID);
            }
        }

        //	Call Report
        CmdReport(false);
    }

    /// <summary>
    /// Calls the report when the summary flag changed (Java <c>cmd_isSummary</c>, FR [ 238 ]).
    /// </summary>
    private void CmdIsSummary()
    {
        CmdReport(true);
    }

    /// <summary>
    /// Report-view combo action: re-runs the same report with the other where clause (Java <c>cmd_reportView</c>, FR [ 237 ]).
    /// </summary>
    private void CmdReportView()
    {
        CmdReport(false);
    }

    /// <summary>
    /// Starts another report, creates a new one or copies the current one, then shows it (Java <c>cmd_report</c>).
    /// </summary>
    /// <param name="isSummaryChanged">whether the <c>Is Summary</c> check box was the trigger.</param>
    private void CmdReport(bool isSummaryChanged)
    {
        if (comboReport.SelectedItem is not KeyNamePair pp)
        {
            return;
        }

        //
        Cursor = Cursors.WaitCursor;
        MPrintFormat? pf = null;
        var AD_PrintFormat_ID = pp.Key;

        //	create new
        if (AD_PrintFormat_ID == -1)
        {
            var AD_ReportView_ID = m_reportEngine!.GetPrintFormat().AD_ReportView_ID;
            if (AD_ReportView_ID != 0)
            {
                var name = m_reportEngine!.GetName();
                var index = name.LastIndexOf('_');
                if (index != -1)
                {
                    name = name[..index];
                }

                pf = MPrintFormat.CreateFromReportView(Ctx, AD_ReportView_ID, name);
            }
            else
            {
                var AD_Table_ID = m_reportEngine!.GetPrintFormat().AD_Table_ID;
                pf = MPrintFormat.CreateFromTable(Ctx, AD_Table_ID);
            }

            if (pf is not null)
            {
                FillComboReport(pf.GetID());
            }
            else
            {
                return;
            }
        }
        //copy current
        else if (AD_PrintFormat_ID == -2)
        {
            var current = m_reportEngine!.GetPrintFormat();
            if (current is not null)
            {
                pf = MPrintFormat.CopyToClient(Ctx, current.AD_PrintFormat_ID, Env.GetAD_Client_ID(Ctx));

                if (pf is not null)
                {
                    FillComboReport(pf.GetID());
                }
                else
                {
                    return;
                }
            }
            else
            {
                return;
            }
        }
        else
        {
            pf = MPrintFormat.Get(Env.GetCtx(), AD_PrintFormat_ID, true);
        }

        //	FR [ 238 ]
        if (pf is null)
        {
            return;
        }

        //
        if (!isSummaryChanged)
        {
            summary.Checked = pf.IsSummary == "Y";
        }

        // Set Summary for report
        m_reportEngine!.SetSummary(summary.Checked);
        //	Get Language from previous - thanks Gunther Hoppe
        if (m_reportEngine!.GetPrintFormat() is { } previousFormat)
        {
            pf.SetLanguage(previousFormat.GetLanguage());     //	needs to be re-set - otherwise viewer will be blank
            pf.SetTranslationLanguage(previousFormat.GetLanguage());
        }

        //	FR [ 237 ]
        if (comboReportView.SelectedItem is KeyNamePair reportView)
        {
            m_reportEngine!.SetAD_ReportView_ID(reportView.Key);
        }

        //
        m_reportEngine!.SetPrintFormat(pf);
        ReloadView(true);
        Revalidate();

        CmdDrill();	//	setCursor
    }   //	cmd_report

    /// <summary>
    /// Query report (Java <c>cmd_find</c>): opens the find dialog of the report's tab, or launches the process parameters when
    /// the table has no tab.
    /// </summary>
    private void CmdFind()
    {
        Cursor = Cursors.WaitCursor;
        var AD_Table_ID = m_reportEngine!.GetPrintFormat().AD_Table_ID;

        string? title = null;
        string? tableName = null;

        //	Get Find Tab Info
        var sql = "SELECT t.AD_Tab_ID "
                  //	,w.Name, t.Name, w.IsDefault, t.SeqNo, ABS (tt.AD_Window_ID-t.AD_Window_ID)
                  + "FROM AD_Tab t"
                  + " INNER JOIN AD_Window w ON (t.AD_Window_ID=w.AD_Window_ID)"
                  + " INNER JOIN AD_Table tt ON (t.AD_Table_ID=tt.AD_Table_ID) "
                  + "WHERE tt.AD_Table_ID=? "
                  + "ORDER BY w.IsDefault DESC, t.SeqNo, ABS (tt.AD_Window_ID-t.AD_Window_ID)";
        var AD_Tab_ID = DB.GetSQLValue(null, sql, AD_Table_ID);
        // ASP
        var client = MClient.Get(Ctx);
        var aSPFilter = "";
        if (client.IsUseASP == "Y")
        {
            aSPFilter =
                "     AND (   AD_Tab_ID IN ( "
                // Just ASP subscribed tabs for client "
                + "              SELECT t.AD_Tab_ID "
                + "                FROM ASP_Tab t, ASP_Window w, ASP_Level l, ASP_ClientLevel cl "
                + "               WHERE w.ASP_Level_ID = l.ASP_Level_ID "
                + "                 AND cl.AD_Client_ID = " + client.AD_Client_ID
                + "                 AND cl.ASP_Level_ID = l.ASP_Level_ID "
                + "                 AND t.ASP_Window_ID = w.ASP_Window_ID "
                + "                 AND t.IsActive = 'Y' "
                + "                 AND w.IsActive = 'Y' "
                + "                 AND l.IsActive = 'Y' "
                + "                 AND cl.IsActive = 'Y' "
                + "                 AND t.ASP_Status = 'S') " // Show
                + "OR "
                //	+ show ASP exceptions for client
                + "	EXISTS(SELECT 1 FROM ASP_ClientException ce "
                + "				WHERE ce.AD_Tab_ID = t.AD_Tab_ID "
                + "				AND ce.AD_Client_ID = " + client.AD_Client_ID
                + "				AND ce.IsActive = 'Y' "
                + "				AND ce.AD_Tab_ID IS NOT NULL "
                + "				AND ce.AD_Field_ID IS NULL "
                + "				AND ce.ASP_Status = 'S') "	//	Show
                //	minus hide ASP exceptions for client
                + "AND EXISTS(SELECT 1 FROM ASP_ClientException ce "
                + "				WHERE ce.AD_Tab_ID = t.AD_Tab_ID "
                + "				AND ce.AD_Client_ID = " + client.AD_Client_ID
                + "				AND ce.IsActive = 'Y' "
                + "				AND ce.AD_Tab_ID IS NOT NULL "
                + "				AND ce.AD_Field_ID IS NULL "
                + "				AND ce.ASP_Status = 'H')"	//	Hide
                + " OR EXISTS(SELECT 1 FROM ASP_Level l "
                + "					INNER JOIN ASP_ClientLevel cl ON(cl.ASP_Level_ID = l.ASP_Level_ID) "
                + "				WHERE cl.AD_Client_ID = " + client.AD_Client_ID
                + "				AND l.IsActive = 'Y' "
                + "				AND cl.IsActive = 'Y' "
                + "				AND l.Type = 'C') "	//	Show
                + ") ";
        }

        //
        //jobriant - Feature #544
        sql = "SELECT t.Name, t.TableName FROM AD_Tab_v t WHERE t.AD_Tab_ID=? " + aSPFilter;

        if (!Env.IsBaseLanguage(Env.GetCtx(), "AD_Tab"))
        {
            sql = "SELECT t.Name, t.TableName FROM AD_Tab_vt t WHERE t.AD_Tab_ID=?"
                  + " AND t.AD_Language='" + Env.GetAD_Language(Env.GetCtx()) + "' " + aSPFilter;
        }

        try
        {
            using var pstmt = DB.PrepareStatement(sql, new object?[] { AD_Tab_ID });
            using var rs = pstmt.ExecuteReader();
            //
            if (rs.Read())
            {
                title = GetString(rs, 0);
                tableName = GetString(rs, 1);
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, sql, e);
        }

        GridField[]? findFields = null;
        if (tableName is not null)
        {
            findFields = GridField.CreateFields(Ctx, m_WindowNo, 0, AD_Tab_ID);
        }

        //	FR [ 295 ]
        if (findFields is null)		//	No Tab for Table exists
        {
            bFind.Enabled = false;
            if (LaunchProcessPara())
            {
                Revalidate();
            }
            else
            {
                return;
            }
        }
        else
        {
            var whereExtended = m_reportEngine!.GetWhereExtended() ?? "";
            var find = new Find(this, m_reportEngine!.GetWindowNo(), title, AD_Tab_ID, AD_Table_ID, tableName!,
                whereExtended, findFields, 1);
            m_reportEngine!.SetQuery(find.GetQuery());
            find.Dispose();
            ReloadView(false);
            Revalidate();
        }

        CmdDrill();	//	setCursor
    }   //	cmd_find

    /// <summary>
    /// Launches the process parameters for a re-query (Java <c>launchProcessPara</c>, FR [ 295 ]).
    /// </summary>
    /// <returns>whether the report was re-queried.</returns>
    /// <remarks><b>Gap</b>: Java opened a <c>ProcessModalDialog</c> to collect the parameters and ran the process through the
    /// Swing <c>ProcessCtl</c>; neither is ported. The process instance is built exactly as in Java and started synchronously
    /// through the ported <see cref="ServerProcessCtl"/> (the substitution <c>AProcessAction</c>/<c>ProcessBuilder</c>
    /// document); the parameter dialog and its OK/cancel outcome therefore do not exist, and the re-query is performed as if
    /// the dialog had been confirmed.</remarks>
    private bool LaunchProcessPara()
    {
        if (m_reportEngine!.GetProcessInfo() is null)
        {
            return false;
        }

        //	Create new Instance
        var pi = new ProcessInfo(m_reportEngine!.GetProcessInfo()!.GetTitle(),
            m_reportEngine!.GetProcessInfo()!.GetAD_Process_ID(),
            m_reportEngine!.GetProcessInfo()!.GetTable_ID(),
            m_reportEngine!.GetProcessInfo()!.GetRecord_ID());
        //	Launch dialog — Java: ProcessModalDialog para = new ProcessModalDialog(Env.getFrame((Container)this), m_WindowNo, pi);
        //	if (para.isValidDialog()) { para.validate(); para.pack(); AEnv.showCenterWindow(Env.getWindow(m_WindowNo), para);
        //	if (para.isOK()) { ProcessCtl worker = new ProcessCtl(null, m_WindowNo, pi, true, null); worker.run(); … } }
        var para = new ProcessModalDialog(FindForm(), m_WindowNo, pi);
        if (para.IsValidDialog())
        {
            AEnv.ShowCenterWindow(FindForm(), para);
            if (para.IsOK())
            {
                //	Execute (Java runs the worker synchronously).
                var worker = new ProcessCtl(null, m_WindowNo, pi, true, null);
                worker.Run();
                //
                var re = ReportEngine.Get(Env.GetCtx(), pi);
                if (re is null)
                {
                    return false;
                }

                //
                m_reportEngine!.SetQuery(re.GetQuery());
                ReloadView(false);
                //
                return true;
            }
        }

        //	Default
        return false;

    }
    /// <summary>
    /// Calls the print-format customization window (Java <c>cmd_customize</c>): window 240 filtered by the print format, with a
    /// listener that re-reads the format when it closes.
    /// </summary>
    private void CmdCustomize()
    {
        var win = new AWindow();
        _ = new AWindowListener(win, (window, args) => WindowStateChanged(window, args));	//	forwards Window Events
        const int AD_Window_ID = 240;	//	hardcoded
        var AD_PrintFormat_ID = m_reportEngine!.GetPrintFormat().GetID();
        var loadedOK = win.InitWindow(AD_Window_ID, MQuery.GetEqualQuery("AD_PrintFormat_ID", AD_PrintFormat_ID));
        if (loadedOK)
        {
            AEnv.AddToWindowManager(win);
            AEnv.ShowCenterScreen(win);
        }

        //	see windowStateChanged for applying change
    }   //	cmd_customize

    /// <summary>
    /// Window state listener of the customization window (Java <c>windowStateChanged(WindowEvent)</c>): when it closes, the
    /// print format is re-read and the viewer reloaded.
    /// </summary>
    /// <param name="window">the form that raised the event.</param>
    /// <param name="e">the close arguments.</param>
    public void WindowStateChanged(Form window, FormClosedEventArgs e)
    {
        //	Java: if (e.getID() == WindowEvent.WINDOW_CLOSED && m_reportEngine != null).
        //	The port's AWindowListener forwards only the close event of the form it was registered on, so the event test is
        //	the registration itself; the guard on the report engine is kept.
        _ = window;
        _ = e;
        if (m_reportEngine is null)
        {
            return;
        }

        //	The Customize Window was closed
        Cursor = Cursors.WaitCursor;
        Log.Info("Re-read PrintFormat");
        var AD_PrintFormat_ID = m_reportEngine!.GetPrintFormat().GetID();
        var language = m_reportEngine!.GetPrintFormat().GetLanguage();
        var pf = MPrintFormat.Get(Env.GetCtx(), AD_PrintFormat_ID, true);

        if (pf is null)		// print format deleted
        {
            Dispose();
        }
        else
        {
            pf.SetLanguage(language);		//	needs to be re-set - otherwise viewer will be blank
            pf.SetTranslationLanguage(language);
            m_reportEngine!.SetPrintFormat(pf);
            ReloadView(true);
            Revalidate();
            CmdDrill();	//	setCursor
        }
    }   //	windowStateChanged

    /// <summary>
    /// Sets the zoom level from the combo box (Java <c>cmd_zoom</c>).
    /// </summary>
    private void CmdZoom()
    {
        Cursor = Cursors.WaitCursor;
        m_viewPanel!.SetZoomLevel(comboZoom.SelectedIndex);
        Revalidate();
        CmdDrill();	//	setCursor
    }   //	cmd_zoom

    /// <summary>
    /// Shows the print-format translation dialog and copies the base element texts into the print format items (Java
    /// <c>cmd_translate</c>).
    /// </summary>
    private void CmdTranslate()
    {
        var list = new List<ValueNamePair>();
        var sql = "SELECT Name, AD_Language FROM AD_Language WHERE IsSystemLanguage='Y' ORDER BY 1";
        try
        {
            using var pstmt = DB.PrepareStatement(sql);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                list.Add(new ValueNamePair(GetString(rs, 1), GetString(rs, 0)));
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, sql, e);
        }

        if (list.Count == 0)
        {
            ADialog.Warn(m_WindowNo, this, "NoTranslation");
            return;
        }

        //	Dialog — Java: JOptionPane.showOptionDialog(this, message, title, OK_OPTION, QUESTION_MESSAGE, null,
        //	list.toArray(), null); see ShowOptionDialog.
        var title = Msg.GetMsg(Env.GetCtx(), "PrintFormatTrl", true);
        var message = Msg.GetMsg(Env.GetCtx(), "PrintFormatTrl", false);
        var choice = ShowOptionDialog(title, message, list);
        if (choice < 0)
        {
            return;
        }

        //
        var pp = list[choice];
        var AD_Language = pp.Value;
        var AD_PrintFormat_ID = m_reportEngine!.GetPrintFormat().GetID();
        Log.Config(AD_Language + " - AD_PrintFormat_ID=" + AD_PrintFormat_ID);
        var sb = new System.Text.StringBuilder();
        //	English
        if (Language.IsBaseLanguage(AD_Language))
        {
            _ = sb.Append("UPDATE AD_PrintFormatItem pfi "
                + "SET Name = (SELECT e.Name FROM AD_Element e, AD_Column c"
                + " WHERE e.AD_Element_ID=c.AD_Element_ID AND c.AD_Column_ID=pfi.AD_Column_ID),"
                + "PrintName = (SELECT e.PrintName FROM AD_Element e, AD_Column c"
                + " WHERE e.AD_Element_ID=c.AD_Element_ID AND c.AD_Column_ID=pfi.AD_Column_ID) "
                + "WHERE AD_PrintFormat_ID=").Append(AD_PrintFormat_ID).Append(
                    " AND EXISTS (SELECT * FROM AD_Element e, AD_Column c"
                + " WHERE e.AD_Element_ID=c.AD_Element_ID AND c.AD_Column_ID=pfi.AD_Column_ID)");
        }
        else
        {
            AD_Language = "'" + AD_Language + "'";
            _ = sb.Append("UPDATE AD_PrintFormatItem pfi "
                + "SET Name = (SELECT e.Name FROM AD_Element_Trl e, AD_Column c"
                + " WHERE e.AD_Language=").Append(AD_Language).Append(
                    " AND e.AD_Element_ID=c.AD_Element_ID AND c.AD_Column_ID=pfi.AD_Column_ID), "
                + "PrintName = (SELECT e.PrintName FROM AD_Element_Trl e, AD_Column c"
                + "	WHERE e.AD_Language=").Append(AD_Language).Append(
                    " AND e.AD_Element_ID=c.AD_Element_ID AND c.AD_Column_ID=pfi.AD_Column_ID) "
                + "WHERE AD_PrintFormat_ID=").Append(AD_PrintFormat_ID).Append(
                    " AND EXISTS (SELECT * FROM AD_Element_Trl e, AD_Column c"
                + " WHERE e.AD_Language=").Append(AD_Language).Append(
                    " AND e.AD_Element_ID=c.AD_Element_ID AND c.AD_Column_ID=pfi.AD_Column_ID)");
        }

        var count = DB.ExecuteUpdate(sb.ToString(), null, null);
        Log.Config("Count=" + count);
        //
        m_reportEngine!.SetPrintFormat(MPrintFormat.Get(Env.GetCtx(), AD_PrintFormat_ID, true)!);
        ReloadView(true);
        Revalidate();
    }   //	cmd_translate

    /// <summary>
    /// Loads a report definition (<c>arxml</c>) into the system (Java <c>cmd_LoadFormat</c>, BR [1019]).
    /// </summary>
    private void CmdLoadFormat()
    {
        var filter = new ExtensionFileFilter("arxml", "Adempiere Report Definition");
        using var chooser = new OpenFileDialog
        {
            Filter = filter.GetDescription() + "|*.arxml",
        };

        if (chooser.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        var reportFile = ExtensionFileFilter.GetFile(new FileInfo(chooser.FileName), filter);
        if (ImpExpUtil.ImportPrintFormat(reportFile))
        {
            ADialog.Info(m_WindowNo, this, "Report Definition Loaded");
            FillComboReport(m_reportEngine!.GetPrintFormat().GetID());
        }
    }

    /// <summary>
    /// Test harness of the Java class (Java <c>main(String[])</c>): logs in with the test data, builds an invoice report and
    /// opens the viewer for it. The port keeps the method for fidelity; the WinForms entry point is <c>Adempiere.Main</c>.
    /// </summary>
    /// <param name="args">the command line arguments (unused).</param>
    public static void MainTest(string[] args)
    {
        _ = args;
        _ = Login.InitTest(true);

        var q = new MQuery("C_Invoice");
        q.AddRestriction("C_Invoice_ID", MQuery.EQUAL, 103);

        //	102 = Invoice - 100 = Order
        var i = new PrintInfo("test", X_C_Invoice.Table_ID, 102, 0);
        var f = MPrintFormat.Get(Env.GetCtx(), 102, false);
        if (f is null)
        {
            Log.Severe("No PrintFormat 102");
            return;
        }

        var re = new ReportEngine(Env.GetCtx(), f, q, i);

        //	MPrintFormat f = new MPrintFormat(Env.getCtx(), 101);
        //	ReportEngine re = new ReportEngine(f, null);

        _ = new Viewer(null, re);
    }   //	main

    /*************************************************************************/

    /// <summary>
    /// Loads the report layout into the view panel: the substitute for the ported <c>ReportEngine.setLayoutView</c> plus
    /// <c>showView</c> (both documented gaps of that class). Java <c>showView</c> loads the layout only when the view is not
    /// loaded yet; the port keeps that condition.
    /// </summary>
    private void ShowView()
    {
        if (m_viewPanel is null || m_viewPanel!.IsLoaded())
        {
            return;
        }

        m_viewPanel!.LoadView(m_reportEngine!.GetLayout());
    }

    /// <summary>
    /// Rebuilds the view after the print format or the query changed: the substitute for the layout re-creation of the ported
    /// <c>ReportEngine.setPrintFormat</c>/<c>setQuery</c> plus <c>layoutView.reloadVew()</c> (documented gaps there).
    /// </summary>
    /// <param name="regenerateData">whether the print data must be regenerated first (Java's <c>setPrintFormat</c> regenerates
    /// it when a layout exists; Java's <c>setQuery</c> always regenerates it, so callers of the latter pass
    /// <see langword="false"/>).</param>
    /// <remarks>The ported <c>ReportEngine.setPrintFormat</c> only assigns the format and the ported <c>setQuery</c> does not
    /// re-configure an existing layout, so a fresh <see cref="Compiere.Print.Layout.LayoutEngine"/> is built from the ported
    /// public members — the constructor the ported <see cref="ReportEngine"/> itself uses.</remarks>
    private void ReloadView(bool regenerateData)
    {
        var reportEngine = m_reportEngine;
        var viewPanel = m_viewPanel;
        if (reportEngine is null || viewPanel is null)
        {
            return;
        }

        try
        {
            if (regenerateData)
            {
                reportEngine.SetQuery(reportEngine.GetQuery());
            }

            var printData = reportEngine.GetPrintData();
            if (printData is not null)
            {
                var layout = new Compiere.Print.Layout.LayoutEngine(reportEngine.GetPrintFormat(), printData,
                    reportEngine.GetQuery(), reportEngine.GetPrintInfo(), null);
                viewPanel.LoadView(layout);
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "reloadVew", e);
        }

        viewPanel.ReloadVew();
    }

    /// <summary>
    /// Creates the XLS file of the report (the substitute for the ported <c>ReportEngine.createXLS</c>, a documented gap):
    /// Java's one-liner is <c>new ExportFormatXLS(m_ctx, this).exportToFile(outFile)</c>.
    /// </summary>
    /// <param name="outFile">the output file.</param>
    private void CreateXLS(FileInfo outFile)
        => _ = new ExportFormatXLS(Ctx, m_reportEngine!).ExportToFile(outFile);

    /// <summary>
    /// Creates the HTML file of the report (the substitute for the ported <c>ReportEngine.createHTML</c>, a documented gap):
    /// Java's one-liner is <c>new ExportFormatHTML(m_ctx, this).createHTML(outFile, onlyTable)</c>.
    /// </summary>
    /// <param name="outFile">the output file.</param>
    /// <param name="onlyTable">whether only the table is written.</param>
    private void CreateHTML(FileInfo outFile, bool onlyTable)
        => _ = new ExportFormatHTML(Ctx, m_reportEngine!).CreateHTML(outFile, onlyTable);

    /// <summary>
    /// Opens the window of a query — a behaviour-verbatim copy of the unported <c>AEnv.zoom(MQuery)</c> (see the class
    /// remarks), built on the ported <see cref="DB"/>/<see cref="AWindow"/> members.
    /// </summary>
    /// <param name="query">the query.</param>
    private static void Zoom(MQuery? query)
    {
        if (query is null)
        {
            return;
        }

        var tableName = query.GetTableName();
        if (string.IsNullOrEmpty(tableName))
        {
            return;
        }

        var AD_Window_ID = 0;
        var PO_Window_ID = 0;
        //	Java: SELECT AD_Window_ID, PO_Window_ID FROM AD_Table WHERE TableName=?
        try
        {
            AD_Window_ID = DB.GetSQLValue(null, "SELECT AD_Window_ID FROM AD_Table WHERE TableName=?", tableName);
            PO_Window_ID = DB.GetSQLValue(null, "SELECT PO_Window_ID FROM AD_Table WHERE TableName=?", tableName);
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "zoom", e);
        }

        //  Nothing to Zoom to
        if (AD_Window_ID == 0)
        {
            return;
        }

        //	PO Zoom ?
        var isSOTrx = true;
        if (PO_Window_ID != 0)
        {
            //	Java: isSOTrx = DB.isSOTrx(TableName, query.getWhereClause(false)) — DB.isSOTrx is not ported; the flag is
            //	read from the table itself, which is what the Java method does.
            try
            {
                var value = DB.GetSQLValueStringEx(null,
                    "SELECT IsSOTrx FROM " + tableName + " WHERE " + query.GetWhereClause(false));
                isSOTrx = value is null || value == "Y";
            }
            catch (Exception e)
            {
                Log.Log(LogLevel.Severe, "zoom - isSOTrx", e);
            }

            if (!isSOTrx)
            {
                AD_Window_ID = PO_Window_ID;
            }
        }

        Log.Config(query + " (IsSOTrx=" + isSOTrx + ")");
        var frame = new AWindow();
        if (!frame.InitWindow(AD_Window_ID, query))
        {
            return;
        }

        AEnv.AddToWindowManager(frame);
        if (Ini.IsPropertyBool(Ini.P_OPEN_WINDOW_MAXIMIZED))
        {
            AEnv.ShowMaximized(frame);
        }
        else
        {
            AEnv.ShowCenterScreen(frame);
        }
    }   //	zoom

    /// <summary>
    /// Shows a modal option dialog (the substitute for <c>JOptionPane.showOptionDialog</c>): a small
    /// <see cref="CDialog"/> with the message and a list of the options, answering the selected index.
    /// </summary>
    /// <param name="title">the dialog title.</param>
    /// <param name="message">the message.</param>
    /// <param name="options">the options.</param>
    /// <returns>the selected index, or -1 when the dialog was closed without a choice (Java's <c>CLOSED_OPTION</c>).</returns>
    private int ShowOptionDialog(string title, string message, IReadOnlyList<ValueNamePair> options)
    {
        using var dialog = new CDialog(this, title, true)
        {
            ClientSize = new Size(420, 260),
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            ShowInTaskbar = false,
        };
        var listBox = new ListBox { Dock = DockStyle.Fill };
        foreach (var option in options)
        {
            _ = listBox.Items.Add(option.ToString());
        }

        if (listBox.Items.Count > 0)
        {
            listBox.SelectedIndex = 0;
        }

        var label = new CLabel(message) { Dock = DockStyle.Top, Height = 40 };
        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 32,
            FlowDirection = FlowDirection.RightToLeft,
        };
        var okButton = new CButton("OK") { DialogResult = DialogResult.OK };
        var cancelButton = new CButton(Msg.GetMsg(Env.GetCtx(), "Cancel")) { DialogResult = DialogResult.Cancel };
        buttons.Controls.Add(okButton);
        buttons.Controls.Add(cancelButton);
        dialog.AcceptButton = okButton;
        dialog.CancelButton = cancelButton;
        dialog.Controls.Add(listBox);
        dialog.Controls.Add(label);
        dialog.Controls.Add(buttons);
        //	WinForms docks in reverse add order: the fill child is added first (label above, buttons below).
        return dialog.ShowDialog(this) == DialogResult.OK ? listBox.SelectedIndex : -1;
    }

    /// <summary>
    /// Change handler of the report combo box (Java's <c>addActionListener(this)</c> on <c>comboReport</c>).
    /// </summary>
    /// <param name="sender">the combo box.</param>
    /// <param name="e">the event.</param>
    private void ComboReportChanged(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        ActionPerformed(string.Empty, comboReport);
    }

    /// <summary>
    /// Change handler of the report-view combo box (Java's <c>addActionListener(this)</c> on <c>comboReportView</c>).
    /// </summary>
    /// <param name="sender">the combo box.</param>
    /// <param name="e">the event.</param>
    private void ComboReportViewChanged(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        ActionPerformed(string.Empty, comboReportView);
    }

    /// <summary>
    /// Change handler of the drill combo box (Java's <c>addActionListener(this)</c> on <c>comboDrill</c>).
    /// </summary>
    /// <param name="sender">the combo box.</param>
    /// <param name="e">the event.</param>
    private void ComboDrillChanged(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        ActionPerformed(string.Empty, comboDrill);
    }

    /// <summary>
    /// Shows an error with an additional detail (substitute for the unported four-argument <c>ADialog.error</c>, see the class
    /// remarks).
    /// </summary>
    /// <param name="windowNo">the window number.</param>
    /// <param name="parent">the owner control, or <see langword="null"/>.</param>
    /// <param name="adMessage">the message or <c>@AD_Message@</c> token.</param>
    /// <param name="detail">the additional message, or <see langword="null"/>.</param>
    private static void Error(int windowNo, Control? parent, string adMessage, string? detail)
    {
        var text = Msg.GetMsg(Env.GetCtx(), adMessage);
        if (!string.IsNullOrEmpty(detail))
        {
            text += Environment.NewLine + detail;
        }

        ADialog.Error(windowNo, parent, text);
    }

    /// <summary>
    /// Reads a nullable string column (Java <c>ResultSet.getString</c>).
    /// </summary>
    /// <param name="reader">the reader.</param>
    /// <param name="index">the zero-based column index.</param>
    /// <returns>the value, or <see langword="null"/>.</returns>
    private static string? GetString(System.Data.Common.DbDataReader reader, int index)
        => reader.IsDBNull(index) ? null : Convert.ToString(reader.GetValue(index), CultureInfo.InvariantCulture);

    /// <summary>
    /// Reads an integer column (Java <c>ResultSet.getInt</c>).
    /// </summary>
    /// <param name="reader">the reader.</param>
    /// <param name="index">the zero-based column index.</param>
    /// <returns>the value, or 0 when NULL.</returns>
    private static int GetInt(System.Data.Common.DbDataReader reader, int index)
        => reader.IsDBNull(index) ? 0 : Convert.ToInt32(reader.GetValue(index), CultureInfo.InvariantCulture);
}   //	Viewer
