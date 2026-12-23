using System.Globalization;
using Compiere.Apps;
using Compiere.Model;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Grid.Ed;

/// <summary>
/// Dialog to enter location (address) info: shows the fields of the country's capture sequence, lets the user pick country
/// and region from editable combo boxes, complete the city through <see cref="CityAutoCompleter"/>, look up a postcode
/// through the country's address-lookup class and open the address in Google Maps. Port of
/// <c>org.compiere.grid.ed.VLocationDialog</c> (770 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JDialog</c> → <see cref="Form"/>-derived <see cref="CDialog"/> (already ported);
/// <c>super(frame, title, true)</c> keeps the Java owner/title/modal arguments. Java's
/// <c>setDefaultCloseOperation(DISPOSE_ON_CLOSE)</c> has no WinForms counterpart: a form shown with
/// <see cref="Form.ShowDialog()"/> is disposed when it closes (see <see cref="CDialog"/>).</item>
/// <item><c>implements ActionListener</c> → <see cref="ActionPerformed"/><c>(string?, Control?)</c> (the signature of
/// <see cref="AppsAction.ActionListenerHandler"/>, so it can be passed to <see cref="ConfirmPanel.AddActionListener"/>). A
/// <c>JComboBox</c> action listener carries the Swing action command and fires when the user commits a selection; WinForms
/// reports that as <see cref="ComboBox.SelectionChangeCommitted"/>, wired with <see cref="ComboChangedCommand"/> (Java only
/// compares <c>e.getSource()</c>, so the command value is unused); the buttons are wired through
/// <see cref="Control.Click"/>.</item>
/// <item>The <c>BorderLayout</c>/<c>GridBagLayout</c> fields of Java (<c>panelLayout</c>, <c>southLayout</c>,
/// <c>gridBagLayout</c>, <c>gbc</c>) have no WinForms counterpart and are omitted: the Java BorderLayout nesting becomes
/// docking (<see cref="DockStyle.Fill"/> for <c>mainPanel</c>, <see cref="DockStyle.Bottom"/> for <c>southPanel</c>,
/// <see cref="DockStyle.Top"/> for the confirm panel), and the Java GridBagLayout table — rebuilt on every country change —
/// becomes the port-only <see cref="TableLayoutPanel"/> <c>m_grid</c> with two columns, one row per Java
/// <c>GridBagConstraints.gridy</c>; <c>Insets</c> → <see cref="Padding"/> and <c>GridBagConstraints.NORTHWEST</c> →
/// <see cref="AnchorStyles.Top"/>/<see cref="AnchorStyles.Left"/>.</item>
/// <item><c>Box.createVerticalStrut(5)</c> → an empty five-pixel <see cref="Panel"/> row (WinForms has no box strut).</item>
/// <item><c>pack()</c> → <see cref="Control.PerformLayout"/> plus an explicit client size computed from the rebuilt grid and
/// the confirm bar: there is no pack in WinForms, and <see cref="AEnv.PositionCenterScreen"/> does not pack either (the same
/// substitution <see cref="VLocatorDialog"/> documents).</item>
/// <item><c>JLabel</c> → <see cref="CLabel"/>; <c>setLabelFor</c> → <see cref="CLabel.SetLabelFor"/>;
/// <c>setHorizontalAlignment(SwingConstants.RIGHT)</c> → <see cref="Label.TextAlign"/> = <see cref="ContentAlignment.MiddleRight"/>;
/// <c>JTextField</c> → the ported <see cref="CTextField"/>.</item>
/// <item><c>CComboBoxEditable</c> → the ported <see cref="CComboBoxEditable"/>; its missing Java members are provided
/// locally: <c>removeAllItems</c> → <see cref="ComboBox.ObjectCollection.Clear"/>, <c>addItem</c> →
/// <see cref="ComboBox.ObjectCollection.Add"/> and <c>setSelectedItem</c> → <see cref="SetComboSelectedItem"/>, which sets
/// <see cref="ListControl.SelectedItem"/> when the value is a list item and otherwise shows the value's text (the Swing
/// selected-object behaviour an editable combo has). The Java item arrays are boxed with
/// <see cref="ToItems{T}(IEnumerable{T})"/>. Java's <c>ActionListener</c> registration after the initial fill is kept, so
/// the programmatic selections of <see cref="InitLocation"/> do not fire it.</item>
/// <item><c>MCountry.get_Translation(MCountry.COLUMNNAME_RegionName)</c>: the ported <see cref="PO"/> only exposes
/// <c>Get_Translation(columnName, adLanguage)</c>, so the missing no-argument overload is reproduced in
/// <see cref="GetRegionNameTranslation"/> with <see cref="Env.GetAD_Language"/>. The country helpers
/// <c>isHasRegion</c>, <c>getCaptureSequence</c> and <c>isPostcodeLookup</c> and the lookup accessors are likewise local:
/// the generated <see cref="Compiere.Model.X_C_Country"/> properties (<c>HasRegion</c>, <c>CaptureSequence</c>,
/// <c>IsPostcodeLookup</c>, <c>LookupClassName</c>, <c>LookupUrl</c>, <c>LookupClientID</c>, <c>LookupPassword</c>) hold the
/// same columns the Java getters read.</item>
/// <item><c>MLocation.getCountry()</c>/<c>getRegion()</c>/<c>getC_Region()</c> → the ported
/// <see cref="MLocation.GetCountry"/>/<see cref="MLocation.GetRegion"/>; <c>getC_Location_ID</c>/<c>getC_Region_ID</c>/
/// <c>getC_Country_ID</c> and the address/lat-long fields are the generated properties (<see cref="X_C_Location"/>);
/// <c>setC_City_ID</c> → <see cref="X_C_Location.C_City_ID"/>; <c>is_new</c> → <see cref="PO.Is_New"/>;
/// <c>save</c> → <see cref="PO.Save()"/>.</item>
/// <item><c>Env.TAB_INFO</c> is the ported constant (Java value 1113) and the tab context writes use the ported
/// <see cref="Env.SetContext(IDictionary{string,object?},int,int,string?,string?)"/>.</item>
/// <item><c>Env.reset(false)</c> after a new region is saved is not part of the ported <see cref="Env"/>; the port resets the
/// affected model cache instead (<see cref="MRegion.ResetCache"/>), which is what makes the reloaded combo list contain the
/// new region.</item>
/// <item><c>Env.startBrowser(String)</c> is not part of the ported <see cref="Env"/>: <see cref="StartBrowser"/> opens the URL
/// with the platform shell (<see cref="System.Diagnostics.Process.Start(ProcessStartInfo)"/> with
/// <see cref="ProcessStartInfo.UseShellExecute"/>), the mechanism <c>DefaultContextProvider.ShowURL</c> uses.</item>
/// <item><c>JOptionPane.showConfirmDialog</c> (postcode-overwrite warning) → <see cref="MessageBox.Show(string,string,MessageBoxButtons,MessageBoxIcon)"/>
/// with a Yes/No question; <c>JOptionPane.NO_OPTION</c> → <see cref="DialogResult.No"/>.</item>
/// <item><c>AddressLookupInterface</c>/<c>Postcode</c> are ported; Java's <c>Class.forName(...).newInstance()</c> becomes
/// <see cref="Type.GetType(string)"/> +
/// <see cref="Activator.CreateInstance(Type)"/> + <see cref="AddressLookupInterface.NewInstance"/> (the Java factory call
/// the ported interface declares), and <c>e.printStackTrace()</c> → <see cref="Console.Error"/>.</item>
/// <item><c>ADialog.error(int, Component, String, String)</c> (message token plus a detail string) has no ported
/// counterpart: the ported <see cref="ADialog.Error"/> takes one text, so the <c>FillMandatory</c> token is formatted with
/// the <see cref="Msg.GetMsg(IDictionary{string,object?},string?,object?[])"/> overload (the substitution
/// <see cref="VLocatorDialog"/> documents).</item>
/// <item><c>Optional.ofNullable(value).ifPresent(...)</c> (Java 8) → an <see langword="is"/> pattern on the
/// <see cref="VNumber.GetValue"/> result; <see cref="VNumber"/> returns a boxed <see langword="decimal"/> for a numeric field
/// (the Java code cast it to <c>BigDecimal</c>), and <see cref="ToDecimal"/> keeps that conversion explicit.</item>
/// <item><c>StringTokenizer(ds, "@", false)</c> → <see cref="string.Split(char, StringSplitOptions)"/> with
/// <see cref="StringSplitOptions.RemoveEmptyEntries"/>; both skip empty tokens.</item>
/// <item>Java's quirks are preserved: <c>fillLocation</c> reuses its outer loop index for the region search (which can end
/// the header loop early), the reloaded region combo box is never added to the layout (only the field is replaced), and
/// <c>fillLocation</c> warns about overwriting an address unconditionally because the fields are never <see langword="null"/>.
/// These are recorded rather than corrected, as <see cref="VLocatorDialog"/> does for its own Java quirks.</item>
/// <item><c>serialVersionUID</c> → <see cref="SerialVersionUid"/> (no Java serialization in .NET).</item>
/// <item>Java's nullable <c>String</c> members are nullable here; a <see langword="null"/> column text becomes the empty
/// string.</item>
/// </list>
/// </remarks>
public class VLocationDialog : CDialog
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = 6952838437136830975L;

    /// <summary>Swing combo-box action command, used for the combo events wired to the handler.</summary>
    private const string ComboChangedCommand = "comboBoxChanged";

    /// <summary>
    /// The Font Awesome <c>fa-link</c> code point used in place of the Java <c>images/Online10.gif</c> resource (port-only
    /// constant; <see cref="AIcon"/> declares no link glyph and is not modified).
    /// </summary>
    private const char OnlineGlyph = '\uf0c1';

    /// <summary>The online/browser icon (Java <c>Env.getImageIcon("Online10.gif")</c>).</summary>
    private static readonly Image? s_onlineIcon = AIcon.GetIcon(OnlineGlyph);

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(VLocationDialog));

#pragma warning disable CS0414 // Filled in fillLocation but never read, exactly as in Java.
    /// <summary>
    /// Lookup result header (Java <c>header</c>). Java only fills the array; the port keeps the same field and fills it in
    /// <see cref="FillLocation"/>.
    /// </summary>
    private object?[]? header;
#pragma warning restore CS0414

    /// <summary>The window number (Java <c>m_WindowNo</c>; 0, as the Java assignment is commented out).</summary>
    private int m_WindowNo = 0;

    /// <summary>Whether the dialog result changed (Java <c>m_change</c>).</summary>
    private bool m_change;

    /// <summary>
    /// The location being edited (Java <c>m_location</c>). Reloaded on disposal when the user cancelled, so the caller keeps
    /// the stored address (see <see cref="Dispose(bool)"/>).
    /// </summary>
    private MLocation m_location;

    /// <summary>The country id the dialog opened with (Java <c>m_origCountry_ID</c>).</summary>
    private int m_origCountry_ID;

    /// <summary>The country id the current field layout was built for (Java <c>s_oldCountry_ID</c>).</summary>
    private int s_oldCountry_ID;

    /// <summary>The dialog content panel (Java <c>panel</c>).</summary>
    private readonly CPanel panel = new();

    /// <summary>The centre panel that holds the address grid (Java <c>mainPanel</c>).</summary>
    private readonly CPanel mainPanel = new();

    /// <summary>The south panel that holds the confirm bar (Java <c>southPanel</c>).</summary>
    private readonly CPanel southPanel = new();

    /// <summary>The confirm bar with OK and Cancel (Java <c>confirmPanel</c>).</summary>
    private readonly ConfirmPanel confirmPanel = new(true);

    /// <summary>The port-only replacement of Java's rebuilt GridBagLayout (see the type remarks).</summary>
    private readonly TableLayoutPanel m_grid = new();

    /// <summary>Label insets — Java <c>labelInsets</c> (<c>Insets(2, 15, 2, 0)</c>, top/left/bottom/right).</summary>
    private readonly Padding labelInsets = new(15, 2, 0, 2);

    /// <summary>Field insets — Java <c>fieldInsets</c> (<c>Insets(2, 5, 2, 10)</c>, top/left/bottom/right).</summary>
    private readonly Padding fieldInsets = new(5, 2, 10, 2);

    //
    //	Labels (Java CLabel fields, initialised with their message text as in Java).
    //
    private readonly CLabel lAddress1 = new(Msg.GetElement(Env.GetCtx(), "Address1"));
    private readonly CLabel lAddress2 = new(Msg.GetElement(Env.GetCtx(), "Address2"));
    private readonly CLabel lAddress3 = new(Msg.GetElement(Env.GetCtx(), "Address3"));
    private readonly CLabel lAddress4 = new(Msg.GetElement(Env.GetCtx(), "Address4"));
    private readonly CLabel lCity = new(Msg.GetMsg(Env.GetCtx(), "City"));
    private readonly CLabel lCountry = new(Msg.GetMsg(Env.GetCtx(), "Country"));
    private readonly CLabel lRegion = new(Msg.GetMsg(Env.GetCtx(), "Region"));
    private readonly CLabel lPostal = new(Msg.GetMsg(Env.GetCtx(), "Postal"));
    private readonly CLabel lPostalAdd = new(Msg.GetMsg(Env.GetCtx(), "PostalAdd"));
    private readonly CLabel lLatitude = new(Msg.GetMsg(Env.GetCtx(), "Latitude"));
    private readonly CLabel lLongitude = new(Msg.GetMsg(Env.GetCtx(), "Longitude"));
    private readonly CLabel lAltitude = new(Msg.GetMsg(Env.GetCtx(), "Altitude"));
    private readonly CLabel lOnline = new(string.Empty);

    //
    //	Fields (Java CTextField fields).
    //
    private readonly CTextField fAddress1 = new(20);		//	length=60
    private readonly CTextField fAddress2 = new(20);		//	length=60
    private readonly CTextField fAddress3 = new(20);		//	length=60
    private readonly CTextField fAddress4 = new(20);		//	length=60
    private readonly CTextField fCity = new(20);			//	length=60
    private readonly CTextField fPostal = new(5);			//	length=10
    private readonly CTextField fPostalAdd = new(5);		//	length=10

    /// <summary>The city auto-completer (Java <c>fCityAutoCompleter</c>), created in <see cref="JbInit"/>.</summary>
    private CityAutoCompleter? fCityAutoCompleter;

    /// <summary>The country combo (Java <c>fCountry</c>), created in the constructor.</summary>
    private CComboBoxEditable fCountry = null!;

    /// <summary>The region combo (Java <c>fRegion</c>), created and re-created in the constructor / <see cref="FillLocation"/>.</summary>
    private CComboBoxEditable fRegion = null!;

    /// <summary>Latitude editor (Java <c>fieldLatitude</c>).</summary>
    private readonly VNumber fieldLatitude = new();

    /// <summary>Longitude editor (Java <c>fieldLongitude</c>).</summary>
    private readonly VNumber fieldLongitude = new();

    /// <summary>Altitude editor (Java <c>fieldAltitude</c>).</summary>
    private readonly VNumber fieldAltitude = new();

    /// <summary>The "Online" postcode-lookup button (Java <c>fOnline</c>).</summary>
    private readonly CButton fOnline = new();

    /// <summary>The Google Maps button (Java <c>bUrl</c>).</summary>
    private readonly CButton bUrl = new();

    //
    //	Mandatory flags parsed from the country's capture sequence.
    //
    private bool isCityMandatory;
    private bool isRegionMandatory;
    private bool isAddress1Mandatory;
    private bool isAddress2Mandatory;
    private bool isAddress3Mandatory;
    private bool isAddress4Mandatory;
    private bool isPostalMandatory;
    private bool isPostalAddMandatory;

    /// <summary>Guards the country-change handler while the layout is rebuilt (Java <c>inCountryAction</c>).</summary>
    private bool inCountryAction;

    /// <summary>Guards the region-change handler while OK is processed (Java <c>inOKAction</c>).</summary>
    private bool inOKAction;

    /// <summary>
    /// Creates the location dialog (Java <c>VLocationDialog(Frame, String, MLocation)</c>).
    /// </summary>
    /// <param name="frame">the owner form (Java <c>Frame</c>), or <see langword="null"/>.</param>
    /// <param name="title">the dialog title (Java overwrites it with the location message, see the remarks on Java's
    /// code).</param>
    /// <param name="location">the location to edit, or <see langword="null"/> to create a new one.</param>
    public VLocationDialog(Form? frame, string? title, MLocation? location)
        : base(frame, title, true)
    {
        //	Java: m_WindowNo = WindowNo (commented out); the field stays 0.
        try
        {
            JbInit();
        }
        catch (Exception ex)
        {
            log.Log(LogLevel.Severe, "VLocationDialog", ex);
        }

        if (location is null)
        {
            m_location = new MLocation(Env.GetCtx(), 0, null);
        }
        else
        {
            m_location = location;
        }

        //	Overwrite title.
        Text = m_location.C_Location_ID == 0
            ? Msg.GetMsg(Env.GetCtx(), "LocationNew")
            : Msg.GetMsg(Env.GetCtx(), "LocationUpdate");

        //	Reset TAB_INFO context.
    Env.SetContext(Env.GetCtx(), m_WindowNo, Env.TAB_INFO, "C_Region_ID", (string?)null);
    Env.SetContext(Env.GetCtx(), m_WindowNo, Env.TAB_INFO, "C_Country_ID", (string?)null);

        //	Current Country.
        fCountry = new CComboBoxEditable(ToItems(MCountry.GetCountries(Env.GetCtx())));
        SetComboSelectedItem(fCountry, m_location.GetCountry());
        m_origCountry_ID = m_location.C_Country_ID;
        //	Current Region.
        fRegion = new CComboBoxEditable(ToItems(MRegion.GetRegions(Env.GetCtx(), m_origCountry_ID)));
        var country = m_location.GetCountry();
        if (country is not null && IsHasRegion(country))
        {
            SetRegionLabel(country);
        }

        SetComboSelectedItem(fRegion, m_location.GetRegion());
        //
        fOnline.Text = Msg.GetMsg(Env.GetCtx(), "Online");
        InitLocation();
        fCountry.SelectionChangeCommitted += OnCountryChanged;
        fOnline.Click += OnOnlineClick;
        bUrl.Click += OnUrlClick;
        fRegion.SelectionChangeCommitted += OnRegionChanged;
        AEnv.PositionCenterScreen(this);
    }

    /// <summary>
    /// Static component init (Java <c>jbInit</c>): the BorderLayout nesting as docking and the confirm bar plus its browser
    /// button.
    /// </summary>
    private void JbInit()
    {
        //	Java: panel.setLayout(panelLayout); southPanel.setLayout(southLayout); mainPanel.setLayout(gridBagLayout);
        //	      panelLayout.setHgap(5); panelLayout.setVgap(10) — expressed with docking/padding instead (see remarks).
        Controls.Add(panel);
        panel.Dock = DockStyle.Fill;

        mainPanel.Dock = DockStyle.Fill;
        //	Java panelLayout.setVgap(10): the gap between the grid and the confirm bar.
        mainPanel.Padding = new Padding(0, 0, 0, 10);
        panel.Controls.Add(mainPanel);

        //	The port-only replacement of the rebuilt GridBagLayout.
        m_grid.ColumnCount = 2;
        m_grid.RowCount = 0;
        m_grid.AutoSize = true;
        m_grid.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
        m_grid.Dock = DockStyle.Top;
        m_grid.BackColor = Color.Transparent;
        m_grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        m_grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        mainPanel.Controls.Add(m_grid);

        //	Java: panel.add(southPanel, BorderLayout.SOUTH); southPanel.add(confirmPanel, BorderLayout.NORTH).
        southPanel.Dock = DockStyle.Bottom;
        southPanel.Height = 32;
        confirmPanel.Dock = DockStyle.Top;
        southPanel.Controls.Add(confirmPanel);
        panel.Controls.Add(southPanel);

        //	Java: bUrl.setMargin(ConfirmPanel.s_insets); bUrl.setIcon(Env.getImageIcon("Online10.gif"));
        bUrl.Padding = ConfirmPanel.s_insets;
        bUrl.Image = s_onlineIcon;
        confirmPanel.AddComponent(bUrl);

        //	Java: confirmPanel.addActionListener(this). The ported ConfirmPanel does not wire its own buttons (like
        //	VLocatorDialog, the OK/Cancel buttons are connected explicitly).
        confirmPanel.AddActionListener(ActionPerformed);
        confirmPanel.WireButton(confirmPanel.GetOKButton(), ConfirmPanel.A_OK);
        confirmPanel.WireButton(confirmPanel.GetCancelButton(), ConfirmPanel.A_CANCEL);
        AcceptButton = confirmPanel.GetOKButton();
        CancelButton = confirmPanel.GetCancelButton();

        fCityAutoCompleter = new CityAutoCompleter(fCity, m_WindowNo);
    }

    /// <summary>
    /// Dynamic init and fill of the fields; called when the country changes (Java <c>initLocation</c>).
    /// </summary>
    private void InitLocation()
    {
        var country = m_location.GetCountry();
        if (country is null)
        {
            log.Severe("initLocation - no country for the location");
            return;
        }

        log.Fine(country.Name + ", Region=" + IsHasRegion(country) + " " + GetCaptureSequence(country)
            + ", C_Location_ID=" + m_location.C_Location_ID.ToString(CultureInfo.InvariantCulture));

        //	New Country.
        if (country.GetID() != s_oldCountry_ID)
        {
            fRegion.Items.Clear();
            if (IsHasRegion(country))
            {
                foreach (var regionRow in MRegion.GetRegions(Env.GetCtx(), country.GetID()))
                {
                    _ = fRegion.Items.Add(regionRow);
                }

                SetRegionLabel(country);
            }

            s_oldCountry_ID = m_location.C_Country_ID;
        }

        var region = m_location.GetRegion();
        if (m_location.C_Region_ID > 0 && region is not null && region.C_Country_ID == country.C_Country_ID)
        {
            SetComboSelectedItem(fRegion, region);
        }
        else
        {
            SetComboSelectedItem(fRegion, null);
            m_location.SetC_Region_ID(0);
        }

        if (IsHasRegion(country) && m_location.C_Region_ID > 0)
        {
        Env.SetContext(Env.GetCtx(), m_WindowNo, Env.TAB_INFO, "C_Region_ID",
                m_location.C_Region_ID.ToString(CultureInfo.InvariantCulture));
        }
        else
        {
        Env.SetContext(Env.GetCtx(), m_WindowNo, Env.TAB_INFO, "C_Region_ID", "0");
        }

        Env.SetContext(Env.GetCtx(), m_WindowNo, Env.TAB_INFO, "C_Country_ID",
            country.GetID().ToString(CultureInfo.InvariantCulture));

        fCityAutoCompleter!.FillList();

        BuildGrid(country);

        //	Fill it.
        if (m_location.C_Location_ID != 0)
        {
            fAddress1.Text = m_location.Address1 ?? string.Empty;
            fAddress2.Text = m_location.Address2 ?? string.Empty;
            fAddress3.Text = m_location.Address3 ?? string.Empty;
            fAddress4.Text = m_location.Address4 ?? string.Empty;
            fCity.Text = m_location.City ?? string.Empty;
            fPostal.Text = m_location.Postal ?? string.Empty;
            fPostalAdd.Text = m_location.Postal_Add ?? string.Empty;
            fieldLatitude.SetValue(m_location.Latitude);
            fieldLongitude.SetValue(m_location.Longitude);
            fieldAltitude.SetValue(m_location.Altitude);
            if (IsHasRegion(country))
            {
                SetRegionLabel(country);
                SetComboSelectedItem(fRegion, m_location.GetRegion());
            }

            if (!Equals(fCountry.SelectedItem, country))
            {
                SetComboSelectedItem(fCountry, country);
            }
        }

        //	Update UI (Java: pack()).
        PackDialog();
    }

    /// <summary>
    /// Rebuilds the address grid from the country's capture sequence (Java's inline GridBagLayout block in
    /// <c>initLocation</c>).
    /// </summary>
    /// <param name="country">the country whose sequence and flags are applied.</param>
    private void BuildGrid(MCountry country)
    {
        //	Java: mainPanel.removeAll(); add(Box.createVerticalStrut(5), gbc) at gridy 0.
        m_grid.Controls.Clear();
        m_grid.RowStyles.Clear();
        m_grid.RowCount = 0;
        AddSpacer(0);

        //	Sequence of City Postal Region - @P@ @C@ - @C@, @R@ @P@.
        var ds = GetCaptureSequence(country);
        if (string.IsNullOrEmpty(ds))
        {
            log.Severe("CaptureSequence empty - " + country);
            ds = string.Empty;	//	@C@,  @P@
        }

        isCityMandatory = false;
        isRegionMandatory = false;
        isAddress1Mandatory = false;
        isAddress2Mandatory = false;
        isAddress3Mandatory = false;
        isAddress4Mandatory = false;
        isPostalMandatory = false;
        isPostalAddMandatory = false;

        var line = 1;
        foreach (var s in ds.Split('@', StringSplitOptions.RemoveEmptyEntries))
        {
            if (s.StartsWith("CO", StringComparison.Ordinal))
            {
                //  Country Last.
                AddLine(line++, lCountry, fCountry);
                //	Disable online if this country doesn't have post code lookup.
                if (IsPostcodeLookup(country))
                {
                    AddLine(line++, lOnline, fOnline);
                }
            }
            else if (s.StartsWith("A1", StringComparison.Ordinal))
            {
                AddLine(line++, lAddress1, fAddress1);
                isAddress1Mandatory = s.EndsWith("!", StringComparison.Ordinal);
            }
            else if (s.StartsWith("A2", StringComparison.Ordinal))
            {
                AddLine(line++, lAddress2, fAddress2);
                isAddress2Mandatory = s.EndsWith("!", StringComparison.Ordinal);
            }
            else if (s.StartsWith("A3", StringComparison.Ordinal))
            {
                AddLine(line++, lAddress3, fAddress3);
                isAddress3Mandatory = s.EndsWith("!", StringComparison.Ordinal);
            }
            else if (s.StartsWith("A4", StringComparison.Ordinal))
            {
                AddLine(line++, lAddress4, fAddress4);
                isAddress4Mandatory = s.EndsWith("!", StringComparison.Ordinal);
            }
            else if (s.StartsWith("C", StringComparison.Ordinal))
            {
                AddLine(line++, lCity, fCity);
                isCityMandatory = s.EndsWith("!", StringComparison.Ordinal);
            }
            else if (s.StartsWith("P", StringComparison.Ordinal))
            {
                AddLine(line++, lPostal, fPostal);
                isPostalMandatory = s.EndsWith("!", StringComparison.Ordinal);
            }
            else if (s.StartsWith("A", StringComparison.Ordinal))
            {
                AddLine(line++, lPostalAdd, fPostalAdd);
                isPostalAddMandatory = s.EndsWith("!", StringComparison.Ordinal);
            }
            else if (s.StartsWith("R", StringComparison.Ordinal) && IsHasRegion(country))
            {
                AddLine(line++, lRegion, fRegion);
                isRegionMandatory = s.EndsWith("!", StringComparison.Ordinal);
            }
        }

        AddLine(line++, lLatitude, fieldLatitude);
        AddLine(line++, lLongitude, fieldLongitude);
        AddLine(line++, lAltitude, fieldAltitude);
    }

    /// <summary>
    /// Adds an empty grid row used as the top gap (Java <c>Box.createVerticalStrut(5)</c>).
    /// </summary>
    /// <param name="row">the row index.</param>
    private void AddSpacer(int row)
    {
        EnsureRow(row);
        var spacer = new Panel { Height = 5, Margin = Padding.Empty };
        m_grid.Controls.Add(spacer, 0, row);
        m_grid.SetColumnSpan(spacer, 2);
    }

    /// <summary>
    /// Adds a label/field pair as one grid row (Java <c>addLine</c>).
    /// </summary>
    /// <param name="line">the row index (zero based, as Java's <c>line</c>).</param>
    /// <param name="label">the label.</param>
    /// <param name="field">the field.</param>
    private void AddLine(int line, CLabel label, Control field)
    {
        EnsureRow(line);

        //	Label — Java: label.setHorizontalAlignment(SwingConstants.RIGHT); gbc.anchor = NORTHWEST.
        label.TextAlign = ContentAlignment.MiddleRight;
        label.AutoSize = true;
        label.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        label.Margin = labelInsets;
        m_grid.Controls.Add(label, 0, line);

        //	Field — Java: gbc.gridx = 1; fill = NONE.
        field.Margin = fieldInsets;
        field.Anchor = AnchorStyles.Left;
        m_grid.Controls.Add(field, 1, line);
    }

    /// <summary>Makes sure the grid has a row and a row style at <paramref name="row"/>.</summary>
    /// <param name="row">the row index.</param>
    private void EnsureRow(int row)
    {
        while (m_grid.RowCount <= row)
        {
            m_grid.RowCount++;
        }

        while (m_grid.RowStyles.Count < m_grid.RowCount)
        {
            m_grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        }
    }

    /// <summary>
    /// Sizes the dialog from the rebuilt grid and the confirm bar (Java's <c>pack()</c>).
    /// </summary>
    private void PackDialog()
    {
        PerformLayout();
        var gridSize = m_grid.GetPreferredSize(Size.Empty);
        var southHeight = Math.Max(32, southPanel.Height);
        ClientSize = new Size(Math.Max(320, gridSize.Width + 20), gridSize.Height + southHeight + 20);
    }

    /// <summary>
    /// Disposes the dialog; when the user cancelled on an existing location, the stored location is reloaded so the caller
    /// keeps the saved address (Java <c>dispose</c>).
    /// </summary>
    /// <param name="disposing"><see langword="true"/> when called from <see cref="Control.Dispose()"/>.</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing && !m_change && !m_location.Is_New())
        {
            m_location = new MLocation(m_location.GetCtx(), m_location.GetID(), null);
        }

        base.Dispose(disposing);
    }

    /// <summary>
    /// Action listener: OK/Cancel, country change (rebuild the layout), region change, postcode lookup and Google Maps (Java
    /// <c>actionPerformed</c>).
    /// </summary>
    /// <param name="actionCommand">the Java action command, or <see cref="ComboChangedCommand"/> for the combo events.</param>
    /// <param name="source">the control that raised the action, or <see langword="null"/>.</param>
    public void ActionPerformed(string? actionCommand, Control? source)
    {
        if (string.Equals(actionCommand, ConfirmPanel.A_OK, StringComparison.Ordinal))
        {
            inOKAction = true;

            var country = m_location.GetCountry();
            if (country is not null && IsHasRegion(country) && fRegion.SelectedItem is null)
            {
                var cityAutoCompleter = fCityAutoCompleter!;
                if (cityAutoCompleter.GetC_Region_ID() > 0
                    && cityAutoCompleter.GetC_Region_ID() != m_location.C_Region_ID)
                {
                    var cityRegion = MRegion.Get(Env.GetCtx(), cityAutoCompleter.GetC_Region_ID());
                    SetComboSelectedItem(fRegion, cityRegion);
                    m_location.SetRegion(cityRegion);
                }
            }

            var msg = ValidateOK();
            if (msg is not null)
            {
                var missing = Msg.ParseTranslation(Env.GetCtx(), msg);
                ADialog.Error(0, this, Msg.GetMsg(Env.GetCtx(), "FillMandatory", new object?[] { missing }));
                inOKAction = false;
                return;
            }

            if (ActionOK())
            {
                m_change = true;
                Dispose();
            }
            else
            {
                ADialog.Error(m_WindowNo, this, "CityNotFound");
            }

            inOKAction = false;
        }
        else if (string.Equals(actionCommand, ConfirmPanel.A_CANCEL, StringComparison.Ordinal))
        {
            m_change = false;
            Dispose();
        }

        //	Country Changed - display in new Format.
        else if (ReferenceEquals(source, fCountry))
        {
            inCountryAction = true;
            //	Modifier for Mouse selection is 16 - for any key selection 0 (Java).
            m_location.SetCountry(fCountry.SelectedItem as MCountry);
            InitLocation();
            _ = fCountry.Focus();	//	Allows to use Keyboard selection
            inCountryAction = false;
        }
        //	Region Changed.
        else if (ReferenceEquals(source, fRegion))
        {
            if (inCountryAction || inOKAction)
            {
                return;
            }

            m_location.SetRegion(fRegion.SelectedItem as MRegion);
            m_location.C_City_ID = 0;
            m_location.City = null;

            InitLocation();
            _ = fRegion.Focus();	//	Allows to use Keyboard selection
        }
        else if (ReferenceEquals(source, fOnline))
        {
            //	Check to see if we have a postcode lookup plugin for this country.
            var country = fCountry.SelectedItem as MCountry;
            if (country is not null && IsPostcodeLookup(country))
            {
                _ = LookupPostcode(country, fPostal.Text);
            }
        }
        else if (ReferenceEquals(source, bUrl))
        {
            //	Java: Env.startBrowser(DefaultContextProvider.GOOGLE_MAPS_URL_PREFIX + getCurrentLocation()).
            StartBrowser(DefaultContextProvider.GOOGLE_MAPS_URL_PREFIX + GetCurrentLocation());
        }
    }

    /// <summary>
    /// Checks the mandatory fields of the current capture sequence (Java <c>validate_OK</c>).
    /// </summary>
    /// <returns>the missing-field tokens, or <see langword="null"/> when everything required is filled.</returns>
    private string? ValidateOK()
    {
        var fields = string.Empty;
        if (isAddress1Mandatory && fAddress1.Text.Trim().Length == 0)
        {
            fields = fields + " " + "@Address1@, ";
        }

        if (isAddress2Mandatory && fAddress2.Text.Trim().Length == 0)
        {
            fields = fields + " " + "@Address2@, ";
        }

        if (isAddress3Mandatory && fAddress3.Text.Trim().Length == 0)
        {
            fields = fields + " " + "@Address3@, ";
        }

        if (isAddress4Mandatory && fAddress4.Text.Trim().Length == 0)
        {
            fields = fields + " " + "@Address4@, ";
        }

        if (isCityMandatory && fCity.Text.Trim().Length == 0)
        {
            fields = fields + " " + "@C_City_ID@, ";
        }

        if (isRegionMandatory && fRegion.SelectedItem is null)
        {
            fields = fields + " " + "@C_Region_ID@, ";
        }

        if (isPostalMandatory && fPostal.Text.Trim().Length == 0)
        {
            fields = fields + " " + "@Postal@, ";
        }

        if (isPostalAddMandatory && fPostalAdd.Text.Trim().Length == 0)
        {
            fields = fields + " " + "@PostalAdd@, ";
        }

        if (fields.Trim().Length > 0)
        {
            return fields[..^2];
        }

        return null;
    }

    /// <summary>
    /// OK — takes the entered values into the location, saves it and reports success (Java <c>action_OK</c>).
    /// </summary>
    /// <returns>whether the location was saved.</returns>
    private bool ActionOK()
    {
        m_location.Address1 = fAddress1.Text;
        m_location.Address2 = fAddress2.Text;
        m_location.Address3 = fAddress3.Text;
        m_location.Address4 = fAddress4.Text;
        m_location.City = fCity.Text;
        m_location.C_City_ID = fCityAutoCompleter!.GetC_City_ID();
        m_location.Postal = fPostal.Text;
        m_location.Postal_Add = fPostalAdd.Text;

        if (fieldLatitude.GetValue() is { } latitude)
        {
            m_location.Latitude = ToDecimal(latitude);
        }

        if (fieldLongitude.GetValue() is { } longitude)
        {
            m_location.Longitude = ToDecimal(longitude);
        }

        if (fieldAltitude.GetValue() is { } altitude)
        {
            m_location.Altitude = ToDecimal(altitude);
        }

        //  Country/Region
        m_location.SetCountry(fCountry.SelectedItem as MCountry);
        var country = m_location.GetCountry();
        if (country is not null && IsHasRegion(country))
        {
            m_location.SetRegion(fRegion.SelectedItem as MRegion);
        }
        else
        {
            m_location.SetC_Region_ID(0);
        }

        //	Save changes.
        return m_location.Save();
    }

    /// <summary>
    /// Whether the dialog result changed (Java <c>isChanged</c>).
    /// </summary>
    /// <returns>the flag.</returns>
    public bool IsChanged() => m_change;

    /// <summary>
    /// The edited location (Java <c>getValue</c>).
    /// </summary>
    /// <returns>the location.</returns>
    public MLocation GetValue() => m_location;

    /// <summary>
    /// Looks up a postcode through the country's address-lookup plugin and fills the address from the result (Java
    /// <c>lookupPostcode</c>).
    /// </summary>
    /// <param name="country">the country whose lookup class/credentials are used.</param>
    /// <param name="postcode">the postcode to look up.</param>
    /// <returns>an error text, or the empty string on success.</returns>
    private string LookupPostcode(MCountry country, string postcode)
    {
        //	Initialise the lookup class.
        AddressLookupInterface pcLookup;
        try
        {
            var lookupClassName = country.LookupClassName;
            var lookupType = string.IsNullOrEmpty(lookupClassName) ? null : Type.GetType(lookupClassName);
            if (lookupType is null)
            {
                return "lookupAddress(): " + lookupClassName;
            }

            if (Activator.CreateInstance(lookupType) is not AddressLookupInterface pcLookupTmp)
            {
                return "lookupAddress(): " + lookupClassName;
            }

            pcLookup = pcLookupTmp.NewInstance();
        }
        catch (Exception e)
        {
            //	Java: e.printStackTrace().
            Console.Error.WriteLine(e);
            return "lookupAddress(): " + e.Message;
        }

        //	Remove any spaces from the postcode and convert to upper case.
        postcode = postcode.Replace(" ", string.Empty, StringComparison.Ordinal).ToUpperInvariant();
        log.Fine("Looking up postcode: " + postcode);

        //	Lookup postcode on server.
        pcLookup.SetServerUrl(country.LookupUrl);
        pcLookup.SetClientID(country.LookupClientID);
        pcLookup.SetPassword(country.LookupPassword);
        if (pcLookup.LookupPostcode(postcode) == 1)
        {
            //	Success.
            FillLocation(pcLookup.GetAddressData(), country);
            _ = fAddress1.Focus();
        }
        else
        {
            return "Postcode Lookup Error";
        }

        return string.Empty;
    }

    /// <summary>
    /// Fills the location fields from the postcode lookup result (Java <c>fillLocation</c>).
    /// </summary>
    /// <param name="postcodeData">the lookup result keyed by postcode.</param>
    /// <param name="country">the country the result belongs to.</param>
    private void FillLocation(Dictionary<string, object?> postcodeData, MCountry country)
    {
        //	If it's not empty warn the user.
        if (fAddress1 is not null || fAddress2 is not null
            || fAddress3 is not null
            || fAddress4 is not null || fCity is not null)
        {
            const string warningMsg = "Existing address information will be overwritten. Proceed?";
            const string warningTitle = "Warning";
            if (MessageBox.Show(warningMsg, warningTitle, MessageBoxButtons.YesNo, MessageBoxIcon.Warning)
                == DialogResult.No)
            {
                return;
            }
        }

        var pcodeKeys = postcodeData.Keys.ToList();
        header = null;

        //	Allocate the header array.
        var headerValues = new object?[pcodeKeys.Count];
        header = headerValues;

        //	Need to check how many records returned.
        //	TODO - check number of records returns - size() method is incorrect (Java comment).
        if (pcodeKeys.Count > 2)
        {
            //	TODO: Implement ResultData Grid and get return (for premises level data).
            Console.WriteLine("Too many postcodes returned from Postcode Lookup - need to Implement ResultData");
        }
        else
        {
            //	Java consumes one key per outer iteration and reuses the outer index for the region search (quirk preserved).
            for (var i = 0; i < pcodeKeys.Count; i++)
            {
                var headerStr = pcodeKeys[i];
                headerValues[i] = headerStr;
                //	Overwrite the values in location field.
                if (postcodeData[headerStr] is not Postcode postcode || postcode is null)
                {
                    continue;
                }

                fAddress1!.Text = postcode.GetStreet1() ?? string.Empty;
                fAddress2!.Text = postcode.GetStreet2() ?? string.Empty;
                fAddress3!.Text = postcode.GetStreet3() ?? string.Empty;
                fAddress4!.Text = postcode.GetStreet4() ?? string.Empty;
                fCity!.Text = postcode.GetCity() ?? string.Empty;
                fPostal!.Text = postcode.GetPostcode() ?? string.Empty;

                //	Do region lookup.
                if (IsHasRegion(country))
                {
                    //	Get all regions for this country.
                    var regions = MRegion.GetRegions(country.GetCtx(), country.C_Country_ID);

                    //	If regions were loaded.
                    if (regions.Length > 0)
                    {
                        //	Loop through regions array to attempt a region match - don't finish loop if region found.
                        var found = false;
                        for (i = 0; i < regions.Length && !found; i++)
                        {
                            if (string.Equals(regions[i].Name, postcode.GetRegion(), StringComparison.Ordinal))
                            {
                                //	Found Region.
                                SetComboSelectedItem(fRegion, regions[i]);
                                log.Fine("Found region: " + regions[i].Name);
                                found = true;
                            }
                        }

                        if (!found)
                        {
                            //	Add new region.
                            var region = new MRegion(country, postcode.GetRegion());
                            if (region.Save())
                            {
                                log.Fine("Added new region from web service: " + postcode.GetRegion());
                                //	Clears cache — Java: Env.reset(false).
                                MRegion.ResetCache();
                                //	Reload regions to combo box.
                                fRegion = new CComboBoxEditable(ToItems(
                                    MRegion.GetRegions(Env.GetCtx(), country.C_Country_ID)));
                                //	Select region — Java passes the Postcode value, an existing Java quirk.
                                SetComboSelectedItem(fRegion, postcode);
                            }
                            else
                            {
                                log.Severe("Error saving new region: " + region.Name);
                            }
                        }
                    }
                    else
                    {
                        log.Severe("Region lookup failed for Country: " + country.Name);
                    }
                }
            }
        }
    }

    /// <summary>
    /// Takes the entered values into the location and returns its map search string (Java <c>getCurrentLocation</c>).
    /// </summary>
    /// <returns>the location text with spaces replaced by percent signs.</returns>
    private string GetCurrentLocation()
    {
        m_location.Address1 = fAddress1.Text;
        m_location.Address2 = fAddress2.Text;
        m_location.Address3 = fAddress3.Text;
        m_location.Address4 = fAddress4.Text;
        m_location.City = fCity.Text;
        m_location.Postal = fPostal.Text;
        m_location.Postal_Add = fPostalAdd.Text;
        //  Country/Region
        m_location.SetCountry(fCountry.SelectedItem as MCountry);
        var country = m_location.GetCountry();
        if (country is not null && IsHasRegion(country))
        {
            m_location.SetRegion(fRegion.SelectedItem as MRegion);
        }
        else
        {
            m_location.SetC_Region_ID(0);
        }

        return m_location.ToString().Replace(" ", "%", StringComparison.Ordinal);
    }

    /// <summary>Sets the region label from the country's translated region name, or the "Region" message (Java inline).</summary>
    /// <param name="country">the country.</param>
    private void SetRegionLabel(MCountry country)
    {
        var translation = GetRegionNameTranslation(country);
        if (!string.IsNullOrEmpty(translation) && translation.Trim().Length > 0)
        {
            lRegion.Text = translation;
        }
        else
        {
            lRegion.Text = Msg.GetMsg(Env.GetCtx(), "Region");
        }
    }

    /// <summary>
    /// Selects an item on an editable combo box (the local stand-in for Java's <c>JComboBox.setSelectedItem</c>: the ported
    /// <see cref="CComboBoxEditable"/> only sets <see cref="ListControl.SelectedItem"/> directly). A value that is not in
    /// the list is shown as its text, which is what an editable Swing combo did.
    /// </summary>
    /// <param name="combo">the combo box.</param>
    /// <param name="item">the item, or <see langword="null"/> to clear.</param>
    private static void SetComboSelectedItem(CComboBoxEditable combo, object? item)
    {
        if (item is not null && combo.Items.Contains(item))
        {
            combo.SelectedItem = item;
            return;
        }

        combo.SelectedIndex = -1;
        combo.Text = item?.ToString() ?? string.Empty;
    }

    /// <summary>Boxes the items for a <see cref="CComboBoxEditable"/> model array (Java's <c>Object[]</c> constructor).</summary>
    /// <typeparam name="T">the item type.</typeparam>
    /// <param name="items">the items.</param>
    /// <returns>the item array.</returns>
    private static object?[] ToItems<T>(IEnumerable<T> items) => items.Select(item => (object?)item).ToArray();

    /// <summary>
    /// The country's region-name translation — the local stand-in for the missing
    /// <c>MCountry.get_Translation(COLUMNNAME_RegionName)</c> overload (the ported <see cref="PO"/> needs the language
    /// argument).
    /// </summary>
    /// <param name="country">the country.</param>
    /// <returns>the translated region label, or <see langword="null"/>.</returns>
    private static string? GetRegionNameTranslation(MCountry country)
        => country.Get_Translation(MCountry.COLUMNNAME_RegionName, Env.GetAD_Language(Env.GetCtx()));

    /// <summary>The local stand-in for the missing <c>MCountry.isHasRegion()</c> (Java checks <c>"Y".equals(HasRegion)</c>).</summary>
    /// <param name="country">the country.</param>
    /// <returns>whether the country has regions.</returns>
    private static bool IsHasRegion(MCountry country) => country.HasRegion == "Y";

    /// <summary>The local stand-in for the missing <c>MCountry.isPostcodeLookup()</c>.</summary>
    /// <param name="country">the country.</param>
    /// <returns>whether the country has a postcode lookup.</returns>
    private static bool IsPostcodeLookup(MCountry country) => country.IsPostcodeLookup == "Y";

    /// <summary>The local stand-in for the missing <c>MCountry.getCaptureSequence()</c>.</summary>
    /// <param name="country">the country.</param>
    /// <returns>the capture sequence, or the empty string.</returns>
    private static string GetCaptureSequence(MCountry country) => country.CaptureSequence ?? string.Empty;

    /// <summary>Converts a <see cref="VNumber"/> value to the location's decimal coordinate (Java cast to <c>BigDecimal</c>).</summary>
    /// <param name="value">the boxed value.</param>
    /// <returns>the decimal value.</returns>
    private static decimal ToDecimal(object value) => value as decimal? ?? Convert.ToDecimal(value, CultureInfo.InvariantCulture);

    /// <summary>
    /// Opens a URL with the platform's default browser — the local stand-in for <c>Env.startBrowser(String)</c>, which the
    /// ported <see cref="Env"/> does not declare (see the type remarks).
    /// </summary>
    /// <param name="url">the URL to open.</param>
    private static void StartBrowser(string url)
        => System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url) { UseShellExecute = true });

    /// <summary>Forwards the country combo's committed selection to <see cref="ActionPerformed"/>.</summary>
    /// <param name="sender">the combo box.</param>
    /// <param name="e">the event arguments.</param>
    private void OnCountryChanged(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        ActionPerformed(ComboChangedCommand, fCountry);
    }

    /// <summary>Forwards the region combo's committed selection to <see cref="ActionPerformed"/>.</summary>
    /// <param name="sender">the combo box.</param>
    /// <param name="e">the event arguments.</param>
    private void OnRegionChanged(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        ActionPerformed(ComboChangedCommand, fRegion);
    }

    /// <summary>Forwards the online button's click to <see cref="ActionPerformed"/>.</summary>
    /// <param name="sender">the button.</param>
    /// <param name="e">the event arguments.</param>
    private void OnOnlineClick(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        ActionPerformed(null, fOnline);
    }

    /// <summary>Forwards the Google Maps button's click to <see cref="ActionPerformed"/>.</summary>
    /// <param name="sender">the button.</param>
    /// <param name="e">the event arguments.</param>
    private void OnUrlClick(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        ActionPerformed(null, bUrl);
    }
}
