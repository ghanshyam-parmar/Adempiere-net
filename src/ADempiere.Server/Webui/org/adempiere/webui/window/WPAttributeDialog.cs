using System.Globalization;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Model.Product;
using Compiere.Util;
using Component = org.adempiere.webui.component;
using org.adempiere.webui.apps;
using org.adempiere.webui.panel;
using org.adempiere.webui.session;
using ZkEvent = org.adempiere.webui.@event.ZkEvent;
using LogLevel = Compiere.Util.LogLevel;

namespace org.adempiere.webui.window;

/// <summary>
/// Port of <c>org.adempiere.webui.window.WPAttributeDialog</c> (889 J): the product attribute set product/instance
/// dialog editor. Called from <c>VPAttribute.actionPerformed</c>; ZK port by Low Heng Sin, original by Jorg Janke.
/// </summary>
/// <remarks>
/// <para><b>Ported:</b> the whole dialog behaviour - the constructor (title, modal state, window registration, column-name
/// lookup with fallback, <c>init()</c>, <c>initAttributes()</c> and <c>AEnv.showCenterScreen</c>), <c>init()</c> (border
/// layout, centre panel/grid and confirm bar with its action listener), <c>initAttributes()</c> (product lookup, product
/// ASI flag, instance resolution/creation, attribute-set lookup and error, new/edit checkbox and select button, instance
/// and product attribute lines, lot string/list/selection and "new lot" button, serial number field and "new serial"
/// button, guarantee date, row-count guard, <c>cmd_newEdit</c> call, description field), <c>addAttributeLine</c> (list /
/// number / text editors and read-only handling), <c>dispose</c> (window context cleanup and <c>TAB_INFO</c> instance /
/// locator writes), <c>onEvent</c> (select instance, new/edit, lot selection, new lot, new serial, OK, Cancel, lot zoom),
/// <c>cmd_select</c> (warehouse/doctype/locator lookup, product/warehouse title SQL, info panel selection comparison),
/// <c>cmd_newEdit</c> (read/write toggling), <c>cmd_zoom</c> (zoom to Lot), <c>saveSelection</c> (lot / serial / guarantee
/// date, new-instance save, attribute values with mandatory collection, decimal-point normalisation, description and save),
/// and <c>getM_AttributeSetInstance_ID</c>/<c>getM_AttributeSetInstanceName</c>/<c>getM_Locator_ID</c>/<c>isChanged</c>.</para>
/// <para><b>ZK stand-ins / substitutions:</b></para>
/// <list type="bullet">
/// <item><description>The ZK widgets are the port's lightweight state stand-ins in <c>org.adempiere.webui.component</c>
/// (<see cref="Component.Window"/>, <see cref="Component.Borderlayout"/>, <see cref="Component.Center"/>,
/// <see cref="Component.South"/>, <see cref="Component.Panel"/>, <see cref="Component.Grid"/>,
/// <see cref="Component.Rows"/>, <see cref="Component.Row"/>, <see cref="Component.Label"/>,
/// <see cref="Component.Checkbox"/>, <see cref="Component.Button"/>, <see cref="Component.Textbox"/>,
/// <see cref="Component.Listbox"/>, <see cref="Component.ListItem"/>, <see cref="Component.NumberBox"/>,
/// <see cref="Component.Datebox"/>, <see cref="Component.ConfirmPanel"/>). The component tree is built and kept as
/// state exactly as in Java; ZK rendering, the browser DOM and the modal window lifecycle are not ported
/// (<c>setAttribute("modal", true)</c>, <c>setBorder</c>, <c>setWidth</c>/<c>setHeight</c>, <c>setSizable</c> only record
/// that state). <c>setParent(x)</c> calls become <c>x.appendChild(child)</c>; in particular <c>rows.setParent(centerLayout)</c>
/// becomes <see cref="Component.Grid.appendChild"/>, which registers the rows on the grid. The row built with
/// <c>rows.newRow()</c> in <c>addAttributeLine</c> is already attached; rows built with <c>new Row()</c> use
/// <c>row.setParent(rows)</c> or <c>rows.appendChild(row)</c> exactly as Java does.</description></item>
/// <item><description>Live ZK event dispatch is not available: <c>onEvent(object?)</c> mirrors Java's
/// <c>onEvent(Event)</c> and receives a <see cref="ZkEvent"/> (its <c>getTarget()</c> is matched against the buttons,
/// checkbox, list boxes and zoom menu item) or the target component directly. The ZK <c>Events.ON_*</c> names become
/// <c>"onCheck"</c>/<c>"onClick"</c>/<c>"onSelect"</c>. Java checks <c>e.getTarget().getId().equals("Ok"/"Cancel")</c>;
/// the ported <see cref="Component.Button.getId"/> returns the button name, which <see cref="Component.ConfirmPanel"/>
/// sets to <c>"Ok"</c>/<c>"Cancel"</c>, so the same test is used (a plain <c>"Ok"</c>/<c>"Cancel"</c> target string is
/// accepted too). The port's <see cref="Component.ConfirmPanel"/>(bool) constructor does not add its created buttons to
/// the left/right/centre lists, so - as in <c>WAccountDialog</c> - the same listener is attached directly to each
/// created button in addition to <c>ConfirmPanel.addActionListener("onClick", this)</c>.</description></item>
/// <item><description>ZK <c>Menuitem</c> is the minimal ported <see cref="Component.Menuitem"/> (label and listener
/// state; it has no label/image constructor and no image property, so the label is assigned through the property and Java's
/// <c>"images/Zoom16.png"</c> image path has no counterpart and is omitted). ZK <c>Menupopup</c> has no ported
/// counterpart, so the file keeps the private nested stand-in <see cref="Menupopup"/> (the child list only). The lot zoom
/// item is built and appended to the popup, and the popup appended to the window, exactly like Java; <c>onEvent</c>
/// still recognises the zoom item by reference. Java's mouse adapter is commented out in the source, so the popup is not
/// otherwise wired.</description></item>
/// <item><description>The Java field <c>m_editors</c> is <c>ArrayList&lt;HtmlBasedComponent&gt;</c>; in the port
/// <c>Textbox</c> and <c>Listbox</c> do not derive from <see cref="Component.HtmlBasedComponent"/> (only
/// <c>NumberBox</c> does), so the list holds <c>object</c>. <c>cmd_newEdit</c> dispatches <c>Textbox</c> (the Java
/// <c>instanceof InputElement</c> branch) to <c>setReadonly</c> and <c>Listbox</c>/<c>NumberBox</c> to
/// <c>setEnabled</c>, as Java does; the port has no <c>InputElement</c> type.</description></item>
/// <item><description>Model mappings: <c>MAttributeSet.isLot()/isSerNo()/isGuaranteeDate()</c> and the
/// <c>*Mandatory()</c> companions are not on the ported model (the generated <c>X_M_AttributeSet</c> carries the
/// <c>Is*</c> string columns); the private helpers <see cref="isLot"/>, <see cref="isSerNo"/>,
/// <see cref="isGuaranteeDate"/>, <see cref="isLotMandatory"/>, <see cref="isSerNoMandatory"/>,
/// <see cref="isGuaranteeDateMandatory"/> are the same <c>"Y".equals(...)</c> tests. <c>MAttribute.isMandatory()</c> is
/// likewise missing and becomes <see cref="isMandatory"/>.</description></item>
/// <item><description><c>MAttributeSetInstance.getLot()/setLot(String)</c>, <c>getSerNo()/setSerNo(String)</c>,
/// <c>getGuaranteeDate()/setGuaranteeDate(Timestamp)</c>, <c>getM_Lot_ID()/setM_Lot_ID(int)</c>,
/// <c>getM_AttributeSet_ID()/getM_AttributeSetInstance_ID()/getDescription()</c> map to the generated
/// <c>X_M_AttributeSetInstance</c> properties <c>Lot</c>, <c>SerNo</c>, <c>GuaranteeDate</c>, <c>M_Lot_ID</c>,
/// <c>M_AttributeSet_ID</c>, <c>M_AttributeSetInstance_ID</c>, <c>Description</c>; <c>getGuaranteeDate(true/false)</c>
/// is the ported <see cref="MAttributeSetInstance.GetGuaranteeDate(bool)"/> (the no-argument Java call becomes
/// <c>false</c>, the read-only variant); <c>save()</c> becomes <see cref="PO.Save()"/> and
/// <c>setDescription()</c> becomes <see cref="MAttributeSetInstance.SetDescription"/>.
/// <c>MAttributeSetInstance.createLot(int)</c> is omitted by the ported model (its remarks record that), so the Java
/// body is reproduced locally in <see cref="createLot"/> on the now-ported <see cref="MLotCtl"/>/<see cref="MLot"/>:
/// it increments the lot control, sets <c>M_Lot_ID</c> and <c>Lot</c> on the instance and returns the
/// <see cref="KeyNamePair"/>.</description></item>
/// <item><description><c>Env.getContextAsInt(ctx, WindowNo, name)</c> and its <c>onlyWindow</c> overload exist on the
/// ported <see cref="Env"/> and are used directly (as is <c>Env.TAB_INFO</c>). <c>Env.isSOTrx(ctx, WindowNo)</c> is not
/// declared by the ported <see cref="Env"/> (which only has the global <c>IsSOTrx(ctx)</c>), so the private
/// <see cref="isSOTrx"/> is a behaviour-verbatim copy: window-scoped <c>IsSOTrx</c> via
/// <c>Env.GetContext(ctx, windowNo, "IsSOTrx", onlyWindow: true)</c>, default <see langword="true"/>.
/// <c>Env.ZERO</c> is not declared either, so the numeric default is <c>0m</c>.</description></item>
/// <item><description><c>InfoPAttributeInstancePanel</c> is currently only a 47-line stub in the port: it declares the
/// no-argument getters (<c>getM_AttributeSetInstance_ID</c>, <c>getM_AttributeSetInstanceName</c>,
/// <c>getM_Locator_ID</c>) returning 0/null but only a two-argument constructor <c>(parent, title)</c>, while Java's
/// call passes <c>(this, title, M_Warehouse_ID, M_Locator_ID, m_M_Product_ID, m_C_BPartner_ID)</c>. To keep
/// <c>cmd_select</c> working unchanged once that panel is completed, <see cref="createInfoPanel"/> uses the six-argument
/// constructor reflectively when the panel type declares one, and otherwise falls back to the two-argument stub
/// constructor. Until the panel lands the SQL/title lookup and the selection comparison still run, but the panel yields
/// instance 0 / locator 0 / name null, so "Select Existing" cannot return a chosen instance. This is the one known
/// behaviour gap.</description></item>
/// <item><description><c>DB.PrepareStatement</c> JDBC parameter binding is folded into the positional parameter array;
/// the <c>ResultSet</c> is a <see cref="System.Data.Common.DbDataReader"/> read through <see cref="JdbcRead"/>
/// (Java's 1-based ordinals become 0-based: <c>rs.getString(1)/(2)</c> → <c>JdbcRead.GetString(rs, 0)/(1)</c>,
/// <c>rs.getInt(3)</c> → <c>JdbcRead.GetInt(rs, 2)</c>); <c>DB.close</c> is the <c>using</c> scope. SQL and title text are
/// identical to Java, including <c>X_M_MovementLine.COLUMNNAME_M_Locator_ID</c>.</description></item>
/// <item><description><c>BigDecimal</c> → <see cref="decimal"/>; <c>java.sql.Timestamp</c> → <see cref="DateTime"/>;
/// Java's <c>setScale(1, RoundingMode.HALF_UP)</c> for a value of scale 0 becomes
/// <see cref="decimal.Round(decimal,int,MidpointRounding)"/> with <see cref="MidpointRounding.AwayFromZero"/>, which
/// produces the same <c>"x.0"</c> text and value Java stores. <c>Datebox.getValue()</c> returns <c>object?</c> in the
/// port, so the guarantee date is read with an <c>is DateTime</c> pattern. <c>String.valueOf(int)</c> becomes
/// <c>ToString(CultureInfo.InvariantCulture)</c>; <c>Level.SEVERE</c> becomes <see cref="LogLevel.Severe"/> and
/// <c>log.config/fine/info/warning/severe</c> become the <see cref="CLogger"/> methods.</description></item>
/// <item><description>Null-safety: Java dereferences <c>getMAttributeSet()</c>, <c>getMAttributeValues()</c>,
/// <c>MProduct.get(...)</c>, the selected list item and the text-box texts without checks. The port guards the cases
/// where the stand-ins/DB can yield <see langword="null"/> (missing product, missing attribute-set values array, no
/// selected item, null text) instead of throwing; behaviour is unchanged whenever those values are present.
/// Java's quirks are preserved: <c>saveSelection</c> indexes <c>m_editors</c> with the attribute index although the list
/// only holds writable editors (it can throw when read-only product attributes are shown), the guarantee date is written
/// and marks the instance changed even when unchanged, and <c>cmd_newEdit</c> still dereferences the attribute set when
/// the lot/serial fields are toggled.</description></item>
/// </list>
/// </remarks>
public class WPAttributeDialog : Component.Window
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = -7810825026970615029L;

    /// <summary>Length of an instance value (Java <c>INSTANCE_VALUE_LENGTH</c>, 40; kept for parity).</summary>
    private const int INSTANCE_VALUE_LENGTH = 40;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(WPAttributeDialog));

    /// <summary>Window number (Java <c>m_WindowNo</c>).</summary>
    private int m_WindowNo;

    /// <summary>The attribute set instance being edited (Java <c>m_masi</c>); <see langword="null"/> until dynamic init.</summary>
    private MAttributeSetInstance m_masi = null!;

    /// <summary>M_AttributeSetInstance_ID (Java <c>m_M_AttributeSetInstance_ID</c>).</summary>
    private int m_M_AttributeSetInstance_ID;

    /// <summary>M_Locator_ID (Java <c>m_M_Locator_ID</c>).</summary>
    private int m_M_Locator_ID;

    /// <summary>Instance name (Java <c>m_M_AttributeSetInstanceName</c>).</summary>
    private string? m_M_AttributeSetInstanceName;

    /// <summary>M_Product_ID (Java <c>m_M_Product_ID</c>).</summary>
    private int m_M_Product_ID;

    /// <summary>C_BPartner_ID (Java <c>m_C_BPartner_ID</c>).</summary>
    private int m_C_BPartner_ID;

    /// <summary>AD_Column_ID (Java <c>m_AD_Column_ID</c>).</summary>
    private int m_AD_Column_ID;

    /// <summary>Parent window number (Java <c>m_WindowNoParent</c>).</summary>
    private int m_WindowNoParent;

    /// <summary>Enter product attributes (Java <c>m_productWindow</c>).</summary>
    private bool m_productWindow;

    /// <summary>Change flag (Java <c>m_changed</c>).</summary>
    private bool m_changed;

    /// <summary>Row counter (Java <c>m_row</c>).</summary>
    private int m_row;

    /// <summary>
    /// List of writable editors (Java <c>ArrayList&lt;HtmlBasedComponent&gt; m_editors</c>). The port's <c>Textbox</c> and
    /// <c>Listbox</c> do not share <c>HtmlBasedComponent</c>, so the entries are <c>object</c>; see the type remarks.
    /// </summary>
    private readonly List<object> m_editors = [];

    /// <summary>The "new/edit instance" check box (Java <c>cbNewEdit</c>).</summary>
    private readonly Component.Checkbox cbNewEdit = new();

    /// <summary>The "select existing instance" button (Java <c>bSelect</c>).</summary>
    private readonly Component.Button bSelect = new();

    /// <summary>The lot text field (Java <c>fieldLotString</c>).</summary>
    private readonly Component.Textbox fieldLotString = new();

    /// <summary>The lot selection list (Java <c>fieldLot</c>).</summary>
    private Component.Listbox fieldLot = new();

    /// <summary>The "new lot" button (Java <c>bLot</c>).</summary>
    private readonly Component.Button bLot = new(Util.CleanAmp(Msg.GetMsg(Env.GetCtx(), "New")) ?? string.Empty);

    /// <summary>The lot popup menu (Java <c>popupMenu</c>); local stand-in for ZK's <c>Menupopup</c>.</summary>
    private readonly Menupopup popupMenu = new();

    /// <summary>The lot "zoom" menu item (Java <c>mZoom</c>).</summary>
    private Component.Menuitem? mZoom;

    /// <summary>The serial number field (Java <c>fieldSerNo</c>).</summary>
    private readonly Component.Textbox fieldSerNo = new();

    /// <summary>The "new serial number" button (Java <c>bSerNo</c>).</summary>
    private readonly Component.Button bSerNo = new(Util.CleanAmp(Msg.GetMsg(Env.GetCtx(), "New")) ?? string.Empty);

    /// <summary>The guarantee date field (Java <c>fieldGuaranteeDate</c>).</summary>
    private readonly Component.Datebox fieldGuaranteeDate = new();

    /// <summary>The read-only description field (Java <c>fieldDescription</c>).</summary>
    private readonly Component.Textbox fieldDescription = new();

    /// <summary>The border layout holding centre and south regions (Java <c>mainLayout</c>).</summary>
    private readonly Component.Borderlayout mainLayout = new();

    /// <summary>The centre panel holding the dynamic grid (Java <c>centerPanel</c>).</summary>
    private readonly Component.Panel centerPanel = new();

    /// <summary>The grid of attribute rows (Java <c>centerLayout</c>).</summary>
    private readonly Component.Grid centerLayout = new();

    /// <summary>The OK/Cancel bar (Java <c>confirmPanel</c>).</summary>
    private readonly Component.ConfirmPanel confirmPanel = new(true);

    /// <summary>The column name of the attribute field, read from <c>AD_Column</c> (Java <c>m_columnName</c>).</summary>
    private string? m_columnName;

    /// <summary>The product (Java <c>m_product</c>); loaded only when <c>M_Product_ID != 0</c>.</summary>
    private MProduct? m_product;

    /// <summary>Whether the product has an instance / product attributes are shown (Java <c>m_productASI</c>).</summary>
    private bool m_productASI;

    /// <summary>Private stand-in for ZK's <c>org.zkoss.zul.Menupopup</c> (only a child list is used by this dialog).</summary>
    private sealed class Menupopup
    {
        /// <summary>The popup children (Java ZK <c>getChildren</c>).</summary>
        public List<object?> Children { get; } = [];

        /// <summary>Java ZK <c>appendChild(Component)</c>.</summary>
        public void appendChild(object? child) => Children.Add(child);
    }

    /// <summary>Product attribute instance dialog (Java's constructor).</summary>
    /// <param name="M_AttributeSetInstance_ID">product attribute set instance id.</param>
    /// <param name="M_Product_ID">product id.</param>
    /// <param name="C_BPartner_ID">business partner id.</param>
    /// <param name="productWindow">whether this is the product window (define Product Instance).</param>
    /// <param name="AD_Column_ID">column id.</param>
    /// <param name="WindowNo">parent window number.</param>
    public WPAttributeDialog(int M_AttributeSetInstance_ID,
        int M_Product_ID, int C_BPartner_ID,
        bool productWindow, int AD_Column_ID, int WindowNo)
        : base()
    {
        setTitle(Msg.Translate(Env.GetCtx(), "M_AttributeSetInstance_ID"));
        setAttribute("modal", true);
        setBorder("normal");
        setWidth("500px");
        setHeight("600px");
        setSizable(true);

        log.Config("M_AttributeSetInstance_ID=" + M_AttributeSetInstance_ID
            + ", M_Product_ID=" + M_Product_ID
            + ", C_BPartner_ID=" + C_BPartner_ID
            + ", ProductW=" + productWindow + ", Column=" + AD_Column_ID);
        m_WindowNo = SessionManager.getAppDesktop() is org.adempiere.webui.desktop.IDesktop desktop
            ? desktop.registerWindow(this)
            : 0;
        m_M_AttributeSetInstance_ID = M_AttributeSetInstance_ID;
        m_M_Product_ID = M_Product_ID;
        m_C_BPartner_ID = C_BPartner_ID;
        m_productWindow = productWindow;
        m_AD_Column_ID = AD_Column_ID;
        m_WindowNoParent = WindowNo;

        //	get columnName from ad_column
        m_columnName = MColumn.GetColumnName(Env.GetCtx(), AD_Column_ID);
        if (string.IsNullOrWhiteSpace(m_columnName))
        {
            //	fallback
            m_columnName = "M_AttributeSetInstance_ID";
        }

        try
        {
            init();
        }
        catch (Exception ex)
        {
            log.Log(LogLevel.Severe, "VPAttributeDialog" + ex);
        }

        //	Dynamic Init
        if (!initAttributes())
        {
            dispose();
            return;
        }

        AEnv.showCenterScreen(this);
    }

    /// <summary>Layout (Java <c>init()</c>): builds the border layout (centre panel + confirm bar) and wires its listener.</summary>
    private void init()
    {
        appendChild(mainLayout);
        mainLayout.setWidth("100%");
        mainLayout.setHeight("100%");

        var center = new Component.Center();
        center.setFlex(true);
        center.appendChild(centerPanel);
        mainLayout.appendChild(center);

        var south = new Component.South();
        south.appendChild(confirmPanel);
        mainLayout.appendChild(south);

        centerPanel.appendChild(centerLayout);
        centerLayout.setOddRowSclass("even");
        //
        confirmPanel.addActionListener("onClick", this);
        //	The port's ConfirmPanel(bool) ctor does not register the created buttons in the left/right/center lists;
        //	attach the same listener directly so the onClick listener reaches this dialog like in Java.
        foreach (var button in confirmPanel.Buttons)
        {
            button.addEventListener("onClick", this);
        }
    }

    /// <summary>Dynamic initialisation of the attribute lines (Java <c>initAttributes()</c>).</summary>
    /// <returns>whether the dialog was initialised.</returns>
    private bool initAttributes()
    {
        var rows = new Component.Rows();
        centerLayout.appendChild(rows);

        if (m_M_Product_ID == 0 && !m_productWindow)
        {
            return false;
        }

        MAttributeSet? attributeSet = null;

        if (m_M_Product_ID != 0)
        {
            //	Get Model
            m_product = MProduct.Get(Env.GetCtx(), m_M_Product_ID);
            if (m_product!.M_AttributeSetInstance_ID > 0)
            {
                m_productASI = true;
                //	The product has an instance associated with it.
                if (m_M_AttributeSetInstance_ID != m_product.M_AttributeSetInstance_ID)
                {
                    log.Fine("Different ASI than what is specified on Product!");
                }
            }
            else
            {
                //	Only show product attributes when in the product window.
                m_productASI = m_productWindow;
            }

            var masi = MAttributeSetInstance.Get(Env.GetCtx(), m_M_AttributeSetInstance_ID, m_M_Product_ID);
            if (masi == null)
            {
                log.Severe("No Model for M_AttributeSetInstance_ID=" + m_M_AttributeSetInstance_ID
                    + ", M_Product_ID=" + m_M_Product_ID);
                return false;
            }

            m_masi = masi;
            Env.SetContext(Env.GetCtx(), m_WindowNo, "M_AttributeSet_ID", m_masi.M_AttributeSet_ID);

            //	Get Attribute Set
            attributeSet = m_masi.GetMAttributeSet();
        }
        else
        {
            var M_AttributeSet_ID = Env.GetContextAsInt(Env.GetCtx(), m_WindowNoParent, "M_AttributeSet_ID");
            m_masi = new MAttributeSetInstance(Env.GetCtx(), 0, M_AttributeSet_ID, null);
            attributeSet = m_masi.GetMAttributeSet();
        }

        //	Product has no Attribute Set
        if (attributeSet == null)
        {
            FDialog.error(m_WindowNo, this, "PAttributeNoAttributeSet");
            return false;
        }

        //	BF3468823 Show Product Attributes
        //	Product attributes can be shown in any window but are read/write only in the product
        //	window. Instance attributes are shown in any window but the product window and are
        //	always read/write. The two are exclusive and can't co-exist.
        if (!m_productWindow || !m_productASI)	//	Set Instance Attributes and dialog controls
        {
            if (!m_productASI)	//	Instance attributes possible. Set up controls.
            {
                var row = new Component.Row();

                //	New/Edit - Selection
                if (m_M_AttributeSetInstance_ID == 0)		//	new
                {
                    cbNewEdit.setText(Util.CleanAmp(Msg.GetMsg(Env.GetCtx(), "NewRecord")));
                }
                else
                {
                    cbNewEdit.setText(Util.CleanAmp(Msg.GetMsg(Env.GetCtx(), "EditRecord")));
                }

                cbNewEdit.addActionListener(this);
                row.appendChild(cbNewEdit);
                bSelect.setLabel(Util.CleanAmp(Msg.GetMsg(Env.GetCtx(), "SelectExisting")));
                bSelect.setImage("images/PAttribute16.png");
                bSelect.addEventListener("onClick", this);
                row.appendChild(bSelect);
                rows.appendChild(row);
            }

            //	Add the Instance Attributes if any. If its a product attribute set this will do nothing.
            var attributes = attributeSet.GetMAttributes(true); // True = Instances
            log.Fine("Instance Attributes=" + attributes.Length);
            for (var i = 0; i < attributes.Length; i++)
            {
                addAttributeLine(rows, attributes[i], false, false);
            }
        }

        //	Product attributes can be shown in any window but are read/write in the Product window only.
        //	This will do nothing if it is an instance attribute set.
        {
            var attributes = attributeSet.GetMAttributes(false); // False = products
            log.Fine("Product Attributes=" + attributes.Length);
            for (var i = 0; i < attributes.Length; i++)
            {
                addAttributeLine(rows, attributes[i], true, !m_productWindow);
            }
        }

        //	Lot
        if ((!m_productWindow || !m_productASI) && isLot(attributeSet))
        {
            var row = new Component.Row();
            row.setParent(rows);
            m_row++;
            var label = new Component.Label(Util.CleanAmp(Msg.Translate(Env.GetCtx(), "Lot")));
            row.appendChild(label);
            row.appendChild(fieldLotString);
            fieldLotString.setText(m_masi.Lot);

            var keyNamePairLotList = MLot.GetByAttributeSetId(Env.GetCtx(), m_masi.M_AttributeSet_ID,
                    m_masi.Get_TrxName())
                .Select(lot => new KeyNamePair(lot.M_Lot_ID, lot.Name))
                .ToList();
            fieldLot = new Component.Listbox();
            fieldLot.setMold("select");
            foreach (var lot in keyNamePairLotList)
            {
                fieldLot.appendItem(lot.Name, lot.Key);
            }

            label = new Component.Label(Util.CleanAmp(Msg.Translate(Env.GetCtx(), "M_Lot_ID")));
            row = new Component.Row();
            row.setParent(rows);
            m_row++;
            row.appendChild(label);
            row.appendChild(fieldLot);
            if (m_masi.M_Lot_ID != 0)
            {
                for (var i = 1; i < fieldLot.getItemCount(); i++)
                {
                    var pp = fieldLot.getItemAtIndex(i);
                    if (pp?.Value is int lotId && lotId == m_masi.M_Lot_ID)
                    {
                        fieldLot.setSelectedIndex(i);
                        fieldLotString.setReadonly(true);
                        break;
                    }
                }
            }

            fieldLot.addEventListener("onSelect", this);
            //	New Lot Button
            if (m_masi.GetMAttributeSet()!.M_LotCtl_ID != 0)
            {
                if (MRole.GetDefault().IsTableAccess(MLot.Table_ID, false)
                    && MRole.GetDefault().IsTableAccess(MLotCtl.Table_ID, false)
                    && !m_masi.IsExcludeLot(m_AD_Column_ID, isSOTrx(Env.GetCtx(), m_WindowNoParent)))
                {
                    row = new Component.Row();
                    row.setParent(rows);
                    m_row++;
                    row.appendChild(bLot);
                    bLot.addEventListener("onClick", this);
                }
            }

            //	Popup
            mZoom = new Component.Menuitem { Label = Msg.GetMsg(Env.GetCtx(), "Zoom") };
            mZoom.addEventListener("onClick", this);
            popupMenu.appendChild(mZoom);
            appendChild(popupMenu);
        }	//	Lot

        //	SerNo
        if ((!m_productWindow || !m_productASI) && isSerNo(attributeSet))
        {
            var row = new Component.Row();
            row.setParent(rows);
            m_row++;
            var label = new Component.Label(Util.CleanAmp(Msg.Translate(Env.GetCtx(), "SerNo")));
            row.appendChild(label);
            row.appendChild(fieldSerNo);
            fieldSerNo.setText(m_masi.SerNo);

            //	New SerNo Button
            if (m_masi.GetMAttributeSet()!.M_SerNoCtl_ID != 0)
            {
                if (MRole.GetDefault().IsTableAccess(MSerNoCtl.Table_ID, false)
                    && !m_masi.IsExcludeSerNo(m_AD_Column_ID, isSOTrx(Env.GetCtx(), m_WindowNoParent)))
                {
                    row = new Component.Row();
                    row.setParent(rows);
                    m_row++;
                    row.appendChild(bSerNo);
                    bSerNo.addEventListener("onClick", this);
                }
            }
        }	//	SerNo

        //	GuaranteeDate
        if ((!m_productWindow || !m_productASI) && isGuaranteeDate(attributeSet))
        {
            var row = new Component.Row();
            row.setParent(rows);
            m_row++;
            var label = new Component.Label(Util.CleanAmp(Msg.Translate(Env.GetCtx(), "GuaranteeDate")));
            if (m_M_AttributeSetInstance_ID == 0)
            {
                fieldGuaranteeDate.setValue(m_masi.GetGuaranteeDate(true));
            }
            else
            {
                fieldGuaranteeDate.setValue(m_masi.GetGuaranteeDate(false));
            }

            row.appendChild(label);
            row.appendChild(fieldGuaranteeDate);
        }	//	GuaranteeDate

        if (m_row == 0)
        {
            FDialog.error(m_WindowNo, this, "PAttributeNoInfo");
            return false;
        }

        //	New/Edit Window
        if (!m_productWindow)
        {
            cbNewEdit.setChecked(m_M_AttributeSetInstance_ID == 0);
            cmd_newEdit();
        }

        //	Attribute Set Instance Description
        var descriptionLabel = new Component.Label(Util.CleanAmp(Msg.Translate(Env.GetCtx(), "Description")));
        fieldDescription.setText(m_masi.Description);
        fieldDescription.setReadonly(true);
        var descriptionRow = new Component.Row();
        descriptionRow.setParent(rows);
        descriptionRow.appendChild(descriptionLabel);
        descriptionRow.appendChild(fieldDescription);

        return true;
    }	//	initAttributes

    /// <summary>Adds an attribute line (Java <c>addAttributeLine(Rows, MAttribute, boolean, boolean)</c>).</summary>
    /// <param name="rows">the grid rows.</param>
    /// <param name="attribute">the attribute.</param>
    /// <param name="product">whether it is a product-level attribute.</param>
    /// <param name="readOnly">whether the value is read-only.</param>
    private void addAttributeLine(Component.Rows rows, MAttribute attribute, bool product, bool readOnly)
    {
        log.Fine(attribute + ", Product=" + product + ", R/O=" + readOnly);

        m_row++;
        var label = new Component.Label(attribute.Name);
        if (product)
        {
            label.setStyle("font-weight: bold");
        }

        if (attribute.Description != null)
        {
            label.setTooltiptext(attribute.Description);
        }

        var row = rows.newRow();
        row.appendChild(label.rightAlign());
        //
        var instance = attribute.GetMAttributeInstance(m_M_AttributeSetInstance_ID);
        if (MAttribute.ATTRIBUTEVALUETYPE_List.Equals(attribute.AttributeValueType))
        {
            var values = attribute.GetMAttributeValues() ?? Array.Empty<MAttributeValue?>();	//	optional = null
            var editor = new Component.Listbox();
            editor.setMold("select");
            foreach (var value in values)
            {
                _ = editor.appendItem(value != null ? value.Name : "", value);
            }

            var found = false;
            if (instance != null)
            {
                for (var i = 0; i < values.Length; i++)
                {
                    if (values[i] != null && values[i]!.M_AttributeValue_ID == instance.M_AttributeValue_ID)
                    {
                        editor.setSelectedIndex(i);
                        found = true;
                        break;
                    }
                }

                if (found)
                {
                    log.Fine("Attribute=" + attribute.Name + " #" + values.Length + " - found: " + instance);
                }
                else
                {
                    log.Warning("Attribute=" + attribute.Name + " #" + values.Length + " - NOT found: " + instance);
                }
            }	//	setComboBox
            else
            {
                log.Fine("Attribute=" + attribute.Name + " #" + values.Length + " no instance");
            }

            row.appendChild(editor);
            if (readOnly)
            {
                editor.setEnabled(false);
            }
            else
            {
                m_editors.Add(editor);
            }
        }
        else if (MAttribute.ATTRIBUTEVALUETYPE_Number.Equals(attribute.AttributeValueType))
        {
            var editor = new Component.NumberBox(false);
            if (instance != null)
            {
                editor.setValue(instance.ValueNumber);
            }
            else
            {
                editor.setValue(0m);	//	Java: Env.ZERO (the ported Env does not declare it)
            }

            row.appendChild(editor);
            if (readOnly)
            {
                editor.setEnabled(false);
            }
            else
            {
                m_editors.Add(editor);
            }
        }
        else	//	Text Field
        {
            var editor = new Component.Textbox();
            if (instance != null)
            {
                editor.setText(instance.Value);
            }

            row.appendChild(editor);
            if (readOnly)
            {
                editor.setEnabled(false);
            }
            else
            {
                m_editors.Add(editor);
            }
        }
    }	//	addAttributeLine

    /// <summary>Java <c>dispose()</c>: clears the window context, writes the instance/locator into the parent
    /// <c>TAB_INFO</c> context and detaches (closes) the window.</summary>
    public new void dispose()
    {
        Env.ClearWinContext(Env.GetCtx(), m_WindowNo);
        //
        Env.SetContext(Env.GetCtx(), m_WindowNoParent, Env.TAB_INFO, m_columnName,
            m_M_AttributeSetInstance_ID.ToString(CultureInfo.InvariantCulture));
        Env.SetContext(Env.GetCtx(), m_WindowNoParent, Env.TAB_INFO, "M_Locator_ID",
            m_M_Locator_ID.ToString(CultureInfo.InvariantCulture));
        //
        base.dispose();
        if (SessionManager.getAppDesktop() is org.adempiere.webui.desktop.IDesktop desktop)
        {
            _ = desktop.closeActiveWindow();
        }
    }	//	dispose

    /// <summary>Handles the dialog events (Java <c>onEvent(Event)</c>). The argument may be a <see cref="ZkEvent"/>
    /// (its target is matched), the target component itself, or an <c>"Ok"</c>/<c>"Cancel"</c> id string.</summary>
    /// <param name="e">the event (or the event target).</param>
    public void onEvent(object? e)
    {
        var target = e is ZkEvent zkEvent ? zkEvent.getTarget() : e;

        //	Select Instance
        if (ReferenceEquals(target, bSelect))
        {
            if (cmd_select())
            {
                dispose();
            }
        }
        //	New/Edit
        else if (ReferenceEquals(target, cbNewEdit))
        {
            cmd_newEdit();
        }
        //	Select Lot from existing
        else if (ReferenceEquals(target, fieldLot))
        {
            var pp = fieldLot.getSelectedItem();
            if (pp != null && pp.Value is int lotId && lotId != -1)
            {
                fieldLotString.setText(pp.Label);
                fieldLotString.setReadonly(true);
                m_masi.M_Lot_ID = lotId;
            }
            else
            {
                fieldLotString.setReadonly(false);
                m_masi.M_Lot_ID = 0;
            }
        }
        //	Create New Lot
        else if (ReferenceEquals(target, bLot))
        {
            var pp = createLot(m_M_Product_ID);
            if (pp != null)
            {
                var item = new Component.ListItem(pp.Name, pp.Key);
                fieldLot.Items.Add(item);
                fieldLot.setSelectedItem(item);
                fieldLotString.setText(m_masi.Lot);
                fieldLotString.setReadonly(true);
            }
        }
        //	Create New SerNo
        else if (ReferenceEquals(target, bSerNo))
        {
            fieldSerNo.setText(m_masi.GetSerNo(true));
        }
        //	OK
        else if (isTargetId(target, "Ok"))
        {
            if (saveSelection())
            {
                dispose();
            }
        }
        //	Cancel
        else if (isTargetId(target, "Cancel"))
        {
            //  Don't try to delete product ASIs.  They can only be cleared
            //  in the product window.
            if (m_productWindow || !m_productASI)
            {
                m_changed = m_M_AttributeSetInstance_ID != 0;
                m_M_AttributeSetInstance_ID = 0;
                m_M_Locator_ID = 0;
            }

            dispose();
        }
        //	Zoom M_Lot
        else if (ReferenceEquals(target, mZoom))
        {
            cmd_zoom();
        }
        else
        {
            log.Log(LogLevel.Severe, "not found - " + e);
        }
    }	//	onEvent

    /// <summary>Instance selection button (Java <c>cmd_select()</c>).</summary>
    /// <returns>whether an instance was selected.</returns>
    private bool cmd_select()
    {
        log.Config("");

        var M_Warehouse_ID = Env.GetContextAsInt(Env.GetCtx(), m_WindowNoParent, "M_Warehouse_ID");

        var C_DocType_ID = Env.GetContextAsInt(Env.GetCtx(), m_WindowNoParent, "C_DocType_ID");
        if (C_DocType_ID > 0)
        {
            var doctype = new MDocType(Env.GetCtx(), C_DocType_ID, null);
            var docbase = doctype.DocBaseType;
            if (docbase != null && docbase.Equals(MDocType.DOCBASETYPE_MaterialReceipt))
            {
                M_Warehouse_ID = 0;
            }
        }

        //	teo_sarca [ 1564520 ] Inventory Move: can't select existing attributes
        //	Trifon - Always read Locator from Context. There are too many windows to read explicitly one by one.
        var M_Locator_ID = 0;
        M_Locator_ID = Env.GetContextAsInt(Env.GetCtx(), m_WindowNoParent, X_M_MovementLine.COLUMNNAME_M_Locator_ID, true); // only window

        var title = "";
        //	Get Text
        var sql = "SELECT p.Name, w.Name, w.M_Warehouse_ID FROM M_Product p, M_Warehouse w "
            + "WHERE p.M_Product_ID=? AND w.M_Warehouse_ID"
                + (M_Locator_ID <= 0 ? "=?" : " IN (SELECT M_Warehouse_ID FROM M_Locator where M_Locator_ID=?)"); // teo_sarca [ 1564520 ]
        try
        {
            using var pstmt = DB.PrepareStatement(sql,
                [m_M_Product_ID, M_Locator_ID <= 0 ? M_Warehouse_ID : M_Locator_ID], null);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                title = ": " + JdbcRead.GetString(rs, 0) + " - " + JdbcRead.GetString(rs, 1);
                M_Warehouse_ID = JdbcRead.GetInt(rs, 2); // fetch the actual warehouse - teo_sarca [ 1564520 ]
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }

        //
        var pai = createInfoPanel(title, M_Warehouse_ID, M_Locator_ID);
        //
        if (m_M_AttributeSetInstance_ID != pai.getM_AttributeSetInstance_ID()
            || !(m_M_AttributeSetInstance_ID == 0 && pai.getM_AttributeSetInstance_ID() == -1))
        {
            m_changed = true;
            //
            if (pai.getM_AttributeSetInstance_ID() != -1)
            {
                m_M_AttributeSetInstance_ID = pai.getM_AttributeSetInstance_ID();
                m_M_AttributeSetInstanceName = pai.getM_AttributeSetInstanceName();
                m_M_Locator_ID = pai.getM_Locator_ID();
            }
            else
            {
                m_M_AttributeSetInstance_ID = 0;
                m_M_AttributeSetInstanceName = "";
                // Leave the locator alone
            }
        }

        return m_changed;
    }	//	cmd_select

    /// <summary>
    /// Creates the attribute-instance info panel (Java's <c>new InfoPAttributeInstancePanel(this, title, M_Warehouse_ID,
    /// M_Locator_ID, m_M_Product_ID, m_C_BPartner_ID)</c>). The ported panel is currently a stub with only the
    /// two-argument constructor, so the six-argument constructor is used reflectively when present and the two-argument
    /// constructor is the fallback; see the type remarks.
    /// </summary>
    /// <param name="title">the panel title.</param>
    /// <param name="warehouseId">the warehouse id.</param>
    /// <param name="locatorId">the locator id.</param>
    /// <returns>the info panel.</returns>
    private InfoPAttributeInstancePanel createInfoPanel(string title, int warehouseId, int locatorId)
    {
        //	Prefer the six-argument Java constructor; fall back to the two-argument stub constructor. Both are invoked
        //	reflectively so that replacing the stub with the complete panel does not change this call site.
        foreach (var parameterCount in new[] { 6, 2 })
        {
            var constructor = typeof(InfoPAttributeInstancePanel).GetConstructors()
                .FirstOrDefault(c => c.GetParameters().Length == parameterCount);
            if (constructor == null)
            {
                continue;
            }

            try
            {
                object?[] arguments = parameterCount == 6
                    ? [this, title, warehouseId, locatorId, m_M_Product_ID, m_C_BPartner_ID]
                    : [this, title];
                return (InfoPAttributeInstancePanel)constructor.Invoke(arguments);
            }
            catch (Exception ex)
            {
                log.Log(LogLevel.Severe, "InfoPAttributeInstancePanel", ex);
            }
        }

        throw new InvalidOperationException("InfoPAttributeInstancePanel has no (parent, title, warehouse, locator, product, bpartner) or (parent, title) constructor.");
    }

    /// <summary>Instance new/edit switch (Java <c>cmd_newEdit()</c>).</summary>
    private void cmd_newEdit()
    {
        var rw = cbNewEdit.isChecked();
        log.Config("R/W=" + rw + " " + m_masi);
        //
        fieldLotString.setReadonly(!(rw && m_masi.M_Lot_ID == 0));
        if (fieldLot != null)
        {
            fieldLot.setEnabled(rw);
        }

        bLot.setEnabled(rw);
        fieldSerNo.setReadonly(!rw);
        bSerNo.setEnabled(rw);
        fieldGuaranteeDate.readOnly = !rw;
        //
        for (var i = 0; i < m_editors.Count; i++)
        {
            var editor = m_editors[i];
            if (editor is Component.Textbox textbox) // Java: instanceof InputElement
            {
                textbox.setReadonly(!rw);
            }
            else if (editor is Component.Listbox listbox)
            {
                listbox.setEnabled(rw);
            }
            else if (editor is Component.NumberBox numberBox)
            {
                numberBox.setEnabled(rw);
            }
        }
    }	//	cmd_newEdit

    /// <summary>Zoom M_Lot (Java <c>cmd_zoom()</c>).</summary>
    private void cmd_zoom()
    {
        var M_Lot_ID = 0;
        var pp = fieldLot.getSelectedItem();
        if (pp?.Value is int lotId)
        {
            M_Lot_ID = lotId;
        }

        var zoomQuery = new MQuery("M_Lot");
        zoomQuery.AddRestriction("M_Lot_ID", MQuery.EQUAL, M_Lot_ID);
        log.Info(zoomQuery.ToString());
        //
        var AD_Window_ID = MWindow.GetWindow_ID("Lot");		//	Lot
        AEnv.zoom(AD_Window_ID, zoomQuery);
    }	//	cmd_zoom

    /// <summary>Save selection (Java <c>saveSelection()</c>).</summary>
    /// <returns>whether it was saved.</returns>
    private bool saveSelection()
    {
        log.Info("");
        var attributeSet = m_masi.GetMAttributeSet();
        if (attributeSet == null)
        {
            return true;
        }

        //
        m_changed = false;
        var mandatory = "";
        if (!m_productWindow && isLot(attributeSet))
        {
            log.Fine("Lot=" + fieldLotString.getText());
            var text = fieldLotString.getText();
            m_masi.Lot = text;
            if (isLotMandatory(attributeSet) && string.IsNullOrEmpty(text))
            {
                mandatory += " - " + Msg.Translate(Env.GetCtx(), "Lot");
            }

            m_changed = true;
        }	//	Lot

        if (!m_productWindow && isSerNo(attributeSet))
        {
            log.Fine("SerNo=" + fieldSerNo.getText());
            var text = fieldSerNo.getText();
            m_masi.SerNo = text;
            if (isSerNoMandatory(attributeSet) && string.IsNullOrEmpty(text))
            {
                mandatory += " - " + Msg.Translate(Env.GetCtx(), "SerNo");
            }

            m_changed = true;
        }	//	SerNo

        if (!m_productWindow && isGuaranteeDate(attributeSet))
        {
            log.Fine("GuaranteeDate=" + fieldGuaranteeDate.getValue());
            var gDate = fieldGuaranteeDate.getValue() is DateTime value ? value : (DateTime?)null;
            m_masi.GuaranteeDate = gDate;
            if (isGuaranteeDateMandatory(attributeSet) && gDate == null)
            {
                mandatory += " - " + Msg.Translate(Env.GetCtx(), "GuaranteeDate");
            }

            m_changed = true;
        }	//	GuaranteeDate

        //	***	Save Attributes ***
        //	New Instance
        if (m_changed || m_masi.M_AttributeSetInstance_ID == 0)
        {
            _ = m_masi.Save();
            m_M_AttributeSetInstance_ID = m_masi.M_AttributeSetInstance_ID;
            m_M_AttributeSetInstanceName = m_masi.Description;
        }

        //  Save attributes
        if (m_M_AttributeSetInstance_ID > 0)
        {
            //	Save Instance Attributes
            var attributes = attributeSet.GetMAttributes(!m_productASI);
            for (var i = 0; i < attributes.Length; i++)
            {
                if (MAttribute.ATTRIBUTEVALUETYPE_List.Equals(attributes[i].AttributeValueType))
                {
                    var editor = (Component.Listbox)m_editors[i];
                    var item = editor.getSelectedItem();
                    var value = item != null ? item.Value as MAttributeValue : null;
                    log.Fine(attributes[i].Name + "=" + value);
                    if (isMandatory(attributes[i]) && value == null)
                    {
                        mandatory += " - " + attributes[i].Name;
                    }

                    attributes[i].SetMAttributeInstance(m_M_AttributeSetInstance_ID, value);
                }
                else if (MAttribute.ATTRIBUTEVALUETYPE_Number.Equals(attributes[i].AttributeValueType))
                {
                    var editor = (Component.NumberBox)m_editors[i];
                    var value = editor.getValue();
                    log.Fine(attributes[i].Name + "=" + value);
                    if (isMandatory(attributes[i]) && value == null)
                    {
                        mandatory += " - " + attributes[i].Name;
                    }

                    //	setMAttributeInstance doesn't work without decimal point
                    if (value is { } number && number.Scale == 0)
                    {
                        value = decimal.Round(number, 1, MidpointRounding.AwayFromZero);
                    }

                    attributes[i].SetMAttributeInstance(m_M_AttributeSetInstance_ID, value);
                }
                else
                {
                    var editor = (Component.Textbox)m_editors[i];
                    var value = editor.getText();
                    log.Fine(attributes[i].Name + "=" + value);
                    if (isMandatory(attributes[i]) && string.IsNullOrEmpty(value))
                    {
                        mandatory += " - " + attributes[i].Name;
                    }

                    attributes[i].SetMAttributeInstance(m_M_AttributeSetInstance_ID, value);
                }
            }	//	for all attributes
            m_changed = true;
        }	//	for all attributes

        //	Save Model
        if (m_changed)
        {
            m_masi.SetDescription();
            _ = m_masi.Save();
        }

        m_M_AttributeSetInstance_ID = m_masi.M_AttributeSetInstance_ID;
        m_M_AttributeSetInstanceName = m_masi.Description;
        //
        if (mandatory.Length > 0)
        {
            FDialog.error(m_WindowNo, this, "FillMandatory", mandatory);
            return false;
        }

        return true;
    }	//	saveSelection

    /// <summary>Gets the instance id (Java <c>getM_AttributeSetInstance_ID()</c>).</summary>
    /// <returns>the instance id.</returns>
    public int getM_AttributeSetInstance_ID() => m_M_AttributeSetInstance_ID;

    /// <summary>Gets the instance name (Java <c>getM_AttributeSetInstanceName()</c>).</summary>
    /// <returns>the instance name.</returns>
    public string? getM_AttributeSetInstanceName() => m_M_AttributeSetInstanceName;

    /// <summary>Gets the locator id (Java <c>getM_Locator_ID()</c>).</summary>
    /// <returns>the <c>M_Locator_ID</c>.</returns>
    public int getM_Locator_ID() => m_M_Locator_ID;

    /// <summary>Whether the value changed (Java <c>isChanged()</c>).</summary>
    /// <returns>the flag.</returns>
    public bool isChanged() => m_changed;

    /// <summary>
    /// Whether the target of an event carries the given button id (Java <c>e.getTarget().getId().equals(id)</c>).
    /// The ported <see cref="Component.Button.getId"/> is its name, which <c>ConfirmPanel</c> sets to <c>"Ok"</c> /
    /// <c>"Cancel"</c>; a plain id string is accepted too.
    /// </summary>
    /// <param name="target">the event target.</param>
    /// <param name="id">the expected id.</param>
    /// <returns>whether the ids match.</returns>
    private static bool isTargetId(object? target, string id)
    {
        var targetId = target switch
        {
            Component.Button button => button.getId(),
            string value => value,
            _ => null,
        };
        return string.Equals(targetId, id, StringComparison.Ordinal);
    }

    /// <summary>
    /// Creates a new lot for the product and selects it - the local reproduction of the Java
    /// <c>MAttributeSetInstance.createLot(int)</c> body (omitted by the ported model), on the ported <c>MLotCtl</c>.
    /// </summary>
    /// <param name="M_Product_ID">the product id.</param>
    /// <returns>the new lot as a key/name pair, or <see langword="null"/> when the attribute set has no lot control.</returns>
    private KeyNamePair? createLot(int M_Product_ID)
    {
        KeyNamePair? retValue = null;
        var M_LotCtl_ID = m_masi.GetMAttributeSet()!.M_LotCtl_ID;
        if (M_LotCtl_ID != 0)
        {
            var ctl = new MLotCtl(Env.GetCtx(), M_LotCtl_ID, m_masi.Get_TrxName());
            var lot = ctl.CreateLot(M_Product_ID);
            m_masi.M_Lot_ID = lot.M_Lot_ID;
            m_masi.Lot = lot.Name;
            retValue = new KeyNamePair(lot.M_Lot_ID, lot.Name);
        }

        return retValue;
    }

    /// <summary>The local stand-in for the unported <c>MAttributeSet.isLot()</c> (<c>"Y".equals(IsLot)</c>).</summary>
    /// <param name="attributeSet">the attribute set.</param>
    /// <returns>whether the set tracks lots.</returns>
    private static bool isLot(MAttributeSet attributeSet) => attributeSet.IsLot == "Y";

    /// <summary>The local stand-in for the unported <c>MAttributeSet.isSerNo()</c>.</summary>
    /// <param name="attributeSet">the attribute set.</param>
    /// <returns>whether the set tracks serial numbers.</returns>
    private static bool isSerNo(MAttributeSet attributeSet) => attributeSet.IsSerNo == "Y";

    /// <summary>The local stand-in for the unported <c>MAttributeSet.isGuaranteeDate()</c>.</summary>
    /// <param name="attributeSet">the attribute set.</param>
    /// <returns>whether the set tracks guarantee dates.</returns>
    private static bool isGuaranteeDate(MAttributeSet attributeSet) => attributeSet.IsGuaranteeDate == "Y";

    /// <summary>The local stand-in for the unported <c>MAttributeSet.isLotMandatory()</c>.</summary>
    /// <param name="attributeSet">the attribute set.</param>
    /// <returns>whether a lot is required.</returns>
    private static bool isLotMandatory(MAttributeSet attributeSet) => attributeSet.IsLotMandatory == "Y";

    /// <summary>The local stand-in for the unported <c>MAttributeSet.isSerNoMandatory()</c>.</summary>
    /// <param name="attributeSet">the attribute set.</param>
    /// <returns>whether a serial number is required.</returns>
    private static bool isSerNoMandatory(MAttributeSet attributeSet) => attributeSet.IsSerNoMandatory == "Y";

    /// <summary>The local stand-in for the unported <c>MAttributeSet.isGuaranteeDateMandatory()</c>.</summary>
    /// <param name="attributeSet">the attribute set.</param>
    /// <returns>whether a guarantee date is required.</returns>
    private static bool isGuaranteeDateMandatory(MAttributeSet attributeSet)
        => attributeSet.IsGuaranteeDateMandatory == "Y";

    /// <summary>The local stand-in for the unported <c>MAttribute.isMandatory()</c> (<c>"Y".equals(IsMandatory)</c>).</summary>
    /// <param name="attribute">the attribute.</param>
    /// <returns>whether a value is required.</returns>
    private static bool isMandatory(MAttribute attribute) => attribute.IsMandatory == "Y";

    /// <summary>
    /// Whether the window is a sales transaction - the private copy of the unported
    /// <c>Env.isSOTrx(ctx, WindowNo)</c>: the window-scoped <c>IsSOTrx</c> is read (<c>onlyWindow</c>), default
    /// <see langword="true"/>.
    /// </summary>
    /// <param name="ctx">the context.</param>
    /// <param name="windowNo">the window number.</param>
    /// <returns>the flag.</returns>
    private static bool isSOTrx(IDictionary<string, object?> ctx, int windowNo)
        => !string.Equals(Env.GetContext(ctx, windowNo, "IsSOTrx", onlyWindow: true), "N", StringComparison.Ordinal);
}
