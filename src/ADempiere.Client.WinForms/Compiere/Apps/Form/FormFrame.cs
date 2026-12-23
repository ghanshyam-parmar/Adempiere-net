using System.Text;
using Compiere.Model.Core;
using Compiere.Process;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps.Forms;

/// <summary>
/// Generic form host: creates the window (frame or modal dialog), installs the standard menu bar and the busy overlay, and
/// loads the form panel declared by <c>AD_Form</c>. Port of <c>org.compiere.apps.form.FormFrame</c>.
/// </summary>
/// <remarks>
/// <para>Java is not a Swing component itself: it owns a <c>Container</c> (<c>CFrame</c> for window number 0, otherwise a
/// modal <c>CDialog</c>), forwards the menu and window calls to it and drives the <see cref="FormPanel"/> contract. The port
/// keeps that shape; the main content is a <see cref="Form"/> because both <see cref="CFrame"/> and <see cref="CDialog"/>
/// are WinForms forms.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>Env.getWindow(int)</c> (the Swing window registered for a window number) â†’ <see cref="FindWindow"/>, which scans
/// <see cref="Application.OpenForms"/> for the form whose <see cref="Env.GetWindowNo"/> matches; WinForms keeps no reverse
/// window-number registry. When nothing matches, the main frame (<see cref="AEnv.GetAMenu"/>) is used as owner, which is what
/// Java's <c>Env.getWindow(0)</c> returned for the frame case.</item>
/// <item><c>setGlassPane(m_glassPane)</c> â†’ the pane is added to the main content's control tree as a fill-docked overlay
/// and brought to the front, because WinForms has no root pane (see <see cref="AGlassPane"/>). Java only installed it on the
/// frame path; the port installs it on both paths so <see cref="SetBusy"/> also dims a form opened as dialog.</item>
/// <item><c>JMenuBar</c>/<c>JMenu</c> â†’ <see cref="MenuStrip"/>/<see cref="CMenuItem"/> through
/// <see cref="AEnv.GetMenu"/> and <see cref="AEnv.AddMenuItem"/>; <c>JMenu.addSeparator()</c> â†’
/// <see cref="ToolStripSeparator"/>. <c>KeyStroke</c> accelerators become <see cref="Keys"/> combinations.</item>
/// <item><c>MRole.isAllow_Info_*</c>/<c>MRole.isShowAcct</c> â†’ <see cref="AEnv.CanAccessInfo"/> and the ported
/// <see cref="MRole.IsShowAcct"/> flag, exactly as the ported <see cref="AEnv.ActionPerformed"/> already does; the
/// <c>isAllow_Info_*</c> helper methods are not part of the ported <see cref="MRole"/>.</item>
/// <item><c>WindowMenu(aMenu.getWindowManager(), null)</c> → the ported <see cref="WindowMenu"/> over
/// <see cref="AEnv.GetWindowManager"/> (the port's counterpart of the main frame's manager, see the <see cref="AEnv"/>
/// remarks) with a <see langword="null"/> frame, exactly as Java passes it; the menu builds its entries when it is opened, so
/// <see cref="CreateMenu"/> only adds it to the bar.</item>
/// <item><c>Help(Env.getFrame(m_MainContent), getTitle(), html).setVisible(true)</c> → the ported <see cref="Help"/> with the
/// same owner (through the ported <see cref="AEnv.GetFrame"/>), title and HTML, shown with <see cref="Control.Visible"/>;
/// ported <see cref="Env"/>: Java's helper walked the <c>JFrame</c> ancestors — the hosting <see cref="CFrame"/> for a
/// frame-hosted form, and nothing for the dialog-hosted one (a <see cref="CDialog"/> is not a <c>JFrame</c>) — so the port
/// passes <c>m_MainContent as CFrame</c>.</item>
/// <item><c>Class.forName(className).newInstance()</c> â†’ <see cref="CreateFormPanel"/>: the Java package prefix is mapped to
/// the port's namespace (<c>org.compiere.apps.form.</c> â†’ <c>Compiere.Apps.Forms.</c>), with a by-simple-name fallback for
/// custom form classes, whose Java names do not follow the port's namespace layout.</item>
/// <item><c>dispose()</c> and the <c>Trace.isCalledFrom("JFrame")</c> recursion test â†’ <see cref="Dispose"/> with the
/// <see cref="m_userClosing"/> flag set by the form's <see cref="Form.FormClosing"/> event; the cleanup runs once, from
/// either the user close or the programmatic dispose.</item>
/// <item><c>Window.setPreferredSize</c>/<c>pack()</c> â†’ <see cref="SetPreferredSize"/> stores the size and
/// <see cref="Pack"/> applies it as the window's client size, because a WinForms form has no preferred-size property.</item>
/// <item><c>Thread</c> subclass in <c>startBatch</c> â†’ <see cref="StartBatch"/> with a <see cref="Thread"/> running the
/// busy-wrapped delegate.</item>
/// </list>
/// <para>The class has no constant and no nested type in Java. The public <c>m_maximize</c> field is kept as the
/// <see cref="Maximize"/> property.</para>
/// </remarks>
public class FormFrame
{
    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(FormFrame));

    /// <summary>Process info passed by the caller (Java <c>m_pi</c>).</summary>
    private ProcessInfo? m_pi;

    /// <summary>Window number (Java <c>m_WindowNo</c>).</summary>
    private int m_WindowNo;

    /// <summary>The busy overlay (Java <c>m_glassPane</c>).</summary>
    private readonly AGlassPane m_glassPane = new();

    /// <summary>Form description from <c>AD_Form</c> (Java <c>m_Description</c>).</summary>
    private string? m_Description;

    /// <summary>Form help from <c>AD_Form</c> (Java <c>m_Help</c>).</summary>
    private string? m_Help;

    /// <summary>The menu bar (Java <c>menuBar</c>).</summary>
    private readonly MenuStrip m_menuBar = new();

    /// <summary>The displayed form panel (Java <c>m_panel</c>).</summary>
    private FormPanel? m_panel;

    /// <summary>The form id being shown (Java <c>p_AD_Form_ID</c>).</summary>
    private int p_AD_Form_ID;

    /// <summary>The window or dialog hosting the form (Java <c>m_MainContent</c>).</summary>
    private Form? m_MainContent;

    /// <summary>The preferred size a caller set, applied by <see cref="Pack"/> (Java <c>Window.setPreferredSize</c>).</summary>
    private Size? m_preferredSize;

    /// <summary>Whether the user closed the window (substitute for Java's <c>Trace.isCalledFrom("JFrame")</c> test).</summary>
    private bool m_userClosing;

    /// <summary>Guards the cleanup against being run twice.</summary>
    private bool m_disposed;

    /// <summary>
    /// Creates the form window for a parent window number (Java <c>FormFrame(int)</c>): window number 0 creates a
    /// top-level <see cref="CFrame"/>, any other parent creates a modal <see cref="CDialog"/> and shares the parent's window
    /// number.
    /// </summary>
    /// <param name="p_ParentWindowNo">the parent window number; 0 for an independent form window.</param>
    public FormFrame(int p_ParentWindowNo)
    {
        var owner = FindWindow(p_ParentWindowNo);
        if (p_ParentWindowNo == 0)
        {
            var frame = new CFrame();
            m_MainContent = frame;
            m_WindowNo = Env.CreateWindowNo(m_MainContent);
        }
        else
        {
            //	Java sets the modality type to DOCUMENT_MODAL, which CDialog(owner, true) already provides.
            var dialog = new CDialog(owner, true);
            m_MainContent = dialog;
            m_WindowNo = p_ParentWindowNo;
        }

        //	Java: setGlassPane(m_glassPane) â€” the port adds the overlay to the content (see the type remarks).
        InstallGlassPane();

        try
        {
            JbInit();
            CreateMenu();
        }
        catch (Exception e)
        {
            log.Severe("FormFrame: " + e);
        }
    }

    /// <summary>
    /// Creates a form frame around an existing window (Java <c>FormFrame(CFrame)</c>).
    /// </summary>
    /// <param name="frame">the window hosting the form.</param>
    public FormFrame(CFrame frame)
    {
        m_MainContent = frame;
        p_AD_Form_ID = frame.GetAD_Form_ID();
    }

    /// <summary>
    /// Whether the window should be maximized when it opens (Java public field <c>m_maximize</c>).
    /// </summary>
    public bool Maximize { get; set; }

    /// <summary>
    /// Static initialisation (Java <c>jbInit</c>): window icon, dispose-on-close and the menu bar.
    /// </summary>
    private void JbInit()
    {
        if (m_MainContent is null)
        {
            return;
        }

        //	Java: setIconImage(Adempiere.getImage16()).
        var imageBytes = global::Compiere.Adempiere.GetImage16();
        if (imageBytes is not null)
        {
            using var stream = new MemoryStream(imageBytes);
            using var image = Image.FromStream(stream);
            m_MainContent.Icon = Icon.FromHandle(((Bitmap)image).GetHicon());
        }

        //	Java: setDefaultCloseOperation(DISPOSE_ON_CLOSE) â€” WinForms disposes a form when it is closed.
        //	Java: setJMenuBar(menuBar).
        SetJMenuBar(m_menuBar);

        //	Java installed a WindowAdapter whose windowOpened callback maximized the frame.
        m_MainContent.Shown += (_, _) => FormWindowOpened();
        m_MainContent.FormClosing += (_, _) => m_userClosing = true;
        m_MainContent.FormClosed += (_, _) => Cleanup();
    }

    /// <summary>
    /// Installs the busy overlay on the main content (substitute for <c>rootPane.setGlassPane</c>).
    /// </summary>
    private void InstallGlassPane()
    {
        if (m_MainContent is null)
        {
            return;
        }

        m_glassPane.Dock = DockStyle.Fill;
        m_MainContent.Controls.Add(m_glassPane);
        m_glassPane.BringToFront();
    }

    /// <summary>
    /// Creates the standard form menu bar (Java <c>createMenu</c>).
    /// </summary>
    private void CreateMenu()
    {
        //	File
        var mFile = AEnv.GetMenu("File");
        m_menuBar.Items.Add(mFile);
        AEnv.AddMenuItem("PrintScreen", null, Keys.PrintScreen, mFile, ActionPerformed);
        AEnv.AddMenuItem("ScreenShot", null, Keys.Shift | Keys.PrintScreen, mFile, ActionPerformed);
        AEnv.AddMenuItem("Report", null, Keys.Alt | Keys.P, mFile, ActionPerformed);
        mFile.DropDownItems.Add(new ToolStripSeparator());
        AEnv.AddMenuItem("End", null, Keys.Alt | Keys.X, mFile, ActionPerformed);
        AEnv.AddMenuItem("Exit", null, Keys.Shift | Keys.Alt | Keys.X, mFile, ActionPerformed);

        //	View
        var mView = AEnv.GetMenu("View");
        m_menuBar.Items.Add(mView);
        var role = MRole.GetDefault();
        if (AEnv.CanAccessInfo("PRODUCT"))
        {
            AEnv.AddMenuItem("InfoProduct", null, Keys.Alt | Keys.I, mView, ActionPerformed);
        }

        if (AEnv.CanAccessInfo("BPARTNER"))
        {
            AEnv.AddMenuItem("InfoBPartner", null, Keys.Alt | Keys.Control | Keys.I, mView, ActionPerformed);
        }

        if (role.IsShowAcct == "Y" && AEnv.CanAccessInfo("ACCOUNT"))
        {
            AEnv.AddMenuItem("InfoAccount", null, Keys.Alt | Keys.Control | Keys.I, mView, ActionPerformed);
        }

        if (AEnv.CanAccessInfo("SCHEDULE"))
        {
            AEnv.AddMenuItem("InfoSchedule", null, null, mView, ActionPerformed);
        }

        mView.DropDownItems.Add(new ToolStripSeparator());
        if (AEnv.CanAccessInfo("ORDER"))
        {
            AEnv.AddMenuItem("InfoOrder", "Info", null, mView, ActionPerformed);
        }

        if (AEnv.CanAccessInfo("INVOICE"))
        {
            AEnv.AddMenuItem("InfoInvoice", "Info", null, mView, ActionPerformed);
        }

        if (AEnv.CanAccessInfo("INOUT"))
        {
            AEnv.AddMenuItem("InfoInOut", "Info", null, mView, ActionPerformed);
        }

        if (AEnv.CanAccessInfo("PAYMENT"))
        {
            AEnv.AddMenuItem("InfoPayment", "Info", null, mView, ActionPerformed);
        }

        if (AEnv.CanAccessInfo("CASHJOURNAL"))
        {
            AEnv.AddMenuItem("InfoCashLine", "Info", null, mView, ActionPerformed);
        }

        if (AEnv.CanAccessInfo("RESOURCE"))
        {
            AEnv.AddMenuItem("InfoAssignment", "Info", null, mView, ActionPerformed);
        }

        if (AEnv.CanAccessInfo("ASSET"))
        {
            AEnv.AddMenuItem("InfoAsset", "Info", null, mView, ActionPerformed);
        }

        //	Tools
        var mTools = AEnv.GetMenu("Tools");
        m_menuBar.Items.Add(mTools);
        AEnv.AddMenuItem("Calculator", null, null, mTools, ActionPerformed);
        AEnv.AddMenuItem("Calendar", null, null, mTools, ActionPerformed);
        AEnv.AddMenuItem("Editor", null, null, mTools, ActionPerformed);
        var user = MUser.Get(Env.GetCtx());
        if (user.IsAdministrator())
        {
            AEnv.AddMenuItem("Script", null, null, mTools, ActionPerformed);
        }

        if (role.IsShowPreference())
        {
            mTools.DropDownItems.Add(new ToolStripSeparator());
            AEnv.AddMenuItem("Preference", null, null, mTools, ActionPerformed);
        }

        //	Window â€” Java: AMenu aMenu = (AMenu)Env.getWindow(0); new WindowMenu(aMenu.getWindowManager(), null).
        var mWindow = new WindowMenu(AEnv.GetWindowManager(), null);
        m_menuBar.Items.Add(mWindow);

        //	Help
        var mHelp = AEnv.GetMenu("Help");
        m_menuBar.Items.Add(mHelp);
        AEnv.AddMenuItem("Help", "Help", Keys.F1, mHelp, ActionPerformed);
        AEnv.AddMenuItem("Online", null, null, mHelp, ActionPerformed);
        AEnv.AddMenuItem("EMailSupport", null, null, mHelp, ActionPerformed);
        AEnv.AddMenuItem("About", null, null, mHelp, ActionPerformed);
    }

    /// <summary>
    /// Disposes the form: the panel, the window context and the window (Java <c>dispose</c>).
    /// </summary>
    public void Dispose()
    {
        log.Config("");
        //	Java disposed the panel first when the window was closed by the user (Trace.isCalledFrom("JFrame")).
        if (m_userClosing && m_panel is not null)
        {
            m_panel.Dispose();
        }

        m_panel = null;
        Cleanup();
        if (m_MainContent is not null && !m_MainContent.IsDisposed)
        {
            m_MainContent.Dispose();
        }

        //	Release the HICON created for the window icon.
        var icon = m_MainContent?.Icon;
        m_MainContent = null;
        icon?.Dispose();
    }

    /// <summary>
    /// Clears the window context and the window number registration (the tail of Java <c>dispose</c>).
    /// </summary>
    private void Cleanup()
    {
        if (m_disposed)
        {
            return;
        }

        m_disposed = true;
        Env.ClearWinContext(Env.GetCtx(), m_WindowNo);
        Env.ClearWinContext(m_MainContent);
    }

    /// <summary>
    /// Opens the form declared by an <c>AD_Form</c> record (Java <c>openForm(int)</c>).
    /// </summary>
    /// <param name="AD_Form_ID">the form id.</param>
    /// <returns><see langword="true"/> when the form class could be loaded.</returns>
    public bool OpenForm(int AD_Form_ID)
    {
        var ctx = Env.GetCtx();
        string? name = null;
        string? className = null;
        var sql = "SELECT Name, Description, ClassName, Help FROM AD_Form WHERE AD_Form_ID=?";
        var trl = !Env.IsBaseLanguage(ctx, "AD_Form");
        if (trl)
        {
            sql = "SELECT t.Name, t.Description, f.ClassName, t.Help "
                + "FROM AD_Form f INNER JOIN AD_Form_Trl t"
                + " ON (f.AD_Form_ID=t.AD_Form_ID AND AD_Language=?)"
                + "WHERE f.AD_Form_ID=?";
        }

        try
        {
            using var pstmt = DB.PrepareStatement(sql,
                trl ? [Env.GetAD_Language(ctx), AD_Form_ID] : [AD_Form_ID], null);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                //	Java reads rs.getString(1..4) — JDBC columns are 1-based; JdbcRead takes the 0-based DbDataReader ordinal.
                //	Passing the Java numbers shifted all four values by one and made the last read address a fifth column, so the
                //	IndexOutOfRangeException was swallowed and OpenForm never got the ClassName.
                name = JdbcRead.GetString(rs, 0);
                m_Description = JdbcRead.GetString(rs, 1);
                className = JdbcRead.GetString(rs, 2);
                m_Help = JdbcRead.GetString(rs, 3);
            }
        }
        catch (Exception e)
        {
            log.Severe(sql + " - " + e);
        }

        if (className is null)
        {
            return false;
        }

        return OpenForm(AD_Form_ID, className, name);
    }

    /// <summary>
    /// Instantiates the form class and initialises the panel (Java <c>openForm(int, String, String)</c>).
    /// </summary>
    /// <param name="AD_Form_ID">the form id.</param>
    /// <param name="className">the Java class name from <c>AD_Form</c>.</param>
    /// <param name="name">the form title.</param>
    /// <returns><see langword="true"/> when the panel was created and initialised.</returns>
    protected bool OpenForm(int AD_Form_ID, string className, string? name)
    {
        log.Info("AD_Form_ID=" + AD_Form_ID + " - Class=" + className);
        var ctx = Env.GetCtx();
        Env.SetContext(ctx, m_WindowNo, "WindowName", name);
        SetTitle(Env.GetHeader(ctx, m_WindowNo));
        try
        {
            //	Java: (FormPanel)Class.forName(className).newInstance().
            m_panel = CreateFormPanel(className);
        }
        catch (Exception e)
        {
            log.Severe("Class=" + className + ", AD_Form_ID=" + AD_Form_ID + " - " + e);
            return false;
        }

        if (m_panel is null)
        {
            log.Severe("Class=" + className + ", AD_Form_ID=" + AD_Form_ID + " - not a FormPanel");
            return false;
        }

        m_panel.Init(m_WindowNo, this);
        p_AD_Form_ID = AD_Form_ID;
        return true;
    }

    /// <summary>
    /// Creates the form panel for a Java class name (substitute for <c>Class.forName(...).newInstance()</c>).
    /// </summary>
    /// <param name="className">the Java class name.</param>
    /// <returns>the panel, or <see langword="null"/> when no ported type matches.</returns>
    private static FormPanel? CreateFormPanel(string className)
    {
        var simpleName = className[(className.LastIndexOf('.') + 1)..];
        var assembly = typeof(FormFrame).Assembly;
        var candidates = new List<Type?>
        {
            global::Adempiere.Util.JavaClassNameMapper.Resolve(className),
            //	The port keeps the Java package layout under Compiere.*: org.compiere.apps.form -> Compiere.Apps.Forms.
            assembly.GetType("Compiere.Apps.Forms." + simpleName),
            assembly.GetType(className.Replace("org.compiere.apps.form", "Compiere.Apps.Forms", StringComparison.Ordinal)),
            assembly.GetType(className.Replace("org.adempiere.apps.form", "Compiere.Apps.Forms", StringComparison.Ordinal)),
        };
        foreach (var type in assembly.GetTypes())
        {
            if (type.Name == simpleName)
            {
                candidates.Add(type);
            }
        }

        foreach (var candidate in candidates)
        {
            if (candidate is not null && candidate is { IsAbstract: false }
                && typeof(FormPanel).IsAssignableFrom(candidate))
            {
                return (FormPanel?)Activator.CreateInstance(candidate);
            }
        }

        return null;
    }

    /// <summary>
    /// The form panel currently displayed (Java <c>getFormPanel</c>).
    /// </summary>
    /// <returns>the panel, or <see langword="null"/>.</returns>
    public FormPanel? GetFormPanel() => m_panel;

    /// <summary>
    /// Handles the menu actions of the frame (Java <c>actionPerformed</c>).
    /// </summary>
    /// <param name="actionCommand">the Java action command.</param>
    public void ActionPerformed(string actionCommand)
    {
        if (actionCommand == "End")
        {
            Dispose();
        }
        else if (actionCommand == "Help")
        {
            ActionHelp();
        }
        else if (!AEnv.ActionPerformed(actionCommand, m_WindowNo, m_MainContent))
        {
            log.Severe("Not handled=" + actionCommand);
        }
    }

    /// <summary>
    /// Shows the form's description and help text (Java <c>actionHelp</c>).
    /// </summary>
    private void ActionHelp()
    {
        var sb = new StringBuilder();
        if (!string.IsNullOrEmpty(m_Description))
        {
            sb.Append("<h2>").Append(m_Description).Append("</h2>");
        }

        if (!string.IsNullOrEmpty(m_Help))
        {
            sb.Append("<p>").Append(m_Help);
        }

        //	Java: new Help(Env.getFrame(m_MainContent), getTitle(), sb.toString()).setVisible(true) — see the type remarks.
        var help = new Help(AEnv.GetFrame(m_MainContent), GetTitle(), sb.ToString());
        help.Visible = true;
    }

    /// <summary>
    /// Sets the busy state of the window and its overlay (Java <c>setBusy</c>).
    /// </summary>
    /// <param name="busy">whether the window is busy.</param>
    public void SetBusy(bool busy)
    {
        if (busy == m_glassPane.Visible)
        {
            return;
        }

        log.Info("Busy=" + busy);
        if (m_MainContent is not null)
        {
            m_MainContent.Cursor = busy ? Cursors.WaitCursor : Cursors.Default;
        }

        m_glassPane.SetMessage(null);
        m_glassPane.Visible = busy;
        if (busy)
        {
            //	Java's glass pane was painted by the root pane; the overlay has to be on top of the content in WinForms.
            m_glassPane.BringToFront();
        }

        m_glassPane.Focus();
    }

    /// <summary>
    /// Sets the busy message (Java <c>setBusyMessage</c>).
    /// </summary>
    /// <param name="AD_Message">the message key.</param>
    public void SetBusyMessage(string AD_Message) => m_glassPane.SetMessage(AD_Message);

    /// <summary>
    /// Starts the busy counter (Java <c>setBusyTimer</c>).
    /// </summary>
    /// <param name="time">the expected time in seconds.</param>
    public void SetBusyTimer(int time) => m_glassPane.SetBusyTimer(time);

    /// <summary>
    /// Sets whether the window is maximized when it opens (Java <c>setMaximize</c>).
    /// </summary>
    /// <param name="max">whether to maximize.</param>
    public void SetMaximize(bool max) => Maximize = max;

    /// <summary>
    /// Maximizes the window when it is opened, if requested (Java <c>formWindowOpened</c>).
    /// </summary>
    private void FormWindowOpened()
    {
        if (Maximize && m_MainContent is CFrame frame)
        {
            frame.Visible = true;
            frame.WindowState = FormWindowState.Maximized;
        }
    }

    /// <summary>
    /// Sets the process info carried by the form (Java <c>setProcessInfo</c>).
    /// </summary>
    /// <param name="pi">the process info.</param>
    public void SetProcessInfo(ProcessInfo pi) => m_pi = pi;

    /// <summary>
    /// The process info carried by the form (Java <c>getProcessInfo</c>).
    /// </summary>
    /// <returns>the process info, or <see langword="null"/>.</returns>
    public ProcessInfo? GetProcessInfo() => m_pi;

    /// <summary>
    /// Runs a process in a background thread with the busy overlay (Java <c>startBatch</c>).
    /// </summary>
    /// <param name="process">the work to run.</param>
    /// <returns>the running thread.</returns>
    public Thread StartBatch(Action process)
    {
        var worker = new Thread(() =>
        {
            SetBusy(true);
            process();
            SetBusy(false);
        });
        worker.Start();
        return worker;
    }

    /// <summary>
    /// The form id (Java <c>getAD_Form_ID</c>).
    /// </summary>
    /// <returns>the form id.</returns>
    public int GetAD_Form_ID() => p_AD_Form_ID;

    /// <summary>
    /// The menu bar (Java <c>getMenu</c>).
    /// </summary>
    /// <returns>the menu strip.</returns>
    public MenuStrip GetMenu() => m_menuBar;

    /// <summary>
    /// Sets the window title (Java <c>setTitle</c>).
    /// </summary>
    /// <param name="p_Title">the title.</param>
    public void SetTitle(string? p_Title)
    {
        if (m_MainContent is CFrame frame)
        {
            frame.Text = p_Title ?? string.Empty;
        }
        else if (m_MainContent is CDialog dialog)
        {
            dialog.Text = p_Title ?? string.Empty;
        }
    }

    /// <summary>
    /// The window title (Java <c>getTitle</c>).
    /// </summary>
    /// <returns>the title.</returns>
    public string? GetTitle() => m_MainContent?.Text;

    /// <summary>
    /// Whether the form is shown in a dialog rather than an independent frame (Java <c>isDialog</c>).
    /// </summary>
    /// <returns><see langword="true"/> for the dialog form.</returns>
    public bool IsDialog() => m_MainContent is not CFrame;

    /// <summary>
    /// Brings the window to the front (Java <c>toFront</c>).
    /// </summary>
    public void ToFront()
    {
        if (m_MainContent is null)
        {
            return;
        }

        if (m_MainContent.WindowState == FormWindowState.Minimized)
        {
            m_MainContent.WindowState = FormWindowState.Normal;
        }

        m_MainContent.Activate();
    }

    /// <summary>
    /// The main content of the frame (Java <c>getContainer</c>).
    /// </summary>
    /// <returns>the window or dialog, or <see langword="null"/>.</returns>
    public Form? GetContainer() => m_MainContent;

    /// <summary>
    /// The main content of the frame (Java <c>getWindow</c>).
    /// </summary>
    /// <returns>the window or dialog, or <see langword="null"/>.</returns>
    public Form? GetWindow() => m_MainContent;

    /// <summary>
    /// The window when the form is not shown as a dialog (Java <c>getCFrame</c>).
    /// </summary>
    /// <returns>the frame with the form id set, or <see langword="null"/>.</returns>
    public CFrame? GetCFrame()
    {
        if (!IsDialog() && m_MainContent is CFrame frame)
        {
            //	Set Form ID
            frame.SetAD_Form_ID(p_AD_Form_ID);
            return frame;
        }

        return null;
    }

    /// <summary>
    /// The dialog when the form is shown as a dialog (Java <c>getCDialog</c>).
    /// </summary>
    /// <returns>the dialog, or <see langword="null"/>.</returns>
    public CDialog? GetCDialog() => IsDialog() ? m_MainContent as CDialog : null;

    /// <summary>
    /// Applies the preferred size and lays the window out (Java <c>pack</c>).
    /// </summary>
    public void Pack()
    {
        if (m_MainContent is null)
        {
            return;
        }

        if (m_preferredSize is { } size)
        {
            m_MainContent.ClientSize = size;
        }

        m_MainContent.PerformLayout();
    }

    /// <summary>
    /// The content pane of the window (Java <c>getContentPane</c>).
    /// </summary>
    /// <returns>the window or dialog, or <see langword="null"/>.</returns>
    public Form? GetContentPane() => GetContainer();

    /// <summary>
    /// Sets the window icon (Java <c>setIconImage</c>).
    /// </summary>
    /// <param name="p_Image">the image, or <see langword="null"/>.</param>
    public void SetIconImage(Image? p_Image)
    {
        if (m_MainContent is null || p_Image is null)
        {
            return;
        }

        m_MainContent.Icon = p_Image is Bitmap bitmap
            ? Icon.FromHandle(bitmap.GetHicon())
            : Icon.FromHandle(new Bitmap(p_Image).GetHicon());
    }

    /// <summary>
    /// Sets the close operation (Java <c>setDefaultCloseOperation</c>): WinForms always disposes a closed form, so the value is
    /// only kept for signature parity.
    /// </summary>
    /// <param name="p_CloseOperation">the Java <c>WindowConstants</c> value.</param>
    public void SetDefaultCloseOperation(int p_CloseOperation)
    {
        //	WinForms' close behaviour is DISPOSE_ON_CLOSE; there is no other mode to select.
        _ = p_CloseOperation;
    }

    /// <summary>
    /// Installs the menu bar on the window (Java <c>setJMenuBar</c>).
    /// </summary>
    /// <param name="p_MenuBar">the menu bar.</param>
    public void SetJMenuBar(MenuStrip p_MenuBar)
    {
        if (m_MainContent is null)
        {
            return;
        }

        m_MainContent.Controls.Add(p_MenuBar);
        m_MainContent.MainMenuStrip = p_MenuBar;
        p_MenuBar.Dock = DockStyle.Top;
    }

    /// <summary>
    /// Sets the window cursor (Java <c>setCursor</c>).
    /// </summary>
    /// <param name="cursor">the cursor.</param>
    public void SetCursor(Cursor cursor)
    {
        if (m_MainContent is not null)
        {
            m_MainContent.Cursor = cursor;
        }
    }

    /// <summary>
    /// Sets the window size (Java <c>setSize(Dimension)</c>).
    /// </summary>
    /// <param name="size">the size.</param>
    public void SetSize(Size size)
    {
        if (m_MainContent is not null)
        {
            m_MainContent.Size = size;
        }
    }

    /// <summary>
    /// Sets the window size (Java <c>setSize(int, int)</c>).
    /// </summary>
    /// <param name="width">the width.</param>
    /// <param name="height">the height.</param>
    public void SetSize(int width, int height) => SetSize(new Size(width, height));

    /// <summary>
    /// The preferred size of the window (Java <c>getPreferredSize</c>).
    /// </summary>
    /// <returns>the size last set, or the window's current client size.</returns>
    public Size GetPreferredSize() => m_preferredSize ?? m_MainContent?.ClientSize ?? Size.Empty;

    /// <summary>
    /// Sets the preferred size (Java <c>setPreferredSize</c>; applied by <see cref="Pack"/>).
    /// </summary>
    /// <param name="size">the size, or <see langword="null"/> to fall back to the window's layout size.</param>
    public void SetPreferredSize(Size? size) => m_preferredSize = size;

    /// <summary>
    /// The graphics configuration (Java <c>getGraphicsConfiguration</c>): WinForms selects the monitor from the window
    /// position, so there is no object to return.
    /// </summary>
    /// <returns><see langword="null"/>.</returns>
    public object? GetGraphicsConfiguration() => null;

    /// <summary>
    /// Registers window callbacks (Java <c>addWindowListener(WindowAdapter)</c>); WinForms has no adapter class, so the two
    /// callbacks the Java adapter declared are taken directly.
    /// </summary>
    /// <param name="windowOpened">called when the window is shown, or <see langword="null"/>.</param>
    /// <param name="windowClosed">called when the window has closed, or <see langword="null"/>.</param>
    public void AddWindowListener(Action<Form>? windowOpened, Action<Form>? windowClosed)
    {
        if (m_MainContent is null)
        {
            return;
        }

        if (windowOpened is not null)
        {
            m_MainContent.Shown += (sender, _) =>
            {
                if (sender is Form form)
                {
                    windowOpened(form);
                }
            };
        }

        if (windowClosed is not null)
        {
            m_MainContent.FormClosed += (sender, _) =>
            {
                if (sender is Form form)
                {
                    windowClosed(form);
                }
            };
        }
    }

    /// <summary>
    /// Shows or hides the window (Java <c>setVisible</c>).
    /// </summary>
    /// <param name="visible">whether the window becomes visible.</param>
    public void SetVisible(bool visible)
    {
        if (m_MainContent is not null)
        {
            m_MainContent.Visible = visible;
        }
    }

    /// <summary>
    /// Finds the open form registered for a window number (substitute for <c>Env.getWindow(int)</c>).
    /// </summary>
    /// <param name="windowNo">the window number.</param>
    /// <returns>the window, the main frame, or <see langword="null"/>.</returns>
    private static Form? FindWindow(int windowNo)
    {
        foreach (Form form in Application.OpenForms)
        {
            if (Env.GetWindowNo(form) == windowNo && windowNo != 0)
            {
                return form;
            }
        }

        return AEnv.GetAMenu();
    }
}
