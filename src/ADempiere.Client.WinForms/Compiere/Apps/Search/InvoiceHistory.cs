using System.Globalization;
using Compiere.MiniGrid;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps.Search;

/// <summary>
/// Price history for a business partner / product: invoiced prices, order prices, reserved and ordered quantities,
/// unconfirmed receipts and (for a product) the ATP view. Port of
/// <c>org.compiere.apps.search.InvoiceHistory</c>.
/// </summary>
/// <remarks>
/// <para>Java is a modal <c>CDialog</c> opened from <c>InfoProduct</c> and <c>InfoBPartner</c> (the two drill-downs those
/// ported classes still document as unported); the two windows build it with <c>(this, C_BPartner_ID, M_Product_ID, …)</c>.
/// The dialog holds six <see cref="MiniTable"/>s in a <see cref="CTabbedPane"/>, each loaded lazily when its tab is first
/// selected.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JDialog</c> → the ported <see cref="CDialog"/> (a <see cref="Form"/>); the Java <c>Dialog</c> parent parameter is
/// typed <see cref="Form"/> so that the ported info windows can pass themselves.</item>
/// <item><c>JPanel</c> → <see cref="CPanel"/>; <c>JLabel</c> → <see cref="CLabel"/>; <c>JScrollPane</c> →
/// <see cref="CScrollPane"/>; <c>JTabbedPane</c> → <see cref="CTabbedPane"/>; <c>ConfirmPanel</c> → the ported
/// <see cref="ConfirmPanel"/>.</item>
/// <item><c>DefaultTableModel</c>/<c>MiniTable.setModel(model)</c>: the ported grid is data-grid based and has no table
/// model, so a table is built by adding its columns and column classes and then filling rows (<see cref="PrepareTable"/>/
/// <see cref="FillRows"/>), the same adaptation the ported <c>InfoProduct</c> ATP tab records. Java's "model != null means
/// already loaded" test becomes one boolean per tab.</item>
/// <item><c>BorderLayout</c>/<c>FlowLayout</c> have no WinForms value counterpart: the arrangement is expressed with
/// <see cref="Control.Dock"/> (NORTH → <see cref="DockStyle.Top"/>, CENTER → <see cref="DockStyle.Fill"/>, SOUTH →
/// <see cref="DockStyle.Bottom"/>).</item>
/// <item><c>mainPanel.setPreferredSize(new Dimension(700,400))</c> → <see cref="Control.MinimumSize"/> (a WinForms preferred
/// size is read-only; the substitution <c>InfoInvoice</c> documents).</item>
/// <item><c>ActionListener</c>/<c>ChangeListener</c> → <see cref="ConfirmPanel.AddActionListener"/> with the command string
/// and the <see cref="CTabbedPane.SelectedIndexChanged"/> event (the <c>stateChanged</c> body).</item>
/// <item><c>PreparedStatement</c>/<c>ResultSet</c> → <see cref="DB.PrepareStatement(string,IReadOnlyList{object?},string?,int)"/>
/// plus a <see cref="System.Data.Common.DbDataReader"/> and <see cref="JdbcRead"/>; <c>DB.close</c> becomes the
/// <c>using</c> scopes. <c>BigDecimal</c> → <see cref="decimal"/>?, <c>Timestamp</c> → <see cref="DateTime"/>?,
/// <c>Double</c> → <see cref="double"/>, <c>Boolean</c> → <see cref="bool"/>, <c>Vector</c> → <see cref="List{T}"/>.</item>
/// <item><c>MPriceList.getStandardPrecision(ctx, id)</c> is ported as <see cref="MPriceList.GetStandardPrecision"/>; the
/// <c>RoundingMode.HALF_UP</c> scaling of the computed discount becomes
/// <see cref="Math.Round(decimal, int, MidpointRounding)"/> with <see cref="MidpointRounding.AwayFromZero"/>.
/// <c>Env.ZERO</c> is not declared by the ported <see cref="Env"/>, so a decimal zero is written as <c>0m</c>.</item>
/// <item><c>CLogMgt.isLevelFine()</c> → <see cref="CLogMgt.IsEnabled(LogLevel)"/> with <see cref="LogLevel.Fine"/>, the
/// ported level test (the ported <c>CLogMgt</c> has no dedicated <c>IsLevelFine</c> member).</item>
/// <item><c>AEnv.positionCenterWindow(frame, this)</c> → <see cref="AEnv.PositionCenterScreen"/> (the ported
/// <see cref="AEnv"/> has no owner-relative centring).</item>
/// <item>Java's <c>setDefaultCloseOperation(DISPOSE_ON_CLOSE)</c> is WinForms' behaviour already; <c>dispose()</c> →
/// <see cref="Form.Dispose()"/>.</item>
/// </list>
/// <para><b>Port gaps:</b> none. The SQL of the six tabs (including the <c>PP_Order</c>/<c>DD_Order</c> UNION branches) is
/// kept verbatim, as are the Java query-builder quirks (for example <c>queryProduct</c> filtering invoices on the product
/// id in the "invoice price" branch).</para>
/// </remarks>
public class InvoiceHistory : CDialog
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = 7886949815469558804L;

    /// <summary>Business partner, or 0 (Java <c>m_C_BPartner_ID</c>).</summary>
    private readonly int m_C_BPartner_ID;

    /// <summary>Product, or 0 (Java <c>m_M_Product_ID</c>).</summary>
    private readonly int m_M_Product_ID;

    /// <summary>Warehouse, or 0 (Java <c>m_M_Warehouse_ID</c>).</summary>
    private readonly int m_M_Warehouse_ID;

    /// <summary>Attribute set instance, or 0 (Java <c>m_M_AttributeSetInstance_ID</c>).</summary>
    private readonly int m_M_AttributeSetInstance_ID;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(InvoiceHistory));

    /// <summary>Main panel (Java <c>mainPanel</c>).</summary>
    private readonly CPanel mainPanel = new();

    /// <summary>North panel that carries the label (Java <c>northPanel</c>).</summary>
    private readonly CPanel northPanel = new();

    /// <summary>The partner/product label (Java <c>label</c>).</summary>
    private readonly CLabel label = new("Label");

    /// <summary>Confirm panel (Java <c>confirmPanel</c>).</summary>
    private readonly ConfirmPanel confirmPanel = new();

    /// <summary>Centre tabbed pane (Java <c>centerTabbedPane</c>).</summary>
    private readonly CTabbedPane centerTabbedPane = new();

    /// <summary>Price scroll pane (Java <c>pricePane</c>).</summary>
    private readonly CScrollPane pricePane = new();

    /// <summary>Price table (Java <c>m_tablePrice</c>).</summary>
    private readonly MiniTable m_tablePrice = new();

    /// <summary>Order-price scroll pane (Java <c>orderPricePane</c>).</summary>
    private readonly CScrollPane orderPricePane = new();

    /// <summary>Order-price table (Java <c>m_tableOrderPrice</c>).</summary>
    private readonly MiniTable m_tableOrderPrice = new();

    /// <summary>Whether the order-price tab has been loaded (Java <c>m_modelOrderPrice</c>).</summary>
    private bool m_orderPriceLoaded;

    /// <summary>Reserved-quantity scroll pane (Java <c>reservedPane</c>).</summary>
    private readonly CScrollPane reservedPane = new();

    /// <summary>Reserved-quantity table (Java <c>m_tableReserved</c>).</summary>
    private readonly MiniTable m_tableReserved = new();

    /// <summary>Whether the reserved tab has been loaded (Java <c>m_modelReserved</c>).</summary>
    private bool m_reservedLoaded;

    /// <summary>Ordered-quantity scroll pane (Java <c>orderedPane</c>).</summary>
    private readonly CScrollPane orderedPane = new();

    /// <summary>Ordered-quantity table (Java <c>m_tableOrdered</c>).</summary>
    private readonly MiniTable m_tableOrdered = new();

    /// <summary>Whether the ordered tab has been loaded (Java <c>m_modelOrdered</c>).</summary>
    private bool m_orderedLoaded;

    /// <summary>Unconfirmed-receipt scroll pane (Java <c>unconfirmedPane</c>).</summary>
    private readonly CScrollPane unconfirmedPane = new();

    /// <summary>Unconfirmed-receipt table (Java <c>m_tableUnconfirmed</c>).</summary>
    private readonly MiniTable m_tableUnconfirmed = new();

    /// <summary>Whether the unconfirmed tab has been loaded (Java <c>m_modelUnconfirmed</c>).</summary>
    private bool m_unconfirmedLoaded;

    /// <summary>ATP scroll pane (Java <c>atpPane</c>); created only when the product is known, as in Java.</summary>
    private readonly CScrollPane atpPane = new();

    /// <summary>ATP table (Java <c>m_tableAtp</c>).</summary>
    private readonly MiniTable m_tableAtp = new();

    /// <summary>Whether the ATP tab has been loaded (Java <c>m_modelAtp</c>).</summary>
    private bool m_atpLoaded;

    /// <summary>
    /// Constructor (Java <c>InvoiceHistory(Dialog, int, int, int, int)</c>): builds the dialog and loads the price tab.
    /// </summary>
    /// <param name="frame">parent frame.</param>
    /// <param name="cBPartnerId">business partner id, or 0.</param>
    /// <param name="mProductId">product id, or 0.</param>
    /// <param name="mWarehouseId">warehouse id, or 0.</param>
    /// <param name="mAttributeSetInstanceId">attribute set instance id, or 0.</param>
    public InvoiceHistory(Form? frame,
        int cBPartnerId, int mProductId, int mWarehouseId, int mAttributeSetInstanceId)
        : base(frame, Msg.GetMsg(Env.GetCtx(), "PriceHistory"), true)
    {
        s_log.Config("C_BPartner_ID=" + cBPartnerId
            + ", M_Product_ID=" + mProductId
            + ", M_Warehouse_ID=" + mWarehouseId
            + ", M_AttributeSetInstance_ID=" + mAttributeSetInstanceId);
        m_C_BPartner_ID = cBPartnerId;
        m_M_Product_ID = mProductId;
        m_M_Warehouse_ID = mWarehouseId;
        m_M_AttributeSetInstance_ID = mAttributeSetInstanceId;
        try
        {
            JbInit();
            DynInit();
        }
        catch (Exception ex)
        {
            s_log.Log(LogLevel.Severe, string.Empty, ex);
        }

        mainPanel.MinimumSize = new Size(700, 400);
        AEnv.PositionCenterScreen(this);
    }   //  InvoiceHistory

    /// <summary>Static init (Java <c>jbInit</c>).</summary>
    private void JbInit()
    {
        mainPanel.Dock = DockStyle.Fill;
        Controls.Add(mainPanel);
        northPanel.Dock = DockStyle.Top;
        mainPanel.Controls.Add(northPanel);
        label.Dock = DockStyle.Left;
        northPanel.Controls.Add(label);
        confirmPanel.Dock = DockStyle.Bottom;
        //	WinForms docks in reverse z-order: the Fill child is added before its Top/Bottom siblings.
        centerTabbedPane.Dock = DockStyle.Fill;
        mainPanel.Controls.Add(centerTabbedPane);
        mainPanel.Controls.Add(confirmPanel);
        centerTabbedPane.SelectedIndexChanged += (_, _) => StateChanged();
        AddTab(Msg.GetMsg(Env.GetCtx(), "PriceHistory"), pricePane, m_tablePrice);
        AddTab(Msg.Translate(Env.GetCtx(), "OrderPriceHistory"), orderPricePane, m_tableOrderPrice);
        AddTab(Msg.Translate(Env.GetCtx(), "QtyReserved"), reservedPane, m_tableReserved);
        AddTab(Msg.Translate(Env.GetCtx(), "QtyOrdered"), orderedPane, m_tableOrdered);
        AddTab(Msg.GetMsg(Env.GetCtx(), "QtyUnconfirmed"), unconfirmedPane, m_tableUnconfirmed);
        if (m_M_Product_ID != 0)
        {
            AddTab(Msg.GetMsg(Env.GetCtx(), "ATP"), atpPane, m_tableAtp);
        }

        //
        confirmPanel.AddActionListener(ActionPerformed);
    }   //  jbInit

    /// <summary>
    /// Adds a tab whose content is a grid inside a scroll pane (Java <c>centerTabbedPane.add(pane, title)</c> +
    /// <c>pane.getViewport().add(table)</c>).
    /// </summary>
    /// <param name="title">the tab title.</param>
    /// <param name="pane">the scroll pane of the tab.</param>
    /// <param name="table">the table.</param>
    private void AddTab(string title, CScrollPane pane, MiniTable table)
    {
        table.Dock = DockStyle.Fill;
        pane.Controls.Add(table);
        centerTabbedPane.InsertTab(title, null, pane, null, centerTabbedPane.TabPages.Count);
    }

    /// <summary>Dynamic init for the price tab (Java <c>dynInit</c>).</summary>
    /// <returns>whether the price tab has data.</returns>
    private bool DynInit()
    {
        //  Header
        var columnNames = new List<string>
        {
            Msg.Translate(Env.GetCtx(), m_C_BPartner_ID == 0 ? "C_BPartner_ID" : "M_Product_ID"),
            Msg.Translate(Env.GetCtx(), "PriceActual"),
            Msg.Translate(Env.GetCtx(), "QtyInvoiced"),
            Msg.Translate(Env.GetCtx(), "Discount"),
            Msg.Translate(Env.GetCtx(), "DocumentNo"),
            Msg.Translate(Env.GetCtx(), "DateInvoiced"),
            Msg.Translate(Env.GetCtx(), "AD_Org_ID"),
        };

        //  Fill Data
        var data = m_C_BPartner_ID == 0
            ? QueryBPartner(true)      //  BPartner of Product
            : QueryProduct(true);      //  Product of BPartner

        //  Table
        PrepareTable(m_tablePrice, columnNames,
        [
            typeof(string),     //  Product/Partner
            typeof(double),     //  Price
            typeof(double),     //  Quantity
            typeof(decimal),    //  Discount (%) to limit precision
            typeof(string),     //  DocNo
            typeof(DateTime),   //  Date
            typeof(string),     //  Org
        ]);
        FillRows(m_tablePrice, data);
        //
        m_tablePrice.AutoSize();
        //
        return data.Count != 0;
    }   //  dynInit

    /// <summary>
    /// Gets the info for the product for a given business partner (Java <c>queryProduct</c>).
    /// </summary>
    /// <param name="isInvoicePrice">whether invoiced prices (otherwise order prices) are read.</param>
    /// <returns>the rows.</returns>
    private List<object?[]> QueryProduct(bool isInvoicePrice)
    {
        string sql;
        if (isInvoicePrice)
        {
            //  for Invoice Price
            sql = "SELECT p.Name,l.PriceActual,l.PriceList,l.QtyInvoiced,"        //  1,2,3,4
                + "i.DateInvoiced,dt.PrintName || ' ' || i.DocumentNo As DocumentNo,"   //  5,6
                + "o.Name, "                                                          //  7
                + "NULL, i.M_PriceList_ID "                                           //  8,9
                + "FROM C_Invoice i"
                + " INNER JOIN C_InvoiceLine l ON (i.C_Invoice_ID=l.C_Invoice_ID)"
                + " INNER JOIN C_DocType dt ON (i.C_DocType_ID=dt.C_DocType_ID)"
                + " INNER JOIN AD_Org o ON (i.AD_Org_ID=o.AD_Org_ID)"
                + " INNER JOIN M_Product p  ON (l.M_Product_ID=p.M_Product_ID) "
                + "WHERE i.C_BPartner_ID=" + m_M_Product_ID
                + " ORDER BY i.DateInvoiced DESC";
        }
        else
        {
            //  for Order Price
            sql = "SELECT p.Name, ol.PriceActual, ol.PriceList, ol.QtyOrdered, o.DateOrdered, "    //  1,2,3,4,5
                + " dt.PrintName || ' ' || o.DocumentNo As DocumentNo, org.Name, NULL, o.M_PriceList_ID " //  6,7,8,9
                + "FROM C_Order o "
                + "INNER JOIN C_OrderLine ol ON (o.C_Order_ID=ol.C_Order_ID) "
                + "INNER JOIN C_DocType dt ON (o.C_DocType_ID=dt.C_DocType_ID) "
                + "INNER JOIN AD_Org org ON (o.AD_Org_ID=o.AD_Org_ID) "
                + "INNER JOIN M_Product p ON (ol.M_Product_ID=p.M_Product_ID) "
                + "WHERE o.C_BPartner_ID=" + m_C_BPartner_ID
                + " ORDER BY o.DateOrdered DESC";
        }

        var data = FillTable(sql, m_C_BPartner_ID);

        sql = "SELECT Name from C_BPartner WHERE C_BPartner_ID=?";
        FillLabel(sql, m_C_BPartner_ID);
        return data;
    }   //  queryProduct

    /// <summary>
    /// Gets the info for the business partners of a given product (Java <c>queryBPartner</c>).
    /// </summary>
    /// <param name="isInvoicePrice">whether invoiced prices (otherwise order prices) are read.</param>
    /// <returns>the rows.</returns>
    private List<object?[]> QueryBPartner(bool isInvoicePrice)
    {
        string sql;
        if (isInvoicePrice)
        {
            //  for Invoice Price
            sql = "SELECT bp.Name,l.PriceActual,l.PriceList,l.QtyInvoiced,"     //  1,2,3,4
                + "i.DateInvoiced,dt.PrintName || ' ' || i.DocumentNo As DocumentNo,"   //  5,6
                + "o.Name,"                                                             //  7
                + "NULL, i.M_PriceList_ID"                                              //  8,9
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
            sql = "SELECT bp.Name, ol.PriceActual, ol.PriceList, ol.QtyOrdered, o.DateOrdered, "  //  1,2,3,4,5
                + " dt.PrintName || ' ' || o.DocumentNo As DocumentNo, org.Name, NULL, o.M_PriceList_ID " //  6,7,8,9
                + " FROM C_Order o "
                + " INNER JOIN C_OrderLine ol  ON (o.C_Order_ID = ol.C_Order_ID) "
                + " INNER JOIN C_DocType dt    ON (o.C_DocType_ID = dt.C_DocType_ID) "
                + " INNER JOIN AD_Org org      ON (o.AD_Org_ID = org.AD_Org_ID) "
                + " INNER JOIN C_BPartner bp   ON (o.C_BPartner_ID = bp.C_BPartner_ID) "
                + " WHERE ol.M_Product_ID=" + m_M_Product_ID
                + " ORDER BY o.DateOrdered DESC";
        }

        var data = FillTable(sql, m_M_Product_ID);

        sql = "SELECT Name from M_Product WHERE M_Product_ID=?";
        FillLabel(sql, m_M_Product_ID);
        return data;
    }   //  qyeryBPartner

    /// <summary>
    /// Fills a table's rows from a query (Java <c>fillTable</c>).
    /// </summary>
    /// <param name="sql">the query.</param>
    /// <param name="parameter">the parameter (logged only, as in Java).</param>
    /// <returns>the rows: 0-name, 1-PriceActual, 2-Qty, 3-Discount, 4-DocumentNo, 5-Date, 6-Org.</returns>
    private static List<object?[]> FillTable(string sql, int parameter)
    {
        s_log.Fine(sql + "; Parameter=" + parameter);
        var data = new List<object?[]>();
        try
        {
            using var pstmt = DB.PrepareStatement(sql, null);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var line = new object?[7];
                //  0-Name, 1-PriceActual, 2-QtyInvoiced, 3-Discount, 4-DocumentNo, 5-DateInvoiced
                line[0] = JdbcRead.GetString(rs, 0);                    //  Name
                line[1] = JdbcRead.GetDecimal(rs, 1);                   //  Price
                line[2] = rs.IsDBNull(3) ? 0d : rs.GetDouble(3);        //  Qty
                decimal? discount = JdbcRead.GetDecimal(rs, 7);
                if (discount is null)
                {
                    var priceList = rs.IsDBNull(2) ? 0d : rs.GetDouble(2);
                    var priceActual = rs.IsDBNull(1) ? 0d : rs.GetDouble(1);
                    if (priceList != 0)
                    {
                        discount = (decimal)((priceList - priceActual) / priceList * 100);
                        //  Rounding:
                        var precision = MPriceList.GetStandardPrecision(Env.GetCtx(), JdbcRead.GetInt(rs, 8));
                        if (DecimalPlaces(discount.Value) > precision)
                        {
                            discount = Math.Round(discount.Value, precision, MidpointRounding.AwayFromZero);
                        }
                    }
                    else
                    {
                        discount = 0m;
                    }
                }

                line[3] = discount;                                     //  Discount
                line[4] = JdbcRead.GetString(rs, 5);                    //  DocNo
                line[5] = JdbcRead.GetTimestamp(rs, 4);                 //  Date
                line[6] = JdbcRead.GetString(rs, 6);                    //  Org/Warehouse
                data.Add(line);
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, sql, e);
        }

        s_log.Fine("#" + data.Count);
        return data;
    }   //  fillTable

    /// <summary>Returns the number of digits after the decimal point (Java <c>BigDecimal.scale()</c>).</summary>
    /// <param name="value">the value.</param>
    /// <returns>the scale.</returns>
    private static int DecimalPlaces(decimal value)
        => (decimal.GetBits(value)[3] >> 16) & 0xFF;

    /// <summary>
    /// Sets the label to the product or business partner name (Java <c>fillLabel</c>).
    /// </summary>
    /// <param name="sql">the query.</param>
    /// <param name="parameter">the key.</param>
    private void FillLabel(string sql, int parameter)
    {
        s_log.Fine(sql + "; Parameter=" + parameter);
        var retValue = DB.GetSQLValueStringEx(null, sql, parameter);
        if (retValue is not null)
        {
            label.Text = retValue;
        }
    }   //  fillLabel

    /// <summary>Action listener (Java <c>actionPerformed</c>): OK closes the dialog.</summary>
    /// <param name="actionCommand">the action command.</param>
    /// <param name="source">the control that raised the action, or <see langword="null"/>.</param>
    private void ActionPerformed(string actionCommand, Control? source)
    {
        _ = source;
        if (actionCommand.Equals(ConfirmPanel.A_OK, StringComparison.Ordinal))
        {
            Dispose();
        }
    }   //  actionPerformed

    /// <summary>Tab changed (Java <c>stateChanged</c>): loads the table of the tab on first use.</summary>
    private void StateChanged()
    {
        var index = centerTabbedPane.SelectedIndex;
        if (index == 1)
        {
            InitOrderPriceHistoryTab();
        }
        else if (index == 2)
        {
            InitReservedOrderedTab(true);
        }
        else if (index == 3)
        {
            InitReservedOrderedTab(false);
        }
        else if (index == 4)
        {
            InitUnconfirmedTab();
        }
        else if (index == 5)
        {
            InitAtpTab();
        }
    }   //  stateChanged

    /// <summary>
    /// Queries the reserved/ordered tab (Java <c>initReservedOrderedTab</c>).
    /// </summary>
    /// <param name="reserved">whether the reserved (sales) quantities are read.</param>
    private void InitReservedOrderedTab(bool reserved)
    {
        //  Done already
        if (reserved && m_reservedLoaded)
        {
            return;
        }

        if (!reserved && m_orderedLoaded)
        {
            return;
        }

        //  Header
        var columnNames = new List<string>
        {
            Msg.Translate(Env.GetCtx(), m_C_BPartner_ID == 0 ? "C_BPartner_ID" : "M_Product_ID"),
            Msg.Translate(Env.GetCtx(), "PriceActual"),
            Msg.Translate(Env.GetCtx(), reserved ? "QtyReserved" : "QtyOrdered"),
            Msg.Translate(Env.GetCtx(), "Discount"),
            Msg.Translate(Env.GetCtx(), "DocumentNo"),
            Msg.Translate(Env.GetCtx(), "DateOrdered"),
            Msg.Translate(Env.GetCtx(), "M_Warehouse_ID"),
        };

        //  Fill Data
        var data = new List<object?[]>();
        string sql;
        if (m_C_BPartner_ID == 0)
        {
            sql = "SELECT bp.Name AS BPName, ol.PriceActual AS PriceActual,ol.PriceList AS PriceList ,ol.QtyReserved AS QtyReserved,"
                + "o.DateOrdered AS DateOrdered,dt.PrintName || ' ' || o.DocumentNo As DocumentNo, "
                + "w.Name AS WarehouseName,"
                + "ol.Discount AS Discount "                                                     //  8,9=M_PriceList_ID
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
            sql = "SELECT p.Name AS BPName , ol.PriceActual AS PriceActual ,ol.PriceList AS PriceList ,ol.QtyReserved AS QtyReserved,"
                + "o.DateOrdered AS DateOrdered ,dt.PrintName || ' ' || o.DocumentNo As DocumentNo, "
                + "w.Name AS WarehouseName,"
                + "ol.Discount AS Discount "                                                     //  8,9=M_PriceList_ID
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
                + "0 AS Discount "                                                             //  8,9=M_PriceList_ID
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
                + "0 AS Discount "                                                             //  8,9=M_PriceList_ID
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
                + "0 AS Discount "                                                             //  8,9=M_PriceList_ID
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
                + "0 AS Discount "                                                             //  8,9=M_PriceList_ID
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
        data = FillTable(sql, m_C_BPartner_ID);    //  Product of BP

        //  Table
        var table = reserved ? m_tableReserved : m_tableOrdered;
        PrepareTable(table, columnNames,
        [
            typeof(string),     //  Product/Partner
            typeof(decimal),    //  Price
            typeof(double),     //  Quantity
            typeof(decimal),    //  Discount (%)
            typeof(string),     //  DocNo
            typeof(DateTime),   //  Date
            typeof(string),     //  Warehouse
        ]);
        FillRows(table, data);
        if (reserved)
        {
            m_reservedLoaded = true;
        }
        else
        {
            m_orderedLoaded = true;
        }

        //
        table.AutoSize();
    }   //  initReservedOrderedTab

    /// <summary>Queries the unconfirmed tab (Java <c>initUnconfirmedTab</c>).</summary>
    private void InitUnconfirmedTab()
    {
        //  Done already
        if (m_unconfirmedLoaded)
        {
            return;
        }

        //  Header
        var columnNames = new List<string>
        {
            Msg.Translate(Env.GetCtx(), m_C_BPartner_ID == 0 ? "C_BPartner_ID" : "M_Product_ID"),
            Msg.Translate(Env.GetCtx(), "MovementQty"),
            Msg.Translate(Env.GetCtx(), "MovementDate"),
            Msg.Translate(Env.GetCtx(), "IsSOTrx"),
            Msg.Translate(Env.GetCtx(), "DocumentNo"),
            Msg.Translate(Env.GetCtx(), "M_Warehouse_ID"),
        };

        //  Fill Data
        string sql;
        var parameter = 0;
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

        var data = new List<object?[]>();
        try
        {
            using var pstmt = DB.PrepareStatement(sql, [parameter], null);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var line = new object?[6];
                //  1-Name, 2-MovementQty, 3-MovementDate, 4-IsSOTrx, 5-DocumentNo
                line[0] = JdbcRead.GetString(rs, 0);                            //  Name
                line[1] = rs.IsDBNull(1) ? 0d : rs.GetDouble(1);                //  Qty
                line[2] = JdbcRead.GetTimestamp(rs, 2);                         //  Date
                line[3] = string.Equals(JdbcRead.GetString(rs, 3), "Y", StringComparison.Ordinal);  //  IsSOTrx
                line[4] = JdbcRead.GetString(rs, 4);                            //  DocNo
                line[5] = JdbcRead.GetString(rs, 5);                            //  Warehouse
                data.Add(line);
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, sql, e);
        }

        s_log.Fine("#" + data.Count);

        //  Table
        PrepareTable(m_tableUnconfirmed, columnNames,
        [
            typeof(string),     //  Product/Partner
            typeof(double),     //  MovementQty
            typeof(DateTime),   //  MovementDate
            typeof(bool),       //  IsSOTrx
            typeof(string),     //  DocNo
            typeof(string),     //  Warehouse
        ]);
        FillRows(m_tableUnconfirmed, data);
        m_unconfirmedLoaded = true;
        //
        m_tableUnconfirmed.AutoSize();
    }   //  initUnconfirmedTab

    /// <summary>Queries the ATP tab (Java <c>initAtpTab</c>).</summary>
    private void InitAtpTab()
    {
        //  Done already
        if (m_atpLoaded)
        {
            return;
        }

        //  Header
        var columnNames = new List<string>
        {
            Msg.Translate(Env.GetCtx(), "Date"),
            Msg.Translate(Env.GetCtx(), "QtyOnHand"),
            Msg.Translate(Env.GetCtx(), "QtyReserved"),
            Msg.Translate(Env.GetCtx(), "QtyOrdered"),
            Msg.Translate(Env.GetCtx(), "ATP"),
            Msg.Translate(Env.GetCtx(), "DocumentNo"),
            Msg.Translate(Env.GetCtx(), "C_BPartner_ID"),
            Msg.Translate(Env.GetCtx(), "M_Warehouse_ID"),
            Msg.Translate(Env.GetCtx(), "M_Locator_ID"),
            Msg.Translate(Env.GetCtx(), "M_AttributeSetInstance_ID"),
        };
        //  Fill Storage Data
        var showDetail = CLogMgt.IsEnabled(LogLevel.Fine);
        var sql = "SELECT s.QtyOnHand, 0 AS QtyReserved, 0 AS QtyOrdered,"
            + " productAttribute(s.M_AttributeSetInstance_ID), s.M_AttributeSetInstance_ID,";
        if (!showDetail)
        {
            sql = "SELECT SUM(s.QtyOnHand), 0 AS QtyReserved, 0 AS QtyOrdered,"
                + " productAttribute(s.M_AttributeSetInstance_ID), 0,";
        }

        sql += " w.Name, l.Value , 0 AS QtyDelivered "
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

        var data = new List<object?[]>();
        var qtyExpected = 0d;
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

            using var pstmt = DB.PrepareStatement(sql, parameters, null);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var line = new object?[10];
                line[0] = null;                                         //  Date
                var qtyOnHand = rs.IsDBNull(0) ? 0d : rs.GetDouble(0);
                var qtyDelivered = rs.IsDBNull(7) ? 0d : rs.GetDouble(7);
                var qtyOrdered = rs.IsDBNull(2) ? 0d : rs.GetDouble(2);
                var qtyReserved = rs.IsDBNull(1) ? 0d : rs.GetDouble(1);
                _ = qtyDelivered;
                qtyExpected += qtyOnHand;
                qtyExpected += qtyOrdered;
                qtyExpected -= qtyReserved;
                line[1] = qtyOnHand;                                    //  qty On Hand
                line[2] = qtyReserved;                                  //  QtyReserved
                line[3] = qtyOrdered;                                   //  Qty To Delivery
                line[4] = qtyExpected;                                  //  ATP
                line[5] = null;                                         //  DocumentNo
                line[6] = null;                                         //  BPartner
                line[7] = JdbcRead.GetString(rs, 5);                    //  Warehouse
                line[8] = JdbcRead.GetString(rs, 6);                    //  Locator
                var asi = JdbcRead.GetString(rs, 3);
                if (showDetail && string.IsNullOrEmpty(asi))
                {
                    asi = "{" + JdbcRead.GetInt(rs, 4) + "}";
                }

                line[9] = asi;                                          //  ASI
                data.Add(line);
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, sql, e);
        }

        //  Orders
        sql = "SELECT o.DatePromised,CASE WHEN o.IsSOTrx = 'Y' THEN ol.QtyReserved ELSE 0  END AS QtyReserved,"
            + " productAttribute(ol.M_AttributeSetInstance_ID), ol.M_AttributeSetInstance_ID,"
            + " dt.DocBaseType, bp.Name,"
            + " dt.PrintName || ' ' || o.DocumentNo As DocumentNo, w.Name ,"
            + " CASE WHEN o.IsSOTrx = 'N' THEN ol.QtyReserved ELSE 0 END AS QtyOrdered ,"
            + " ol.QtyDelivered AS QtyDelivered "
            + "FROM C_Order o"
            + " INNER JOIN C_OrderLine ol ON (o.C_Order_ID=ol.C_Order_ID)"
            + " INNER JOIN C_DocType dt ON (o.C_DocType_ID=dt.C_DocType_ID)"
            + " INNER JOIN M_Warehouse w ON (ol.M_Warehouse_ID=w.M_Warehouse_ID)"
            + " INNER JOIN C_BPartner bp  ON (o.C_BPartner_ID=bp.C_BPartner_ID) "
            + "WHERE ol.QtyReserved<>0"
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

        //  Manufacturing Orders Ordered
        sql += " UNION ALL ";
        sql += "SELECT o.DatePromised, 0 AS QtyReserved,"
            + " productAttribute(o.M_AttributeSetInstance_ID), o.M_AttributeSetInstance_ID,"
            + " dt.DocBaseType, null AS Name,"
            + " dt.PrintName || ' ' || o.DocumentNo As DocumentNo, w.Name , o.QtyOrdered AS QtyOrdered , o.QtyDelivered AS QtyDelivered "
            + "FROM PP_Order o"
            + " INNER JOIN C_DocType dt ON (o.C_DocType_ID=dt.C_DocType_ID)"
            + " INNER JOIN M_Warehouse w ON (o.M_Warehouse_ID=w.M_Warehouse_ID)"
            + " WHERE o.M_Product_ID=" + m_M_Product_ID;
        if (m_M_Warehouse_ID != 0)
        {
            sql += " AND o.M_Warehouse_ID=" + m_M_Warehouse_ID;
        }

        if (m_M_AttributeSetInstance_ID > 0)
        {
            sql += " AND o.M_AttributeSetInstance_ID=" + m_M_AttributeSetInstance_ID;
        }

        //  Manufacturing Orders Reserved
        sql += " UNION ALL ";
        sql += "SELECT o.DatePromised, ol.QtyReserved,"
            + " productAttribute(ol.M_AttributeSetInstance_ID), ol.M_AttributeSetInstance_ID,"
            + " dt.DocBaseType, null AS Name,"
            + " dt.PrintName || ' ' || o.DocumentNo As DocumentNo, w.Name , 0 AS QtyOrdered , ol.QtyDelivered AS QtyDelivered "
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
            using var pstmt = DB.PrepareStatement(sql, null);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var line = new object?[10];
                var qtyDelivered = rs.IsDBNull(9) ? 0d : rs.GetDouble(9);
                var qtyOrdered = rs.IsDBNull(8) ? 0d : rs.GetDouble(8);
                var qtyReserved = rs.IsDBNull(1) ? 0d : rs.GetDouble(1);
                _ = qtyDelivered;
                qtyExpected += qtyOrdered;
                qtyExpected -= qtyReserved;
                line[0] = JdbcRead.GetTimestamp(rs, 0);                 //  Date
                line[1] = 0d;                                           //  Qty On Hand
                line[2] = qtyReserved;                                  //  QtyReserved
                line[3] = qtyOrdered;                                   //  QtyOrdered
                line[4] = qtyExpected;                                  //  ATP
                line[5] = JdbcRead.GetString(rs, 6);                    //  DocumentNo
                line[6] = JdbcRead.GetString(rs, 5);                    //  BPartner
                line[7] = JdbcRead.GetString(rs, 7);                    //  Warehouse
                line[8] = null;                                         //  Locator
                var asi = JdbcRead.GetString(rs, 2);
                if (showDetail && string.IsNullOrEmpty(asi))
                {
                    asi = "{" + JdbcRead.GetInt(rs, 3) + "}";
                }

                line[9] = asi;                                          //  ASI
                data.Add(line);
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, sql, e);
        }

        //  Table
        PrepareTable(m_tableAtp, columnNames,
        [
            typeof(DateTime),   //  Date
            typeof(double),     //  On Hand Quantity
            typeof(double),     //  Reserved Quantity
            typeof(double),     //  Ordered Quantity
            typeof(double),     //  ATP
            typeof(string),     //  DocNo
            typeof(string),     //  Partner
            typeof(string),     //  Warehouse
            typeof(string),     //  Locator
            typeof(string),     //  ASI
        ]);
        FillRows(m_tableAtp, data);
        m_atpLoaded = true;
        //
        m_tableAtp.AutoSize();
    }   //  initAtpTab

    /// <summary>Queries the order price history tab (Java <c>initOrderPriceHistoryTab</c>).</summary>
    private void InitOrderPriceHistoryTab()
    {
        //  Done already
        if (m_orderPriceLoaded)
        {
            return;
        }

        var columnNames = new List<string>
        {
            Msg.Translate(Env.GetCtx(), m_C_BPartner_ID == 0 ? "C_BPartner_ID" : "M_Product_ID"),
            Msg.Translate(Env.GetCtx(), "PriceActual"),
            Msg.Translate(Env.GetCtx(), "QtyOrdered"),
            Msg.Translate(Env.GetCtx(), "Discount"),
            Msg.Translate(Env.GetCtx(), "DocumentNo"),
            Msg.Translate(Env.GetCtx(), "DateOrdered"),
            Msg.Translate(Env.GetCtx(), "AD_Org_ID"),
        };

        //  Fill Data
        var data = m_C_BPartner_ID == 0
            ? QueryBPartner(false)     //  BPartner of Product
            : QueryProduct(false);     //  Product of BPartner

        //  Table
        PrepareTable(m_tableOrderPrice, columnNames,
        [
            typeof(string),     //  Product/Partner
            typeof(double),     //  Price
            typeof(double),     //  Quantity
            typeof(decimal),    //  Discount (%) to limit precision
            typeof(string),     //  DocNo
            typeof(DateTime),   //  Date
            typeof(string),     //  Org
        ]);
        FillRows(m_tableOrderPrice, data);
        m_orderPriceLoaded = true;
        //
        m_tableOrderPrice.AutoSize();
    }   //  initOrderPriceHistoryTab

    /// <summary>
    /// Builds a table's columns and column classes (the port's substitute for Java
    /// <c>setModel(new DefaultTableModel(data, columnNames))</c> + the <c>setColumnClass</c> calls).
    /// </summary>
    /// <param name="table">the table.</param>
    /// <param name="headers">the column headers.</param>
    /// <param name="classes">the column value classes.</param>
    private static void PrepareTable(MiniTable table, List<string> headers, Type[] classes)
    {
        table.SetMultiSelection(false);
        table.SetRowCount(0);
        table.Columns.Clear();
        for (var i = 0; i < headers.Count; i++)
        {
            table.AddColumn(headers[i]);
        }

        for (var i = 0; i < headers.Count; i++)
        {
            table.SetColumnClass(i, classes[i], true, headers[i]);
        }
    }

    /// <summary>Fills a table's rows (the port's substitute for Java's table model data).</summary>
    /// <param name="table">the table.</param>
    /// <param name="rows">the row values, in column order.</param>
    private static void FillRows(MiniTable table, List<object?[]> rows)
    {
        for (var row = 0; row < rows.Count; row++)
        {
            table.SetRowCount(row + 1);
            var values = rows[row];
            for (var col = 0; col < values.Length; col++)
            {
                table.SetValueAt(values[col], row, col);
            }
        }
    }
}   //  InvoiceHistory
