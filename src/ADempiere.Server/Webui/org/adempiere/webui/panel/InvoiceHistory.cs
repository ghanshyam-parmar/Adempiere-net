using System.Data.Common;
using Compiere.Model.Documents;
using Compiere.Util;
using org.adempiere.webui.@event;
using org.adempiere.webui.apps;
using Component = org.adempiere.webui.component;
using LogLevel = Compiere.Util.LogLevel;

namespace org.adempiere.webui.panel;

/// <summary>
/// Price History for BPartner/Product: the invoice history window. Port of
/// <c>org.adempiere.webui.panel.InvoiceHistory</c> (940 J), which is based on
/// <c>org.compiere.apps.search.InvoiceHistory</c> written by Jorg Janke.
/// </summary>
/// <remarks>
/// <para><b>Ported:</b> the whole class: the constructor (<c>setTitle</c>, logging, <c>setHeight("600px")</c>,
/// <c>setWidth("900px")</c>, <c>setSizable(true)</c>, <c>jbInit</c>, <c>dynInit</c>, <c>AEnv.showCenterWindow</c>),
/// <c>jbInit</c> (label, tabs + tab panels, confirm panel, border layout regions), <c>dynInit</c> (price-history
/// columns/rows/classes), <c>queryProduct</c>, <c>queryBPartner</c>, <c>fillTable</c> (with the discount computation and
/// the <see cref="MPriceList.GetStandardPrecision"/> rounding), <c>fillLabel</c>, <c>onEvent</c> (OK closes; a selected
/// tab lazily loads its table), <c>initOrderPriceHistoryTab</c>, <c>initReservedOrderedTab</c> (including the
/// <c>PP_Order</c> and <c>DD_Order</c> UNION branches), <c>initUnconfirmedTab</c> and <c>initAtpTab</c> (M_Storage plus
/// the C_Order / DD_Order / PP_Order UNION branches and the running ATP total). All six SQL texts are kept verbatim.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item>ZK widgets are the port's component stand-ins (<see cref="Component.Window"/>, <see cref="Component.Label"/>,
/// <see cref="Component.ConfirmPanel"/>, <see cref="Component.Tabbox"/>/<see cref="Component.Tabs"/>/<see cref="Component.Tab"/>/
/// <see cref="Component.Tabpanels"/>/<see cref="Component.Tabpanel"/>, <see cref="Component.Borderlayout"/>/
/// <see cref="Component.North"/>/<see cref="Component.Center"/>/<see cref="Component.South"/>,
/// <see cref="Component.ListboxFactory"/>/<see cref="Component.WListbox"/>, <see cref="Component.ListModelTable{T}"/>).
/// ZK DOM rendering, client-side sizing and tab selection are not ported; the structure, sizes and selected index are
/// kept as state.</item>
/// <item>The ZK <c>Window</c> members this class uses on itself (<c>setTitle</c>, <c>setWidth</c>/<c>setHeight</c>,
/// <c>setSizable</c>, <c>appendChild</c>/<c>getChildren</c>) are the ported <see cref="Component.Window"/> members;
/// the window size, sizability and children are kept as state only (no ZK rendering).</item>
/// <item><c>Vector&lt;Vector&lt;Object&gt;&gt;</c> → <see cref="List{T}"/> of <see cref="List{T}"/> of <c>object?</c>.
/// Java's <c>new ListModelTable(data)</c> wraps the row vectors directly; the port's generic
/// <see cref="Component.ListModelTable{T}"/> is row-array based, so <see cref="newModel"/> copies the rows into a model
/// sized to the column headers (<c>setNoColumns</c>/<c>setNoRows</c>/<c>setDataAt</c>). <c>setData(model, columnNames)</c>,
/// <c>setColumnClass(index, class, readOnly)</c> and <c>autoSize()</c> are the stand-in's own members.</item>
/// <item><c>BigDecimal</c> → <see cref="decimal"/> (nullable), <c>Timestamp</c> → <see cref="DateTime"/>?,
/// <c>Double</c> → <see cref="double"/>, <c>Boolean</c> → <see cref="bool"/>, <c>String</c> → <see cref="string"/>,
/// and the <c>setColumnClass</c> class literals become <see cref="Type"/> values. <c>Env.ZERO</c> is not declared by the
/// ported <see cref="Env"/>, so a decimal zero is written as <c>0m</c>; <c>rs.getBigDecimal</c>/<c>getString</c>/
/// <c>getTimestamp</c>/<c>getInt</c> and the null-coalescing <c>getDouble</c> go through <see cref="JdbcRead"/> /
/// <see cref="DbDataReader"/> with JDBC's 1-based ordinals converted to 0-based. <c>new BigDecimal(double)</c> + <c>scale()</c>
/// becomes a <c>(decimal)</c> cast + <see cref="decimalPlaces"/> and <c>setScale(precision, RoundingMode.HALF_UP)</c> is
/// <see cref="Math.Round(decimal, int, MidpointRounding)"/> with <see cref="MidpointRounding.AwayFromZero"/>.</item>
/// <item><c>PreparedStatement</c>/<c>ResultSet</c> → <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?, int, int)"/>
/// (0-based positional parameter list), a <see cref="DbDataReader"/> and <c>using</c> scopes for <c>DB.close</c>; the
/// SQL errors caught as <c>SQLException</c> become <c>catch (Exception)</c>, logged with <see cref="CLogger"/> and an
/// empty result set, as in Java. <c>MPriceList.getStandardPrecision</c> → <see cref="MPriceList.GetStandardPrecision"/>.</item>
/// <item><c>CLogMgt.isLevelFine()</c> → <see cref="CLogMgt.IsEnabled"/> with <see cref="LogLevel.Fine"/> (the ported
/// <see cref="CLogMgt"/> has no dedicated <c>isLevelFine</c> member); <c>log.config/fine/log(Level.SEVERE, ...)</c> →
/// <see cref="CLogger.Config"/>/<see cref="CLogger.Fine"/>/<see cref="CLogger.Log"/> with <see cref="LogLevel.Severe"/>.</item>
/// <item>ZK events: <c>Events.ON_SELECT</c> is the string <c>"onSelect"</c>; <see cref="onEvent"/> accepts a
/// <see cref="ZkEvent"/> (or the raw target): the target may be the ported OK button (or its id string) and a selected
/// <see cref="Component.Tab"/> for the <c>onSelect</c> dispatch. <c>tabbox.addEventListener</c> now records the listener
/// in <see cref="Component.Tabbox.eventListeners"/>; there is no ZK client push, so tab selection must be dispatched by
/// calling <see cref="onEvent"/> after <c>tabbox.setSelectedIndex</c>, and a tab click only loads when its <see cref="Component.Tab"/>
/// is the event target (as in the Java <c>component instanceof Tab</c> test). <c>confirmPanel.addActionListener(this)</c>
/// registers this instance on the OK button; the stand-in stores the listener (no live browser dispatch).</item>
/// <item><c>AEnv.showCenterWindow(parent, this)</c> → the ported <see cref="AEnv.showCenterWindow"/> (itself a no-op
/// stand-in); <c>dispose()</c> → the ported <see cref="Component.Window.dispose"/> which marks the window disposed.
/// The constructor keeps the previous stub's one-argument call shape by giving the four ids default values of 0.</item>
/// </list>
/// <para><b>Preserved Java quirks (verbatim, not fixed):</b></para>
/// <list type="bullet">
/// <item><c>queryProduct</c> builds both of its SQL statements with a <c>?</c> placeholder (<c>i.C_BPartner_ID=?</c> /
/// <c>o.C_BPartner_ID=?</c>) while <c>fillTable(sql, parameter)</c> only logs the parameter and does not bind it
/// (Java <c>DB.prepareStatement(sql, null)</c> + <c>executeQuery()</c>). The port keeps that body: the placeholder is
/// left unbound and the port's parameter binder therefore rejects the statement, the catch logs it and the tab shows no
/// rows - the same observable outcome as the Java SQLException. The <c>fillTable</c> parameter is the bpartner/product
/// id for the log line only, exactly as in Java.</item>
/// <item><c>queryBPartner</c> inlines <c>m_M_Product_ID</c> in the SQL; the <c>PP_Order</c>/<c>DD_Order</c> UNION
/// branches use the aliases and predicates exactly as written (including <c>MANUFACTURING ORDER</c> reserved reading
/// <c>PP_Order_BOMLine.QtyReserved</c> and the <c>ol.M_Warehouse_ID</c> column that the distribution-order reserved
/// branch does not itself join); <c>initAtpTab</c>'s storage query binds its optional warehouse/ASI parameters
/// sequentially (Java calls <c>setInt(2/3, ...)</c> in the same order; the port lists only the present ones so an ASI
/// without a warehouse still binds).</item>
/// <item><c>initUnconfirmedTab</c> sets column classes for columns 0-4 only (Warehouse has no <c>setColumnClass</c>
/// call), and the storage rows of the ATP tab store <c>null</c> in the BPartner/DocumentNo cells while the order rows
/// fill them; kept as in Java.</item>
/// </list>
/// </remarks>
public class InvoiceHistory : Component.Window
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>; .NET serialization is not used).</summary>
    private const long serialVersionUID = -7426909865199278220L;

    private int m_C_BPartner_ID;
    private int m_M_Product_ID;
    private int m_M_Warehouse_ID;
    private int m_M_AttributeSetInstance_ID;

    /// <summary>Logger (Java <c>static CLogger log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(InvoiceHistory));

    private readonly Component.Label label = new();

    private readonly Component.ConfirmPanel confirmPanel = new();

    private readonly Component.Tabbox tabbox = new();

    private readonly Component.Tabpanel pricePane = new();

    private readonly Component.WListbox m_tablePrice = Component.ListboxFactory.newDataTable();
    private Component.ListModelTable<object?>? m_modelPrice;

    private readonly Component.Tabpanel orderPricePane = new();
    private readonly Component.WListbox m_tableOrderPrice = Component.ListboxFactory.newDataTable();
    private Component.ListModelTable<object?>? m_modelOrderPrice;

    private readonly Component.Tabpanel reservedPane = new();
    private readonly Component.WListbox m_tableReserved = Component.ListboxFactory.newDataTable();
    private Component.ListModelTable<object?>? m_modelReserved;

    private readonly Component.Tabpanel orderedPane = new();
    private readonly Component.WListbox m_tableOrdered = Component.ListboxFactory.newDataTable();
    private Component.ListModelTable<object?>? m_modelOrdered;

    private readonly Component.Tabpanel unconfirmedPane = new();
    private readonly Component.WListbox m_tableUnconfirmed = Component.ListboxFactory.newDataTable();
    private Component.ListModelTable<object?>? m_modelUnconfirmed;

    private readonly Component.Tabpanel atpPane = new();
    private readonly Component.WListbox m_tableAtp = Component.ListboxFactory.newDataTable();
    private Component.ListModelTable<object?>? m_modelAtp;

    /// <summary>
    /// Constructor (Java <c>InvoiceHistory(Window parent, int C_BPartner_ID, int M_Product_ID, int M_Warehouse_ID,
    /// int M_AttributeSetInstance_ID)</c>): builds and shows the window and loads the price-history tab. The four ids
    /// default to 0 so the previous stub call <c>new InvoiceHistory(parent)</c> keeps compiling.
    /// </summary>
    /// <param name="parent">parent window.</param>
    /// <param name="C_BPartner_ID">business partner, or 0.</param>
    /// <param name="M_Product_ID">product, or 0.</param>
    /// <param name="M_Warehouse_ID">warehouse, or 0.</param>
    /// <param name="M_AttributeSetInstance_ID">attribute set instance, or 0.</param>
    public InvoiceHistory(Component.Window? parent,
        int C_BPartner_ID = 0, int M_Product_ID = 0, int M_Warehouse_ID = 0, int M_AttributeSetInstance_ID = 0)
    {
        setTitle(Msg.GetMsg(Env.GetCtx(), "PriceHistory"));
        log.Config("C_BPartner_ID=" + C_BPartner_ID
            + ", M_Product_ID=" + M_Product_ID
            + ", M_Warehouse_ID=" + M_Warehouse_ID
            + ", M_AttributeSetInstance_ID=" + M_AttributeSetInstance_ID);
        m_C_BPartner_ID = C_BPartner_ID;
        m_M_Product_ID = M_Product_ID;
        m_M_Warehouse_ID = M_Warehouse_ID;
        m_M_AttributeSetInstance_ID = M_AttributeSetInstance_ID;
        setHeight("600px");
        setWidth("900px");
        setSizable(true);
        try
        {
            jbInit();
            dynInit();
        }
        catch (Exception ex)
        {
            log.Log(LogLevel.Severe, string.Empty, ex);
        }

        AEnv.showCenterWindow(parent, this);
    }   //  InvoiceHistory

    /// <summary>Static init (Java <c>jbInit</c>): the label, the five (or six, when a product is known) tabs with their
    /// list boxes, the confirm panel and the border layout.</summary>
    private void jbInit()
    {
        label.setText("Label");

        var tabs = new Component.Tabs();
        tabbox.appendChild(tabs);

        var tabpanels = new Component.Tabpanels();
        tabbox.appendChild(tabpanels);

        tabs.appendChild(new Component.Tab(Msg.GetMsg(Env.GetCtx(), "PriceHistory")));
        tabs.appendChild(new Component.Tab(Msg.Translate(Env.GetCtx(), "OrderPriceHistory")));
        tabs.appendChild(new Component.Tab(Msg.Translate(Env.GetCtx(), "QtyReserved")));
        tabs.appendChild(new Component.Tab(Msg.Translate(Env.GetCtx(), "QtyOrdered")));
        tabs.appendChild(new Component.Tab(Msg.GetMsg(Env.GetCtx(), "QtyUnconfirmed")));

        if (m_M_Product_ID != 0)
        {
            tabs.appendChild(new Component.Tab(Msg.GetMsg(Env.GetCtx(), "ATP")));
        }

        pricePane.setHeight("100%");
        pricePane.appendChild(m_tablePrice);
        tabpanels.appendChild(pricePane);

        orderPricePane.setHeight("100%");
        orderPricePane.appendChild(m_tableOrderPrice);
        tabpanels.appendChild(orderPricePane);

        reservedPane.setHeight("100%");
        reservedPane.appendChild(m_tableReserved);
        tabpanels.appendChild(reservedPane);

        orderedPane.setHeight("100%");
        orderedPane.appendChild(m_tableOrdered);
        tabpanels.appendChild(orderedPane);

        unconfirmedPane.setHeight("100%");
        unconfirmedPane.appendChild(m_tableUnconfirmed);
        tabpanels.appendChild(unconfirmedPane);

        if (m_M_Product_ID != 0)
        {
            atpPane.setHeight("100%");
            atpPane.appendChild(m_tableAtp);
            tabpanels.appendChild(atpPane);
        }

        tabbox.setSelectedIndex(0);
        tabbox.addEventListener("onSelect", this);
        confirmPanel.addActionListener(this);

        var borderlayout = new Component.Borderlayout();
        borderlayout.setWidth("100%");
        borderlayout.setHeight("100%");
        borderlayout.setStyle("border: none; position: relative");
        this.appendChild(borderlayout);

        var north = new Component.North();
        north.setStyle("border: none");
        borderlayout.appendChild(north);
        north.appendChild(label);

        var center = new Component.Center();
        center.setStyle("border: none");
        center.setAutoscroll(true);
        center.setFlex(true);
        borderlayout.appendChild(center);
        center.appendChild(tabbox);

        var south = new Component.South();
        south.setStyle("border: none");
        borderlayout.appendChild(south);
        south.appendChild(confirmPanel);
    }   //  jbInit

    /// <summary>Dynamic init for the price tab (Java <c>dynInit</c>): fills the price-history table and returns whether
    /// it has any rows.</summary>
    /// <returns>whether <c>data.size() != 0</c>.</returns>
    private bool dynInit()
    {
        //  Header
        var columnNames = new List<string>();
        columnNames.Add(Msg.Translate(Env.GetCtx(), m_C_BPartner_ID == 0 ? "C_BPartner_ID" : "M_Product_ID"));
        columnNames.Add(Msg.Translate(Env.GetCtx(), "PriceActual"));
        columnNames.Add(Msg.Translate(Env.GetCtx(), "QtyInvoiced"));
        columnNames.Add(Msg.Translate(Env.GetCtx(), "Discount"));
        columnNames.Add(Msg.Translate(Env.GetCtx(), "DocumentNo"));
        columnNames.Add(Msg.Translate(Env.GetCtx(), "DateInvoiced"));
        columnNames.Add(Msg.Translate(Env.GetCtx(), "AD_Org_ID"));

        //  Fill Data
        var data = m_C_BPartner_ID == 0
            ? queryBPartner(true)       //  BPartner of Product
            : queryProduct(true);       //  Product of BPartner

        //  Table
        var model = newModel(data, columnNames.Count);
        m_modelPrice = model;
        m_tablePrice.setData(model, columnNames);
        //
        m_tablePrice.setColumnClass(0, typeof(string), true);       //  Product/Partner
        m_tablePrice.setColumnClass(1, typeof(double), true);       //  Price
        m_tablePrice.setColumnClass(2, typeof(double), true);       //  Quantity
        m_tablePrice.setColumnClass(3, typeof(decimal), true);      //  Discount (%) to limit precision
        m_tablePrice.setColumnClass(4, typeof(string), true);       //  DocNo
        m_tablePrice.setColumnClass(5, typeof(DateTime), true);     //  Date
        m_tablePrice.setColumnClass(6, typeof(string), true);       //  Org
        //
        m_tablePrice.autoSize();
        //

        return data.Count != 0;
    }   //  dynInit

    /// <summary>Builds the port's row model from the query rows (Java <c>new ListModelTable(data)</c>, whose rows are
    /// the data vectors themselves). The port's generic model stores fixed-size row arrays, so the rows are copied into
    /// a model of <paramref name="columnCount"/> columns.</summary>
    /// <param name="data">the row vectors.</param>
    /// <param name="columnCount">the number of column headers.</param>
    /// <returns>the model.</returns>
    private static Component.ListModelTable<object?> newModel(List<List<object?>> data, int columnCount)
    {
        var model = new Component.ListModelTable<object?>();
        model.setNoColumns(columnCount);
        model.setNoRows(data.Count);
        for (var row = 0; row < data.Count; row++)
        {
            var line = data[row];
            for (var col = 0; col < line.Count && col < columnCount; col++)
            {
                model.setDataAt(line[col], row, col);
            }
        }

        return model;
    }

    /// <summary>Gets the info for the product for a given business partner (Java <c>queryProduct</c>).</summary>
    /// <param name="isInvoicePrice">whether invoiced prices (otherwise order prices) are read.</param>
    /// <returns>the rows.</returns>
    private List<List<object?>> queryProduct(bool isInvoicePrice)
    {
        string sql;
        if (isInvoicePrice)
        {
            //  for Invoice Price
            sql = "SELECT p.Name,l.PriceActual,l.PriceList,l.QtyInvoiced,"        //  1,2,3,4
                + "i.DateInvoiced,dt.PrintName || ' ' || i.DocumentNo As DocumentNo,"    //  5,6
                + "o.Name, "                                                             //  7
                + "NULL, i.M_PriceList_ID "                                              //  8,9
                + "FROM C_Invoice i"
                + " INNER JOIN C_InvoiceLine l ON (i.C_Invoice_ID=l.C_Invoice_ID)"
                + " INNER JOIN C_DocType dt ON (i.C_DocType_ID=dt.C_DocType_ID)"
                + " INNER JOIN AD_Org o ON (i.AD_Org_ID=o.AD_Org_ID)"
                + " INNER JOIN M_Product p  ON (l.M_Product_ID=p.M_Product_ID) "
                + "WHERE i.C_BPartner_ID=? "
                + " ORDER BY i.DateInvoiced DESC";
        }
        else
        {
            //  for Order Price
            sql = "SELECT p.Name, ol.PriceActual, ol.PriceList, ol.QtyOrdered, o.DateOrdered, "    //  1,2,3,4,5
                + " dt.PrintName || ' ' || o.DocumentNo As DocumentNo, org.Name, NULL, o.M_PriceList_ID "    //  6,7,8,9
                + "FROM C_Order o "
                + "INNER JOIN C_OrderLine ol ON (o.C_Order_ID=ol.C_Order_ID) "
                + "INNER JOIN C_DocType dt ON (o.C_DocType_ID=dt.C_DocType_ID) "
                + "INNER JOIN AD_Org org ON (o.AD_Org_ID=o.AD_Org_ID) "
                + "INNER JOIN M_Product p ON (ol.M_Product_ID=p.M_Product_ID) "
                + "WHERE o.C_BPartner_ID=? "
                + "ORDER BY o.DateOrdered DESC";
        }

        var data = fillTable(sql, m_C_BPartner_ID);

        sql = "SELECT Name from C_BPartner WHERE C_BPartner_ID=?";
        fillLabel(sql, m_C_BPartner_ID);
        return data;
    }   //  queryProduct

    /// <summary>Gets the info for the business partners for a given product (Java <c>queryBPartner</c>).</summary>
    /// <param name="isInvoicePrice">whether invoiced prices (otherwise order prices) are read.</param>
    /// <returns>the rows.</returns>
    private List<List<object?>> queryBPartner(bool isInvoicePrice)
    {
        string sql;
        if (isInvoicePrice)
        {
            //  for Invoice Price
            sql = "SELECT bp.Name,l.PriceActual,l.PriceList,l.QtyInvoiced,"       //  1,2,3,4
                + "i.DateInvoiced,dt.PrintName || ' ' || i.DocumentNo As DocumentNo,"    //  5,6
                + "o.Name,"                                                              //  7
                + "NULL, i.M_PriceList_ID"                                               //  8,9
                + " FROM C_Invoice i"
                + " INNER JOIN C_InvoiceLine l ON (i.C_Invoice_ID=l.C_Invoice_ID)"
                + " INNER JOIN C_DocType dt ON (i.C_DocType_ID=dt.C_DocType_ID)"
                + " INNER JOIN AD_Org o ON (i.AD_Org_ID=o.AD_Org_ID)"
                + " INNER JOIN C_BPartner bp ON (i.C_BPartner_ID=bp.C_BPartner_ID) "
                + "WHERE l.M_Product_ID=" + m_M_Product_ID
                + " ORDER BY i.DateInvoiced DESC";
        }
        else
        {
            //  for Order Price
            sql = "SELECT bp.Name, ol.PriceActual, ol.PriceList, ol.QtyOrdered, o.DateOrdered, "    //  1,2,3,4,5
                + " dt.PrintName || ' ' || o.DocumentNo As DocumentNo, org.Name, NULL, o.M_PriceList_ID "    //  6,7,8,9
                + " FROM C_Order o "
                + " INNER JOIN C_OrderLine ol ON (o.C_Order_ID = ol.C_Order_ID) "
                + " INNER JOIN C_DocType dt ON (o.C_DocType_ID = dt.C_DocType_ID) "
                + " INNER JOIN AD_Org org ON (o.AD_Org_ID = org.AD_Org_ID) "
                + " INNER JOIN C_BPartner bp ON (o.C_BPartner_ID = bp.C_BPartner_ID) "
                + " WHERE ol.M_Product_ID=" + m_M_Product_ID
                + " ORDER BY o.DateOrdered DESC";
        }

        var data = fillTable(sql, m_M_Product_ID);

        sql = "SELECT Name from M_Product WHERE M_Product_ID=?";
        fillLabel(sql, m_M_Product_ID);
        return data;
    }   //  queryBPartner

    /// <summary>Fills the rows from a query (Java <c>fillTable</c>): 0-Name, 1-PriceActual, 2-Qty, 3-Discount,
    /// 4-DocumentNo, 5-Date, 6-Org/Warehouse. The discount is read from column 8 when present, otherwise computed from
    /// PriceList/PriceActual and rounded to the price list's standard precision.</summary>
    /// <param name="sql">the query.</param>
    /// <param name="parameter">the parameter (logged only, exactly as in Java: the SQL is executed unbound).</param>
    /// <returns>the rows.</returns>
    private List<List<object?>> fillTable(string sql, int parameter)
    {
        log.Fine(sql + "; Parameter=" + parameter);
        var data = new List<List<object?>>();
        try
        {
            using var pstmt = DB.PrepareStatement(sql, parameters: null);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var line = new List<object?>(6);
                //  0-Name, 1-PriceActual, 2-QtyInvoiced, 3-Discount, 4-DocumentNo, 5-DateInvoiced
                line.Add(JdbcRead.GetString(rs, 0));                    //  Name
                line.Add(JdbcRead.GetDecimal(rs, 1));                   //  Price
                line.Add(rs.IsDBNull(3) ? 0d : rs.GetDouble(3));        //  Qty
                var discountBD = JdbcRead.GetDecimal(rs, 7);
                if (discountBD is null)
                {
                    var priceList = rs.IsDBNull(2) ? 0d : rs.GetDouble(2);
                    var priceActual = rs.IsDBNull(1) ? 0d : rs.GetDouble(1);
                    if (priceList != 0)
                    {
                        discountBD = (decimal)((priceList - priceActual) / priceList * 100);
                        //  Rounding:
                        var precision = MPriceList.GetStandardPrecision(Env.GetCtx(), JdbcRead.GetInt(rs, 8));
                        if (decimalPlaces(discountBD.Value) > precision)
                        {
                            discountBD = Math.Round(discountBD.Value, precision, MidpointRounding.AwayFromZero);
                        }
                    }
                    else
                    {
                        discountBD = 0m;
                    }
                }

                line.Add(discountBD);                                   //  Discount
                line.Add(JdbcRead.GetString(rs, 5));                    //  DocNo
                line.Add(JdbcRead.GetTimestamp(rs, 4));                 //  Date
                line.Add(JdbcRead.GetString(rs, 6));                    //  Org/Warehouse
                data.Add(line);
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }

        log.Fine("#" + data.Count);
        return data;
    }   //  fillTable

    /// <summary>Returns the number of digits after the decimal point (Java <c>BigDecimal.scale()</c>).</summary>
    /// <param name="value">the value.</param>
    /// <returns>the scale.</returns>
    private static int decimalPlaces(decimal value) => (decimal.GetBits(value)[3] >> 16) & 0xFF;

    /// <summary>Sets the label to the product or business partner name (Java <c>fillLabel</c>).</summary>
    /// <param name="sql">the query.</param>
    /// <param name="parameter">the key.</param>
    private void fillLabel(string sql, int parameter)
    {
        log.Fine(sql + "; Parameter=" + parameter);
        var retValue = DB.GetSQLValueStringEx(null, sql, parameter);
        if (retValue is not null)
        {
            label.setText(retValue);
        }
    }   //  fillLabel

    /// <summary>Event listener (Java <c>onEvent</c>): the OK button closes the window; selecting a tab loads that tab's
    /// table on first use.</summary>
    /// <param name="e">the ZK event stand-in, or the raw event target (OK button, its id, or a <see cref="Component.Tab"/>).</param>
    public void onEvent(object? e)
    {
        var component = e is ZkEvent zkEvent ? zkEvent.getTarget() : e;

        if (ReferenceEquals(component, confirmPanel.getButton(Component.ConfirmPanel.A_OK))
            || (component is string id && id == Component.ConfirmPanel.A_OK))
        {
            dispose();
        }
        else if (component is Component.Tab)
        {
            if (tabbox.getSelectedIndex() == 1)
            {
                initOrderPriceHistoryTab();
            }
            else if (tabbox.getSelectedIndex() == 2)
            {
                initReservedOrderedTab(true);
            }
            else if (tabbox.getSelectedIndex() == 3)
            {
                initReservedOrderedTab(false);
            }
            else if (tabbox.getSelectedIndex() == 4)
            {
                initUnconfirmedTab();
            }
            else if (tabbox.getSelectedIndex() == 5)
            {
                initAtpTab();
            }
        }
    }

    /// <summary>Queries the reserved/ordered tab (Java <c>initReservedOrderedTab</c>).</summary>
    /// <param name="reserved">true for reserved (QtyReserved, SO), false for ordered (QtyOrdered, PO).</param>
    private void initReservedOrderedTab(bool reserved)
    {
        //  Done already
        if (reserved && m_modelReserved is not null)
        {
            return;
        }

        if (!reserved && m_modelOrdered is not null)
        {
            return;
        }

        //  Header
        var columnNames = new List<string>();
        columnNames.Add(Msg.Translate(Env.GetCtx(), m_C_BPartner_ID == 0 ? "C_BPartner_ID" : "M_Product_ID"));
        columnNames.Add(Msg.Translate(Env.GetCtx(), "PriceActual"));
        columnNames.Add(Msg.Translate(Env.GetCtx(), reserved ? "QtyReserved" : "QtyOrdered"));
        columnNames.Add(Msg.Translate(Env.GetCtx(), "Discount"));
        columnNames.Add(Msg.Translate(Env.GetCtx(), "DocumentNo"));
        columnNames.Add(Msg.Translate(Env.GetCtx(), "DateOrdered"));
        columnNames.Add(Msg.Translate(Env.GetCtx(), "M_Warehouse_ID"));

        //  Fill Data
        string sql;
        if (m_C_BPartner_ID == 0)
        {
            sql = "SELECT bp.Name AS BPName, ol.PriceActual AS PriceActual ,ol.PriceList AS PriceList,ol.QtyReserved AS QtyReserved,"
                + "o.DateOrdered AS DateOrdered,dt.PrintName || ' ' || o.DocumentNo As DocumentNo, "
                + "w.Name AS WarehouseName,"
                + "ol.Discount AS Discount "                                                    //  8,9=M_PriceList_ID
                + "FROM C_Order o"
                + " INNER JOIN C_OrderLine ol ON (o.C_Order_ID=ol.C_Order_ID)"
                + " INNER JOIN C_DocType dt ON (o.C_DocType_ID=dt.C_DocType_ID)"
                + " INNER JOIN M_Warehouse w ON (ol.M_Warehouse_ID=w.M_Warehouse_ID)"
                + " INNER JOIN C_BPartner bp  ON (o.C_BPartner_ID=bp.C_BPartner_ID) "
                + "WHERE ol.QtyReserved<>0"
                + " AND ol.M_Product_ID=" + m_M_Product_ID
                + " AND o.IsSOTrx=" + (reserved ? "'Y'" : "'N'");
        }
        else
        {
            sql = "SELECT p.Name AS BPName, ol.PriceActual AS PriceActual,ol.PriceList AS PriceList,ol.QtyReserved AS QtyReserved,"
                + "o.DateOrdered AS DateOrdered,dt.PrintName || ' ' || o.DocumentNo As DocumentNo, "
                + "w.Name AS WarehouseName,"
                + "ol.Discount AS Discount "                                                    //  8,9=M_PriceList_ID
                + "FROM C_Order o"
                + " INNER JOIN C_OrderLine ol ON (o.C_Order_ID=ol.C_Order_ID)"
                + " INNER JOIN C_DocType dt ON (o.C_DocType_ID=dt.C_DocType_ID)"
                + " INNER JOIN M_Warehouse w ON (ol.M_Warehouse_ID=w.M_Warehouse_ID)"
                + " INNER JOIN M_Product p  ON (ol.M_Product_ID=p.M_Product_ID) "
                + "WHERE ol.QtyReserved<>0"
                + " AND o.C_BPartner_ID=" + m_C_BPartner_ID
                + " AND o.IsSOTrx=" + (reserved ? "'Y'" : "'N'");
        }

        if (reserved)
        {
            sql += " UNION ALL ";
            sql += "SELECT null AS BPName, 0 AS PriceActual,0 AS PriceList,ol.QtyReserved AS QtyReserved,"
                + "o.DateOrdered AS DateOrdered,dt.PrintName || ' ' || o.DocumentNo As DocumentNo, "
                + "w.Name AS WarehouseName,"
                + "0 AS Discount "                                                              //  8,9=M_PriceList_ID
                + "FROM PP_Order o"
                + " INNER JOIN PP_Order_BOMLine ol ON (o.PP_Order_ID=ol.PP_Order_ID)"
                + " INNER JOIN C_DocType dt ON (o.C_DocType_ID=dt.C_DocType_ID)"
                + " INNER JOIN M_Warehouse w ON (ol.M_Warehouse_ID=w.M_Warehouse_ID)"
                + " INNER JOIN M_Product p  ON (ol.M_Product_ID=p.M_Product_ID) "
                + "WHERE ol.QtyReserved<>0"
                + " AND ol.M_Product_ID=" + m_M_Product_ID;

            //  Distribution Order Reserved
            sql += " UNION ALL ";
            sql += "SELECT null AS BPName , 0 AS PriceActual ,0 AS PriceList , ol.QtyReserved AS QtyReserved,"
                + "o.DateOrdered AS DateOrdered ,dt.PrintName || ' ' || o.DocumentNo As DocumentNo, "
                + "w.Name AS WarehouseName,"
                + "0 AS Discount "                                                              //  8,9=M_PriceList_ID
                + "FROM DD_Order o"
                + " INNER JOIN DD_OrderLine ol ON (o.DD_Order_ID=ol.DD_Order_ID)"
                + " INNER JOIN C_DocType dt ON (o.C_DocType_ID=dt.C_DocType_ID)"
                + " INNER JOIN M_Locator l ON (l.M_Locator_ID = ol.M_LocatorTo_ID)"
                + " INNER JOIN M_Warehouse w ON (l.M_Warehouse_ID=w.M_Warehouse_ID)"
                + " INNER JOIN M_Product p  ON (ol.M_Product_ID=p.M_Product_ID) "
                + "WHERE ol.QtyReserved<>0"
                + " AND ol.M_Product_ID=" + m_M_Product_ID;
        }
        else
        {
            //  Manufacturing Order Ordered
            sql += " UNION ALL ";
            sql += "SELECT null AS BPName, 0 AS PriceActual,0 AS PriceList, o.QtyOrdered AS QtyReserved,"
                + "o.DateOrdered AS DateOrdered,dt.PrintName || ' ' || o.DocumentNo As DocumentNo, "
                + "w.Name AS WarehouseName,"
                + "0 AS Discount "                                                              //  8,9=M_PriceList_ID
                + "FROM PP_Order o"
                + " INNER JOIN C_DocType dt ON (o.C_DocType_ID=dt.C_DocType_ID)"
                + " INNER JOIN M_Warehouse w ON (o.M_Warehouse_ID=w.M_Warehouse_ID)"
                + " INNER JOIN M_Product p  ON (o.M_Product_ID=p.M_Product_ID) "
                + "WHERE o.QtyOrdered<>0"
                + " AND o.M_Product_ID=" + m_M_Product_ID;

            //  Distribution Order Ordered
            sql += " UNION ALL ";
            sql += "SELECT null AS BPName , 0 AS PriceActual ,0 AS PriceList ,ol.QtyOrdered - ol.QtyDelivered AS QtyReserved,"
                + "o.DateOrdered AS DateOrdered ,dt.PrintName || ' ' || o.DocumentNo As DocumentNo, "
                + "wf.Name AS WarehouseName,"
                + "0 AS Discount "                                                              //  8,9=M_PriceList_ID
                + "FROM DD_Order o"
                + " INNER JOIN DD_OrderLine ol ON (o.DD_Order_ID=ol.DD_Order_ID)"
                + " INNER JOIN C_DocType dt ON (o.C_DocType_ID=dt.C_DocType_ID)"
                + " INNER JOIN M_Locator lf on (lf.M_Locator_ID = ol.M_Locator_ID)"
                + " INNER JOIN M_Warehouse wf ON (lf.M_Warehouse_ID=wf.M_Warehouse_ID)"
                + " INNER JOIN M_Product p  ON (ol.M_Product_ID=p.M_Product_ID) "
                + "WHERE (ol.QtyOrdered - ol.QtyDelivered) <>0"
                + " AND ol.M_Product_ID=" + m_M_Product_ID;
        }

        sql += " ORDER BY DateOrdered";
        var data = fillTable(sql, m_C_BPartner_ID);    //  Product of BP

        //  Table
        if (reserved)
        {
            var reservedModel = newModel(data, columnNames.Count);
            m_modelReserved = reservedModel;
            m_tableReserved.setData(reservedModel, columnNames);
            //
            m_tableReserved.setColumnClass(0, typeof(string), true);       //  Product/Partner
            m_tableReserved.setColumnClass(1, typeof(decimal), true);      //  Price
            m_tableReserved.setColumnClass(2, typeof(double), true);       //  Quantity
            m_tableReserved.setColumnClass(3, typeof(decimal), true);      //  Discount (%)
            m_tableReserved.setColumnClass(4, typeof(string), true);       //  DocNo
            m_tableReserved.setColumnClass(5, typeof(DateTime), true);     //  Date
            m_tableReserved.setColumnClass(6, typeof(string), true);       //  Warehouse
            //
            m_tableReserved.autoSize();
        }
        else
        {
            var orderedModel = newModel(data, columnNames.Count);
            m_modelOrdered = orderedModel;
            m_tableOrdered.setData(orderedModel, columnNames);
            //
            m_tableOrdered.setColumnClass(0, typeof(string), true);        //  Product/Partner
            m_tableOrdered.setColumnClass(1, typeof(decimal), true);       //  Price
            m_tableOrdered.setColumnClass(2, typeof(double), true);        //  Quantity
            m_tableOrdered.setColumnClass(3, typeof(decimal), true);       //  Discount (%)
            m_tableOrdered.setColumnClass(4, typeof(string), true);        //  DocNo
            m_tableOrdered.setColumnClass(5, typeof(DateTime), true);      //  Date
            m_tableOrdered.setColumnClass(6, typeof(string), true);        //  Warehouse
            //
            m_tableOrdered.autoSize();
        }
    }   //  initReservedOrderedTab

    /// <summary>Queries the unconfirmed tab (Java <c>initUnconfirmedTab</c>): the unprocessed M_InOutLineConfirm
    /// quantities of the partner/product.</summary>
    private void initUnconfirmedTab()
    {
        //  Done already
        if (m_modelUnconfirmed is not null)
        {
            return;
        }

        //  Header
        var columnNames = new List<string>();
        columnNames.Add(Msg.Translate(Env.GetCtx(), m_C_BPartner_ID == 0 ? "C_BPartner_ID" : "M_Product_ID"));
        columnNames.Add(Msg.Translate(Env.GetCtx(), "MovementQty"));
        columnNames.Add(Msg.Translate(Env.GetCtx(), "MovementDate"));
        columnNames.Add(Msg.Translate(Env.GetCtx(), "IsSOTrx"));
        columnNames.Add(Msg.Translate(Env.GetCtx(), "DocumentNo"));
        columnNames.Add(Msg.Translate(Env.GetCtx(), "M_Warehouse_ID"));

        //  Fill Data
        string sql;
        int parameter;
        if (m_C_BPartner_ID == 0)
        {
            sql = "SELECT bp.Name,"
                + " CASE WHEN io.IsSOTrx='Y' THEN iol.MovementQty*-1 ELSE iol.MovementQty END AS MovementQty,"
                + " io.MovementDate,io.IsSOTrx,"
                + " dt.PrintName || ' ' || io.DocumentNo As DocumentNo,"
                + " w.Name "
                + "FROM M_InOutLine iol"
                + " INNER JOIN M_InOut io ON (iol.M_InOut_ID=io.M_InOut_ID)"
                + " INNER JOIN C_BPartner bp  ON (io.C_BPartner_ID=bp.C_BPartner_ID)"
                + " INNER JOIN C_DocType dt ON (io.C_DocType_ID=dt.C_DocType_ID)"
                + " INNER JOIN M_Warehouse w ON (io.M_Warehouse_ID=w.M_Warehouse_ID)"
                + " INNER JOIN M_InOutLineConfirm lc ON (iol.M_InOutLine_ID=lc.M_InOutLine_ID) "
                + "WHERE iol.M_Product_ID=?"
                + " AND lc.Processed='N' "
                + "ORDER BY io.MovementDate,io.IsSOTrx";
            parameter = m_M_Product_ID;
        }
        else
        {
            sql = "SELECT p.Name,"
                + " CASE WHEN io.IsSOTrx='Y' THEN iol.MovementQty*-1 ELSE iol.MovementQty END AS MovementQty,"
                + " io.MovementDate,io.IsSOTrx,"
                + " dt.PrintName || ' ' || io.DocumentNo As DocumentNo,"
                + " w.Name "
                + "FROM M_InOutLine iol"
                + " INNER JOIN M_InOut io ON (iol.M_InOut_ID=io.M_InOut_ID)"
                + " INNER JOIN M_Product p  ON (iol.M_Product_ID=p.M_Product_ID)"
                + " INNER JOIN C_DocType dt ON (io.C_DocType_ID=dt.C_DocType_ID)"
                + " INNER JOIN M_Warehouse w ON (io.M_Warehouse_ID=w.M_Warehouse_ID)"
                + " INNER JOIN M_InOutLineConfirm lc ON (iol.M_InOutLine_ID=lc.M_InOutLine_ID) "
                + "WHERE io.C_BPartner_ID=?"
                + " AND lc.Processed='N' "
                + "ORDER BY io.MovementDate,io.IsSOTrx";
            parameter = m_C_BPartner_ID;
        }

        var data = new List<List<object?>>();
        try
        {
            using var pstmt = DB.PrepareStatement(sql, new object?[] { parameter }, null);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var line = new List<object?>(6);
                //  1-Name, 2-MovementQty, 3-MovementDate, 4-IsSOTrx, 5-DocumentNo
                line.Add(JdbcRead.GetString(rs, 0));                                    //  Name
                line.Add(rs.IsDBNull(1) ? 0d : rs.GetDouble(1));                        //  Qty
                line.Add(JdbcRead.GetTimestamp(rs, 2));                                 //  Date
                line.Add(string.Equals(JdbcRead.GetString(rs, 3), "Y", StringComparison.Ordinal));  //  IsSOTrx
                line.Add(JdbcRead.GetString(rs, 4));                                    //  DocNo
                line.Add(JdbcRead.GetString(rs, 5));                                    //  Warehouse
                data.Add(line);
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }

        log.Fine("#" + data.Count);

        //  Table
        var model = newModel(data, columnNames.Count);
        m_modelUnconfirmed = model;
        m_tableUnconfirmed.setData(model, columnNames);
        //
        m_tableUnconfirmed.setColumnClass(0, typeof(string), true);       //  Product/Partner
        m_tableUnconfirmed.setColumnClass(1, typeof(double), true);       //  MovementQty
        m_tableUnconfirmed.setColumnClass(2, typeof(DateTime), true);     //  MovementDate
        m_tableUnconfirmed.setColumnClass(3, typeof(bool), true);         //  IsSOTrx
        m_tableUnconfirmed.setColumnClass(4, typeof(string), true);       //  DocNo
        //
        m_tableUnconfirmed.autoSize();
    }   //  initUnconfirmedTab

    /// <summary>Queries the ATP tab (Java <c>initAtpTab</c>): M_Storage on hand rows followed by the C_Order,
    /// DD_Order and PP_Order reserved/ordered rows, accumulating the running ATP quantity.</summary>
    private void initAtpTab()
    {
        //  Done already
        if (m_modelAtp is not null)
        {
            return;
        }

        //  Header
        var columnNames = new List<string>();
        columnNames.Add(Msg.Translate(Env.GetCtx(), "Date"));
        columnNames.Add(Msg.Translate(Env.GetCtx(), "QtyOnHand"));
        columnNames.Add(Msg.Translate(Env.GetCtx(), "QtyReserved"));
        columnNames.Add(Msg.Translate(Env.GetCtx(), "QtyOrdered"));
        columnNames.Add(Msg.Translate(Env.GetCtx(), "ATP"));
        columnNames.Add(Msg.Translate(Env.GetCtx(), "C_BPartner_ID"));
        columnNames.Add(Msg.Translate(Env.GetCtx(), "DocumentNo"));
        columnNames.Add(Msg.Translate(Env.GetCtx(), "M_Warehouse_ID"));
        columnNames.Add(Msg.Translate(Env.GetCtx(), "M_Locator_ID"));
        columnNames.Add(Msg.Translate(Env.GetCtx(), "M_AttributeSetInstance_ID"));
        //  Fill Storage Data
        var showDetail = CLogMgt.IsEnabled(LogLevel.Fine);
        var sql = "SELECT s.QtyOnHand, 0 AS QtyReserved, 0 AS QtyOrdered,"
            + " productAttribute(s.M_AttributeSetInstance_ID), s.M_AttributeSetInstance_ID,";
        if (!showDetail)
        {
            sql = "SELECT SUM(s.QtyOnHand), 0 AS QtyReserved, 0 AS QtyOrdered,"
                + " productAttribute(s.M_AttributeSetInstance_ID), 0,";
        }

        sql += " w.Name, l.Value  , 0 AS QtyDelivered "
            + "FROM M_Storage s"
            + " INNER JOIN M_Locator l ON (s.M_Locator_ID=l.M_Locator_ID)"
            + " INNER JOIN M_Warehouse w ON (l.M_Warehouse_ID=w.M_Warehouse_ID) "
            + "WHERE M_Product_ID=?";
        if (m_M_Warehouse_ID != 0)
        {
            sql += " AND l.M_Warehouse_ID=?";
        }

        if (m_M_AttributeSetInstance_ID > 0)
        {
            sql += " AND s.M_AttributeSetInstance_ID=?";
        }

        sql += " AND (s.QtyOnHand<>0 OR s.QtyReserved<>0 OR s.QtyOrdered<>0)";
        if (!showDetail)
        {
            sql += " GROUP BY productAttribute(s.M_AttributeSetInstance_ID), w.Name, l.Value";
        }

        sql += " ORDER BY l.Value";

        var data = new List<List<object?>>();
        var qtyExpected = 0d;
        var qtyOnHand = 0d;
        try
        {
            var parameters = new List<object?> { m_M_Product_ID };
            if (m_M_Warehouse_ID != 0)
            {
                parameters.Add(m_M_Warehouse_ID);
            }

            if (m_M_AttributeSetInstance_ID > 0)
            {
                parameters.Add(m_M_AttributeSetInstance_ID);
            }

            using var pstmt = DB.PrepareStatement(sql, parameters);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var line = new List<object?>(10);
                line.Add(null);                                         //  Date
                qtyOnHand = rs.IsDBNull(0) ? 0d : rs.GetDouble(0);
                var qtyDelivered = rs.IsDBNull(7) ? 0d : rs.GetDouble(7);
                var qtyOrdered = rs.IsDBNull(2) ? 0d : rs.GetDouble(2);
                var qtyReserved = rs.IsDBNull(1) ? 0d : rs.GetDouble(1);
                _ = qtyDelivered;
                qtyExpected += qtyOnHand;
                qtyExpected += qtyOrdered;
                qtyExpected -= qtyReserved;
                line.Add(qtyOnHand);                                    //  QtyOnHand
                line.Add(qtyReserved);                                  //  QtyReserved
                line.Add(qtyOrdered);                                   //  QtyOrdered
                line.Add(qtyExpected);                                  //  Qty
                line.Add(null);                                         //  DocumentNo
                line.Add(null);                                         //  BPartner
                line.Add(JdbcRead.GetString(rs, 5));                    //  Warehouse
                line.Add(JdbcRead.GetString(rs, 6));                    //  Locator
                var asi = JdbcRead.GetString(rs, 3);
                if (showDetail && string.IsNullOrEmpty(asi))
                {
                    asi = "{" + JdbcRead.GetInt(rs, 4) + "}";
                }

                line.Add(asi);                                          //  ASI
                data.Add(line);
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }

        //  Orders
        sql = "SELECT o.DatePromised, CASE WHEN o.IsSOTrx = 'Y' THEN ol.QtyReserved ELSE 0  END AS QtyReserved,"
            + " productAttribute(ol.M_AttributeSetInstance_ID), ol.M_AttributeSetInstance_ID,"
            + " dt.DocBaseType, bp.Name,"
            + " dt.PrintName || ' ' || o.DocumentNo As DocumentNo, w.Name, CASE WHEN o.IsSOTrx = 'N' THEN ol.QtyReserved ELSE 0 END AS QtyOrdered,"
            + " ol.QtyDelivered AS QtyDelivered "
            + "FROM C_Order o"
            + " INNER JOIN C_OrderLine ol ON (o.C_Order_ID=ol.C_Order_ID)"
            + " INNER JOIN C_DocType dt ON (o.C_DocType_ID=dt.C_DocType_ID)"
            + " INNER JOIN M_Warehouse w ON (ol.M_Warehouse_ID=w.M_Warehouse_ID)"
            + " INNER JOIN C_BPartner bp  ON (o.C_BPartner_ID=bp.C_BPartner_ID) "
            + " WHERE ol.QtyReserved<>0"
            + " AND ol.M_Product_ID=" + m_M_Product_ID;
        if (m_M_Warehouse_ID != 0)
        {
            sql += " AND ol.M_Warehouse_ID=" + m_M_Warehouse_ID;
        }

        if (m_M_AttributeSetInstance_ID > 0)
        {
            sql += " AND ol.M_AttributeSetInstance_ID=" + m_M_AttributeSetInstance_ID;
        }

        //  Distribution Orders Reserved
        sql += " UNION ALL ";
        sql += "SELECT o.DatePromised, ol.QtyReserved AS QtyReserved,"
            + " productAttribute(ol.M_AttributeSetInstance_ID), ol.M_AttributeSetInstance_ID,"
            + " dt.DocBaseType, bp.Name,"
            + " dt.PrintName || ' ' || o.DocumentNo As DocumentNo, wf.Name , 0 AS QtyOrdered , ol.QtyInTransit AS QtyDelivered "
            + "FROM DD_Order o"
            + " INNER JOIN DD_OrderLine ol ON (o.DD_Order_ID=ol.DD_Order_ID)"
            + " INNER JOIN C_DocType dt ON (o.C_DocType_ID=dt.C_DocType_ID)"
            + " INNER JOIN M_Locator lf on (lf.M_Locator_ID = ol.M_Locator_ID)"
            + " INNER JOIN M_Warehouse wf ON (lf.M_Warehouse_ID=wf.M_Warehouse_ID)"
            + " INNER JOIN C_BPartner bp  ON (o.C_BPartner_ID=bp.C_BPartner_ID) "
            + "WHERE ol.QtyReserved <>0 AND o.DocStatus in ('IP','CO') AND o.IsDelivered = 'N' "
            + " AND ol.M_Product_ID=" + m_M_Product_ID;
        if (m_M_Warehouse_ID != 0)
        {
            sql += " AND wf.M_Warehouse_ID=" + m_M_Warehouse_ID;
        }

        if (m_M_AttributeSetInstance_ID > 0)
        {
            sql += " AND ol.M_AttributeSetInstance_ID=" + m_M_AttributeSetInstance_ID;
        }

        //  Distribution Orders Ordered
        sql += " UNION ALL ";
        sql += "SELECT o.DatePromised, 0 AS QtyReserved,"
            + " productAttribute(ol.M_AttributeSetInstanceTo_ID), ol.M_AttributeSetInstanceTo_ID,"
            + " dt.DocBaseType, bp.Name,"
            + " dt.PrintName || ' ' || o.DocumentNo As DocumentNo, w.Name , ol.QtyOrdered, ol.QtyDelivered AS QtyDelivered "
            + "FROM DD_Order o"
            + " INNER JOIN DD_OrderLine ol ON (o.DD_Order_ID=ol.DD_Order_ID)"
            + " INNER JOIN C_DocType dt ON (o.C_DocType_ID=dt.C_DocType_ID)"
            + " INNER JOIN M_Locator l ON (l.M_Locator_ID = ol.M_LocatorTo_ID)"
            + " INNER JOIN M_Warehouse w ON (l.M_Warehouse_ID=w.M_Warehouse_ID)"
            + " INNER JOIN C_BPartner bp  ON (o.C_BPartner_ID=bp.C_BPartner_ID) "
            + "WHERE ol.QtyOrdered<>0 AND o.DocStatus in ('IP','CO') AND o.IsDelivered = 'N' "
            + " AND ol.M_Product_ID=" + m_M_Product_ID;
        if (m_M_Warehouse_ID != 0)
        {
            sql += " AND w.M_Warehouse_ID=" + m_M_Warehouse_ID;
        }

        if (m_M_AttributeSetInstance_ID > 0)
        {
            sql += " AND ol.M_AttributeSetInstanceTo_ID=" + m_M_AttributeSetInstance_ID;
        }

        //  Manufacturing Orders Reserved
        sql += " UNION ALL ";
        sql += "SELECT o.DatePromised, ol.QtyReserved,"
            + " productAttribute(ol.M_AttributeSetInstance_ID), ol.M_AttributeSetInstance_ID,"
            + " dt.DocBaseType, null AS Name,"
            + " dt.PrintName || ' ' || o.DocumentNo As DocumentNo, w.Name , 0 AS QtyOrdered, ol.QtyDelivered AS QtyDelivered "
            + "FROM PP_Order o"
            + " INNER JOIN PP_Order_BOMLine ol ON (o.PP_Order_ID=ol.PP_Order_ID)"
            + " INNER JOIN C_DocType dt ON (o.C_DocType_ID=dt.C_DocType_ID)"
            + " INNER JOIN M_Warehouse w ON (ol.M_Warehouse_ID=w.M_Warehouse_ID)"
            + " WHERE ol.QtyReserved<>0"
            + " AND ol.M_Product_ID=" + m_M_Product_ID;
        if (m_M_Warehouse_ID != 0)
        {
            sql += " AND ol.M_Warehouse_ID=" + m_M_Warehouse_ID;
        }

        if (m_M_AttributeSetInstance_ID > 0)
        {
            sql += " AND ol.M_AttributeSetInstance_ID=" + m_M_AttributeSetInstance_ID;
        }

        sql += " ORDER BY DatePromised";
        try
        {
            using var pstmt = DB.PrepareStatement(sql, parameters: null);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var line = new List<object?>(10);
                var qtyDelivered = rs.IsDBNull(9) ? 0d : rs.GetDouble(9);
                var qtyOrdered = rs.IsDBNull(8) ? 0d : rs.GetDouble(8);
                var qtyReserved = rs.IsDBNull(1) ? 0d : rs.GetDouble(1);
                _ = qtyDelivered;
                qtyExpected += qtyOrdered;
                qtyExpected -= qtyReserved;
                line.Add(JdbcRead.GetTimestamp(rs, 0));                 //  Date
                line.Add(0d);                                           //  Qty On Hand
                line.Add(qtyReserved);                                  //  Qty Reserved
                line.Add(qtyOrdered);                                   //  Qty to Delivery
                line.Add(qtyExpected);                                  //  ATP
                line.Add(JdbcRead.GetString(rs, 5));                    //  BPartner
                line.Add(JdbcRead.GetString(rs, 6));                    //  DocumentNo
                line.Add(JdbcRead.GetString(rs, 7));                    //  Warehouse
                line.Add(null);                                         //  Locator
                var asi = JdbcRead.GetString(rs, 2);
                if (showDetail && string.IsNullOrEmpty(asi))
                {
                    asi = "{" + JdbcRead.GetInt(rs, 3) + "}";
                }

                line.Add(asi);                                          //  ASI
                data.Add(line);
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }

        //  Table
        var model = newModel(data, columnNames.Count);
        m_modelAtp = model;
        m_tableAtp.setData(model, columnNames);
        //
        m_tableAtp.setColumnClass(0, typeof(DateTime), true);     //  Date
        m_tableAtp.setColumnClass(1, typeof(double), true);       //  Quantity On Hand
        m_tableAtp.setColumnClass(2, typeof(double), true);       //  Quantity Reserved
        m_tableAtp.setColumnClass(3, typeof(double), true);       //  Quantity Ordered
        m_tableAtp.setColumnClass(4, typeof(double), true);       //  ATP
        m_tableAtp.setColumnClass(5, typeof(string), true);       //  DocNo
        m_tableAtp.setColumnClass(6, typeof(string), true);       //  Partner
        m_tableAtp.setColumnClass(7, typeof(string), true);       //  Warehouse
        m_tableAtp.setColumnClass(8, typeof(string), true);       //  Locator
        m_tableAtp.setColumnClass(9, typeof(string), true);       //  ASI
        //
        m_tableAtp.autoSize();
    }   //  initAtpTab

    /// <summary>Queries the order price history [Sales/Purchase] (Java <c>initOrderPriceHistoryTab</c>).</summary>
    private void initOrderPriceHistoryTab()
    {
        //  Done already
        if (m_modelOrderPrice is not null)
        {
            return;
        }

        var columnNames = new List<string>();
        columnNames.Add(Msg.Translate(Env.GetCtx(), m_C_BPartner_ID == 0 ? "C_BPartner_ID" : "M_Product_ID"));
        columnNames.Add(Msg.Translate(Env.GetCtx(), "PriceActual"));
        columnNames.Add(Msg.Translate(Env.GetCtx(), "QtyOrdered"));
        columnNames.Add(Msg.Translate(Env.GetCtx(), "Discount"));
        columnNames.Add(Msg.Translate(Env.GetCtx(), "DocumentNo"));
        columnNames.Add(Msg.Translate(Env.GetCtx(), "DateOrdered"));
        columnNames.Add(Msg.Translate(Env.GetCtx(), "AD_Org_ID"));

        //  Fill Data
        var data = m_C_BPartner_ID == 0
            ? queryBPartner(false)      //  BPartner of Product
            : queryProduct(false);      //  Product of BPartner

        //  Table
        var model = newModel(data, columnNames.Count);
        m_modelOrderPrice = model;
        m_tableOrderPrice.setData(model, columnNames);
        //
        m_tableOrderPrice.setColumnClass(0, typeof(string), true);       //  Product/Partner
        m_tableOrderPrice.setColumnClass(1, typeof(double), true);       //  Price
        m_tableOrderPrice.setColumnClass(2, typeof(double), true);       //  Quantity
        m_tableOrderPrice.setColumnClass(3, typeof(decimal), true);      //  Discount (%) to limit precision
        m_tableOrderPrice.setColumnClass(4, typeof(string), true);       //  DocNo
        m_tableOrderPrice.setColumnClass(5, typeof(DateTime), true);     //  Date
        m_tableOrderPrice.setColumnClass(6, typeof(string), true);       //  Org
        //
        m_tableOrderPrice.autoSize();
    }   //  initOrderPriceHistoryTab
}   //  InvoiceHistory
