using System.Globalization;
using System.Text;
using Adempiere.Plaf;
using Compiere.Grid.Ed;
using Compiere.Model;
using Compiere.Model.Cost;
using Compiere.Model.Documents;
using Compiere.Model.Lookup;
using Compiere.Model.Product;
using Compiere.MiniGrid;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps.Search;

/// <summary>
/// Search products and return the selection. Port of <c>org.compiere.apps.search.InfoProduct</c>.
/// </summary>
/// <remarks>
/// <para>The window is the ported <see cref="Info"/> base (a <see cref="CDialog"/>) with a criteria grid on top, the
/// result table in the middle and a collapsible detail group below it. The detail group is a <see cref="CTabbedPane"/>
/// with seven tabs: Warehouse stock, Description, Product attributes, Substitutes, Related products, ATP (available to
/// promise) and Vendors.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JDialog</c>/<c>JFrame</c> → the ported <see cref="CDialog"/> (a <see cref="Form"/>) through
/// <see cref="Info"/>; <c>setTitle</c> → <see cref="Form.Text"/>; <c>getContentPane()</c> work disappears because a WinForms
/// form <i>is</i> its content pane. Java's <c>AEnv.positionCenterWindow(Frame, Window)</c> is the ported
/// <see cref="AEnv.PositionCenterWindow"/>, which the constructor calls at the end (the same call
/// <see cref="Info.Create"/> makes after construction).</item>
/// <item><c>JPanel</c> → <see cref="CPanel"/>; <c>JLabel</c> → <see cref="CLabel"/>; <c>JTextField</c> →
/// <see cref="CTextField"/>; <c>JTextArea</c> → <see cref="CTextArea"/>; <c>JCheckBox</c> editor →
/// <see cref="VCheckBox"/>; <c>JButton</c> → <see cref="CButton"/>; <c>JScrollPane</c> →
/// <see cref="CScrollPane"/>; <c>JTabbedPane</c> → <see cref="CTabbedPane"/>; <c>JTable</c>/<c>MiniTable</c> → the ported
/// <see cref="MiniTable"/>.</item>
/// <item><c>BorderLayout</c> has no WinForms value counterpart: what Java added with <c>add(comp, BorderLayout.X)</c> is
/// added with <see cref="Control.Dock"/> (<c>NORTH</c> → <see cref="DockStyle.Top"/>, <c>CENTER</c> →
/// <see cref="DockStyle.Fill"/>); the parent keeps no layout object, exactly as Java's <c>setLayout</c> call would have.</item>
/// <item><c>p_criteriaGrid.add(field, new ALayoutConstraint(row, col))</c>: <see cref="Info"/> creates its
/// <c>p_criteriaGrid</c> as a plain <see cref="CPanel"/> and its own remarks record that Java's
/// <c>p_criteriaGrid.setLayout(new ALayout())</c> (done in <c>Info.jbInit</c>) has no port counterpart — a
/// <see cref="Control"/>'s layout engine cannot be replaced after construction. This class therefore installs the ported
/// <see cref="ALayout"/> on a <see cref="CPanel"/> that is docked to fill <c>p_criteriaGrid</c> and adds the criteria there
/// (<see cref="AddCriteria"/>): the same manager, the same <see cref="ALayoutConstraint"/> row/column values and the same
/// arrangement as Java.</item>
/// <item><c>JTabbedPane.addTab(title, new JScrollPane(table))</c> → <see cref="CTabbedPane.InsertTab"/> with the content
/// wrapped in a <see cref="CScrollPane"/> (<see cref="AddTab"/>); the views are docked to fill their scroll panes, as the
/// ported <see cref="CScrollPane"/> does not do that itself. <c>addChangeListener</c> → the pane's
/// <see cref="TabControl.SelectedIndexChanged"/> event calling <see cref="StateChanged"/>; <c>getSelectedIndex</c> →
/// <see cref="TabControl.SelectedIndex"/>.</item>
/// <item><c>ActionListener</c> → the .NET events; Java's <c>actionPerformed(ActionEvent)</c> becomes
/// <see cref="ActionPerformed"/>(command, source). A WinForms control carries no action command, so the command is passed
/// explicitly; the ported <see cref="VLookup"/> raises its action listeners with the internal <see cref="VComboBox"/>
/// (selection change) or <see cref="CTextField"/> (ENTER) as sender, which <see cref="OnLookupAction"/> maps back to Java's
/// <c>"comboBoxChanged"</c>/<c>"comboBoxEdited"</c> commands. Java's ENTER action on a text field is the field's
/// <see cref="Control.KeyDown"/> handler (<see cref="AddEnterAction"/>), the idiom the ported <c>Find</c> uses.</item>
/// <item><c>ChangeListener</c>/<c>MouseListener</c> → for the detail tables the same three mouse callbacks are subscribed
/// to <see cref="Control.MouseDown"/>/<see cref="Control.MouseUp"/>/<see cref="Control.MouseDoubleClick"/> and call the
/// inherited <see cref="Info.MousePressed"/>/<see cref="Info.MouseReleased"/>/<see cref="Info.MouseClicked"/>, as
/// <see cref="Info"/> does for its own table (Java's <c>mouseClicked</c> tests the main table, not the event source).</item>
/// <item><c>BigDecimal</c> → <see cref="decimal"/>; <c>Timestamp</c> → <see cref="DateTime"/>; <c>Integer</c> →
/// <see cref="int"/>; <c>Boolean</c> → <see cref="bool"/>; <c>StringBuffer</c> → <see cref="StringBuilder"/>;
/// <c>ArrayList&lt;T&gt;</c> → <see cref="List{T}"/>; <c>Vector&lt;Vector&lt;Object&gt;&gt;</c> → a
/// <see cref="List{T}"/> of <see cref="object"/> arrays; <c>Class&lt;?&gt;</c> → <see cref="Type"/>.</item>
/// <item><c>PreparedStatement</c>/<c>ResultSet</c> → the ported <c>DB.PrepareStatement(sql, parameters, trxName)</c> plus a
/// <see cref="System.Data.Common.DbDataReader"/> read through <see cref="JdbcRead"/> (Java's 1-based JDBC ordinals become
/// 0-based reader ordinals); <c>DB.close(rs, pstmt)</c> collapses into <c>using</c> declarations. Java's
/// <c>rs.getDate(n)</c> has no <see cref="JdbcRead"/> counterpart, so <see cref="JdbcRead.GetTimestamp"/> is read and the
/// date is formatted as Java's <c>java.sql.Date.toString()</c> does (<c>yyyy-MM-dd</c>).</item>
/// <item><c>SwingUtilities.invokeLater(Runnable)</c> → <see cref="InvokeLater"/> (<see cref="Control.BeginInvoke(Delegate)"/>
/// once the form has a handle, the action run inline before that, because no other thread can observe the form yet).</item>
/// <item><c>DefaultTableModel</c> for the ATP tab has no counterpart: the ported <see cref="MiniTable"/> is data-grid based,
/// so the header data is not kept in a model. <see cref="RefreshAtpTab"/> clears the grid's rows and columns and rebuilds
/// them from <c>m_layoutATP</c> — the same columns, classes, colour column and row values Java pushed into its model.
/// Java's <c>m_modelAtp</c> field therefore does not exist.</item>
/// <item><c>setPreferredSize(new Dimension(…))</c> → <see cref="Control.MinimumSize"/>: a WinForms preferred size is
/// read-only (the ported <c>Chat</c>/<c>PAPanel</c> document the same mapping).</item>
/// <item><c>ColorUIResource(r,g,b)</c> → <see cref="Color.FromArgb(int,int,int)"/>; <c>Icon</c> → <see cref="Image"/>
/// (this window loads no icon). <c>System.getProperty("line.separator")</c> → <see cref="Env.NL"/>.</item>
/// <item><c>Env.getContext(ctx, WindowNo, TabNo, context, onlyTab)</c>, <c>Env.TAB_INFO</c> and
/// <c>Env.getContextAsDate(ctx, WindowNo, context)</c> are ported and used directly.</item>
/// <c>isValidSQLText</c>/<c>getSQLText</c>/<c>isValidVObject</c>/<c>getAD_Window_ID</c>/<c>isResetRecordID</c>/
/// <c>isMultipleResults</c>/<c>executeQuery</c>/<c>autoQuery</c>/<c>prepareTable</c> are the ported <see cref="Info"/>
/// members (same behaviour, PascalCase names).</item>
/// <item><c>Util.cleanAmp</c> → <see cref="Util.CleanAmp"/>; <c>Util.replace</c> → <see cref="Util.Replace"/>.</item>
/// <item><b>Non-virtual members of the ported <see cref="Info"/></b> (Java could override them, the port cannot — every one
/// is adapted, none is faked): <c>actionPerformed</c> → the <c>new</c> <see cref="ActionPerformed"/> (all of this class's
/// own controls are wired to it; the confirm-panel listener <see cref="Info"/> installed itself keeps using the base
/// method, which handles the same commands) ; <c>initInfo()</c> → the <c>new</c> <see cref="InitInfo()"/> plus an override of
/// the base's virtual <see cref="InitInfo(int,string?)"/> that forwards to the four-argument form, so a reset performed by
/// the base reaches the same code Java's virtual dispatch reached; <c>getTableLayout</c>/<c>getFromClause</c>/
/// <c>getOrderClause</c> → <c>new</c> methods, with <see cref="PrepForRequery"/> overridden to re-prepare the table from
/// them (Java's <c>Info.prepForRequery</c> called the virtual getters); <c>enableButtons</c> → the <c>new</c>
/// <see cref="EnableButtons"/>, called from <see cref="RecordSelected"/> so that the PAttribute button follows the lead
/// row; <c>confirmPanel</c> is private in the port (package-private in Java), so the button is added to the panel located in
/// the dialog's control tree (<see cref="FindConfirmPanel"/>); <c>p_triggerRefresh</c>/<c>p_refreshNow</c> are private in the
/// port (package-private in Java), so this class relies on the base's own analysis of the same event, which sets the
/// refresh flag under exactly the same conditions.</item>
/// <item><b>Port gaps (nothing faked):</b> <c>VPAttribute</c> is still being ported in the editor wave, so it is named as a
/// normal type (the same policy <see cref="Info"/> documents) — the Product-Attribute-Instance criterion, its
/// <c>getAttributeWhere</c> WHERE fragment and the "text field inside a VPAttribute" action branch therefore compile only
/// together with that wave. <c>PAttributeInstance</c>, the dialog the PAttribute button opens, is not ported yet either and
/// is likewise named as a normal type. Java's <c>value != "%"</c> compares <i>references</i> (a latent defect: it is true for
/// any non-interned <c>"%"</c>); the port compares the values, which is the evident intent.</item>
/// </list>
/// </remarks>
public class InfoProduct : Info
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = 2076229793041196087L;

    /// <summary>
    /// Standard constructor (deprecated in Java): delegates to the <c>record_id</c> overload with record 0 and
    /// <c>saveResults</c> true (Java <c>InfoProduct(Frame, boolean, int, int, int, String, boolean, String)</c>).
    /// </summary>
    /// <param name="frame">parent frame.</param>
    /// <param name="modal">whether the dialog is modal.</param>
    /// <param name="windowNo">window number.</param>
    /// <param name="mWarehouseId">warehouse id (<c>M_Warehouse_ID</c>).</param>
    /// <param name="mPriceListId">price list id (<c>M_PriceList_ID</c>).</param>
    /// <param name="value">query value, or a name when enclosed in <c>@</c>.</param>
    /// <param name="multiSelection">whether multiple rows may be selected.</param>
    /// <param name="whereClause">where clause.</param>
    [Obsolete("Deprecated in Java (ADEMPIERE-72): use the overload that takes record_id and saveResults.")]
    public InfoProduct(Form? frame, bool modal, int windowNo,
        int mWarehouseId, int mPriceListId, string? value,
        bool multiSelection, string? whereClause)
        : this(frame, modal, windowNo, mWarehouseId, mPriceListId, 0, value, multiSelection, true, whereClause)
    {
    }

    /// <summary>
    /// Standard constructor (Java <c>InfoProduct(Frame, boolean, int, int, int, int, String, boolean, boolean,
    /// String)</c>): builds the criteria, prepares the table and runs the first query.
    /// </summary>
    /// <param name="frame">parent frame.</param>
    /// <param name="modal">whether the dialog is modal.</param>
    /// <param name="windowNo">window number.</param>
    /// <param name="mWarehouseId">warehouse id (<c>M_Warehouse_ID</c>).</param>
    /// <param name="mPriceListId">price list id (<c>M_PriceList_ID</c>).</param>
    /// <param name="record_id">the record id to find (0 for none).</param>
    /// <param name="value">query value, or a name when enclosed in <c>@</c>; exclusive of <paramref name="record_id"/>.</param>
    /// <param name="multiSelection">whether multiple rows may be selected.</param>
    /// <param name="saveResults">whether the selection is saved (false for info only).</param>
    /// <param name="whereClause">where clause.</param>
    public InfoProduct(Form? frame, bool modal, int windowNo,
        int mWarehouseId, int mPriceListId, int record_id, string? value,
        bool multiSelection, bool saveResults, string? whereClause)
        : base(frame, modal, windowNo, "p", "M_Product_ID", multiSelection, saveResults, whereClause)
    {
        log.Info(value + ", Wh=" + mWarehouseId + ", PL=" + mPriceListId + ", WHERE=" + whereClause);
        Text = Compiere.Util.Util.CleanAmp(Msg.GetMsg(Env.GetCtx(), "InfoProduct")) ?? string.Empty;
        m_M_Warehouse_ID = mWarehouseId;
        m_M_PriceList_ID = mPriceListId;
        //
        //  Modify the where clause to fit the column info definitions
        var where = new StringBuilder();
        where.Append("p.IsActive='Y'");
        if (!string.IsNullOrEmpty(whereClause))
        {
            //  replace the fully qualified name with the alias
            where.Append(" AND ").Append(Compiere.Util.Util.Replace(whereClause, "M_Product.", "p.") ?? string.Empty);
        }

        SetWhereClause(where.ToString());
        //
        StatInit();
        InitInfo(record_id, value, mWarehouseId, mPriceListId);

        //  To get the focus after the table update
        m_heldLastFocus = fieldValue;

        //  AutoQuery. Java's second test compares the "%" literal by reference; the port compares the value (see the
        //  type remarks).
        if (AutoQuery() || record_id != 0
            || (!string.IsNullOrEmpty(value) && !string.Equals(value, "%", StringComparison.Ordinal)))
        {
            ExecuteQuery();
        }

        p_loadedOK = true;

        AEnv.PositionCenterWindow(frame, this);
    }   //  InfoProduct

    /// <summary>The main layout (Java <c>static Info_Column[] s_Layout = null</c>); built by
    /// <see cref="GetTableLayout"/>.</summary>
    private static Info_Column[]? s_Layout;

    /// <summary>Index of the PAttribute column in <see cref="s_Layout"/> (Java <c>static int INDEX_PATTRIBUTE</c>).</summary>
    private static int s_indexPAttribute;

    /// <summary>The record id to find (Java <c>fieldID</c>).</summary>
    private int fieldID;

    /// <summary>The "Value" label (Java <c>labelValue</c>).</summary>
    private readonly CLabel labelValue = new();

    /// <summary>The "Value" criterion (Java <c>fieldValue</c>).</summary>
    private readonly CTextField fieldValue = new(10);

    /// <summary>The "Name" label (Java <c>labelName</c>).</summary>
    private readonly CLabel labelName = new();

    /// <summary>The "Name" criterion (Java <c>fieldName</c>).</summary>
    private readonly CTextField fieldName = new(10);

    /// <summary>The "UPC" label (Java <c>labelUPC</c>).</summary>
    private readonly CLabel labelUPC = new();

    /// <summary>The "UPC" criterion (Java <c>fieldUPC</c>).</summary>
    private readonly CTextField fieldUPC = new(10);

    /// <summary>The "SKU" label (Java <c>labelSKU</c>).</summary>
    private readonly CLabel labelSKU = new();

    /// <summary>The "SKU" criterion (Java <c>fieldSKU</c>).</summary>
    private readonly CTextField fieldSKU = new(10);

    /// <summary>The price-list-version label (Java <c>labelPriceList</c>).</summary>
    private readonly CLabel labelPriceList = new();

    /// <summary>The price-list-version lookup (Java <c>fPriceList_ID</c>); created in <see cref="StatInit"/>.</summary>
    private VLookup fPriceList_ID = null!;

    /// <summary>The warehouse label (Java <c>labelWarehouse</c>).</summary>
    private readonly CLabel labelWarehouse = new();

    /// <summary>The warehouse lookup (Java <c>fWarehouse_ID</c>); created in <see cref="StatInit"/>.</summary>
    private VLookup fWarehouse_ID = null!;

    /// <summary>The vendor label (Java <c>labelVendor</c>).</summary>
    private readonly CLabel labelVendor = new();

    /// <summary>The vendor lookup (Java <c>fVendor_ID</c>); created in <see cref="StatInit"/>.</summary>
    private VLookup fVendor_ID = null!;

    /// <summary>The "only stock" check box (Java <c>checkOnlyStock</c>).</summary>
    private readonly VCheckBox checkOnlyStock = new();

    /// <summary>The "show detail" check box of the ATP tab (Java <c>checkShowDetail</c>).</summary>
    private readonly VCheckBox checkShowDetail = new();

    /// <summary>The product-category label (Java <c>labelProductCategory</c>).</summary>
    private readonly CLabel labelProductCategory = new();

    /// <summary>The product-category lookup (Java <c>fProductCategory_ID</c>); created in <see cref="StatInit"/>.</summary>
    private VLookup fProductCategory_ID = null!;

    /// <summary>The attribute-set label (Java <c>labelAS</c>, @Trifon).</summary>
    private readonly CLabel labelAS = new();

    /// <summary>The attribute-set lookup (Java <c>fAS_ID</c>, @Trifon); created in <see cref="StatInit"/>.</summary>
    private VLookup fAS_ID = null!;

    /// <summary>The attribute-set-instance label (Java <c>labelASI</c>).</summary>
    private readonly CLabel labelASI = new();

    /// <summary>The attribute-set-instance lookup (Java <c>fASI_ID</c>); created in <see cref="StatInit"/>.</summary>
    private VPAttribute fASI_ID = null!;

    /// <summary>The "search AND" check box (Java <c>checkAND</c>).</summary>
    private readonly VCheckBox checkAND = new();

    /// <summary>The tooltip provider of the criteria check boxes (a WinForms control has no tooltip of its own; the ported
    /// <see cref="VCheckBox"/> keeps the Java tooltip text, which is shown through this provider — the same idiom
    /// <see cref="Info"/> uses for its auto-query check box).</summary>
    private readonly ToolTip m_criteriaToolTip = new();

    /// <summary>The "AND" criteria layout of <c>p_criteriaGrid</c> (see the type remarks).</summary>
    private ALayout m_criteriaLayout = null!;

    /// <summary>The panel that carries the criteria layout (docked to fill <c>p_criteriaGrid</c>; see the type
    /// remarks).</summary>
    private CPanel m_criteriaPanel = null!;

    //  Begin - fer_luck @ centuryon

    /// <summary>The description text area of the Description tab (Java <c>fieldDescription</c>).</summary>
    private readonly CTextArea fieldDescription = new();

    /// <summary>The product-attribute text area of the ProductAttribute tab (Java <c>fieldPAttributes</c>).</summary>
    private readonly CTextArea fieldPAttributes = new();

    /// <summary>The panel that hosts the detail tabs (Java <c>tablePanel</c>).</summary>
    private readonly CPanel tablePanel = new();

    /// <summary>The warehouse-stock table of the Warehouse tab (Java <c>warehouseTbl</c>).</summary>
    private readonly MiniTable warehouseTbl = new();

    /// <summary>The warehouse-stock SQL (Java <c>m_sqlWarehouse</c>).</summary>
    private string m_sqlWarehouse = "";

    /// <summary>The substitute-products table (Java <c>substituteTbl</c>).</summary>
    private readonly MiniTable substituteTbl = new();

    /// <summary>The substitute-products SQL (Java <c>m_sqlSubstitute</c>).</summary>
    private string m_sqlSubstitute = "";

    /// <summary>The related-products table (Java <c>relatedTbl</c>).</summary>
    private readonly MiniTable relatedTbl = new();

    /// <summary>The related-products SQL (Java <c>m_sqlRelated</c>).</summary>
    private string m_sqlRelated = "";

    /// <summary>The vendor table (Java <c>vendorTbl</c>).</summary>
    private readonly MiniTable vendorTbl = new();

    /// <summary>The vendor SQL (Java <c>m_sqlVendor</c>).</summary>
    private string m_sqlVendor = "";

    /// <summary>The detail tabbed pane (Java <c>jTab</c>).</summary>
    private readonly CTabbedPane jTab = new();

    /// <summary>The ATP layout (Java <c>m_layoutATP</c>).</summary>
    private Info_Column[]? m_layoutATP;

    /// <summary>The ATP table (Java <c>m_tableAtp</c>); created by <see cref="InitAtpTab"/>.</summary>
    private MiniTable? m_tableAtp;

    /// <summary>The product of the lead row the detail tabs were loaded for (Java <c>m_M_Product_ID</c>).</summary>
    private int m_M_Product_ID;

    /// <summary>The warehouse passed in / shown (Java <c>m_M_Warehouse_ID</c>).</summary>
    private int m_M_Warehouse_ID;

    /// <summary>The price list passed in (Java <c>m_M_PriceList_ID</c>).</summary>
    private int m_M_PriceList_ID;

    //  End - fer_luck @ centuryon

    /// <summary>The Product-Attribute-Instance button (Java <c>m_PAttributeButton</c>), or <see langword="null"/> before
    /// <see cref="StatInit"/>.</summary>
    private CButton? m_PAttributeButton;

    /// <summary>The attribute-set-instance id of the selection, or -1 when not selected (Java
    /// <c>m_M_AttributeSetInstance_ID</c>).</summary>
    private int m_M_AttributeSetInstance_ID = -1;

    /// <summary>The locator id of the selection (Java <c>m_M_Locator_ID</c>).</summary>
    private int m_M_Locator_ID;

    /// <summary>
    /// Static setup: adds the criteria fields and builds the detail tabs (Java <c>statInit</c>).
    /// </summary>
    private void StatInit()
    {
        labelValue.Text = Msg.GetMsg(Env.GetCtx(), "Value");
        fieldValue.BackColor = AdempierePLAF.GetInfoBackground();
        AddEnterAction(fieldValue);

        labelName.Text = Msg.GetMsg(Env.GetCtx(), "Name");
        fieldName.BackColor = AdempierePLAF.GetInfoBackground();
        AddEnterAction(fieldName);

        labelUPC.Text = Msg.Translate(Env.GetCtx(), "UPC");
        fieldUPC.BackColor = AdempierePLAF.GetInfoBackground();
        AddEnterAction(fieldUPC);

        labelSKU.Text = Msg.Translate(Env.GetCtx(), "SKU");
        fieldSKU.BackColor = AdempierePLAF.GetInfoBackground();
        AddEnterAction(fieldSKU);

        labelWarehouse.Text = Msg.GetMsg(Env.GetCtx(), "Warehouse");
        fWarehouse_ID = new VLookup("M_Warehouse_ID", false, false, true,
            MLookupFactory.Get(Env.GetCtx(), p_WindowNo, 0,
                MColumn.GetColumn_ID(MWarehouse.Table_Name, MWarehouse.COLUMNNAME_M_Warehouse_ID),
                DisplayType.TableDir));
        fWarehouse_ID.SetBackground(AdempierePLAF.GetInfoBackground());
        fWarehouse_ID.AddActionListener(OnLookupAction);

        checkOnlyStock.Text = Msg.GetMsg(Env.GetCtx(), "OnlyStock");
        checkOnlyStock.SetName("OnlyStock");
        m_criteriaToolTip.SetToolTip(checkOnlyStock, Msg.GetMsg(Env.GetCtx(), "OnlyStockTip"));
        checkOnlyStock.Checked = false;     //  Info may open when searching for non-stock as well
        checkOnlyStock.Click += (_, _) => ActionPerformed(string.Empty, checkOnlyStock);

        checkShowDetail.Text = Msg.GetMsg(Env.GetCtx(), "ShowDetail");
        checkShowDetail.SetName("ShowDetail");
        m_criteriaToolTip.SetToolTip(checkShowDetail, Msg.GetMsg(Env.GetCtx(), "ShowAttributeDetails"));
        checkShowDetail.Checked = false;
        checkShowDetail.Enabled = false;
        checkShowDetail.Click += (_, _) => ActionPerformed(string.Empty, checkShowDetail);

        checkAND.Text = Msg.GetMsg(Env.GetCtx(), "SearchAND");
        checkAND.SetName("SearchAND");
        m_criteriaToolTip.SetToolTip(checkAND, Msg.GetMsg(Env.GetCtx(), "SearchANDInfo"));
        checkAND.Checked = true;
        checkAND.Click += (_, _) => ActionPerformed(string.Empty, checkAND);

        labelPriceList.Text = Msg.GetMsg(Env.GetCtx(), "PriceListVersion");
        fPriceList_ID = new VLookup("M_PriceList_Version_ID", false, false, true,
            MLookupFactory.Get(Env.GetCtx(), p_WindowNo, 0,
                MColumn.GetColumn_ID(MPriceListVersion.Table_Name, MPriceListVersion.COLUMNNAME_M_PriceList_Version_ID),
                DisplayType.TableDir));
        fPriceList_ID.SetBackground(AdempierePLAF.GetInfoBackground());
        fPriceList_ID.AddActionListener(OnLookupAction);

        labelProductCategory.Text = Msg.Translate(Env.GetCtx(), "M_Product_Category_ID");
        fProductCategory_ID = new VLookup("M_Product_Category_ID", false, false, true,
            MLookupFactory.Get(Env.GetCtx(), p_WindowNo, 0,
                MColumn.GetColumn_ID(MProductCategory.Table_Name, MProductCategory.COLUMNNAME_M_Product_Category_ID),
                DisplayType.TableDir));
        fProductCategory_ID.SetBackground(AdempierePLAF.GetInfoBackground());
        fProductCategory_ID.AddActionListener(OnLookupAction);

        //  @Trifon
        labelAS.Text = Msg.Translate(Env.GetCtx(), "M_AttributeSet_ID");
        fAS_ID = new VLookup("M_AttributeSet_ID", false, false, true,
            MLookupFactory.Get(Env.GetCtx(), p_WindowNo, 0,
                MColumn.GetColumn_ID(MAttributeSet.Table_Name, MAttributeSet.COLUMNNAME_M_AttributeSet_ID),
                DisplayType.TableDir));
        fAS_ID.SetBackground(AdempierePLAF.GetInfoBackground());
        fAS_ID.AddActionListener(OnLookupAction);
        //
        labelASI.Text = Msg.Translate(Env.GetCtx(), "M_AttributeSetInstance_ID");
        var mpaLookup = new MPAttributeLookup(Env.GetCtx(), p_WindowNo);
        fASI_ID = new VPAttribute((GridTab?)null, false, false, true, p_WindowNo, mpaLookup, true);
        fASI_ID.SetBackground(AdempierePLAF.GetInfoBackground());
        fASI_ID.AddActionListener((sender, _) => ActionPerformed(string.Empty, sender as Control));

        labelVendor.Text = Msg.Translate(Env.GetCtx(), "Vendor");
        fVendor_ID = new VLookup("C_BPartner_ID", false, false, true,
            MLookupFactory.Get(Env.GetCtx(), p_WindowNo, 0,
                MColumn.GetColumn_ID(MProductPO.Table_Name, MProductPO.COLUMNNAME_C_BPartner_ID),
                DisplayType.Search));
        fVendor_ID.SetBackground(AdempierePLAF.GetInfoBackground());
        fVendor_ID.AddActionListener(OnLookupAction);
        fVendor_ID.SetIsSOTrx(true, false);     //  Override the isSOTrx context, Vendors only

        //  Setup the Grid (Java: p_criteriaGrid.setLayout(new ALayout()) — see the type remarks)
        m_criteriaLayout = new ALayout();
        m_criteriaPanel = new CPanel(m_criteriaLayout);
        p_criteriaGrid.Controls.Add(m_criteriaPanel);
        m_criteriaPanel.Dock = DockStyle.Fill;
        //  Line 1
        AddCriteria(labelValue, new ALayoutConstraint(0, 0));
        AddCriteria(fieldValue, null);
        AddCriteria(labelWarehouse, null);
        AddCriteria(fWarehouse_ID, null);
        AddCriteria(checkOnlyStock, new ALayoutConstraint(0, 5));
        //  Line 2
        AddCriteria(labelName, new ALayoutConstraint(1, 0));
        AddCriteria(fieldName, null);
        AddCriteria(labelPriceList, null);
        AddCriteria(fPriceList_ID, null);
        AddCriteria(labelAS, null);             //  @Trifon
        AddCriteria(fAS_ID, null);              //  @Trifon
        //  Line 3
        AddCriteria(labelUPC, new ALayoutConstraint(2, 0));
        AddCriteria(fieldUPC, null);
        AddCriteria(labelProductCategory, null);
        AddCriteria(fProductCategory_ID, null);
        AddCriteria(labelASI, null);
        AddCriteria(fASI_ID, null);
        //  Line 4
        AddCriteria(labelSKU, new ALayoutConstraint(3, 0));
        AddCriteria(fieldSKU, null);
        AddCriteria(labelVendor, null);
        AddCriteria(fVendor_ID, null);
        AddCriteria(checkAND, new ALayoutConstraint(3, 5));

        //  Product Attribute Instance
        var pAttributeButton = ConfirmPanel.CreatePAttributeButton(false);
        m_PAttributeButton = pAttributeButton;
        FindConfirmPanel()?.AddComponent(pAttributeButton);
        pAttributeButton.Click += (_, _) => ActionPerformed(ConfirmPanel.A_PATTRIBUTE, pAttributeButton);
        pAttributeButton.Enabled = false;

        //  Begin - fer_luck @ centuryon
        //  add the detail task pane
        fieldDescription.BackColor = AdempierePLAF.GetInfoBackground();
        fieldDescription.SetEditable(false);
        fieldDescription.MinimumSize = new Size(INFO_WIDTH - 100, 100);

        fieldPAttributes.BackColor = AdempierePLAF.GetInfoBackground();
        fieldPAttributes.SetEditable(false);
        fieldPAttributes.MinimumSize = new Size(INFO_WIDTH - 100, 100);

        var s_layoutWarehouse = new ColumnInfo[]
        {
            new(" ", "M_Warehouse_ID", typeof(IDColumn)),
            new(Msg.Translate(Env.GetCtx(), "WarehouseName"), "WarehouseName", typeof(string)),
            new(Msg.Translate(Env.GetCtx(), "QtyAvailable"), "sum(QtyAvailable)", typeof(double), true, true, null),
            new(Msg.Translate(Env.GetCtx(), "QtyOnHand"), "sum(QtyOnHand)", typeof(double)),
            new(Msg.Translate(Env.GetCtx(), "QtyReserved"), "sum(QtyReserved)", typeof(double)),
            new(Msg.Translate(Env.GetCtx(), "QtyOrdered"), "sum(QtyOrdered)", typeof(double)),
        };
        //  From Clause
        var s_sqlFrom = " M_PRODUCT_STOCK_V ";
        //  Where Clause
        var s_sqlWhere = "(QtyOnHand <> 0 OR QtyAvailable <> 0 OR QtyReserved <> 0 OR QtyOrdered <> 0) AND M_Product_ID = ?";

        m_sqlWarehouse = warehouseTbl.PrepareTable(s_layoutWarehouse, s_sqlFrom, s_sqlWhere, false, "M_PRODUCT_STOCK_V") ?? "";
        m_sqlWarehouse += " Group By M_Warehouse_ID, WarehouseName ";
        m_sqlWarehouse += " Order By sum(QtyOnHand) DESC, WarehouseName ";
        warehouseTbl.SetMultiSelection(false);
        AddInfoMouseListener(warehouseTbl);
        warehouseTbl.SetShowTotals(true);
        warehouseTbl.AutoSize();

        var s_layoutSubstitute = new ColumnInfo[]
        {
            new(Msg.Translate(Env.GetCtx(), "Warehouse"), "orgname", typeof(string)),
            new(Msg.Translate(Env.GetCtx(), "Description"), "description", typeof(string)),
            new(Msg.Translate(Env.GetCtx(), "Value"), "value", typeof(string)),
            new(Msg.Translate(Env.GetCtx(), "Name"), "Name", typeof(string)),
            new(Msg.Translate(Env.GetCtx(), "QtyAvailable"), "QtyAvailable", typeof(double), true, true, null),
            new(Msg.Translate(Env.GetCtx(), "QtyOnHand"), "QtyOnHand", typeof(double)),
            new(Msg.Translate(Env.GetCtx(), "QtyReserved"), "QtyReserved", typeof(double)),
            new(Msg.Translate(Env.GetCtx(), "PriceStd"), "PriceStd", typeof(double)),
        };
        s_sqlFrom = "M_PRODUCT_SUBSTITUTERELATED_V";
        s_sqlWhere = "M_Product_ID = ? AND M_PriceList_Version_ID = ? and RowType = 'S'";
        m_sqlSubstitute = substituteTbl.PrepareTable(s_layoutSubstitute, s_sqlFrom, s_sqlWhere, false,
            "M_PRODUCT_SUBSTITUTERELATED_V") ?? "";
        substituteTbl.SetMultiSelection(false);
        AddInfoMouseListener(substituteTbl);
        substituteTbl.SetShowTotals(false);
        substituteTbl.AutoSize();

        var s_layoutRelated = new ColumnInfo[]
        {
            new(Msg.Translate(Env.GetCtx(), "Warehouse"), "orgname", typeof(string)),
            new(Msg.Translate(Env.GetCtx(), "Description"), "description", typeof(string)),
            new(Msg.Translate(Env.GetCtx(), "Value"), "value", typeof(string)),
            new(Msg.Translate(Env.GetCtx(), "Name"), "Name", typeof(string)),
            new(Msg.Translate(Env.GetCtx(), "QtyAvailable"), "QtyAvailable", typeof(double), true, true, null),
            new(Msg.Translate(Env.GetCtx(), "QtyOnHand"), "QtyOnHand", typeof(double)),
            new(Msg.Translate(Env.GetCtx(), "QtyReserved"), "QtyReserved", typeof(double)),
            new(Msg.Translate(Env.GetCtx(), "PriceStd"), "PriceStd", typeof(double)),
        };
        s_sqlFrom = "M_PRODUCT_SUBSTITUTERELATED_V";
        s_sqlWhere = "M_Product_ID = ? AND M_PriceList_Version_ID = ? and RowType = 'R'";
        m_sqlRelated = relatedTbl.PrepareTable(s_layoutRelated, s_sqlFrom, s_sqlWhere, false,
            "M_PRODUCT_SUBSTITUTERELATED_V") ?? "";
        relatedTbl.SetMultiSelection(false);
        AddInfoMouseListener(relatedTbl);
        relatedTbl.SetShowTotals(false);
        relatedTbl.AutoSize();

        //  Available to Promise Tab
        InitAtpTab();
        var atpTable = m_tableAtp!;
        atpTable.SetMultiSelection(false);

        //  Vendor tab
        var s_layoutVendor = new ColumnInfo[]
        {
            new(Msg.Translate(Env.GetCtx(), "Vendor"),
                "(SELECT bp.Name FROM C_BPartner bp WHERE bp.C_BPartner_ID = M_PRODUCT_PO.C_BPartner_ID)", typeof(string)),
            new(Msg.Translate(Env.GetCtx(), "IsCurrentVendor"), "IsCurrentVendor", typeof(bool)),
            new(Msg.Translate(Env.GetCtx(), "C_UOM_ID"),
                "(SELECT Name FROM C_UOM WHERE C_UOM_ID = M_PRODUCT_PO.C_UOM_ID)", typeof(string)),
            new(Msg.Translate(Env.GetCtx(), "C_Currency_ID"),
                "(SELECT iso_code FROM C_Currency WHERE C_Currency_ID = M_PRODUCT_PO.C_Currency_ID)", typeof(string)),
            new(Msg.Translate(Env.GetCtx(), "PriceList"), "PriceList", typeof(double)),
            new(Msg.Translate(Env.GetCtx(), "PricePO"), "PricePO", typeof(double)),
            new(Msg.Translate(Env.GetCtx(), "VendorProductNo"), "VendorProductNo", typeof(string)),
            new(Msg.Translate(Env.GetCtx(), "Order_Min"), "Order_Min", typeof(double)),
            new(Msg.Translate(Env.GetCtx(), "DeliveryTime_Promised"), "DeliveryTime_Promised", typeof(double)),
            new(Msg.Translate(Env.GetCtx(), "DeliveryTime_Actual"), "DeliveryTime_Actual", typeof(double)),
        };
        s_sqlFrom = "M_PRODUCT_PO";
        s_sqlWhere = "M_Product_ID = ?";
        m_sqlVendor = vendorTbl.PrepareTable(s_layoutVendor, s_sqlFrom, s_sqlWhere, false, "M_PRODUCT_PO") ?? "";
        vendorTbl.SetMultiSelection(false);
        AddInfoMouseListener(vendorTbl);
        vendorTbl.SetShowTotals(false);
        vendorTbl.AutoSize();

        AddTab(Msg.Translate(Env.GetCtx(), "Warehouse"), warehouseTbl);
        jTab.MinimumSize = new Size(INFO_WIDTH, SCREEN_HEIGHT > 600 ? 250 : 105);
        AddTab(Msg.Translate(Env.GetCtx(), "Description"), fieldDescription);
        AddTab(Msg.Translate(Env.GetCtx(), "ProductAttribute"), fieldPAttributes);
        AddTab(Msg.Translate(Env.GetCtx(), "Substitute_ID"), substituteTbl);
        AddTab(Msg.Translate(Env.GetCtx(), "RelatedProduct_ID"), relatedTbl);
        AddTab(Msg.GetMsg(Env.GetCtx(), "ATP"), atpTable);
        AddTab(Msg.Translate(Env.GetCtx(), "Vendor"), vendorTbl);
        jTab.SelectedIndexChanged += StateChanged;
        tablePanel.MinimumSize = new Size(INFO_WIDTH, SCREEN_HEIGHT > 600 ? 255 : 110);
        tablePanel.Controls.Add(jTab);
        jTab.Dock = DockStyle.Fill;

        //  Add the details to the p_detailTaskPane
        p_detailTaskPane.SetTitle(Msg.Translate(Env.GetCtx(), "WarehouseStock"));
        p_detailTaskPane.Add(tablePanel);
        tablePanel.Dock = DockStyle.Fill;
        p_detailTaskPane.Add(checkShowDetail);
        checkShowDetail.Dock = DockStyle.Top;
        p_detailTaskPane.Visible = true;
    }   //  StatInit

    //  Begin - fer_luck @ centuryon

    /// <summary>
    /// Refreshes the detail tabs for the lead row (Java <c>refresh</c>, renamed because <see cref="Control.Refresh()"/> is
    /// the WinForms repaint). Java posts the work with <c>SwingUtilities.invokeLater</c>; the port posts it with
    /// <see cref="InvokeLater"/>.
    /// </summary>
    private void RefreshDetails()
    {
        //  Invoke later to not delay events.
        InvokeLater(() =>
        {
            var priceListVersionId = 0;
            if (fPriceList_ID.GetValue() is int plv)
            {
                priceListVersionId = plv;
            }

            var table = p_table;
            if (table is null)
            {
                return;
            }

            var eol = Env.NL;
            var leadRowKey = table.GetLeadRowKey();

            if (jTab.SelectedIndex == 0 || m_M_Product_ID != leadRowKey)
            {
                m_M_Product_ID = leadRowKey;

                //  Find the ASI used by the product on the lead row
                var mp = MProduct.Get(Env.GetCtx(), m_M_Product_ID);
                m_M_AttributeSetInstance_ID = mp?.M_AttributeSetInstance_ID ?? 0;

                //  Warehouse tab
                var sql = m_sqlWarehouse;
                log.Finest(sql);
                try
                {
                    using var pstmt = DB.PrepareStatement(sql, [m_M_Product_ID], null);
                    using var rs = pstmt.ExecuteReader();
                    warehouseTbl.LoadTable(rs);
                }
                catch (Exception e)
                {
                    log.Log(LogLevel.Warning, sql, e);
                }
            }

            if (jTab.SelectedIndex == 1)
            {
                fieldDescription.SetText("");
                //  Description tab
                if (m_M_Product_ID != 0)
                {
                    var p = MProduct.Get(Env.GetCtx(), m_M_Product_ID);
                    if (p is not null && !string.IsNullOrEmpty(p.Description))
                    {
                        fieldDescription.SetText(p.Description);
                    }

                    if (p is not null && !string.IsNullOrEmpty(p.DocumentNote))
                    {
                        if (fieldDescription.GetText().Length > 0)
                        {
                            fieldDescription.SetText(fieldDescription.GetText() + eol + eol + p.DocumentNote);
                        }
                        else
                        {
                            fieldDescription.SetText(fieldDescription.GetText() + p.DocumentNote);
                        }
                    }
                }
                else
                {
                    fieldDescription.SetText("");
                }
            }

            if (jTab.SelectedIndex == 2)
            {
                fieldPAttributes.SetText("");
                var paText = new StringBuilder();

                //  Product Attributes tab
                if (m_M_Product_ID != 0)
                {
                    var p = MProduct.Get(Env.GetCtx(), m_M_Product_ID);

                    if (p is null || p.M_AttributeSet_ID == 0 || p.M_AttributeSetInstance_ID == 0)
                    {
                        //  There is no attribute set or attribute set instance associated with the product
                        return;
                    }

                    var attributeSetInstanceId = p.M_AttributeSetInstance_ID;

                    var sql = "SELECT asi.Lot, asi.SerNo, asi.GuaranteeDate,"
                        + " COALESCE(a.SerNoCharSOverwrite, '#'::CHAR(1)),"
                        + " COALESCE(a.SerNoCharEOverwrite, ''::CHAR(1)),"
                        + " COALESCE(a.LotCharSOverwrite, '«'::CHAR(1)),"
                        + " COALESCE(a.LotCharEOverwrite, '»'::CHAR(1))"
                        + " FROM M_AttributeSetInstance asi"
                        + " INNER JOIN M_AttributeSet a ON (asi.M_AttributeSet_ID=a.M_AttributeSet_ID)"
                        + " WHERE asi.M_AttributeSetInstance_ID=?";

                    log.Finest(sql);
                    try
                    {
                        using var pstmt = DB.PrepareStatement(sql, [attributeSetInstanceId], null);
                        using var rs = pstmt.ExecuteReader();
                        while (rs.Read())
                        {
                            var lot = JdbcRead.GetString(rs, 0);
                            if (!string.IsNullOrEmpty(lot))
                            {
                                paText
                                    .Append(Msg.Translate(Env.GetCtx(), "Lot")).Append(": ")
                                    .Append(JdbcRead.GetString(rs, 5)).Append(lot)
                                    .Append(JdbcRead.GetString(rs, 6)).Append(eol);
                            }

                            var serialNo = JdbcRead.GetString(rs, 1);
                            if (!string.IsNullOrEmpty(serialNo))
                            {
                                paText
                                    .Append(Msg.Translate(Env.GetCtx(), "SerialNumber")).Append(": ")
                                    .Append(JdbcRead.GetString(rs, 3)).Append(serialNo)
                                    .Append(JdbcRead.GetString(rs, 4)).Append(eol);
                            }

                            var guaranteeDate = JdbcRead.GetTimestamp(rs, 2);
                            if (guaranteeDate is not null)
                            {
                                //  Java: rs.getDate(3) — java.sql.Date.toString() is yyyy-MM-dd.
                                paText
                                    .Append(Msg.Translate(Env.GetCtx(), "GuaranteeDate")).Append(": ")
                                    .Append(guaranteeDate.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture))
                                    .Append(eol);
                            }
                        }
                    }
                    catch (Exception e)
                    {
                        log.Log(LogLevel.Warning, sql, e);
                    }

                    //  Instance Attributes - if any
                    sql = "SELECT ai.Value, a.Name"
                        + " FROM M_AttributeInstance ai"
                        + " INNER JOIN M_Attribute a ON (ai.M_Attribute_ID=a.M_Attribute_ID AND a.IsInstanceAttribute='Y')"
                        + " WHERE ai.M_AttributeSetInstance_ID=?";

                    log.Finest(sql);
                    try
                    {
                        using var pstmt = DB.PrepareStatement(sql, [attributeSetInstanceId], null);
                        using var rs = pstmt.ExecuteReader();
                        var labeled = false;
                        while (rs.Read())
                        {
                            if (!labeled)
                            {
                                paText.Append("***  ").Append(Msg.Translate(Env.GetCtx(), "InstanceAttribute"))
                                    .Append("  ***").Append(eol);
                                labeled = true;
                            }

                            paText.Append("  ").Append(JdbcRead.GetString(rs, 1)).Append(": ")
                                .Append(JdbcRead.GetString(rs, 0)).Append(eol);
                        }
                    }
                    catch (Exception e)
                    {
                        log.Log(LogLevel.Warning, sql, e);
                    }

                    //  Product attributes - if any
                    sql = "SELECT ai.Value, a.Name"
                        + " FROM M_AttributeInstance ai"
                        + " INNER JOIN M_Attribute a ON (ai.M_Attribute_ID=a.M_Attribute_ID AND a.IsInstanceAttribute='N')"
                        + " WHERE ai.M_AttributeSetInstance_ID=?";

                    log.Finest(sql);
                    try
                    {
                        using var pstmt = DB.PrepareStatement(sql, [attributeSetInstanceId], null);
                        using var rs = pstmt.ExecuteReader();
                        var labeled = false;
                        while (rs.Read())
                        {
                            if (!labeled)
                            {
                                paText.Append("***  ").Append(Msg.Translate(Env.GetCtx(), "ProductAttribute"))
                                    .Append("  ***").Append(eol);
                                labeled = true;
                            }

                            paText.Append("  ").Append(JdbcRead.GetString(rs, 1)).Append(": ")
                                .Append(JdbcRead.GetString(rs, 0)).Append(eol);
                        }
                    }
                    catch (Exception e)
                    {
                        log.Log(LogLevel.Warning, sql, e);
                    }

                    if (paText.Length > 0)
                    {
                        fieldPAttributes.SetText(paText.ToString());
                    }
                }
            }

            if (jTab.SelectedIndex == 3)
            {
                //  Substitute tab
                var sql = m_sqlSubstitute;
                log.Finest(sql);
                try
                {
                    using var pstmt = DB.PrepareStatement(sql, [m_M_Product_ID, priceListVersionId], null);
                    using var rs = pstmt.ExecuteReader();
                    substituteTbl.LoadTable(rs);
                }
                catch (Exception e)
                {
                    log.Log(LogLevel.Warning, sql, e);
                }
            }

            if (jTab.SelectedIndex == 4)
            {
                //  Related tab
                var sql = m_sqlRelated;
                log.Finest(sql);
                try
                {
                    using var pstmt = DB.PrepareStatement(sql, [m_M_Product_ID, priceListVersionId], null);
                    using var rs = pstmt.ExecuteReader();
                    relatedTbl.LoadTable(rs);
                }
                catch (Exception e)
                {
                    log.Log(LogLevel.Warning, sql, e);
                }
            }

            if (jTab.SelectedIndex == 5)
            {
                RefreshAtpTab();
            }

            if (jTab.SelectedIndex == 6)
            {
                //  Vendor tab
                var sql = m_sqlVendor;
                log.Finest(sql);
                try
                {
                    using var pstmt = DB.PrepareStatement(sql, [m_M_Product_ID], null);
                    using var rs = pstmt.ExecuteReader();
                    vendorTbl.LoadTable(rs);
                }
                catch (Exception e)
                {
                    log.Log(LogLevel.Warning, sql, e);
                }
            }
        });
    }   //  RefreshDetails

    //  End - fer_luck @ centuryon

    /// <summary>
    /// Resets the criteria panel (Java <c>protected void initInfo()</c>, an override in Java).
    /// </summary>
    /// <remarks>
    /// The ported <see cref="Info.InitInfo()"/> is not virtual, so this is a <c>new</c> method; the base's virtual
    /// two-argument <see cref="InitInfo(int,string?)"/> is overridden as well so that the reset path of the base
    /// (<c>actionPerformed</c> → <c>InitInfo()</c>) reaches the same code Java's virtual dispatch reached. See the type
    /// remarks.
    /// </remarks>
    protected new void InitInfo()
    {
        ClearParameters();
        InitInfo(0, "", m_M_Warehouse_ID, m_M_PriceList_ID);
    }

    /// <summary>
    /// Dynamic initialisation forwarded to the four-argument form with the current warehouse and price list (the port
    /// substitute for the Java dispatch described in the type remarks).
    /// </summary>
    /// <param name="record_id">the record id to find, or 0.</param>
    /// <param name="value">the query value, or <see langword="null"/>.</param>
    protected override void InitInfo(int record_id, string? value)
        => InitInfo(record_id, value, m_M_Warehouse_ID, m_M_PriceList_ID);

    /// <summary>
    /// Dynamic initialisation: sets the criteria from the record id, the value or the context, then prepares the table
    /// (Java <c>initInfo(int, String, int, int)</c>).
    /// </summary>
    /// <param name="record_id">the record id to find, or 0.</param>
    /// <param name="value">the query value, or <see langword="null"/>.</param>
    /// <param name="mWarehouseId">warehouse id.</param>
    /// <param name="mPriceListId">price list id.</param>
    private void InitInfo(int record_id, string? value, int mWarehouseId, int mPriceListId)
    {
        if (record_id != 0 && !string.IsNullOrEmpty(value))
        {
            log.Severe("Received both a record_id and a value: " + record_id + " - " + value);
        }

        //  Set values
        if (record_id != 0)     //  A record is defined
        {
            fieldID = record_id;
            fWarehouse_ID.SetValue(mWarehouseId);
            fPriceList_ID.SetValue(FindPLV(mPriceListId));
        }
        else
        {
            fieldID = 0;

            if (!string.IsNullOrEmpty(value))   //  The VLookup failed to find uniqueness across the direct access SQL fields
            {
                //  Match the query performed by the VLookup. See getDirectAccessSQL().
                if (value.StartsWith('@') && value.EndsWith('@'))
                {
                    fieldName.Text = value[1..^1];
                }
                else
                {
                    fieldValue.Text = value;
                    fieldName.Text = value;
                    fieldUPC.Text = value;
                    fieldSKU.Text = value;
                }

                //
                fWarehouse_ID.SetValue(0);
                //
                fPriceList_ID.SetValue(0);
                //
                checkAND.Checked = false;   //  Use OR
            }
            else
            {
                //  No field or value - the general case
                //  Try to find other criteria in the context
                //  M_Product_ID - only if visible
                var id = Env.GetContext(Env.GetCtx(), p_WindowNo, p_TabNo, "M_Product_ID", true);
                if (id.Length != 0 && int.TryParse(id, NumberStyles.Integer, CultureInfo.InvariantCulture, out var productId)
                    && productId > 0)
                {
                    fieldID = productId;
                }

                id = Env.GetContext(Env.GetCtx(), p_WindowNo, p_TabNo, "M_PriceList_Version_ID", true);
                if (id.Length != 0 && int.TryParse(id, NumberStyles.Integer, CultureInfo.InvariantCulture, out var plvId)
                    && plvId > 0)
                {
                    fPriceList_ID.SetValue(plvId);
                }
                else
                {
                    //  OK - make a good guess
                    fPriceList_ID.SetValue(FindPLV(mPriceListId));
                }

                //  M_Warehouse_ID - general context
                if (mWarehouseId == 0)
                {
                    id = Env.GetContext(Env.GetCtx(), "#M_Warehouse_ID");
                    if (id.Length != 0 && int.TryParse(id, NumberStyles.Integer, CultureInfo.InvariantCulture, out var whId)
                        && whId > 0)
                    {
                        fWarehouse_ID.SetValue(whId);
                    }
                    else
                    {
                        id = Env.GetContext(Env.GetCtx(), p_WindowNo, "M_Warehouse_ID");
                        if (id.Length != 0
                            && int.TryParse(id, NumberStyles.Integer, CultureInfo.InvariantCulture, out var whId2)
                            && whId2 > 0)
                        {
                            fWarehouse_ID.SetValue(whId2);
                        }
                    }
                }
                else
                {
                    fWarehouse_ID.SetValue(mWarehouseId);
                }

                id = Env.GetContext(Env.GetCtx(), p_WindowNo, p_TabNo, "C_BPartner_ID", false);
                var isSOTrx = string.Equals(Env.GetContext(Env.GetCtx(), p_WindowNo, p_TabNo, "IsSOTrx", false), "Y", StringComparison.Ordinal);
                if (id.Length != 0 && int.TryParse(id, NumberStyles.Integer, CultureInfo.InvariantCulture, out var bpId)
                    && bpId > 0 && !isSOTrx)
                {
                    fVendor_ID.SetValue(bpId);
                }
            }
        }

        //
        if (!IsValidVObject(fWarehouse_ID))
        {
            //  Disable the stock button
            checkOnlyStock.Checked = false;
            checkOnlyStock.Enabled = false;
        }
        else
        {
            checkOnlyStock.Enabled = true;
        }

        //
        PrepareTable(GetTableLayout(), GetFromClause(), GetWhereClause(), GetOrderClause());
    }   //  InitInfo

    /// <summary>
    /// Finds the price list version valid at the order/invoice/today date and updates the context (Java
    /// <c>findPLV</c>).
    /// </summary>
    /// <param name="mPriceListId">the price list id.</param>
    /// <returns>the <c>M_PriceList_Version_ID</c>, or 0.</returns>
    private int FindPLV(int mPriceListId)
    {
        DateTime? priceDate = null;
        //  Sales Order Date - This window - all tabs
        var dateStr = Env.GetContext(Env.GetCtx(), p_WindowNo, "DateOrdered");
        if (!string.IsNullOrEmpty(dateStr))
        {
            priceDate = Env.GetContextAsDate(Env.GetCtx(), p_WindowNo, "DateOrdered");
        }
        else    //  Invoice Date - This window - all tabs
        {
            dateStr = Env.GetContext(Env.GetCtx(), p_WindowNo, "DateInvoiced");
            if (!string.IsNullOrEmpty(dateStr))
            {
                priceDate = Env.GetContextAsDate(Env.GetCtx(), p_WindowNo, "DateInvoiced");
            }
        }

        //  Today
        priceDate ??= DateTime.Now;
        //
        log.Config("M_PriceList_ID=" + mPriceListId + " - " + priceDate);
        var retValue = 0;
        const string sql = "SELECT plv.M_PriceList_Version_ID, plv.ValidFrom "
            + "FROM M_PriceList pl, M_PriceList_Version plv "
            + "WHERE pl.M_PriceList_ID=plv.M_PriceList_ID"
            + " AND plv.IsActive='Y'"
            + " AND pl.M_PriceList_ID=? "                    //  1
            + "ORDER BY plv.ValidFrom DESC";
        //  find the newest one
        try
        {
            using var pstmt = DB.PrepareStatement(sql, [mPriceListId], null);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read() && retValue == 0)
            {
                var plDate = JdbcRead.GetTimestamp(rs, 1);
                if (plDate is not null && !(priceDate.Value < plDate.Value))
                {
                    retValue = JdbcRead.GetInt(rs, 0);
                }
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }

        //
        return retValue;
    }   //  FindPLV

    /// <summary>
    /// Constructs the SQL FROM clause (Java <c>getFromClause</c>).
    /// </summary>
    /// <returns>the SQL FROM clause.</returns>
    /// <remarks>The ported <see cref="Info.GetFromClause"/> is not virtual, so this method hides it; see the type
    /// remarks.</remarks>
    protected new string GetFromClause()
    {
        //  SQL From
        var s_productFrom = "M_Product p";

        if (IsValidVObject(fPriceList_ID))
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

    /// <summary>
    /// Constructs the dynamic SQL WHERE clause, including the first AND (Java <c>getSQLWhere</c>).
    /// </summary>
    /// <returns>the SQL WHERE clause.</returns>
    protected override string GetSQLWhere()
    {
        var list = new List<string>();

        //  => ID
        if (IsResetRecordID())
        {
            fieldID = 0;
        }

        if (fieldID != 0)
        {
            list.Add("p.M_Product_ID = ?");
        }

        //  Warehouse - if defined, don't include summary products
        if (fWarehouse_ID.GetValue() is int warehouseId && warehouseId != 0)
        {
            list.Add("p.IsSummary='N'");
        }

        //  Only Stock items
        if (checkOnlyStock.Checked)
        {
            list.Add("p.isStocked = ?");
        }

        //  Optional Price List Version
        if (fPriceList_ID.GetValue() is not null)
        {
            list.Add("pr.M_PriceList_Version_ID=?");
        }

        //  Optional Product Category
        if (fProductCategory_ID.GetValue() is not null)
        {
            list.Add("(p.M_Product_Category_ID=? OR p.M_Product_Category_ID IN "
                + "(SELECT PPC.M_Product_Category_ID FROM M_Product_Category ppc WHERE "
                + " ppc.M_Product_Category_Parent_ID = ?))");
        }

        //  Optional Attribute Set
        if (fAS_ID.GetValue() is not null)
        {
            list.Add("p.M_AttributeSet_ID=?");
        }

        //  Product Attribute Search
        var asiWhere = fASI_ID.GetAttributeWhere();
        if (asiWhere is not null)
        {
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
        if (IsValidSQLText(fieldValue))
        {
            list.Add("UPPER(p.Value) LIKE ?");
        }

        //  => Name
        if (IsValidSQLText(fieldName))
        {
            list.Add("UPPER(p.Name) LIKE ?");
        }

        //  => UPC
        if (IsValidSQLText(fieldUPC))
        {
            list.Add("UPPER(p.UPC) LIKE ?");
        }

        //  => SKU
        if (IsValidSQLText(fieldSKU))
        {
            list.Add("UPPER(p.SKU) LIKE ?");
        }

        //  => Vendor
        if (fVendor_ID.GetValue() is not null)
        {
            list.Add("ppo.C_BPartner_ID=?");
        }

        var sql = new StringBuilder();
        var size = list.Count;
        //  Just one
        if (size == 1)
        {
            sql.Append(" AND ").Append(list[0]);
        }
        else if (size > 1)
        {
            var and = checkAND.Checked;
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
    }   //  GetSQLWhere

    /// <summary>
    /// Returns the positional parameters of <see cref="GetSQLWhere"/>, in the Java binding order (Java
    /// <c>setParameters(PreparedStatement, boolean)</c>; see the type remarks for the mapping).
    /// </summary>
    /// <param name="forCount">whether the values are for the count statement.</param>
    /// <returns>the positional parameter list.</returns>
    protected override IReadOnlyList<object?> SetParameters(bool forCount)
    {
        var parameters = new List<object?>();

        //  => Warehouse
        var warehouseId = fWarehouse_ID.GetValue() is int warehouse ? warehouse : 0;
        if (!forCount)  //  parameters in select
        {
            var layout = p_layout;
            if (layout is not null)
            {
                for (var i = 0; i < layout.Length; i++)
                {
                    if ((layout[i].GetColSQL() ?? "").IndexOf('?', StringComparison.Ordinal) != -1)
                    {
                        parameters.Add(warehouseId);
                    }
                }
            }
        }

        log.Fine("M_Warehouse_ID=" + warehouseId + " (" + parameters.Count + "*)");

        //  => ID
        if (fieldID != 0)
        {
            parameters.Add(fieldID);
            log.Fine("Record ID: " + fieldID);
        }

        //  => Only Stocked
        if (checkOnlyStock.Checked)
        {
            parameters.Add("Y");
            log.Fine("Only Stocked: Y");
        }

        //  => PriceList
        if (fPriceList_ID.GetValue() is int priceListVersionId)
        {
            parameters.Add(priceListVersionId);
            log.Fine("M_PriceList_Version_ID=" + priceListVersionId);
        }

        //  => Product Category
        if (fProductCategory_ID.GetValue() is int categoryId)
        {
            parameters.Add(categoryId);
            parameters.Add(categoryId);     //  Done twice - see GetSQLWhere
            log.Fine("M_Product_Category_ID=" + categoryId);
        }

        //  => Attribute Set - @Trifon
        if (fAS_ID.GetValue() is int attributeSetId)
        {
            parameters.Add(attributeSetId);
            log.Fine("M_AttributeSet_ID=" + attributeSetId);
        }

        //  => AttributeSetInstance where clause: no parameter needs to be added
        _ = fASI_ID.GetAttributeWhere();

        //  => Value
        if (IsValidSQLText(fieldValue))
        {
            parameters.Add(GetSQLText(fieldValue));
        }

        //  => Name
        if (IsValidSQLText(fieldName))
        {
            parameters.Add(GetSQLText(fieldName));
        }

        //  => UPC
        if (IsValidSQLText(fieldUPC))
        {
            parameters.Add(GetSQLText(fieldUPC));
        }

        //  => SKU
        if (IsValidSQLText(fieldSKU))
        {
            parameters.Add(GetSQLText(fieldSKU));
        }

        //  => Vendor
        if (fVendor_ID.GetValue() is int vendorId)
        {
            parameters.Add(vendorId);
            log.Fine("fVendor_ID=" + vendorId);
        }

        return parameters;
    }   //  SetParameters

    /// <summary>
    /// A record was selected: refresh the detail tabs and expand them (Java <c>recordSelected</c>).
    /// </summary>
    /// <param name="key">the key of the selected record.</param>
    protected override void RecordSelected(int key)
    {
        //  Found and selected the same record or selected the first record
        if (m_M_Product_ID != key)
        {
            RefreshDetails();
        }

        p_detailTaskPane.SetCollapsed(false);

        //  Java's enableButtons override is reached through virtual dispatch from Info's selection handling; the ported
        //  Info.EnableButtons is not virtual, so it is called here (see the type remarks).
        EnableButtons();
    }

    /// <summary>
    /// No record was selected: collapse the detail tabs (Java <c>noRecordSelected</c>).
    /// </summary>
    protected override void NoRecordSelected()
    {
        //  Nothing was selected, or the query is empty - close the panel
        m_M_Product_ID = 0;
        p_detailTaskPane.SetCollapsed(true);
    }

    /// <summary>
    /// Action listener (Java <c>actionPerformed(ActionEvent)</c>): handles the Product-Attribute button and the
    /// criteria fields, then passes the event to <see cref="Info"/>.
    /// </summary>
    /// <param name="actionCommand">the action command.</param>
    /// <param name="source">the control that raised the action, or <see langword="null"/>.</param>
    /// <remarks>The ported <see cref="Info.ActionPerformed"/> is not virtual, so this method hides it and every control of
    /// this class is wired to it; the confirm-panel listener installed by <see cref="Info"/> keeps the base method. See the
    /// type remarks.</remarks>
    public new void ActionPerformed(string actionCommand, Control? source)
    {
        //  Handle actions if possible or pass the event to the parent class
        if (!p_loadedOK)
        {
            return;
        }

        var cmd = actionCommand;

        if (source is not null)
        {
            if (cmd.Equals(ConfirmPanel.A_PATTRIBUTE, StringComparison.Ordinal))
            {
                //  First, if the lead row is not selected, select it. It could just be highlighted
                //  but leaving it unselected will prevent saving the state in multi-selection
                //  when the attribute window is closed.
                var productTable = p_table;
                if (productTable is not null && productTable.IsMultiSelection())
                {
                    var leadRow = productTable.CurrentRow?.Index ?? -1;
                    productTable.SetRowChecked(leadRow, true);
                }

                var mp = MProduct.Get(Env.GetCtx(), m_M_Product_ID);
                //  Set the title and parameters for the PattributeInstance window
                var title = "";
                var whId = 0;
                if (IsValidVObject(fWarehouse_ID))
                {
                    title = fWarehouse_ID.GetDisplay() + " - " + (mp?.Name ?? "");
                    whId = fWarehouse_ID.GetValue() is int warehouseId ? warehouseId : 0;
                }

                //  Get the business partner from the context - it may be different than the Vendor
                var bpId = 0;
        var s_bp_id = Env.GetContext(Env.GetCtx(), p_WindowNo, p_TabNo, "C_BPartner_ID", false);
                if (s_bp_id.Length != 0
                    && int.TryParse(s_bp_id, NumberStyles.Integer, CultureInfo.InvariantCulture, out var contextBpId)
                    && contextBpId > 0)
                {
                    bpId = contextBpId;
                }

                //  Display the window
                var pai = new PAttributeInstance(this, title, whId, 0, p_table?.GetLeadRowKey() ?? 0, bpId);

                if (!pai.WasCancelled())
                {
                    //  Get the results and update the fASI criteria field
                    m_M_AttributeSetInstance_ID = pai.GetM_AttributeSetInstance_ID();
                    m_M_Locator_ID = pai.GetM_Locator_ID();
                    fASI_ID.SetValue(m_M_AttributeSetInstance_ID > 0 ? m_M_AttributeSetInstance_ID : 0);
                }

                //  Saving here is confusing with multi-selection. The Product Attribute button shouldn't be enabled
                //  if multiple records are selected. Also, don't close the info window if the
                //  pai window was cancelled or nothing was selected. Assume the user was just
                //  looking around.
                if (p_saveResults && m_M_AttributeSetInstance_ID != -1 && !pai.WasCancelled())
                {
                    //  If the results are saved, we can save now - an ASI is product specific
                    DisposeDialog(p_saveResults);
                    return;
                }

                return;
            }

            if (source is VComboBox)
            {
                if (((VComboBox)source).Parent is VLookup vl)
                {
                    //  Works for VLookups using DisplayType.TableDir
                    m_heldLastFocus = vl;

                    if (cmd.Equals("comboBoxEdited", StringComparison.Ordinal))
                    {
                        if (!vl.HasChanged() && !HasOutstandingChanges())
                        {
                            _ = vl.Focus();
                            return;
                        }

                        //  Java also sets the package-private p_triggerRefresh here; the ported Info keeps it private and
                        //  its own analysis of this event sets it under the same condition (see the type remarks).

                        //  perform field-specific changes
                        if (ReferenceEquals(vl, fWarehouse_ID))
                        {
                            if (!IsValidVObject(fWarehouse_ID))
                            {
                                //  Disable the stock button
                                checkOnlyStock.Checked = false;
                                checkOnlyStock.Enabled = false;
                            }
                            else
                            {
                                checkOnlyStock.Enabled = true;
                            }
                        }
                    }
                }
            }
            else if (source is CTextField textField)
            {
                if (textField.Parent is VPAttribute vpa)
                {
                    m_heldLastFocus = fieldValue;   //  The VPAttribute field can't hold the focus effectively

                    if (vpa.HasChanged())
                    {
                        //  Java sets the package-private p_triggerRefresh here; the ported Info keeps that flag private and
                        //  its own analysis of this event sets it under the same condition (see the type remarks).
                    }
                }
            }
            else if (source is VCheckBox checkBox)
            {
                //  Check box changes generally always cause a refresh; capture changes that don't
                //  ShowDetail check box
                if (checkBox.Name.Equals("ShowDetail", StringComparison.Ordinal))
                {
                    //  Refresh only the ATP tab
                    RefreshAtpTab();
                    return;
                }
            }
        }   //  source is not null

        base.ActionPerformed(actionCommand, source);    //  Let the info class decide what to do.
    }   //  ActionPerformed

    /// <summary>
    /// Determines whether the control causes dynamic changes in the table layout (Java <c>columnIsDynamic</c>).
    /// </summary>
    /// <param name="o">the control that changed.</param>
    /// <returns><see langword="true"/> when changes result.</returns>
    protected override bool ColumnIsDynamic(object? o)
    {
        //  List of search fields that cause changes to the table layout. See GetTableLayout().
        return ReferenceEquals(o, fPriceList_ID)
               || ReferenceEquals(o, fProductCategory_ID)
               || ReferenceEquals(o, fWarehouse_ID);
    }

    /// <summary>
    /// Enables the PAttribute button when the lead row (and only that row) carries attribute instances, then enables the
    /// confirm buttons (Java <c>enableButtons</c>).
    /// </summary>
    /// <remarks>The ported <see cref="Info.EnableButtons"/> is not virtual, so this is a <c>new</c> method; it is called
    /// from <see cref="RecordSelected"/> (see the type remarks).</remarks>
    protected new void EnableButtons()
    {
        var pAttributeButton = m_PAttributeButton;
        if (pAttributeButton is not null)
        {
            var table = p_table;
            if (table is null)
            {
                return;
            }

            var row = table.CurrentRow?.Index ?? -1;
            var rows = table.GetRowCount();
            if (table.GetShowTotals())
            {
                rows -= 1;
            }

            if (row < 0 || row > rows)
            {
                base.EnableButtons();
                return;
            }

            var enabled = false;

            //  Check the lead row - if it has no attribute instances, no button
            try
            {
                var value = table.GetValueAt(row, table.ConvertColumnIndexToView(s_indexPAttribute));
                enabled = value is true;
            }
            catch (Exception)
            {
                enabled = false;
            }

            if (enabled && table.IsMultiSelection())
            {
                //  Only enable if a single row is selected. Disable for multiple selections.
                //  Multiple selections can be checked or just high-lighted.
                var checkedRows = table.GetSelectedKeys()?.Count ?? 0;
                var selectedRows = table.SelectedRows.Count;
                log.Fine("Checked Rows: " + checkedRows + " SelectedRows: " + selectedRows);
                if (checkedRows > 1 || selectedRows > 1)
                {
                    enabled = false;
                }
                else if (checkedRows == 1)      //  SelectedRows could be zero so don't care
                {
                    //  Check that the lead selection is checked
                    var data = table.GetValueAt(row, table.ConvertColumnIndexToView(table.GetKeyColumnIndex()));
                    if (data is IDColumn record && !record.IsSelected())
                    {
                        enabled = false;
                        log.Fine("Lead selection is not checked!");
                    }
                }
            }

            pAttributeButton.Enabled = enabled;
        }

        base.EnableButtons();
    }   //  EnableButtons

    /// <summary>
    /// Shows the invoice history of a product (Java <c>showHistory</c>).
    /// </summary>
    /// <param name="record_id">the product id.</param>
    protected override void ShowHistory(int record_id)
    {
        log.Info("");
        var mProductId = record_id;
        if (mProductId <= 0)
        {
            return;
        }

        var mWarehouseId = fWarehouse_ID.GetValue() is int warehouseId ? warehouseId : 0;

        var mAttributeSetInstanceId = m_M_AttributeSetInstance_ID;
        if (m_M_AttributeSetInstance_ID < 0)     //  not selected
        {
            mAttributeSetInstanceId = 0;
        }

        //
        using var history = new InvoiceHistory(this, 0, mProductId, mWarehouseId, mAttributeSetInstanceId);
        history.ShowDialog();
    }   //  ShowHistory

    /// <summary>Whether the product window has a history (Java <c>hasHistory</c>).</summary>
    /// <returns><see langword="true"/>.</returns>
    protected override bool HasHistory() => true;   //  hasHistory

    /// <summary>
    /// Zooms to the product window of a record (Java <c>zoom</c>).
    /// </summary>
    /// <param name="record_id">the product id.</param>
    protected override void Zoom(int record_id)
    {
        log.Info("");
        //  Java boxes the id into an Integer and tests it for null; a boxed int is never null, so no test is carried.
        var mProductId = record_id;

        var query = new MQuery("M_Product");
        query.AddRestriction("M_Product_ID", MQuery.EQUAL, mProductId);
        query.SetRecordCount(1);
        var adWindowId = GetAD_Window_ID("M_Product", true);    //  SO
        Zoom(adWindowId, query);
    }   //  Zoom

    /// <summary>Whether the product window has a zoom (Java <c>hasZoom</c>).</summary>
    /// <returns><see langword="true"/>.</returns>
    protected override bool HasZoom() => true;  //  hasZoom

    /// <summary>
    /// Customize — dormant in Java (Java <c>customize</c> logs and returns).
    /// </summary>
    protected override void Customize()
    {
        log.Info("");
    }   //  Customize

    /// <summary>Whether the product window has a customize (Java <c>hasCustomize</c>, false for now).</summary>
    /// <returns><see langword="false"/>.</returns>
    protected override bool HasCustomize() => false;    //  for now

    /// <summary>
    /// Saves the selection details (price list version, warehouse, attribute set instance and locator) for the callouts to
    /// read (Java <c>saveSelectionDetail</c>).
    /// </summary>
    protected override void SaveSelectionDetail()
    {
        //  publish for the Callout to read
        var id = GetSelectedRowKey();
        Env.SetContext(Env.GetCtx(), p_WindowNo, Env.TAB_INFO, "M_Product_ID",
            id?.ToString(CultureInfo.InvariantCulture) ?? "0");
        if (IsValidVObject(fPriceList_ID) && fPriceList_ID.GetValue() is int priceListVersionId)   //  Prevent NPEs
        {
            Env.SetContext(Env.GetCtx(), p_WindowNo, Env.TAB_INFO, "M_PriceList_Version_ID",
                priceListVersionId.ToString(CultureInfo.InvariantCulture));
        }

        if (IsValidVObject(fWarehouse_ID) && fWarehouse_ID.GetValue() is int warehouseId)   //  Prevent NPEs
        {
            Env.SetContext(Env.GetCtx(), p_WindowNo, Env.TAB_INFO, "M_Warehouse_ID",
                warehouseId.ToString(CultureInfo.InvariantCulture));
        }

        //
        if (m_M_AttributeSetInstance_ID == -1 || IsMultipleResults())   //  not selected or multiple items selected
        {
            //  In the case of multiple items, the attribute context and product context can be disconnected.
            Env.SetContext(Env.GetCtx(), p_WindowNo, Env.TAB_INFO, "M_AttributeSetInstance_ID", "0");
            Env.SetContext(Env.GetCtx(), p_WindowNo, Env.TAB_INFO, "M_Locator_ID", "0");
        }
        else
        {
            Env.SetContext(Env.GetCtx(), p_WindowNo, Env.TAB_INFO, "M_AttributeSetInstance_ID",
                m_M_AttributeSetInstance_ID.ToString(CultureInfo.InvariantCulture));
            Env.SetContext(Env.GetCtx(), p_WindowNo, Env.TAB_INFO, "M_Locator_ID",
                m_M_Locator_ID.ToString(CultureInfo.InvariantCulture));
        }
    }   //  SaveSelectionDetail

    /// <summary>
    /// Gets the product layout - dynamic (Java <c>getTableLayout</c>).
    /// </summary>
    /// <returns>the array of column info.</returns>
    /// <remarks>The ported <see cref="Info.GetTableLayout"/> is not virtual, so this method hides it; see the type
    /// remarks.</remarks>
    protected new Info_Column[] GetTableLayout()
    {
        var list = new List<Info_Column>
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

        if (IsValidVObject(fPriceList_ID))
        {
            list.Add(new Info_Column(Msg.Translate(Env.GetCtx(), "PriceList"),
                "bomPriceList(p.M_Product_ID, pr.M_PriceList_Version_ID) AS PriceList", typeof(decimal)));
            list.Add(new Info_Column(Msg.Translate(Env.GetCtx(), "PriceStd"),
                "bomPriceStd(p.M_Product_ID, pr.M_PriceList_Version_ID) AS PriceStd", typeof(decimal)));
            list.Add(new Info_Column(Msg.Translate(Env.GetCtx(), "PriceLimit"),
                "bomPriceLimit(p.M_Product_ID, pr.M_PriceList_Version_ID) AS PriceLimit", typeof(decimal)));
            list.Add(new Info_Column(Msg.Translate(Env.GetCtx(), "Margin"),
                "bomPriceStd(p.M_Product_ID, pr.M_PriceList_Version_ID)-bomPriceLimit(p.M_Product_ID, pr.M_PriceList_Version_ID) AS Margin",
                typeof(decimal)));
        }

        if (IsValidVObject(fWarehouse_ID))
        {
            list.Add(new Info_Column(Msg.Translate(Env.GetCtx(), "IsStocked"), "p.isStocked", typeof(bool)));
            list.Add(new Info_Column(Msg.Translate(Env.GetCtx(), "QtyAvailable"),
                "case when p.IsBOM='N' and (p.ProductType!='I' OR p.IsStocked='N') then to_number(get_Sysconfig('QTY_TO_SHOW_FOR_SERVICES', '99999', p.ad_client_id, 0), '99999999999') else bomQtyAvailable(p.M_Product_ID,?,0) end AS QtyAvailable",
                typeof(double), true, true, null));
            list.Add(new Info_Column(Msg.Translate(Env.GetCtx(), "QtyOnHand"),
                "case when p.IsBOM='N' and (p.ProductType!='I' OR p.IsStocked='N') then to_number(get_Sysconfig('QTY_TO_SHOW_FOR_SERVICES', '99999', p.ad_client_id, 0), '99999999999') else bomQtyOnHand(p.M_Product_ID,?,0) end AS QtyOnHand",
                typeof(double)));
            list.Add(new Info_Column(Msg.Translate(Env.GetCtx(), "QtyReserved"),
                "bomQtyReserved(p.M_Product_ID,?,0) AS QtyReserved", typeof(double)));
            list.Add(new Info_Column(Msg.Translate(Env.GetCtx(), "QtyOrdered"),
                "bomQtyOrdered(p.M_Product_ID,?,0) AS QtyOrdered", typeof(double)));
            if (IsUnconfirmed())
            {
                list.Add(new Info_Column(Msg.Translate(Env.GetCtx(), "QtyUnconfirmed"),
                    "(SELECT SUM(c.TargetQty) FROM M_InOutLineConfirm c INNER JOIN M_InOutLine il ON (c.M_InOutLine_ID=il.M_InOutLine_ID) INNER JOIN M_InOut i ON (il.M_InOut_ID=i.M_InOut_ID) WHERE c.Processed='N' AND i.M_Warehouse_ID=? AND il.M_Product_ID=p.M_Product_ID) AS QtyUnconfirmed",
                    typeof(double)));
                list.Add(new Info_Column(Msg.Translate(Env.GetCtx(), "QtyUnconfirmedMove"),
                    "(SELECT SUM(c.TargetQty) FROM M_MovementLineConfirm c INNER JOIN M_MovementLine ml ON (c.M_MovementLine_ID=ml.M_MovementLine_ID) INNER JOIN M_Locator l ON (ml.M_LocatorTo_ID=l.M_Locator_ID) WHERE c.Processed='N' AND l.M_Warehouse_ID=? AND ml.M_Product_ID=p.M_Product_ID) AS QtyUnconfirmedMove",
                    typeof(double)));
            }
        }

        list.Add(new Info_Column(Msg.Translate(Env.GetCtx(), "Vendor"), "bp.Name", typeof(string)));
        list.Add(new Info_Column(Msg.Translate(Env.GetCtx(), "IsInstanceAttribute"), "pa.IsInstanceAttribute", typeof(bool)));
        //
        //  Java keeps the built layout in the static s_Layout field (and used to toggle the product-category column on the
        //  isValidVObject/checkAND condition, which is commented out in the Java source and stays a comment here).
        var layout = list.ToArray();
        s_Layout = layout;
        //
        s_indexPAttribute = s_Layout.Length - 1;    //  last item
        //
        return layout;
    }   //  GetTableLayout

    /// <summary>
    /// Gets the order clause - dynamic (Java <c>getOrderClause</c>).
    /// </summary>
    /// <returns>the order clause.</returns>
    /// <remarks>The ported <see cref="Info.GetOrderClause"/> is not virtual, so this method hides it; see the type
    /// remarks.</remarks>
    protected new string GetOrderClause()
    {
        var orderClause = "";
        if (!IsValidVObject(fProductCategory_ID))
        {
            orderClause += ", pc.Name";
        }

        orderClause += ", Value";

        if (IsValidVObject(fWarehouse_ID))
        {
            orderClause += ", QtyAvailable DESC";
        }

        if (IsValidVObject(fPriceList_ID))
        {
            orderClause += ", Margin DESC";
        }

        if (orderClause.StartsWith(", ", StringComparison.Ordinal))
        {
            orderClause = orderClause[2..];
        }

        return orderClause;
    }

    /// <summary>
    /// Prepares for a requery with this class's dynamic layout, FROM and ORDER clauses (Java inherits
    /// <c>Info.prepForRequery</c>, which calls the overridden getters through virtual dispatch).
    /// </summary>
    /// <remarks>The ported <see cref="Info.PrepForRequery"/> calls the non-virtual getters of the base, so the Java body
    /// is repeated here with the dynamic values — same statements, same order. See the type remarks.</remarks>
    protected override void PrepForRequery()
    {
        //  Capture the state
        SetFieldOldValues();
        //  Find what is currently selected; the re-selection happens in the property-change handler.
        var selectedKey = GetSelectedRowKey();
        if (selectedKey is not null && selectedKey.Value != 0)
        {
            p_selectedRecordKey = selectedKey.Value;
        }

        //
        if (p_resetColumns)     //  Reset the table
        {
            PrepareTable(GetTableLayout(), GetFromClause(), GetWhereClause(), GetOrderClause());
            p_table?.SetShowTotals(GetShowTotals());
            p_resetColumns = false;
        }
    }

    /// <summary>
    /// Whether the system has unconfirmed records (Java <c>isUnconfirmed</c>).
    /// </summary>
    /// <returns><see langword="true"/> when unconfirmed receipts or movements exist.</returns>
    private bool IsUnconfirmed()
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
    }   //  IsUnconfirmed

    /// <summary>
    /// Tab changed: enables the "show detail" check box on the ATP tab and refreshes the detail tabs (Java
    /// <c>stateChanged(ChangeEvent)</c>).
    /// </summary>
    /// <param name="sender">the event source.</param>
    /// <param name="e">the event arguments.</param>
    private void StateChanged(object? sender, EventArgs e)
    {
        if (sender is CTabbedPane tab)
        {
            checkShowDetail.Enabled = tab.SelectedIndex == 5;
            log.Fine("Calling refresh(): " + tab);
            RefreshDetails();
        }
    }   //  StateChanged

    /// <summary>
    /// Creates the ATP table and its layout (Java <c>initAtpTab</c>).
    /// </summary>
    private void InitAtpTab()
    {
        //  Table
        var atpTable = new MiniTable();
        m_tableAtp = atpTable;
        atpTable.SetMultiSelection(false);
        AddInfoMouseListener(atpTable);
        atpTable.SetShowTotals(false);

        //  Header
        var list = new List<Info_Column>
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
    }   //  InitAtpTab

    /// <summary>
    /// Refreshes the ATP table (Java <c>refreshAtpTab</c>).
    /// </summary>
    private void RefreshAtpTab()
    {
        var table = m_tableAtp;
        var layout = m_layoutATP;
        if (table is null || layout is null)
        {
            return;
        }

        var showDetail = checkShowDetail.Checked;

        //  Row data, in the column order of the layout
        var data = new List<object?[]>();

        var mWarehouseId = 0;

        //  If no warehouse row is selected in the warehouse tab, use the first warehouse
        //  row to prevent array index out of bounds. BF 3051361
        if (warehouseTbl.GetRowCount() > 0)
        {
            var selectedRow = warehouseTbl.GetSelectedRow();
            if (selectedRow < 0)
            {
                selectedRow = 0;
            }

            var whData = warehouseTbl.GetValueAt(selectedRow,
                warehouseTbl.ConvertColumnIndexToView(warehouseTbl.GetKeyColumnIndex()));
            if (whData is IDColumn dataColumn)
            {
                mWarehouseId = dataColumn.GetRecord_ID() ?? 0;
            }
        }
        else
        {
            mWarehouseId = m_M_Warehouse_ID;
        }

        if (mWarehouseId == 0)
        {
            //  Can't find a warehouse to load. Clear the table
            ClearAtpTab();
            return;
        }

        //  Update the table: create the SELECT .. UNION clause. This is done in-line rather than using
        //  prepareTable() so we can add a running sum to the data.
        string sql;
        if (!showDetail)
        {
            sql = "(SELECT s.M_Product_ID, w.Name AS warehouse, l.value AS locator, 0 AS ID, now() AS Date,"
                + " sum(s.QtyOnHand) AS AvailQty, 0 AS DeltaQty, 0 AS QtyOrdered, 0 AS QtyReserved,"
                + " null AS sumPASI,"     //  " s.PASI,"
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
        if (mWarehouseId != 0)
        {
            sql += " AND l.M_Warehouse_ID=" + mWarehouseId;
        }

        if (!showDetail)
        {
            sql += " GROUP BY s.M_Product_ID, w.Name, l.value, s.M_Locator_ID, sumPASI, ASI, BP_Name, DocumentNo, SeqNo ";
        }

        sql += " UNION ALL ";

        //  Orders
        sql += "SELECT ol.M_Product_ID, w.Name AS warehouse, null AS locator, ol.M_AttributeSetInstance_ID AS ID, o.DatePromised AS date,"
            + " 0 AS AvailQty,"
            + " ol.QtyDelivered  AS DeltaQty,"
            + " CASE WHEN o.IsSOTrx = 'N' THEN ol.QtyReserved ELSE 0 END AS QtyOrdered,"
            + " CASE WHEN o.IsSOTrx = 'Y' THEN ol.QtyReserved ELSE 0 END AS QtyReserved,"
            + " productAttribute(ol.M_AttributeSetInstance_ID) AS sumPASI,"
            + " ol.M_AttributeSetInstance_ID AS ASI,"
            + " bp.Name AS BP_Name, dt.PrintName || ' ' || o.DocumentNo AS DocumentNo, 20 AS SeqNo "
            + "FROM C_Order o"
            + " INNER JOIN C_OrderLine ol ON (o.C_Order_ID=ol.C_Order_ID)"
            + " INNER JOIN C_DocType dt ON (o.C_DocType_ID=dt.C_DocType_ID)"
            + " INNER JOIN M_Warehouse w ON (ol.M_Warehouse_ID=w.M_Warehouse_ID)"
            + " INNER JOIN C_BPartner bp  ON (o.C_BPartner_ID=bp.C_BPartner_ID) "
            + "WHERE ol.QtyReserved<>0 AND o.DocStatus in ('IP','CO')"
            + " AND ol.M_Product_ID=" + m_M_Product_ID;
        if (mWarehouseId != 0)
        {
            sql += " AND w.M_Warehouse_ID=" + mWarehouseId;
        }

        sql += " UNION ALL ";

        //  Manufacturing Orders Ordered
        sql += "SELECT o.M_Product_ID, w.Name AS warehouse, null AS locator, o.M_AttributeSetInstance_ID AS ID, o.DatePromised AS date,"
            + " 0 AS AvailQty,"
            + " o.QtyDelivered AS DeltaQty,"
            + " o.QtyOrdered AS QtyOrdered,"
            + " 0 AS QtyReserved,"
            + " productAttribute(o.M_AttributeSetInstance_ID) AS sumPASI,"
            + " o.M_AttributeSetInstance_ID AS ASI,"
            + " null AS BP_Name, dt.PrintName || ' ' || o.DocumentNo As DocumentNo, 30 AS SeqNo "
            + "FROM PP_Order o"
            + " INNER JOIN C_DocType dt ON (o.C_DocType_ID=dt.C_DocType_ID)"
            + " INNER JOIN M_Warehouse w ON (o.M_Warehouse_ID=w.M_Warehouse_ID)"
            + "WHERE o.DocStatus in ('IP','CO')"
            + " AND o.M_Product_ID=" + m_M_Product_ID;
        if (mWarehouseId != 0)
        {
            sql += " AND w.M_Warehouse_ID=" + mWarehouseId;
        }

        sql += " UNION ALL ";

        //  Manufacturing Order Reserved
        sql += "SELECT ol.M_Product_ID, w.Name AS warehouse, null AS locator, ol.M_AttributeSetInstance_ID AS ID, o.DatePromised AS date,"
            + " 0 AS AvailQty,"
            + " ol.QtyDelivered  AS DeltaQty,"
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
        if (mWarehouseId != 0)
        {
            sql += " AND w.M_Warehouse_ID=" + mWarehouseId;
        }

        sql += " UNION ALL ";

        //  Distribution Orders Reserved
        sql += "SELECT ol.M_Product_ID, wf.Name AS warehouse, lf.value AS locator, ol.M_AttributeSetInstance_ID AS ID, ol.DatePromised AS date,"
            + " 0 AS AvailQty,"
            + " ol.QtyInTransit AS DeltaQty,"
            + " 0 AS QtyOrdered,"
            + " ol.QtyReserved AS QtyReserved,"
            + " productAttribute(ol.M_AttributeSetInstance_ID) AS sumPASI,"
            + " ol.M_AttributeSetInstance_ID AS ASI,"
            + " bp.Name AS BP_Name, dt.PrintName || ' ' || o.DocumentNo As DocumentNo, 50 AS SeqNo "
            + "FROM DD_Order o"
            + " INNER JOIN DD_OrderLine ol ON (o.DD_Order_ID=ol.DD_Order_ID)"
            + " INNER JOIN C_DocType dt ON (o.C_DocType_ID=dt.C_DocType_ID)"
            + " INNER JOIN M_Locator lf on (lf.M_Locator_ID = ol.M_Locator_ID)"
            + " INNER JOIN M_Warehouse wf ON (lf.M_Warehouse_ID=wf.M_Warehouse_ID)"
            + " INNER JOIN C_BPartner bp  ON (o.C_BPartner_ID = bp.C_BPartner_ID) "
            + "WHERE ol.QtyReserved<>0 AND o.DocStatus in ('IP','CO') AND o.IsDelivered = 'N'"
            + " AND ol.M_Product_ID=" + m_M_Product_ID;
        if (mWarehouseId != 0)
        {
            sql += " AND wf.M_Warehouse_ID=" + mWarehouseId;
        }

        sql += " UNION ALL ";

        //  Distribution Orders Ordered
        sql += "SELECT ol.M_Product_ID, w.Name AS warehouse, l.value AS locator, ol.M_AttributeSetInstanceTo_ID AS ID, ol.DatePromised AS date,"
            + " 0 AS AvailQty,"
            + " ol.QtyDelivered  AS DeltaQty,"
            + " ol.QtyOrdered  AS QtyOrdered,"
            + " 0 AS QtyReserved,"
            + " productAttribute(ol.M_AttributeSetInstanceTo_ID) AS sumPASI,"
            + " ol.M_AttributeSetInstanceTo_ID AS ASI,"
            + " bp.Name AS BP_Name, dt.PrintName || ' ' || o.DocumentNo As DocumentNo, 60 AS SeqNo "
            + "FROM DD_Order o"
            + " INNER JOIN DD_OrderLine ol ON (o.DD_Order_ID=ol.DD_Order_ID)"
            + " INNER JOIN C_DocType dt ON (o.C_DocType_ID=dt.C_DocType_ID)"
            + " INNER JOIN M_Locator l ON (l.M_Locator_ID = ol.M_LocatorTo_ID)"
            + " INNER JOIN M_Warehouse w ON (l.M_Warehouse_ID=w.M_Warehouse_ID)"
            + " INNER JOIN C_BPartner bp  ON (o.C_BPartner_ID = bp.C_BPartner_ID) "
            + "WHERE ol.QtyOrdered - ol.Qtydelivered > 0 AND o.DocStatus in ('IP','CO') AND o.IsDelivered='N'"
            + " AND ol.M_Product_ID=" + m_M_Product_ID;
        if (mWarehouseId != 0)
        {
            sql += " AND w.M_Warehouse_ID=" + mWarehouseId;
        }

        sql += " ORDER BY M_Product_ID, SeqNo, ID, date, locator)";
        var qtyAvailable = 0d;
        var qtyExpected = 0d;
        try
        {
            using var pstmt = DB.PrepareStatement(sql, null, null);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                //  The order of the data matches the layout, not the query:
                //  M_Product_ID, warehouse, locator, ID, Date, AvailQty, DeltaQty, (1..7)
                //  QtyOrdered, QtyReserved, (8..9)
                //  sumPASI, ASI, (10..11)
                //  BP_Name, DocumentNo, SeqNo (12..14)
                var line = new object?[layout.Length];
                line[0] = JdbcRead.GetInt(rs, 0);                       //  M_Product_ID
                line[1] = JdbcRead.GetString(rs, 1);                    //  warehouse
                line[2] = JdbcRead.GetString(rs, 2);                    //  Locator
                line[3] = JdbcRead.GetString(rs, 12);                   //  DocumentNo
                line[4] = JdbcRead.GetTimestamp(rs, 4);                 //  Date
                var qtyOnHand = rs.IsDBNull(5) ? 0d : rs.GetDouble(5);
                //  Java also reads QtyDelivered and never uses it; reading it has no effect, so it is discarded here.
                _ = rs.IsDBNull(6) ? 0d : rs.GetDouble(6);
                var qtyOrdered = rs.IsDBNull(7) ? 0d : rs.GetDouble(7);
                var qtyReserved = rs.IsDBNull(8) ? 0d : rs.GetDouble(8);
                qtyAvailable += qtyOnHand - qtyReserved;
                qtyExpected += qtyOnHand;
                qtyExpected += qtyOrdered;
                qtyExpected -= qtyReserved;
                line[5] = qtyOnHand;                                    //  Qty on hand (this line)
                line[6] = qtyReserved;                                  //  QtyReserved
                line[7] = qtyAvailable;                                 //  Qty Available (running sum)
                line[8] = qtyOrdered;                                   //  Qty To Delivery
                line[9] = qtyExpected;                                  //  Delta Qty
                line[10] = JdbcRead.GetString(rs, 11);                  //  BPartner
                line[11] = JdbcRead.GetString(rs, 9);                   //  ASI
                data.Add(line);
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }

        //  Update the table: Java rebuilt a DefaultTableModel and set it inside invokeLater; the ported grid is data-grid
        //  based, so the columns and rows are rebuilt instead (see the type remarks).
        InvokeLater(() =>
        {
            table.SetRowCount(0);
            table.Columns.Clear();
            for (var i = 0; i < layout.Length; i++)
            {
                table.AddColumn(layout[i].GetColHeader() ?? string.Empty);
            }

            //  set the editors (two steps)
            for (var i = 0; i < layout.Length; i++)
            {
                table.SetColumnClass(i, layout[i].GetColClass(), layout[i].IsReadOnly(), layout[i].GetColHeader());
                if (layout[i].IsColorColumn())
                {
                    table.SetColorColumn(i);    //  QtyAvailable
                }
            }

            for (var row = 0; row < data.Count; row++)
            {
                table.SetRowCount(row + 1);
                var line = data[row];
                for (var col = 0; col < line.Length && col < layout.Length; col++)
                {
                    table.SetValueAt(line[col], row, col);
                }
            }

            table.AutoSize();
        });
    }   //  RefreshAtpTab

    /// <summary>
    /// Wipes the ATP table of data (Java <c>clearAtpTab</c>).
    /// </summary>
    private void ClearAtpTab()
    {
        var table = m_tableAtp;
        if (table is null)
        {
            return;
        }

        table.SetRowCount(0);
        table.Columns.Clear();
    }   //  ClearAtpTab

    /// <summary>Returns the selected attribute set id (Java <c>getM_AttributeSet_ID</c>).</summary>
    /// <returns>the <c>M_AttributeSet_ID</c>, or 0.</returns>
    public int GetM_AttributeSet_ID()
    {
        var attributeSetId = 0;
        if (fAS_ID.GetValue() is int id)
        {
            attributeSetId = id;
        }

        return attributeSetId;
    }

    /// <summary>
    /// Whether the parameter panel has outstanding changes that have not been used in a query (Java
    /// <c>hasOutstandingChanges</c>).
    /// </summary>
    /// <returns><see langword="true"/> when there are outstanding changes.</returns>
    protected override bool HasOutstandingChanges()
    {
        //  All the tracked fields
        return fieldValue.HasChanged()
               || fieldName.HasChanged()
               || fieldUPC.HasChanged()
               || fieldSKU.HasChanged()
               || fPriceList_ID.HasChanged()
               || fWarehouse_ID.HasChanged()
               || fVendor_ID.HasChanged()
               || fProductCategory_ID.HasChanged()
               || fAS_ID.HasChanged()
               || fASI_ID.HasChanged()
               || checkOnlyStock.HasChanged()
               || checkAND.HasChanged();
    }

    /// <summary>
    /// Records the outstanding changes by copying the current value to the old value on all fields (Java
    /// <c>setFieldOldValues</c>).
    /// </summary>
    protected override void SetFieldOldValues()
    {
        fieldValue.Set_oldValue();
        fieldName.Set_oldValue();
        fieldUPC.Set_oldValue();
        fieldSKU.Set_oldValue();
        fPriceList_ID.Set_oldValue();
        fWarehouse_ID.Set_oldValue();
        fVendor_ID.Set_oldValue();
        fProductCategory_ID.Set_oldValue();
        fAS_ID.Set_oldValue();
        fASI_ID.Set_oldValue();
        checkOnlyStock.Set_oldValue();
        checkAND.Set_oldValue();
    }

    /// <summary>
    /// Clears all fields and sets the default values in the check boxes (Java <c>clearParameters</c>).
    /// </summary>
    protected override void ClearParameters()
    {
        //  Clear fields and set defaults
        fieldValue.Text = "";
        fieldName.Text = "";
        fieldUPC.Text = "";
        fieldSKU.Text = "";
        fWarehouse_ID.SetValue(null);
        fPriceList_ID.SetValue(null);
        fProductCategory_ID.SetValue(null);
        fVendor_ID.SetValue(null);
        fAS_ID.SetValue(null);
        fASI_ID.SetValue(null);
        checkOnlyStock.SetValue(false);     //  Show everything
        checkAND.Checked = true;            //  Use AND
    }

    /// <summary>
    /// Adds a criterion control to the criteria panel and registers it with the <see cref="ALayout"/> (the port
    /// substitute for <c>p_criteriaGrid.add(comp, constraint)</c>; see the type remarks).
    /// </summary>
    /// <param name="control">the criterion control.</param>
    /// <param name="constraint">the row/column constraint, or <see langword="null"/> to append to the last row.</param>
    private void AddCriteria(Control control, ALayoutConstraint? constraint)
    {
        //  Register the constraint before the child is added: adding a child triggers a layout pass, and the engine would
        //  otherwise register it a second time under a null constraint (ALayout.CheckComponents only skips known children).
        m_criteriaLayout.AddLayoutComponent(control, constraint);
        m_criteriaPanel.Controls.Add(control);
    }

    /// <summary>
    /// Adds a tab whose content is wrapped in a scroll pane (Java <c>jTab.addTab(title, new JScrollPane(view))</c>).
    /// </summary>
    /// <param name="title">the tab title.</param>
    /// <param name="content">the tab content.</param>
    private void AddTab(string title, Control content)
    {
        content.Dock = DockStyle.Fill;
        var scroll = new CScrollPane(content);
        jTab.InsertTab(title, null, scroll, null, jTab.TabPages.Count);
    }

    /// <summary>
    /// Installs the ENTER action on a text field (Java's <c>addActionListener</c> on a <c>JTextField</c>): the same idiom
    /// the ported <c>Find</c> uses.
    /// </summary>
    /// <param name="field">the field.</param>
    private void AddEnterAction(CTextField field)
    {
        field.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                ActionPerformed(string.Empty, field);
            }
        };
    }

    /// <summary>
    /// Adapts the ported <see cref="VLookup"/>'s action event to Java's action commands: the lookup raises the event with
    /// its internal <see cref="VComboBox"/> for a selection change (<c>comboBoxChanged</c>) and with its
    /// <see cref="CTextField"/> for ENTER (<c>comboBoxEdited</c>).
    /// </summary>
    /// <param name="sender">the lookup's internal control.</param>
    /// <param name="e">the event arguments (unused).</param>
    private void OnLookupAction(object? sender, EventArgs e)
    {
        _ = e;
        var command = sender is VComboBox ? "comboBoxChanged" : "comboBoxEdited";
        ActionPerformed(command, sender as Control);
    }

    /// <summary>
    /// Subscribes the three mouse callbacks Java's <c>addMouseListener(this)</c> installed on a detail table.
    /// </summary>
    /// <param name="table">the detail table.</param>
    private void AddInfoMouseListener(MiniTable table)
    {
        table.MouseDoubleClick += (_, e) => MouseClicked(e);
        table.MouseDown += (_, e) => MousePressed(e);
        table.MouseUp += (_, e) => MouseReleased(e);
    }

    /// <summary>
    /// Locates the <see cref="ConfirmPanel"/> <see cref="Info"/> created for this dialog.
    /// </summary>
    /// <returns>the panel, or <see langword="null"/> when it cannot be found.</returns>
    /// <remarks>Java's <c>confirmPanel</c> field is package-private; the ported <see cref="Info"/> keeps it private, so the
    /// panel is located in the dialog's control tree (there is exactly one) — see the type remarks.</remarks>
    private ConfirmPanel? FindConfirmPanel() => FindConfirmPanel(this);

    /// <summary>Recursive search used by <see cref="FindConfirmPanel()"/>.</summary>
    /// <param name="parent">the control to search.</param>
    /// <returns>the confirm panel, or <see langword="null"/>.</returns>
    private static ConfirmPanel? FindConfirmPanel(Control parent)
    {
        foreach (Control child in parent.Controls)
        {
            if (child is ConfirmPanel confirmPanel)
            {
                return confirmPanel;
            }

            var found = FindConfirmPanel(child);
            if (found is not null)
            {
                return found;
            }
        }

        return null;
    }

    /// <summary>
    /// Runs an action on the UI thread, as Java's <c>SwingUtilities.invokeLater</c> did: the action is posted with
    /// <see cref="Control.BeginInvoke(Delegate)"/> once the form has a handle and run inline before that, because no other
    /// thread can observe the form yet.
    /// </summary>
    /// <param name="action">the action.</param>
    private void InvokeLater(Action action)
    {
        //	Java's invokeLater posts to the EDT unconditionally; a disposed WinForms control cannot queue work and the
        //	control it would touch is gone, so the post is dropped (the same re-entrancy guard the base worker uses).
        if (IsDisposed || Disposing)
        {
            return;
        }

        if (IsHandleCreated)
        {
            BeginInvoke(action);
        }
        else
        {
            action();
        }
    }

    /// <summary>Disposes the criteria tooltip provider the port created outside the control tree (see
    /// <see cref="Info.DisposePortComponents"/>).</summary>
    protected override void DisposePortComponents() => m_criteriaToolTip.Dispose();

    /* Historical local tab-context reader (all call sites now use Env.GetContext):
        //  Java: if (TAB_INFO == TabNo) return s != null ? s : "" — no window/global fallback.
    */

}   //  InfoProduct
