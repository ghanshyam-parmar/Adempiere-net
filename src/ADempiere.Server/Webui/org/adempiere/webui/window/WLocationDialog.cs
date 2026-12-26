using System.Globalization;
using Compiere.Model;
using Compiere.Util;
using Component = org.adempiere.webui.component;
using ZkEvent = org.adempiere.webui.@event.ZkEvent;
using LogLevel = Compiere.Util.LogLevel;

namespace org.adempiere.webui.window;

/// <summary>
/// Port of <c>org.adempiere.webui.window.WLocationDialog</c> (748 J): the location dialog box (address lines, city,
/// postal, region, country and latitude/longitude/altitude) that edits and saves a <see cref="MLocation"/>. Based upon
/// VLocationDialog written by Jorg Janke; ZK version by Sendy Yagambrum.
/// </summary>
/// <remarks>
/// <para><b>Ported:</b> the whole dialog behaviour - <c>initComponents</c> (labels, text boxes, city auto-completer,
/// region/country list boxes, number boxes, OK/Cancel/Map/Route buttons, grid), <c>init</c> (one row per field plus the
/// map/route link panel and the button panel), <c>addComponents</c> / <c>initLocation</c> (country/region list rebuild,
/// capture-sequence parsing with the mandatory flags, field fill, TAB_INFO context), <c>setCountry</c>, <c>setRegion</c>,
/// <c>isChanged</c>, <c>getValue</c>, <c>onEvent</c> (OK validation + save, Cancel, Map URL, Route URL, country change,
/// region change), <c>validate_OK</c>, <c>action_OK</c> and <c>dispose</c> (reload from DB when cancelled).</para>
/// <para><b>ZK stand-ins:</b> the ZK widgets are the minimal state stand-ins of <c>org.adempiere.webui.component</c>
/// (<see cref="Component.Window"/>, <see cref="Component.Grid"/>, <see cref="Component.Rows"/>,
/// <see cref="Component.Row"/>, <see cref="Component.Label"/>, <see cref="Component.Listbox"/>,
/// <see cref="Component.ListItem"/>, <see cref="Component.Textbox"/>, <see cref="Component.NumberBox"/>,
/// <see cref="Component.Button"/>, <see cref="Component.Panel"/> and <see cref="WAutoCompleterCity"/>). The component
/// tree is built and kept as state exactly as in Java, but ZK rendering, the browser DOM and the modal window
/// lifecycle are not ported; <c>setClosable</c>/<c>setBorder</c>/<c>setAttribute("mode", "modal")</c> only record
/// that state. Live ZK event dispatch is not available either: <c>onEvent(object?)</c> mirrors Java's
/// <c>onEvent(Event)</c> and receives a <see cref="ZkEvent"/> (its <c>getTarget()</c> is matched against the buttons
/// and list boxes) or the target component directly (as the other ported dialogs do).</para>
/// <para><b>Substitutions:</b></para>
/// <list type="bullet">
/// <item>ZK <c>Component.getParent()</c> is not exposed by the ported field widgets, so the row built for each field in
/// <c>init()</c> is remembered in <c>rowsByField</c>; <c>addComponents</c> appends those rows to the grid in capture
/// sequence order (which is what Java's <c>(Row) field.getParent()</c> achieves).</item>
/// <item><c>Grid.getRows()</c> / <c>Rows.getChildren()</c> exist on the stand-ins after this port (small additive
/// members); <c>mainPanel.getRows().getChildren().clear()</c> is mapped to the same calls.</item>
/// <item><c>Listbox.getChildren()</c> is not on the stand-in, so <c>setCountry</c>/<c>setRegion</c> iterate
/// <c>getItems()</c> and the region rebuild clears <c>getItems()</c>. Clearing the items also resets the selection
/// index to -1, which is what ZK's <c>getChildren().clear()</c> does implicitly when the selected Listitem is
/// detached.</item>
/// <item><c>MCountry.isHasRegion()</c> / <c>getCaptureSequence()</c> are generated column properties in the port
/// (<c>HasRegion == "Y"</c>, <c>CaptureSequence</c>); <c>get_Translation(COLUMNNAME_RegionName)</c> is
/// <c>Get_Translation(MCountry.COLUMNNAME_RegionName, Env.GetAD_Language(Env.GetCtx()))</c>, the same mapping the
/// WinForms VLocationDialog port uses. <c>MLocation.getCountry()/getRegion()/setCountry()/setRegion()/
/// setC_Region_ID()/save()/is_new()</c> are <c>GetCountry()/GetRegion()/SetCountry()/SetRegion()/SetC_Region_ID()/
/// Save()/Is_New()</c>; <c>getC_Location_ID()</c>, <c>getC_Country_ID()</c>, address and decimal fields are the
/// generated properties of <c>X_C_Location</c>.</item>
/// <item><c>Optional.ofNullable(field.getValue()).ifPresent(...)</c> becomes an <c>is { }</c> pattern (the ported
/// <c>NumberBox.getValue()</c> returns <c>decimal?</c>).</item>
/// <item><c>MLocation.LOCATION_MAPS_URL_PREFIX == null</c> / <c>!= null</c>: the ported <c>MLocation</c> normalises the
/// <c>MSysConfig</c> value to <c>""</c> instead of <c>null</c>, so the port uses <c>string.IsNullOrEmpty(...)</c> for the
/// same "not configured" test.</item>
/// <item><c>Env.startBrowser(String)</c> is not part of the ported <c>Env</c>: <see cref="startBrowser"/> starts the URL
/// with the platform shell (<see cref="System.Diagnostics.Process.Start(System.Diagnostics.ProcessStartInfo)"/> with
/// <c>UseShellExecute</c>), the substitution the WinForms VLocationDialog uses. A failure keeps Java's
/// <c>catch (Exception) -&gt; FDialog.warn(0, this, "URLnotValid", message)</c> path.</item>
/// <item><c>FDialog.warn(0, this, "URLnotValid", message)</c> uses the additive component overload of the ported
/// <see cref="FDialog"/>; <c>FDialog.error(0, this, "CityNotFound")</c> maps to the ported
/// <c>error(int, String)</c> overload (same message/title state), and <c>FDialog.error(0, this, "FillMandatory",
/// ...)</c> uses the existing four-argument overload. The ported <c>FDialog</c> records the last message/title instead
/// of showing a ZK message box.</item>
/// <item><c>StringTokenizer(ds, "@", false)</c> becomes <c>ds.Split('@', StringSplitOptions.RemoveEmptyEntries)</c>
/// (both skip empty tokens). <c>String.valueOf(...)</c> becomes
/// <c>ToString(CultureInfo.InvariantCulture)</c>. <c>java.util.logging.Level.SEVERE</c> becomes
/// <see cref="LogLevel.Severe"/>.</item>
/// <item>Null-safety: Java dereferences <c>getCountry()</c>, <c>getSelectedItem()</c> and the text-box texts without
/// checks. The port keeps the same control flow but guards the cases where the stand-in/DB can yield
/// <see langword="null"/> (no country, no organization info, no selected item, no text) instead of throwing; the Java
/// behaviour is unchanged whenever those values are present.</item>
/// <item>Java's quirks are preserved: <c>action_OK</c> does not write <c>txtPostalAdd</c> back to
/// <c>location.Postal_Add</c> (only the postal, city and address fields are copied), the initial region list is built
/// twice (constructor loop + <c>initLocation</c> when the country differs from <c>oldCountryId</c>), and
/// <c>lblZip</c> is created but never used. <c>serialVersionUID</c> becomes
/// <see cref="SerialVersionUid"/>.</item>
/// </list>
/// </remarks>
public class WLocationDialog : Component.Window
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = -8511642461845783366L;

    /// <summary>Label style (Java <c>LABEL_STYLE</c>).</summary>
    private const string LABEL_STYLE = "white-space: nowrap;";

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(WLocationDialog));

    /// <summary>The "route" key (Java <c>TO_ROUTE</c>).</summary>
    private static readonly string TO_ROUTE = Msg.GetMsg(Env.GetCtx(), "Route");

    /// <summary>The "to link" key (Java <c>TO_LINK</c>).</summary>
    private static readonly string TO_LINK = Msg.GetMsg(Env.GetCtx(), "Map");

    private Component.Label? lblAddress1;
    private Component.Label? lblAddress2;
    private Component.Label? lblAddress3;
    private Component.Label? lblAddress4;
    private Component.Label? lblCity;
    private Component.Label? lblZip;
    private Component.Label? lblRegion;
    private Component.Label? lblPostal;
    private Component.Label? lblPostalAdd;
    private Component.Label? lblCountry;

    private Component.Label? lblLatitude;

    private Component.Label? lblLongitude;

    private Component.Label? lblAltitude;

    private Component.Textbox? txtAddress1;
    private Component.Textbox? txtAddress2;
    private Component.Textbox? txtAddress3;
    private Component.Textbox? txtAddress4;
    private WAutoCompleterCity? txtCity;
    private Component.Textbox? txtPostal;
    private Component.Textbox? txtPostalAdd;

    private Component.Listbox? lstRegion;
    private Component.Listbox? lstCountry;

    private Component.NumberBox? fieldLatitude;

    private Component.NumberBox? fieldLongitude;

    private Component.NumberBox? fieldAltitude;

    private Component.Button? btnOk;
    private Component.Button? btnCancel;
    private Component.Grid? mainPanel;

    private bool change;
    private MLocation location;
    private int countryId;
    private int oldCountryId;

    private readonly int windowNo = 0;

    private bool isCityMandatory;
    private bool isRegionMandatory;
    private bool isAddress1Mandatory;
    private bool isAddress2Mandatory;
    private bool isAddress3Mandatory;
    private bool isAddress4Mandatory;
    private bool isPostalMandatory;
    private bool isPostalAddMandatory;

    private bool inCountryAction;
    private bool inOKAction;

    private Component.Button? toLink;
    private Component.Button? toRoute;

    /// <summary>The row created for each field in <c>init()</c> (the substitute for ZK <c>field.getParent()</c>).</summary>
    private readonly Dictionary<object, Component.Row> rowsByField = new(ReferenceEqualityComparer.Instance);

    /// <summary>The location (Java <c>getValue()</c>).</summary>
    public MLocation Value => location;

    /// <summary>changed (Java <c>isChanged()</c>).</summary>
    public bool changed => change;

    /// <summary>Java ctor <c>WLocationDialog(String title, MLocation location)</c>: builds the dialog. The title argument
    /// is overwritten with the <c>LocationNew</c>/<c>LocationUpdate</c> message, exactly as in Java.</summary>
    /// <param name="title">the dialog title (always overwritten by the location message).</param>
    /// <param name="location">the location to edit; <see langword="null"/> creates a new one.</param>
    public WLocationDialog(string? title, MLocation? location)
    {
        this.location = location ?? new MLocation(Env.GetCtx(), 0, null);
        //  Overwrite title
        if (this.location.C_Location_ID == 0)
        {
            Title = Msg.GetMsg(Env.GetCtx(), "LocationNew");
        }
        else
        {
            Title = Msg.GetMsg(Env.GetCtx(), "LocationUpdate");
        }

        //
        // Reset TAB_INFO context
        Env.SetContext(Env.GetCtx(), windowNo, Env.TAB_INFO, "C_Region_ID", null);
        Env.SetContext(Env.GetCtx(), windowNo, Env.TAB_INFO, "C_Country_ID", null);
        //
        initComponents();
        init();
        //      Current Country
        foreach (var country in MCountry.GetCountries(Env.GetCtx()))
        {
            lstCountry!.appendItem(country.ToString(), country);
        }

        setCountry();
        lstCountry!.addEventListener("onSelect", this);
        lstRegion!.addEventListener("onSelect", this);
        countryId = this.location.C_Country_ID;
        //  Current Region
        _ = lstRegion.appendItem("", (object?)null);
        foreach (var region in MRegion.GetRegions(Env.GetCtx(), countryId))
        {
            _ = lstRegion.appendItem(region.Name, region);
        }

        var locationCountry = this.location.GetCountry();
        if (isHasRegion(locationCountry))
        {
            var regionName = locationCountry!.Get_Translation(MCountry.COLUMNNAME_RegionName, Env.GetAD_Language(Env.GetCtx()));
            if (regionName != null && regionName.Trim().Length > 0)
            {
                lblRegion!.setValue(regionName);
            }
            else
            {
                lblRegion!.setValue(Msg.GetMsg(Env.GetCtx(), "Region"));
            }
        }

        setRegion();
        initLocation();
        //
        this.setWidth("290px");
        this.setClosable(true);
        this.setBorder("normal");
        this.setAttribute("mode", "modal");
    }

    /// <summary>Java <c>initComponents()</c>: creates the labels, fields, list boxes, number boxes, buttons and grid.</summary>
    private void initComponents()
    {
        lblAddress1 = new Component.Label(Msg.GetElement(Env.GetCtx(), "Address1"));
        lblAddress1.setStyle(LABEL_STYLE);
        lblAddress2 = new Component.Label(Msg.GetElement(Env.GetCtx(), "Address2"));
        lblAddress2.setStyle(LABEL_STYLE);
        lblAddress3 = new Component.Label(Msg.GetElement(Env.GetCtx(), "Address3"));
        lblAddress3.setStyle(LABEL_STYLE);
        lblAddress4 = new Component.Label(Msg.GetElement(Env.GetCtx(), "Address4"));
        lblAddress4.setStyle(LABEL_STYLE);
        lblCity = new Component.Label(Msg.GetMsg(Env.GetCtx(), "City"));
        lblCity.setStyle(LABEL_STYLE);
        lblZip = new Component.Label(Msg.GetMsg(Env.GetCtx(), "Postal"));
        lblZip.setStyle(LABEL_STYLE);
        lblRegion = new Component.Label(Msg.GetMsg(Env.GetCtx(), "Region"));
        lblRegion.setStyle(LABEL_STYLE);
        lblPostal = new Component.Label(Msg.GetMsg(Env.GetCtx(), "Postal"));
        lblPostal.setStyle(LABEL_STYLE);
        lblPostalAdd = new Component.Label(Msg.GetMsg(Env.GetCtx(), "PostalAdd"));
        lblPostalAdd.setStyle(LABEL_STYLE);
        lblCountry = new Component.Label(Msg.GetMsg(Env.GetCtx(), "Country"));
        lblCountry.setStyle(LABEL_STYLE);

        lblLatitude = new Component.Label(Msg.GetMsg(Env.GetCtx(), "Latitude"));
        lblLatitude.setStyle(LABEL_STYLE);

        lblLongitude = new Component.Label(Msg.GetMsg(Env.GetCtx(), "Longitude"));
        lblLongitude.setStyle(LABEL_STYLE);

        lblAltitude = new Component.Label(Msg.GetMsg(Env.GetCtx(), "Altitude"));
        lblAltitude.setStyle(LABEL_STYLE);

        txtAddress1 = new Component.Textbox();
        txtAddress1.setCols(20);
        txtAddress2 = new Component.Textbox();
        txtAddress2.setCols(20);
        txtAddress3 = new Component.Textbox();
        txtAddress3.setCols(20);
        txtAddress4 = new Component.Textbox();
        txtAddress4.setCols(20);

        //autocomplete City
        txtCity = new WAutoCompleterCity(windowNo);
        txtCity.setCols(20);
        txtCity.setAutodrop(true);
        txtCity.setAutocomplete(true);
        txtCity.addEventListener("onChanging", this);
        //txtCity

        txtPostal = new Component.Textbox();
        txtPostal.setCols(20);
        txtPostalAdd = new Component.Textbox();
        txtPostalAdd.setCols(20);

        lstRegion = new Component.Listbox();
        lstRegion.setMold("select");
        lstRegion.setWidth("154px");
        lstRegion.setRows(0);

        lstCountry = new Component.Listbox();
        lstCountry.setMold("select");
        lstCountry.setWidth("154px");
        lstCountry.setRows(0);

        fieldLatitude = new Component.NumberBox(false);
        fieldLatitude.setValue(decimal.Zero);

        fieldLongitude = new Component.NumberBox(false);
        fieldLongitude.setValue(decimal.Zero);

        fieldAltitude = new Component.NumberBox(false);
        fieldAltitude.setValue(decimal.Zero);

        btnOk = new Component.Button();
        btnOk.setImage("/images/Ok16.png");
        btnOk.addEventListener("onClick", this);
        btnCancel = new Component.Button();
        btnCancel.setImage("/images/Cancel16.png");
        btnCancel.addEventListener("onClick", this);

        toLink = new Component.Button(TO_LINK);
        toLink.setImage("/images/Online10.png");
        toLink.addEventListener("onClick", this);

        toRoute = new Component.Button(TO_ROUTE);
        toRoute.setImage("/images/Route10.png");
        toRoute.addEventListener("onClick", this);

        mainPanel = Component.GridFactory.newGridLayout();
        mainPanel.setStyle("padding:5px");
    }

    /// <summary>Java <c>init()</c>: builds one row per field (remembering the row for the field so <c>initLocation</c>
    /// can append it), the links panel and the button panel, and attaches them to the window.</summary>
    private void init()
    {
        _ = createRow(lblAddress1!, txtAddress1!);
        _ = createRow(lblAddress2!, txtAddress2!);
        _ = createRow(lblAddress3!, txtAddress3!);
        _ = createRow(lblAddress4!, txtAddress4!);
        _ = createRow(lblCity!, txtCity!);
        _ = createRow(lblPostal!, txtPostal!);
        _ = createRow(lblPostalAdd!, txtPostalAdd!);
        _ = createRow(lblRegion!, lstRegion!);
        _ = createRow(lblCountry!, lstCountry!);
        _ = createRow(lblLatitude!, fieldLatitude!);
        _ = createRow(lblLongitude!, fieldLongitude!);
        _ = createRow(lblAltitude!, fieldAltitude!);

        var pnlLinks = new Component.Panel();
        pnlLinks.appendChild(toLink);
        if (string.IsNullOrEmpty(MLocation.LOCATION_MAPS_URL_PREFIX))
        {
            toLink!.setVisible(false);
        }

        pnlLinks.appendChild(toRoute);
        if (string.IsNullOrEmpty(MLocation.LOCATION_MAPS_ROUTE_PREFIX))
        {
            toRoute!.setVisible(false);
        }

        pnlLinks.setWidth("100%");
        pnlLinks.setStyle("text-align:left");

        var pnlButton = new Component.Panel();
        pnlButton.appendChild(btnOk);
        pnlButton.appendChild(btnCancel);
        pnlButton.setWidth("100%");
        pnlButton.setStyle("text-align:right");

        this.appendChild(mainPanel);
        if (!string.IsNullOrEmpty(MLocation.LOCATION_MAPS_URL_PREFIX) || !string.IsNullOrEmpty(MLocation.LOCATION_MAPS_ROUTE_PREFIX))
        {
            this.appendChild(pnlLinks);
        }

        this.appendChild(pnlButton);
    }

    /// <summary>Creates the row for a label/field pair and remembers it under the field (the substitute for the ZK
    /// <c>field.getParent()</c> lookup used by <c>initLocation</c>).</summary>
    private Component.Row createRow(Component.Label label, object field)
    {
        var row = new Component.Row();
        row.appendChild(label.rightAlign());
        row.appendChild(field);
        rowsByField[field] = row;
        return row;
    }

    /// <summary>The row created for a field (Java <c>(Row) field.getParent()</c>).</summary>
    private Component.Row getRow(object field) => rowsByField[field];

    /// <summary>Dynamically add a row to the Location dialog box (Java <c>addComponents(Row)</c>).</summary>
    /// <param name="row">the row to add.</param>
    private void addComponents(Component.Row row)
    {
        if (mainPanel!.getRows() is not null)
        {
            row.setParent(mainPanel.getRows());
        }
        else
        {
            row.setParent(mainPanel.newRows());
        }
    }

    /// <summary>Java <c>initLocation()</c>: rebuilds the grid rows in the country's capture-sequence order, rebuilds
    /// the region list on a country change, sets the mandatory flags, resets the region context and fills the fields
    /// from the location when it is an existing record.</summary>
    private void initLocation()
    {
        if (mainPanel!.getRows() is not null)
        {
            mainPanel.getRows()!.getChildren().Clear();
        }

        var country = location.GetCountry();
        log.Fine((country?.Name ?? string.Empty) + ", Region=" + isHasRegion(country) + " " + (country?.CaptureSequence ?? string.Empty)
                + ", C_Location_ID=" + location.C_Location_ID);
        //  new Country
        if (location.C_Country_ID != oldCountryId)
        {
            lstRegion!.getItems().Clear();
            lstRegion.setSelectedIndex(-1);
            if (isHasRegion(country))
            {
                _ = lstRegion.appendItem("", (object?)null);
                foreach (var region in MRegion.GetRegions(Env.GetCtx(), country!.C_Country_ID))
                {
                    _ = lstRegion.appendItem(region.Name, region);
                }

                var locCountry = location.GetCountry();
                var regionName = locCountry?.Get_Translation(MCountry.COLUMNNAME_RegionName, Env.GetAD_Language(Env.GetCtx()));
                if (regionName != null && regionName.Trim().Length > 0)
                {
                    lblRegion!.setValue(regionName);
                }
                else
                {
                    lblRegion!.setValue(Msg.GetMsg(Env.GetCtx(), "Region"));
                }
            }

            oldCountryId = location.C_Country_ID;
        }

        if (location.C_Region_ID > 0 && country is not null
            && location.GetRegion()?.C_Country_ID == country.C_Country_ID)
        {
            setRegion();
        }
        else
        {
            lstRegion!.setSelectedItem(null);
            location.SetC_Region_ID(0);
        }

        if (isHasRegion(country) && location.C_Region_ID > 0)
        {
            Env.SetContext(Env.GetCtx(), windowNo, Env.TAB_INFO, "C_Region_ID",
                location.C_Region_ID.ToString(CultureInfo.InvariantCulture));
        }
        else
        {
            Env.SetContext(Env.GetCtx(), windowNo, Env.TAB_INFO, "C_Region_ID", "0");
        }

        Env.SetContext(Env.GetCtx(), windowNo, Env.TAB_INFO, "C_Country_ID",
            country is not null ? country.C_Country_ID.ToString(CultureInfo.InvariantCulture) : "0");

        txtCity!.fillList();

        //      sequence of City Postal Region - @P@ @C@ - @C@, @R@ @P@
        var ds = country?.CaptureSequence;
        if (string.IsNullOrEmpty(ds))
        {
            log.Log(LogLevel.Severe, "CaptureSequence empty - " + country);
            ds = "";    //  @C@,  @P@
        }

        isCityMandatory = false;
        isRegionMandatory = false;
        isAddress1Mandatory = false;
        isAddress2Mandatory = false;
        isAddress3Mandatory = false;
        isAddress4Mandatory = false;
        isPostalMandatory = false;
        isPostalAddMandatory = false;
        foreach (var s in ds!.Split('@', StringSplitOptions.RemoveEmptyEntries))
        {
            if (s.StartsWith("CO", StringComparison.Ordinal))
            {
                //  Country Last
                addComponents(getRow(lstCountry!));
                // TODO: Add Online
                // if (m_location.getCountry().isPostcodeLookup()) {
                //     addLine(line++, lOnline, fOnline);
                // }
            }
            else if (s.StartsWith("A1", StringComparison.Ordinal))
            {
                addComponents(getRow(txtAddress1!));
                isAddress1Mandatory = s.EndsWith("!", StringComparison.Ordinal);
            }
            else if (s.StartsWith("A2", StringComparison.Ordinal))
            {
                addComponents(getRow(txtAddress2!));
                isAddress2Mandatory = s.EndsWith("!", StringComparison.Ordinal);
            }
            else if (s.StartsWith("A3", StringComparison.Ordinal))
            {
                addComponents(getRow(txtAddress3!));
                isAddress3Mandatory = s.EndsWith("!", StringComparison.Ordinal);
            }
            else if (s.StartsWith("A4", StringComparison.Ordinal))
            {
                addComponents(getRow(txtAddress4!));
                isAddress4Mandatory = s.EndsWith("!", StringComparison.Ordinal);
            }
            else if (s.StartsWith("C", StringComparison.Ordinal))
            {
                addComponents(getRow(txtCity!));
                isCityMandatory = s.EndsWith("!", StringComparison.Ordinal);
            }
            else if (s.StartsWith("P", StringComparison.Ordinal))
            {
                addComponents(getRow(txtPostal!));
                isPostalMandatory = s.EndsWith("!", StringComparison.Ordinal);
            }
            else if (s.StartsWith("A", StringComparison.Ordinal))
            {
                addComponents(getRow(txtPostalAdd!));
                isPostalAddMandatory = s.EndsWith("!", StringComparison.Ordinal);
            }
            else if (s.StartsWith("R", StringComparison.Ordinal) && isHasRegion(location.GetCountry()))
            {
                addComponents(getRow(lstRegion!));
                isRegionMandatory = s.EndsWith("!", StringComparison.Ordinal);
            }
        }

        addComponents(getRow(fieldLatitude!));
        addComponents(getRow(fieldLongitude!));
        addComponents(getRow(fieldAltitude!));

        //      Fill it
        if (location.C_Location_ID != 0)
        {
            txtAddress1!.setText(location.Address1);
            txtAddress2!.setText(location.Address2);
            txtAddress3!.setText(location.Address3);
            txtAddress4!.setText(location.Address4);
            txtCity.setText(location.City);
            txtPostal!.setText(location.Postal);
            txtPostalAdd!.setText(location.Postal_Add);

            fieldLatitude!.setValue(location.Latitude);
            fieldLongitude!.setValue(location.Longitude);
            fieldAltitude!.setValue(location.Altitude);

            var locCountry = location.GetCountry();
            if (isHasRegion(locCountry))
            {
                var regionName = locCountry!.Get_Translation(MCountry.COLUMNNAME_RegionName, Env.GetAD_Language(Env.GetCtx()));
                if (regionName != null && regionName.Trim().Length > 0)
                {
                    lblRegion!.setValue(regionName);
                }
                else
                {
                    lblRegion!.setValue(Msg.GetMsg(Env.GetCtx(), "Region"));
                }

                setRegion();
            }

            setCountry();
        }
    }

    /// <summary>Java <c>setCountry()</c>: selects the location's country in the country list box.</summary>
    private void setCountry()
    {
        foreach (var listitem in lstCountry!.getItems())
        {
            if (Equals(location.GetCountry(), listitem.Value))
            {
                lstCountry.setSelectedItem(listitem);
            }
        }
    }

    /// <summary>Java <c>setRegion()</c>: selects the location's region in the region list box (or clears the selection).</summary>
    private void setRegion()
    {
        var region = location.GetRegion();
        if (region is not null)
        {
            foreach (var listitem in lstRegion!.getItems())
            {
                if (Equals(region, listitem.Value))
                {
                    lstRegion.setSelectedItem(listitem);
                }
            }
        }
        else
        {
            lstRegion!.setSelectedItem(null);
        }
    }

    /// <summary>Java <c>isChanged()</c>: whether the location was saved by the OK action.</summary>
    /// <returns>true, if changed.</returns>
    public bool isChanged() => change;

    /// <summary>Java <c>getValue()</c>: the edited location (reloaded from DB on cancel, see <see cref="dispose"/>).</summary>
    /// <returns>the location.</returns>
    public MLocation getValue() => location;

    /// <summary>Java <c>onEvent(Event event)</c>: OK validates and saves the location, Cancel closes without saving,
    /// Map/Route open the map URLs, a country selection changes the country (clearing city and rebuilding the rows) and
    /// a region selection changes the region (clearing city and rebuilding) except while a country/OK action is being
    /// processed. The event may be a <see cref="ZkEvent"/> (its target is matched) or the target component itself.</summary>
    /// <param name="e">the event (or the event target).</param>
    public void onEvent(object? e)
    {
        var target = e is ZkEvent zkEvent ? zkEvent.getTarget() : e;
        if (Equals(btnOk, target))
        {
            inOKAction = true;

            var locCountry = location.GetCountry();
            if (isHasRegion(locCountry) && lstRegion!.getSelectedItem() is null)
            {
                if (txtCity!.getC_Region_ID() > 0 && txtCity.getC_Region_ID() != location.C_Region_ID)
                {
                    location.SetRegion(MRegion.Get(Env.GetCtx(), txtCity.getC_Region_ID()));
                    setRegion();
                }
            }

            var msg = validate_OK();
            if (msg is not null)
            {
                FDialog.error(0, this, "FillMandatory", Msg.ParseTranslation(Env.GetCtx(), msg));
                inOKAction = false;
                return;
            }

            if (action_OK())
            {
                change = true;
                inOKAction = false;
                this.dispose();
            }
            else
            {
                FDialog.error(0, this, "CityNotFound");
            }

            inOKAction = false;
        }
        else if (Equals(btnCancel, target))
        {
            change = false;
            this.dispose();
        }
        else if (Equals(toLink, target))
        {
            var urlString = MLocation.GetMapUrl(location);
            try
            {
                startBrowser(urlString + "&output=embed");
            }
            catch (Exception ex)
            {
                FDialog.warn(0, this, "URLnotValid", ex.Message);
            }
        }
        else if (Equals(toRoute, target))
        {
            var orgId = Env.GetAD_Org_ID(Env.GetCtx());
            if (orgId != 0)
            {
                var orgInfo = MOrgInfo.Get(Env.GetCtx(), orgId, null);
                if (orgInfo is null)
                {
                    log.Warning("No Organization Info for AD_Org_ID=" + orgId);
                    return;
                }

                var orgLocation = new MLocation(Env.GetCtx(), orgInfo.C_Location_ID, null);
                var urlString = MLocation.GetRouteUrl(orgLocation, location);
                try
                {
                    startBrowser(urlString + "&output=embed");
                }
                catch (Exception ex)
                {
                    FDialog.warn(0, this, "URLnotValid", ex.Message);
                }
            }
        }
        //  Country Changed - display in new Format
        else if (Equals(lstCountry, target))
        {
            inCountryAction = true;
            var c = lstCountry!.getSelectedItem()?.Value as MCountry;
            if (c is not null)
            {
                location.SetCountry(c);
                location.C_City_ID = 0;
                location.City = null;
                //  refresh
                initLocation();
            }

            inCountryAction = false;
        }
        //  Region Changed
        else if (Equals(lstRegion, target))
        {
            if (inCountryAction || inOKAction)
            {
                return;
            }

            var r = lstRegion!.getSelectedItem()?.Value as MRegion;
            location.SetRegion(r);
            location.C_City_ID = 0;
            location.City = null;
            //  refresh
            initLocation();
        }
    }

    // LCO - address 1, region and city required
    /// <summary>Java <c>validate_OK()</c>: builds the missing-mandatory-fields message from the capture-sequence flags.</summary>
    /// <returns>the message token list (e.g. " @Address1@, @C_Region_ID@") or <see langword="null"/> when valid.</returns>
    private string? validate_OK()
    {
        var fields = "";
        if (isAddress1Mandatory && (txtAddress1!.getText() ?? string.Empty).Trim().Length == 0)
        {
            fields = fields + " " + "@Address1@, ";
        }

        if (isAddress2Mandatory && (txtAddress2!.getText() ?? string.Empty).Trim().Length == 0)
        {
            fields = fields + " " + "@Address2@, ";
        }

        if (isAddress3Mandatory && (txtAddress3!.getText() ?? string.Empty).Trim().Length == 0)
        {
            fields = fields + " " + "@Address3@, ";
        }

        if (isAddress4Mandatory && (txtAddress4!.getText() ?? string.Empty).Trim().Length == 0)
        {
            fields = fields + " " + "@Address4@, ";
        }

        if (isCityMandatory && (txtCity!.getValue() ?? string.Empty).Trim().Length == 0)
        {
            fields = fields + " " + "@C_City_ID@, ";
        }

        if (isRegionMandatory && lstRegion!.getSelectedItem() is null)
        {
            fields = fields + " " + "@C_Region_ID@, ";
        }

        if (isPostalMandatory && (txtPostal!.getText() ?? string.Empty).Trim().Length == 0)
        {
            fields = fields + " " + "@Postal@, ";
        }

        if (isPostalAddMandatory && (txtPostalAdd!.getText() ?? string.Empty).Trim().Length == 0)
        {
            fields = fields + " " + "@PostalAdd@, ";
        }

        if (fields.Trim().Length > 0)
        {
            return fields.Substring(0, fields.Length - 2);
        }

        return null;
    }

    /// <summary>Java <c>action_OK()</c>: copies the field values into the location, sets country/region and saves it.
    /// Note that Java copies the postal but not the postal-add text box back (kept as-is).</summary>
    /// <returns>whether the location was saved.</returns>
    private bool action_OK()
    {
        location.Address1 = txtAddress1!.getValue();
        location.Address2 = txtAddress2!.getValue();
        location.Address3 = txtAddress3!.getValue();
        location.Address4 = txtAddress4!.getValue();
        location.C_City_ID = txtCity!.getC_City_ID();
        location.City = txtCity.getValue();
        location.Postal = txtPostal!.getValue();

        if (fieldLatitude!.getValue() is { } latitude)
        {
            location.Latitude = latitude;
        }

        if (fieldLongitude!.getValue() is { } longitude)
        {
            location.Longitude = longitude;
        }

        if (fieldAltitude!.getValue() is { } altitude)
        {
            location.Altitude = altitude;
        }

        //  Country/Region
        var country = lstCountry!.getSelectedItem()?.Value as MCountry;
        location.SetCountry(country);
        if (isHasRegion(country) && lstRegion!.getSelectedItem() is not null)
        {
            var r = lstRegion.getSelectedItem()!.Value as MRegion;
            location.SetRegion(r);
        }
        else
        {
            location.SetC_Region_ID(0);
        }

        //  Save changes
        return location.Save();
    }

    /// <summary>Java <c>dispose()</c>: when the dialog is closed without change and the location is an existing record,
    /// reloads it from the database so the caller keeps the stored address; then closes the dialog window.</summary>
    public new void dispose()
    {
        if (!change && location is not null && !location.Is_New())
        {
            location = new MLocation(location.GetCtx(), location.GetID(), null);
        }

        base.dispose();
        if (org.adempiere.webui.session.SessionManager.getAppDesktop() is org.adempiere.webui.desktop.IDesktop desktop)
        {
            _ = desktop.closeActiveWindow();
        }
    }

    /// <summary>Whether the country has regions (Java <c>MCountry.isHasRegion()</c>: "Y".equals(HasRegion)).</summary>
    private static bool isHasRegion(MCountry? country) => country is not null && country.HasRegion == "Y";

    /// <summary>Opens a URL with the platform's default browser - the local stand-in for Java's
    /// <c>Env.startBrowser(String)</c>, which the ported <c>Env</c> does not expose.</summary>
    private static void startBrowser(string url)
    {
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url) { UseShellExecute = true });
    }
}
