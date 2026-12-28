using System.Globalization;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Model.Documents;
using Compiere.Model.Product;
using Compiere.Util;
using org.adempiere.webui.@event;
using org.adempiere.webui.component;
using org.adempiere.webui.panel;
using org.adempiere.webui.session;
using org.adempiere.webui.window;

namespace org.adempiere.webui.apps.form;

/// <summary>
/// Product Attribute Table (port of <c>org.adempiere.webui.apps.form.WAttributeGrid</c>, 620 J): a tab box with a selection
/// tab (attribute 1/2, price-list version and warehouse pickers) and an attribute-grid tab, plus the confirm panel.
/// </summary>
/// <remarks>
/// <para><b>Faithfully ported:</b> the form layout build-up in <see cref="initForm"/> (tab box, selection grid, attribute
/// pickers, price-list/warehouse picks, mode combo, grid view and confirm panel), <see cref="fillPicks"/> (the two SQL
/// queries with role access SQL and the KeyNamePair items), <see cref="onEvent"/> dispatch (tab select, mode change,
/// OK/Cancel), <see cref="gridOK"/>, the empty <c>createPO</c>/<c>updatePrices</c> placeholders, <see cref="createGrid"/>
/// (x/y attribute value lookup, header/row labels and product cells), <see cref="getGridElement"/> (the M_Product SQL
/// with the M_AttributeInstance sub-selects and role access SQL) and <see cref="addProduct"/> (product value/name,
/// price from MProductPrice when a price-list version is selected, quantity from MStorage when a warehouse is selected).
/// The Java constants MODE_VIEW, MODE_PO and MODE_PRICE are all 0 and MODES only offers "ModeView"; that quirk (and the
/// resulting gridOK branch order) is preserved verbatim.</para>
/// <para><b>Substitutions:</b></para>
/// <list type="bullet">
/// <item><c>org.zkoss.zul.Div</c> is not a shared ported class; a private nested <see cref="Div"/> stand-in (alignment
/// plus children) is defined here, the same pattern as WArchiveViewer.</item>
/// <item><c>Listbox(KeyNamePair[])</c> (Java appends <c>pair.getName(), pair.getKey()</c>) is emitted with
/// <see cref="Listbox.appendItem(string?, object?)"/> for each pair, so an item's value is the numeric key as in Java.</item>
/// <item><c>EventListener</c>/<c>Event</c> are not ported. This class extends the ported <see cref="ADForm"/>
/// (which already exposes the virtual <see cref="onEvent"/>) and <see cref="onEvent"/> accepts a <see cref="ZkEvent"/>,
/// a raw target component, or the confirm-panel action id string ("Ok"/"Cancel", or "Mode"). A target matching a
/// <see cref="Tab"/> or the mode combo is handled as in Java; button targets are matched by <c>getId()</c>.</item>
/// <item><c>MAttribute.getKeyNamePair()</c> is not declared by the ported <see cref="MAttribute"/>; the local
/// <c>getKeyNamePair(MAttribute)</c> builds the same pair from <c>M_Attribute_ID</c>/<c>Name</c> (reported gap).</item>
/// <item><c>onClose()</c> (ZK Window close) and the inherited <c>dispose()</c> close the active desktop window through
/// <see cref="SessionManager.getAppDesktop"/> / <c>IDesktop.closeActiveWindow()</c>, the same substitution used by the
/// other ported ZK forms. The Java class's own <c>dispose()</c> override is commented out; <see cref="dispose"/> is kept
/// as the inherited close hook required by the port.</item>
/// <item><c>PreparedStatement</c>/<c>ResultSet</c> become <c>DB.PrepareStatement(sql)</c> + <c>ExecuteReader()</c> in
/// <c>using</c> scopes with 0-based <see cref="JdbcRead"/> accessors; <c>SQLException</c>/<c>Exception</c> are caught as
/// <see cref="Exception"/> and logged through <see cref="CLogger.Log(LogLevel, string, Exception?)"/>.</item>
/// <item><c>MProduct(ctx, rs, null)</c> → <see cref="MProduct(IDictionary{string, object?}, System.Data.Common.DbDataReader, string?)"/>.
/// <c>MProductPrice.get(...).getPriceStd()</c> → <see cref="MProductPrice.Get"/> and the nullable
/// <c>PriceStd</c> property (formatted as 0 when null, matching the ported WinForms VAttributeGrid);
/// <c>MStorage.getQtyAvailable(...)</c> → <see cref="MStorage.GetQtyAvailable(int, int, int, string?)"/> (nullable decimal).</item>
/// <item><b>Shared stand-in additions:</b> <c>Grid</c> gained <c>Height</c>/<c>getHeight</c>/<c>setHeight</c> and
/// <c>FixedLayout</c>/<c>getFixedLayout</c>/<c>setFixedLayout</c>, and <c>Row</c> gained <c>Width</c>/<c>getWidth</c>/
/// <c>setWidth</c> (additive only) because Java's createGrid/initForm call them. ZK DOM rendering is not ported: only the
/// widget state, children, listeners and SQL-backed cell content are kept.</item>
/// </list>
/// </remarks>
public class WAttributeGrid : ADForm
{
    /// <summary>Java <c>serialVersionUID</c>.</summary>
    private const long serialVersionUID = 687630618195901592L;

    /// <summary>Product Attributes (Java <c>m_attributes</c>).</summary>
    private MAttribute[]? m_attributes = null;

    /// <summary>Setting Grid (Java <c>m_setting</c>): guards against re-entrant createGrid.</summary>
    private bool m_setting = false;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(WAttributeGrid));

    /// <summary>Modes (Java <c>MODES</c>); only the view mode is enabled in Java.</summary>
    private static readonly string[] MODES = new string[]{
        Msg.GetMsg(Env.GetCtx(), "ModeView")
    //  ,Msg.getMsg(Env.getCtx(), "ModePO")
    //  ,Msg.getMsg(Env.getCtx(), "ModePrice")
    };

    /// <summary>View mode (Java <c>MODE_VIEW</c>).</summary>
    private const int MODE_VIEW = 0;

    /// <summary>Purchase order mode (Java <c>MODE_PO</c>; same value as view in Java).</summary>
    private const int MODE_PO = 0;

    /// <summary>Price mode (Java <c>MODE_PRICE</c>; same value as view in Java).</summary>
    private const int MODE_PRICE = 0;

    /// <summary>Price List Version (Java <c>m_M_PriceList_Version_ID</c>).</summary>
    private int m_M_PriceList_Version_ID = 0;

    /// <summary>Price formatter (Java <c>m_price</c>).</summary>
    private readonly DecimalFormat m_price = DisplayType.GetNumberFormat(DisplayType.CostPrice);

    /// <summary>Warehouse (Java <c>m_M_Warehouse_ID</c>).</summary>
    private int m_M_Warehouse_ID = 0;

    /// <summary>Quantity formatter (Java <c>m_qty</c>).</summary>
    private readonly DecimalFormat m_qty = DisplayType.GetNumberFormat(DisplayType.Quantity);

    /** UI **/
    private Tabbox tabbox = new Tabbox();
    private Tabs tabs = new Tabs();
    private Tabpanels tabpanels = new Tabpanels();

    private Label attributeLabel1 = new Label(Msg.GetElement(Env.GetCtx(), "M_Attribute_ID") + " 1");
    private Listbox? attributeCombo1 = null;
    private Label attributeLabel2 = new Label(Msg.GetElement(Env.GetCtx(), "M_Attribute_ID") + " 2");
    private Listbox? attributeCombo2 = null;
    private Label labelPriceList = new Label(Msg.GetElement(Env.GetCtx(), "M_PriceList_ID"));
    private Listbox pickPriceList = new Listbox();
    private Label labelWarehouse = new Label(Msg.GetElement(Env.GetCtx(), "M_Warehouse_ID"));
    private Listbox pickWarehouse = new Listbox();
    private ConfirmPanel confirmPanel = new ConfirmPanel(true);
    //
    private Grid gridView = new Grid();
    //  private CPanel gridPanel = new CPanel(new BorderLayout());
    //  private CPanel modePanel = new CPanel();
    private Label modeLabel = new Label(Msg.GetMsg(Env.GetCtx(), "Mode"));
    private Listbox modeCombo = new Listbox(); //  MODES);

    /// <summary>Java <c>initForm()</c>: builds the selection tab (attribute combos, price-list/warehouse picks), the
    /// attribute-grid tab (mode label/combo and grid view), the tab box and the confirm panel; fills the picks.</summary>
    protected override void initForm()
    {
        m_attributes = MAttribute.GetOfClient(Env.GetCtx(), true, true);
        KeyNamePair[] vector = new KeyNamePair[m_attributes.Length + 1];
        vector[0] = new KeyNamePair(0, "");
        for (int i = 0; i < m_attributes.Length; i++)
            vector[i + 1] = getKeyNamePair(m_attributes[i]);

        attributeCombo1 = newAttributeCombo(vector);
        attributeCombo1.setMold("select");
        attributeCombo1.setSelectedIndex(0);

        attributeCombo2 = newAttributeCombo(vector);
        attributeCombo2.setMold("select");
        attributeCombo2.setSelectedIndex(0);

        pickPriceList.setMold("select");
        pickWarehouse.setMold("select");

        fillPicks();

        for (int i = 0; i < MODES.Length; i++)
            modeCombo.appendItem(MODES[i], MODES[i]);
        modeCombo.setMold("select");

        tabbox.setWidth("100%");
        tabbox.setHeight("85%");
        tabbox.appendChild(tabs);
        tabbox.appendChild(tabpanels);
        tabbox.addEventListener("onSelect", this);

        Grid gridSelection = new Grid();
        gridSelection.setWidth("500px");
        gridSelection.setStyle("margin:0; padding:0;");
        gridSelection.makeNoStrip();
        gridSelection.setOddRowSclass("even");

        gridView.setWidth("100%");
        gridView.setHeight("100%");
        gridView.setFixedLayout(true);

        Rows rows = new Rows();
        gridSelection.appendChild(rows);

        Row row = new Row();
        rows.appendChild(row);
        row.setSpans("1, 2");
        Div div = new Div();
        div.setAlign("right");
        div.appendChild(attributeLabel1);
        row.appendChild(div);
        row.appendChild(attributeCombo1);
        attributeCombo1.setWidth("100%");

        row = new Row();
        rows.appendChild(row);
        row.setSpans("1, 2");
        div = new Div();
        div.setAlign("right");
        div.appendChild(attributeLabel2);
        row.appendChild(div);
        row.appendChild(attributeCombo2);
        attributeCombo2.setWidth("100%");

        row = new Row();
        rows.appendChild(row);
        row.setSpans("1, 2");
        div = new Div();
        div.setAlign("right");
        div.appendChild(labelPriceList);
        row.appendChild(div);
        row.appendChild(pickPriceList);
        pickPriceList.setWidth("100%");

        row = new Row();
        rows.appendChild(row);
        row.setSpans("1, 2");
        div = new Div();
        div.setAlign("right");
        div.appendChild(labelWarehouse);
        row.appendChild(div);
        row.appendChild(pickWarehouse);
        pickWarehouse.setWidth("100%");

        div = new Div();
        div.setAlign("center");
        div.appendChild(gridSelection);

        Tabpanel tabSelectionPanel = new Tabpanel();
        tabSelectionPanel.appendChild(div);

        Tab tabSelection = new Tab(Msg.GetMsg(Env.GetCtx(), "Selection"));
        tabpanels.appendChild(tabSelectionPanel);
        tabs.appendChild(tabSelection);

        div = new Div();
        div.setAlign("center");
        div.appendChild(modeLabel);
        div.appendChild(modeCombo);
        modeCombo.addEventListener("onChange", this);

        Vbox vbAttributeGrid = new Vbox();
        vbAttributeGrid.appendChild(div);
        vbAttributeGrid.appendChild(gridView);

        Tabpanel tabAttributeGridPanel = new Tabpanel();
        tabAttributeGridPanel.appendChild(vbAttributeGrid);

        Tab tabAttributeGrid = new Tab(Msg.GetMsg(Env.GetCtx(), "AttributeGrid"));
        tabpanels.appendChild(tabAttributeGridPanel);
        tabs.appendChild(tabAttributeGrid);

        this.setWidth("100%");
        this.setHeight("100%");
        this.appendChild(tabbox);
        tabbox.addEventListener("onSelect", this);
        this.appendChild(confirmPanel);
        confirmPanel.addActionListener(this);
    }   //  init

    /// <summary>Creates the attribute combo: Java <c>new Listbox(KeyNamePair[])</c> stores each pair's numeric key as
    /// the item value (<c>appendItem(pair.getName(), pair.getKey())</c>).</summary>
    private static Listbox newAttributeCombo(KeyNamePair[] vector)
    {
        var listbox = new Listbox();
        for (int i = 0; i < vector.Length; i++)
            listbox.appendItem(vector[i].Name, vector[i].Key);
        return listbox;
    }

    /// <summary>The key-name pair of an attribute (substitute for the unported <c>MAttribute.getKeyNamePair()</c>).</summary>
    private static KeyNamePair getKeyNamePair(MAttribute attribute)
        => new KeyNamePair(attribute.M_Attribute_ID, attribute.Name);

    /// <summary>Java <c>fillPicks()</c>: fills the price-list-version and warehouse pickers using role access SQL.</summary>
    private void fillPicks()
    {
        //  Price List
        string sql = "SELECT M_PriceList_Version.M_PriceList_Version_ID,"
            + " M_PriceList_Version.Name || ' (' || c.Iso_Code || ')' AS ValueName "
            + "FROM M_PriceList_Version, M_PriceList pl, C_Currency c "
            + "WHERE M_PriceList_Version.M_PriceList_ID=pl.M_PriceList_ID"
            + " AND pl.C_Currency_ID=c.C_Currency_ID"
            + " AND M_PriceList_Version.IsActive='Y' AND pl.IsActive='Y'";
        //  Add Access & Order
        sql = MRole.GetDefault().AddAccessSQL(sql, "M_PriceList_Version", true, false)   // fully qualidfied - RO
            + " ORDER BY M_PriceList_Version.Name";
        try
        {
            pickPriceList.appendItem("", 0);
            using (var pstmt = DB.PrepareStatement(sql))
            using (var rs = pstmt.ExecuteReader())
            {
                while (rs.Read())
                {
                    KeyNamePair kn = new KeyNamePair(JdbcRead.GetInt(rs, 0), JdbcRead.GetString(rs, 1));
                    pickPriceList.appendItem(kn.Name, kn.Key);
                }
            }

            //  Warehouse
            sql = "SELECT M_Warehouse_ID, Value || ' - ' || Name AS ValueName "
                + "FROM M_Warehouse "
                + "WHERE IsActive='Y'";
            sql = MRole.GetDefault().AddAccessSQL(sql,
                    "M_Warehouse", MRole.SQL_NOTQUALIFIED, MRole.SQL_RO)
                + " ORDER BY Value";
            pickWarehouse.appendItem("", 0);
            using (var pstmt = DB.PrepareStatement(sql))
            using (var rs = pstmt.ExecuteReader())
            {
                while (rs.Read())
                {
                    KeyNamePair kn = new KeyNamePair
                        (JdbcRead.GetInt(rs, "M_Warehouse_ID"), JdbcRead.GetString(rs, "ValueName"));
                    pickWarehouse.appendItem(kn.Name, kn.Key);
                }
            }
        }
        catch (Exception e)
        {
            log.Log(Compiere.Util.LogLevel.Severe, sql, e);
        }
    }   //  fillPicks

    /// <summary>Java <c>onEvent(Event e)</c>: tab selection into the grid tab or the mode combo builds the grid; OK
    /// builds it on the selection tab and finishes it (<see cref="gridOK"/>) on the grid tab; Cancel closes the form.
    /// Accepts a <see cref="ZkEvent"/>, a raw target component, or the confirm-panel action id string.</summary>
    public override void onEvent(object? e)
    {
        object? target = e;
        if (e is ZkEvent zkEvent)
            target = zkEvent.getTarget();

        if (target is string targetId)
        {
            if (targetId == ConfirmPanel.A_OK || targetId == ConfirmPanel.A_CANCEL)
                target = confirmPanel.getButton(targetId);
        }

        if (target is Tab)
        {
            if (tabbox.getSelectedIndex() == 1)
                createGrid();
        }
        else if (ReferenceEquals(target, modeCombo) || (target is string modeId && modeId == "Mode"))
            createGrid();
        else
        {
            string? id = target is Button targetButton ? targetButton.getId()
                : target is ConfirmPanel targetPanel ? targetPanel.getId()
                : target as string;
            if (id == ConfirmPanel.A_OK)
            {
                if (tabbox.getSelectedIndex() == 0)
                    createGrid();
                else
                    gridOK();
            }
            else if (id == ConfirmPanel.A_CANCEL)
                onClose();
        }
    }   //  actionPerformed

    /// <summary>Java <c>gridOK()</c>: creates the PO (empty in Java), updates prices (empty in Java) or closes. Because
    /// MODE_PO == MODE_VIEW == 0 in Java, mode 0 follows the empty createPO branch and resets the combo to view.</summary>
    private void gridOK()
    {
        int mode = modeCombo.getSelectedIndex();
        //  Create PO
        if (mode == MODE_PO)
        {
            createPO();
            modeCombo.setSelectedIndex(MODE_VIEW);
            return;
        }
        //  Update Prices
        else if (mode == MODE_PRICE)
        {
            updatePrices();
            modeCombo.setSelectedIndex(MODE_VIEW);
            return;
        }
        else if (mode == MODE_VIEW)
        {
            //  View mode: fall through to onClose as in Java.
        }
        onClose();
    }   //  gridOK

    /// <summary>Placeholder for the PO generation Java leaves empty (Java <c>createPO()</c>).</summary>
    private void createPO()
    {
    }

    /// <summary>Placeholder for the price update Java leaves empty (Java <c>updatePrices()</c>).</summary>
    private void updatePrices()
    {
    }

    /// <summary>Java <c>createGrid()</c>: resolves the selected attribute values, rebuilds the grid view (corner
    /// description, column/row labels and product cells) and selects the attribute-grid tab.</summary>
    private void createGrid()
    {
        if (attributeCombo1 == null || m_setting)
            return;     //  init

        object? attr1 = attributeCombo1.getSelectedItem()?.Value;
        object? attr2 = attributeCombo2?.getSelectedItem()?.Value;

        if (Equals(attr1, attr2))
        {
            FDialog.warn(m_WindowNo, "Same Attribute Selected", getTitle());
            log.Warning("Same Attribute Selected");
            tabbox.setSelectedIndex(0);
            return;
        }
        m_setting = true;
        m_M_PriceList_Version_ID = 0;

        ListItem? pl = pickPriceList.getSelectedItem();
        if (pl != null)
            m_M_PriceList_Version_ID = int.Parse(pl.Value!.ToString()!, CultureInfo.InvariantCulture);
        m_M_Warehouse_ID = 0;
        ListItem? wh = pickWarehouse.getSelectedItem();
        if (wh != null)
            m_M_Warehouse_ID = int.Parse(wh.Value!.ToString()!, CultureInfo.InvariantCulture);

        //  x dimension
        int noOfCols = 2;
        int indexAttr1 = 0;
        MAttributeValue?[]? xValues = null;
        if (attr1 != null)
        {
            int value = int.Parse(attr1.ToString()!, CultureInfo.InvariantCulture);
            for (int i = 0; i < m_attributes!.Length; i++)
            {
                if (getKeyNamePair(m_attributes[i]).Key == value)
                {
                    xValues = m_attributes[i].GetMAttributeValues();
                    indexAttr1 = i;
                    break;
                }
            }
        }
        if (xValues != null)
            noOfCols = xValues.Length;

        //  y dimension
        int noOfRows = 2;
        int indexAttr2 = 0;
        MAttributeValue?[]? yValues = null;
        if (attr2 != null)
        {
            int value = int.Parse(attr2.ToString()!, CultureInfo.InvariantCulture);
            for (int i = 0; i < m_attributes!.Length; i++)
            {
                if (getKeyNamePair(m_attributes[i]).Key == value)
                {
                    yValues = m_attributes[i].GetMAttributeValues();
                    indexAttr2 = i;
                    break;
                }
            }
        }

        if (yValues != null)
            noOfRows = yValues.Length;

        gridView.getChildren().Clear();

        Rows rows = new Rows();
        gridView.appendChild(rows);

        log.Info("Rows=" + noOfRows + " - Cols=" + noOfCols);
        for (int rowIndex = 0; rowIndex < noOfRows; rowIndex++)
        {
            Row row = new Row();
            row.setWidth("100%");
            rows.appendChild(row);

            for (int colIndex = 0; colIndex < noOfCols; colIndex++)
            {
                MAttributeValue? xValue = null;
                if (xValues != null)
                    xValue = xValues[colIndex];
                MAttributeValue? yValue = null;
                if (yValues != null)
                    yValue = yValues[rowIndex];

                if (rowIndex == 0 && colIndex == 0)
                {
                    Vbox descr = new Vbox();
                    descr.setWidth("100%");
                    if (xValues != null)
                    {
                        Div div = new Div();
                        div.setAlign("right");
                        div.appendChild(new Label(m_attributes![indexAttr1].Name));
                        descr.appendChild(div);
                    }
                    if (yValues != null)
                        descr.appendChild(new Label(m_attributes![indexAttr2].Name));

                    row.appendChild(descr);
                }
                else if (rowIndex == 0)    //  column labels
                {
                    if (xValue != null)
                    {
                        Div div = new Div();
                        div.setAlign("center");
                        div.appendChild(new Label(xValue.Name));
                        row.appendChild(div);
                    }
                    else
                        row.appendChild(new Label());
                }
                else if (colIndex == 0)    //  row labels
                {
                    if (yValue != null)
                        row.appendChild(new Label(yValue.Name));
                    else
                        row.appendChild(new Label());
                }
                else
                {
                    row.appendChild(getGridElement(xValue, yValue));
                }
            }
        }

        tabbox.setSelectedIndex(1);
        m_setting = false;
    }   //  createGrid

    /// <summary>Java <c>getGridElement(MAttributeValue, MAttributeValue)</c>: builds one cell panel with the active
    /// products carrying the selected x/y attribute values (SQL with M_AttributeInstance sub-selects and role access
    /// SQL) and adds each product through <see cref="addProduct"/>.</summary>
    /// <param name="xValue">X value, or <see langword="null"/>.</param>
    /// <param name="yValue">Y value, or <see langword="null"/>.</param>
    /// <returns>Panel with Info.</returns>
    private Panel getGridElement(MAttributeValue? xValue, MAttributeValue? yValue)
    {
        Panel element = new Panel();
        element.setStyle("border-width: thin; border-color: black;");

        string sql = "SELECT * FROM M_Product WHERE IsActive='Y'";
        //  Product Attributes
        if (xValue != null)
            sql += " AND M_AttributeSetInstance_ID IN "
                + "(SELECT M_AttributeSetInstance_ID "
                + "FROM M_AttributeInstance "
                + "WHERE M_Attribute_ID=" + xValue.M_Attribute_ID
                + " AND M_AttributeValue_ID=" + xValue.M_AttributeValue_ID + ")";
        if (yValue != null)
            sql += " AND M_AttributeSetInstance_ID IN "
                + "(SELECT M_AttributeSetInstance_ID "
                + "FROM M_AttributeInstance "
                + "WHERE M_Attribute_ID=" + yValue.M_Attribute_ID
                + " AND M_AttributeValue_ID=" + yValue.M_AttributeValue_ID + ")";
        sql = MRole.GetDefault().AddAccessSQL(sql, "M_Product",
            MRole.SQL_NOTQUALIFIED, MRole.SQL_RO);
        int noProducts = 0;
        try
        {
            using var pstmt = DB.PrepareStatement(sql);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                MProduct product = new MProduct(Env.GetCtx(), rs, null);
                addProduct(element, product);
                noProducts++;
            }
        }
        catch (Exception e)
        {
            log.Log(Compiere.Util.LogLevel.Severe, sql, e);
        }

        int mode = modeCombo.getSelectedIndex();
        //  No Products
        if (noProducts == 0 && mode == MODE_VIEW)
        {
            //  CButton button = ConfirmPanel.createNewButton(true);
            //  button.addActionListener(this);
            //  element.add(button);
        }
        else    //  Additional Elements
        {
            if (mode == MODE_PRICE)
            {
                //  Price Field
            }
            else if (mode == MODE_PO)
            {
                //  Qty Field
            }
        }
        return element;
    }   //  getGridElement

    /// <summary>Java <c>addProduct(Panel, MProduct)</c>: adds the product value and formatted price (when a price-list
    /// version is selected) plus the product name and formatted available quantity (when a warehouse is selected).</summary>
    /// <param name="element">panel.</param>
    /// <param name="product">product.</param>
    private void addProduct(Panel element, MProduct product)
    {
        int M_Product_ID = product.M_Product_ID;
        Vbox pe = new Vbox();
        pe.setStyle("border-width: thin; border-color: blue;");

        //  Product Value - Price
        pe.appendChild(new Label(product.Value));
        string formatted = "";
        if (m_M_PriceList_Version_ID != 0)
        {
            MProductPrice? pp = MProductPrice.Get(Env.GetCtx(), m_M_PriceList_Version_ID, M_Product_ID, null);
            if (pp != null)
            {
                decimal price = pp.PriceStd ?? 0m;
                formatted = m_price.Format(price);
            }
            else
                formatted = "-";
        }
        pe.appendChild(new Label(formatted));

        //  Product Name - Qty
        pe.appendChild(new Label(product.Name));
        formatted = "";
        if (m_M_Warehouse_ID != 0)
        {
            decimal? qty = MStorage.GetQtyAvailable(m_M_Warehouse_ID, M_Product_ID, 0, null);
            if (qty == null)
                formatted = "-";
            else
                formatted = m_qty.Format(qty.Value);
        }
        pe.appendChild(new Label(formatted));
        //
        element.appendChild(pe);
    }   //  addProduct

    /// <summary>Java <c>onClose()</c>: closes the form window (ZK Window close) — mapped to closing the active desktop
    /// window through <see cref="SessionManager.getAppDesktop"/> as in the other ported ZK forms.</summary>
    public void onClose() => dispose();

    /// <summary>Java <c>dispose()</c> (the override is commented out in Java; the inherited ZK Window dispose is kept
    /// here): closes the active desktop window when one is registered.</summary>
    public override void dispose()
    {
        base.dispose();
        if (SessionManager.getAppDesktop() is org.adempiere.webui.desktop.IDesktop desktop)
        {
            _ = desktop.closeActiveWindow();
        }
    }   //  dispose

    /// <summary>Stand-in for the ZK <c>Div</c> (alignment + children) used by the selection layout and the grid
    /// header labels.</summary>
    private sealed class Div : HtmlBasedComponent
    {
        /// <summary>Alignment (Java ZK <c>getAlign()</c>/<c>setAlign(String)</c>).</summary>
        public string? Align { get; private set; }

        /// <summary>Java ZK <c>setAlign(String)</c>.</summary>
        public void setAlign(string? align) => Align = align;

        /// <summary>Java ZK <c>getAlign()</c>.</summary>
        public string? getAlign() => Align;
    }
}
