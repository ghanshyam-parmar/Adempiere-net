using System.Data.Common;
using System.Globalization;
using Compiere.MiniGrid;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Model.Lookup;
using Compiere.Model.Product;
using Compiere.Util;
using org.adempiere.webui.apps;
using org.adempiere.webui.@event;
using org.adempiere.webui.editor;
using Component = org.adempiere.webui.component;
using LogLevel = Compiere.Util.LogLevel;

namespace org.adempiere.webui.panel;

/// <summary>
/// Search Product and return selection. Port of <c>org.adempiere.webui.panel.InfoProductPanel</c> (2126 J): the product
/// info window with the Value/Name/UPC/SKU/PriceList/Category/AttributeSet/ASI/Warehouse/Vendor criteria, the product
/// grid (price-list, stock and unconfirmed quantities), the Warehouse/Description/ProductAttribute/Substitute/Related/
/// ATP/Vendor detail tabs and the matching queries.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item>ZK widgets are the port's component stand-ins (<see cref="Component.Window"/>,
/// <see cref="Component.Label"/>, <see cref="Component.Textbox"/>, <see cref="Component.Checkbox"/>,
/// <see cref="Component.Button"/>, <see cref="Component.ConfirmPanel"/>, <see cref="Component.Tabbox"/>/
/// <see cref="Component.Tabs"/>/<see cref="Component.Tab"/>/<see cref="Component.Tabpanels"/>/<see cref="Component.Tabpanel"/>,
/// <see cref="Component.Borderlayout"/>/<see cref="Component.North"/>/<see cref="Component.Center"/>,
/// <see cref="Component.Rows"/>/<see cref="Component.Row"/>, <see cref="Component.ListboxFactory"/>/
/// <see cref="Component.WListbox"/> and <see cref="Component.ListModelTable{T}"/>). ZK rendering and client-side tab
/// selection are not ported; the structure and selected index are kept as state.</item>
/// <item><c>Info_Column</c> â†’ the ported <see cref="ColumnInfo"/> (the same constructors are available).
/// <c>Vector&lt;Vector&lt;Object&gt;&gt;</c> â†’ <see cref="List{T}"/> of <see cref="List{T}"/> of <c>object?</c>;
/// Java's <c>new ListModelTable(data)</c> is rebuilt on the row-array based <see cref="Component.ListModelTable{T}"/>
/// (<c>setNoColumns</c>/<c>setNoRows</c>/<c>setDataAt</c>).</item>
/// <item><c>PreparedStatement</c>/<c>ResultSet</c> â†’ <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?, int)"/>
/// with the positional parameter list and a <see cref="DbDataReader"/> (JDBC's 1-based ordinals become 0-based), with
/// <c>using</c> scopes for <c>DB.close</c>; <c>SQLException</c> becomes <see cref="Exception"/>, logged through
/// <see cref="CLogger"/> exactly as in Java.</item>
/// <item><c>rs.getDouble</c> has no <see cref="JdbcRead"/> accessor, so the private <see cref="readDouble"/> helper
/// repeats JDBC's NULL-as-zero contract; <c>rs.getInt/getString/getTimestamp</c> go through <see cref="JdbcRead"/>.</item>
/// <item><c>Env.getContext(..., onlyTab)</c> â†’ <see cref="Env.GetContext(IDictionary{string,object?}?,int,int,string?,bool)"/>;
/// numeric context values are parsed with <see cref="int.TryParse(string?,out int)"/> instead of Java's
/// <c>Integer.valueOf</c> (an unparsable value counts as 0 instead of throwing).</item>
/// <item><c>BigDecimal</c> â†’ <see cref="decimal"/> and <c>Timestamp</c> â†’ <see cref="DateTime"/>; the <c>setColumnClass</c>
/// class literals become <see cref="Type"/> values; <c>System.getProperty("line.separator")</c> becomes
/// <see cref="Environment.NewLine"/>.</item>
/// <item>ZK event dispatch is explicit: <see cref="onEvent"/> accepts a <see cref="ZkEvent"/>, a <see cref="Component.Tab"/>
/// or the confirm-button component; the warehouse-table anonymous action listener is the private
/// <see cref="WarehouseSelectionListener"/> registered on the table (no ZK event bus), and the table-model listener of the
/// Substitute/Related tables is the private <see cref="TableModelAdapter"/> (the ported <see cref="InfoPanel"/> base
/// exposes <see cref="InfoPanel.tableChanged"/> but does not declare the listener interface).</item>
/// <item>Field initializers that Java runs after the super constructor (<c>fVendor_ID = WSearchEditor.createBPartner(0)</c>,
/// the <c>ListboxFactory.newDataTable()</c> tables) are assigned at the same place inside <see cref="initComponents"/>/
/// <see cref="initAtpTab"/> after the base constructor has run; the Java <c>mWindowNo</c> field is kept as an internal
/// member (never read in Java either).</item>
/// <item>The port keeps Java's two compatibility constructors used by <see cref="InfoPanel"/> and
/// <see cref="WSearchEditor"/>.</item>
/// </list>
/// <para><b>Preserved Java quirks (verbatim):</b></para>
/// <list type="bullet">
/// <item><c>refresh()</c> tests <c>p_table != null || p_table.getRowCount() &gt; 0</c> (always true when the table
/// exists) and the Product Attribute tab reads the product's <c>M_AttributeSetInstance_ID</c> into a local named
/// <c>M_AttributeSet_ID</c>, using it as the attribute-set-instance parameter of all three queries.</item>
/// <item><c>recordSelected</c> opens the south region from <c>p_table.getSelectedCount() &gt; 0</c> while
/// <c>noRecordSelected</c> closes it through <c>p_centerLayout.getSouth()</c>.</item>
/// <item><c>showHistory</c> clamps the ASI only when it is below -1; <c>saveSelectionDetail</c> tests for exactly -1.</item>
/// </list>
/// </remarks>
public class InfoProductPanel : InfoPanel, ValueChangeListener
{
    /// <summary>Java <c>fieldID</c>.</summary>
    private int fieldID;

    /// <summary>Java <c>lblBlank</c>.</summary>
    private Component.Label lblBlank = new();

    /// <summary>Java <c>lblValue</c>.</summary>
    private Component.Label lblValue = new();

    /// <summary>Java <c>fieldValue</c>.</summary>
    private Component.Textbox fieldValue = new();

    /// <summary>Java <c>lblName</c>.</summary>
    private Component.Label lblName = new();

    /// <summary>Java <c>fieldName</c>.</summary>
    private Component.Textbox fieldName = new();

    /// <summary>Java <c>lblUPC</c>.</summary>
    private Component.Label lblUPC = new();

    /// <summary>Java <c>fieldUPC</c>.</summary>
    private Component.Textbox fieldUPC = new();

    /// <summary>Java <c>lblSKU</c>.</summary>
    private Component.Label lblSKU = new();

    /// <summary>Java <c>fieldSKU</c>.</summary>
    private Component.Textbox fieldSKU = new();

    /// <summary>Java <c>lblPriceList</c>.</summary>
    private Component.Label lblPriceList = new();

    /// <summary>Java <c>fPriceList_ID</c>.</summary>
    private WTableDirEditor? fPriceList_ID;

    /// <summary>Java <c>lblWarehouse</c>.</summary>
    private Component.Label lblWarehouse = new();

    /// <summary>Java <c>fWarehouse_ID</c>.</summary>
    private WTableDirEditor? fWarehouse_ID;

    /// <summary>Java <c>lblVendor</c>.</summary>
    private Component.Label lblVendor = new();

    /// <summary>Java <c>fVendor_ID</c>.</summary>
    private WSearchEditor? fVendor_ID;

    /// <summary>Java <c>lblProductCategory</c>.</summary>
    private Component.Label lblProductCategory = new();

    /// <summary>Java <c>fProductCategory_ID</c>.</summary>
    private WTableDirEditor? fProductCategory_ID;

    /// <summary>Java <c>lblAS</c>.</summary>
    private Component.Label lblAS = new();

    /// <summary>Java <c>lblASI</c>.</summary>
    private Component.Label lblASI = new();

    /// <summary>Java <c>fAS_ID</c>.</summary>
    private WTableDirEditor? fAS_ID;

    /// <summary>Java <c>fASI_ID</c>.</summary>
    private WPAttributeEditor? fASI_ID;

    /// <summary>Java <c>checkAND</c>.</summary>
    private Component.Checkbox checkAND = new();

    /// <summary>Java <c>checkOnlyStock</c>.</summary>
    private Component.Checkbox checkOnlyStock = new();

    /// <summary>Java <c>checkShowDetail</c>.</summary>
    private Component.Checkbox checkShowDetail = new();

    /// <summary>Java <c>fieldDescription</c>.</summary>
    private Component.Textbox fieldDescription = new();

    /// <summary>Java <c>fieldPAttributes</c>.</summary>
    private Component.Textbox fieldPAttributes = new();

    /// <summary>Java <c>detailTabBox</c>.</summary>
    private readonly Component.Tabbox detailTabBox = new();

    /// <summary>Java <c>warehouseTbl</c>.</summary>
    private Component.WListbox warehouseTbl = new();

    /// <summary>Java <c>m_sqlWarehouse</c>.</summary>
    private string? m_sqlWarehouse;

    /// <summary>Java <c>substituteTbl</c>.</summary>
    private Component.WListbox substituteTbl = new();

    /// <summary>Java <c>m_sqlSubstitute</c>.</summary>
    private string? m_sqlSubstitute;

    /// <summary>Java <c>relatedTbl</c>.</summary>
    private Component.WListbox relatedTbl = new();

    /// <summary>Java <c>m_sqlRelated</c>.</summary>
    private string? m_sqlRelated;

    /// <summary>Java <c>vendorTbl</c>.</summary>
    private Component.WListbox vendorTbl = new();

    /// <summary>Java <c>m_sqlVendor</c>.</summary>
    private string? m_sqlVendor;

    /// <summary>Java <c>m_layoutATP</c>.</summary>
    private ColumnInfo[]? m_layoutATP;

    /// <summary>Java <c>m_tableAtp</c>.</summary>
    private Component.WListbox? m_tableAtp;

    /// <summary>Java <c>m_modelAtp</c>.</summary>
    private Component.ListModelTable<object?>? m_modelAtp;

    /// <summary>Java <c>m_M_Product_ID</c>.</summary>
    private int m_M_Product_ID;

    /// <summary>Java <c>m_M_Warehouse_ID</c>.</summary>
    private int m_M_Warehouse_ID;

    /// <summary>Java <c>m_M_PriceList_ID</c>.</summary>
    private int m_M_PriceList_ID;

    /// <summary>Java <c>mWindowNo</c> (package-private in Java; never read).</summary>
    internal int mWindowNo;

    /// <summary>Java <c>m_InfoPAttributeButton</c>.</summary>
    private readonly Component.Button m_InfoPAttributeButton = new();

    /// <summary>Java <c>m_PAttributeButton</c>.</summary>
    private Component.Button? m_PAttributeButton;

    /// <summary>Java <c>s_Layout</c>.</summary>
    private static ColumnInfo[]? s_Layout;

    /// <summary>Java <c>INDEX_PATTRIBUTE</c>.</summary>
    private static int INDEX_PATTRIBUTE;

    /// <summary>Java <c>m_M_AttributeSetInstance_ID</c> (default -1).</summary>
    private int m_M_AttributeSetInstance_ID = -1;

    /// <summary>Java <c>m_M_Locator_ID</c>.</summary>
    private int m_M_Locator_ID;

    /// <summary>Java <c>m_ATP_M_Warehouse_ID</c>.</summary>
    protected int m_ATP_M_Warehouse_ID;

    /// <summary>Port compatibility alias for Java <c>getM_Product_Category_ID()</c>.</summary>
    public int M_Product_Category_ID => getM_Product_Category_ID();

    /// <summary>Port compatibility alias for Java <c>getM_AttributeSet_ID()</c>.</summary>
    public int M_AttributeSet_ID => getM_AttributeSet_ID();

    /// <summary>Port compatibility constructor (previous stub signature; <paramref name="recordId"/> is the record to
    /// find and <paramref name="value"/> the query value). Java's <c>InfoPanel.showProduct</c> constructs the panel with
    /// a window number only; this overload keeps that call shape.</summary>
    public InfoProductPanel(int windowNo, int recordId = 0, string? value = null)
        : this(windowNo, true, 0, 0, recordId, value, false, true, null)
    {
    }

    /// <summary>Java <c>InfoProductPanel(int windowNo, int M_Warehouse_ID, int M_PriceList_ID, int record_id,
    /// String value, boolean multipleSelection, String whereClause)</c>.</summary>
    public InfoProductPanel(int windowNo, int M_Warehouse_ID, int M_PriceList_ID, int record_id, string? value,
        bool multipleSelection, string? whereClause)
        : this(windowNo, true, M_Warehouse_ID, M_PriceList_ID, record_id, value, multipleSelection, true, whereClause)
    {
    }

    /// <summary>Java <c>InfoProductPanel(int windowNo, boolean modal, int M_Warehouse_ID, int M_PriceList_ID,
    /// int record_id, String value, boolean multipleSelection, boolean saveResults, String whereClause)</c>.</summary>
    public InfoProductPanel(int windowNo, bool modal, int M_Warehouse_ID, int M_PriceList_ID, int record_id,
        string? value, bool multipleSelection, bool saveResults, string? whereClause)
        : base(windowNo, modal, "p", "M_Product_ID", multipleSelection, saveResults, whereClause)
    {
        log.Info(value + ", Wh=" + M_Warehouse_ID + ", PL=" + M_PriceList_ID + ", WHERE=" + whereClause);
        setTitle(Util.CleanAmp(Msg.GetMsg(Env.GetCtx(), "InfoProduct")));
        mWindowNo = windowNo;
        m_M_Warehouse_ID = M_Warehouse_ID;
        m_M_PriceList_ID = M_PriceList_ID;
        //
        //	Modify where clause to fit with column info definitions
        var where = new System.Text.StringBuilder();
        where.Append("p.IsActive='Y'");
        //  Modify Where Clause
        if (!string.IsNullOrEmpty(whereClause))
        {
            where.Append(" AND ")   //  replace fully qualified name with alias
                .Append(Util.Replace(whereClause, "M_Product.", "p."));
        }

        setWhereClause(where.ToString());
        //
        statInit();
        initInfo(record_id, value, M_Warehouse_ID, M_PriceList_ID, false);

        if (autoQuery() || record_id != 0 || (!string.IsNullOrEmpty(value) && value != "%"))
        {
            prepareAndExecuteQuery();
        }

        p_loadedOK = true;
    }   //	InfoProductPanel

    /// <summary>Java <c>initComponents()</c>: the criteria labels/textboxes, checkboxes, the table-direct/search/
    /// attribute editors, the Product Attribute button and the ATP table.</summary>
    private void initComponents()
    {
        lblBlank.setValue(" ");
        lblValue = new Component.Label();
        lblValue.setValue(Util.CleanAmp(Msg.Translate(Env.GetCtx(), "Value")) ?? string.Empty);
        lblName = new Component.Label();
        lblName.setValue(Util.CleanAmp(Msg.Translate(Env.GetCtx(), "Name")) ?? string.Empty);
        lblUPC = new Component.Label();
        lblUPC.setValue(Msg.Translate(Env.GetCtx(), "UPC"));
        lblSKU = new Component.Label();
        lblSKU.setValue(Msg.Translate(Env.GetCtx(), "SKU"));
        lblPriceList = new Component.Label();
        lblPriceList.setValue(Msg.GetMsg(Env.GetCtx(), "PriceListVersion"));
        //  Elaine 2008/11/21
        lblProductCategory = new Component.Label();
        lblProductCategory.setValue(Msg.Translate(Env.GetCtx(), "M_Product_Category_ID"));
        //
        lblAS = new Component.Label();
        lblAS.setValue(Msg.Translate(Env.GetCtx(), "M_AttributeSet_ID"));
        lblASI = new Component.Label();
        lblASI.setValue(Msg.Translate(Env.GetCtx(), "M_AttributeSetInstance_ID"));
        lblWarehouse = new Component.Label();
        lblWarehouse.setValue(Util.CleanAmp(Msg.GetMsg(Env.GetCtx(), "Warehouse")) ?? string.Empty);
        lblVendor = new Component.Label();
        lblVendor.setValue(Msg.Translate(Env.GetCtx(), "Vendor"));

        checkOnlyStock = new Component.Checkbox();
        checkOnlyStock.setAttribute("zk_component_ID", "Lookup_Criteria_checkOnlyStock");
        checkOnlyStock.setText(Msg.GetMsg(Env.GetCtx(), "OnlyStock"));
        checkOnlyStock.setName("OnlyStock");
        checkOnlyStock.setTooltiptext(Msg.GetMsg(Env.GetCtx(), "OnlyStockTip"));
        checkOnlyStock.setSelected(false); // Info may open when searching for non-stock as well.
        checkOnlyStock.addActionListener(this);

        checkShowDetail = new Component.Checkbox();
        checkShowDetail.setAttribute("zk_component_ID", "Lookup_Criteria_checkShowDetail");
        checkShowDetail.setText(Msg.GetMsg(Env.GetCtx(), "ShowDetail"));
        checkShowDetail.setName("ShowDetail");
        checkShowDetail.setTooltiptext(Msg.GetMsg(Env.GetCtx(), "ShowAttributeDetails"));
        checkShowDetail.setSelected(false);
        checkShowDetail.setEnabled(false);
        checkShowDetail.addActionListener(this);

        checkAND = new Component.Checkbox();
        checkAND.setAttribute("zk_component_ID", "Lookup_Criteria_checkAND");
        checkAND.setText(Msg.GetMsg(Env.GetCtx(), "SearchAND"));
        checkAND.setName("SearchAND");
        checkAND.setTooltiptext(Msg.GetMsg(Env.GetCtx(), "SearchANDInfo"));
        checkAND.setSelected(true);
        checkAND.addActionListener(this);

        m_InfoPAttributeButton.setImage("/images/PAttribute16.png");
        m_InfoPAttributeButton.setTooltiptext(Msg.GetMsg(Env.GetCtx(), "PAttribute"));
        m_InfoPAttributeButton.addEventListener("onClick", this);

        fieldValue = new Component.Textbox();
        fieldValue.setAttribute("zk_component_ID", "Lookup_Criteria_fieldValue");
        fieldValue.addEventListener("onChange", this);
        //
        fieldName = new Component.Textbox();
        fieldName.setAttribute("zk_component_ID", "Lookup_Criteria_fieldName");
        fieldName.addEventListener("onChange", this);
        //
        fieldUPC = new Component.Textbox();
        fieldUPC.setAttribute("zk_component_ID", "Lookup_Criteria_fieldUPC");
        fieldUPC.addEventListener("onChange", this);
        //
        fieldSKU = new Component.Textbox();
        fieldSKU.setAttribute("zk_component_ID", "Lookup_Criteria_fieldSKU");
        fieldSKU.addEventListener("onChange", this);
        //
        //  Elaine 2008/11/25
        fieldDescription.setMultiline(true);
        fieldDescription.setReadonly(true);
        fieldDescription.setAttribute("zk_component_ID", "Lookup_Field_Description");
        //
        fPriceList_ID = new WTableDirEditor("M_PriceList_Version_ID", false, false, true,
            MLookupFactory.Get(Env.GetCtx(), p_WindowNo, 0,
                MColumn.GetColumn_ID(MPriceListVersion.Table_Name, MPriceListVersion.COLUMNNAME_M_PriceList_Version_ID),
                DisplayType.TableDir));
        fPriceList_ID.getComponent().addEventListener("onChange", this);
        fPriceList_ID.getComponent().setAttribute("zk_component_ID", "Lookup_Criteria_M_PriceList_Version_ID");
        fPriceList_ID.getComponent().setAttribute("zk_component_prefix", "Lookup_");
        fPriceList_ID.getComponent().setAttribute("IsDynamic", "True");
        fPriceList_ID.getComponent().setAttribute("fieldName", "fPriceList_ID");

        // Elaine 2008/11/21
        fProductCategory_ID = new WTableDirEditor("M_Product_Category_ID", false, false, true,
            MLookupFactory.Get(Env.GetCtx(), p_WindowNo, 0,
                MColumn.GetColumn_ID(MProductCategory.Table_Name, "M_Product_Category_ID"),
                DisplayType.TableDir));
        fProductCategory_ID.getComponent().addEventListener("onChange", this);
        fProductCategory_ID.getComponent().setAttribute("zk_component_ID", "Lookup_Criteria_M_ProductCategory_ID");
        fProductCategory_ID.getComponent().setAttribute("zk_component_prefix", "Lookup_");
        fProductCategory_ID.getComponent().setAttribute("IsDynamic", "True");
        fProductCategory_ID.getComponent().setAttribute("fieldName", "fProductCategory_ID");

        //
        fAS_ID = new WTableDirEditor("M_AttributeSet_ID", false, false, true,
            MLookupFactory.Get(Env.GetCtx(), p_WindowNo, 0,
                MColumn.GetColumn_ID(MAttributeSet.Table_Name, MAttributeSet.COLUMNNAME_M_AttributeSet_ID),
                DisplayType.TableDir));
        fAS_ID.getComponent().addEventListener("onChange", this);
        fAS_ID.getComponent().setAttribute("zk_component_ID", "Lookup_Criteria_M_PAttributeSet_ID");
        fAS_ID.getComponent().setAttribute("zk_component_prefix", "Lookup_");
        fAS_ID.getComponent().setAttribute("IsDynamic", "False");
        fAS_ID.getComponent().setAttribute("fieldName", "fAS_ID");
        fAS_ID.getComponent().setWidth("200px");

        var mpaLookup = new MPAttributeLookup(Env.GetCtx(), p_WindowNo);
        fASI_ID = new WPAttributeEditor(null, false, false, true, p_WindowNo, mpaLookup, true);
        fASI_ID.addValueChangeListener(this);
        fASI_ID.getComponent().setAttribute("zk_component_ID", "Lookup_Criteria_M_PAttributeSetInstance_ID");
        fASI_ID.getComponent().setAttribute("zk_component_prefix", "Lookup_");
        fASI_ID.getComponent().setAttribute("IsDynamic", "False");
        fASI_ID.getComponent().setAttribute("fieldName", "fASI_ID");
        fASI_ID.getComponent().setWidth("200px");

        fWarehouse_ID = new WTableDirEditor("M_Warehouse_ID", false, false, true,
            MLookupFactory.Get(Env.GetCtx(), p_WindowNo, 0,
                MColumn.GetColumn_ID(MWarehouse.Table_Name, MWarehouse.COLUMNNAME_M_Warehouse_ID),
                DisplayType.TableDir));
        fWarehouse_ID.getComponent().addEventListener("onChange", this);
        fWarehouse_ID.getComponent().setAttribute("zk_component_ID", "Lookup_Criteria_M_Warehouse_ID");
        fWarehouse_ID.getComponent().setAttribute("zk_component_prefix", "Lookup_");
        fWarehouse_ID.getComponent().setAttribute("IsDynamic", "True");
        fWarehouse_ID.getComponent().setAttribute("fieldName", "fWarehouse_ID");

        fVendor_ID = WSearchEditor.createBPartner(0);
        fVendor_ID?.setIsSOTrx(true, false); // Override the isSOTrx context, Vendors only
        fVendor_ID?.addValueChangeListener(this);
        fVendor_ID?.getComponent().setAttribute("zk_component_ID", "Lookup_Criteria_C_BPartner_ID");
        fVendor_ID?.getComponent().setAttribute("zk_component_prefix", "Lookup_");
        fVendor_ID?.getComponent().setAttribute("IsDynamic", "False");
        fVendor_ID?.getComponent().setAttribute("fieldName", "fVendor_ID");
        fVendor_ID?.getComponent().setWidth("200px");

        // Product Attribute Instance
        m_PAttributeButton = confirmPanel.createButton(Component.ConfirmPanel.A_PATTRIBUTE);
        confirmPanel.addComponentsLeft(m_PAttributeButton);
        m_PAttributeButton.addActionListener(this);
        m_PAttributeButton.setEnabled(false);

        //
        fieldPAttributes.setMultiline(true);
        fieldPAttributes.setReadonly(true);
        fieldPAttributes.setAttribute("zk_component_ID", "Lookup_Field_PAAttributes");

        initAtpTab();
    }   //	initComponents

    /// <summary>Java <c>statInit()</c>: the criteria rows, the detail tab tables (Warehouse/Description/ProductAttribute/
    /// Substitute/Related/ATP/Vendor), the show-detail north and the detail tab box in the center south region.</summary>
    private void statInit()
    {
        //  Fill the grid, setup the center data table & add the tabs
        initComponents();

        var rows = new Component.Rows();

        var row = new Component.Row();
        rows.appendChild(row);
        row.setSpans("1, 1, 1, 1, 1, 1");
        row.appendChild(lblValue.rightAlign());
        row.appendChild(fieldValue);
        row.appendChild(lblWarehouse.rightAlign());
        row.appendChild(fWarehouse_ID!.getComponent());
        row.appendChild(lblBlank.rightAlign());
        row.appendChild(checkOnlyStock);

        row = new Component.Row();
        rows.appendChild(row);
        row.setSpans("1, 1, 1, 1, 1, 1");
        row.appendChild(lblName.rightAlign());
        row.appendChild(fieldName);
        row.appendChild(lblPriceList.rightAlign());
        row.appendChild(fPriceList_ID!.getComponent());
        row.appendChild(lblAS.rightAlign());
        row.appendChild(fAS_ID!.getComponent());
        //

        row = new Component.Row();
        rows.appendChild(row);
        row.setSpans("1, 1, 1, 1, 1, 1");
        row.appendChild(lblUPC.rightAlign());
        row.appendChild(fieldUPC);
        row.appendChild(lblProductCategory.rightAlign());
        row.appendChild(fProductCategory_ID!.getComponent());
        row.appendChild(lblASI.rightAlign());
        row.appendChild(fASI_ID!.getComponent());

        row = new Component.Row();
        rows.appendChild(row);
        row.setSpans("1, 1, 1, 1, 1, 1");
        row.appendChild(lblSKU.rightAlign());
        row.appendChild(fieldSKU);
        row.appendChild(lblVendor.rightAlign());
        row.appendChild(fVendor_ID!.getComponent());
        row.appendChild(lblBlank.rightAlign());
        row.appendChild(checkAND);

        //
        ColumnInfo[] s_layoutWarehouse =
        [
            new(" ", "M_Warehouse_ID", typeof(IDColumn)),
            new(Msg.Translate(Env.GetCtx(), "WarehouseName"), "WarehouseName", typeof(string)),
            new(Msg.Translate(Env.GetCtx(), "QtyAvailable"), "sum(QtyAvailable)", typeof(double), true, true, null),
            new(Msg.Translate(Env.GetCtx(), "QtyOnHand"), "sum(QtyOnHand)", typeof(double)),
            new(Msg.Translate(Env.GetCtx(), "QtyReserved"), "sum(QtyReserved)", typeof(double)),
            new(Msg.Translate(Env.GetCtx(), "QtyOrdered"), "sum(QtyOrdered)", typeof(double)),
        ];
        //	From Clause
        var s_sqlFrom = " M_PRODUCT_STOCK_V ";
        // Where Clause
        var s_sqlWhere = "(QtyOnHand <> 0 OR QtyAvailable <> 0 OR QtyReserved <> 0 OR QtyOrdered <> 0) AND M_Product_ID = ?";
        warehouseTbl = Component.ListboxFactory.newDataTable();
        m_sqlWarehouse = warehouseTbl.prepareTable(s_layoutWarehouse, s_sqlFrom, s_sqlWhere, false, "M_PRODUCT_STOCK_V");
        m_sqlWarehouse += " Group By M_Warehouse_ID, WarehouseName ";
        m_sqlWarehouse += " Order By sum(QtyOnHand) DESC, WarehouseName ";
        warehouseTbl.setMultiSelection(false);
        warehouseTbl.autoSize();
        warehouseTbl.setShowTotals(true);
        warehouseTbl.setAttribute("zk_component_ID", "Lookup_Data_Warehouse");

        ColumnInfo[] s_layoutSubstitute =
        [
            new(Msg.Translate(Env.GetCtx(), "Warehouse"), "orgname", typeof(string)),
            new(Msg.Translate(Env.GetCtx(), "Description"), "description", typeof(string)),
            new(Msg.Translate(Env.GetCtx(), "Value"), "value", typeof(string)),
            new(Msg.Translate(Env.GetCtx(), "Name"), "Name", typeof(string)),
            new(Msg.Translate(Env.GetCtx(), "QtyAvailable"), "QtyAvailable", typeof(double), true, true, null),
            new(Msg.Translate(Env.GetCtx(), "QtyOnHand"), "QtyOnHand", typeof(double)),
            new(Msg.Translate(Env.GetCtx(), "QtyReserved"), "QtyReserved", typeof(double)),
            new(Msg.Translate(Env.GetCtx(), "PriceStd"), "PriceStd", typeof(double)),
        ];
        s_sqlFrom = "M_PRODUCT_SUBSTITUTERELATED_V";
        s_sqlWhere = "M_Product_ID = ? AND M_PriceList_Version_ID = ? and RowType = 'S'";
        substituteTbl = Component.ListboxFactory.newDataTable();
        m_sqlSubstitute = substituteTbl.prepareTable(s_layoutSubstitute, s_sqlFrom, s_sqlWhere, false, "M_PRODUCT_SUBSTITUTERELATED_V");
        substituteTbl.setMultiSelection(false);
        substituteTbl.autoSize();
        if (substituteTbl.getModel() is Component.ListModelTable<object?> substituteModel)
        {
            substituteModel.addTableModelListener(new TableModelAdapter(this));
        }

        substituteTbl.setAttribute("zk_component_ID", "Lookup_Data_Substitute");

        ColumnInfo[] s_layoutRelated =
        [
            new(Msg.Translate(Env.GetCtx(), "Warehouse"), "orgname", typeof(string)),
            new(Msg.Translate(Env.GetCtx(), "Description"), "description", typeof(string)),
            new(Msg.Translate(Env.GetCtx(), "Value"), "value", typeof(string)),
            new(Msg.Translate(Env.GetCtx(), "Name"), "Name", typeof(string)),
            new(Msg.Translate(Env.GetCtx(), "QtyAvailable"), "QtyAvailable", typeof(double), true, true, null),
            new(Msg.Translate(Env.GetCtx(), "QtyOnHand"), "QtyOnHand", typeof(double)),
            new(Msg.Translate(Env.GetCtx(), "QtyReserved"), "QtyReserved", typeof(double)),
            new(Msg.Translate(Env.GetCtx(), "PriceStd"), "PriceStd", typeof(double)),
        ];
        s_sqlFrom = "M_PRODUCT_SUBSTITUTERELATED_V";
        s_sqlWhere = "M_Product_ID = ? AND M_PriceList_Version_ID = ? and RowType = 'R'";
        relatedTbl = Component.ListboxFactory.newDataTable();
        m_sqlRelated = relatedTbl.prepareTable(s_layoutRelated, s_sqlFrom, s_sqlWhere, false, "M_PRODUCT_SUBSTITUTERELATED_V");
        relatedTbl.setMultiSelection(false);
        relatedTbl.autoSize();
        if (relatedTbl.getModel() is Component.ListModelTable<object?> relatedModel)
        {
            relatedModel.addTableModelListener(new TableModelAdapter(this));
        }

        relatedTbl.setAttribute("zk_component_ID", "Lookup_Data_Related");

        //Available to Promise Tab
        m_tableAtp!.setMultiSelection(false);
        m_tableAtp.autoSize();
        m_tableAtp.setShowTotals(true);
        m_tableAtp.setAttribute("zk_component_ID", "Lookup_Data_ATP");

        //Vendor tab
        ColumnInfo[] s_layoutVendor =
        [
            new(Msg.Translate(Env.GetCtx(), "Vendor"), "(SELECT bp.Name FROM C_BPartner bp WHERE bp.C_BPartner_ID = M_PRODUCT_PO.C_BPartner_ID)", typeof(string)),
            new(Msg.Translate(Env.GetCtx(), "IsCurrentVendor"), "IsCurrentVendor", typeof(bool)),
            new(Msg.Translate(Env.GetCtx(), "C_UOM_ID"), "(SELECT Name FROM C_UOM WHERE C_UOM_ID = M_PRODUCT_PO.C_UOM_ID)", typeof(string)),
            new(Msg.Translate(Env.GetCtx(), "C_Currency_ID"), "(SELECT iso_code FROM C_Currency WHERE C_Currency_ID = M_PRODUCT_PO.C_Currency_ID)", typeof(string)),
            new(Msg.Translate(Env.GetCtx(), "PriceList"), "PriceList", typeof(decimal)),
            new(Msg.Translate(Env.GetCtx(), "PricePO"), "PricePO", typeof(decimal)),
            new(Msg.Translate(Env.GetCtx(), "VendorProductNo"), "VendorProductNo", typeof(string)),
            new(Msg.Translate(Env.GetCtx(), "Order_Min"), "Order_Min", typeof(double)),
            new(Msg.Translate(Env.GetCtx(), "DeliveryTime_Promised"), "DeliveryTime_Promised", typeof(double)),
            new(Msg.Translate(Env.GetCtx(), "DeliveryTime_Actual"), "DeliveryTime_Actual", typeof(double)),
        ];
        s_sqlFrom = "M_PRODUCT_PO";
        s_sqlWhere = "M_Product_ID = ?";
        vendorTbl = Component.ListboxFactory.newDataTable();
        m_sqlVendor = vendorTbl.prepareTable(s_layoutVendor, s_sqlFrom, s_sqlWhere, false, "M_PRODUCT_PO");
        vendorTbl.setMultiSelection(false);
        vendorTbl.autoSize();
        vendorTbl.setAttribute("zk_component_ID", "Lookup_Data_Vendor");

        detailTabBox.setHeight("100%");
        var tabPanels = new Component.Tabpanels();
        detailTabBox.appendChild(tabPanels);
        var tabs = new Component.Tabs();
        detailTabBox.appendChild(tabs);

        var tab = new Component.Tab(Util.CleanAmp(Msg.Translate(Env.GetCtx(), "Warehouse")) ?? string.Empty);
        tab.addEventListener("onSelect", this);
        tabs.appendChild(tab);
        var desktopTabPanel = new Component.Tabpanel();
        desktopTabPanel.setHeight("100%");
        desktopTabPanel.appendChild(warehouseTbl);
        tabPanels.appendChild(desktopTabPanel);

        tab = new Component.Tab(Msg.Translate(Env.GetCtx(), "Description"));
        tab.addEventListener("onSelect", this);
        tabs.appendChild(tab);
        desktopTabPanel = new Component.Tabpanel();
        desktopTabPanel.setHeight("100%");
        fieldDescription.setWidth("99%");
        fieldDescription.setHeight("99%");
        desktopTabPanel.appendChild(fieldDescription);
        tabPanels.appendChild(desktopTabPanel);

        tab = new Component.Tab(Msg.Translate(Env.GetCtx(), "ProductAttribute"));
        tab.addEventListener("onSelect", this);
        tabs.appendChild(tab);
        desktopTabPanel = new Component.Tabpanel();
        desktopTabPanel.setHeight("100%");
        fieldPAttributes.setWidth("99%");
        fieldPAttributes.setHeight("99%");
        desktopTabPanel.appendChild(fieldPAttributes);
        tabPanels.appendChild(desktopTabPanel);

        tab = new Component.Tab(Msg.Translate(Env.GetCtx(), "Substitute_ID"));
        tab.addEventListener("onSelect", this);
        tabs.appendChild(tab);
        desktopTabPanel = new Component.Tabpanel();
        desktopTabPanel.setHeight("100%");
        desktopTabPanel.appendChild(substituteTbl);
        tabPanels.appendChild(desktopTabPanel);

        tab = new Component.Tab(Msg.Translate(Env.GetCtx(), "RelatedProduct_ID"));
        tab.addEventListener("onSelect", this);
        tabs.appendChild(tab);
        desktopTabPanel = new Component.Tabpanel();
        desktopTabPanel.setHeight("100%");
        desktopTabPanel.appendChild(relatedTbl);
        tabPanels.appendChild(desktopTabPanel);

        tab = new Component.Tab(Msg.GetMsg(Env.GetCtx(), "ATP"));
        tab.addEventListener("onSelect", this);
        tabs.appendChild(tab);
        desktopTabPanel = new Component.Tabpanel();
        desktopTabPanel.setHeight("100%");
        desktopTabPanel.appendChild(m_tableAtp);
        tabPanels.appendChild(desktopTabPanel);

        tab = new Component.Tab(Util.CleanAmp(Msg.Translate(Env.GetCtx(), "Vendor")) ?? string.Empty);
        tab.addEventListener("onSelect", this);
        tabs.appendChild(tab);
        desktopTabPanel = new Component.Tabpanel();
        desktopTabPanel.setHeight("100%");
        desktopTabPanel.appendChild(vendorTbl);
        tabPanels.appendChild(desktopTabPanel);

        tabs.setAttribute("zk_component_ID", "Subordinate_Tabs");

        //  Add the tabs to the center south layout
        var tabLayout = new Component.Borderlayout();
        //
        var north = new Component.North();
        tabLayout.appendChild(north);
        north.appendChild(checkShowDetail);
        //
        var center = new Component.Center();
        tabLayout.appendChild(center);
        center.appendChild(detailTabBox);

        //  Set main panel elements.  The other elements are handled by the info.java class
        p_criteriaGrid.appendChild(rows);
        p_centerSouth.appendChild(tabLayout);
        p_centerSouth.setTitle(Msg.Translate(Env.GetCtx(), "WarehouseStock"));
        p_centerSouth.setTooltiptext(Msg.Translate(Env.GetCtx(), "WarehouseStock"));
        setSizes();

        warehouseTbl.addActionListener(new WarehouseSelectionListener(this));
    }

    /// <summary>Java <c>refresh()</c>: reloads the detail table of the selected tab for the lead product (Warehouse,
    /// Description, ProductAttribute, Substitute, Related, ATP or Vendor) and maintains the ATP warehouse.</summary>
    protected override void refresh()
    {
        //  Invoke later to not delay events. (Java comments the invokeLater wrapper out.)
        var M_PriceList_Version_ID = 0;

        if (fPriceList_ID?.getValue() is int priceListVersion)
        {
            M_PriceList_Version_ID = priceListVersion;
        }

        var eol = Environment.NewLine;

        var queryWarehouse = false;
        var leadRowKey = 0;

        if (p_table != null || p_table!.getRowCount() > 0)
        {
            leadRowKey = p_table.getLeadRowKey();
        }

        if (m_M_Product_ID != leadRowKey)
        {
            m_M_Product_ID = leadRowKey;  //  From the main table
            queryWarehouse = true;  //  The product has changed, change the warehouse table
        }

        if (m_M_Product_ID <= 0)
        {
            (p_centerLayout.getSouth() as Component.South)?.setOpen(false);
            return;
        }
        else
        {
            (p_centerLayout.getSouth() as Component.South)?.setOpen(true);
            if (queryWarehouse) // Product has changed and is valid
            {
                //  Find the ASI used by the product on the lead row
                var mp = MProduct.Get(Env.GetCtx(), m_M_Product_ID);
                m_M_AttributeSetInstance_ID = mp?.M_AttributeSetInstance_ID ?? 0;
            }
        }

        var selectedIndex = detailTabBox.getSelectedIndex();
        if (selectedIndex == 0 || selectedIndex == 5)
        {
            if (queryWarehouse)
            {
                //  Warehouse tab
                var sql = m_sqlWarehouse;
                log.Finest(sql ?? string.Empty);
                try
                {
                    using var pstmt = DB.PrepareStatement(sql ?? string.Empty, [m_M_Product_ID], null);
                    using var rs = pstmt.ExecuteReader();
                    warehouseTbl.loadTable(rs);
                }
                catch (Exception e)
                {
                    log.Log(LogLevel.Warning, sql ?? string.Empty, e);
                }
            }

            if (warehouseTbl.getRowCount() > 0)
            {
                var selectedRow = warehouseTbl.getSelectedRow();
                if (selectedRow < 0)
                {
                    warehouseTbl.setSelectedIndex(0);
                    selectedRow = 0;
                }

                var wh_data = warehouseTbl.getValueAt(selectedRow, warehouseTbl.getKeyColumnIndex());
                if (wh_data is IDColumn dataColumn)
                {
                    m_ATP_M_Warehouse_ID = dataColumn.GetRecord_ID() ?? 0;
                }
                else
                {
                    m_ATP_M_Warehouse_ID = m_M_Warehouse_ID;
                }
            }
            else
            {
                m_ATP_M_Warehouse_ID = m_M_Warehouse_ID;
            }
        }

        if (selectedIndex == 1)
        {
            fieldDescription.setText("");
            //  Description tab
            if (m_M_Product_ID != 0)
            {
                var p = MProduct.Get(Env.GetCtx(), m_M_Product_ID);
                if (p is not null)
                {
                    if (!string.IsNullOrEmpty(p.Description))
                    {
                        fieldDescription.setText(p.Description);
                    }

                    if (!string.IsNullOrEmpty(p.DocumentNote))
                    {
                        if ((fieldDescription.getText()?.Length ?? 0) > 0)
                        {
                            fieldDescription.setText(fieldDescription.getText() + eol + eol + p.DocumentNote);
                        }
                        else
                        {
                            fieldDescription.setText(fieldDescription.getText() + p.DocumentNote);
                        }
                    }
                }
            }
            else
            {
                fieldDescription.setText("");
            }
        }

        if (selectedIndex == 2)
        {
            fieldPAttributes.setText("");
            var paText = new System.Text.StringBuilder();

            //  Product Attributes tab
            if (m_M_Product_ID != 0)
            {
                var p = MProduct.Get(Env.GetCtx(), m_M_Product_ID);

                if (p is null || p.M_AttributeSet_ID == 0 || p.M_AttributeSetInstance_ID == 0)
                {
                    // There is no attribute set or attribute set instance associated with the product
                    return;
                }

                var M_AttributeSet_ID = p.M_AttributeSetInstance_ID;

                var sql = "SELECT asi.Lot, asi.SerNo, asi.GuaranteeDate,"
                          + " COALESCE(a.SerNoCharSOverwrite, '#'::CHAR(1)),"
                          + " COALESCE(a.SerNoCharEOverwrite, ''::CHAR(1)),"
                          + " COALESCE(a.LotCharSOverwrite, 'Â«'::CHAR(1)),"
                          + " COALESCE(a.LotCharEOverwrite, 'Â»'::CHAR(1))"
                          + " FROM M_AttributeSetInstance asi"
                          + " INNER JOIN M_AttributeSet a ON (asi.M_AttributeSet_ID=a.M_AttributeSet_ID)"
                          + " WHERE asi.M_AttributeSetInstance_ID=?";

                log.Finest(sql);
                try
                {
                    using var pstmt = DB.PrepareStatement(sql, [M_AttributeSet_ID], null);
                    using var rs = pstmt.ExecuteReader();
                    while (rs.Read())
                    {
                        if (JdbcRead.GetString(rs, 0) is { Length: > 0 } lot)
                        {
                            paText
                                .Append(Msg.Translate(Env.GetCtx(), "Lot")).Append(": ")
                                .Append(JdbcRead.GetString(rs, 5)).Append(lot).Append(JdbcRead.GetString(rs, 6)).Append(eol);
                        }

                        if (JdbcRead.GetString(rs, 1) is { Length: > 0 } serNo)
                        {
                            paText
                                .Append(Msg.Translate(Env.GetCtx(), "SerialNumber")).Append(": ")
                                .Append(JdbcRead.GetString(rs, 3)).Append(serNo).Append(JdbcRead.GetString(rs, 4)).Append(eol);
                        }

                        if (!rs.IsDBNull(2))
                        {
                            paText
                                .Append(Msg.Translate(Env.GetCtx(), "GuaranteeDate")).Append(": ").Append(rs.GetDateTime(2)).Append(eol);
                        }
                    }
                }
                catch (Exception e)
                {
                    log.Log(LogLevel.Warning, sql ?? string.Empty, e);
                }

                //  Instance Attributes - if any
                sql = "SELECT ai.Value, a.Name"
                      + " FROM M_AttributeInstance ai"
                      + " INNER JOIN M_Attribute a ON (ai.M_Attribute_ID=a.M_Attribute_ID AND a.IsInstanceAttribute='Y')"
                      + " WHERE ai.M_AttributeSetInstance_ID=?";

                log.Finest(sql);
                try
                {
                    using var pstmt = DB.PrepareStatement(sql, [M_AttributeSet_ID], null);
                    using var rs = pstmt.ExecuteReader();
                    var labeled = false;
                    while (rs.Read())
                    {
                        if (!labeled)
                        {
                            paText.Append("***  ").Append(Msg.Translate(Env.GetCtx(), "InstanceAttribute")).Append("  ***").Append(eol);
                            labeled = true;
                        }

                        paText.Append("  ").Append(JdbcRead.GetString(rs, 1)).Append(": ").Append(JdbcRead.GetString(rs, 0)).Append(eol);
                    }
                }
                catch (Exception e)
                {
                    log.Log(LogLevel.Warning, sql ?? string.Empty, e);
                }

                //  Product attributes - if any
                sql = "SELECT ai.Value, a.Name"
                      + " FROM M_AttributeInstance ai"
                      + " INNER JOIN M_Attribute a ON (ai.M_Attribute_ID=a.M_Attribute_ID AND a.IsInstanceAttribute='N')"
                      + " WHERE ai.M_AttributeSetInstance_ID=?";

                log.Finest(sql);
                try
                {
                    using var pstmt = DB.PrepareStatement(sql, [M_AttributeSet_ID], null);
                    using var rs = pstmt.ExecuteReader();
                    var labeled = false;
                    while (rs.Read())
                    {
                        if (!labeled)
                        {
                            paText.Append("***  ").Append(Msg.Translate(Env.GetCtx(), "ProductAttribute")).Append("  ***").Append(eol);
                            labeled = true;
                        }

                        paText.Append("  ").Append(JdbcRead.GetString(rs, 1)).Append(": ").Append(JdbcRead.GetString(rs, 0)).Append(eol);
                    }
                }
                catch (Exception e)
                {
                    log.Log(LogLevel.Warning, sql ?? string.Empty, e);
                }

                if (paText.Length > 0)
                {
                    fieldPAttributes.setText(paText.ToString());
                }
            }
        }

        if (selectedIndex == 3)
        {
            //  Substitute tab
            var sql = m_sqlSubstitute;
            log.Finest(sql ?? string.Empty);
            try
            {
                using var pstmt = DB.PrepareStatement(sql ?? string.Empty, [m_M_Product_ID, M_PriceList_Version_ID], null);
                using var rs = pstmt.ExecuteReader();
                substituteTbl.loadTable(rs);
            }
            catch (Exception e)
            {
                log.Log(LogLevel.Warning, sql ?? string.Empty, e);
            }
        }

        if (selectedIndex == 4)
        {
            //  Related tab
            var sql = m_sqlRelated;
            log.Finest(sql ?? string.Empty);
            try
            {
                using var pstmt = DB.PrepareStatement(sql ?? string.Empty, [m_M_Product_ID, M_PriceList_Version_ID], null);
                using var rs = pstmt.ExecuteReader();
                relatedTbl.loadTable(rs);
            }
            catch (Exception e)
            {
                log.Log(LogLevel.Warning, sql ?? string.Empty, e);
            }
        }

        if (selectedIndex == 5)
        {
            if (warehouseTbl.getRowCount() > 0)
            {
                refreshAtpTab();
            }
            else
            {
                clearAtpTab();
            }
        }

        if (selectedIndex == 6)
        {
            //  Vendor tab
            var sql = m_sqlVendor;
            log.Finest(sql ?? string.Empty);
            try
            {
                using var pstmt = DB.PrepareStatement(sql ?? string.Empty, [m_M_Product_ID], null);
                using var rs = pstmt.ExecuteReader();
                vendorTbl.loadTable(rs);
            }
            catch (Exception e)
            {
                log.Log(LogLevel.Warning, sql ?? string.Empty, e);
            }
        }
    }   //	refresh

    /// <summary>Java <c>clearAtpTab()</c>: wipe the ATP table of data.</summary>
    private void clearAtpTab()
    {
        m_modelAtp = new Component.ListModelTable<object?>();
        m_tableAtp?.setRowCount(0);
        m_tableAtp?.setModel(m_modelAtp);
    }

    /// <summary>Java <c>initInfo()</c>: generic init call used by the inherited class.</summary>
    public override void initInfo()
    {
        initInfo(0, "", m_M_Warehouse_ID, m_M_PriceList_ID, true);
    }

    /// <summary>Java <c>initInfo(int record_id, String value, int M_Warehouse_ID, int M_PriceList_ID,
    /// boolean reset)</c>: resets or fills the criteria from the record/value/context.</summary>
    private void initInfo(int record_id, string? value, int M_Warehouse_ID, int M_PriceList_ID, bool reset)
    {
        if (record_id != 0 && !string.IsNullOrEmpty(value))
        {
            log.Severe("Received both a record_id and a value: " + record_id + " - " + value);
        }

        //  In case of reset, clear all parameters to ensure we are at a known starting point.
        if (reset)
        {
            clearParameters();
            p_resetColumns = true;
        }

        //  Set values
        if (record_id != 0)  // A record is defined
        {
            fieldID = record_id;
            fWarehouse_ID?.setValue(M_Warehouse_ID);
            fPriceList_ID?.setValue(findPLV(M_PriceList_ID));
        }
        else
        {
            fieldID = 0;

            if (!string.IsNullOrEmpty(value)) //  The VLookup failed to find uniqueness across the direct access SQL fields
            {
                //  Match the query performed by the VLookup.  See getDirectAccessSQL().
                if (value.StartsWith("@") && value.EndsWith("@"))
                {
                    fieldName.setText(value[1..^1]);
                }
                else
                {
                    fieldValue.setText(value);
                    fieldName.setText(value);
                    fieldUPC.setText(value);
                    fieldSKU.setText(value);
                }

                //
                fWarehouse_ID?.setValue(0);
                //
                fPriceList_ID?.setValue(0);
                //
                checkAND.setSelected(false); //  Use OR
            }
            else
            {
                //  No field or value - the general case
                //  Try to find other criteria in the context
                //  M_Product_ID - only if visible
                var id = Env.GetContext(Env.GetCtx(), p_WindowNo, p_TabNo, "M_Product_ID", true);
                if (!string.IsNullOrEmpty(id) && int.TryParse(id, NumberStyles.Integer, CultureInfo.InvariantCulture, out var productId)
                    && productId > 0)
                {
                    fieldID = productId;
                }

                id = Env.GetContext(Env.GetCtx(), p_WindowNo, p_TabNo, "M_PriceList_Version_ID", true);
                if (!string.IsNullOrEmpty(id) && int.TryParse(id, NumberStyles.Integer, CultureInfo.InvariantCulture, out var priceListVersionId)
                    && priceListVersionId > 0)
                {
                    fPriceList_ID?.setValue(priceListVersionId);
                }
                else
                {
                    //  OK - make a good guess
                    fPriceList_ID?.setValue(findPLV(M_PriceList_ID));
                }

                //  M_Warehouse_ID - general context
                if (M_Warehouse_ID == 0)
                {
                    id = Env.GetContext(Env.GetCtx(), "#M_Warehouse_ID");
                    if (!string.IsNullOrEmpty(id) && int.TryParse(id, NumberStyles.Integer, CultureInfo.InvariantCulture, out var warehouseId)
                        && warehouseId > 0)
                    {
                        fWarehouse_ID?.setValue(warehouseId);
                    }
                    else
                    {
                        id = Env.GetContext(Env.GetCtx(), p_WindowNo, "M_Warehouse_ID");
                        if (!string.IsNullOrEmpty(id) && int.TryParse(id, NumberStyles.Integer, CultureInfo.InvariantCulture, out var windowWarehouseId)
                            && windowWarehouseId > 0)
                        {
                            fWarehouse_ID?.setValue(windowWarehouseId);
                        }
                    }
                }
                else
                {
                    fWarehouse_ID?.setValue(M_Warehouse_ID);
                }

                id = Env.GetContext(Env.GetCtx(), p_WindowNo, p_TabNo, "C_BPartner_ID", false);
                var isSOTrx = "Y".Equals(Env.GetContext(Env.GetCtx(), p_WindowNo, p_TabNo, "IsSOTrx", false));
                if (!string.IsNullOrEmpty(id) && int.TryParse(id, NumberStyles.Integer, CultureInfo.InvariantCulture, out var bpId)
                    && bpId > 0 && !isSOTrx)
                {
                    fVendor_ID?.setValue(bpId);
                }
            }
        }

        if (!isValidVObject(fWarehouse_ID))
        {
            //  Disable the stock button
            checkOnlyStock.setSelected(false);
            checkOnlyStock.setEnabled(false);
        }
        else
        {
            checkOnlyStock.setEnabled(true);
        }
    }   //	initInfo

    /// <summary>Java <c>findPLV(int M_PriceList_ID)</c>: finds the price list version valid on the order/invoice date
    /// (or today) and stores it in the window context.</summary>
    private int findPLV(int M_PriceList_ID)
    {
        DateTime? priceDate = null;
        //	Sales Order Date
        var dateStr = Env.GetContext(Env.GetCtx(), p_WindowNo, "DateOrdered");
        if (!string.IsNullOrEmpty(dateStr))
        {
            priceDate = Env.GetContextAsDate(Env.GetCtx(), p_WindowNo, "DateOrdered");
        }
        else    //	Invoice Date
        {
            dateStr = Env.GetContext(Env.GetCtx(), p_WindowNo, "DateInvoiced");
            if (!string.IsNullOrEmpty(dateStr))
            {
                priceDate = Env.GetContextAsDate(Env.GetCtx(), p_WindowNo, "DateInvoiced");
            }
        }

        //	Today
        if (priceDate is null)
        {
            priceDate = DateTime.Now;
        }

        //
        log.Config("M_PriceList_ID=" + M_PriceList_ID + " - " + priceDate);
        var retValue = 0;
        var sql = "SELECT plv.M_PriceList_Version_ID, plv.ValidFrom "
                  + "FROM M_PriceList pl, M_PriceList_Version plv "
                  + "WHERE pl.M_PriceList_ID=plv.M_PriceList_ID"
                  + " AND plv.IsActive='Y'"
                  + " AND pl.M_PriceList_ID=? "                    //	1
                  + "ORDER BY plv.ValidFrom DESC";
        //	find newest one
        try
        {
            using var pstmt = DB.PrepareStatement(sql, [M_PriceList_ID], null);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read() && retValue == 0)
            {
                var plDate = JdbcRead.GetTimestamp(rs, 1);
                if (plDate is null || !(priceDate.Value < plDate.Value))
                {
                    retValue = JdbcRead.GetInt(rs, 0);
                }
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }

        Env.SetContext(Env.GetCtx(), p_WindowNo, "M_PriceList_Version_ID", retValue);
        return retValue;
    }   //	findPLV

    /// <summary>Java <c>getFromClause()</c>: M_Product with the optional price-list version join and the attribute
    /// set / current vendor / category / bpartner / UOM joins.</summary>
    protected override string? getFromClause()
    {
        // SQL From
        var s_productFrom = "M_Product p";

        if (isValidVObject(fPriceList_ID))
        {
            s_productFrom += " LEFT OUTER JOIN (SELECT mpp.M_Product_ID, mpp.M_PriceList_Version_id, mpp.IsActive, mpp.PriceList, mpp.PriceStd, mpp.PriceLimit"
                             + " FROM M_ProductPrice mpp, M_PriceList_Version mplv "
                             + " WHERE mplv.M_PriceList_Version_ID = mpp.M_PriceList_Version_ID AND mplv.IsActive = 'Y') pr"
                             + " ON (p.M_Product_ID=pr.M_Product_ID AND pr.IsActive='Y')";
        }

        s_productFrom += " LEFT OUTER JOIN M_AttributeSet pa ON (p.M_AttributeSet_ID=pa.M_AttributeSet_ID)"
                         + " LEFT OUTER JOIN M_Product_PO ppo ON (p.M_Product_ID=ppo.M_Product_ID and ppo.IsCurrentVendor='Y' and ppo.IsActive='Y')"
                         + " LEFT OUTER JOIN M_Product_Category pc ON (p.M_Product_Category_ID=pc.M_Product_Category_ID)"
                         + " LEFT OUTER JOIN C_BPartner bp ON (ppo.C_BPartner_ID=bp.C_BPartner_ID)"
                         + " LEFT OUTER JOIN C_UOM u ON (p.C_UOM_ID=u.C_UOM_ID)";

        return s_productFrom;
    }

    /// <summary>Java <c>getSQLWhere()</c>: the dynamic WHERE clause (with the leading AND) built from the criteria.</summary>
    public override string getSQLWhere()
    {
        var list = new List<string>();

        //  => ID
        if (isResetRecordID())
        {
            fieldID = 0;
        }

        if (fieldID != 0)
        {
            list.Add("p.M_Product_ID = ?");
        }

        //  Warehouse - if defined, don't include summary products
        if (fWarehouse_ID?.getValue() is int warehouseId && warehouseId != 0)
        {
            list.Add("p.IsSummary='N'");
        }

        //  Only Stock items
        if (checkOnlyStock.isSelected())
        {
            list.Add("p.isStocked = ?");
        }

        //	Optional Price List Version
        if (fPriceList_ID?.getValue() is not null)
        {
            list.Add("pr.M_PriceList_Version_ID=?");
        }

        //  Optional Product Category
        if (fProductCategory_ID?.getValue() is not null)
        {
            list.Add("(p.M_Product_Category_ID=? OR p.M_Product_Category_ID IN "
                     + "(SELECT PPC.M_Product_Category_ID FROM M_Product_Category ppc WHERE "
                     + " ppc.M_Product_Category_Parent_ID = ?))");
        }

        //  Optional Attribute Set
        if (fAS_ID?.getValue() is int attributeSetId && attributeSetId != 0)
        {
            list.Add("p.M_AttributeSet_ID=?");
        }

        //	Product Attribute Search
        if (fASI_ID?.getAttributeWhere() is not null)
        {
            var asiWhere = fASI_ID.getAttributeWhere()!;
            if (asiWhere.Length > 0)
            {
                if (asiWhere.StartsWith(" AND ", StringComparison.Ordinal))
                {
                    asiWhere = asiWhere[5..];
                }

                list.Add(asiWhere);
            }
        }

        //  => Value
        if (isValidSQLText(fieldValue))
        {
            list.Add("UPPER(p.Value) LIKE ?");
        }

        //  => Name
        if (isValidSQLText(fieldName))
        {
            list.Add("UPPER(p.Name) LIKE ?");
        }

        //  => UPC
        if (isValidSQLText(fieldUPC))
        {
            list.Add("UPPER(p.UPC) LIKE ?");
        }

        //  => SKU
        if (isValidSQLText(fieldSKU))
        {
            list.Add("UPPER(p.SKU) LIKE ?");
        }

        //	=> Vendor
        if (fVendor_ID?.getValue() is not null)
        {
            list.Add("ppo.C_BPartner_ID=?");
        }

        var sql = new System.Text.StringBuilder();
        var size = list.Count;
        //	Just one
        if (size == 1)
        {
            sql.Append(" AND ").Append(list[0]);
        }
        else if (size > 1)
        {
            var and = checkAND.isSelected();
            sql.Append(" AND ");
            if (!and)
            {
                sql.Append('(');
            }

            for (var i = 0; i < size; i++)
            {
                if (i > 0)
                {
                    sql.Append(and ? " AND " : " OR ");
                }

                sql.Append(list[i]);
            }

            if (!and)
            {
                sql.Append(')');
            }
        }

        return sql.ToString();
    }   //	getSQLWhere

    /// <summary>Java <c>setParameters(PreparedStatement pstmt, boolean forCount)</c>: binds the layout columns' warehouse
    /// placeholders (select only) and the criteria placeholders in getSQLWhere order.</summary>
    protected override void setParameters(object? pstmt, bool forCount)
    {
        if (pstmt is not SqlStatement statement)
        {
            return;
        }

        var values = new List<object?>();
        var index = 1;

        //  => Warehouse
        var id = fWarehouse_ID?.getValue() is int warehouseId ? warehouseId : 0;
        if (!forCount)  //	parameters in select
        {
            var layout = p_layout ?? [];
            for (var i = 0; i < layout.Length; i++)
            {
                if ((layout[i].GetColSQL() ?? string.Empty).IndexOf('?') != -1)
                {
                    values.Add(id);
                    index++;
                }
            }
        }

        log.Fine("M_Warehouse_ID=" + id + " (" + (index - 1) + "*)");

        //  => ID
        if (fieldID != 0)
        {
            values.Add(fieldID);
            index++;
            log.Fine("Record ID: " + fieldID);
        }

        //  => Only Stocked
        if (checkOnlyStock.isSelected())
        {
            values.Add("Y");
            index++;
            log.Fine("Only Stocked: " + "Y");
        }

        //  => PriceList
        if (fPriceList_ID?.getValue() is int priceListId)
        {
            values.Add(priceListId);
            index++;
            log.Fine("M_PriceList_Version_ID=" + priceListId);
        }

        //  => Product Category
        if (fProductCategory_ID?.getValue() is int productCategoryId)
        {
            values.Add(productCategoryId);
            values.Add(productCategoryId);  //  Done twice - see getWhere()
            index += 2;
            log.Fine("M_Product_Category_ID=" + productCategoryId);
        }

        //  => Attribute Set - @Trifon
        if (fAS_ID?.getValue() is int attributeSetId && attributeSetId != 0)
        {
            values.Add(attributeSetId);
            index++;
            log.Fine("M_AttributeSet_ID=" + attributeSetId);
        }

        //	=> AttributeSetInstance where clause
        if (fASI_ID?.getAttributeWhere() is not null)
        {
            // No parameter needs to be added
        }

        //  => Value
        if (isValidSQLText(fieldValue))
        {
            values.Add(getSQLText(fieldValue));
            index++;
        }

        //  => Name
        if (isValidSQLText(fieldName))
        {
            values.Add(getSQLText(fieldName));
            index++;
        }

        //  => UPC
        if (isValidSQLText(fieldUPC))
        {
            values.Add(getSQLText(fieldUPC));
            index++;
        }

        //  => SKU
        if (isValidSQLText(fieldSKU))
        {
            values.Add(getSQLText(fieldSKU));
            index++;
        }

        //  => Vendor
        if (fVendor_ID?.getValue() is int vendorId)
        {
            values.Add(vendorId);
            index++;
            log.Fine("fVendor_ID=" + vendorId);
        }

        if (values.Count > 0)
        {
            var command = statement.Command;
            command.CommandText = SqlParameterBinder.Bind(command, command.CommandText, values);
        }
    }   //  setParameters

    /// <summary>Java <c>showHistory()</c>: opens the InvoiceHistory of the selected product.</summary>
    protected override void showHistory()
    {
        log.Info("");
        var M_Product_ID = getSelectedRowKey();
        if (M_Product_ID is null)
        {
            return;
        }

        var M_Warehouse_ID = fWarehouse_ID?.getValue() is int warehouseId ? warehouseId : 0;
        var M_AttributeSetInstance_ID = m_M_AttributeSetInstance_ID;
        if (m_M_AttributeSetInstance_ID < -1)   //	not selected
        {
            M_AttributeSetInstance_ID = 0;
        }

        //
        var ih = new InvoiceHistory(this, 0, M_Product_ID.Value, M_Warehouse_ID, M_AttributeSetInstance_ID);
        ih.setVisible(true);
    }   //	showHistory

    /// <summary>Java <c>hasHistory()</c> - true (has history).</summary>
    protected override bool hasHistory() => true;

    /// <summary>Java <c>zoom()</c>: zoom to M_Product for the selected row key (AEnv.zoom with the SO window).</summary>
    public override void zoom()
    {
        log.Info("");
        var M_Product_ID = getSelectedRowKey();
        if (M_Product_ID is null)
        {
            return;
        }

        var query = new MQuery("M_Product");
        query.AddRestriction("M_Product_ID", MQuery.EQUAL, M_Product_ID.Value);
        query.SetRecordCount(1);
        var AD_WindowNo = getAD_Window_ID("M_Product", true);   //	SO
        AEnv.zoom(AD_WindowNo, query);
    }   //	zoom

    /// <summary>Java <c>hasZoom()</c> - true.</summary>
    protected override bool hasZoom() => true;

    /// <summary>Java <c>saveSelectionDetail()</c>: publishes M_Product_ID, the selected price-list version / warehouse
    /// and the attribute-instance / locator values into the info tab context.</summary>
    public override void saveSelectionDetail()
    {
        //  publish for Callout to read
        var ID = getSelectedRowKey();
        Env.SetContext(Env.GetCtx(), p_WindowNo, Env.TAB_INFO, "M_Product_ID", ID is null ? "0" : ID.Value.ToString());
        if (fPriceList_ID?.getValue() is int priceListVersion)
        {
            var pickPL = priceListVersion.ToString();
            Env.SetContext(Env.GetCtx(), p_WindowNo, Env.TAB_INFO, "M_PriceList_Version_ID", pickPL);
        }

        if (fWarehouse_ID?.getValue() is int warehouseId)
        {
            var pickWH = warehouseId.ToString();
            Env.SetContext(Env.GetCtx(), p_WindowNo, Env.TAB_INFO, "M_Warehouse_ID", pickWH);
        }

        //
        if (m_M_AttributeSetInstance_ID == -1)  //	not selected
        {
            Env.SetContext(Env.GetCtx(), p_WindowNo, Env.TAB_INFO, "M_AttributeSetInstance_ID", "0");
            Env.SetContext(Env.GetCtx(), p_WindowNo, Env.TAB_INFO, "M_Locator_ID", "0");
        }
        else
        {
            Env.SetContext(Env.GetCtx(), p_WindowNo, Env.TAB_INFO, "M_AttributeSetInstance_ID",
                m_M_AttributeSetInstance_ID.ToString());
            Env.SetContext(Env.GetCtx(), p_WindowNo, Env.TAB_INFO, "M_Locator_ID",
                m_M_Locator_ID.ToString());
        }
    }   //	saveSelectionDetail

    /// <summary>Java <c>getTableLayout()</c>: the product info columns including the price-list margin and warehouse
    /// stock columns when their filters are valid, and the QtyUnconfirmed columns when confirmations exist.</summary>
    protected override ColumnInfo[]? getTableLayout()
    {
        var list = new List<ColumnInfo>
        {
            new(" ", "p.M_Product_ID", typeof(IDColumn), false),
            new(Msg.Translate(Env.GetCtx(), "Discontinued")[..1], "p.Discontinued", typeof(bool)),
            new(Msg.Translate(Env.GetCtx(), "M_Product_Category_ID"), "pc.Name", typeof(string)),
            new(Msg.Translate(Env.GetCtx(), "Value"), "p.Value", typeof(string)),
            new(Msg.Translate(Env.GetCtx(), "Name"), "p.Name", typeof(string)),
            new(Msg.Translate(Env.GetCtx(), "UPC"), "p.UPC", typeof(string)),
            new(Msg.Translate(Env.GetCtx(), "SKU"), "p.SKU", typeof(string)),
            new(Msg.Translate(Env.GetCtx(), "C_UOM_ID"), "u.name", typeof(string)),
        };

        if (isValidVObject(fPriceList_ID))
        {
            list.Add(new(Msg.Translate(Env.GetCtx(), "PriceList"),
                "bomPriceList(p.M_Product_ID, pr.M_PriceList_Version_ID) AS PriceList", typeof(decimal)));
            list.Add(new(Msg.Translate(Env.GetCtx(), "PriceStd"),
                "bomPriceStd(p.M_Product_ID, pr.M_PriceList_Version_ID) AS PriceStd", typeof(decimal)));
            list.Add(new(Msg.Translate(Env.GetCtx(), "PriceLimit"),
                "bomPriceLimit(p.M_Product_ID, pr.M_PriceList_Version_ID) AS PriceLimit", typeof(decimal)));
            list.Add(new(Msg.Translate(Env.GetCtx(), "Margin"),
                "bomPriceStd(p.M_Product_ID, pr.M_PriceList_Version_ID)-bomPriceLimit(p.M_Product_ID, pr.M_PriceList_Version_ID) AS Margin", typeof(decimal)));
        }

        if (isValidVObject(fWarehouse_ID))
        {
            list.Add(new(Msg.Translate(Env.GetCtx(), "IsStocked"), "p.isStocked", typeof(bool)));
            list.Add(new(Msg.Translate(Env.GetCtx(), "QtyAvailable"),
                "case when p.IsBOM='N' and (p.ProductType!='I' OR p.IsStocked='N') then to_number(get_Sysconfig('QTY_TO_SHOW_FOR_SERVICES', '99999', p.ad_client_id, 0), '99999999999') else bomQtyAvailable(p.M_Product_ID,?,0) end AS QtyAvailable",
                typeof(double), true, true, null));
            list.Add(new(Msg.Translate(Env.GetCtx(), "QtyOnHand"),
                "case when p.IsBOM='N' and (p.ProductType!='I' OR p.IsStocked='N') then to_number(get_Sysconfig('QTY_TO_SHOW_FOR_SERVICES', '99999', p.ad_client_id, 0), '99999999999') else bomQtyOnHand(p.M_Product_ID,?,0) end AS QtyOnHand",
                typeof(double)));
            list.Add(new(Msg.Translate(Env.GetCtx(), "QtyReserved"),
                "bomQtyReserved(p.M_Product_ID,?,0) AS QtyReserved", typeof(double)));
            list.Add(new(Msg.Translate(Env.GetCtx(), "QtyOrdered"),
                "bomQtyOrdered(p.M_Product_ID,?,0) AS QtyOrdered", typeof(double)));
            if (isUnconfirmed())
            {
                list.Add(new(Msg.Translate(Env.GetCtx(), "QtyUnconfirmed"),
                    "(SELECT SUM(c.TargetQty) FROM M_InOutLineConfirm c INNER JOIN M_InOutLine il ON (c.M_InOutLine_ID=il.M_InOutLine_ID) INNER JOIN M_InOut i ON (il.M_InOut_ID=i.M_InOut_ID) WHERE c.Processed='N' AND i.M_Warehouse_ID=? AND il.M_Product_ID=p.M_Product_ID) AS QtyUnconfirmed", typeof(double)));
                list.Add(new(Msg.Translate(Env.GetCtx(), "QtyUnconfirmedMove"),
                    "(SELECT SUM(c.TargetQty) FROM M_MovementLineConfirm c INNER JOIN M_MovementLine ml ON (c.M_MovementLine_ID=ml.M_MovementLine_ID) INNER JOIN M_Locator l ON (ml.M_LocatorTo_ID=l.M_Locator_ID) WHERE c.Processed='N' AND l.M_Warehouse_ID=? AND ml.M_Product_ID=p.M_Product_ID) AS QtyUnconfirmedMove", typeof(double)));
            }
        }

        list.Add(new(Msg.Translate(Env.GetCtx(), "Vendor"), "bp.Name", typeof(string)));
        list.Add(new(Msg.Translate(Env.GetCtx(), "IsInstanceAttribute"), "pa.IsInstanceAttribute", typeof(bool)));

        //
        s_Layout = list.ToArray();
        //
        INDEX_PATTRIBUTE = s_Layout.Length - 1; //	last item
        //
        return s_Layout;
    }   //  getTableLayout

    /// <summary>Java <c>getOrderClause()</c>: category (when unfiltered), Value, QtyAvailable DESC (when a warehouse is
    /// valid), Margin DESC (when a price list is valid).</summary>
    protected override string? getOrderClause()
    {
        var orderClause = "";
        if (!isValidVObject(fProductCategory_ID))
        {
            orderClause += ", pc.Name";
        }

        orderClause += ", Value";

        if (isValidVObject(fWarehouse_ID))
        {
            orderClause += ", QtyAvailable DESC";
        }

        if (isValidVObject(fPriceList_ID))
        {
            orderClause += ", Margin DESC";
        }

        if (orderClause.StartsWith(", ", StringComparison.Ordinal))
        {
            orderClause = orderClause[2..];
        }

        return orderClause;
    }

    /// <summary>Java <c>isUnconfirmed()</c>: whether unconfirmed material receipts or movements exist for the client.</summary>
    private bool isUnconfirmed()
    {
        var no = DB.GetSQLValue(null,
            "SELECT COUNT(*) FROM M_InOutLineConfirm WHERE AD_Client_ID=?",
            Env.GetAD_Client_ID(Env.GetCtx()));
        if (no > 0)
        {
            return true;
        }

        no = DB.GetSQLValue(null,
            "SELECT COUNT(*) FROM M_MovementLineConfirm WHERE AD_Client_ID=?",
            Env.GetAD_Client_ID(Env.GetCtx()));
        return no > 0;
    }   //	isUnconfirmed

    /// <summary>Java <c>onEvent(Event e)</c>: the Product Attribute confirm button, the warehouse combobox change,
    /// the ShowDetail checkbox and the detail tab selection; everything else goes to <see cref="InfoPanel.onEvent"/>.</summary>
    public override void onEvent(object? eventArg)
    {
        // Handle specific actions if possible or pass the event to the parent class
        if (!p_loadedOK)
        {
            return;
        }

        var evt = eventArg as ZkEvent;
        var component = evt?.getTarget() ?? eventArg;
        var eventName = evt?.getName();

        if (component is not null)
        {
            //  Handle product info specific fields here
            if (ReferenceEquals(component, confirmPanel.getButton(Component.ConfirmPanel.A_PATTRIBUTE)))
            {
                //  Find the ASI used by the product on the lead row
                var mp = MProduct.Get(Env.GetCtx(), m_M_Product_ID);
                //  Set title and parameters for the PattributeInstance window
                var title = "";
                var wh_id = 0;
                if (isValidVObject(fWarehouse_ID))
                {
                    title = mp?.Name + " - " + fWarehouse_ID!.getDisplay();
                    wh_id = fWarehouse_ID.getValue() is int warehouseId ? warehouseId : 0;
                }

                //  Get the business partner from the context - it may be different than the Vendor
                var bp_id = 0;
                var s_bp_id = Env.GetContext(Env.GetCtx(), p_WindowNo, p_TabNo, "C_BPartner_ID", false);
                if (!string.IsNullOrEmpty(s_bp_id) && int.TryParse(s_bp_id, NumberStyles.Integer, CultureInfo.InvariantCulture, out var bpId)
                    && bpId > 0)
                {
                    bp_id = bpId;
                }

                //  Display the window
                var pai = new InfoPAttributeInstancePanel(this, title, wh_id, 0, p_table.getLeadRowKey(), bp_id);

                if (!pai.wasCancelled())
                {
                    //  Get the results and update the fASI criteria field
                    m_M_AttributeSetInstance_ID = pai.getM_AttributeSetInstance_ID();
                    m_M_Locator_ID = pai.getM_Locator_ID();
                    fASI_ID?.setValue(m_M_AttributeSetInstance_ID > 0 ? m_M_AttributeSetInstance_ID : 0);
                }

                //  Saving here is confusing with multi-selection.  The Product Attribute button shouldn't be enabled
                //  if multiple records are selected.  Also, don't close the info window if the
                //  pai window was cancelled or nothing was selected.  Assume the user was just looking around.
                if (p_saveResults && m_M_AttributeSetInstance_ID != -1 && !pai.wasCancelled())
                {
                    dispose(p_saveResults);
                    return;
                }

                return;
            }
            else if (component is Component.Combobox)
            {
                if (eventName == "onChange")
                {
                    //  perform field-specific changes
                    if (ReferenceEquals(component, fWarehouse_ID?.getComponent()))
                    {
                        if (!isValidVObject(fWarehouse_ID))
                        {
                            //  Disable the stock button
                            checkOnlyStock.setSelected(false);
                            checkOnlyStock.setEnabled(false);
                        }
                        else
                        {
                            checkOnlyStock.setEnabled(true);
                        }
                    }
                }
            }
            else if (component is Component.Checkbox cb)
            {
                //  ShowDetail check box
                if (cb.getName() is not null && cb.getName()!.Equals("ShowDetail"))
                {
                    // Refresh only the ATP tab
                    refreshAtpTab();
                    return;
                }
            }
            else if (component is Component.Tab) // a tab in the ATP panel is selected
            {
                if (detailTabBox.getSelectedIndex() == 5)
                {
                    checkShowDetail.setEnabled(true);
                }
                else
                {
                    checkShowDetail.setEnabled(false);
                }

                refresh();
                return;
            }
        }

        //
        base.onEvent(eventArg);
    }

    /// <summary>Java <c>enableButtons()</c>: the attribute button is enabled when the lead row's product has instance
    /// attributes and (for multi selection) only one record is checked; then the base button logic runs.</summary>
    protected override void enableButtons()
    {
        if (m_PAttributeButton != null)
        {
            if (p_table == null)
            {
                return;
            }

            var row = p_table.getSelectedIndex();
            var rows = p_table.getRowCount();
            if (p_table.getShowTotals())
            {
                rows -= 1;
            }

            if (row < 0 || row > rows)
            {
                m_PAttributeButton.setEnabled(false);
                base.enableButtons();
                return;
            }

            var enabled = false;

            // Check the lead row - if it has no attribute instances, no button
            try
            {
                enabled = p_table.getValueAt(row, INDEX_PATTRIBUTE) is bool value && value;
            }
            catch (Exception)
            {
                enabled = false;
            }

            if (enabled && p_table.isMultiSelection())
            {
                //  Only enable if a single row is selected.  Disable for multiple selections.
                var checkedRows = getNumRecordsSelected();
                log.Fine("Checked Rows: " + checkedRows);
                if (checkedRows > 1)
                {
                    enabled = false;
                }
            }

            m_PAttributeButton.setEnabled(enabled);
        }

        base.enableButtons();
    }   //  enableButtons

    /// <summary>Java <c>initAtpTab()</c>: the ATP table and its column layout.</summary>
    private void initAtpTab()
    {
        //  Table
        m_tableAtp = Component.ListboxFactory.newDataTable();
        m_tableAtp.setMultiSelection(false);

        //	Header
        var list = new List<ColumnInfo>
        {
            new(" ", "M_Product_ID", typeof(IDColumn)),
            new(Msg.Translate(Env.GetCtx(), "M_Warehouse_ID"), "Warehouse", typeof(string)),
            new(Msg.Translate(Env.GetCtx(), "M_Locator_ID"), "Locator", typeof(string)),
            new(Msg.Translate(Env.GetCtx(), "DocumentNo"), "DocumentNo", typeof(string)),
            new(Msg.GetMsg(Env.GetCtx(), "Date", true), "Date", typeof(DateTime)),
            new(Msg.Translate(Env.GetCtx(), "QtyOnHand"), "QtyOnHand", typeof(double)),
            new(Msg.Translate(Env.GetCtx(), "QtyReserved"), "QtyReserved", typeof(double)),
            new(Msg.Translate(Env.GetCtx(), "QtyAvailable"), "QtyAvailable", typeof(double), true, true, null),
            new(Msg.Translate(Env.GetCtx(), "QtyOrdered"), "QtyOrdered", typeof(double)),
            new(Msg.GetMsg(Env.GetCtx(), "ATP", true), "DeltaQty", typeof(double)),
            new(Msg.Translate(Env.GetCtx(), "C_BPartner_ID"), "BP_Name", typeof(string)),
            new(Msg.Translate(Env.GetCtx(), "M_AttributeSetInstance_ID"), "PASI", typeof(string)),
        };

        m_layoutATP = list.ToArray();
    }   //	initAtpTab

    /// <summary>Java <c>refreshAtpTab()</c>: builds the running available-to-promise rows from the stock / order /
    /// production-order / distribution-order UNION query and renders them in the ATP table.</summary>
    private void refreshAtpTab()
    {
        var showDetail = checkShowDetail.isSelected();

        var data = new List<List<object?>>();

        var M_Warehouse_ID = 0;

        // If no warehouse row is selected in the warehouse tab, use the first warehouse
        // row to prevent array index out of bounds. BF 3051361
        if (m_ATP_M_Warehouse_ID > 0)
        {
            M_Warehouse_ID = m_ATP_M_Warehouse_ID;
        }
        else
        {
            M_Warehouse_ID = m_M_Warehouse_ID;
        }

        if (M_Warehouse_ID == 0)
        {
            // Do nothing and pass blank data to the table
        }
        else  // Update the table
        {
            //	Create the SELECT ..UNION. clause
            //  This is done in-line rather than using prepareTable() so we can add a running sum to the data.
            string sql;
            if (!showDetail)
            {
                sql = "(SELECT s.M_Product_ID, w.Name  AS warehouse, l.value AS locator, 0 AS ID, null AS Date,"
                      + " sum(s.QtyOnHand) AS AvailQty, 0 AS DeltaQty, 0 AS QtyOrdered, 0 AS QtyReserved,"
                      + " null AS sumPASI," // " s.PASI,"
                      + " 0 AS ASI,"
                      + " null AS BP_Name, null AS DocumentNo, 10 AS SeqNo";
            }
            else
            {
                sql = "(SELECT s.M_Product_ID, w.Name AS warehouse, l.value AS locator, s.M_AttributeSetInstance_ID AS ID, now() AS Date,"
                      + " s.QtyOnHand AS AvailQty, 0 AS DeltaQty, 0 AS QtyOrdered, 0 AS QtyReserved,"
                      + " CASE WHEN s.PASI  = '' THEN '{' || COALESCE(s.M_AttributeSetInstance_ID,0) || '}' ELSE s.PASI END AS sumPASI,"
                      + " COALESCE(M_AttributeSetInstance_ID,0) AS ASI,"
                      + " null AS BP_Name, null AS DocumentNo,  10 AS SeqNo";
            }

            sql += " FROM (SELECT M_Product_ID, M_Locator_ID, QtyOnHand, QtyReserved, QtyOrdered,"
                   + " COALESCE(productAttribute(M_AttributeSetInstance_ID)::varchar, '') AS PASI,"
                   + " COALESCE(M_AttributeSetInstance_ID,0) AS M_AttributeSetInstance_ID FROM M_Storage) s "
                   + " INNER JOIN M_Locator l ON (s.M_Locator_ID=l.M_Locator_ID)"
                   + " INNER JOIN M_Warehouse w ON (l.M_Warehouse_ID=w.M_Warehouse_ID)"
                   + " AND s.M_Product_ID=" + m_M_Product_ID;
            if (M_Warehouse_ID != 0)
            {
                sql += " AND l.M_Warehouse_ID=" + M_Warehouse_ID;
            }

            if (!showDetail)
            {
                sql += " GROUP BY s.M_Product_ID, w.Name, l.value, s.M_Locator_ID, sumPASI, ASI, BP_Name, DocumentNo, SeqNo ";
            }

            sql += " UNION ALL ";

            //	Orders
            sql += "SELECT ol.M_Product_ID, w.Name AS warehouse, null AS locator, ol.M_AttributeSetInstance_ID AS ID, o.DatePromised AS date,"
                   + " 0 AS AvailQty,"
                   + " ol.QtyDelivered AS DeltaQty,"
                   + " CASE WHEN o.IsSOTrx = 'N' THEN ol.QtyReserved ELSE 0 END AS QtyOrdered,"
                   + " CASE WHEN o.IsSOTrx = 'Y' THEN ol.QtyReserved ELSE 0 END AS QtyReserved,"
                   + " productAttribute(ol.M_AttributeSetInstance_ID) AS sumPASI,"
                   + " ol.M_AttributeSetInstance_ID AS ASI,"
                   + " bp.Name AS BP_Name, dt.PrintName || ' ' || o.DocumentNo As DocumentNo, 20 AS SeqNo "
                   + "FROM C_Order o"
                   + " INNER JOIN C_OrderLine ol ON (o.C_Order_ID=ol.C_Order_ID)"
                   + " INNER JOIN C_DocType dt ON (o.C_DocType_ID=dt.C_DocType_ID)"
                   + " INNER JOIN M_Warehouse w ON (ol.M_Warehouse_ID=w.M_Warehouse_ID)"
                   + " INNER JOIN C_BPartner bp  ON (o.C_BPartner_ID=bp.C_BPartner_ID) "
                   + "WHERE ol.QtyReserved<>0 AND o.DocStatus in ('IP','CO')"
                   + " AND ol.M_Product_ID=" + m_M_Product_ID;
            if (M_Warehouse_ID != 0)
            {
                sql += " AND w.M_Warehouse_ID=" + M_Warehouse_ID;
            }

            sql += " UNION ALL ";
            //	Manufacturing Orders Ordered
            sql += "SELECT o.M_Product_ID, w.Name AS warehouse, null AS locator, o.M_AttributeSetInstance_ID AS ID, o.DatePromised AS date,"
                   + " 0 AS AvailQty,"
                   + " o.QtyDelivered AS DeltaQty,"
                   + " o.QtyOrdered AS QtyOrdered,"
                   + " 0 AS QtyReserved,"
                   + " productAttribute(o.M_AttributeSetInstance_ID) AS sumPASI,"
                   + " o.M_AttributeSetInstance_ID AS ASI,"
                   + " null AS BP_Name, dt.PrintName || ' ' || o.DocumentNo AS DocumentNo, 30 AS SeqNo "
                   + "FROM PP_Order o"
                   + " INNER JOIN C_DocType dt ON (o.C_DocType_ID=dt.C_DocType_ID)"
                   + " INNER JOIN M_Warehouse w ON (o.M_Warehouse_ID=w.M_Warehouse_ID)"
                   + "WHERE o.DocStatus in ('IP','CO')"
                   + " AND o.M_Product_ID=" + m_M_Product_ID;
            if (M_Warehouse_ID != 0)
            {
                sql += " AND w.M_Warehouse_ID=" + M_Warehouse_ID;
            }

            sql += " UNION ALL ";
            //	Manufacturing Order Reserved
            sql += "SELECT ol.M_Product_ID, w.Name AS warehouse, null AS locator, ol.M_AttributeSetInstance_ID AS ID, o.DatePromised AS date,"
                   + " 0 AS AvailQty,"
                   + " ol.QtyDelivered AS DeltaQty,"
                   + " 0 AS QtyOrdered,"
                   + " ol.QtyReserved AS QtyReserved,"
                   + " productAttribute(ol.M_AttributeSetInstance_ID) AS sumPASI,"
                   + " ol.M_AttributeSetInstance_ID AS ASI,"
                   + " null AS BP_Name, dt.PrintName || ' ' || o.DocumentNo As DocumentNo, 40 AS SeqNo "
                   + "FROM PP_Order o"
                   + " INNER JOIN PP_Order_BOMLine ol ON (o.PP_Order_ID=ol.PP_Order_ID)"
                   + " INNER JOIN C_DocType dt ON (o.C_DocType_ID=dt.C_DocType_ID)"
                   + " INNER JOIN M_Warehouse w ON (ol.M_Warehouse_ID=w.M_Warehouse_ID)"
                   + "WHERE ol.QtyReserved<>0 AND o.DocStatus in ('IP','CO')"
                   + " AND ol.M_Product_ID=" + m_M_Product_ID;
            if (M_Warehouse_ID != 0)
            {
                sql += " AND w.M_Warehouse_ID=" + M_Warehouse_ID;
            }

            sql += " UNION ALL ";

            //	Distribution Orders Ordered
            sql += "SELECT ol.M_Product_ID, wf.Name AS warehouse, lf.value AS locator, ol.M_AttributeSetInstance_ID AS ID, ol.DatePromised AS date,"
                   + " 0 AS AvailQty,"
                   + " ol.QtyInTransit AS DeltaQty,"
                   + " 0 AS QtyOrdered,"
                   + " ol.QtyReserved AS QtyReserved,"
                   + " productAttribute(ol.M_AttributeSetInstance_ID) AS sumPASI,"
                   + " ol.M_AttributeSetInstance_ID AS ASI,"
                   + " bp.Name AS BP_Name, dt.PrintName || ' ' || o.DocumentNo AS DocumentNo, 50 AS SeqNo "
                   + "FROM DD_Order o"
                   + " INNER JOIN DD_OrderLine ol ON (o.DD_Order_ID=ol.DD_Order_ID)"
                   + " INNER JOIN C_DocType dt ON (o.C_DocType_ID=dt.C_DocType_ID)"
                   + " INNER JOIN M_Locator lf on (lf.M_Locator_ID = ol.M_Locator_ID)"
                   + " INNER JOIN M_Warehouse wf ON (lf.M_Warehouse_ID=wf.M_Warehouse_ID)"
                   + " INNER JOIN C_BPartner bp  ON (o.C_BPartner_ID = bp.C_BPartner_ID) "
                   + "WHERE ol.QtyReserved<>0 AND o.DocStatus in ('IP','CO') AND o.IsDelivered = 'N'"
                   + " AND ol.M_Product_ID=" + m_M_Product_ID;
            if (M_Warehouse_ID != 0)
            {
                sql += " AND wf.M_Warehouse_ID=" + M_Warehouse_ID;
            }

            sql += " UNION ALL ";

            //	Distribution Orders Reserved
            sql += "SELECT ol.M_Product_ID, w.Name AS warehouse, l.value AS locator, ol.M_AttributeSetInstance_ID AS ID, ol.DatePromised AS date,"
                   + " 0 AS AvailQty,"
                   + " ol.QtyDelivered AS DeltaQty,"
                   + " ol.QtyOrdered AS QtyOrdered,"
                   + " 0 AS QtyReserved,"
                   + " productAttribute(ol.M_AttributeSetInstance_ID) AS sumPASI,"
                   + " ol.M_AttributeSetInstance_ID AS ASI,"
                   + " bp.Name AS BP_Name, dt.PrintName || ' ' || o.DocumentNo As DocumentNo, 60 AS SeqNo "
                   + "FROM DD_Order o"
                   + " INNER JOIN DD_OrderLine ol ON (o.DD_Order_ID=ol.DD_Order_ID)"
                   + " INNER JOIN C_DocType dt ON (o.C_DocType_ID=dt.C_DocType_ID)"
                   + " INNER JOIN M_Locator l ON (l.M_Locator_ID = ol.M_LocatorTo_ID)"
                   + " INNER JOIN M_Warehouse w ON (l.M_Warehouse_ID=w.M_Warehouse_ID)"
                   + " INNER JOIN C_BPartner bp  ON (o.C_BPartner_ID = bp.C_BPartner_ID) "
                   + "WHERE ol.QtyOrdered - ol.Qtydelivered > 0 AND o.DocStatus in ('IP','CO') AND o.IsDelivered='N'"
                   + " AND ol.M_Product_ID=" + m_M_Product_ID;
            if (M_Warehouse_ID != 0)
            {
                sql += " AND w.M_Warehouse_ID=" + M_Warehouse_ID;
            }

            sql += " ORDER BY M_Product_ID, SeqNo, ID, date, locator)";

            double qtyAvailable = 0;
            double qtyExpected = 0;
            try
            {
                using var pstmt = DB.PrepareStatement(sql, null);
                using var rs = pstmt.ExecuteReader();
                while (rs.Read())
                {
                    //  The order of data matches the layout, not the query
                    //  M_Product_ID, warehouse, locator, ID, Date, AvailQty, DelataQty, (1..7)
                    //  QtyOrdered, QtyReserved, (8..9)
                    //  PASI, ASI, (10..11)
                    //  BP_Name, DocumentNo,  SeqNo (12..14)
                    var mpid = new IDColumn(JdbcRead.GetInt(rs, 0));
                    var line = new List<object?>(9);
                    line.Add(mpid);                            //  M_Product_ID
                    line.Add(JdbcRead.GetString(rs, 1));       //  warehouse
                    line.Add(JdbcRead.GetString(rs, 2));       //  Locator
                    line.Add(JdbcRead.GetString(rs, 12));      //  DocumentNo
                    line.Add(JdbcRead.GetTimestamp(rs, 4));    //  Date
                    var qtyOnHand = readDouble(rs, 5);
                    var qtyDelivered = readDouble(rs, 6);
                    var qtyOrdered = readDouble(rs, 7);
                    var qtyReserved = readDouble(rs, 8);
                    qtyAvailable += qtyOnHand - qtyReserved;
                    qtyExpected += qtyOnHand;
                    qtyExpected += qtyOrdered;
                    qtyExpected -= qtyReserved;
                    line.Add(qtyOnHand);                        //  Qty on hand (this line)
                    line.Add(qtyReserved);                      //  QtyReserved
                    line.Add(qtyAvailable);                     //  Qty Available (running sum)
                    line.Add(qtyOrdered);                       //  Qty To Delivery
                    line.Add(qtyExpected);                      //  Delta Qty
                    line.Add(JdbcRead.GetString(rs, 11));       //  BPartner
                    line.Add(JdbcRead.GetString(rs, 9));        //  ASI
                    data.Add(line);
                    _ = qtyDelivered;
                }
            }
            catch (Exception e)
            {
                log.Log(LogLevel.Severe, sql, e);
            }
        }

        //  Update the table

        //	Header
        var layout = m_layoutATP ?? [];
        for (var i = 0; i < layout.Length; i++)
        {
            m_tableAtp?.addColumn(layout[i].GetColHeader() ?? string.Empty);
        }

        m_modelAtp = new Component.ListModelTable<object?>();
        m_modelAtp.setNoColumns(layout.Length);
        m_modelAtp.setNoRows(data.Count);
        for (var row = 0; row < data.Count; row++)
        {
            for (var col = 0; col < data[row].Count && col < layout.Length; col++)
            {
                m_modelAtp.setDataAt(data[row][col], row, col);
            }
        }

        //  Avoid an exception (the invokeLater wrapper is not ported; the model is set directly)
        m_tableAtp?.setModel(m_modelAtp);
        //  set editors (two steps)
        for (var i = 0; i < layout.Length; i++)
        {
            m_tableAtp?.setColumnClass(i, layout[i].GetColClass(), layout[i].IsReadOnly(), layout[i].GetColHeader());
            if (layout[i].IsColorColumn())
            {
                m_tableAtp?.setColorColumn(i);  // QtyAvailable.
            }
        }

        m_tableAtp?.autoSize();
        m_tableAtp?.repaint();
    }   //	refreshAtpTab

    /// <summary>Java <c>getM_Product_Category_ID()</c>: the selected product category id or 0.</summary>
    public int getM_Product_Category_ID()
    {
        var productCategoryId = 0;

        if (fProductCategory_ID?.getValue() is int value)
        {
            productCategoryId = value;
        }

        return productCategoryId;
    }

    /// <summary>Java <c>getM_AttributeSet_ID()</c>: the selected attribute set id or 0.</summary>
    public int getM_AttributeSet_ID()
    {
        var attributeSetId = 0;
        if (fAS_ID?.getValue() is int value && value != 0)
        {
            attributeSetId = value;
        }

        return attributeSetId;
    }

    /// <summary>Java <c>hasOutstandingChanges()</c>: whether any tracked criteria field differs from its old value.</summary>
    protected override bool hasOutstandingChanges()
    {
        //  All the tracked fields
        return fieldValue.hasChanged()
               || fieldName.hasChanged()
               || fieldUPC.hasChanged()
               || fieldSKU.hasChanged()
               || (fPriceList_ID?.hasChanged() ?? false)
               || (fWarehouse_ID?.hasChanged() ?? false)
               || (fVendor_ID?.hasChanged() ?? false)
               || (fProductCategory_ID?.hasChanged() ?? false)
               || (fAS_ID?.hasChanged() ?? false)
               || (fASI_ID?.hasChanged() ?? false)
               || checkOnlyStock.hasChanged()
               || checkAND.hasChanged();
    }

    /// <summary>Java <c>setFieldOldValues()</c>: records the outstanding changes by copying the current value to the
    /// old value on all fields.</summary>
    protected override void setFieldOldValues()
    {
        fieldValue.set_oldValue();
        fieldName.set_oldValue();
        fieldUPC.set_oldValue();
        fieldSKU.set_oldValue();
        fPriceList_ID?.set_oldValue();
        fWarehouse_ID?.set_oldValue();
        fVendor_ID?.set_oldValue();
        fProductCategory_ID?.set_oldValue();
        fAS_ID?.set_oldValue();
        fASI_ID?.set_oldValue();
        checkOnlyStock.set_oldValue();
        checkAND.set_oldValue();
    }

    /// <summary>Java <c>clearParameters()</c>: clears all fields and sets the default value in the check boxes.</summary>
    private void clearParameters()
    {
        //  Clear fields and set defaults
        fieldValue.setText("");
        fieldName.setText("");
        fieldUPC.setText("");
        fieldSKU.setText("");
        fWarehouse_ID?.setValue(null);
        fPriceList_ID?.setValue(null);
        fProductCategory_ID?.setValue(null);
        fVendor_ID?.setValue(null);
        fAS_ID?.setValue(null);
        fASI_ID?.setValue(null);
        checkOnlyStock.setSelected(false);  //  Show everything
        checkAND.setSelected(true);         //  Use AND
    }

    /// <summary>Java <c>recordSelected(int key)</c>: refreshes the subordinate tables when the selected product changed
    /// and opens the south region when a row is selected.</summary>
    protected override void recordSelected(int key)
    {
        //  Found and selected the same record or selected the first record
        if (m_M_Product_ID != key)
        {
            refresh();
        }

        p_centerSouth.setOpen(p_table.getSelectedCount() > 0);
    }

    /// <summary>Java <c>noRecordSelected()</c>: nothing is selected - clears the product id and closes the south region.</summary>
    protected override void noRecordSelected()
    {
        //  Nothing was selected, or the query is empty - close the panel
        m_M_Product_ID = 0;
        (p_centerLayout.getSouth() as Component.South)?.setOpen(false);
    }

    /// <summary>JDBC <c>ResultSet.getDouble</c> contract: a SQL NULL reads as 0.</summary>
    private static double readDouble(DbDataReader rs, int ordinal)
        => rs.IsDBNull(ordinal) ? 0d : Convert.ToDouble(rs.GetValue(ordinal), CultureInfo.InvariantCulture);

    /// <summary>Java anonymous table-model listener of the Substitute/Related tables: forwards to
    /// <see cref="InfoPanel.tableChanged"/>.</summary>
    private sealed class TableModelAdapter : WTableModelListener
    {
        private readonly InfoProductPanel panel;

        public TableModelAdapter(InfoProductPanel panel) => this.panel = panel;

        /// <summary>Java <c>tableChanged(WTableModelEvent)</c>.</summary>
        public void tableChanged(WTableModelEvent e) => panel.tableChanged(e);
    }

    /// <summary>Java anonymous warehouse-table action listener: remembers the selected warehouse row's key as
    /// <c>m_ATP_M_Warehouse_ID</c> (or the panel warehouse when there is no IDColumn).</summary>
    private sealed class WarehouseSelectionListener
    {
        private readonly InfoProductPanel panel;

        public WarehouseSelectionListener(InfoProductPanel panel) => this.panel = panel;

        /// <summary>Java <c>onEvent(Event)</c>.</summary>
        public void onEvent(object? eventArg)
        {
            _ = eventArg;
            if (panel.warehouseTbl.getRowCount() > 0)
            {
                var selectedRow = panel.warehouseTbl.getSelectedRow();
                if (selectedRow < 0)
                {
                    selectedRow = 0;
                }

                var wh_data = panel.warehouseTbl.getValueAt(selectedRow, panel.warehouseTbl.getKeyColumnIndex());

                if (wh_data is IDColumn dataColumn)
                {
                    panel.m_ATP_M_Warehouse_ID = dataColumn.GetRecord_ID() ?? 0;
                }
                else
                {
                    panel.m_ATP_M_Warehouse_ID = panel.m_M_Warehouse_ID;
                }
            }
            else
            {
                panel.m_ATP_M_Warehouse_ID = panel.m_M_Warehouse_ID;
            }
        }
    }
}
