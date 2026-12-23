using System.Globalization;
using Adempiere.Plaf;
using Compiere.Db.Core;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Db;

/// <summary>
/// Connection dialog: edits the database/application-server connection and tests it. Port of
/// <c>org.compiere.db.CConnectionDialog</c>.
/// </summary>
/// <remarks>
/// <para>The dialog owns a working copy of the connection (<see cref="GetConnection"/>) and only replaces the caller's copy
/// when OK is pressed; the copy is made with <c>clone()</c> in Java and with <see cref="ICloneable.Clone"/> here.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>java.util.ResourceBundle</c> (<c>org.compiere.db.DBRes</c>) → the ported <see cref="DBRes"/> bundle read through
/// <see cref="IDbRes.GetContents"/> into a case-sensitive dictionary. Java's bundle lookup also picks a locale variant
/// (<c>DBRes_de</c>, …) from the default locale; the port has no <c>ResourceBundle</c> counterpart and always uses the base
/// bundle, which is the English text.</item>
/// <item><c>JDialog</c> → the ported <see cref="CDialog"/>; <c>super((Frame)null, true)</c> becomes
/// <see cref="CDialog(Form, bool)"/> with no owner and <c>modal = true</c>.</item>
/// <item><c>JPanel</c> → <see cref="CPanel"/>; <c>BorderLayout</c>/<c>FlowLayout</c>/<c>GridBagLayout</c> and their
/// <c>mainLayout</c>/<c>southLayout</c>/<c>centerLayout</c> fields have no WinForms counterpart and are omitted: the border
/// arrangement becomes docking (the center panel fills, the south button panel docks bottom, the OK/Cancel bar is a
/// right-to-left <see cref="FlowLayoutPanel"/>), and the GridBag row/column table becomes a
/// <see cref="TableLayoutPanel"/> with three columns and thirteen rows (one row per Java <c>GridBagConstraints</c>
/// grid-y).</item>
/// <item><c>GridBagConstraints.anchor/fill</c> + <c>Insets</c> → <see cref="Control.Anchor"/>/<see cref="Control.Dock"/>
/// plus <see cref="Control.Margin"/>. The numeric inset values are carried over, but the argument order differs:
/// <c>java.awt.Insets(top, left, bottom, right)</c> versus <see cref="Padding"/><c>(left, top, right, bottom)</c>, so the
/// numbers are not in the same slots (a WinForms <em>margin</em> is also visually smaller than a GridBag inset).</item>
/// <item><c>JButton</c> → <see cref="CButton"/>; <c>JLabel</c> → <see cref="CLabel"/>; <c>JTextField</c> →
/// <see cref="CTextField"/>; <c>JComboBox</c> → <see cref="CComboBox"/>; <c>JCheckBox"/> → <see cref="CCheckBox"/>;
/// <c>JPasswordField</c> → <see cref="CPassword"/> (the port of <c>JPasswordField</c>, which is a <c>JTextField</c> subclass
/// in Swing, so the map "JTextField → CTextField" resolves to CPassword for this field);
/// <c>javax.swing.Icon</c> → <see cref="Image"/>.</item>
/// <item><c>implements ActionListener</c> → <see cref="ActionPerformed"/> with the port's handler signature
/// (<c>actionCommand</c> + <c>source</c>, as <c>VLocatorDialog</c> does), raised from the controls' .NET events: a button's
/// <see cref="Control.Click"/>, a combo's <see cref="ListControl.SelectedIndexChanged"/>, a check box's
/// <see cref="CheckBox.CheckedChanged"/> and a text field's <see cref="Control.KeyDown"/> with <see cref="Keys.Enter"/> (the
/// condition under which Swing fires a <c>JTextField</c> action). Java compares <c>e.getSource()</c>, so the command value is
/// ignored except for the type tag.</item>
/// <item><c>setCursor(Cursor.getPredefinedCursor(WAIT_CURSOR))</c> → <see cref="Cursors.WaitCursor"/>; <c>getDefaultCursor()</c>
/// → <see cref="Cursors.Default"/>.</item>
/// <item><c>JOptionPane.showMessageDialog(...)</c> → <see cref="MessageBox"/> with the same error icon and the exception's
/// <see cref="object.ToString"/> as the text (Java passes the exception object, which <c>JOptionPane</c> renders with
/// <c>toString</c>).</item>
/// <item><c>cbFirewall.setToolTipText("")</c> (clearing a tooltip) has no counterpart on the ported <see cref="CCheckBox"/>,
/// whose WinForms base has no <c>ToolTipText</c> property; the port installs no <see cref="ToolTip"/> component because the
/// Java call only clears an already empty tooltip.</item>
/// <item><c>CConnection.setName()</c> is <c>protected</c> in Java (same-package access from this dialog); the port calls the
/// public <c>SetName(string)</c> with <c>ToString()</c>, which is exactly the body of the protected method.</item>
/// <item><c>m_cc.clone()</c> + <c>catch (CloneNotSupportedException)</c>: the ported <see cref="CConnection"/> implements
/// <see cref="ICloneable"/> with <see cref="object.MemberwiseClone"/>, which cannot fail, so the Java catch block has no
/// counterpart (the successful path is identical).</item>
/// <item><c>(String)dbTypeField.getSelectedItem()</c> → <c>dbTypeField.SelectedItem as string</c>; the ported
/// <see cref="CConnection.SetType"/> tolerates <see langword="null"/> where Java threw a
/// <c>NullPointerException</c> — no behaviour depends on the crash.</item>
/// <item><c>String.valueOf(int)</c> → <c>ToString(CultureInfo.InvariantCulture)</c>.</item>
/// <item><c>CConnection.CONNECTIONProfiles</c> is filled from the static initialiser block, exactly as Java does, but the
/// C# static constructor runs on first use of this type (Java's static block runs when the class is loaded), which is the
/// same point in practice because the dialog is the only writer.</item>
/// <item><c>AdempierePLAF.showCenterScreen(this)</c> keeps Java's call at the end of the constructor; the ported method shows
/// the form non-blocking, so a caller that needs a modal result must use <see cref="Form.ShowDialog()"/> — the same
/// documented deviation as <c>VCheckBox</c>/<c>ValuePreference</c>.</item>
/// <item><c>serialVersionUID</c> → <see cref="SerialVersionUid"/>; <c>m_saved</c> is assigned but never read in Java either
/// and is kept for field parity with CS0414 suppressed.</item>
/// </list>
/// </remarks>
public class CConnectionDialog : CDialog
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>); hides <see cref="CDialog.SerialVersionUid"/>.</summary>
    public new const long SerialVersionUid = 9132784527503780794L;

    /// <summary>Default HTTP port (Java <c>APPS_PORT_HTTP</c>).</summary>
    public const string APPS_PORT_HTTP = "80";

    /// <summary>Default RMI port (Java <c>APPS_PORT_JNP</c>).</summary>
    public const string APPS_PORT_JNP = "1099";

    /// <summary>Swing combo-box action command, used as the tag of the combo/check-box events (not compared, as in Java).</summary>
    private const string ComboChangedCommand = "comboBoxChanged";

    /// <summary>Swing button action command, used as the tag of the button events (not compared, as in Java).</summary>
    private const string ButtonCommand = "buttonPressed";

    /// <summary>Swing text-field action command, used as the tag of the Enter events (not compared, as in Java).</summary>
    private const string TextFieldChangedCommand = "textFieldChanged";

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(CConnectionDialog));

    /// <summary>The connection resource bundle (Java <c>res</c>).</summary>
    private static readonly IDbRes s_res = new DBRes();

    /// <summary>The key/value pairs of <see cref="s_res"/>.</summary>
    private static readonly Dictionary<string, string> s_resources = LoadResources(s_res);

    private readonly CPanel mainPanel = new();
    private readonly CPanel southPanel = new();
    private readonly TableLayoutPanel centerPanel = new();
    private readonly FlowLayoutPanel southLayout = new();

    private readonly CButton bOK = AdempierePLAF.GetOKButton();
    private readonly CButton bCancel = AdempierePLAF.GetCancelButton();
    private readonly CButton bTestDB = new();
    private readonly CButton bTestApps = new();

    private readonly CLabel nameLabel = new();
    private readonly CTextField nameField = new();
    private readonly CLabel hostLabel = new();
    private readonly CTextField hostField = new();
    private readonly CLabel portLabel = new();
    private readonly CTextField dbPortField = new();
    private readonly CLabel sidLabel = new();
    private readonly CTextField sidField = new();
    private readonly CCheckBox cbFirewall = new();
    private readonly CLabel fwHostLabel = new();
    private readonly CTextField fwHostField = new();
    private readonly CLabel fwPortLabel = new();
    private readonly CTextField fwPortField = new();
    private readonly CLabel dbTypeLabel = new();
    private readonly CComboBox dbTypeField = new(Database.DB_NAMES);
    private readonly CCheckBox cbBequeath = new();
    private readonly CLabel appsHostLabel = new();
    private readonly CTextField appsHostField = new();
    private readonly CLabel appsPortLabel = new();
    private readonly CTextField appsPortField = new();
    private readonly CLabel dbUidLabel = new();
    private readonly CTextField dbUidField = new();
    private readonly CPassword dbPwdField = new();

    /// <summary>The connection being edited (Java <c>m_cc</c>).</summary>
    private CConnection m_cc = null!;

    /// <summary>The resulting connection, returned by <see cref="GetConnection"/> (Java <c>m_ccResult</c>).</summary>
    private CConnection? m_ccResult;

    /// <summary>Whether the dialog is refreshing its fields (Java <c>m_updating</c>).</summary>
    private bool m_updating;

#pragma warning disable CS0414 // Assigned but never read in Java either; kept for field parity.
    /// <summary>Whether the connection was saved (Java <c>m_saved</c>; never read in Java either).</summary>
    private bool m_saved = false;

    /// <summary>Whether the connection was saved (exposes Java's otherwise-unread <c>m_saved</c> field).</summary>
    /// <returns>the flag.</returns>
    public bool IsSaved() => m_saved;
#pragma warning restore CS0414

    /// <summary>Whether the dialog was cancelled (Java <c>isCancel</c>).</summary>
    private bool isCancel = true;

    /// <summary>
    /// Static initialiser: fills the connection profiles from the resource bundle (Java's static block).
    /// </summary>
    static CConnectionDialog()
    {
        //  Connection Profiles (Java CConnection.CONNECTIONProfiles)
        CConnection.CONNECTIONProfiles =
        [
            new ValueNamePair("L", Res("LAN")),
            new ValueNamePair("V", Res("VPN")),
            new ValueNamePair("W", Res("WAN")),
        ];
    }

    /// <summary>Creates the dialog for the current connection (Java <c>CConnectionDialog()</c>).</summary>
    public CConnectionDialog()
        : this(null)
    {
    }

    /// <summary>Creates the dialog for a connection (Java <c>CConnectionDialog(CConnection)</c>).</summary>
    /// <param name="cc">the connection, or <see langword="null"/> to edit the current one.</param>
    public CConnectionDialog(CConnection? cc)
        : base(null, true)
    {
        try
        {
            JbInit();
            SetConnection(cc);
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, "", e);
        }

        AdempierePLAF.ShowCenterScreen(this);
    }

    /// <summary>Whether the dialog was cancelled (Java <c>isCancel</c>).</summary>
    /// <returns><see langword="true"/> when Cancel was pressed (or nothing was confirmed).</returns>
    public bool IsCancel() => isCancel;

    /// <summary>
    /// Sets the connection to edit (Java <c>setConnection</c>).
    /// </summary>
    /// <param name="cc">the connection, or <see langword="null"/> for the current one.</param>
    public void SetConnection(CConnection? cc)
    {
        m_cc = cc ?? CConnection.Get();
        if (cc is null)
        {
            //	Java calls the protected CConnection.setName(), whose body is m_name = toString().
            m_cc.SetName(m_cc.ToString());
        }

        //	Should copy values
        m_ccResult = (CConnection)m_cc.Clone();
        //
        var type = m_cc.GetType();
        if (string.IsNullOrEmpty(type))
        {
            dbTypeField.SetSelectedItem(null);
        }
        else
        {
            m_cc.SetType(m_cc.GetType()); //  sets defaults
        }

        UpdateInfo();
    }

    /// <summary>The resulting connection (Java <c>getConnection</c>).</summary>
    /// <returns>the connection copy, or <see langword="null"/> when the copy could not be made.</returns>
    public CConnection? GetConnection() => m_ccResult;

    /// <summary>
    /// Handles a control action (Java <c>actionPerformed</c>): OK/Cancel, the database-type change, the two test buttons and
    /// the name field.
    /// </summary>
    /// <param name="actionCommand">the event tag (not compared, as in Java).</param>
    /// <param name="source">the control that raised the event.</param>
    public void ActionPerformed(string? actionCommand, Control? source)
    {
        _ = actionCommand;
        if (m_updating)
        {
            return;
        }

        if (ReferenceEquals(source, bOK))
        {
            UpdateCConnection();
            //	Java calls the protected CConnection.setName().
            m_cc.SetName(m_cc.ToString());
            m_ccResult = m_cc;
            Dispose();
            isCancel = false;
            return;
        }

        if (ReferenceEquals(source, bCancel))
        {
            m_cc.SetName(m_cc.ToString());
            Dispose();
            return;
        }

        if (ReferenceEquals(source, dbTypeField))
        {
            if (dbTypeField.SelectedItem is null)
            {
                return;
            }

            // Check if the type has changed.  If so, set the defaults for the
            // database type dependent fields
            //	Java compares the strings by reference here (always "different"); the port compares the values, which is the
            //	intent of the check.
            if (!string.Equals(m_cc.GetType(), dbTypeField.SelectedItem as string, StringComparison.Ordinal))
            {
                m_cc.SetType(dbTypeField.SelectedItem as string);
                m_cc.SetDatabaseDefaults();
            }

            // Set the dialog fields with the new values, if any
            dbPortField.Text = m_cc.GetDbPort().ToString(CultureInfo.InvariantCulture);
            cbBequeath.Checked = m_cc.IsBequeath();
            fwPortField.Text = m_cc.GetFwPort().ToString(CultureInfo.InvariantCulture);
        }

        //
        UpdateCConnection();
        //
        if (ReferenceEquals(source, bTestApps))
        {
            Cmd_testApps();
        }
        //
        else if (ReferenceEquals(source, bTestDB))
        {
            Cmd_testDB();
        }

        //  Name
        if (ReferenceEquals(source, nameField))
        {
            m_cc.SetName(nameField.Text);
        }

        UpdateInfo();
    }

    /// <summary>Copies the dialog fields into the edited connection (Java <c>updateCConnection</c>).</summary>
    private void UpdateCConnection()
    {
        if (Ini.IsClient())
        {
            //hengsin: avoid unnecessary requery of application server status
            if (!appsHostField.Text.Equals(m_cc.GetAppsHost(), StringComparison.Ordinal))
            {
                m_cc.SetAppsHost(appsHostField.Text);
            }

            if (!appsPortField.Text.Equals(m_cc.GetAppsPort().ToString(CultureInfo.InvariantCulture),
                    StringComparison.Ordinal))
            {
                m_cc.SetAppsPort(appsPortField.Text);
            }
        }
        else
        {
            m_cc.SetAppsHost("localhost");
        }

        //
        m_cc.SetType(dbTypeField.SelectedItem as string);
        m_cc.SetDbHost(hostField.Text);
        m_cc.SetDbPort(dbPortField.Text);
        m_cc.SetDbName(sidField.Text);
        m_cc.SetDbUid(dbUidField.Text);
        m_cc.SetDbPwd(dbPwdField.Text);
        m_cc.SetBequeath(cbBequeath.Checked);
        m_cc.SetViaFirewall(cbFirewall.Checked);
        m_cc.SetFwHost(fwHostField.Text);
        m_cc.SetFwPort(fwPortField.Text);
    }

    /// <summary>Updates the dialog fields from the edited connection (Java <c>updateInfo</c>).</summary>
    private void UpdateInfo()
    {
        m_updating = true;
        nameField.Text = m_cc.GetName();
        appsHostField.Text = m_cc.GetAppsHost();
        appsPortField.Text = m_cc.GetAppsPort().ToString(CultureInfo.InvariantCulture);
        //
        bTestApps.Image = GetStatusIcon(m_cc.IsAppsServerOK(false));
        //	bTestApps.setToolTipText(m_cc.getRmiUri());

        //	cbOverwrite.setVisible(m_cc.isAppsServerOK(false));
        var rw = CConnection.IsServerEmbedded() || !m_cc.IsAppsServerOK(false);
        //
        dbTypeLabel.SetReadWrite(rw);
        dbTypeField.SetReadWrite(rw);
        dbTypeField.SetSelectedItem(m_cc.GetType());
        //
        hostLabel.SetReadWrite(rw);
        hostField.SetReadWrite(rw);
        hostField.Text = m_cc.GetDbHost();
        portLabel.SetReadWrite(rw);
        dbPortField.SetReadWrite(rw);
        dbPortField.Text = m_cc.GetDbPort().ToString(CultureInfo.InvariantCulture);
        sidLabel.SetReadWrite(rw);
        sidField.SetReadWrite(rw);
        sidField.Text = m_cc.GetDbName();
        //
        dbUidLabel.SetReadWrite(rw);
        dbUidField.SetReadWrite(rw);
        dbUidField.Text = m_cc.GetDbUid();
        dbPwdField.ReadOnly = !rw;
        dbPwdField.Text = m_cc.GetDbPwd();
        //
        cbBequeath.SetReadWrite(rw);
        cbBequeath.Enabled = m_cc.IsOracle();
        cbBequeath.Checked = m_cc.IsBequeath();
        //
        var fwEnabled = rw && m_cc.IsViaFirewall() && m_cc.IsOracle();
        cbFirewall.SetReadWrite(rw && m_cc.IsOracle());
        cbFirewall.Checked = m_cc.IsViaFirewall();
        fwHostLabel.SetReadWrite(fwEnabled);
        fwHostField.SetReadWrite(fwEnabled);
        fwHostField.Text = m_cc.GetFwHost();
        fwPortLabel.SetReadWrite(fwEnabled);
        fwPortField.SetReadWrite(fwEnabled);
        fwPortField.Text = m_cc.GetFwPort().ToString(CultureInfo.InvariantCulture);
        //
        bTestDB.ToolTipText = m_cc.GetConnectionURL();
        bTestDB.Image = GetStatusIcon(m_cc.IsDatabaseOK());
        m_updating = false;
    }

    /// <summary>Returns the OK or Cancel icon depending on the connection state (Java <c>getStatusIcon</c>).</summary>
    /// <param name="ok">whether the state is OK.</param>
    /// <returns>the image.</returns>
    private Image? GetStatusIcon(bool ok) => ok ? bOK.Image : bCancel.Image;

    /// <summary>Tests the database connection (Java <c>cmd_testDB</c>).</summary>
    private void Cmd_testDB()
    {
        SetBusy(true);
        var e = m_cc.TestDatabase(true);
        if (e is not null)
        {
            MessageBox.Show(this,
                e.ToString(), //	message
                Res("ConnectionError") + ": " + m_cc.GetConnectionURL(),
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        SetBusy(false);
    }

    /// <summary>Tests the application-server connection (Java <c>cmd_testApps</c>).</summary>
    private void Cmd_testApps()
    {
        SetBusy(true);
        var e = m_cc.TestAppsServer();
        if (e is not null)
        {
            MessageBox.Show(this,
                e.Message,
                Res("ServerNotActive") + " - " + m_cc.GetAppsHost(),
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        SetBusy(false);
    }

    /// <summary>Locks or unlocks the dialog while a test runs (Java <c>setBusy</c>).</summary>
    /// <param name="busy">whether the dialog is busy.</param>
    private void SetBusy(bool busy)
    {
        Cursor = busy ? Cursors.WaitCursor : Cursors.Default;
        m_updating = busy;
    }

    /// <summary>
    /// Builds the dialog (Java <c>jbInit</c>): the labels, fields and buttons, their wiring and the server/client specific
    /// visibility.
    /// </summary>
    private void JbInit()
    {
        Text = Res("CConnectionDialog");

        //	Main panel: the field table fills, the button bar docks at the bottom.
        mainPanel.Dock = DockStyle.Fill;
        southPanel.Dock = DockStyle.Bottom;
        southPanel.Height = 40;
        southLayout.FlowDirection = FlowDirection.RightToLeft;
        southLayout.WrapContents = false;
        southLayout.Dock = DockStyle.Fill;
        southLayout.Controls.Add(bOK);
        southLayout.Controls.Add(bCancel);
        southPanel.Controls.Add(southLayout);

        centerPanel.Dock = DockStyle.Fill;
        centerPanel.ColumnCount = 3;
        centerPanel.RowCount = 13;
        centerPanel.AutoSize = true;
        centerPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        centerPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        centerPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        for (var row = 0; row < 13; row++)
        {
            centerPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        }

        nameLabel.Text = Res("Name");
        nameField.SetColumns(30);
        nameField.SetReadWrite(false);
        hostLabel.Text = Res("DBHost");
        hostField.SetColumns(30);
        portLabel.Text = Res("DBPort");
        dbPortField.SetColumns(10);
        sidLabel.Text = Res("DBName");
        //	Java clears the check box tooltip with setToolTipText(""); WinForms needs a ToolTip component and an empty
        //	text is a no-op, so the call is omitted (see the class remarks).
        cbFirewall.Text = Res("ViaFirewall");
        fwHostLabel.Text = Res("FWHost");
        fwHostField.SetColumns(30);
        fwPortLabel.Text = Res("FWPort");
        bTestDB.Text = Res("TestConnection");
        bTestDB.TextAlign = ContentAlignment.MiddleLeft;
        dbTypeLabel.Text = Res("Type");
        sidField.SetColumns(30);
        fwPortField.SetColumns(10);
        cbBequeath.Text = Res("BequeathConnection");
        appsHostLabel.Text = Res("AppsHost");
        appsHostField.SetColumns(30);
        appsPortLabel.Text = Res("AppsPort");
        appsPortField.SetColumns(10);
        bTestApps.Text = Res("TestApps");
        bTestApps.TextAlign = ContentAlignment.MiddleLeft;
        //	cbOverwrite.setText(res.getString("Overwrite"));
        dbUidLabel.Text = Res("DBUidPwd");
        dbUidField.SetColumns(10);

        Controls.Add(mainPanel);
        mainPanel.Controls.Add(centerPanel);
        mainPanel.Controls.Add(southPanel);

        //
        AddField(nameLabel, 0, 0, margin: new Padding(12, 12, 5, 5));
        AddField(nameField, 1, 0, 2, new Padding(12, 0, 5, 12));
        AddField(appsHostLabel, 0, 1);
        AddField(appsHostField, 1, 1, 2, new Padding(5, 0, 5, 12));

        AddField(appsPortLabel, 0, 2, margin: new Padding(0, 12, 5, 5));
        AddField(appsPortField, 1, 2, margin: Padding.Empty);
        //
        AddField(bTestApps, 1, 3, margin: new Padding(5, 0, 12, 0));
        //	centerPanel.add(cbOverwrite, ...);
        //	DB
        AddField(dbTypeLabel, 0, 4, margin: new Padding(5, 12, 5, 5));
        AddField(dbTypeField, 1, 4, margin: new Padding(5, 0, 5, 0));
        AddField(cbBequeath, 2, 4, margin: new Padding(5, 5, 5, 12));
        AddField(hostLabel, 0, 5, margin: new Padding(5, 12, 5, 5));
        AddField(hostField, 1, 5, 2, new Padding(5, 0, 5, 12));
        AddField(portLabel, 0, 6, margin: new Padding(0, 12, 5, 5));
        AddField(dbPortField, 1, 6, margin: new Padding(0, 0, 5, 0));
        AddField(sidLabel, 0, 7, margin: new Padding(0, 12, 5, 5));
        AddField(sidField, 1, 7, 2, new Padding(0, 0, 5, 12));
        AddField(dbUidLabel, 0, 8, margin: new Padding(0, 12, 5, 5));
        AddField(dbUidField, 1, 8, margin: new Padding(0, 0, 5, 0));
        AddField(dbPwdField, 2, 8, margin: new Padding(0, 5, 5, 12));
        AddField(cbFirewall, 1, 9, 2, new Padding(0, 0, 0, 12));
        AddField(fwHostLabel, 0, 10, margin: new Padding(0, 12, 5, 5));
        AddField(fwHostField, 1, 10, 2, new Padding(0, 0, 5, 12));
        AddField(fwPortLabel, 0, 11, margin: new Padding(0, 12, 5, 5));
        AddField(fwPortField, 1, 11, margin: new Padding(0, 0, 5, 0));
        AddField(bTestDB, 1, 12, margin: new Padding(5, 0, 12, 0));
        //
        WireEnter(nameField);
        WireEnter(appsHostField);
        WireEnter(appsPortField);
        //	cbOverwrite.addActionListener(this);
        bTestApps.Click += (_, _) => ActionPerformed(ButtonCommand, bTestApps);
        //
        dbTypeField.SelectedIndexChanged += (_, _) => ActionPerformed(ComboChangedCommand, dbTypeField);
        WireEnter(hostField);
        WireEnter(dbPortField);
        WireEnter(sidField);
        cbBequeath.CheckedChanged += (_, _) => ActionPerformed(ComboChangedCommand, cbBequeath);
        cbFirewall.CheckedChanged += (_, _) => ActionPerformed(ComboChangedCommand, cbFirewall);
        WireEnter(fwHostField);
        WireEnter(fwPortField);
        bTestDB.Click += (_, _) => ActionPerformed(ButtonCommand, bTestDB);
        bOK.Click += (_, _) => ActionPerformed(ButtonCommand, bOK);
        bCancel.Click += (_, _) => ActionPerformed(ButtonCommand, bCancel);

        //	Server
        if (!Ini.IsClient())
        {
            appsHostLabel.Visible = false;
            appsHostField.Visible = false;
            appsPortLabel.Visible = false;
            appsPortField.Visible = false;
            bTestApps.Visible = false;
        }
        else //	Client
        {
            cbBequeath.Visible = false;
        }
    }

    /// <summary>Adds a control to the field table (the WinForms replacement of a GridBag constraint).</summary>
    /// <param name="control">the control.</param>
    /// <param name="column">the column.</param>
    /// <param name="row">the row.</param>
    /// <param name="columnSpan">the column span.</param>
    /// <param name="margin">the margin replacing the Java <c>Insets</c>.</param>
    private void AddField(Control control, int column, int row, int columnSpan = 1, Padding? margin = null)
    {
        control.Dock = DockStyle.Fill;
        control.Margin = margin ?? new Padding(12, 5, 5, 5);
        centerPanel.Controls.Add(control, column, row);
        if (columnSpan > 1)
        {
            centerPanel.SetColumnSpan(control, columnSpan);
        }
    }

    /// <summary>Wires a text field's Enter key to <see cref="ActionPerformed"/> (the Swing action of a text field).</summary>
    /// <param name="field">the text field.</param>
    private void WireEnter(Control field)
    {
        field.KeyDown += (_, e) =>
        {
            if (e.KeyCode != Keys.Enter)
            {
                return;
            }

            e.Handled = true;
            e.SuppressKeyPress = true;
            ActionPerformed(TextFieldChangedCommand, field);
        };
    }

    /// <summary>Reads the resource pairs of a bundle into a dictionary.</summary>
    /// <param name="bundle">the bundle.</param>
    /// <returns>the dictionary.</returns>
    private static Dictionary<string, string> LoadResources(IDbRes bundle)
    {
        var contents = bundle.GetContents();
        var dictionary = new Dictionary<string, string>(StringComparer.Ordinal);
        for (var i = 0; i < contents.GetLength(0); i++)
        {
            dictionary[contents[i, 0]] = contents[i, 1];
        }

        return dictionary;
    }

    /// <summary>Returns the localised text of a resource key (Java <c>res.getString</c>).</summary>
    /// <param name="key">the key.</param>
    /// <returns>the text, or the key itself when the bundle has no such entry.</returns>
    private static string Res(string key) => s_resources.TryGetValue(key, out var value) ? value : key;
}
