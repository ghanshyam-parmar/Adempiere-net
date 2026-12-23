using Compiere.Apps;
using Compiere.Swing;
using Compiere.Swing.Layout;
using Compiere.Util;

namespace Compiere.Install;

/// <summary>
/// Setup Dialog Frame: the server-setup wizard window with the File → Exit and Help → Help menu, the status line and the
/// settings panel. Port of <c>org.compiere.install.Setup</c> (Java 168 lines).
/// </summary>
/// <remarks>
/// <para>The port keeps Java's construction order: the summary line is logged, the window is built (<c>jbInit</c>), the frame is
/// shown centred, then the settings are loaded on the wait cursor (<c>configurationPanel.dynInit()</c>) and the frame is
/// centred again. <see cref="Main"/> is the assembly entry point and keeps Java's <c>main</c> body, plus the documented
/// dispatch to the headless mode.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JFrame</c> → the ported <see cref="CFrame"/> (a <see cref="Form"/>), exactly as Java extends
/// <c>org.compiere.swing.CFrame</c>; <c>JPanel</c> → <see cref="CPanel"/>; <c>JLabel</c> → <see cref="CLabel"/>;
/// <c>JMenu</c>/<c>JMenuBar</c>/<c>CMenuItem</c> → <see cref="MenuStrip"/> and the ported <see cref="CMenuItem"/> (a
/// <see cref="ToolStripMenuItem"/>), including for the two menus (the ported menu type serves both roles, the same mapping
/// <see cref="ADialogDialog"/> documents).</item>
/// <item><c>getContentPane()</c> of a Swing frame <i>is</i> the WinForms form; the port keeps the Java
/// <c>contentPane</c> field as the panel that carries the Java <c>BorderLayout</c> (status line SOUTH, settings CENTER)
/// below the menu strip, because a <see cref="MenuStrip"/> is itself a child control in WinForms.</item>
/// <item><c>BorderLayout</c> + <c>setHgap(5)</c>/<c>setVgap(5)</c> → the ported
/// <see cref="Compiere.Swing.Layout.BorderLayout"/> created with the same gaps (the ported layout exposes them read-only,
/// so the constructor carries Java's setters).</item>
/// <item><c>BorderFactory.createLoweredBevelBorder()</c> → <see cref="BorderFactory.CreateLoweredBevelBorder"/>; the border
/// is applied through <see cref="CLabel.SetBorder"/> (the ported label keeps the Java border API).</item>
/// <item><c>ActionListener</c>/<c>ActionEvent.getSource()</c> → <see cref="ActionPerformed"/><c>(ToolStripItem?)</c>, which
/// keeps Java's reference-identity dispatch (<c>e.getSource() == menuFileExit</c>). WinForms menu items have no action
/// command, so the clicked item itself is the source.</item>
/// <item><c>enableEvents(AWTEvent.WINDOW_EVENT_MASK)</c> has no counterpart: WinForms always raises the window events.
/// <c>setDefaultCloseOperation(JFrame.EXIT_ON_CLOSE)</c> → <see cref="Form.FormClosed"/> calling
/// <see cref="Environment.Exit(int)"/> — closing the frame ends the process, as <c>EXIT_ON_CLOSE</c> does; the Java
/// <c>System.exit(0)</c>/<c>System.exit(1)</c> calls become <see cref="Environment.Exit(int)"/> with the same codes.</item>
/// <item><c>ResourceBundle.getBundle("org.compiere.install.SetupRes")</c> → the ported <see cref="SetupRes"/> base bundle
/// (only the base bundle is consumed here; the translated subclasses are a separate file set).</item>
/// <item><c>Adempiere.getSummaryAscii()</c> (the client class <c>org.adempiere.Adempiere</c>) →
/// <c>global::Adempiere.Adempiere.GetSummaryAscii()</c>; Java logged through the <i>default</i> logger
/// (<c>CLogger.get()</c>), so the port calls <c>CLogger.Get()</c> rather than a class logger.</item>
/// <item><c>Adempiere.getImage16()</c> returns the cached <see cref="Image"/>, while <see cref="Form.Icon"/> wants an
/// <see cref="Icon"/>: the same conversion the other ported frames use (<see cref="Bitmap.GetHicon"/> + clone) is applied.
/// </item>
/// <item><c>setCursor(Cursor.getPredefinedCursor(WAIT_CURSOR))</c>/<c>getDefaultCursor()</c> →
/// <see cref="Cursors.WaitCursor"/>/<see cref="Cursors.Default"/>.</item>
/// <item><c>pack()</c> is not called by Java here, but a Swing frame with no explicit size takes its preferred size when it
/// becomes visible. A WinForms form does not, so <c>jbInit</c> derives the client area from the content pane's preferred
/// size plus the menu strip (the same substitution <c>ALogin</c> documents).</item>
/// <item><b>Port-only single executable.</b> Java ships two entry points (<c>Setup.main</c> for the wizard and
/// <c>SilentSetup.main</c> for the headless run). The csproj sets <c>StartupObject</c> to this class, so <see cref="Main"/>
/// dispatches: <c>--silent</c> runs <see cref="SilentSetup.Main"/>, anything else runs the wizard. See
/// <see cref="Main"/> for the <c>--level</c> form of Java's <c>args[0]</c>.</item>
/// <item><b>Port-only diagnostic switch.</b> Java has no such mode: <c>--check</c> runs the installer checks of
/// <see cref="SetupCheck"/> and returns its status as the process exit code (the <c>tools\gate.cmd</c> entry, which also
/// passes <c>--template &lt;AdempiereEnvTemplate.properties&gt;</c>). It runs after the logging bootstrap and before any
/// window is created.</item>
/// <item><b>Port-only message loop.</b> In Java <c>main</c> returns after the constructor and the AWT event thread keeps
/// the JVM alive. A WinForms process ends when <c>Main</c> returns, so <see cref="Main"/> starts the message loop with
/// <see cref="Application.Run(Form)"/>, which is also the counterpart of <c>EXIT_ON_CLOSE</c>.</item>
/// </list>
/// </remarks>
public class Setup : CFrame
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = 1916571473738628986L;

    /// <summary>Port-only switch that selects the headless entry point of Java's second executable (<c>--silent</c>).</summary>
    private const string SilentOption = "--silent";

    /// <summary>Port-only explicit form of Java's <c>args[0]</c> log level (<c>--level &lt;LEVEL&gt;</c>).</summary>
    private const string LevelOption = "--level";

    /// <summary>Port-only gate switch that runs the installer checks (<see cref="SetupCheck"/>) instead of the wizard.</summary>
    private const string CheckOption = "--check";

    /// <summary>Translation bundle (Java <c>static ResourceBundle res</c>).</summary>
    private static readonly SetupRes s_res = new();

    /// <summary>
    /// Content pane (Java <c>contentPane</c>): the panel below the menu strip that carries the settings panel (CENTER) and
    /// the status line (SOUTH), because a WinForms form is its own content pane and the menu strip is a child control.
    /// </summary>
    private CPanel? contentPane;

    /// <summary>Menu bar (Java <c>menuBar</c>).</summary>
    private readonly MenuStrip menuBar = new();

    /// <summary>File menu (Java <c>menuFile</c>).</summary>
    private readonly CMenuItem menuFile = new();

    /// <summary>File → Exit item (Java <c>menuFileExit</c>).</summary>
    private readonly CMenuItem menuFileExit = new();

    /// <summary>Help menu (Java <c>menuHelp</c>).</summary>
    private readonly CMenuItem menuHelp = new();

    /// <summary>Help → Help item (Java <c>menuHelpInfo</c>).</summary>
    private readonly CMenuItem menuHelpInfo = new();

    /// <summary>Status bar (Java <c>statusBar</c>).</summary>
    private readonly CLabel statusBar = new();

    /// <summary>Layout of the content pane (Java <c>borderLayout</c>, created with Java's defaults and then given the 5/5 gaps).</summary>
    private readonly BorderLayout borderLayout = new(5, 5);

    /// <summary>Settings panel (Java <c>configurationPanel</c>, created with the status bar it writes to).</summary>
    private readonly ConfigurationPanel configurationPanel;

    /// <summary>
    /// Constructs the wizard window (Java <c>Setup()</c>): logs the summary, builds the frame, shows it, then loads the
    /// settings on the wait cursor and re-centres the frame.
    /// </summary>
    /// <remarks>
    /// Java's field initialisers run after <c>super()</c>; the port creates the panel that needs the status bar here so the
    /// creation order (<see cref="statusBar"/> before <see cref="configurationPanel"/>) is the same as Java's. A failure
    /// building the UI or loading the settings is reported and ends the process with code 1, exactly as Java's
    /// <c>e.printStackTrace(); System.exit(1)</c>.
    /// </remarks>
    public Setup()
    {
        configurationPanel = new ConfigurationPanel(statusBar);

        //	Java: CLogger.get().info(Adempiere.getSummaryAscii()).
        CLogger.Get().Info(global::Adempiere.Adempiere.GetSummaryAscii());

        //	Java: enableEvents(AWTEvent.WINDOW_EVENT_MASK) — WinForms raises the window events without registration.
        //	Java: setDefaultCloseOperation(JFrame.EXIT_ON_CLOSE) — closing the frame ends the process.
        FormClosed += (_, _) => Environment.Exit(0);

        try
        {
            JbInit();
        }
        catch (Exception exception)
        {
            //	Java: e.printStackTrace(); System.exit(1).
            Console.Error.WriteLine(exception);
            Environment.Exit(1);
        }

        /** Init Panel			**/
        //	Java: AEnv.showCenterScreen(this).
        AEnv.ShowCenterScreen(this);
        try
        {
            //	Java: setCursor(Cursor.getPredefinedCursor(Cursor.WAIT_CURSOR)).
            Cursor = Cursors.WaitCursor;
            //	Java: configurationPanel.dynInit() — Java ignores the returned flag as well.
            _ = configurationPanel.DynInit();
            AEnv.PositionCenterScreen(this);
            Cursor = Cursors.Default;
        }
        catch (Exception exception)
        {
            //	Java: e.printStackTrace(); System.exit(1).
            Console.Error.WriteLine(exception);
            Environment.Exit(1);
        }
    }	//	Setup

    /// <summary>
    /// Static initialisation (Java <c>jbInit()</c>): the window icon, the content pane layout, the title, the status line,
    /// the two menus and the two content regions.
    /// </summary>
    private void JbInit()
    {
        //	Java: this.setIconImage(Adempiere.getImage16()) — the ported Adempiere returns an Image, Form.Icon wants an Icon.
        var image = global::Adempiere.Adempiere.GetImage16();
        if (image is not null)
        {
            using var bitmap = new Bitmap(image);
            using var handle = Icon.FromHandle(bitmap.GetHicon());
            Icon = (Icon)handle.Clone();
        }

        //	Java: contentPane = (JPanel)this.getContentPane(); contentPane.setLayout(borderLayout).
        contentPane = new CPanel { Name = "contentPane", Dock = DockStyle.Fill };
        Controls.Add(contentPane);
        contentPane.SetLayout(borderLayout);

        //	Java: this.setTitle(res.getString("AdempiereServerSetup")).
        Text = s_res.GetString("AdempiereServerSetup");

        //	Java: statusBar.setBorder(BorderFactory.createLoweredBevelBorder()); statusBar.setText(" ").
        statusBar.SetBorder(BorderFactory.CreateLoweredBevelBorder());
        statusBar.Text = " ";

        //	Java: menuFile.setText(res.getString("File")); menuFileExit.setText(res.getString("Exit")).
        menuFile.SetText(s_res.GetString("File"));
        menuFileExit.SetText(s_res.GetString("Exit"));
        menuFileExit.Click += (_, _) => ActionPerformed(menuFileExit);
        //	Java: menuHelp.setText(res.getString("Help")); menuHelpInfo.setText(res.getString("Help")).
        menuHelp.SetText(s_res.GetString("Help"));
        menuHelpInfo.SetText(s_res.GetString("Help"));
        menuHelpInfo.Click += (_, _) => ActionPerformed(menuHelpInfo);

        //	Java: menuFile.add(menuFileExit); menuHelp.add(menuHelpInfo); menuBar.add(menuFile); menuBar.add(menuHelp).
        _ = menuFile.DropDownItems.Add(menuFileExit);
        _ = menuHelp.DropDownItems.Add(menuHelpInfo);
        _ = menuBar.Items.Add(menuFile);
        _ = menuBar.Items.Add(menuHelp);

        //	Java: this.setJMenuBar(menuBar) — WinForms needs the strip in the form's control tree as well.
        MainMenuStrip = menuBar;
        //	The fill child is added before the strip so the strip keeps its height at the top (see ADialogDialog).
        Controls.Add(menuBar);

        //	Java: contentPane.add(statusBar, BorderLayout.SOUTH); contentPane.add(configurationPanel, BorderLayout.CENTER).
        borderLayout.Add(contentPane, statusBar, BorderLayout.SOUTH);
        borderLayout.Add(contentPane, configurationPanel, BorderLayout.CENTER);

        //	Java's frame has no explicit size: setVisible(true) gives it the preferred size of its content. A WinForms form
        //	does not pack itself, so the client area is the content pane's preferred size plus the menu strip.
        var contentSize = contentPane.GetPreferredSize(Size.Empty);
        if (contentSize.Width <= 0 || contentSize.Height <= 0)
        {
            //	Port-only fallback for the case that the layout cannot report a preferred size before the handle exists.
            contentSize = new Size(700, 640);
        }

        ClientSize = new Size(contentSize.Width, contentSize.Height + menuBar.PreferredSize.Height);
    }	//	jbInit

    /// <summary>
    /// Action listener (Java <c>actionPerformed(ActionEvent)</c>): leaves the program or opens the online help.
    /// </summary>
    /// <param name="source">the menu item that raised the action (Java <c>e.getSource()</c>), or <see langword="null"/>.
    /// </param>
    public void ActionPerformed(ToolStripItem? source)
    {
        if (ReferenceEquals(source, menuFileExit))
        {
            //	Java: System.exit(0).
            Environment.Exit(0);
        }
        else if (ReferenceEquals(source, menuHelpInfo))
        {
            //	Java: new Setup_Help(this) — the ported dialog shows itself modally from its constructor.
            _ = new Setup_Help(this);
        }
    }	//	actionPerformed

    /// <summary>
    /// Starts the setup: the silent entry point for <c>--silent</c>, otherwise the GUI wizard
    /// (Java <c>Setup.main(String[] args)</c>, the assembly entry point because of the csproj
    /// <c>StartupObject</c>).
    /// </summary>
    /// <param name="args">the command line.</param>
    /// <remarks>
    /// <para><b>Dispatch (port-only).</b> Java ships two entry points: <c>Setup.main</c> for the wizard and
    /// <c>SilentSetup.main</c> for the headless run (<c>RUN_silentsetup.bat</c>). The port keeps one executable, so
    /// <c>--silent</c> hands the command line to <see cref="SilentSetup.Main(string[])"/>, which keeps Java's own
    /// <c>SilentSetup.main</c> body — including its logging bootstrap, exactly as in Java, so the log file handler is
    /// created by exactly one of the two mains.</para>
    /// <para><b>Port-only check mode.</b> <c>--check</c> (Java has no such switch) runs <see cref="SetupCheck.Run"/> after the
    /// logging bootstrap and returns its status as the process exit code, without creating any window; it is the entry
    /// <c>tools\gate.cmd</c> uses (and it passes <c>--template &lt;AdempiereEnvTemplate.properties&gt;</c> through).</para>
    /// <para><b>Log level.</b> Java: <c>if (args.length &gt; 0) CLogMgt.setLevel(args[0]); else CLogMgt.setLevel(Level.INFO)</c>.
    /// The port accepts the same positional form (the <i>first</i> argument, Java's <c>args[0]</c>, when it is not a
    /// <c>--</c> switch) and the explicit <c>--level &lt;LEVEL&gt;</c> form, so <c>FINE</c>, <c>--level FINE</c> and
    /// <c>--silent --level FINE</c> all select a level (the value of another switch such as <c>--template</c> is never taken
    /// for one). The names are the <see cref="LogLevel"/> names, which are the <c>java.util.logging.Level</c> names Java
    /// matched (case-sensitive); an unknown name is logged as <c>Ignored: &lt;name&gt;</c> and keeps the current level, as
    /// Java's <c>CLogMgt.setLevel(String)</c> does.</para>
    /// <para><b>Logging substitutions.</b> <c>CLogMgt.initialize(true)</c> has no counterpart: the ported
    /// <see cref="CLogMgt"/> is a partial port (it has no handler list, no JDBC trace and no logging-properties file), and its
    /// default level is <see cref="LogLevel.Info"/>, which is what Java's initialiser leaves in place. The Java
    /// <c>new CLogFile(user.dir, false, false)</c> + <c>CLogMgt.addHandler(...)</c> pair becomes a <see cref="CLogFile"/> over
    /// <see cref="Environment.CurrentDirectory"/> (Java's <c>System.getProperty("user.dir")</c>) published through the port's
    /// single <see cref="CLogMgt.Sink"/> instead of a handler list. The Java console handler of
    /// <c>initialize(true)</c> is not installed a second time: with a sink set, the ported <see cref="CLogger"/> publishes
    /// every record through it, and the sink flushes each record because .NET has no shutdown hook to flush the file on exit
    /// (Java's <c>LogManager</c> has one).</para>
    /// <para><b>Message loop (port-only).</b> Java's <c>main</c> ends right after <c>new Setup()</c>; the AWT event thread kept
    /// the JVM alive and <c>EXIT_ON_CLOSE</c> ended it. A WinForms process ends when <c>Main</c> returns, so the loop is
    /// started here with <see cref="Application.Run(Form)"/>, whose return ends the process when the frame closes.</para>
    /// </remarks>
    [STAThread]
    public static void Main(string[] args)
    {
        //	Port-only: the WinForms runtime configuration (visual styles, high-DPI mode from the csproj); Java's AWT has no
        //	equivalent call.
        ApplicationConfiguration.Initialize();

        //	Java ships two mains; the port dispatches before the GUI bootstrap so the log file handler is created once.
        if (HasOption(args, SilentOption))
        {
            SilentSetup.Main(args);
            return;
        }

        InitializeLogging(args);

        //	Port-only gate entry (Java has no such switch): run the installer checks and exit with their status, before any
        //	window is created. The check reads --template <file> itself.
        if (HasOption(args, CheckOption))
        {
            Environment.ExitCode = SetupCheck.Run(args);
            return;
        }

        //	Java: new Setup(); — the constructor shows the frame modeless, so the message loop is the caller's job here.
        var setup = new Setup();
        Application.Run(setup);
    }	//	main

    /// <summary>
    /// Installs the log file handler and applies the requested level: Java <c>CLogMgt.initialize(true)</c>,
    /// <c>new CLogFile(user.dir, false, false)</c>, <c>CLogMgt.addHandler(fileHandler)</c>, the level selection and the
    /// "file logger at least FINE" rule.
    /// </summary>
    /// <param name="args">the command line the level is read from.</param>
    /// <remarks>
    /// See <see cref="Main"/> for the substitutions: the ported <see cref="CLogMgt"/> has no <c>initialize</c>/<c>addHandler</c>,
    /// so the level is initialised to INFO and the <see cref="CLogFile"/> is installed as the single
    /// <see cref="CLogMgt.Sink"/>. The Java <c>fileHandler.getLevel().intValue() &gt; Level.FINE.intValue()</c> check is kept
    /// verbatim; <see cref="CLogFile"/>'s own initialisation sets its level to ALL, so the Java check is a no-op there too.
    /// </remarks>
    private static void InitializeLogging(string[] args)
    {
        //	Java: CLogMgt.initialize(true) — the port's partial CLogMgt starts at INFO, Java's initialiser leaves s_currentLevel
        //	at INFO as well.
        CLogMgt.SetLevel(LogLevel.Info);

        //	Java: Handler fileHandler = new CLogFile(System.getProperty("user.dir"), false, false).
        var fileHandler = new CLogFile(Environment.CurrentDirectory, false, false);

        //	Java: CLogMgt.addHandler(fileHandler) — the port has one output hook instead of a handler list. The flush
        //	replaces the JVM shutdown hook that flushed the handlers on exit, so no record is lost (the same sink the client
        //	installs in Adempiere.InstallLogFile).
        var handler = fileHandler;
        CLogMgt.Sink = record =>
        {
            handler.Publish(record);
            handler.Flush();
        };

        //	Java: Log Level — if (args.length > 0) CLogMgt.setLevel(args[0]); else CLogMgt.setLevel(Level.INFO).
        var requested = ResolveLevel(args);
        if (requested is null)
        {
            CLogMgt.SetLevel(LogLevel.Info);
        }
        else if (TryParseLevel(requested, out var level))
        {
            CLogMgt.SetLevel(level);
        }
        else
        {
            //	Java: CLogMgt.setLevel(String) logs the unknown name and keeps the current level.
            CLogger.Get().Log(LogLevel.Config, "Ignored: " + requested);
        }

        //	Java: File Logger at least FINE — if (fileHandler.getLevel().intValue() > Level.FINE.intValue()) setLevel(Level.FINE).
        if ((int)fileHandler.GetLevel() > (int)LogLevel.Fine)
        {
            fileHandler.SetLevel(LogLevel.Fine);
        }
    }

    /// <summary>Whether a port-only switch is present (exact match, as the Java argument handling compares strings).</summary>
    /// <param name="args">the command line.</param>
    /// <param name="option">the switch to look for.</param>
    /// <returns><see langword="true"/> when the switch is present.</returns>
    private static bool HasOption(string[] args, string option)
        => Array.Exists(args, argument => string.Equals(argument, option, StringComparison.Ordinal));

    /// <summary>
    /// Reads the log level from the command line: the explicit <c>--level &lt;LEVEL&gt;</c> form first, otherwise Java's
    /// <c>args[0]</c> (a leading <c>--</c> switch is not a level).
    /// </summary>
    /// <param name="args">the command line.</param>
    /// <returns>the level name, or <see langword="null"/> when none was given.</returns>
    private static string? ResolveLevel(string[] args)
    {
        //	Port-only explicit form: --level <LEVEL>.
        for (var i = 0; i < args.Length; i++)
        {
            if (string.Equals(args[i], LevelOption, StringComparison.Ordinal))
            {
                return i + 1 < args.Length ? args[i + 1] : null;
            }
        }

        //	Java: args[0] — the port's own switches (--silent/--check) are not levels.
        return args.Length > 0 && !args[0].StartsWith("--", StringComparison.Ordinal) ? args[0] : null;
    }

    /// <summary>
    /// Matches a level name the way Java's <c>CLogMgt.setLevel(String)</c> did: against the
    /// <c>java.util.logging.Level</c> names (<c>LEVELS</c>), case-sensitively. A numeric string is therefore <i>not</i> a level,
    /// exactly as in Java.
    /// </summary>
    /// <param name="level">the level name.</param>
    /// <param name="parsed">the parsed level when the name matches.</param>
    /// <returns><see langword="true"/> when the name is a known level.</returns>
    private static bool TryParseLevel(string level, out LogLevel parsed)
    {
        foreach (var candidate in Enum.GetValues<LogLevel>())
        {
            if (string.Equals(candidate.ToString(), level, StringComparison.Ordinal))
            {
                parsed = candidate;
                return true;
            }
        }

        parsed = LogLevel.Info;
        return false;
    }
}	//	Setup
