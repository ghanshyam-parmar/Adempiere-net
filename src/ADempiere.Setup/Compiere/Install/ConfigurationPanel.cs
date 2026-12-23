using Compiere.Apps;
using Compiere.Swing;
using Compiere.Swing.Layout;
using Compiere.Util;

namespace Compiere.Install;

/// <summary>
/// The Adempiere .NET server-setup settings panel: the grid of .NET runtime, ADempiere, ASP.NET application-server,
/// database and mail settings with a per-field OK check box, the Test/Save/Help buttons and the background test/save
/// pipeline.
/// </summary>
/// <remarks>
/// <para>This panel is the .NET retarget of the Java installer panel: the build needs no Java runtime and no J2EE
/// application server — the server side is ASP.NET self-hosted on Kestrel. The layout therefore deviates from the Java
/// panel in exactly two sections:</para>
/// <list type="bullet">
/// <item><b>.NET runtime</b> — the two rows of the Java runtime (home field with its browse button, plus the VM vendor
/// combo) become one row: the <c>.NET Root</c> label, the text field <see cref="fDotNetRoot"/>, the
/// <see cref="okDotNet"/> check box and the folder browse button <see cref="buttonDotNetDir"/>. A vendor combo is not
/// needed because there is exactly one runtime.</item>
/// <item><b>Application server</b> — the host <see cref="fAppsServer"/> and the type <see cref="fAppsType"/> (whose only
/// item is <c>aspnet</c>, i.e. Kestrel) stay. The application folder is <see cref="fAppsDir"/> with the browse button
/// <see cref="buttonAppsDir"/> and the check box <see cref="okAppsDir"/>; the HTTP and HTTPS (SSL) ports are the new
/// <see cref="fHttpPort"/> (default <c>8080</c>) and <see cref="fHttpsPort"/> (default <c>8443</c>) text fields.
/// Because Kestrel is self-hosted, the source panel's separate deployment and port rows no longer exist; the
/// deployment is the native <see cref="Deployment.Run"/> step that <see cref="Save"/> invokes.</item>
/// </list>
/// <para>The ADempiere home, key store, database and mail rows, the per-field OK check boxes, the Test/Save/Help buttons
/// and the background test/save pipeline are unchanged. <see cref="ConfigurationData"/> reads the same <see cref="Res"/>
/// bundle.</para>
/// <para><b>Documented substitutions of the port:</b></para>
/// <list type="bullet">
/// <item>Ported panel controls: <see cref="CPanel"/>, <see cref="CLabel"/> (the status bar is taken as a
/// <see cref="Label"/> so a <see cref="CLabel"/> or a plain <see cref="Label"/> can be passed),
/// <see cref="CTextField"/>, <see cref="CPassword"/>, <see cref="CCheckBox"/>, <see cref="CComboBox"/>,
/// <see cref="CButton"/>.</item>
/// <item><see cref="Compiere.Swing.Layout.GridBagLayout"/>/<see cref="GridBagConstraints"/> are used literally: every
/// <c>add(component, new GridBagConstraints(...))</c> keeps the identical gridx/gridy/gridwidth/gridheight,
/// weightx/weighty, anchor, fill, insets and ipadx/ipady (the private <see cref="Add"/> forwards to
/// <see cref="Compiere.Swing.Layout.GridBagLayout.Add(Control, Control, GridBagConstraints)"/>). The source
/// <c>Insets</c> become <see cref="Padding"/>.</item>
/// <item>A separator control is replaced by the port-only nested <see cref="SeparatorLine"/>: a non-focusable
/// <see cref="Control"/> that paints a two-pixel line and reports that height as its preferred size.</item>
/// <item>A titled border becomes the ported <see cref="TitledBorder"/>; its
/// <see cref="TitledBorder.GetTitleColor"/> returns <see langword="null"/> (no UIManager in the port), so
/// <see cref="GetSectionColor"/> substitutes the port's label text colour
/// (<c>AdempierePLAF.GetTextColor_Label()</c>) for the section headings.</item>
/// <item><c>Font.deriveFont(Font.BOLD)</c> → <c>new Font(label.Font, FontStyle.Bold)</c>.</item>
/// <item><c>setPreferredSize</c> has no setter in WinForms (a <see cref="Control"/>'s preferred size is read-only), so
/// the combo-box preferred-size calls become <see cref="Control.MinimumSize"/> with the source control's preferred
/// width (<see cref="MatchPreferredWidth"/>); the port style for this call is documented in <c>VBOMDrop</c>.</item>
/// <item><c>setMargin(Insets)</c> → <see cref="Control.Padding"/>. <c>setOpaque(false)</c> on the filler panel is
/// unnecessary because a ported <see cref="CPanel"/> already starts transparent, so only <c>setBorder(null)</c> →
/// <see cref="CPanel.SetBorder"/> remains.</item>
/// <item>The directory-only file chooser (<c>OPEN_DIALOG</c>/<c>DIRECTORIES_ONLY</c>, single selection) →
/// <see cref="FolderBrowserDialog"/>; the field text is the initial directory and the selected absolute path replaces it
/// (<see cref="SetPath"/>). The chooser title is not set because the installer never sets a tooltip on the path fields
/// and the ported <see cref="CTextField"/> has no tooltip property.</item>
/// <item>The anonymous <c>SwingWorker</c> → the ported <see cref="SwingWorker"/> as the nested
/// <see cref="TestWorker"/> class (<c>construct()</c> → <see cref="TestWorker.Construct"/>, <c>finished()</c> →
/// <see cref="TestWorker.Finished"/>). The source worker touched the cursor and the buttons directly from the worker
/// thread; WinForms raises <see cref="InvalidOperationException"/> for cross-thread control access, so the same
/// mutations go through <see cref="UpdateUi"/>, which keeps the order and effect.</item>
/// <item><c>System.exit</c> → <see cref="Application.Exit()"/>; the window-ancestor lookup →
/// <see cref="Control.FindForm"/>; the owning form's <c>Dispose()</c> is used instead of <c>dispose()</c>;
/// <c>setCursor</c> → <see cref="Cursor"/>.</item>
/// <item>A confirmation dialog → <see cref="MessageBox"/>: the OK-only box and the message type as the icon
/// (<see cref="MessageBoxIcon.Error"/>/<see cref="MessageBoxIcon.Information"/>), the owning form as the dialog
/// parent.</item>
/// <item>The in-process Ant <c>setup</c> target has no .NET counterpart: it deployed the application server, packaged
/// the web application and imported the database. The self-hosted ASP.NET build has no application server to deploy, so
/// <see cref="Save"/> runs the native <see cref="Deployment.Run"/> step (documented in that class): property files
/// verified/written and, only when the environment file enables it, the database imported with <c>psql</c>.</item>
/// <item>The translation bundle is exposed as the static <see cref="Res"/> property because
/// <see cref="ConfigurationData"/> reads the same bundle.</item>
/// <item>An action listener → <see cref="ActionPerformed(Control?)"/>; the dispatch chain compares the event source by
/// reference, so the port uses <see cref="object.ReferenceEquals(object, object)"/>. The combo boxes are wired to
/// <see cref="ComboBox.SelectedIndexChanged"/>; unlike a Swing model replacement, WinForms item re-binding also raises
/// that event, so a model reload can call the handler (documented, harmless:
/// <c>ConfigurationData.initDatabase</c> sets the database name itself right after).</item>
/// <item><c>signalOK</c>/<c>setStatusBar</c> are called by <see cref="ConfigurationData"/> from the test worker thread;
/// WinForms forbids cross-thread control access, so both are marshalled with <see cref="UpdateUi"/> (same order and
/// effect).</item>
/// <item><see cref="CCheckBox"/> has no <c>setSelected</c> in the port (it exposes <see cref="CheckBox.Checked"/>), so
/// <see cref="SignalOK"/> sets <c>Checked</c>. <see cref="CheckBox"/> has no tooltip property either (WinForms needs a
/// <see cref="ToolTip"/> provider), so a per-check-box error tooltip is stored through the port's
/// <see cref="ClientProperties"/> under the property name <c>ToolTipText</c>; <see langword="null"/> removes it.</item>
/// <item>The source icons (<c>openFile.gif</c>, <c>images/Save16.gif</c>, <c>images/Help16.gif</c>): the port's glyph
/// renderer is <c>internal</c> to the client assembly, so the setup exe cannot use it. The browse buttons are labelled
/// with the Windows ellipsis <c>"..."</c> and the help button with the base bundle's <c>"Help"</c> text; the Save button
/// keeps the <c>"Save"</c> text.</item>
/// <item><c>serialVersionUID</c> → <see cref="SerialVersionUid"/> (kept as a constant, as in the other ports).</item>
/// </list>
/// <para><b>Known deviation inside the worker error path:</b> the source <c>m_errorString += "\n" + ex</c> with a
/// still-null <c>m_errorString</c> prefixes the literal text <c>"null"</c>; <see cref="TestWorker.Construct"/> keeps the
/// same concatenation without that artefact (the intended message starts with the newline), because that prefix is an
/// accident of string concatenation.</para>
/// </remarks>
public class ConfigurationPanel : CPanel
{
    /// <summary>Serial version UID.</summary>
    public const long SerialVersionUid = -5113669370606054608L;

    /// <summary>Creates the panel for a status bar line.</summary>
    /// <param name="statusBar">the status bar label the setup frame adds to its south border.</param>
    public ConfigurationPanel(Label statusBar)
    {
        m_statusBar = statusBar;
        m_data = new ConfigurationData(this);
        try
        {
            JbInit();
        }
        catch (Exception exception)
        {
            //	The original failure behaviour: print the exception and exit.
            Console.Error.WriteLine(exception);
            Application.Exit();
        }
    }	//	ConfigurationPanel

    /// <summary>Error Info.</summary>
    private string? m_errorString;

    /// <summary>Test Success.</summary>
    private volatile bool m_success;

    /// <summary>Sync.</summary>
    private volatile bool m_testing;

    /// <summary>Translation bundle (shared with <c>ConfigurationData.save</c>).</summary>
    public static SetupRes Res { get; } = new();

    /// <summary>Status Bar.</summary>
    private readonly Label m_statusBar;

    /// <summary>Configuration Data.</summary>
    private readonly ConfigurationData m_data;

    /// <summary>
    /// Text of the browse buttons: the source used an icon only, which the setup assembly cannot render (the port's glyph
    /// renderer is internal to the client assembly), so the Windows browse-button text is used instead.
    /// </summary>
    private const string BrowseText = "...";

    /// <summary>Property key of the check-box tooltip, kept in <see cref="ClientProperties"/> (port-only storage).</summary>
    private const string ToolTipTextKey = "ToolTipText";

    //	-------------	Static UI
    /// <summary>The GridBag layout.</summary>
    private readonly Compiere.Swing.Layout.GridBagLayout gridBagLayout = new();

    /// <summary>Field length in columns.</summary>
    private const int FIELDLENGTH = 15;

    //	.NET runtime
    /// <summary>.NET root label.</summary>
    private readonly CLabel lDotNetRoot = new();

    /// <summary>.NET root field.</summary>
    internal readonly CTextField fDotNetRoot = new(FIELDLENGTH);

    /// <summary>.NET root check box.</summary>
    internal readonly CCheckBox okDotNet = new();

    /// <summary>.NET root browse button (icon-only in the source).</summary>
    internal readonly CButton buttonDotNetDir = new(BrowseText);

    //	Adempiere - KeyStore
    /// <summary>ADempiere home label.</summary>
    private readonly CLabel lAdempiereHome = new();

    /// <summary>ADempiere home field.</summary>
    internal readonly CTextField fAdempiereHome = new(FIELDLENGTH);

    /// <summary>ADempiere home check box.</summary>
    internal readonly CCheckBox okAdempiereHome = new();

    /// <summary>ADempiere home browse button (icon-only in the source).</summary>
    internal readonly CButton bAdempiereHome = new(BrowseText);

    /// <summary>Key store label.</summary>
    private readonly CLabel lKeyStore = new();

    /// <summary>Key store password.</summary>
    internal readonly CPassword fKeyStore = new();

    /// <summary>Key store check box.</summary>
    internal readonly CCheckBox okKeyStore = new();

    //	Application Server  - Type
    /// <summary>Application-server label.</summary>
    internal readonly CLabel lAppsServer = new();

    /// <summary>Application-server host field.</summary>
    internal readonly CTextField fAppsServer = new(FIELDLENGTH);

    /// <summary>Application-server check box.</summary>
    internal readonly CCheckBox okAppsServer = new();

    /// <summary>Application-server type label.</summary>
    private readonly CLabel lAppsType = new();

    /// <summary>
    /// Application-server type combo, seeded with <c>ConfigurationData.APPS_TYPE</c>, whose only item is <c>aspnet</c>
    /// (the Kestrel/ASP.NET host of this build).
    /// </summary>
    internal readonly CComboBox fAppsType = new(ConfigurationData.APPS_TYPE);

    //	Application Server Folder
    /// <summary>Application folder label.</summary>
    private readonly CLabel lAppsDir = new();

    /// <summary>Application folder field (the published ASP.NET application folder).</summary>
    internal readonly CTextField fAppsDir = new(FIELDLENGTH);

    /// <summary>Application folder check box.</summary>
    internal readonly CCheckBox okAppsDir = new();

    /// <summary>Application folder browse button (icon-only in the source).</summary>
    internal readonly CButton buttonAppsDir = new(BrowseText);

    //	ASP.NET (Kestrel) Ports
    /// <summary>HTTP port label.</summary>
    private readonly CLabel lHttpPort = new();

    /// <summary>HTTP port field (default <c>8080</c>).</summary>
    internal readonly CTextField fHttpPort = new(FIELDLENGTH);

    /// <summary>HTTP port check box.</summary>
    internal readonly CCheckBox okHttpPort = new();

    /// <summary>HTTPS (SSL) port label.</summary>
    private readonly CLabel lHttpsPort = new();

    /// <summary>HTTPS (SSL) port field (default <c>8443</c>).</summary>
    internal readonly CTextField fHttpsPort = new(FIELDLENGTH);

    /// <summary>HTTPS (SSL) port check box.</summary>
    internal readonly CCheckBox okHttpsPort = new();

    //	Database
    /// <summary>Database type label.</summary>
    private readonly CLabel lDatabaseType = new();

    /// <summary>Database type combo (seeded with <c>ConfigurationData.DBTYPE</c>).</summary>
    internal readonly CComboBox fDatabaseType = new(ConfigurationData.DBTYPE);

    //
    /// <summary>Database server label.</summary>
    internal readonly CLabel lDatabaseServer = new();

    /// <summary>Database server field.</summary>
    internal readonly CTextField fDatabaseServer = new(FIELDLENGTH);

    /// <summary>Database name label.</summary>
    private readonly CLabel lDatabaseName = new();

    /// <summary>Database name field.</summary>
    internal readonly CTextField fDatabaseName = new(FIELDLENGTH);

    /// <summary>Discovered database label.</summary>
    private readonly CLabel lDatabaseDiscovered = new();

    /// <summary>Discovered database combo.</summary>
    internal readonly CComboBox fDatabaseDiscovered = new();

    /// <summary>Database port label.</summary>
    private readonly CLabel lDatabasePort = new();

    /// <summary>Database port field.</summary>
    internal readonly CTextField fDatabasePort = new(FIELDLENGTH);

    /// <summary>Database system password label.</summary>
    private readonly CLabel lSystemPassword = new();

    /// <summary>Database system password.</summary>
    internal readonly CPassword fSystemPassword = new();

    /// <summary>Database user label.</summary>
    private readonly CLabel lDatabaseUser = new();

    /// <summary>Database user field.</summary>
    internal readonly CTextField fDatabaseUser = new(FIELDLENGTH);

    /// <summary>Database password label.</summary>
    private readonly CLabel lDatabasePassword = new();

    /// <summary>Database password.</summary>
    internal readonly CPassword fDatabasePassword = new();

    /// <summary>Database server check box.</summary>
    internal readonly CCheckBox okDatabaseServer = new();

    /// <summary>Database user check box.</summary>
    internal readonly CCheckBox okDatabaseUser = new();

    /// <summary>Database system password check box.</summary>
    internal readonly CCheckBox okDatabaseSystem = new();

    /// <summary>Database (discovered) check box.</summary>
    internal readonly CCheckBox okDatabaseSQL = new();

    //	Server for Send Mail
    /// <summary>Mail server label.</summary>
    internal readonly CLabel lMailServer = new();

    /// <summary>Mail server field.</summary>
    internal readonly CTextField fMailServer = new(FIELDLENGTH);

    /// <summary>Admin e-mail label.</summary>
    private readonly CLabel lAdminEMail = new();

    /// <summary>Admin e-mail field.</summary>
    internal readonly CTextField fAdminEMail = new(FIELDLENGTH);

    /// <summary>Mail user label.</summary>
    private readonly CLabel lMailUser = new();

    /// <summary>Mail user field.</summary>
    internal readonly CTextField fMailUser = new(FIELDLENGTH);

    /// <summary>Mail password label.</summary>
    private readonly CLabel lMailPassword = new();

    /// <summary>Mail password.</summary>
    internal readonly CPassword fMailPassword = new();

    /// <summary>Mail server check box.</summary>
    internal readonly CCheckBox okMailServer = new();

    /// <summary>Mail user check box.</summary>
    internal readonly CCheckBox okMailUser = new();

    //	FR [ 402 ]
    /// <summary>Mail port label.</summary>
    private readonly CLabel lMailPort = new();

    /// <summary>Mail port field.</summary>
    internal readonly CTextField fMailPort = new(FIELDLENGTH);

    /// <summary>Mail encryption type label.</summary>
    private readonly CLabel lEncryptionType = new();

    /// <summary>Mail encryption type combo (seeded with <c>ConfigurationData.ENCRYPTIONTYPE</c>).</summary>
    internal readonly CComboBox fEncryptionType = new(ConfigurationData.ENCRYPTIONTYPE);

    /// <summary>Mail authentication mechanism label.</summary>
    private readonly CLabel lAuthMechanism = new();

    /// <summary>Mail authentication mechanism combo (seeded with <c>ConfigurationData.AUTHMECHANISMS</c>).</summary>
    internal readonly CComboBox fAuthMechanism = new(ConfigurationData.AUTHMECHANISMS);

    /// <summary>Mail protocol label.</summary>
    private readonly CLabel lMailProtocol = new();

    /// <summary>Mail protocol combo (seeded with <c>ConfigurationData.EMAIL_PROTOCOL</c>).</summary>
    internal readonly CComboBox fMailProtocol = new(ConfigurationData.EMAIL_PROTOCOL);

    //
    /// <summary>Help button (icon-only in the source).</summary>
    private readonly CButton bHelp = new(Res.GetString("Help"));

    /// <summary>Test button.</summary>
    private readonly CButton bTest = new();

    /// <summary>Save button (the text comes from the bundle in <see cref="JbInit"/>).</summary>
    private readonly CButton bSave = new();

    /// <summary>
    /// Static Layout Init: sets every property, adds all controls through the same GridBag coordinates and wires the
    /// listeners.
    /// </summary>
    private void JbInit()
    {
        SetLayout(gridBagLayout);
        Padding bInsets = new(0, 5, 0, 5);
        TitledBorder titledBorder = new("dummy");

        //	.NET runtime
        lDotNetRoot.ToolTipText = Res.GetString("DotNetRootInfo");
        lDotNetRoot.Text = Res.GetString("DotNetRoot");
        fDotNetRoot.Text = ".";
        okDotNet.Enabled = false;
        buttonDotNetDir.Padding = bInsets;
        buttonDotNetDir.ToolTipText = Res.GetString("DotNetRootInfo");

        CLabel sectionLabel = new(".NET");
        sectionLabel.ForeColor = GetSectionColor(titledBorder);
        SeparatorLine separator = new();
        Add(sectionLabel, new GridBagConstraints(0, 0, 7, 1, 0.0, 0.0
            , GridBagConstraints.WEST, GridBagConstraints.NONE, new Padding(15, 5, 0, 10), 0, 0));
        Add(separator, new GridBagConstraints(0, 1, 7, 1, 1.0, 0.0
            , GridBagConstraints.WEST, GridBagConstraints.HORIZONTAL, new Padding(0, 5, 0, 10), 0, 0));

        Add(lDotNetRoot, new GridBagConstraints(0, 2, 1, 1, 0.0, 0.0
            , GridBagConstraints.EAST, GridBagConstraints.NONE, new Padding(5, 5, 2, 5), 0, 0));
        Add(fDotNetRoot, new GridBagConstraints(1, 2, 1, 1, 0.5, 0.0
            , GridBagConstraints.WEST, GridBagConstraints.BOTH, new Padding(5, 5, 5, 0), 0, 0));
        Add(okDotNet, new GridBagConstraints(2, 2, 1, 1, 0.0, 0.0
            , GridBagConstraints.WEST, GridBagConstraints.NONE, new Padding(5, 0, 2, 5), 0, 0));
        Add(buttonDotNetDir, new GridBagConstraints(3, 2, 1, 1, 0.0, 0.0
            , GridBagConstraints.WEST, GridBagConstraints.NONE, new Padding(0, 0, 0, 0), 0, 0));

        //	AdempiereHome - KeyStore
        lAdempiereHome.ToolTipText = Res.GetString("AdempiereHomeInfo");
        lAdempiereHome.Text = Res.GetString("AdempiereHome");
        fAdempiereHome.Text = ".";
        okAdempiereHome.Enabled = false;
        bAdempiereHome.Padding = bInsets;
        bAdempiereHome.ToolTipText = Res.GetString("AdempiereHomeInfo");
        lKeyStore.Text = Res.GetString("KeyStorePassword");
        lKeyStore.ToolTipText = Res.GetString("KeyStorePasswordInfo");
        fKeyStore.Text = "";
        okKeyStore.Enabled = false;

        sectionLabel = new CLabel("Adempiere");
        sectionLabel.ForeColor = GetSectionColor(titledBorder);
        separator = new SeparatorLine();
        Add(sectionLabel, new GridBagConstraints(0, 3, 7, 1, 0.0, 0.0
            , GridBagConstraints.WEST, GridBagConstraints.NONE, new Padding(15, 5, 0, 0), 0, 0));
        Add(separator, new GridBagConstraints(0, 4, 7, 1, 1.0, 0.0
            , GridBagConstraints.WEST, GridBagConstraints.HORIZONTAL, new Padding(0, 5, 0, 10), 0, 0));
        Add(lAdempiereHome, new GridBagConstraints(0, 5, 1, 1, 0.0, 0.0
            , GridBagConstraints.EAST, GridBagConstraints.NONE, new Padding(5, 5, 2, 5), 0, 0));
        Add(fAdempiereHome, new GridBagConstraints(1, 5, 1, 1, 0.5, 0.0
            , GridBagConstraints.WEST, GridBagConstraints.BOTH, new Padding(5, 5, 2, 0), 0, 0));
        Add(okAdempiereHome, new GridBagConstraints(2, 5, 1, 1, 0.0, 0.0
            , GridBagConstraints.WEST, GridBagConstraints.NONE, new Padding(5, 0, 2, 5), 0, 0));
        Add(bAdempiereHome, new GridBagConstraints(3, 5, 1, 1, 0.0, 0.0
            , GridBagConstraints.WEST, GridBagConstraints.NONE, new Padding(0, 0, 0, 0), 0, 0));
        Add(lKeyStore, new GridBagConstraints(4, 5, 1, 1, 0.0, 0.0
            , GridBagConstraints.CENTER, GridBagConstraints.NONE, new Padding(0, 0, 0, 0), 0, 0));
        Add(fKeyStore, new GridBagConstraints(5, 5, 1, 1, 0.0, 0.0
            , GridBagConstraints.WEST, GridBagConstraints.HORIZONTAL, new Padding(5, 5, 2, 0), 0, 0));
        Add(okKeyStore, new GridBagConstraints(6, 5, 1, 1, 0.0, 0.0
            , GridBagConstraints.WEST, GridBagConstraints.NONE, new Padding(5, 5, 2, 5), 0, 0));

        //	Application Server - Type
        lAppsServer.ToolTipText = Res.GetString("AppsServerInfo");
        lAppsServer.Text = Res.GetString("AppsServer");
        lAppsServer.Font = new Font(lAppsServer.Font, FontStyle.Bold);
        fAppsServer.Text = ".";
        okAppsServer.Enabled = false;
        lAppsType.ToolTipText = Res.GetString("AppsTypeInfo");
        lAppsType.Text = Res.GetString("AppsType");
        MatchPreferredWidth(fAppsType, fAppsServer);
        sectionLabel = new CLabel(Res.GetString("AppsServer"));
        sectionLabel.ForeColor = GetSectionColor(titledBorder);
        separator = new SeparatorLine();
        Add(sectionLabel, new GridBagConstraints(0, 6, 6, 1, 0.0, 0.0
            , GridBagConstraints.WEST, GridBagConstraints.NONE, new Padding(15, 5, 0, 0), 0, 0));
        Add(separator, new GridBagConstraints(0, 7, 7, 1, 1.0, 0.0
            , GridBagConstraints.WEST, GridBagConstraints.HORIZONTAL, new Padding(0, 5, 0, 10), 0, 0));
        Add(lAppsServer, new GridBagConstraints(0, 8, 1, 1, 0.0, 0.0
            , GridBagConstraints.EAST, GridBagConstraints.NONE, new Padding(5, 5, 2, 5), 0, 0));
        Add(fAppsServer, new GridBagConstraints(1, 8, 1, 1, 0.5, 0.0
            , GridBagConstraints.WEST, GridBagConstraints.BOTH, new Padding(5, 5, 2, 0), 0, 0));
        Add(okAppsServer, new GridBagConstraints(2, 8, 1, 1, 0.0, 0.0
            , GridBagConstraints.WEST, GridBagConstraints.NONE, new Padding(5, 0, 2, 5), 0, 0));
        Add(lAppsType, new GridBagConstraints(4, 8, 1, 1, 0.0, 0.0
            , GridBagConstraints.EAST, GridBagConstraints.NONE, new Padding(5, 5, 2, 5), 0, 0));
        Add(fAppsType, new GridBagConstraints(5, 8, 1, 1, 0.0, 0.0
            , GridBagConstraints.WEST, GridBagConstraints.HORIZONTAL, new Padding(5, 5, 2, 0), 0, 0));

        //	Application Server Folder
        lAppsDir.ToolTipText = Res.GetString("AppsDirInfo");
        lAppsDir.Text = Res.GetString("AppsDir");
        fAppsDir.Text = ".";
        okAppsDir.Enabled = false;
        buttonAppsDir.Padding = bInsets;
        buttonAppsDir.ToolTipText = Res.GetString("AppsDirInfo");

        Add(lAppsDir, new GridBagConstraints(0, 9, 1, 1, 0.0, 0.0
            , GridBagConstraints.EAST, GridBagConstraints.NONE, new Padding(2, 5, 2, 5), 0, 0));
        Add(fAppsDir, new GridBagConstraints(1, 9, 1, 1, 0.5, 0.0
            , GridBagConstraints.WEST, GridBagConstraints.BOTH, new Padding(2, 5, 2, 0), 0, 0));
        Add(okAppsDir, new GridBagConstraints(2, 9, 1, 1, 0.0, 0.0
            , GridBagConstraints.WEST, GridBagConstraints.NONE, new Padding(2, 0, 2, 5), 0, 0));
        Add(buttonAppsDir, new GridBagConstraints(3, 9, 1, 1, 0.0, 0.0
            , GridBagConstraints.WEST, GridBagConstraints.NONE, new Padding(0, 0, 0, 0), 0, 0));

        //	ASP.NET (Kestrel) Ports
        //	.NET retarget wording: the field is Kestrel's HTTP port (Java's web port was the Tomcat connector).
        lHttpPort.ToolTipText = Res.GetString("HttpPortInfo");
        lHttpPort.Text = Res.GetString("HttpPort");
        fHttpPort.Text = "8080";
        okHttpPort.Enabled = false;
        lHttpsPort.ToolTipText = Res.GetString("SslPortInfo");
        lHttpsPort.Text = Res.GetString("SslPort");
        fHttpsPort.Text = "8443";
        okHttpsPort.Enabled = false;
        Add(lHttpPort, new GridBagConstraints(0, 11, 1, 1, 0.0, 0.0
            , GridBagConstraints.EAST, GridBagConstraints.NONE, new Padding(2, 5, 2, 5), 0, 0));
        Add(fHttpPort, new GridBagConstraints(1, 11, 1, 1, 0.5, 0.0
            , GridBagConstraints.WEST, GridBagConstraints.BOTH, new Padding(2, 5, 2, 0), 0, 0));
        Add(okHttpPort, new GridBagConstraints(2, 11, 1, 1, 0.0, 0.0
            , GridBagConstraints.WEST, GridBagConstraints.NONE, new Padding(2, 0, 2, 5), 0, 0));
        Add(lHttpsPort, new GridBagConstraints(4, 11, 1, 1, 0.0, 0.0
            , GridBagConstraints.EAST, GridBagConstraints.NONE, new Padding(2, 5, 2, 5), 0, 0));
        Add(fHttpsPort, new GridBagConstraints(5, 11, 1, 1, 0.0, 0.0
            , GridBagConstraints.WEST, GridBagConstraints.BOTH, new Padding(2, 5, 2, 0), 0, 0));
        Add(okHttpsPort, new GridBagConstraints(6, 11, 1, 1, 0.0, 0.0
            , GridBagConstraints.WEST, GridBagConstraints.NONE, new Padding(2, 0, 2, 5), 0, 0));

        //	Database Server - Type
        lDatabaseServer.ToolTipText = Res.GetString("DatabaseServerInfo");
        lDatabaseServer.Text = Res.GetString("DatabaseServer");
        lDatabaseServer.Font = new Font(lDatabaseServer.Font, FontStyle.Bold);
        okDatabaseServer.Enabled = false;
        lDatabaseType.ToolTipText = Res.GetString("DatabaseTypeInfo");
        lDatabaseType.Text = Res.GetString("DatabaseType");
        MatchPreferredWidth(fDatabaseType, fDatabaseServer);
        sectionLabel = new CLabel(Res.GetString("DatabaseServer"));
        sectionLabel.ForeColor = GetSectionColor(titledBorder);
        separator = new SeparatorLine();
        Add(sectionLabel, new GridBagConstraints(0, 12, 6, 1, 0.0, 0.0
            , GridBagConstraints.WEST, GridBagConstraints.NONE, new Padding(15, 5, 0, 0), 0, 0));
        Add(separator, new GridBagConstraints(0, 13, 7, 1, 1.0, 0.0
            , GridBagConstraints.WEST, GridBagConstraints.HORIZONTAL, new Padding(0, 5, 0, 10), 0, 0));
        Add(lDatabaseServer, new GridBagConstraints(0, 14, 1, 1, 0.0, 0.0
            , GridBagConstraints.EAST, GridBagConstraints.NONE, new Padding(5, 5, 2, 5), 0, 0));
        Add(fDatabaseServer, new GridBagConstraints(1, 14, 1, 1, 0.5, 0.0
            , GridBagConstraints.WEST, GridBagConstraints.BOTH, new Padding(5, 5, 2, 0), 0, 0));
        Add(okDatabaseServer, new GridBagConstraints(2, 14, 1, 1, 0.0, 0.0
            , GridBagConstraints.WEST, GridBagConstraints.NONE, new Padding(5, 0, 2, 5), 0, 0));
        Add(lDatabaseType, new GridBagConstraints(4, 14, 1, 1, 0.0, 0.0
            , GridBagConstraints.EAST, GridBagConstraints.NONE, new Padding(5, 5, 2, 5), 0, 0));
        Add(fDatabaseType, new GridBagConstraints(5, 14, 1, 1, 0.0, 0.0
            , GridBagConstraints.WEST, GridBagConstraints.HORIZONTAL, new Padding(5, 5, 2, 0), 0, 0));
        //Database/Service Name
        lDatabaseName.ToolTipText = Res.GetString("DatabaseNameInfo");
        lDatabaseName.Text = Res.GetString("DatabaseName");
        fDatabaseName.Text = ".";

        //TNS/Native connection
        lDatabaseDiscovered.ToolTipText = Res.GetString("TNSNameInfo");
        lDatabaseDiscovered.Text = Res.GetString("TNSName");
        fDatabaseDiscovered.SetEditable(true);
        MatchPreferredWidth(fDatabaseDiscovered, fDatabaseName);
        okDatabaseSQL.Enabled = false;
        Add(lDatabaseName, new GridBagConstraints(0, 15, 1, 1, 0.0, 0.0
            , GridBagConstraints.EAST, GridBagConstraints.NONE, new Padding(2, 5, 2, 5), 0, 0));
        Add(fDatabaseName, new GridBagConstraints(1, 15, 1, 1, 0.5, 0.0
            , GridBagConstraints.WEST, GridBagConstraints.BOTH, new Padding(2, 5, 2, 0), 0, 0));
        Add(okDatabaseSQL, new GridBagConstraints(2, 15, 1, 1, 0.0, 0.0
            , GridBagConstraints.WEST, GridBagConstraints.NONE, new Padding(2, 0, 2, 5), 0, 0));
        Add(lDatabaseDiscovered, new GridBagConstraints(4, 15, 1, 1, 0.0, 0.0
            , GridBagConstraints.EAST, GridBagConstraints.NONE, new Padding(2, 0, 2, 5), 0, 0));
        Add(fDatabaseDiscovered, new GridBagConstraints(5, 15, 1, 1, 0.5, 0.0
            , GridBagConstraints.WEST, GridBagConstraints.BOTH, new Padding(2, 5, 2, 0), 0, 0));

        //	Port - System
        lDatabasePort.ToolTipText = Res.GetString("DatabasePortInfo");
        lDatabasePort.Text = Res.GetString("DatabasePort");
        fDatabasePort.Text = ".";
        lSystemPassword.ToolTipText = Res.GetString("SystemPasswordInfo");
        lSystemPassword.Text = Res.GetString("SystemPassword");
        fSystemPassword.Text = ".";
        okDatabaseSystem.Enabled = false;
        Add(lDatabasePort, new GridBagConstraints(0, 16, 1, 1, 0.0, 0.0
            , GridBagConstraints.EAST, GridBagConstraints.NONE, new Padding(2, 5, 2, 5), 0, 0));
        Add(fDatabasePort, new GridBagConstraints(1, 16, 1, 1, 0.5, 0.0
            , GridBagConstraints.WEST, GridBagConstraints.BOTH, new Padding(2, 5, 2, 0), 0, 0));
        Add(lSystemPassword, new GridBagConstraints(4, 16, 1, 1, 0.0, 0.0
            , GridBagConstraints.EAST, GridBagConstraints.NONE, new Padding(2, 5, 2, 5), 0, 0));
        Add(fSystemPassword, new GridBagConstraints(5, 16, 1, 1, 0.5, 0.0
            , GridBagConstraints.WEST, GridBagConstraints.HORIZONTAL, new Padding(2, 5, 2, 0), 0, 0));
        Add(okDatabaseSystem, new GridBagConstraints(6, 16, 1, 1, 0.0, 0.0
            , GridBagConstraints.WEST, GridBagConstraints.NONE, new Padding(2, 0, 2, 5), 0, 0));

        //	User - Password
        lDatabaseUser.ToolTipText = Res.GetString("DatabaseUserInfo");
        lDatabaseUser.Text = Res.GetString("DatabaseUser");
        fDatabaseUser.Text = ".";
        lDatabasePassword.ToolTipText = Res.GetString("DatabasePasswordInfo");
        lDatabasePassword.Text = Res.GetString("DatabasePassword");
        fDatabasePassword.Text = ".";
        okDatabaseUser.Enabled = false;
        Add(lDatabaseUser, new GridBagConstraints(0, 17, 1, 1, 0.0, 0.0
            , GridBagConstraints.EAST, GridBagConstraints.NONE, new Padding(2, 5, 2, 5), 0, 0));
        Add(fDatabaseUser, new GridBagConstraints(1, 17, 1, 1, 0.5, 0.0
            , GridBagConstraints.WEST, GridBagConstraints.BOTH, new Padding(2, 5, 2, 0), 0, 0));
        Add(lDatabasePassword, new GridBagConstraints(4, 17, 1, 1, 0.0, 0.0
            , GridBagConstraints.EAST, GridBagConstraints.NONE, new Padding(2, 5, 2, 5), 0, 0));
        Add(fDatabasePassword, new GridBagConstraints(5, 17, 1, 1, 0.5, 0.0
            , GridBagConstraints.WEST, GridBagConstraints.HORIZONTAL, new Padding(2, 5, 2, 0), 0, 0));
        Add(okDatabaseUser, new GridBagConstraints(6, 17, 1, 1, 0.0, 0.0
            , GridBagConstraints.WEST, GridBagConstraints.NONE, new Padding(2, 0, 2, 5), 0, 0));

        sectionLabel = new CLabel(Res.GetString("MailServer"));
        sectionLabel.ForeColor = GetSectionColor(titledBorder);
        separator = new SeparatorLine();
        Add(sectionLabel, new GridBagConstraints(0, 18, 6, 1, 0.0, 0.0
            , GridBagConstraints.WEST, GridBagConstraints.NONE, new Padding(15, 5, 0, 0), 0, 0));
        Add(separator, new GridBagConstraints(0, 19, 7, 1, 1.0, 0.0
            , GridBagConstraints.WEST, GridBagConstraints.HORIZONTAL, new Padding(0, 5, 0, 10), 0, 0));
        //	Mail Server - Email
        lMailServer.ToolTipText = Res.GetString("MailServerInfo");
        lMailServer.Text = Res.GetString("MailServer");
        lMailServer.Font = new Font(lMailServer.Font, FontStyle.Bold);
        fMailServer.Text = ".";
        lAdminEMail.ToolTipText = Res.GetString("AdminEMailInfo");
        lAdminEMail.Text = Res.GetString("AdminEMail");
        fAdminEMail.Text = ".";
        okMailServer.Enabled = false;
        //	Mail User = Password
        lMailUser.ToolTipText = Res.GetString("MailUserInfo");
        lMailUser.Text = Res.GetString("MailUser");
        fMailUser.Text = ".";
        lMailPassword.ToolTipText = Res.GetString("MailPasswordInfo");
        lMailPassword.Text = Res.GetString("MailPassword");
        fMailPassword.Text = ".";
        //	FR [ 402 ]
        lMailProtocol.ToolTipText = Res.GetString("MailProtocolInfo");
        lMailProtocol.Text = Res.GetString("MailProtocol");
        MatchPreferredWidth(fMailProtocol, fMailProtocol);
        lEncryptionType.ToolTipText = Res.GetString("MailEncryptionTypeInfo");
        lEncryptionType.Text = Res.GetString("MailEncryptionType");
        MatchPreferredWidth(fEncryptionType, fEncryptionType);
        lAuthMechanism.ToolTipText = Res.GetString("MailAuthMechanismInfo");
        lAuthMechanism.Text = Res.GetString("MailAuthMechanism");
        MatchPreferredWidth(fAuthMechanism, fAuthMechanism);
        lMailPort.ToolTipText = Res.GetString("MailPortInfo");
        lMailPort.Text = Res.GetString("MailPort");
        fMailPort.Text = "25";
        okMailUser.Enabled = false;
        Add(lMailServer, new GridBagConstraints(0, 20, 1, 1, 0.0, 0.0
            , GridBagConstraints.EAST, GridBagConstraints.NONE, new Padding(5, 5, 2, 5), 0, 0));
        Add(fMailServer, new GridBagConstraints(1, 20, 1, 1, 0.5, 0.0
            , GridBagConstraints.WEST, GridBagConstraints.HORIZONTAL, new Padding(5, 5, 2, 0), 0, 0));
        Add(lMailPort, new GridBagConstraints(4, 20, 1, 1, 0.0, 0.0
            , GridBagConstraints.EAST, GridBagConstraints.NONE, new Padding(2, 5, 2, 5), 0, 0));
        Add(fMailPort, new GridBagConstraints(5, 20, 1, 1, 0.5, 0.0
            , GridBagConstraints.WEST, GridBagConstraints.HORIZONTAL, new Padding(2, 5, 2, 0), 0, 0));
        Add(okMailServer, new GridBagConstraints(6, 20, 1, 1, 0.0, 0.0
            , GridBagConstraints.WEST, GridBagConstraints.NONE, new Padding(5, 0, 2, 5), 0, 0));
        Add(lMailProtocol, new GridBagConstraints(0, 21, 1, 1, 0.0, 0.0
            , GridBagConstraints.EAST, GridBagConstraints.NONE, new Padding(5, 5, 2, 5), 0, 0));
        Add(fMailProtocol, new GridBagConstraints(1, 21, 1, 1, 0.0, 0.0
            , GridBagConstraints.WEST, GridBagConstraints.HORIZONTAL, new Padding(5, 5, 2, 5), 0, 0));
        Add(lAdminEMail, new GridBagConstraints(4, 21, 1, 1, 0.0, 0.0
            , GridBagConstraints.EAST, GridBagConstraints.NONE, new Padding(5, 5, 2, 5), 0, 0));
        Add(fAdminEMail, new GridBagConstraints(5, 21, 1, 1, 0.5, 0.0
            , GridBagConstraints.WEST, GridBagConstraints.HORIZONTAL, new Padding(5, 5, 2, 0), 0, 0));
        //	FR [ 402 ]
        Add(lEncryptionType, new GridBagConstraints(0, 22, 1, 1, 0.0, 0.0
            , GridBagConstraints.EAST, GridBagConstraints.NONE, new Padding(2, 5, 2, 5), 0, 0));
        Add(fEncryptionType, new GridBagConstraints(1, 22, 1, 1, 0.0, 0.0
            , GridBagConstraints.WEST, GridBagConstraints.HORIZONTAL, new Padding(2, 5, 2, 5), 0, 0));
        Add(lAuthMechanism, new GridBagConstraints(4, 22, 1, 1, 0.0, 0.0
            , GridBagConstraints.EAST, GridBagConstraints.NONE, new Padding(2, 5, 2, 5), 0, 0));
        Add(fAuthMechanism, new GridBagConstraints(5, 22, 1, 1, 0.0, 0.0
            , GridBagConstraints.WEST, GridBagConstraints.HORIZONTAL, new Padding(2, 5, 2, 5), 0, 0));
        //	
        Add(lMailUser, new GridBagConstraints(0, 23, 1, 1, 0.0, 0.0
            , GridBagConstraints.EAST, GridBagConstraints.NONE, new Padding(2, 5, 2, 5), 0, 0));
        Add(fMailUser, new GridBagConstraints(1, 23, 1, 1, 0.5, 0.0
            , GridBagConstraints.WEST, GridBagConstraints.HORIZONTAL, new Padding(2, 5, 2, 0), 0, 0));
        Add(lMailPassword, new GridBagConstraints(4, 23, 1, 1, 0.0, 0.0
            , GridBagConstraints.EAST, GridBagConstraints.NONE, new Padding(2, 5, 2, 5), 0, 0));
        Add(fMailPassword, new GridBagConstraints(5, 23, 1, 1, 0.5, 0.0
            , GridBagConstraints.WEST, GridBagConstraints.HORIZONTAL, new Padding(2, 5, 2, 0), 0, 0));
        Add(okMailUser, new GridBagConstraints(6, 23, 1, 1, 0.0, 0.0
            , GridBagConstraints.WEST, GridBagConstraints.NONE, new Padding(2, 0, 2, 5), 0, 0));

        //grap extra space when window is maximized
        CPanel filler = new();
        //	A ported CPanel starts transparent, so only the border is reset.
        filler.SetBorder(null);
        Add(filler, new GridBagConstraints(0, 24, 1, 1, 0.0, 1.0
            , GridBagConstraints.WEST, GridBagConstraints.VERTICAL, new Padding(0, 0, 0, 0), 0, 0));

        //	End
        bTest.ToolTipText = Res.GetString("TestInfo");
        bTest.Text = Res.GetString("Test");
        bSave.ToolTipText = Res.GetString("SaveInfo");
        bSave.Text = Res.GetString("Save");
        bHelp.ToolTipText = Res.GetString("HelpInfo");
        Add(bTest, new GridBagConstraints(0, 25, 1, 1, 0.0, 0.0
            , GridBagConstraints.WEST, GridBagConstraints.NONE, new Padding(15, 5, 10, 5), 0, 0));
        Add(bHelp, new GridBagConstraints(3, 25, 2, 1, 0.0, 0.0
            , GridBagConstraints.WEST, GridBagConstraints.NONE, new Padding(15, 5, 10, 5), 0, 0));
        Add(bSave, new GridBagConstraints(5, 25, 2, 1, 0.0, 0.0
            , GridBagConstraints.EAST, GridBagConstraints.NONE, new Padding(15, 5, 10, 5), 0, 0));
        //
        bAdempiereHome.Click += (_, _) => ActionPerformed(bAdempiereHome);
        buttonDotNetDir.Click += (_, _) => ActionPerformed(buttonDotNetDir);
        buttonAppsDir.Click += (_, _) => ActionPerformed(buttonAppsDir);
        fAppsType.SelectedIndexChanged += (_, _) => ActionPerformed(fAppsType);
        fDatabaseType.SelectedIndexChanged += (_, _) => ActionPerformed(fDatabaseType);
        fDatabaseDiscovered.SelectedIndexChanged += (_, _) => ActionPerformed(fDatabaseDiscovered);
        bHelp.Click += (_, _) => ActionPerformed(bHelp);
        bTest.Click += (_, _) => ActionPerformed(bTest);
        bSave.Click += (_, _) => ActionPerformed(bSave);
    }	//	jbInit

    /// <summary>
    /// Adds a control with its GridBag constraints: the constraints are registered on the panel's
    /// <see cref="Compiere.Swing.Layout.GridBagLayout"/> and the control is added to the panel.
    /// </summary>
    /// <param name="control">the control.</param>
    /// <param name="constraints">the GridBag constraints, unchanged.</param>
    private void Add(Control control, GridBagConstraints constraints) => gridBagLayout.Add(this, control, constraints);

    /// <summary>
    /// Maps <c>setPreferredSize(source.getPreferredSize())</c> for the combo boxes: a <see cref="Control"/>'s preferred
    /// size is read-only, so the source's preferred width is applied as the minimum width (the port's documented
    /// mapping, as in <c>VBOMDrop</c>).
    /// </summary>
    /// <param name="target">the control whose preferred width is set.</param>
    /// <param name="source">the control whose preferred size is read.</param>
    private static void MatchPreferredWidth(Control target, Control source)
        => target.MinimumSize = new Size(source.PreferredSize.Width, 0);

    /// <summary>
    /// Returns the section-heading colour: the ported <see cref="TitledBorder"/> has no UIManager fallback, so its
    /// <see cref="TitledBorder.GetTitleColor"/> returns <see langword="null"/> and the theme's label colour is used
    /// instead.
    /// </summary>
    /// <param name="titledBorder">the dummy titled border used for the heading colour.</param>
    /// <returns>the colour of the section heading.</returns>
    private static Color GetSectionColor(TitledBorder titledBorder)
        => titledBorder.GetTitleColor() ?? global::Adempiere.Plaf.AdempierePLAF.GetTextColor_Label();

    /// <summary>Dynamic Initial. Called by <c>Setup</c> after it showed the frame.</summary>
    /// <returns><see langword="true"/> if success.</returns>
    public bool DynInit() => m_data.Load();	//	dynInit

    /// <summary>Sets the status bar text. Called by <c>ConfigurationData</c> while testing.</summary>
    /// <param name="text">text.</param>
    internal void SetStatusBar(string text) => UpdateUi(() => m_statusBar.Text = text);	//	setStatusBar

    /// <summary>
    /// Handles the panel actions: keeps the source-comparison dispatch chain and its reference comparisons (the WinForms
    /// events carry no action command).
    /// </summary>
    /// <param name="source">the control that raised the action, or <see langword="null"/>.</param>
    public void ActionPerformed(Control? source)
    {
        if (m_testing)
        {
            return;
        }

        //	TNS Name Changed
        if (ReferenceEquals(source, fDatabaseDiscovered))
        {
            var dbName = fDatabaseDiscovered.SelectedItem as string;
            if (!string.IsNullOrEmpty(dbName))
            {
                fDatabaseName.Text = m_data.ResolveDatabaseName(dbName!);
            }
        }
        //
        else if (ReferenceEquals(source, fAppsType))
        {
            m_data.InitAppsServer();
        }
        else if (ReferenceEquals(source, fDatabaseType))
        {
            m_data.InitDatabase("");
        }
        //
        else if (ReferenceEquals(source, buttonDotNetDir))
        {
            SetPath(fDotNetRoot);
        }
        else if (ReferenceEquals(source, bAdempiereHome))
        {
            SetPath(fAdempiereHome);
        }
        else if (ReferenceEquals(source, buttonAppsDir))
        {
            SetPath(fAppsDir);
        }
        else if (ReferenceEquals(source, bHelp))
        {
            _ = new Setup_Help(FindForm());
        }
        else if (ReferenceEquals(source, bTest))
        {
            _ = StartTest(false);
        }
        else if (ReferenceEquals(source, bSave))
        {
            _ = StartTest(true);
        }
    }	//	actionPerformed

    /// <summary>
    /// Set Path in Field: the directory-only folder chooser; the field text is the initial directory and the chosen
    /// absolute path replaces the field text (the chooser title stays unset because the installer never sets a path
    /// tooltip).
    /// </summary>
    /// <param name="field">field to set Path.</param>
    private void SetPath(CTextField field)
    {
        using var fc = new FolderBrowserDialog
        {
            ShowNewFolderButton = true,
        };
        //	The field text is the chooser's current directory.
        var current = field.Text;
        if (!string.IsNullOrEmpty(current) && Directory.Exists(current))
        {
            fc.SelectedPath = Path.GetFullPath(current);
        }

        //	The OK result replaces the field text with the chosen folder.
        if (fc.ShowDialog(this) == DialogResult.OK)
        {
            field.Text = fc.SelectedPath;
        }
    }	//	setPath

    /// <summary>
    /// Start Test Async: creates the worker, starts it and returns it.
    /// </summary>
    /// <param name="saveIt">save.</param>
    /// <returns>the started worker.</returns>
    private SwingWorker StartTest(bool saveIt)
    {
        SwingWorker worker = new TestWorker(this, saveIt);
        worker.Start();
        return worker;
    }	//	startIt

    /// <summary>
    /// Test it. Runs on the worker thread, so the two button updates are marshalled to the UI thread in order.
    /// </summary>
    private void Test()
    {
        UpdateUi(() => bSave.Enabled = false);
        if (!m_data.Test())
        {
            return;
        }

        //
        UpdateUi(() => m_statusBar.Text = Res.GetString("Ok"));
        UpdateUi(() => bSave.Enabled = true);
        m_errorString = null;
    }	//	test

    /// <summary>
    /// UI Signal OK: marks one field as tested, colours its check box and accumulates the error text. Called by
    /// <c>ConfigurationData</c>.
    /// </summary>
    /// <param name="cb">check box.</param>
    /// <param name="resString">resource string key.</param>
    /// <param name="pass">true if test passed.</param>
    /// <param name="critical">true if critical.</param>
    /// <param name="errorMsg">error Message.</param>
    internal void SignalOK(CCheckBox cb, string resString, bool pass, bool critical, string? errorMsg)
        => UpdateUi(() => ApplySignalOK(cb, resString, pass, critical, errorMsg));

    /// <summary>
    /// The body of <see cref="SignalOK"/>, run on the UI thread by <see cref="SignalOK"/>.
    /// </summary>
    /// <param name="cb">check box.</param>
    /// <param name="resString">resource string key.</param>
    /// <param name="pass">true if test passed.</param>
    /// <param name="critical">true if critical.</param>
    /// <param name="errorMsg">error Message.</param>
    private void ApplySignalOK(CCheckBox cb, string resString, bool pass, bool critical, string? errorMsg)
    {
        m_errorString = Res.GetString(resString);
        //	The ported CCheckBox exposes Checked.
        cb.Checked = pass;
        if (pass)
        {
            //	A CheckBox has no tooltip property, so it is stored keyed (null removes it).
            ClientProperties.Put(cb, ToolTipTextKey, null);
        }
        else
        {
            ClientProperties.Put(cb, ToolTipTextKey, errorMsg);
            m_errorString += " \n(" + errorMsg + ")";
        }

        cb.BackColor = !pass && critical ? Color.Red : Color.Green;
    }	//	setOK

    /// <summary>
    /// Save Settings. Called from <see cref="TestWorker.Finished"/>.
    /// </summary>
    /// <remarks>
    /// The source panel ended by running the Ant <c>setup</c> target in-process, disposing the frame and calling
    /// <c>System.exit(0)</c>; the port runs the native <see cref="Deployment.Run"/> replacement (the self-hosted ASP.NET
    /// build has no application server to deploy), disposes the owning form and exits the application.
    /// </remarks>
    private void Save()
    {
        if (!m_success)
        {
            return;
        }

        bSave.Enabled = false;
        bTest.Enabled = false;
        Cursor = Cursors.WaitCursor;

        if (!m_data.Save())
        {
            return;
        }

        //	Final Info
        ShowMessage(Res.GetString("EnvironmentSaved"), Res.GetString("AdempiereServerSetup"), MessageBoxIcon.Information);

        //	Run the native deployment step
        try
        {
            CLogger.Get().Info("Starting Deployment ... ");
            _ = Deployment.Run(m_data, m_data.GetAdempiereHome() ?? Environment.CurrentDirectory);
        }
        catch (Exception exception)
        {
            CLogger.Get().Log(LogLevel.Severe, "deployment", exception);
        }

        //	To be sure
        FindForm()?.Dispose();
        Application.Exit();		//	remains active when License Dialog called
        //
    }	//	save

    /// <summary>
    /// Runs a control mutation on the UI thread (port-only): WinForms forbids cross-thread control access, which the
    /// source worker ignored.
    /// </summary>
    /// <param name="action">the mutation.</param>
    private void UpdateUi(Action action)
    {
        if (!IsHandleCreated)
        {
            action();
            return;
        }

        if (InvokeRequired)
        {
            Invoke(action);
            return;
        }

        action();
    }

    /// <summary>
    /// Shows a message box over the owning form (the source used a confirmation dialog with the OK-only option).
    /// </summary>
    /// <param name="text">the message.</param>
    /// <param name="caption">the title.</param>
    /// <param name="icon">the message icon.</param>
    private void ShowMessage(string text, string caption, MessageBoxIcon icon)
    {
        var owner = FindForm();
        if (owner is not null)
        {
            _ = MessageBox.Show(owner, text, caption, MessageBoxButtons.OK, icon);
            return;
        }

        _ = MessageBox.Show(text, caption, MessageBoxButtons.OK, icon);
    }

    /// <summary>
    /// Test worker (the source's anonymous <c>SwingWorker</c> in <c>startTest</c>): runs <see cref="Test"/> on the worker
    /// thread and reports the accumulated error in <see cref="Finished"/>, on the UI thread.
    /// </summary>
    private sealed class TestWorker : SwingWorker
    {
        /// <summary>The owning panel (the source's anonymous class captured <c>ConfigurationPanel.this</c>).</summary>
        private readonly ConfigurationPanel m_panel;

        /// <summary>Whether the settings are saved when the test succeeded.</summary>
        private readonly bool m_saveIt;

        /// <summary>Creates the worker (the source's anonymous class construction).</summary>
        /// <param name="panel">the owning panel.</param>
        /// <param name="saveIt">whether to save after a successful test.</param>
        internal TestWorker(ConfigurationPanel panel, bool saveIt)
        {
            m_panel = panel;
            m_saveIt = saveIt;
        }

        /// <inheritdoc />
        /// <remarks><c>construct()</c>: the test runs on the worker thread; its UI effects are marshalled.</remarks>
        public override object? Construct()
        {
            m_panel.m_testing = true;
            m_panel.UpdateUi(() => m_panel.Cursor = Cursors.WaitCursor);
            m_panel.UpdateUi(() => m_panel.bTest.Enabled = false);
            m_panel.m_success = false;
            m_panel.m_errorString = null;
            try
            {
                m_panel.Test();
            }
            catch (Exception exception)
            {
                //	Original behaviour: print the exception and append it to the error text.
                Console.Error.WriteLine(exception);
                m_panel.m_errorString += "\n" + exception;
            }

            //
            m_panel.UpdateUi(() => m_panel.Cursor = Cursors.Default);
            if (m_panel.m_errorString is null)
            {
                m_panel.m_success = true;
            }

            m_panel.UpdateUi(() => m_panel.bTest.Enabled = true);
            m_panel.m_testing = false;
            //	The worker result is the success flag.
            return m_panel.m_success;
        }

        /// <inheritdoc />
        /// <remarks><c>finished()</c>: report the error, otherwise save when requested.</remarks>
        public override void Finished()
        {
            if (m_panel.m_errorString is not null)
            {
                CLogger.Get().Severe(m_panel.m_errorString);
                m_panel.ShowMessage(m_panel.m_errorString, Res.GetString("ServerError"), MessageBoxIcon.Error);
            }
            else if (m_saveIt)
            {
                m_panel.Save();
            }
        }
    }

    /// <summary>
    /// Substitute for a separator control (port-only): a two-pixel, non-focusable line that reports the line height as
    /// its preferred size so the grid row keeps the separator height.
    /// </summary>
    private sealed class SeparatorLine : Control
    {
        /// <summary>The rendered line thickness in pixels.</summary>
        private const int Thickness = 2;

        /// <summary>Creates the separator line.</summary>
        internal SeparatorLine()
        {
            TabStop = false;
            SetStyle(ControlStyles.Selectable, false);
            BackColor = SystemColors.ControlDark;
            Height = Thickness;
        }

        /// <inheritdoc />
        public override Size GetPreferredSize(Size proposedSize)
        {
            _ = proposedSize;
            return new Size(0, Thickness);
        }
    }
}	//	ConfigurationPanel
