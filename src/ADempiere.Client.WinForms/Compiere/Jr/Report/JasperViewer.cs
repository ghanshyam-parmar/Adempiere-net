using System.Data.Common;
using Compiere.Db.Core;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Jr.Report;

/// <summary>
/// JasperReports viewer frame: a frame that hosts the <see cref="JasperReportViewer"/> and closes on Escape.
/// Port of <c>org.compiere.jr.report.JasperViewer</c>.
/// </summary>
/// <remarks>
/// <para><b>Absent library â€” JasperReports (documented gap, not a faked report engine).</b> The Java class extends
/// <c>javax.swing.JFrame</c>, takes a <c>net.sf.jasperreports.engine.JasperPrint</c> in its constructor and hands it to
/// <c>JRViewer</c> (through <see cref="JasperReportViewer"/>). No Jasper engine, <c>JasperPrint</c> type or <c>JRException</c>
/// exists in this port, so:</para>
/// <list type="bullet">
/// <item>the print handle keeps Java's untyped position as <see cref="object"/>? (the same substitution the port uses for
/// absent library types, see <see cref="JRViewerProvider"/>);</item>
/// <item>the frame itself is fully ported (title, window-closing handler, Escape handler, layout, size 750x550, centring,
/// the two static <c>viewReport</c> entry points and the <c>pnlMain</c> host panel) because none of it needs the engine;</item>
/// <item><b>NOT reproduced</b>: the rendering surface (the Java <c>JRViewer</c> superclass of
/// <see cref="JasperReportViewer"/>: page painting, page navigation, zoom, print) and everything in
/// <c>main(String[])</c> / <c>getConnection(...)</c> that needed the Jasper compiler/filler and JDBC. See the member
/// remarks below for the exact list.</item>
/// </list>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JFrame</c> â†’ <see cref="Form"/>: Java extends <c>JFrame</c> directly (not <c>CFrame</c>), so the port extends
/// <see cref="Form"/> and repeats the frame set-up this class performs.</item>
/// <item><c>BorderLayout</c> â†’ <see cref="DockStyle"/>: the single <c>pnlMain</c> child is docked
/// <see cref="DockStyle.Fill"/> (<c>BorderLayout.CENTER</c>).</item>
/// <item><c>addWindowListener(WindowAdapter.windowClosing)</c> â†’ <see cref="Form.FormClosing"/>; <c>exitForm</c> keeps
/// Java's <c>setVisible(false); dispose();</c>.</item>
/// <item><c>addKeyListener(KeyAdapter)</c> with <c>VK_ESCAPE</c> â†’ <see cref="Control.KeyDown"/> +
/// <see cref="Keys.Escape"/> (the form's <see cref="Form.KeyPreview"/> is enabled so the frame-level listener Java installs is
/// reproduced).</item>
/// <item><c>pack()</c> has no WinForms counterpart; Java immediately overrides the packed size with <c>setSize(750, 550)</c>,
/// which is what the port sets, so the visible result is identical.</item>
/// <item><c>Toolkit.getDefaultToolkit().getScreenSize()</c> + <c>setLocation(...)</c> â†’ the primary screen
/// <see cref="Screen.Bounds"/> with <see cref="FormStartPosition.Manual"/>, keeping Java's centring formula.</item>
/// <item><c>javax.swing.JPanel</c> â†’ the ported <see cref="CPanel"/>.</item>
/// </list>
/// </remarks>
public class JasperViewer : Form
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 1192807883081180999L;

    /// <summary>The frame title (Java <c>m_title</c>).</summary>
    private readonly string? m_title;

    /// <summary>The host panel (Java <c>pnlMain</c>).</summary>
    private readonly CPanel pnlMain = new();

    /// <summary>Guards the close path so the dispose requested by <see cref="ExitForm"/> runs once.</summary>
    private bool m_exiting;

    /// <summary>
    /// Creates the viewer frame for a report (Java <c>JasperViewer(JasperPrint, String)</c>, protected so that the
    /// package's <see cref="SwingJRViewerProvider"/> can call it â€” Java's package access).
    /// </summary>
    /// <param name="jasperPrint">the opaque JasperReports print handle (Java <c>JasperPrint</c>).</param>
    /// <param name="frameTitle">the title shown in the frame.</param>
    /// <remarks>The Java constructor declares <c>throws JRException</c> (from <see cref="JasperReportViewer"/>); C# has no
    /// checked exceptions, so the clause has no counterpart.</remarks>
    protected internal JasperViewer(object? jasperPrint, string? frameTitle)
    {
        m_title = frameTitle;
        Icon = Compiere.Apps.EnvImages.WindowIcon();	//	the application logo.ico, like every other window
        InitComponents();
        var viewer = new JasperReportViewer(this, jasperPrint);
        pnlMain.Controls.Add(viewer);
        viewer.Dock = DockStyle.Fill;
    }

    /// <summary>
    /// Initialises the form (Java <c>initComponents</c>): title, window-closing and Escape handlers, layout, size and
    /// position.
    /// </summary>
    private void InitComponents()
    {
        Text = m_title ?? string.Empty;

        //	Java: addWindowListener(new WindowAdapter() { windowClosing -> exitForm(); }) â€” closing a WinForms form hides and
        //	disposes it, which is exactly Java's exitForm effect, so the default close path is the substitution.

        //	Java: addKeyListener(new KeyAdapter() { keyPressed -> VK_ESCAPE == keyCode -> exitForm(); }).
        KeyPreview = true;
        KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Escape)
            {
                ExitForm();
            }
        };

        //	Java: pnlMain.setLayout(new BorderLayout()); getContentPane().add(pnlMain, BorderLayout.CENTER).
        pnlMain.Dock = DockStyle.Fill;
        Controls.Add(pnlMain);

        //	Java: pack(); â€” no WinForms counterpart; the size below is what Java applies right after packing.
        //	Java: java.awt.Dimension screenSize = Toolkit.getDefaultToolkit().getScreenSize();
        //	      setSize(new Dimension(750, 550));
        //	      setLocation((screenSize.width - 750) / 2, (screenSize.height - 550) / 2);
        Size = new Size(750, 550);
        var screenSize = Screen.PrimaryScreen?.Bounds.Size ?? new Size(750, 550);
        StartPosition = FormStartPosition.Manual;
        Location = new Point((screenSize.Width - 750) / 2, (screenSize.Height - 550) / 2);
    }   //	initComponents

    /// <summary>
    /// Closes the viewer (Java <c>exitForm</c>): hides the frame and closes it (WinForms disposes a closed form, which is
    /// Java's <c>dispose()</c>).
    /// </summary>
    private void ExitForm()
    {
        if (m_exiting)
        {
            return;
        }

        m_exiting = true;
        Visible = false;
        Close();
    }   //	exitForm

    /// <summary>
    /// Shows a JasperReports print in a new viewer frame titled <c>"JasperReport"</c> (Java
    /// <c>viewReport(JasperPrint)</c>).
    /// </summary>
    /// <param name="jasperPrint">the opaque JasperReports print handle.</param>
    public static void ViewReport(object? jasperPrint)
    {
        var jasperViewer = new JasperViewer(jasperPrint, "JasperReport");
        jasperViewer.Visible = true;
    }

    /// <summary>
    /// Shows a JasperReports print in a new viewer frame (Java <c>viewReport(JasperPrint, String)</c>).
    /// </summary>
    /// <param name="jasperPrint">the opaque JasperReports print handle.</param>
    /// <param name="frameTitle">the frame title.</param>
    public static void ViewReport(object? jasperPrint, string? frameTitle)
    {
        var jasperViewer = new JasperViewer(jasperPrint, frameTitle);
        jasperViewer.Visible = true;
    }

    /// <summary>
    /// Java's <c>main</c> compiled <c>args[0]</c> with <c>JasperCompileManager</c>, filled it with
    /// <c>JasperFillManager</c> over a JDBC connection and showed the result. None of those classes exists in this port, so
    /// the method keeps Java's position, reports the gap precisely and returns without producing a report.
    /// </summary>
    /// <param name="args">the command line arguments (unused).</param>
    /// <remarks><b>NOT reproduced</b>: report compilation (<c>JasperCompileManager.compileReport</c>), report filling
    /// (<c>JasperFillManager.fillReport</c> with an empty <c>HashMap</c>), and the viewer launch. No report engine is
    /// emulated.</remarks>
    public static void MainTest(string[] args)
    {
        _ = args;
        var message = "org.compiere.jr.report.JasperViewer.main: JasperReports (JasperCompileManager/"
                      + "JasperFillManager/JasperPrint) is not part of this port; no report can be compiled or filled.";
        CLogger.GetCLogger(typeof(JasperViewer)).Warning(message);
        Console.Error.WriteLine(message);
    }

    /// <summary>
    /// Java's test helper that registered the JDBC driver selected by the <see cref="CConnection"/> and opened a connection to
    /// <c>args[1]</c> as <c>args[2]</c>/<c>args[3]</c>.
    /// </summary>
    /// <param name="args">the command line arguments (Java used <c>args[1]</c> url, <c>args[2]</c> user, <c>args[3]</c>
    /// password).</param>
    /// <returns>the configured ADempiere connection, or <see langword="null"/> (see the remarks).</returns>
    /// <remarks><b>Documented gap</b>: <c>DriverManager.registerDriver</c> + Oracle/PostgreSQL JDBC drivers are a Java/JDBC
    /// mechanism; ADO.NET resolves its provider from the connection string, so there is no registration step. The raw JDBC
    /// URL cannot be turned into an ADO.NET connection without the provider factory either, so the method returns the
    /// connection of the configured <see cref="DB"/> layer and the three URL/user/password arguments are unused.</remarks>
    public static DbConnection? GetConnection(string[] args)
    {
        _ = args;
        var compiereConnection = CConnection.Get();
        _ = compiereConnection.IsOracle();
        _ = compiereConnection.IsPostgreSQL();
        return GetConfiguredConnection();
    }

    /// <summary>
    /// Java's no-argument test helper that hard-coded an Oracle JDBC URL/user/password. The hard-coded values are a Java test
    /// leftover with no counterpart; the method returns the configured ADempiere connection instead (see
    /// <see cref="GetConnection(string[])"/>).
    /// </summary>
    /// <returns>the configured ADempiere connection, or <see langword="null"/>.</returns>
    public static DbConnection? GetConnection() => GetConfiguredConnection();

    /// <summary>
    /// Opens the connection of the configured <see cref="DB"/> layer (the port's substitute for
    /// <c>DriverManager.getConnection</c>, see the remarks).
    /// </summary>
    /// <returns>the connection, or <see langword="null"/> when the database layer is not configured.</returns>
    private static DbConnection? GetConfiguredConnection()
    {
        try
        {
            //	Java: DriverManager.getConnection(url, user, password).
            return DB.GetConnectionRW().Connection;
        }
        catch (Exception e)
        {
            //	Java: e.printStackTrace(); return null;
            Console.Error.WriteLine(e);
            return null;
        }
    }
}