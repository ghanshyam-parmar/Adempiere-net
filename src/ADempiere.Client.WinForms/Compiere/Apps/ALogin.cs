using System.Globalization;
using Adempiere.Exceptions;
using Adempiere.Plaf;
using Compiere.Db;
using Compiere.Db.Core;
using Compiere.Grid.Ed;
using Compiere.Model;
using Compiere.Model.Acct.Core;
using Compiere.Model.Core;
using Compiere.Print;
using Compiere.Process;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps;

/// <summary>
/// Application login window: the two-tab dialog (Connection / Defaults) that establishes the database connection,
/// authenticates the user and resolves the role â†’ client â†’ organization â†’ warehouse cascade before the main window
/// (<see cref="AMenu"/>) is started. Port of <c>org.compiere.apps.ALogin</c> (967 Java lines).
/// </summary>
/// <remarks>
/// <para>The class is a line-for-line port: the constructor builds the UI (Java <c>ALogin(Frame)</c> â†’ <c>jbInit()</c>),
/// <see cref="InitLogin"/> runs the saved-credentials / automatic-login path, <c>connectionOK()</c>
/// (<see cref="ConnectionOk"/>) validates the database and loads the roles, the role â†’ client â†’ organization â†’
/// warehouse combos cascade through <c>roleComboChanged</c>/<c>clientComboChanged</c>/<c>orgComboChanged</c>, and
/// <c>defaultsOK()</c> (<see cref="DefaultsOk"/>) validates the login, loads the preferences and closes the dialog with
/// <see cref="IsOKpressed"/> true. Every Java field, constant, constructor, method and listener is carried over in Java
/// order; the <c>txt_*</c> status texts keep Java's late declaration (immediately before <c>languageComboChanged</c>).</para>
/// <para><b>Dialog policy.</b> Java created the dialog modal (<c>super(parent, "Login", true)</c>) but did <i>not</i> show
/// it from the constructor: <c>Adempiere.startupEnvironment</c> called <c>initLogin()</c> first and only showed the
/// dialog when the automatic login did not complete. The port keeps that: the constructor only builds the UI and the
    /// caller shows the dialog (<c>AMenu.InitSystem</c> uses <c>ShowDialog()</c>). Because that caller shows the dialog
/// unconditionally, a login that already finished inside <see cref="InitLogin"/> closes the window as soon as it is shown
/// (see <see cref="OnShown"/>), so the automatic-login result is not lost and the dialog never blocks twice.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JDialog</c>/<c>Frame</c> â†’ <see cref="CDialog"/>/<see cref="Form"/>; the class extends the ported
/// <see cref="CDialog"/> exactly as Java extends <c>org.compiere.swing.CDialog</c>.</item>
/// <item><c>JPanel</c> â†’ <see cref="CPanel"/>; <c>JLabel</c>/<c>CLabel</c> â†’ <see cref="CLabel"/>; <c>JButton</c> â†’
/// <see cref="CButton"/>; <c>JTextField</c> â†’ <see cref="CTextField"/>; <c>JPasswordField</c> â†’ the ported
/// <see cref="CPassword"/> (its <see cref="TextBox.PasswordChar"/> is the Java echo character <c>'*'</c>);
/// <c>JComboBox</c>/<c>VComboBox</c> â†’ <see cref="VComboBox"/>; <c>VDate</c> â†’ <see cref="VDate"/> (display type
/// <see cref="DisplayType.Date"/>); <c>CPrinter</c> â†’ <see cref="CPrinter"/>; <c>CConnectionEditor</c> â†’
/// <see cref="CConnectionEditor"/>; <c>JTabbedPane</c>/<c>CTabbedPane</c> â†’ <see cref="CTabbedPane"/>; <c>StatusBar</c> â†’
/// <see cref="StatusBar"/>; <c>ConfirmPanel</c> â†’ <see cref="ConfirmPanel"/>.</item>
/// <item><c>GridBagLayout</c> + <c>GridBagConstraints</c> â†’ a <see cref="TableLayoutPanel"/> with the <b>same grid
/// coordinates</b> (column, row, columnSpan, rowSpan) and the same <c>Insets</c> as <see cref="Control.Margin"/>;
/// <c>GridBagConstraints.HORIZONTAL</c> becomes <see cref="DockStyle.Fill"/> and the label anchors
/// (<c>EAST</c>/<c>WEST</c>) become <see cref="Label.TextAlign"/>. Java's layout objects that have no WinForms
/// counterpart as a value â€” the <c>BorderLayout</c> of <c>mainPanel</c>/<c>southPanel</c> and the
/// <c>southLayout</c> field â€” are expressed with <see cref="Control.Dock"/> in Java's add order (documented: the
/// Fill child is added first so the edge children keep their space).</item>
/// <item><c>Insets</c> â†’ <see cref="Padding"/>; <c>Dimension</c> â†’ <see cref="Size"/>; <c>java.sql.Timestamp</c> â†’
/// <see cref="DateTime"/>; <c>java.util.Properties</c> â†’ <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>java.util.Locale</c> â†’ <see cref="System.Globalization.CultureInfo"/>;
/// <c>Cursor.getPredefinedCursor(WAIT_CURSOR)</c>/<c>getDefaultCursor()</c> â†’ <see cref="Cursors.WaitCursor"/>/
/// <see cref="Cursors.Default"/>.</item>
/// <item><c>ActionListener</c> â†’ <see cref="ActionPerformed"/><c>(string, Control?)</c>, which keeps the whole Java
/// dispatch chain (<c>A_OK</c>, <c>A_CANCEL</c>, the combo sources, <c>onlineLoginHelp</c>, <c>ResetPassword</c>).
/// WinForms events carry no action command, so the combos are wired to the same method with an empty command and are
/// identified by <c>source</c>, and the <see cref="ConfirmPanel"/> listeners use the ported
/// <see cref="ConfirmPanel.WireButton"/> (the ported panel registers the listener but does not wire its buttons).
/// <c>ChangeListener</c> (<c>stateChanged</c>) â†’ <see cref="StateChanged"/>, raised by
/// <see cref="TabControl.SelectedIndexChanged"/>; the <c>WINDOW_OPENED</c> branch of <c>processWindowEvent</c> â†’
/// <see cref="OnShown"/>.</item>
/// <item><c>ResourceBundle</c> â†’ the ported <see cref="ALoginRes"/> (only the base bundle is ported, so
/// <c>ResourceBundle.getBundle(RESOURCE, loc)</c> in <c>languageComboChanged</c> re-creates the same base bundle and the
/// per-locale translations are a declared gap).</item>
/// <item><c>CConnection.get()</c>/<c>getCodeBaseHost()</c>/<c>testAppsServer()</c>/<c>isServerEmbedded()</c> and
/// <c>DB.setDBTarget</c>/<c>DB.connect</c>/<c>DB.closeTarget</c>/<c>DB.isConnected(boolean)</c>: the ported <see cref="DB"/>
/// has a single configurable provider instead of a switchable target, so <c>validateAppServer()</c> keeps Java's
/// <c>isServerEmbedded()</c> test and the provider is installed from <see cref="CConnection"/> in
    /// <see cref="ConnectToDatabase"/> (the same substitution <c>Adempiere.Startup</c>'s connection hook uses);
/// <c>isConnected(false)</c> â†’ <see cref="DB.IsConnected()"/>; <c>DB.closeTarget()</c> has no counterpart and is a
/// documented gap. <c>getCodeBaseHost()</c> (the WebStart code base) has no counterpart in a WinForms process and is
/// passed as <see langword="null"/>.</item>
/// <item><c>Env.verifyLanguage(ctx, language)</c> is ported (<see cref="Env.VerifyLanguage"/>); it validates the language against
/// <c>AD_Language</c> and falls back to a system/base language when the selected one is unsupported); <c>Env.setContext</c> â†’ <see cref="Env.SetContext(IDictionary{string,object?},string?,string?)"/>,
/// <c>Env.startBrowser</c> is not ported and is implemented in <see cref="OpenBrowser"/> with
/// <see cref="System.Diagnostics.Process"/> + <c>UseShellExecute</c> (<c>OnlineHelp.openInDefaultBrowser</c> â€” an unported
/// class â€” becomes <see cref="OpenOnlineLoginHelp"/> with Java's <c>BASE_URL</c>).</item>
/// <item><c>MSystem.isJustMigrated()</c> is not a member of the ported <see cref="MSystem"/>: the generated column property
/// <c>IsJustMigrated</c> (<c>"Y"</c>/<c>"N"</c>) is used instead. <c>DB.afterMigration(ctx)</c> is not ported either, so its
/// Java body (role access records, <c>MigrateData</c>, <c>MLanguage.maintain</c>, <c>SequenceCheck.validate</c>,
/// <c>MAcctSchema.checkCosting</c>, reset of <c>IsJustMigrated</c>) is implemented locally in
/// <see cref="AfterMigration"/> from the ported model classes (reported as a gap of <see cref="DB"/>).</item>
/// <item><c>Adempiere.getURL()</c>/<c>getSubtitle()</c>/<c>getWebServer()</c>/<c>getImplementationVersion()</c>/
/// <c>getImplementationVendor()</c>/<c>getImage16()</c>/<c>getImageIconLogo()</c>/<c>getCodeBaseHost()</c> are not on the
/// ported <see cref="Compiere.Adempiere"/> class; the same values/logic are declared locally
/// (<see cref="GetUrl"/>, <see cref="GetSubtitle"/>, <see cref="GetWebServer"/>, <see cref="ImplementationVersion"/>,
/// <see cref="ImplementationVendor"/>, <see cref="GetImage16"/>, <see cref="GetImageIconLogo"/>).</item>
/// <item><c>JOptionPane.showMessageDialog</c> â†’ <see cref="MessageBox"/> with the same message text and title;
/// <c>ADialog.info</c> â†’ <see cref="ADialog.Info"/> (the ported helper translates the message through <c>Msg</c>);
/// <c>CLogger</c>/<c>log.finer/info/config/severe</c> â†’ the ported <see cref="CLogger"/>; <c>Thread.yield()</c> â†’
/// <see cref="Thread.Yield"/>; <c>java.rmi.AccessException</c> (the Java <c>e.getCause() instanceof AccessException</c>
/// branch) has no .NET counterpart and is matched with <see cref="UnauthorizedAccessException"/>/
/// <see cref="System.Security.SecurityException"/>.</item>
/// <item><c>parent.setIconImage(getImage16())</c> dereferences the parent in Java; the port guards the
    /// <see langword="null"/> owner because the port's callers pass <c>null</c>.</item>
/// <item><c>AdempierePLAF</c> (Java <c>org.adempiere.plaf</c>) â†’ the ported <see cref="AdempierePLAF"/>; the port-only
/// <see cref="AEnv.ApplyTheme"/> call applies the theme before the Java fonts/colours are set, so the title label's Serif
/// italic font is not overwritten.</item>
/// <item><c>pack()</c> has no counterpart: the client area is sized explicitly (560Ã—470) and the two south rows are summed.
/// The Java caller centred the packed dialog with <c>AEnv.showCenterScreen</c>; the port sets
/// <see cref="Form.StartPosition"/> because a WinForms caller shows it directly. A <c>JDialog</c> has no
/// maximize/minimize buttons and is shown with the fixed-dialog border, the WinForms counterpart of that decoration.</item>
/// <item>Java's commented-out code (<c>conTabLayout</c>, <c>defaultLayout</c>, the <c>helpScollPane</c> viewport line and the
/// <c>txt_Connected</c> assignment) is reproduced as comments, because it never executed in Java.</item>
/// </list>
/// </remarks>
public sealed class ALogin : CDialog
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = -3057525535969948097L;

    /// <summary>
    /// Constructs the dialog; <see cref="InitLogin"/> must be called afterwards for the dynamic start
    /// (Java <c>ALogin(Frame)</c>).
    /// </summary>
    /// <param name="parent">the owner window, or <see langword="null"/>.</param>
    /// <remarks>
    /// Java: <c>super(parent, "Login", true)</c> â€” the dialog is created modal, but is not shown here (see the type
    /// remarks). <c>setDefaultCloseOperation(DISPOSE_ON_CLOSE)</c> is WinForms' behaviour for a form shown with
    /// <see cref="Form.ShowDialog()"/> (documented in <see cref="CDialog"/>).
    /// </remarks>
    public ALogin(Form? parent)
        : base(parent, "Login", true)	//	Modal
    {
        Log.Finer("");
        //	Java: setDefaultCloseOperation(DISPOSE_ON_CLOSE) â€” WinForms disposes a dialog that was shown modally.
        m_WindowNo = Env.CreateWindowNo(null);
        s_res = LoadResourceBundle();	//	Java: res = ResourceBundle.getBundle(RESOURCE)
        //
        try
        {
            JbInit();
        }
        catch (Exception exception)
        {
            Log.Severe(exception.ToString());
        }

        //	Focus to OK (Java: this.getRootPane().setDefaultButton(confirmPanel.getOKButton())).
        AcceptButton = confirmPanel.GetOKButton();
        //	Java: parent.setIconImage(Adempiere.getImage16()) â€” the port has one logo icon for every window; unlike Java
    //	the null owner the port's callers pass is guarded (Java threw a NullPointerException there).
        if (parent is not null)
        {
            parent.Icon = GetImage16();
        }
    }	//	ALogin

    /// <summary>Resource bundle name (Java <c>RESOURCE</c>; <c>protected</c> in Java, narrowed because the class is
    /// sealed).</summary>
    private static readonly string RESOURCE = typeof(ALoginRes).FullName ?? "Compiere.Apps.ALoginRes";

    /// <summary>The resource bundle (Java <c>res</c>: a static field re-created by <c>languageComboChanged</c>).</summary>
    private static ALoginRes s_res = new();

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(ALogin));

    /// <summary>Main panel (Java <c>mainPanel</c>, <c>new CPanel(new BorderLayout())</c> â€” docked in the port).</summary>
    private readonly CPanel mainPanel = new();

    /// <summary>Login tab pane (Java <c>loginTabPane</c>).</summary>
    private readonly CTabbedPane loginTabPane = new();

    //	private BorderLayout conTabLayout = new BorderLayout();	//	Java field, commented out there and here.

    /// <summary>Connection tab (Java <c>connectionPanel</c>).</summary>
    private readonly CPanel connectionPanel = new();

    /// <summary>Host label (Java <c>hostLabel</c>).</summary>
    private readonly CLabel hostLabel = new();

    /// <summary>Host/connection editor (Java <c>hostField</c>).</summary>
    private readonly CConnectionEditor hostField = new();

    /// <summary>User label (Java <c>userLabel</c>).</summary>
    private readonly CLabel userLabel = new();

    /// <summary>User text field (Java <c>userTextField</c>).</summary>
    private readonly CTextField userTextField = new();

    /// <summary>Password label (Java <c>passwordLabel</c>).</summary>
    private readonly CLabel passwordLabel = new();

    /// <summary>Password field (Java <c>passwordField</c>, a <c>JPasswordField</c>).</summary>
    private readonly CPassword passwordField = new();

    /// <summary>Defaults tab (Java <c>defaultPanel</c>).</summary>
    private readonly CPanel defaultPanel = new();

    //	private BorderLayout defaultLayout = new BorderLayout();	//	Java field, commented out there and here.

    /// <summary>Client label (Java <c>clientLabel</c>).</summary>
    private readonly CLabel clientLabel = new();

    /// <summary>Organization label (Java <c>orgLabel</c>).</summary>
    private readonly CLabel orgLabel = new();

    /// <summary>Date label (Java <c>dateLabel</c>).</summary>
    private readonly CLabel dateLabel = new();

    /// <summary>Date field (Java <c>dateField</c>, <c>new VDate(DisplayType.Date)</c>).</summary>
    private readonly VDate dateField = new(DisplayType.Date);

    /// <summary>Organization combo (Java <c>orgCombo</c>).</summary>
    private readonly VComboBox orgCombo = new();

    /// <summary>Client combo (Java <c>clientCombo</c>).</summary>
    private readonly VComboBox clientCombo = new();

    /// <summary>Warehouse label (Java <c>warehouseLabel</c>).</summary>
    private readonly CLabel warehouseLabel = new();

    /// <summary>Warehouse combo (Java <c>warehouseCombo</c>).</summary>
    private readonly VComboBox warehouseCombo = new();

    /// <summary>Printer label (Java <c>printerLabel</c>).</summary>
    private readonly CLabel printerLabel = new();

    /// <summary>Printer combo (Java <c>printerField</c>, a <c>CPrinter</c>).</summary>
    private readonly CPrinter printerField = new();

    /// <summary>Role label (Java <c>roleLabel</c>).</summary>
    private readonly CLabel roleLabel = new();

    /// <summary>Role combo (Java <c>roleCombo</c>).</summary>
    private readonly VComboBox roleCombo = new();

    /// <summary>Copyright position label (Java <c>copy0Label</c>; empty in Java too).</summary>
    private readonly CLabel copy0Label = new();

    /// <summary>Title label with the application logo and subtitle (Java <c>titleLabel</c>).</summary>
    private readonly CLabel titleLabel = new();

    /// <summary>Version label (Java <c>versionLabel</c>).</summary>
    private readonly CLabel versionLabel = new();

    /// <summary>Copyright label (Java <c>copy1Label</c>).</summary>
    private readonly CLabel copy1Label = new();

    /// <summary>Connection tab layout (Java <c>connectionLayout</c>, a <c>GridBagLayout</c>).</summary>
    private readonly Compiere.Swing.Layout.GridBagLayout connectionLayout = new();

    /// <summary>Defaults tab layout (Java <c>defaultPanelLayout</c>, a <c>GridBagLayout</c>).</summary>
    private readonly Compiere.Swing.Layout.GridBagLayout defaultPanelLayout = new();

    /// <summary>Language label (Java <c>languageLabel</c>).</summary>
    private readonly CLabel languageLabel = new();

    /// <summary>Language combo, seeded with <c>Language.getNames()</c> (Java <c>languageCombo</c>).</summary>
    private readonly VComboBox languageCombo = new(Language.GetNames());

    /// <summary>Compile date label (Java <c>compileDate</c>).</summary>
    private readonly CLabel compileDate = new();

    /// <summary>South panel (Java <c>southPanel</c>).</summary>
    private readonly CPanel southPanel = new();

    //	private BorderLayout southLayout = new BorderLayout();	//	Java field with no WinForms value: docking instead.

    /// <summary>Status bar (Java <c>statusBar</c>).</summary>
    private readonly StatusBar statusBar = new();

    /// <summary>Confirm panel with OK and Cancel only (Java <c>confirmPanel</c>).</summary>
    private readonly ConfirmPanel confirmPanel = new(true, false, false, false, false, false, false);

    /// <summary>Server connection (Java <c>m_cc</c>).</summary>
    private CConnection? m_cc;

    /// <summary>Application user (Java <c>m_user</c>).</summary>
    private string? m_user;

    /// <summary>Application password (Java <c>m_pwd</c>).</summary>
    private string? m_pwd;

    /// <summary>Combo active guard (Java <c>m_comboActive</c>).</summary>
    private bool m_comboActive;

    /// <summary>Whether OK was pressed (Java <c>m_okPressed</c>).</summary>
    private bool m_okPressed;

    /// <summary>Whether the connection is OK (Java <c>m_connectionOK</c>).</summary>
    private bool m_connectionOK;

    /// <summary>Window number (Java <c>m_WindowNo</c>).</summary>
    private readonly int m_WindowNo;

    /// <summary>Context (Java <c>m_ctx</c>).</summary>
    private readonly IDictionary<string, object?> m_ctx = Env.GetCtx();

    /// <summary>Login manager, created by the first successful connection (Java <c>m_login</c>).</summary>
    private Login? m_login;

    /// <summary>Password-restore URL, resolved lazily by the Java <c>ResetPassword</c> action (Java
    /// <c>restorePasswordURL</c>).</summary>
    private string? restorePasswordURL;

    /// <summary>Port-only: whether the dialog was shown (Java could always call <c>dispose()</c>; a WinForms form that was
    /// never shown must not be closed from <see cref="InitLogin"/>).</summary>
    private bool m_shown;

    /// <summary>Port-only: whether Java's <c>dispose()</c> already happened (the login finished before the window was
    /// shown, or the user cancelled).</summary>
    private bool m_completed;

    /// <summary>Java action command of the help button (Java <c>"onlineLoginHelp"</c>).</summary>
    private const string OnlineLoginHelpCommand = "onlineLoginHelp";

    /// <summary>Java action command of the reset-password button (Java <c>"ResetPassword"</c>).</summary>
    private const string ResetPasswordCommand = "ResetPassword";

    /// <summary>Port-only Font Awesome <c>fa-lock</c> code point for Java's <c>images/LockX24.gif</c>.</summary>
    private const char LockGlyph = '\uf023';

    /// <summary>
    /// Creates the login resource bundle (Java <c>ResourceBundle.getBundle(RESOURCE)</c>: <see cref="RESOURCE"/> names the
    /// bundle class; the port instantiates the ported base bundle, which is the only one ported).
    /// </summary>
    /// <returns>the bundle.</returns>
    private static ALoginRes LoadResourceBundle()
    {
        Log.Finest(RESOURCE);
        return new ALoginRes();
    }

    /// <summary>Online-help page opened by the help button (Java <c>OnlineHelp.BASE_URL</c>).</summary>
    private const string OnlineHelpUrl = "http://wiki.adempiere.net/OnlineLoginHelp";

    /// <summary>Product URL (Java <c>org.adempiere.Adempiere.URL</c>).</summary>
    private const string ProductUrl = "www.adempiere.io";

    /// <summary>Product sub-title (Java <c>org.adempiere.Adempiere.SUB_TITLE</c>).</summary>
    private const string SubTitle = "Smart Suite ERP,CRM and SCM";

    /// <summary>Path appended to the applications host for the password-restore page (Java
    /// <c>RESTORE_PASSWORD_PATH</c>).</summary>
    private const string RestorePasswordPath = ":8888/webui";

    /// <summary>
    /// Component initialisation (Java <c>jbInit()</c>): sets every Java property, adds the two tabs through the same
    /// GridBag coordinates and assembles the main/south panels, the confirm panel and the status bar.
    /// </summary>
    private void JbInit()
    {
        //	The theme is applied first so the Java fonts/colours set below are not overwritten (the port-only call).
        AEnv.ApplyTheme(this);

        Name = "Login";	//	Java: this.setName("Login")
        titleLabel.Font = global::Adempiere.Plaf.AdempierePLAF.GetFont_Label();	//	Java set a Serif italic; the port uses the theme default (no custom family/style/size)
        titleLabel.ForeColor = global::Adempiere.Plaf.AdempierePLAF.GetTextColor_Label();
        titleLabel.TabStop = false;	//	Java: setRequestFocusEnabled(false)
        titleLabel.ToolTipText = GetUrl();
        titleLabel.TextAlign = ContentAlignment.MiddleCenter;	//	Java: setHorizontalTextPosition(CENTER)
        titleLabel.ImageAlign = ContentAlignment.TopCenter;	//	Java: setVerticalTextPosition(BOTTOM)
        titleLabel.Image = GetImageIconLogo();
        titleLabel.Text = GetSubtitle();
        versionLabel.TabStop = false;
        versionLabel.TextAlign = ContentAlignment.MiddleRight;
        hostLabel.TabStop = false;
        hostLabel.SetLabelFor(hostField);
        hostField.AddActionListener(ActionPerformed);
        userLabel.TabStop = false;
        userLabel.SetLabelFor(userTextField);
        passwordLabel.TabStop = false;
        passwordLabel.SetLabelFor(passwordField);
        languageLabel.SetLabelFor(languageCombo);
        copy0Label.Font = global::Adempiere.Plaf.AdempierePLAF.GetFont_Label();
        copy0Label.ForeColor = global::Adempiere.Plaf.AdempierePLAF.GetTextColor_Label();
        copy0Label.TabStop = false;
        copy1Label.TabStop = false;
        roleLabel.TabStop = false;
        roleLabel.SetLabelFor(roleCombo);
        clientLabel.TabStop = false;
        orgLabel.TabStop = false;
        dateLabel.TabStop = false;
        warehouseLabel.TabStop = false;
        printerLabel.TabStop = false;
        compileDate.TextAlign = ContentAlignment.MiddleRight;
        compileDate.Text = global::Compiere.Adempiere.DATE_VERSION;
        compileDate.ToolTipText = ImplementationVendor;
        //	Java: southPanel.setLayout(southLayout) â€” docking instead (see the type remarks).
        loginTabPane.SelectedIndexChanged += (_, e) => StateChanged(e);

        //	ConnectionTab
        //	Java: connectionPanel.setLayout(connectionLayout).
        //	Java: connectionPanel.setLayout(connectionLayout) â€” the GridBagLayout with the Java coordinates used below.
        connectionPanel.SetLayout(connectionLayout);
        connectionPanel.Dock = DockStyle.Fill;
        //
        titleLabel.TextAlign = ContentAlignment.MiddleCenter;	//	Java: setHorizontalAlignment(CENTER)
        versionLabel.Text = global::Compiere.Adempiere.MAIN_VERSION;
        versionLabel.ToolTipText = ImplementationVersion;
        hostLabel.TextAlign = ContentAlignment.MiddleRight;
        hostLabel.Text = "Host";
        hostLabel.SetLabelFor(hostField);
        AddToGrid(connectionPanel, connectionLayout, hostLabel, 0, 2, 1, 1, new Padding(5, 12, 5, 5));
        AddToGrid(connectionPanel, connectionLayout, hostField, 1, 2, 3, 1, new Padding(5, 0, 5, 12));
        userLabel.TextAlign = ContentAlignment.MiddleRight;
        userLabel.Text = "User";
        userLabel.SetLabelFor(userTextField);
        AddToGrid(connectionPanel, connectionLayout, userLabel, 0, 3, 1, 1, new Padding(5, 12, 5, 5));
        userTextField.Text = "System";	//	default
        AddToGrid(connectionPanel, connectionLayout, userTextField, 1, 3, 3, 1, new Padding(5, 0, 5, 12));
        passwordLabel.TextAlign = ContentAlignment.MiddleRight;
        passwordLabel.Text = "Password";
        passwordLabel.SetLabelFor(passwordField);
        AddToGrid(connectionPanel, connectionLayout, passwordLabel, 0, 4, 1, 1, new Padding(0, 12, 5, 5));
        passwordField.Text = "System";	//	default
        AddToGrid(connectionPanel, connectionLayout, passwordField, 1, 4, 3, 1, new Padding(0, 0, 5, 12));
        languageLabel.TextAlign = ContentAlignment.MiddleRight;
        languageLabel.Text = "Language";
        languageLabel.SetLabelFor(languageCombo);
        languageCombo.SelectedIndexChanged += (_, _) => ActionPerformed(string.Empty, languageCombo);
        //	@Trifon - begin
        AddToGrid(connectionPanel, connectionLayout, languageLabel, 0, 5, 1, 1, new Padding(5, 12, 5, 5));
        AddToGrid(connectionPanel, connectionLayout, languageCombo, 1, 5, 3, 1, new Padding(5, 0, 5, 12));
        //	@Trifon - end
        copy0Label.TextAlign = ContentAlignment.MiddleRight;
        AddToGrid(connectionPanel, connectionLayout, copy0Label, 0, 6, 1, 1, new Padding(5, 5, 5, 5));
        copy1Label.Text = global::Compiere.Adempiere.COPYRIGHT;
        copy1Label.TextAlign = ContentAlignment.MiddleLeft;	//	Java anchors it WEST without filling its cell.
        AddToGrid(connectionPanel, connectionLayout, copy1Label, 1, 6, 2, 1, new Padding(5, 5, 12, 12));
        AddToGrid(connectionPanel, connectionLayout, compileDate, 2, 1, 2, 1, new Padding(2, 0, 0, 12));
        AddToGrid(connectionPanel, connectionLayout, titleLabel, 0, 0, 2, 2, new Padding(12, 12, 5, 5));
        AddToGrid(connectionPanel, connectionLayout, versionLabel, 2, 0, 2, 1, new Padding(12, 5, 0, 12));
        connectionPanel.ResumeLayout(false);

        //	Java: loginTabPane.add(connectionPanel, res.getString("Connection")) â€” JTabbedPane.add is insertTab.
        loginTabPane.InsertTab(s_res.GetString("Connection"), null, connectionPanel, null,
            loginTabPane.TabPages.Count);

        //	DefaultTab
        //	Java: defaultPanel.setLayout(defaultPanelLayout).
        //	Java: defaultPanel.setLayout(defaultPanelLayout) â€” the GridBagLayout with the Java coordinates used below.
        defaultPanel.SetLayout(defaultPanelLayout);
        defaultPanel.Dock = DockStyle.Fill;
        //
        roleLabel.Text = "Role";
        roleLabel.TextAlign = ContentAlignment.MiddleRight;
        roleLabel.SetLabelFor(roleCombo);
        roleCombo.SelectedIndexChanged += (_, _) => ActionPerformed(string.Empty, roleCombo);
        AddToGrid(defaultPanel, defaultPanelLayout, roleLabel, 0, 0, 1, 1, new Padding(12, 12, 5, 5));
        AddToGrid(defaultPanel, defaultPanelLayout, roleCombo, 1, 0, 1, 1, new Padding(12, 0, 5, 12));
        clientLabel.Text = "Client";
        clientLabel.TextAlign = ContentAlignment.MiddleRight;
        clientLabel.SetLabelFor(clientCombo);
        AddToGrid(defaultPanel, defaultPanelLayout, clientLabel, 0, 1, 1, 1, new Padding(5, 12, 5, 5));
        clientCombo.SelectedIndexChanged += (_, _) => ActionPerformed(string.Empty, clientCombo);
        AddToGrid(defaultPanel, defaultPanelLayout, clientCombo, 1, 1, 1, 1, new Padding(5, 0, 5, 12));
        orgLabel.Text = "Organization";
        orgLabel.TextAlign = ContentAlignment.MiddleRight;
        orgLabel.SetLabelFor(orgCombo);
        AddToGrid(defaultPanel, defaultPanelLayout, orgLabel, 0, 2, 1, 1, new Padding(0, 12, 5, 5));
        orgCombo.SelectedIndexChanged += (_, _) => ActionPerformed(string.Empty, orgCombo);
        AddToGrid(defaultPanel, defaultPanelLayout, orgCombo, 1, 2, 1, 1, new Padding(0, 0, 5, 12));
        dateLabel.Text = "Date";
        dateLabel.TextAlign = ContentAlignment.MiddleRight;
        dateLabel.SetLabelFor(dateField);
        AddToGrid(defaultPanel, defaultPanelLayout, dateLabel, 0, 4, 1, 1, new Padding(5, 12, 5, 5));
        AddToGrid(defaultPanel, defaultPanelLayout, dateField, 1, 4, 1, 1, new Padding(5, 0, 5, 12));
        //
        warehouseLabel.Text = "Warehouse";
        warehouseLabel.TextAlign = ContentAlignment.MiddleRight;
        warehouseLabel.SetLabelFor(warehouseCombo);
        printerLabel.Text = "Printer";
        printerLabel.TextAlign = ContentAlignment.MiddleRight;
        printerLabel.SetLabelFor(printerField);

        AddToGrid(defaultPanel, defaultPanelLayout, printerLabel, 0, 5, 1, 1, new Padding(0, 12, 12, 5));
        AddToGrid(defaultPanel, defaultPanelLayout, printerField, 1, 5, 1, 1, new Padding(0, 0, 12, 12));

        AddToGrid(defaultPanel, defaultPanelLayout, warehouseLabel, 0, 3, 1, 1, new Padding(5, 12, 5, 5));
        AddToGrid(defaultPanel, defaultPanelLayout, warehouseCombo, 1, 3, 1, 1, new Padding(5, 0, 5, 12));
        defaultPanel.ResumeLayout(false);
        //
        loginTabPane.InsertTab(s_res.GetString("Defaults"), null, defaultPanel, null, loginTabPane.TabPages.Count);
        //
        //	Java: this.getContentPane().add(mainPanel); mainPanel.add(loginTabPane, BorderLayout.CENTER);
        //	mainPanel.add(southPanel, BorderLayout.SOUTH) â€” the Fill child is added first so the south panel keeps its
        //	edge space (WinForms dock layout order).
        Controls.Add(mainPanel);
        mainPanel.Dock = DockStyle.Fill;
        mainPanel.Controls.Add(loginTabPane);
        loginTabPane.Dock = DockStyle.Fill;
        mainPanel.Name = "loginMainPanel";
        mainPanel.Controls.Add(southPanel);
        southPanel.Dock = DockStyle.Bottom;
        //
        //	Java: southPanel.add(confirmPanel, BorderLayout.NORTH); southPanel.add(statusBar, BorderLayout.SOUTH).
        confirmPanel.Dock = DockStyle.Top;
        southPanel.Controls.Add(confirmPanel);
        statusBar.Dock = DockStyle.Bottom;
        //	Java's pack() has no counterpart: the status line keeps its natural height and the south panel sums both
        //	preferred heights (the port convention for packed dialogs).
        statusBar.Height = 24;
        southPanel.Controls.Add(statusBar);
        southPanel.Height = confirmPanel.Height + statusBar.Height;
        //	helpScollPane.getViewport().add(onlineHelp, null);	//	Java comment, kept as a comment.
        confirmPanel.AddActionListener(ActionPerformed);
        //	The ported ConfirmPanel registers the listener but does not wire its buttons (Java added the listener to every
        //	button), so the OK/Cancel clicks are wired with the Java action commands here.
        confirmPanel.WireButton(confirmPanel.GetOKButton(), ConfirmPanel.A_OK);
        confirmPanel.WireButton(confirmPanel.GetCancelButton(), ConfirmPanel.A_CANCEL);

        //	Java: CButton helpBtn = new CButton(Env.getImageIcon2("Help24")) â€” the port renders the glyph from AIcon.
        var helpBtn = new CButton(AIcon.GetIcon(AIcon.Help, AIcon.LargeIconSize));
        helpBtn.ActionCommand = OnlineLoginHelpCommand;
        helpBtn.Click += (_, _) => ActionPerformed(OnlineLoginHelpCommand, helpBtn);
        helpBtn.ToolTipText = s_res.GetString("Help");
        //	Forgot password
        var resetPasswordBtn = new CButton(AIcon.GetIcon(LockGlyph, AIcon.LargeIconSize));
        resetPasswordBtn.ActionCommand = ResetPasswordCommand;
        resetPasswordBtn.Click += (_, _) => ActionPerformed(ResetPasswordCommand, resetPasswordBtn);

        confirmPanel.AddComponent(helpBtn);
        confirmPanel.AddComponent(resetPasswordBtn);

        statusBar.SetStatusDB((string?)null);
        //	The Java caller showed the packed dialog with AdempierePLAF.showCenterScreen; a WinForms caller shows it
        //	directly, so the dialog positions itself. A JDialog has no maximize/minimize buttons, which the fixed-dialog
        //	border reproduces (WinForms' counterpart of the Swing dialog decoration).
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        //	Java's pack(): the dialog takes the preferred size of its content. The port had a hard-coded 560x470, which left ~100 px of
        //	empty space under the connection grid (measured: tab page 552x375 for a 552x275 grid). The content size is now derived from the
        //	two tab layouts: the tab strip (29) and the tab page border (8), plus the south panel (ConfirmPanel + StatusBar).
        var tabContent = connectionPanel.GetPreferredSize(Size.Empty);
        var defaultContent = defaultPanel.GetPreferredSize(Size.Empty);
        //	only its current width, so the title label width is the floor.
        var contentWidth = Math.Max(Math.Max(tabContent.Width, defaultContent.Width) + 16,
            TextRenderer.MeasureText(titleLabel.Text, titleLabel.Font).Width + 36);	//	title text + insets
        var contentHeight = Math.Max(tabContent.Height, defaultContent.Height) + 37;	//	tab strip + page insets
        //	User request: a wider login dialog (the packed width was cramped at ~386 px); the height still follows the content.
        var preferredWidth = Math.Max(Math.Max(contentWidth, 520), confirmPanel.MinimumSize.Width + 10);
        ClientSize = new Size(preferredWidth, contentHeight + southPanel.Height);
    }    //	jbInit

    /// <summary>
    /// Adds a control at the GridBag coordinates of the Java layout: Java's <c>Insets</c> become
    /// <see cref="Control.Margin"/> and <c>GridBagConstraints.HORIZONTAL</c> becomes <see cref="DockStyle.Fill"/>.
    /// </summary>
    /// <param name="layout">the table layout.</param>
    /// <param name="control">the control.</param>
    /// <param name="column">the grid column (Java <c>gridx</c>).</param>
    /// <param name="row">the grid row (Java <c>gridy</c>).</param>
    /// <param name="columnSpan">the column span (Java <c>gridwidth</c>).</param>
    /// <param name="rowSpan">the row span (Java <c>gridheight</c>).</param>
    /// <param name="insets">the Java insets as a WinForms margin.</param>
    /// <summary>
    /// Adds a control at the GridBag coordinates of the Java layout: Java's <c>Insets</c> become <see cref="Control.Margin"/> and
    /// <c>GridBagConstraints.HORIZONTAL</c> becomes <see cref="DockStyle.Fill"/>.
    /// </summary>
    /// <param name="layout">the table.</param>
    /// <param name="control">the control.</param>
    /// <param name="column">the column (Java <c>gridx</c>).</param>
    /// <param name="row">the row (Java <c>gridy</c>).</param>
    /// <param name="columnSpan">the column span (Java <c>gridwidth</c>).</param>
    /// <param name="rowSpan">the row span (Java <c>gridheight</c>).</param>
    /// <param name="insets">the Java insets as a WinForms margin.</param>
    private void AddToGrid(Compiere.Swing.CPanel parent, Compiere.Swing.Layout.GridBagLayout layout, Control control,
        int column, int row, int columnSpan, int rowSpan, Padding insets)
    {
        //	Java's jbInit: labels EAST/NONE, editors WEST/HORIZONTAL with weightx 1; the title labels are centred in their cell.
        var isTitle = ReferenceEquals(control, titleLabel) || ReferenceEquals(control, versionLabel);
        var isLabel = control is CLabel;
        var constraints = new Compiere.Swing.Layout.GridBagConstraints(column, row, columnSpan, rowSpan,
            isLabel ? 0.0 : 1.0,
            0.0,
            isTitle ? Compiere.Swing.Layout.GridBagConstraints.CENTER
                : isLabel ? Compiere.Swing.Layout.GridBagConstraints.EAST : Compiere.Swing.Layout.GridBagConstraints.WEST,
            isTitle ? Compiere.Swing.Layout.GridBagConstraints.NONE
                : isLabel ? Compiere.Swing.Layout.GridBagConstraints.NONE : Compiere.Swing.Layout.GridBagConstraints.HORIZONTAL,
            insets, 0, 0);
        layout.Add(parent, control, constraints);
    }


    /// <summary>
    /// Sets the initial and Ini parameters and optionally logs in automatically (Java <c>initLogin()</c>).
    /// </summary>
    /// <returns><see langword="true"/> when connected and the parameters were set.</returns>
    public bool InitLogin()
    {
        m_cc = CConnection.Get(null);	//	Java: CConnection.get(Adempiere.getCodeBaseHost())
        hostField.SetValue(m_cc);

        if (Ini.IsPropertyBool(Ini.P_VALIDATE_CONNECTION_ON_STARTUP))
        {
            ValidateConnection();
        }

        //	Application/PWD
        userTextField.Text = Ini.GetProperty(Ini.P_UID);
        if (Ini.IsPropertyBool(Ini.P_STORE_PWD))
        {
            passwordField.Text = Ini.GetProperty(Ini.P_PWD);
        }
        else
        {
            passwordField.Text = "";
        }

        //
        languageCombo.SetSelectedItem(Ini.GetProperty(Ini.P_LANGUAGE));
        //	A WinForms combo only raises SelectedIndexChanged when the property names an existing item; Java's
        //	JComboBox.setSelectedItem fires its action for an unknown/empty value too, so the same change is applied here.
        if (languageCombo.SelectedIndex < 0)
        {
            LanguageComboChanged();
        }

        //	AutoLogin - assumes that connection is OK
        if (Ini.IsPropertyBool(Ini.P_A_LOGIN))
        {
            ConnectionOk();
            DefaultsOk();
            if (m_connectionOK)		//	simulate
            {
                m_okPressed = true;
            }

            return m_connectionOK;
        }

        return false;
    }	//	initLogin

    /// <summary>
    /// Window events â€” brings the dialog to the front and focuses the OK button when it opens
    /// (Java <c>processWindowEvent</c>, <c>WINDOW_OPENED</c>); also completes an automatic login that already ran in
    /// <see cref="InitLogin"/> (port-only, see the type remarks).
    /// </summary>
    /// <param name="e">the event.</param>
    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        m_shown = true;

        //	Java's initLogin()/defaultsOK() disposed a dialog that was never shown; a caller that shows the dialog
    //	afterwards (AMenu.InitSystem does) must get the finished result instead of a second, blocking login.
        //	The result itself was already recorded (DialogResult.OK in defaultsOK, DialogResult.Cancel in appExit), so
        //	closing here is enough for a modal caller to return it.
        if (m_completed)
        {
            Close();
            return;
        }

        //	super.processWindowEvent(e) then this.toFront(); confirmPanel.getOKButton().requestFocusInWindow().
        Activate();
        confirmPanel.GetOKButton().Focus();
    }   //  processWindowEvent

    /// <summary>Validates the applications server when it is not embedded (Java <c>validateAppServer()</c>).</summary>
    private void ValidateAppServer()
    {
        var connection = m_cc;
        if (connection is null)
        {
            return;	//	Java dereferenced m_cc here (NullPointerException); the port keeps the guard.
        }

        if (!CConnection.IsServerEmbedded())
        {
            _ = connection.TestAppsServer();
        }
    }

    /// <summary>
    /// Connects the ported database layer to the configured target (Java <c>connectToDatabase()</c>:
    /// <c>DB.setDBTarget(m_cc)</c> + <c>DB.connect()</c>).
    /// </summary>
    private void ConnectToDatabase()
    {
        var connection = m_cc;
        if (connection is null)
        {
            return;	//	Java passed the null target on (NullPointerException); the port keeps the guard.
        }

        //	Check connection â€” DB.setDBTarget(m_cc): the ported DB has one provider instead of a switchable target.
        var builder = new Npgsql.NpgsqlConnectionStringBuilder
        {
            Host = connection.GetDbHost(),
            Port = connection.GetDbPort(),
            Database = connection.GetDbName(),
            Username = connection.GetDbUid(),
            Password = connection.GetDbPwd(),
        };
        DB.SetConnectionProvider(new ConnectionProvider(Npgsql.NpgsqlFactory.Instance, builder.ConnectionString,
            DbProviderKind.PostgreSql));

        //	direct â€” Java: DB.connect(); the connection state is read by DB.isConnected right after this call.
    }

    /// <summary>
    /// Validates the connection: apps server, then a fresh database target (Java <c>validateConnection()</c>).
    /// </summary>
    private void ValidateConnection()
    {
        m_connectionOK = false;
        ValidateAppServer();

        //	make sure connecting to new database â€” Java: DB.closeTarget() has no counterpart in the ported DB (a single
        //	provider is replaced by ConnectToDatabase, which is the same effect as setting the new target).
        ConnectToDatabase();
        //
        hostField.SetDisplay();
    }   //  validateConnection

    /// <summary>
    /// Exit action performed (Java <c>appExit()</c>): the connection is dropped and the dialog disposed.
    /// </summary>
    private void AppExit()
    {
        m_connectionOK = false;
        m_completed = true;
        DialogResult = DialogResult.Cancel;
        if (m_shown)
        {
            Close();	//	Java: dispose() â€” a form shown with ShowDialog is disposed by Close.
        }
    }	//	appExit_actionPerformed

    /// <summary>
    /// Returns whether the login succeeded (Java <c>isConnected()</c>).
    /// </summary>
    /// <returns><see langword="true"/> if connected.</returns>
    public bool IsConnected() => m_connectionOK;	//	isConnected

    /// <summary>
    /// Returns whether the user pressed OK (Java <c>isOKpressed()</c>).
    /// </summary>
    /// <returns><see langword="true"/> if the user pressed the final OK button.</returns>
    public bool IsOKpressed() => m_okPressed;	//	isOKpressed

    /// <summary>
    /// Action event handler (Java <c>actionPerformed(ActionEvent)</c>): keeps Java's dispatch chain â€” the OK/Cancel
    /// commands first, then the controls by source, then the help/reset commands.
    /// </summary>
    /// <param name="actionCommand">the Java action command (empty for a combo selection, which WinForms does not carry).</param>
    /// <param name="source">the control that raised the action, or <see langword="null"/>.</param>
    public void ActionPerformed(string actionCommand, Control? source)
    {
        if (actionCommand == ConfirmPanel.A_OK)
        {
            if (loginTabPane.SelectedIndex == 0)
            {
                ConnectionOk();		//	first ok
                printerField.Refresh();
            }
            else
            {
                Cursor = Cursors.WaitCursor;
                m_okPressed = true;
                // Dispose if OK - teo_sarca [ 1674663 ]
                if (!DefaultsOk())
                {
                    m_okPressed = false;
                }

                Cursor = Cursors.Default;
            }
        }
        else if (actionCommand == ConfirmPanel.A_CANCEL)
        {
            AppExit();
        }
        //
        else if (ReferenceEquals(source, hostField))
        {
            ValidateConnection();
        }
        else if (ReferenceEquals(source, languageCombo))
        {
            LanguageComboChanged();
        }
        //
        else if (ReferenceEquals(source, roleCombo))
        {
            RoleComboChanged();
        }
        else if (ReferenceEquals(source, clientCombo))
        {
            ClientComboChanged();
        }
        else if (ReferenceEquals(source, orgCombo))
        {
            OrgComboChanged();
        }
        else if (string.Equals(actionCommand, OnlineLoginHelpCommand, StringComparison.Ordinal))
        {
            OpenOnlineLoginHelp();
        }
        else if (string.Equals(actionCommand, ResetPasswordCommand, StringComparison.Ordinal))
        {
            if (global::Compiere.Util.Util.IsEmpty(restorePasswordURL))
            {
                var appHost = CConnection.Get().GetAppsHost();
                if (!global::Compiere.Util.Util.IsEmpty(appHost))
                {
                    restorePasswordURL = GetWebServer(appHost);
                }
            }

            if (!global::Compiere.Util.Util.IsEmpty(restorePasswordURL))
            {
                OpenBrowser(restorePasswordURL!);
            }
        }
    }	//	actionPerformed

    /// <summary>
    /// Connection OK pressed (Java <c>connectionOK()</c>): tries to connect, verifies the language, runs the
    /// post-migration work and switches to the Defaults tab.
    /// </summary>
    private void ConnectionOk()
    {
        Log.Info("");
        //
        Cursor = Cursors.WaitCursor;
        confirmPanel.GetOKButton().Enabled = false;

        m_connectionOK = TryConnection();

        if (m_connectionOK)
        {
            //  Verify Language & Load Msg
            var language = Language.GetLoginLanguage();
            //	Java: Env.verifyLanguage(m_ctx, language) â€” falls back to a system/base language when the selected one is
            //	not supported, so the context value below is the verified language.
            Env.VerifyLanguage(m_ctx, language);
            Env.SetContext(m_ctx, Env.LANGUAGE, language.GetAD_Language());
            _ = Msg.GetMsg(m_ctx, "0");

            //	Migration
            var system = MSystem.Get(m_ctx);
            if (system is not null && string.Equals(system.IsJustMigrated, "Y", StringComparison.Ordinal))
            {
                statusBar.SetStatusLine("Running: After Migration ....", true);
                ADialog.Info(m_WindowNo, this, "AfterMigration");
                Thread.Yield();
                _ = AfterMigration();
            }

            //	Set Defaults
            printerField.SetValue(Ini.GetProperty(Ini.P_PRINTER));
            //	Change Tab to Default
            loginTabPane.SelectedIndex = 1;
        }

        confirmPanel.GetOKButton().Enabled = true;
        Cursor = Cursors.Default;
    }	//	connectionOK

    /// <summary>
    /// Change of tab (Java <c>stateChanged(ChangeEvent)</c>): an unchanged user/password keeps the connection, anything
    /// else forces the Connection tab.
    /// </summary>
    /// <param name="e">the event (unused, as Java's ChangeEvent carries the pane itself).</param>
    public void StateChanged(EventArgs e)
    {
        _ = e;
        if (loginTabPane.SelectedIndex == 2)   //  allow access to help
        {
            return;
        }

        if (!(string.Equals(passwordField.Text, m_pwd, StringComparison.Ordinal)
              && string.Equals(userTextField.Text, m_user, StringComparison.Ordinal)))
        {
            m_connectionOK = false;
        }

        //
        if (m_connectionOK)
        {
            statusBar.SetStatusLine(txt_LoggedIn);
        }
        else
        {
            statusBar.SetStatusLine(txt_NotConnected, true);
            loginTabPane.SelectedIndex = 0;
        }

        confirmPanel.GetOKButton().Focus();
    }	//	loginTabPane

    /// <summary>
    /// Defaults OK pressed (Java <c>defaultsOK()</c>): validates the login, loads the preferences, checks the version and
    /// closes the dialog.
    /// </summary>
    /// <returns><see langword="true"/> if ok.</returns>
    private bool DefaultsOk()
    {
        Log.Info("");

        //	Java: KeyNamePair org = (KeyNamePair)orgCombo.getSelectedItem(); if (org == null) return false;
        var org = orgCombo.SelectedItem as KeyNamePair;
        if (org is null)
        {
            return false;
        }

        //	Set Properties
        Ini.SetProperty(Ini.P_CONNECTION, CConnection.Get().ToStringLong());
        Ini.SetProperty(Ini.P_LANGUAGE, languageCombo.SelectedItem as string);

        //	Java dereferences m_login here (NullPointerException when there is no role to select); the port keeps the
        //	same contract because org can only be selected after tryConnection created the login manager.
        var login = m_login!;
        var error = login.ValidateLogin(org);
        if (!string.IsNullOrEmpty(error))
        {
            ADialog.Info(m_WindowNo, this, error);
            AppExit();
            return false;
        }

        //  Load Properties and save Ini values
        statusBar.SetStatusLine("Loading Preferences");
        var msg = login.LoadPreferences(org, warehouseCombo.SelectedItem as KeyNamePair, dateField.GetTimestamp(),
            printerField.GetDisplay());
        if (msg.Length > 0)
        {
            ADialog.Info(m_WindowNo, this, msg);
        }

        //	Check Apps Server - DB Checked in Menu
        _ = CheckVersion();			//	exits if conflict

        //  Close - we are done (Java: this.dispose()).
        if (m_connectionOK)
        {
            m_completed = true;
            DialogResult = DialogResult.OK;
            if (m_shown)
            {
                Close();
            }
        }

        return m_connectionOK;
    }	//	defaultsOK

    /// <summary>
    /// Tries to connect: gets the connection, compares the user info, loads the roles and fills the role combo
    /// (Java <c>tryConnection()</c>).
    /// </summary>
    /// <returns><see langword="true"/> if connected.</returns>
    private bool TryConnection()
    {
        m_user = userTextField.Text;
        m_pwd = passwordField.Text;	//	Java: new String(passwordField.getPassword())

        //	Establish connection
        if (!DB.IsConnected())
        {
            ValidateConnection();
        }

        if (!DB.IsConnected())
        {
            statusBar.SetStatusLine(txt_NoDatabase, true);
            hostField.BackColor = AdempierePLAF.GetFieldBackground_Error();
            return false;
        }

        //	Reference check
        Ini.SetProperty(Ini.P_ADEMPIERESYS,
            string.Equals(CConnection.Get().GetDbUid(), "Reference", StringComparison.OrdinalIgnoreCase));

        //	Reference check
        Ini.SetProperty(Ini.P_LOGMIGRATIONSCRIPT,
            string.Equals(CConnection.Get().GetDbUid(), "Reference", StringComparison.OrdinalIgnoreCase));

        //  Get Roles
        m_login = new Login(m_ctx);
        KeyNamePair[]? roles;
        try
        {
            roles = m_login.GetRoles(m_user, m_pwd);
            if (roles is null || roles.Length == 0)
            {
                statusBar.SetStatusLine(txt_UserPwdError, true);
                userTextField.BackColor = AdempierePLAF.GetFieldBackground_Error();
                passwordField.BackColor = AdempierePLAF.GetFieldBackground_Error();
                return false;
            }
        }
        catch (Exception exception)
        {
            //	Java: e.getCause() instanceof AccessException (java.rmi) â€” the RMI access denial has no .NET
            //	counterpart, so the port matches the .NET access-denied exceptions instead.
            var cause = exception.InnerException ?? exception;
            if (cause is UnauthorizedAccessException or System.Security.SecurityException)
            {
                statusBar.SetStatusLine(txt_UserPwdError, true);
                userTextField.BackColor = AdempierePLAF.GetFieldBackground_Error();
                passwordField.BackColor = AdempierePLAF.GetFieldBackground_Error();
                return false;
            }

            var root = CLogger.GetRootCause(exception);
            Log.Severe(root.Message);
            statusBar.SetStatusLine(root.Message, true);
            return false;
        }

        //	Delete existing role items
        m_comboActive = true;
        if (roleCombo.GetItemCount() > 0)
        {
            roleCombo.RemoveAllItems();
        }

        //  Initial role
        KeyNamePair? iniValue = null;
        var iniDefault = Ini.GetProperty(Ini.P_ROLE);

        //  fill roles
        foreach (var role in roles!)
        {
            roleCombo.AddElement(role);
            if (string.Equals(role.Name, iniDefault, StringComparison.Ordinal))
            {
                iniValue = role;
            }
        }

        if (iniValue is not null)
        {
            roleCombo.SetSelectedItem(iniValue);
        }

        // If we have only one role, we can hide the combobox - metas-2009_0021_AP1_G94
        if (roleCombo.GetItemCount() == 1 && !MSysConfig.GetBooleanValue("ALogin_ShowOneRole", true))
        {
            roleCombo.SelectedIndex = 0;
            roleLabel.Visible = false;
            roleCombo.Visible = false;
        }
        else
        {
            roleLabel.Visible = true;
            roleCombo.Visible = true;
        }

        userTextField.BackColor = AdempierePLAF.GetFieldBackground_Normal();
        passwordField.BackColor = AdempierePLAF.GetFieldBackground_Normal();
        //
        Text = hostField.GetDisplay();
        statusBar.SetStatusLine(txt_LoggedIn);
        m_comboActive = false;
        RoleComboChanged();
        return true;
    }	//	tryConnection

    /// <summary>
    /// Role changed â€” fills the client list (Java <c>roleComboChanged()</c>).
    /// </summary>
    private void RoleComboChanged()
    {
        var role = roleCombo.SelectedItem as KeyNamePair;
        if (role is null || m_comboActive)
        {
            return;
        }

        Log.Config(": " + role);
        m_comboActive = true;
        //
        var clients = m_login!.GetClients(role);
        //  delete existing client/org items
        if (clientCombo.GetItemCount() > 0)
        {
            clientCombo.RemoveAllItems();
        }

        if (orgCombo.GetItemCount() > 0)
        {
            orgCombo.RemoveAllItems();
        }

        //  No Clients
        if (clients is null || clients.Length == 0)
        {
            statusBar.SetStatusLine(txt_RoleError, true);
            m_comboActive = false;
            return;
        }

        //  initial client
        KeyNamePair? iniValue = null;
        var iniDefault = Ini.GetProperty(Ini.P_CLIENT);

        //  fill clients
        foreach (var client in clients)
        {
            clientCombo.AddElement(client);
            if (string.Equals(client.Name, iniDefault, StringComparison.Ordinal))
            {
                iniValue = client;
            }
        }

        //	fini
        if (iniValue is not null)
        {
            clientCombo.SetSelectedItem(iniValue);
        }

        //
        m_comboActive = false;
        ClientComboChanged();
    }	//	roleComboChanged

    /// <summary>
    /// Client changed â€” fills the org and warehouse lists (Java <c>clientComboChanged()</c>).
    /// </summary>
    private void ClientComboChanged()
    {
        var client = clientCombo.SelectedItem as KeyNamePair;
        if (client is null || m_comboActive)
        {
            return;
        }

        Log.Config(": " + client);
        m_comboActive = true;
        // @Trifon - Set Proper "#AD_Client_ID", #AD_User_ID and "#SalesRep_ID"
        // https://sourceforge.net/tracker/?func=detail&aid=2957215&group_id=176962&atid=879332
        Env.SetContext(m_ctx, "#AD_Client_ID", client.Key);

        var login = m_login!;
        var rolesKNPairs = login.GetRoles(userTextField.Text, passwordField.Text);
        if (rolesKNPairs is null || rolesKNPairs.Length == 0)
        {
            //	Java throws here (the exception surfaces through the Swing event dispatch thread); the port keeps the
            //	same contract, and WinForms reports it through Application.ThreadException.
            throw new AdempiereException("@UserPwdError@");
        }

        //
        var orgs = login.GetOrgs(client);
        //  delete existing client items
        if (orgCombo.GetItemCount() > 0)
        {
            orgCombo.RemoveAllItems();
        }

        //  No Orgs
        if (orgs is null || orgs.Length == 0)
        {
            statusBar.SetStatusLine(txt_RoleError, true);
            m_comboActive = false;
            return;
        }

        //  initial client
        KeyNamePair? orgValue = null;
        KeyNamePair? orgValue2 = null;
        var iniDefault = Ini.GetProperty(Ini.P_ORG);

        //  fill orgs
        foreach (var org in orgs)
        {
            orgCombo.AddElement(org);
            if (string.Equals(org.Name, iniDefault, StringComparison.Ordinal))
            {
                orgValue = org;
            }

            if (orgValue2 is null && org.Key != 0)
            {
                orgValue2 = org;	//	first non-0 org
            }
        }

        //	Non-0 Org exists and last login was with 0
        if (orgValue2 is not null && orgValue is not null && orgValue.Key == 0)
        {
            orgValue = orgValue2;
        }

        //	Last Org
        if (orgValue is not null)
        {
            orgCombo.SetSelectedItem(orgValue);
        }
        //	Get first Org
        else
        {
            //	Java: orgValue = (KeyNamePair)orgCombo.getSelectedItem() â€” the value is not read afterwards; only the
            //	selection made by filling the combo matters, which orgComboChanged() below resolves again.
            _ = orgCombo.SelectedItem as KeyNamePair;
        }

        //
        m_comboActive = false;
        OrgComboChanged();
    }	//	clientComboChanged

    /// <summary>
    /// Org changed â€” fills the warehouse list (Java <c>orgComboChanged()</c>).
    /// </summary>
    private void OrgComboChanged()
    {
        var org = orgCombo.SelectedItem as KeyNamePair;
        if (org is null || m_comboActive)
        {
            return;
        }

        Log.Config(": " + org);
        m_comboActive = true;
        //
        var whs = m_login!.GetWarehouses(org);
        //	Delete existing warehouse items
        if (warehouseCombo.GetItemCount() > 0)
        {
            warehouseCombo.RemoveAllItems();
        }

        //  fill warehouses
        if (whs is not null)
        {
            //  initial warehouse
            KeyNamePair? iniValue = null;
            var iniDefault = Ini.GetProperty(Ini.P_WAREHOUSE);
            foreach (var warehouse in whs)
            {
                warehouseCombo.AddElement(warehouse);
                if (string.Equals(warehouse.Name, iniDefault, StringComparison.Ordinal))
                {
                    iniValue = warehouse;
                }
            }

            if (iniValue is not null)
            {
                warehouseCombo.SetSelectedItem(iniValue);
            }
        }

        m_comboActive = false;
    }	//	orgComboChanged

    /// <summary>
    /// Checks the server version (Java <c>checkVersion()</c>); exits the client when the server reports a different
    /// <c>DATE_VERSION</c>.
    /// </summary>
    /// <returns><see langword="true"/> if the version is OK; <see langword="false"/> if it could not be checked or does
    /// not match.</returns>
    private bool CheckVersion()
    {
        var retValue = false;
        try
        {
            var version = AEnv.GetServerVersion();
            if (string.Equals(global::Compiere.Adempiere.DATE_VERSION, version, StringComparison.Ordinal))
            {
                Log.Config("Server = Client - " + version);
                retValue = true;
            }
            else if (version is not null)
            {
                var message = ">>" + Environment.NewLine
                              + s_res.GetString("VersionConflict") + Environment.NewLine
                              + s_res.GetString("VersionInfo") + Environment.NewLine
                              + version + " <> " + global::Compiere.Adempiere.DATE_VERSION + Environment.NewLine
                              + s_res.GetString("PleaseUpgrade") + Environment.NewLine + "<<";
                MessageBox.Show(message,
                    global::Compiere.Adempiere.Name + " - " + s_res.GetString("VersionConflict"),
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                AEnv.Exit(1);
            }
        }
        catch (Exception exception)
        {
            Log.Severe("Contact Server failed - " + exception.GetType() + ": " + exception.Message);
        }

        return retValue;
    }   //  checkVersion

    /**************************************************************************
     *	Language issues
     */
    //	Java keeps these status texts declared here, immediately before languageComboChanged, and assigns them there.
    //	The Java "txt_Connected" field is commented out there; the port keeps the same comment.
    //	private string	//	txt_Connected,
    private string? txt_NotConnected;
    private string? txt_NoDatabase;
    private string? txt_UserPwdError;
    private string? txt_RoleError;
    private string? txt_LoggedIn;

    /// <summary>
    /// Change language (Java <c>languageComboChanged()</c>): sets the login locale and re-labels the whole dialog.
    /// </summary>
    private void LanguageComboChanged()
    {
        var langName = languageCombo.SelectedItem as string;
        var language = Language.GetLanguage(langName);
        Language.SetLoginLanguage(language);
        Env.SetContext(m_ctx, Env.LANGUAGE, language.GetAD_Language());

        //	Locales
        var loc = language.GetLocale();
        CultureInfo.DefaultThreadCurrentCulture = loc;		//	Java: Locale.setDefault(loc)
        CultureInfo.DefaultThreadCurrentUICulture = loc;
        System.Threading.Thread.CurrentThread.CurrentCulture = loc;	//	Java: this.setLocale(loc)
        System.Threading.Thread.CurrentThread.CurrentUICulture = loc;
        //	Java: res = ResourceBundle.getBundle(RESOURCE, loc) â€” only the base bundle is ported, so the bundle is
        //	re-created without the locale (the translated subclasses are a declared gap).
        s_res = LoadResourceBundle();
        //
        Text = s_res.GetString("Login");
        hostLabel.Text = s_res.GetString("Host");
        userLabel.Text = s_res.GetString("User");
        userLabel.ToolTipText = s_res.GetString("EnterUser");
        passwordLabel.Text = s_res.GetString("Password");
        passwordLabel.ToolTipText = s_res.GetString("EnterPassword");
        languageLabel.Text = s_res.GetString("Language");
        languageLabel.ToolTipText = s_res.GetString("SelectLanguage");
        //
        roleLabel.Text = s_res.GetString("Role");
        clientLabel.Text = s_res.GetString("Client");
        orgLabel.Text = s_res.GetString("Organization");
        dateLabel.Text = s_res.GetString("Date");
        warehouseLabel.Text = s_res.GetString("Warehouse");
        printerLabel.Text = s_res.GetString("Printer");
        //	Java: defaultPanel.setToolTipText / connectionPanel.setToolTipText â€” a WinForms Panel has no tooltip text
        //	property (a ToolTip provider would be needed), so the two strings are not stored: a documented gap.
        //
        //	txt_Connected = res.getString("Connected");
        txt_NotConnected = s_res.GetString("NotConnected");
        txt_NoDatabase = s_res.GetString("DatabaseNotFound");
        txt_UserPwdError = s_res.GetString("UserPwdError");
        txt_RoleError = s_res.GetString("RoleNotFound");
        txt_LoggedIn = s_res.GetString("Authorized");
        //
        loginTabPane.SetTitleAt(0, s_res.GetString("Connection"));
        loginTabPane.SetTitleAt(1, s_res.GetString("Defaults"));
        confirmPanel.GetOKButton().ToolTipText = s_res.GetString("Ok");
        confirmPanel.GetCancelButton().ToolTipText = s_res.GetString("Cancel");

        //	DateField with new format
        dateField.SetFormat();
        dateField.SetValue(DateTime.Now);	//	Java: new Timestamp(System.currentTimeMillis())
        //
        if (m_connectionOK)
        {
            Text = hostField.GetDisplay();
            statusBar.SetStatusLine(txt_LoggedIn);
        }
        else
        {
            Text = s_res.GetString("Login");
            statusBar.SetStatusLine(txt_NotConnected, true);
        }
    }   //	languageCombo_actionPerformed

    /// <summary>
    /// Post-migration work of the Java <c>DB.afterMigration(ctx)</c>, implemented locally because that method is not
    /// ported: rebuilds the role access records, runs the release migration data, maintains the languages, validates the
    /// sequences, checks the costing setup and clears <c>AD_System.IsJustMigrated</c>.
    /// </summary>
    /// <returns><see langword="false"/> when no post-upgrade work was needed, otherwise the result of saving the system
    /// record (Java's <c>system.save()</c>).</returns>
    private bool AfterMigration()
    {
        //	UPDATE AD_System SET IsJustMigrated='Y'
        var system = MSystem.Get(m_ctx);
        if (system is null || !string.Equals(system.IsJustMigrated, "Y", StringComparison.Ordinal))
        {
            return false;
        }

        //	Role update
        Log.Info("Role");
        try
        {
            foreach (var role in new Query(m_ctx, MRole.Table_Name, null, null).List<MRole>())
            {
                _ = role.UpdateAccessRecords();
            }
        }
        catch (Exception exception)
        {
            Log.Log(LogLevel.Severe, "(1)", exception);
        }

        //	Release Specific stuff & Print Format
        try
        {
            _ = new MigrateData();
        }
        catch (Exception exception)
        {
            Log.Log(LogLevel.Severe, "Data", exception);
        }

        //	Language check
        Log.Info("Language");
        MLanguage.Maintain(m_ctx);

        //	Sequence check
        Log.Info("Sequence");
        SequenceCheck.Validate(m_ctx);

        //	Costing Setup
        Log.Info("Costing");
        foreach (var acctSchema in MAcctSchema.GetClientAcctSchema(m_ctx, 0))
        {
            acctSchema.CheckCosting();
            acctSchema.SaveEx();
        }

        //	Reset Flag
        system.IsJustMigrated = "N";
        return system.Save();
    }	//	afterMigration

    /// <summary>
    /// Opens the online-login help page in the default browser (Java <c>OnlineHelp.openInDefaultBrowser()</c>, which is
    /// <c>Env.startBrowser(BASE_URL)</c>; neither <c>OnlineHelp</c> nor <c>Env.startBrowser</c> is ported).
    /// </summary>
    private static void OpenOnlineLoginHelp() => OpenBrowser(OnlineHelpUrl);

    /// <summary>
    /// Opens a URL with the shell's default browser (the substitute for the unported <c>Env.startBrowser</c>).
    /// </summary>
    /// <param name="url">the URL.</param>
    private static void OpenBrowser(string url)
    {
        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch (Exception exception)
        {
            Log.Warning("Cannot open browser " + url + " - " + exception.Message);
        }
    }

    /// <summary>Product URL (Java <c>Adempiere.getURL()</c>: <c>"http://" + URL</c>).</summary>
    /// <returns>the URL.</returns>
    private static string GetUrl() => "http://" + ProductUrl;

    /// <summary>Product sub-title (Java <c>Adempiere.getSubtitle()</c>).</summary>
    /// <returns>the sub-title.</returns>
    private static string GetSubtitle() => SubTitle;

    /// <summary>Password-restore page on an applications host (Java <c>Adempiere.getWebServer(String)</c>).</summary>
    /// <param name="hostName">the applications host.</param>
    /// <returns>the URL.</returns>
    private static string GetWebServer(string hostName) => "http://" + hostName + RestorePasswordPath;

    /// <summary>
    /// The 16Ã—16 application image (Java <c>Adempiere.getImage16()</c>): the port's single logo icon, see
    /// <see cref="EnvImages.WindowIcon"/>.
    /// </summary>
    /// <returns>the image.</returns>
    private static Icon GetImage16() => EnvImages.WindowIcon();

    /// <summary>
    /// The title logo (Java <c>Adempiere.getImageIconLogo()</c>, <c>images/AD10030.png</c>): the port ships no image set,
    /// so the same logo used as the window icon is rendered to a bitmap (the substitution <see cref="EnvImages"/>
    /// documents).
    /// </summary>
    /// <returns>the image.</returns>
    private static Image GetImageIconLogo() => Compiere.Apps.EnvImages.LogoImage() ?? EnvImages.WindowIcon().ToBitmap();

    /// <summary>Implementation version (Java <c>Adempiere.getImplementationVersion()</c>, lazily read from the package
    /// metadata).</summary>
    private static string ImplementationVersion
    {
        get
        {
            SetPackageInfo();
            return s_implementationVersion ?? "ADempiere";
        }
    }

    /// <summary>Implementation vendor (Java <c>Adempiere.getImplementationVendor()</c>).</summary>
    private static string ImplementationVendor
    {
        get
        {
            SetPackageInfo();
            return s_implementationVendor ?? "Supported by ADempiere community";
        }
    }

    /// <summary>Implementation version (Java <c>Adempiere.s_ImplementationVersion</c>).</summary>
    private static string? s_implementationVersion;

    /// <summary>Implementation vendor (Java <c>Adempiere.s_ImplementationVendor</c>).</summary>
    private static string? s_implementationVendor;

    /// <summary>
    /// Reads the package information (Java <c>Adempiere.setPackageInfo()</c>): the assembly's informational version and
    /// company replace the jar manifest entries.
    /// </summary>
    private static void SetPackageInfo()
    {
        if (s_implementationVersion is not null && s_implementationVendor is not null)
        {
            return;
        }

        var assembly = typeof(ALogin).Assembly;
        s_implementationVendor = assembly
            .GetCustomAttributes(typeof(System.Reflection.AssemblyCompanyAttribute), inherit: false)
            .OfType<System.Reflection.AssemblyCompanyAttribute>()
            .FirstOrDefault()?.Company;
        s_implementationVersion = assembly
            .GetCustomAttributes(typeof(System.Reflection.AssemblyInformationalVersionAttribute), inherit: false)
            .OfType<System.Reflection.AssemblyInformationalVersionAttribute>()
            .FirstOrDefault()?.InformationalVersion;
        if (string.IsNullOrEmpty(s_implementationVendor))
        {
            s_implementationVendor = "Supported by ADempiere community";
            s_implementationVersion = "ADempiere";
        }
    }	//	setPackageInfo
}	//	ALogin

/// <summary>Combo-box helpers for the ported <see cref="KeyNamePair"/> items.</summary>
/// <remarks>Kept from the earlier revision of the port: <see cref="ALogin"/> itself selects by the pair instance (as Java
/// does), but the extension is the established accessor for callers that only have the control.</remarks>
internal static class ComboBoxExtensions
{
    /// <summary>Returns the selected <see cref="KeyNamePair"/>, or <see langword="null"/>.</summary>
    /// <param name="combo">the combo box.</param>
    /// <returns>the selected pair.</returns>
    public static KeyNamePair? GetSelectedKeyNamePair(this ComboBox combo) => combo.SelectedItem as KeyNamePair;
}