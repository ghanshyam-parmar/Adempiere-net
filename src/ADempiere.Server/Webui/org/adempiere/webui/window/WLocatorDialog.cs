using System.Globalization;
using System.Text;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Model.Lookup;
using Compiere.Util;
using Component = org.adempiere.webui.component;
using ZkEvent = org.adempiere.webui.@event.ZkEvent;
using LogLevel = Compiere.Util.LogLevel;

namespace org.adempiere.webui.window;

/// <summary>
/// Port of <c>org.adempiere.webui.window.WLocatorDialog</c> (562 J): the locator selection dialog (warehouse /
/// warehouse-to combo, locator list, "create new" checkbox, X/Y/Z/key fields, OK/Cancel buttons and the
/// <see cref="MLocatorLookup"/> selection). Based on VLocationDialog; ZK version by Niraj Sohun (2007), modified by
/// Posterita Ltd.
/// </summary>
/// <remarks>
/// <para><b>Ported:</b> the whole dialog behaviour - the constructor (window no, title, components, lookup, mandatory /
/// only-warehouse state, <c>initLocator</c>), <c>initComponents</c> (labels through <see cref="Msg.Translate"/> /
/// <see cref="Msg.GetElement"/>, the list boxes, text boxes, checkbox, OK/Cancel buttons with their images and click
/// listeners, the Hbox/Vbox/Separator layout and the window attributes modal/border/width/sizable/closable),
/// <c>initLocator</c> (warehouse SQL with <see cref="MRole.AddAccessSQL"/> + <see cref="MRole.SQL_NOTQUALIFIED"/> /
/// <see cref="MRole.SQL_RO"/>, ordered warehouse list of <see cref="KeyNamePair"/>, <c>FillComboBox(mandatory, true,
/// true, false)</c>, locator list fill, select first, select/check/change listeners, <c>enableNew</c>),
/// <c>displayLocator</c> (selected locator to fields, warehouse info and matching warehouse selection),
/// <c>enableNew</c> (warehouse combo vs warehouse text visibility, read-only X/Y/Z/key), <c>getWarehouseInfo</c>
/// (defaults and warehouse row query), <c>createValue</c> (value = Value + separator + X + separator + Y + separator +
/// Z), <c>actionOK</c> (mandatory collection with <c>FDialog.error(..., "FillMandatory", ...)</c>,
/// <c>MLocator.Get(...)</c> find-or-create, append/select new locator), <c>getValue</c>, <c>isChanged</c> and
/// <c>onEvent</c> (Cancel, OK, locator select, create-new check, warehouse select while creating).
/// </para>
/// <para><b>ZK stand-ins:</b> the ZK widgets are the lightweight state stand-ins of
/// <c>org.adempiere.webui.component</c> (<see cref="Component.Window"/>, <see cref="Component.Vbox"/>,
/// <see cref="Component.Hbox"/>, <see cref="Component.Separator"/>, <see cref="Component.Label"/>,
/// <see cref="Component.Listbox"/>, <see cref="Component.ListItem"/>, <see cref="Component.Checkbox"/>,
/// <see cref="Component.Textbox"/>, <see cref="Component.Button"/>). The component tree is built and kept as state
/// exactly as in Java; ZK rendering, the browser DOM and the modal window lifecycle are not ported
/// (<c>setAttribute("mode", "modal")</c>, <c>setBorder</c>, <c>setWidth</c>, <c>setSizable</c> only record that state).
/// Java's <c>this.detach()</c> in <c>onEvent</c> maps to the ported <see cref="Component.Window.dispose()"/> (the
/// stand-in detach operation, setting <c>Disposed</c>), as in <c>WLocationDialog</c>.
/// </para>
/// <para><b>Substitutions / mappings:</b></para>
/// <list type="bullet">
/// <item><description>Live ZK event dispatch is not available: <c>onEvent(object?)</c> mirrors Java's
/// <c>onEvent(Event)</c> and receives a <see cref="ZkEvent"/> (its <c>getTarget()</c> is matched against the buttons,
/// list boxes and checkbox) or the target component directly. Event names registered with <c>addEventListener</c> use
/// the ported names <c>"onSelect"</c> / <c>"onChange"</c> / <c>"onClick"</c>. The ported
/// <see cref="Component.Checkbox"/> has no <c>addEventListener</c>; its <c>addActionListener</c> is documented as the
/// ZK <c>ON_CHECK</c> listener list, so that is what <c>chkCreateNew</c> registers. <c>chkCreateNew.setLabel(...)</c>
/// is <see cref="Component.Checkbox.setText"/> (the only label member on the ported checkbox; it strips '&amp;').
/// <c>btnCancel.setImage</c> / <c>btnOk.setImage</c> are kept through <see cref="Component.Button.setImage"/>.</description></item>
/// <item><description><c>VisibleTextbox</c>: Java toggles <c>txtWarehouse.setVisible(!sel)</c> in <c>enableNew</c>, but
/// the ported <see cref="Component.Textbox"/> has no visibility member. The private nested <see cref="VisibleTextbox"/>
/// stand-in (same approach as the nested <c>VisibleTextbox</c> in <c>WWFActivity</c>) adds <c>Visible</c> /
/// <c>setVisible</c> / <c>isVisible</c> only for that one field, so no shared component file is modified. The checkbox
/// still is a plain <see cref="Component.Checkbox"/>; <c>lstWarehouse</c> is a <see cref="Component.Listbox"/> whose
/// <c>setVisible</c>/<c>isVisible</c> already exist.</description></item>
/// <item><description><c>MLocatorLookup</c> mappings: Java <c>fillComboBox(mandatory, true, true, false)</c> is
/// <see cref="Lookup.FillComboBox(bool, bool, bool, bool)"/>, <c>getSize()</c> is <see cref="Lookup.GetSize"/> and
/// <c>getElementAt(i)</c> is <see cref="Lookup.GetElementAt"/> (the ported <c>Lookup</c> only declares the PascalCase
/// names). <c>m_mLocator.toString()</c> is <see cref="object.ToString"/> (the ported <see cref="MLocatorLookup"/>
/// overrides it with the same <c>"MLocatorLookup[Size=..]"</c> text).</description></item>
/// <item><description><c>MLocator</c> mappings: <c>getM_Locator_ID()</c>, <c>getM_Warehouse_ID()</c>,
/// <c>getX()/getY()/getZ()</c>, <c>getValue()</c> are the generated <c>X_M_Locator</c> properties
/// <c>M_Locator_ID</c>, <c>M_Warehouse_ID</c>, <c>X</c>, <c>Y</c>, <c>Z</c>, <c>Value</c>;
/// <c>getWarehouseName()</c> is <see cref="MLocator.GetWarehouseName"/>; <c>get_TableName()</c> is
/// <see cref="Compiere.Model.PO.Get_TableName"/>; <c>MLocator.get(ctx, M_Warehouse_ID, key, X, Y, Z)</c> is
/// <see cref="MLocator.Get(System.Collections.Generic.IDictionary{string, object?}, int, string?, string?, string?,
/// string?)"/> (its "create when missing" behaviour lives in the ported model). <c>KeyNamePair.getKey()</c> /
/// <c>getName()</c> are <see cref="KeyNamePair.Key"/> / <see cref="KeyNamePair.Name"/>.</description></item>
/// <item><description>SQL / JDBC: <c>DB.prepareStatement(SQL, null)</c> + <c>setInt</c> / <c>executeQuery</c> is
/// <see cref="DB.PrepareStatement(string, System.Collections.Generic.IReadOnlyList{object?}?, string?, int)"/> with
/// positional parameters (<c>new object?[] { (int)M_Warehouse_ID }</c>) and <c>using</c> scopes instead of
/// <c>rs.close()</c>/<c>pstmt.close()</c>; ordinals become 0-based through <see cref="JdbcRead.GetInt"/> /
/// <see cref="JdbcRead.GetString"/>. SQL text is identical to Java (including <c>ORDER BY 2</c> and
/// <c>IsActive = 'Y'</c>). The only-warehouse SQL concatenates <c>m_only_Warehouse_ID</c> with
/// <see cref="CultureInfo.InvariantCulture"/>. <c>java.util.logging.Level.SEVERE</c> is <see cref="LogLevel.Severe"/>;
/// <c>log.fine/config/log</c> become <see cref="CLogger.Fine"/>, <see cref="CLogger.Config"/> and
/// <see cref="CLogger.Log(LogLevel, string, Exception?)"/>.</description></item>
/// <item><description>Java's <c>new ListItem(); listitem.setValue(loc);</c> in <c>actionOK</c> creates a detached,
/// never-read item because the ported <see cref="Component.ListItem"/> has a constructor-only immutable
/// <c>Value</c>; the port keeps the equivalent detached <c>new ListItem(loc.Get_TableName(), loc)</c> as a discard and
/// appends the real item with <c>appendItem(loc.Get_TableName(), loc)</c> exactly as Java does.</description></item>
/// <item><description>Null-safety: Java dereferences <c>listitem.getValue()</c>, <c>listitem.getValue()</c> in
/// <c>getValue</c>/<c>isChanged</c>, <c>txt*.getText()</c> and <c>chkCreateNew</c>'s list/window state without checks.
/// The port keeps the same control flow but guards the cases where the stand-ins/DB can yield <see langword="null"/>
/// (no selected item, missing warehouse row, null text) instead of throwing; behaviour is unchanged whenever those
/// values are present. Fields assigned only for parity with Java (<c>m_M_WarehouseName</c>, <c>m_AD_Client_ID</c>,
/// <c>m_AD_Org_ID</c>) carry the same <c>CS0414</c> suppression used in <c>WAccountDialog</c>.</description></item>
/// <item><description>Java quirks preserved: <c>isChanged()</c> returns <c>l.getM_Locator_ID() == m_M_Locator_ID</c>
/// (equality, not difference) when <c>m_change</c> is set and a locator is selected; <c>m_M_Locator_ID</c> is only
/// updated in <c>displayLocator</c> (locator select) and <c>actionOK</c> (new locator) - not on OK for an existing
/// selection; <c>displayLocator</c> uses <c>continue</c> (not <c>break</c>) when the warehouse matches; the initial
/// <c>m_M_Warehouse_ID</c> of 0 makes <c>getWarehouseInfo(0)</c> return early without loading; the "Create New" flow
/// reuses <c>MLocator.Get</c> so an existing coordinate triple is returned rather than duplicated; the
/// <c>m_M_WarehouseName</c> and <c>m_AD_Client_ID</c>/<c>m_AD_Org_ID</c> values are read from the warehouse row but
/// never used afterwards in Java either. <c>serialVersionUID</c> becomes
/// <see cref="SerialVersionUid"/>; the <c>WLocatorDialog(String, MLocatorLookup, int, boolean, int, int)</c>
/// constructor is the Java signature.</description></item>
/// </list>
/// </remarks>
public class WLocatorDialog : Component.Window
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = -1013647722305985723L;

    /// <summary>Logger (Java <c>static CLogger log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(WLocatorDialog));

    /// <summary>Main vertical box (Java <c>mainBox</c>).</summary>
    private readonly Component.Vbox mainBox = new();

    /// <summary>Locator selection list (Java <c>lstLocator</c>).</summary>
    private readonly Component.Listbox lstLocator = new();

    /// <summary>Warehouse selection list (Java <c>lstWarehouse</c>).</summary>
    private readonly Component.Listbox lstWarehouse = new();

    /// <summary>"Create new" checkbox (Java <c>chkCreateNew</c>).</summary>
    private readonly Component.Checkbox chkCreateNew = new();

    /// <summary>Warehouse text (Java <c>txtWarehouse</c>; a text box with ZK visibility).</summary>
    private readonly VisibleTextbox txtWarehouse = new();

    /// <summary>Aisle X text (Java <c>txtAisleX</c>).</summary>
    private readonly Component.Textbox txtAisleX = new();

    /// <summary>Bin Y text (Java <c>txtBinY</c>).</summary>
    private readonly Component.Textbox txtBinY = new();

    /// <summary>Level Z text (Java <c>txtLevelZ</c>).</summary>
    private readonly Component.Textbox txtLevelZ = new();

    /// <summary>Key / value text (Java <c>txtKey</c>).</summary>
    private readonly Component.Textbox txtKey = new();

    /// <summary>Locator label (Java <c>lblLocator</c>).</summary>
    private readonly Component.Label lblLocator = new();

    /// <summary>Warehouse label (Java <c>lblWarehouse</c>).</summary>
    private readonly Component.Label lblWarehouse = new();

    /// <summary>Aisle X label (Java <c>lblAisleX</c>).</summary>
    private readonly Component.Label lblAisleX = new();

    /// <summary>Bin Y label (Java <c>lblBinY</c>).</summary>
    private readonly Component.Label lblBinY = new();

    /// <summary>Level Z label (Java <c>lblLevelZ</c>).</summary>
    private readonly Component.Label lblLevelZ = new();

    /// <summary>Key label (Java <c>lblKey</c>).</summary>
    private readonly Component.Label lblKey = new();

    /// <summary>Cancel button (Java <c>btnCancel</c>).</summary>
    private readonly Component.Button btnCancel = new();

    /// <summary>OK button (Java <c>btnOk</c>).</summary>
    private readonly Component.Button btnOk = new();

    /// <summary>Locator lookup (Java <c>m_mLocator</c>).</summary>
    private readonly MLocatorLookup m_mLocator;

    /// <summary>Window number (Java <c>m_WindowNo</c>).</summary>
    private readonly int m_WindowNo;

    /// <summary>Selected locator id (Java <c>m_M_Locator_ID</c>).</summary>
    private int m_M_Locator_ID;

    /// <summary>Warehouse client (Java <c>m_AD_Client_ID</c>; loaded but unused in Java too).</summary>
#pragma warning disable CS0414
    private int m_AD_Client_ID;
#pragma warning restore CS0414

    /// <summary>Warehouse organization (Java <c>m_AD_Org_ID</c>; loaded but unused in Java too).</summary>
#pragma warning disable CS0414
    private int m_AD_Org_ID;
#pragma warning restore CS0414

    /// <summary>Only warehouse id restriction (Java <c>m_only_Warehouse_ID</c>; 0 = all).</summary>
    private readonly int m_only_Warehouse_ID;

    /// <summary>Current warehouse id (Java <c>m_M_Warehouse_ID</c>).</summary>
    private int m_M_Warehouse_ID;

    /// <summary>Mandatory flag (Java <c>m_mandatory</c>).</summary>
    private readonly bool m_mandatory;

    /// <summary>Current warehouse name (Java <c>m_M_WarehouseName</c>; loaded but unused in Java too).</summary>
#pragma warning disable CS0414
    private string? m_M_WarehouseName;
#pragma warning restore CS0414

    /// <summary>Current warehouse value (Java <c>m_M_WarehouseValue</c>).</summary>
    private string? m_M_WarehouseValue;

    /// <summary>Coordinate separator (Java <c>m_Separator</c>; default <c>"."</c>).</summary>
    private string? m_Separator;

    /// <summary>Change flag (Java <c>m_change</c>).</summary>
    private bool m_change;

    /// <summary>Dialog title (Java <c>title</c>).</summary>
    private string? title;

    /// <summary>The selected locator id (Java <c>getValue()</c>); <see langword="null"/> when none is selected.</summary>
    public int? Value => getValue();

    /// <summary>changed (Java <c>isChanged()</c>).</summary>
    public bool changed => m_change;

    /// <summary>
    /// Java constructor <c>WLocatorDialog(String title, MLocatorLookup mLocator, int M_Locator_ID, boolean mandatory,
    /// int only_Warehouse_ID, int windowNo)</c>: remembers the state, builds the components and loads warehouses /
    /// locators.
    /// </summary>
    /// <param name="title">the dialog title.</param>
    /// <param name="mLocator">the locator lookup whose combo box is filled.</param>
    /// <param name="M_Locator_ID">the currently selected locator id.</param>
    /// <param name="mandatory">the mandatory flag passed to <c>fillComboBox</c>.</param>
    /// <param name="only_Warehouse_ID">when not 0, restrict warehouses to this warehouse.</param>
    /// <param name="windowNo">the window number.</param>
    public WLocatorDialog(string? title, MLocatorLookup mLocator, int M_Locator_ID, bool mandatory,
        int only_Warehouse_ID, int windowNo)
    {
        m_WindowNo = windowNo;
        this.title = title;
        initComponents();

        m_mLocator = mLocator;
        m_M_Locator_ID = M_Locator_ID;
        m_mandatory = mandatory;
        m_only_Warehouse_ID = only_Warehouse_ID;

        initLocator();
    } // WLocatorDialog

    /// <summary>Builds the dialog's labels, list boxes, text boxes, checkbox, buttons and layout (Java <c>initComponents</c>).</summary>
    private void initComponents()
    {
        lblLocator.setValue(Msg.Translate(Env.GetCtx(), "M_Locator_ID"));
        lblWarehouse.setValue(Msg.Translate(Env.GetCtx(), "M_Warehouse_ID"));
        lblAisleX.setValue(Msg.GetElement(Env.GetCtx(), "X"));
        lblBinY.setValue(Msg.GetElement(Env.GetCtx(), "Y"));
        lblLevelZ.setValue(Msg.GetElement(Env.GetCtx(), "Z"));
        lblKey.setValue(Msg.Translate(Env.GetCtx(), "Value"));

        Component.Hbox boxLocator = new();
        boxLocator.setWidth("100%");
        boxLocator.setWidths("30%, 70%");

        lstLocator.setWidth("150px"); // Elaine 2009/02/02 - fixed the locator width
        lstLocator.setMold("select");
        lstLocator.setRows(0);

        boxLocator.appendChild(lblLocator);
        boxLocator.appendChild(lstLocator);

        Component.Hbox boxCheckbox = new();
        boxCheckbox.setWidth("100%");
        boxCheckbox.setWidths("30%, 70%");
        boxCheckbox.setStyle("text-align:left");

        // ZK Checkbox.setLabel -> the ported Checkbox.setText (same label semantics, '&' stripped).
        chkCreateNew.setText(Msg.GetMsg(Env.GetCtx(), "CreateNew"));

        boxCheckbox.appendChild(new Component.Label());
        boxCheckbox.appendChild(chkCreateNew);

        Component.Hbox boxWarehouse = new();
        boxWarehouse.setWidth("100%");
        boxWarehouse.setWidths("30%, 70%");

        lstWarehouse.setWidth("100px");
        lstWarehouse.setMold("select");
        lstWarehouse.setRows(0);

        boxWarehouse.appendChild(lblWarehouse);
        boxWarehouse.appendChild(lstWarehouse);
        boxWarehouse.appendChild(txtWarehouse);

        Component.Hbox boxAisle = new();
        boxAisle.setWidth("100%");
        boxAisle.setWidths("30%, 70%");

        boxAisle.appendChild(lblAisleX);
        boxAisle.appendChild(txtAisleX);

        Component.Hbox boxBin = new();
        boxBin.setWidth("100%");
        boxBin.setWidths("30%, 70%");

        boxBin.appendChild(lblBinY);
        boxBin.appendChild(txtBinY);

        Component.Hbox boxLevel = new();
        boxLevel.setWidth("100%");
        boxLevel.setWidths("30%, 70%");

        boxLevel.appendChild(lblLevelZ);
        boxLevel.appendChild(txtLevelZ);

        Component.Hbox boxKey = new();
        boxKey.setWidth("100%");
        boxKey.setWidths("30%, 70%");

        boxKey.appendChild(lblKey);
        boxKey.appendChild(txtKey);

        Component.Hbox boxButtons = new();
        boxButtons.setWidth("100%");
        boxButtons.setWidths("80%, 10%, 10%");
        boxButtons.setStyle("text-align:right");

        btnCancel.setImage("/images/Cancel16.png");
        btnCancel.addEventListener("onClick", this);

        btnOk.setImage("/images/Ok16.png");
        btnOk.addEventListener("onClick", this);

        boxButtons.appendChild(new Component.Label());
        boxButtons.appendChild(btnCancel);
        boxButtons.appendChild(btnOk);

        mainBox.setWidth("250px");
        mainBox.setStyle("text-align:right");
        mainBox.appendChild(boxLocator);
        mainBox.appendChild(new Component.Separator());
        mainBox.appendChild(boxCheckbox);
        mainBox.appendChild(new Component.Separator());
        mainBox.appendChild(boxWarehouse);
        mainBox.appendChild(boxAisle);
        mainBox.appendChild(boxBin);
        mainBox.appendChild(boxLevel);
        mainBox.appendChild(boxKey);
        mainBox.appendChild(new Component.Separator());
        mainBox.appendChild(boxButtons);

        this.appendChild(mainBox);
        this.setTitle(title);
        this.setClosable(true);
        this.setBorder("normal");
        this.setWidth("260Px");
        this.setAttribute("mode", "modal");
        this.setSizable(true); // Elaine 2009/02/02 - window set to resizable
    }

    /// <summary>Loads the warehouse combo and the locator combo, selects the first locator and wires the listeners
    /// (Java <c>initLocator</c>).</summary>
    private void initLocator()
    {
        log.Fine("");

        //	Load Warehouse
        string sql = "SELECT M_Warehouse_ID, Name FROM M_Warehouse";

        if (m_only_Warehouse_ID != 0)
        {
            sql += " WHERE M_Warehouse_ID=" + m_only_Warehouse_ID.ToString(CultureInfo.InvariantCulture);
        }

        string SQL = MRole.GetDefault().AddAccessSQL(
            sql, "M_Warehouse", MRole.SQL_NOTQUALIFIED, MRole.SQL_RO)
            + " ORDER BY 2";

        try
        {
            using var pstmt = DB.PrepareStatement(SQL, null);
            using var rs = pstmt.ExecuteReader();

            while (rs.Read())
            {
                var key = new KeyNamePair(JdbcRead.GetInt(rs, 0), JdbcRead.GetString(rs, 1));
                lstWarehouse.appendItem(key.Name, key);
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, SQL, e);
        }

        log.Fine("Warehouses=" + lstWarehouse.getItemCount().ToString(CultureInfo.InvariantCulture));

        //	Load existing Locators
        m_mLocator.FillComboBox(m_mandatory, true, true, false);

        log.Fine(m_mLocator.ToString());

        for (int i = 0; i < m_mLocator.GetSize(); i++)
        {
            object? obj = m_mLocator.GetElementAt(i);

            lstLocator.appendItem(obj?.ToString(), obj);
        }

        //lstLocator.setModel(m_mLocator);
        //lstLocator.setValue(m_M_Locator_ID);
        lstLocator.setSelectedIndex(0);
        lstLocator.addEventListener("onSelect", this);

        displayLocator();

        chkCreateNew.setChecked(false);
        // Ported Checkbox: addActionListener is the ON_CHECK listener list (no addEventListener on the stand-in).
        chkCreateNew.addActionListener(this);

        enableNew();

        lstWarehouse.addEventListener("onSelect", this);

        txtAisleX.addEventListener("onChange", this);
        txtBinY.addEventListener("onChange", this);
        txtLevelZ.addEventListener("onChange", this);

        //	Update UI
        //pack();
    } // initLocator

    /// <summary>Copies the selected locator to the fields and selects its warehouse (Java <c>displayLocator</c>).</summary>
    private void displayLocator()
    {
        MLocator? l = null;
        Component.ListItem? listitem = lstLocator.getSelectedItem();

        if (listitem != null)
        {
            l = listitem.Value as MLocator;
        }

        if (l == null)
        {
            return;
        }

        m_M_Locator_ID = l.M_Locator_ID;

        txtWarehouse.setText(l.GetWarehouseName());
        txtAisleX.setText(l.X);
        txtBinY.setText(l.Y);
        txtLevelZ.setText(l.Z);
        txtKey.setText(l.Value);

        getWarehouseInfo(l.M_Warehouse_ID);

        //	Set Warehouse
        int size = lstWarehouse.getItemCount();

        for (int i = 0; i < size; i++)
        {
            Component.ListItem? listItem = lstWarehouse.getItemAtIndex(i);
            KeyNamePair? pp = listItem?.Value as KeyNamePair;

            if (pp != null && pp.Key == l.M_Warehouse_ID)
            {
                lstWarehouse.setSelectedIndex(i);
                continue;
            }
        }
    } // displayLocator

    /// <summary>Enables/disables the new data entry (Java <c>enableNew</c>).</summary>
    private void enableNew()
    {
        bool sel = chkCreateNew.isChecked();
        //lblWarehouse.setVisible(sel);
        lstWarehouse.setVisible(sel);
        //lWarehouseInfo.setVisible(!sel);
        txtWarehouse.setVisible(!sel);

        txtWarehouse.setReadonly(true);
        txtAisleX.setReadonly(!sel);
        txtBinY.setReadonly(!sel);
        txtLevelZ.setReadonly(!sel);
        txtKey.setReadonly(!sel);

        //pack();
    } // enableNew

    /// <summary>Loads the warehouse info into the fields (Java <c>getWarehouseInfo</c>).</summary>
    /// <param name="M_Warehouse_ID">the warehouse id.</param>
    private void getWarehouseInfo(int M_Warehouse_ID)
    {
        if (M_Warehouse_ID == m_M_Warehouse_ID)
        {
            return;
        }

        //	Defaults
        m_M_Warehouse_ID = 0;
        m_M_WarehouseName = "";
        m_M_WarehouseValue = "";
        m_Separator = ".";
        m_AD_Client_ID = 0;
        m_AD_Org_ID = 0;

        string SQL = "SELECT M_Warehouse_ID, Value, Name, Separator, AD_Client_ID, AD_Org_ID "
            + "FROM M_Warehouse WHERE IsActive = 'Y' AND M_Warehouse_ID=?";

        try
        {
            using var pstmt = DB.PrepareStatement(SQL, new object?[] { M_Warehouse_ID }, null);
            using var rs = pstmt.ExecuteReader();

            if (rs.Read())
            {
                m_M_Warehouse_ID = JdbcRead.GetInt(rs, 0);
                m_M_WarehouseValue = JdbcRead.GetString(rs, 1);
                m_M_WarehouseName = JdbcRead.GetString(rs, 2);
                m_Separator = JdbcRead.GetString(rs, 3);
                m_AD_Client_ID = JdbcRead.GetInt(rs, 4);
                m_AD_Org_ID = JdbcRead.GetInt(rs, 5);
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, SQL, e);
        }
    } // getWarehouseInfo

    /// <summary>Creates the locator value from warehouse value and X/Y/Z (Java <c>createValue</c>).</summary>
    private void createValue()
    {
        // Get Warehouse Info
        Component.ListItem? listitem = lstWarehouse.getSelectedItem();
        KeyNamePair? pp = listitem?.Value as KeyNamePair;

        if (pp == null)
        {
            return;
        }

        getWarehouseInfo(pp.Key);

        var buf = new StringBuilder(m_M_WarehouseValue ?? string.Empty);
        buf.Append(m_Separator ?? string.Empty).Append(txtAisleX.getText());
        buf.Append(m_Separator ?? string.Empty).Append(txtBinY.getText());
        buf.Append(m_Separator ?? string.Empty).Append(txtLevelZ.getText());

        txtKey.setText(buf.ToString());
    } // createValue

    /// <summary>OK - checks for changes (saves a new locator) and exits (Java <c>actionOK</c>).</summary>
    private void actionOK()
    {
        if (chkCreateNew.isChecked())
        {
            //	Get Warehouse Info
            Component.ListItem? listitem = lstWarehouse.getSelectedItem();
            KeyNamePair? pp = listitem?.Value as KeyNamePair;

            if (pp != null)
            {
                getWarehouseInfo(pp.Key);
            }

            //	Check mandatory values
            string mandatoryFields = "";

            if (m_M_Warehouse_ID == 0)
            {
                mandatoryFields += lblWarehouse.getValue() + " - ";
            }

            if ((txtKey.getText() ?? string.Empty).Length == 0)
            {
                mandatoryFields += lblKey.getValue() + " - ";
            }

            if ((txtAisleX.getText() ?? string.Empty).Length == 0)
            {
                mandatoryFields += lblAisleX.getValue() + " - ";
            }

            if ((txtBinY.getText() ?? string.Empty).Length == 0)
            {
                mandatoryFields += lblBinY.getValue() + " - ";
            }

            if ((txtLevelZ.getText() ?? string.Empty).Length == 0)
            {
                mandatoryFields += lblLevelZ.getValue() + " - ";
            }

            if (mandatoryFields.Length != 0)
            {
                FDialog.error(m_WindowNo, this, "FillMandatory", mandatoryFields.Substring(0, mandatoryFields.Length - 3));
                return;
            }

            MLocator loc = MLocator.Get(Env.GetCtx(), m_M_Warehouse_ID, txtKey.getText(),
                txtAisleX.getText(), txtBinY.getText(), txtLevelZ.getText());

            m_M_Locator_ID = loc.M_Locator_ID;

            // Java: ListItem listitem = new ListItem(); listitem.setValue(loc);  (detached item, never read afterwards)
            _ = new Component.ListItem(loc.Get_TableName(), loc);

            lstLocator.appendItem(loc.Get_TableName(), loc);
            lstLocator.setSelectedIndex(lstLocator.getItemCount() - 1);
        } // createNew

        log.Config("M_Locator_ID=" + m_M_Locator_ID.ToString(CultureInfo.InvariantCulture));
    } // actionOK

    /// <summary>Gets the selected value (Java <c>getValue</c>).</summary>
    /// <returns>the selected <c>M_Locator_ID</c>, or <see langword="null"/> when none/0 is selected.</returns>
    public int? getValue()
    {
        Component.ListItem? listitem = lstLocator.getSelectedItem();
        MLocator? l = listitem?.Value as MLocator;

        if (l != null && l.M_Locator_ID != 0)
        {
            return l.M_Locator_ID;
        }

        return null;
    } // getValue

    /// <summary>Gets the result (Java <c>isChanged</c>; the equality test is preserved from Java).</summary>
    /// <returns><see langword="true"/> if changed.</returns>
    public bool isChanged()
    {
        if (m_change)
        {
            Component.ListItem? listitem = lstLocator.getSelectedItem();
            MLocator? l = listitem?.Value as MLocator;

            if (l != null)
            {
                return l.M_Locator_ID == m_M_Locator_ID;
            }
        }

        return m_change;
    } // getChange

    /// <summary>
    /// Handles the dialog events (Java <c>onEvent(Event)</c>). The argument may be a <see cref="ZkEvent"/> (its
    /// <c>getTarget()</c> is matched against the buttons, list boxes and checkbox) or the target component itself.
    /// </summary>
    /// <param name="eventArg">the event or the target component.</param>
    public void onEvent(object? eventArg)
    {
        if (eventArg == null)
        {
            return;
        }

        object? target = eventArg is ZkEvent zkEvent ? zkEvent.getTarget() : eventArg;

        if (ReferenceEquals(target, btnCancel))
        {
            m_change = false;
            this.dispose();
        }
        else if (ReferenceEquals(target, btnOk))
        {
            actionOK();
            m_change = true;
            this.dispose();
        }
        else if (ReferenceEquals(target, lstLocator))
        {
            displayLocator();
        }
        else if (ReferenceEquals(target, chkCreateNew))
        {
            enableNew();
        }
        //	Entered/Changed data for Value
        else if (chkCreateNew.isChecked() && ReferenceEquals(target, lstWarehouse))
        {
            createValue();
        }
    }

    /// <summary>
    /// Minimal <see cref="Component.Textbox"/> with ZK visibility state for Java's <c>txtWarehouse.setVisible(!sel)</c>;
    /// the shared ported <see cref="Component.Textbox"/> has no visibility member, so - like the nested
    /// <c>VisibleTextbox</c> in <c>WWFActivity</c> - the state is kept on this private subclass only.
    /// </summary>
    private sealed class VisibleTextbox : Component.Textbox
    {
        /// <summary>Visibility (Java ZK <c>isVisible()</c>).</summary>
        public bool Visible { get; private set; } = true;

        /// <summary>Java ZK <c>setVisible(boolean)</c>.</summary>
        public void setVisible(bool visible) => Visible = visible;

        /// <summary>Java ZK <c>isVisible()</c>.</summary>
        public bool isVisible() => Visible;
    }
}
