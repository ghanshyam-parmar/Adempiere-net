using System.Globalization;
using Compiere.Apps;
using Compiere.Grid.Ed;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Model.Documents;
using Compiere.Model.Product;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps.Forms;

/// <summary>
/// Product attribute table: two attribute pickers, a price-list version and a warehouse, and a grid of products keyed by
/// the selected attribute values. Port of <c>org.compiere.apps.form.VAttributeGrid</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>CPanel</c> and implements <c>FormPanel</c>, <c>ChangeListener</c> and <c>ActionListener</c>. The
/// port extends <see cref="CPanel"/>, implements <see cref="FormPanel"/> and exposes the two callbacks as methods
/// (<see cref="StateChanged"/>, <see cref="ActionPerformed"/>) because C# uses events/delegates instead of listener
/// interfaces.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>FormPanel.dispose()</c> is implemented explicitly (<c>void FormPanel.Dispose()</c>) because a
/// <see cref="Control"/> already has <see cref="Control.Dispose()"/>.</item>
/// <item><c>BorderLayout</c> → <see cref="DockStyle"/> (tabbed pane fill, confirm panel bottom); <c>CPanel(new ALayout())</c>
/// keeps the ported <see cref="ALayout"/> engine — WinForms' <c>Controls.Add</c> has no constraint argument, so the cell
/// constraints are registered on the layout (<see cref="ALayout.AddLayoutComponent(Control,object)"/>) before the child is
/// added, exactly the documented use of the ported layout.</item>
/// <item><c>JTabbedPane</c> → <see cref="CTabbedPane"/> (<c>add</c> → <see cref="CTabbedPane.InsertTab"/>,
/// <c>addChangeListener</c> → <see cref="TabControl.SelectedIndexChanged"/>);
/// <c>ChangeListener.stateChanged</c> → <see cref="StateChanged(EventArgs?)"/>.</item>
/// <item><c>GridLayout</c> → <see cref="TableLayoutPanel"/> with the same row/column counts and a 5-pixel
/// <see cref="TableLayoutPanel.CellBorderStyle"/>-free margin; <c>BoxLayout(Y_AXIS)</c> → <see cref="FlowLayoutPanel"/>
/// with <see cref="FlowDirection.TopDown"/> and no wrapping.</item>
/// <item><c>JLabel</c> → <see cref="CLabel"/>; <c>JLabel.TRAILING</c>/<c>JLabel.RIGHT</c> → <see cref="Label.TextAlign"/>;
/// <c>VComboBox</c>/<c>CComboBox</c> are the ported combos (<c>addItem</c> → <see cref="CComboBox.AddElement"/>,
/// <c>getSelectedItem</c> → <see cref="ComboBox.SelectedItem"/>).</item>
/// <item><c>BorderFactory.createLineBorder(Color, thickness)</c> → <see cref="BorderFactory.CreateLineBorder(Color,int)"/>
/// and <c>setBorder</c> → <see cref="CPanel.SetBorder"/>.</item>
/// <item><c>PreparedStatement</c>/<c>ResultSet</c> → <see cref="DB.PrepareStatement(string,IReadOnlyList{object?},string?,int)"/>
/// with 0-based <see cref="JdbcRead"/> accessors inside <c>using</c> scopes; Java catches <c>SQLException</c>/<c>Exception</c>
/// and the port catches <see cref="Exception"/> for the same reason as the other query builders.</item>
/// <item><c>MProduct(ctx, rs, null)</c> → <see cref="MProduct(IDictionary{string,object?},System.Data.Common.DbDataReader,string?)"/>;
/// <c>MProductPrice.get</c>/<c>MStorage.getQtyAvailable</c> → <see cref="MProductPrice.Get"/>/
/// <see cref="MStorage.GetQtyAvailable(int,int,int,string?)"/>.</item>
/// <item><c>MAttribute.getKeyNamePair()</c> is not declared by the ported <see cref="MAttribute"/>; the local
/// <see cref="GetKeyNamePair"/> builds the same pair from the row's id and name (implemented locally — reported as a
/// gap).</item>
/// <item><c>GridBagLayout</c> inside a product cell → a two-column <see cref="TableLayoutPanel"/>; <c>Insets</c> →
/// <see cref="Control.Margin"/>.</item>
/// <item><c>BigDecimal</c> → <see cref="decimal"/>?; <c>DecimalFormat.format</c> → <see cref="DecimalFormat.Format"/>;
/// <c>Adempiere.startup(true)</c>/<c>FormFrame.openForm(int,String,String)</c> of the Java test harness <c>main</c> →
/// <see cref="Adempiere.Startup(bool)"/> and <see cref="FormFrame.OpenForm(int)"/> (the class-name overload is not
/// ported; the production form is instantiated by the form factory, so the harness only opens the registered form).</item>
/// </list>
/// <para><b>Constants:</b> <see cref="SerialVersionUid"/>, <see cref="MODE_VIEW"/>, <see cref="MODE_PO"/>,
/// <see cref="MODE_PRICE"/> (all 0, as in Java) and the protected <see cref="MODES"/> array. The class has no nested type
/// in Java.</para>
/// </remarks>
public class VAttributeGrid : CPanel, FormPanel
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 3207678550566202041L;

    /// <summary>View mode (Java <c>MODE_VIEW</c>).</summary>
    private const int MODE_VIEW = 0;

    /// <summary>Purchase-order mode (Java <c>MODE_PO</c>; not offered by <see cref="MODES"/>).</summary>
    private const int MODE_PO = 0;

    /// <summary>Price mode (Java <c>MODE_PRICE</c>; not offered by <see cref="MODES"/>).</summary>
    private const int MODE_PRICE = 0;

    /// <summary>Modes offered by the form (Java <c>MODES</c>).</summary>
    private static readonly string[] s_modes = [Msg.GetMsg(Env.GetCtx(), "ModeView")];

    /// <summary>Window number (Java <c>m_WindowNo</c>).</summary>
    private int m_WindowNo;

    /// <summary>The hosting form frame (Java <c>m_frame</c>).</summary>
    private FormFrame? m_frame;

    /// <summary>Product attributes (Java <c>m_attributes</c>).</summary>
    private MAttribute[]? m_attributes;

    /// <summary>Whether the grid is being built (Java <c>m_setting</c>).</summary>
    private bool m_setting;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(VAttributeGrid));

    /// <summary>Price-list version (Java <c>m_M_PriceList_Version_ID</c>).</summary>
    private int m_M_PriceList_Version_ID;

    /// <summary>Price format (Java <c>m_price</c>).</summary>
    private readonly DecimalFormat m_price = DisplayType.GetNumberFormat(DisplayType.CostPrice);

    /// <summary>Warehouse (Java <c>m_M_Warehouse_ID</c>).</summary>
    private int m_M_Warehouse_ID;

    /// <summary>Quantity format (Java <c>m_qty</c>).</summary>
    private readonly DecimalFormat m_qty = DisplayType.GetNumberFormat(DisplayType.Quantity);

    /** UI **/
    private readonly CTabbedPane m_tabbedPane = new();
    private readonly CPanel m_selectPanel;
    private readonly CLabel m_attributeLabel1 = new(Msg.GetElement(Env.GetCtx(), "M_Attribute_ID") + " 1");
    private CComboBox? m_attributeCombo1;
    private readonly CLabel m_attributeLabel2 = new(Msg.GetElement(Env.GetCtx(), "M_Attribute_ID") + " 2");
    private CComboBox? m_attributeCombo2;
    private readonly CLabel m_labelPriceList = new(Msg.GetElement(Env.GetCtx(), "M_PriceList_ID"));
    private readonly VComboBox m_pickPriceList = new();
    private readonly CLabel m_labelWarehouse = new(Msg.GetElement(Env.GetCtx(), "M_Warehouse_ID"));
    private readonly VComboBox m_pickWarehouse = new();
    private readonly ConfirmPanel m_confirmPanel = new(true);
    //
    private readonly CPanel m_gridPanel = new();
    private readonly CPanel m_modePanel = new();
    private readonly CLabel m_modeLabel = new(Msg.GetMsg(Env.GetCtx(), "Mode"));
    private readonly CComboBox m_modeCombo = new(s_modes);

    /// <summary>
    /// Creates the panel and its layout (Java's field initialisers; the select panel uses the ported ALayout engine).
    /// </summary>
    public VAttributeGrid()
    {
        m_selectPanel = new CPanel(new ALayout());
    }

    /// <summary>
    /// Initialises the form (Java <c>init</c>).
    /// </summary>
    /// <param name="windowNo">the window number.</param>
    /// <param name="frame">the hosting form frame.</param>
    public void Init(int windowNo, FormFrame frame)
    {
        m_WindowNo = windowNo;
        m_frame = frame;

        //	Layout
        frame.GetContentPane()?.Controls.Add(this);
        Dock = DockStyle.Fill;
        Controls.Add(m_tabbedPane);
        Controls.Add(m_confirmPanel);
        m_tabbedPane.Dock = DockStyle.Fill;
        m_confirmPanel.Dock = DockStyle.Bottom;
        m_tabbedPane.SelectedIndexChanged += (_, _) => StateChanged(null);
        m_confirmPanel.AddActionListener(OnActionPerformed);
        m_confirmPanel.WireButton(m_confirmPanel.GetOKButton(), ConfirmPanel.A_OK);
        m_confirmPanel.WireButton(m_confirmPanel.GetCancelButton(), ConfirmPanel.A_CANCEL);
        //
        var selectLayout = (ALayout)m_selectPanel.LayoutEngine;
        m_tabbedPane.InsertTab(Msg.GetMsg(Env.GetCtx(), "Selection"), null, m_selectPanel, null, 0);
        AddSelectCell(m_attributeLabel1, "AttributeLabel1");
        m_attributes = MAttribute.GetOfClient(Env.GetCtx(), true, true);
        var vector = new List<object?> { new KeyNamePair(0, "") };
        for (var i = 0; i < m_attributes.Length; i++)
        {
            vector.Add(GetKeyNamePair(m_attributes[i]));
        }

        m_attributeCombo1 = new CComboBox(vector);
        selectLayout.AddLayoutComponent(m_attributeCombo1, null);
        m_selectPanel.Controls.Add(m_attributeCombo1);
        selectLayout.AddLayoutComponent(m_attributeLabel2, new ALayoutConstraint(1, 0));
        m_selectPanel.Controls.Add(m_attributeLabel2);
        m_attributeCombo2 = new CComboBox(vector);
        selectLayout.AddLayoutComponent(m_attributeCombo2, null);
        m_selectPanel.Controls.Add(m_attributeCombo2);
        //
        FillPicks();
        selectLayout.AddLayoutComponent(m_labelPriceList, new ALayoutConstraint(2, 0));
        m_selectPanel.Controls.Add(m_labelPriceList);
        selectLayout.AddLayoutComponent(m_pickPriceList, null);
        m_selectPanel.Controls.Add(m_pickPriceList);
        selectLayout.AddLayoutComponent(m_labelWarehouse, new ALayoutConstraint(3, 0));
        m_selectPanel.Controls.Add(m_labelWarehouse);
        selectLayout.AddLayoutComponent(m_pickWarehouse, null);
        m_selectPanel.Controls.Add(m_pickWarehouse);
        //
        m_selectPanel.MinimumSize = new Size(300, 200);
        //
        //	Grid
        m_tabbedPane.InsertTab("AttributeGrid", null, m_gridPanel, null, 1);
        m_modePanel.Controls.Add(m_modeLabel);
        m_modePanel.Controls.Add(m_modeCombo);
        m_modeCombo.SelectedIndexChanged += (_, _) => ActionPerformed("Mode");
    }	//	init

    /// <summary>
    /// Registers the first attribute label in the select grid (Java <c>selectPanel.add(attributeLabel1, new
    /// ALayoutConstraint(0,0))</c>).
    /// </summary>
    /// <param name="control">the control.</param>
    /// <param name="name">the constraint name (unused).</param>
    private void AddSelectCell(Control control, string name)
    {
        _ = name;
        var selectLayout = (ALayout)m_selectPanel.LayoutEngine;
        selectLayout.AddLayoutComponent(control, new ALayoutConstraint(0, 0));
        m_selectPanel.Controls.Add(control);
    }

    /// <summary>
    /// Disposes the hosting frame (Java <c>dispose</c>; explicit because <see cref="Control.Dispose()"/> already exists).
    /// </summary>
    void FormPanel.Dispose()
    {
        if (m_frame is not null)
        {
            m_frame.Dispose();
        }

        m_frame = null;
    }	//	dispose

    /// <summary>
    /// Fills the price-list and warehouse pickers (Java <c>fillPicks</c>).
    /// </summary>
    private void FillPicks()
    {
        //	Price List
        var sql = "SELECT M_PriceList_Version.M_PriceList_Version_ID,"
            + " M_PriceList_Version.Name || ' (' || c.Iso_Code || ')' AS ValueName "
            + "FROM M_PriceList_Version, M_PriceList pl, C_Currency c "
            + "WHERE M_PriceList_Version.M_PriceList_ID=pl.M_PriceList_ID"
            + " AND pl.C_Currency_ID=c.C_Currency_ID"
            + " AND M_PriceList_Version.IsActive='Y' AND pl.IsActive='Y'";
        //	Add Access & Order
        sql = MRole.GetDefault().AddAccessSQL(sql, "M_PriceList_Version", true, false) // fully qualified - RO
              + " ORDER BY M_PriceList_Version.Name";
        try
        {
            m_pickPriceList.AddElement(new KeyNamePair(0, ""));
            using (var pstmt = DB.PrepareStatement(sql))
            using (var rs = pstmt.ExecuteReader())
            {
                while (rs.Read())
                {
                    var kn = new KeyNamePair(JdbcRead.GetInt(rs, 0), JdbcRead.GetString(rs, 1));
                    m_pickPriceList.AddElement(kn);
                }
            }

            //	Warehouse
            sql = "SELECT M_Warehouse_ID, Value || ' - ' || Name AS ValueName "
                + "FROM M_Warehouse "
                + "WHERE IsActive='Y'";
            sql = MRole.GetDefault().AddAccessSQL(sql, "M_Warehouse", MRole.SQL_NOTQUALIFIED, MRole.SQL_RO)
                  + " ORDER BY Value";
            m_pickWarehouse.AddElement(new KeyNamePair(0, ""));
            using (var pstmt = DB.PrepareStatement(sql))
            using (var rs = pstmt.ExecuteReader())
            {
                while (rs.Read())
                {
                    var kn = new KeyNamePair(JdbcRead.GetInt(rs, "M_Warehouse_ID"), JdbcRead.GetString(rs, "ValueName"));
                    m_pickWarehouse.AddElement(kn);
                }
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }
    }	//	fillPicks

    /// <summary>
    /// Creates the grid when the second tab is selected (Java <c>stateChanged</c>).
    /// </summary>
    /// <param name="e">the change event; unused (Java tested the source).</param>
    public void StateChanged(EventArgs? e)
    {
        _ = e;
        if (m_tabbedPane.SelectedIndex == 1)
        {
            CreateGrid();
        }
    }	//	stateChanged

    /// <summary>
    /// Handles the combo/confirm actions (Java <c>actionPerformed</c>, which dispatched on the event source).
    /// </summary>
    /// <param name="actionCommand">the action command: <c>Mode</c>, <c>Ok</c> or <c>Cancel</c>.</param>
    public void ActionPerformed(string actionCommand)
    {
        if (actionCommand == "Mode")
        {
            CreateGrid();
        }
        else if (actionCommand == ConfirmPanel.A_OK)
        {
            if (m_tabbedPane.SelectedIndex == 0)
            {
                CreateGrid();
            }
            else
            {
                GridOK();
            }
        }
        else if (actionCommand == ConfirmPanel.A_CANCEL)
        {
            m_frame?.Dispose();
        }
    }	//	actionPerformed

    /// <summary>
    /// Finishes the grid mode (Java <c>gridOK</c>).
    /// </summary>
    private void GridOK()
    {
        var mode = m_modeCombo.SelectedIndex;
        //	Create PO
        if (mode == MODE_PO)
        {
            CreatePO();
            m_modeCombo.SelectedIndex = MODE_VIEW;
            return;
        }
        //	Update Prices
        else if (mode == MODE_PRICE)
        {
            UpdatePrices();
            m_modeCombo.SelectedIndex = MODE_VIEW;
            return;
        }

        //	else if (mode == MODE_VIEW) ; (nothing to do)
        m_frame?.Dispose();
    }	//	gridOK

    /// <summary>
    /// Placeholder for the PO generation the Java release leaves empty (Java <c>createPO</c>).
    /// </summary>
    private void CreatePO()
    {
        //	Intentionally empty — Java's method body is empty.
    }

    /// <summary>
    /// Placeholder for the price update the Java release leaves empty (Java <c>updatePrices</c>).
    /// </summary>
    private void UpdatePrices()
    {
        //	Intentionally empty — Java's method body is empty.
    }

    /// <summary>
    /// Builds the attribute grid (Java <c>createGrid</c>).
    /// </summary>
    private void CreateGrid()
    {
        if (m_attributeCombo1 is null || m_setting)
        {
            return;     //	init
        }

        var indexAttr1 = m_attributeCombo1.SelectedIndex;
        var indexAttr2 = m_attributeCombo2?.SelectedIndex ?? 0;
        if (indexAttr1 == indexAttr2)
        {
            log.Warning("Same Attribute Selected");
            m_tabbedPane.SelectedIndex = 0;
            return;
        }

        m_setting = true;
        m_M_PriceList_Version_ID = 0;
        if (m_pickPriceList.SelectedItem is KeyNamePair pl)
        {
            m_M_PriceList_Version_ID = pl.Key;
        }

        m_M_Warehouse_ID = 0;
        if (m_pickWarehouse.SelectedItem is KeyNamePair wh)
        {
            m_M_Warehouse_ID = wh.Key;
        }

        //	x dimension
        var cols = 2;
        MAttributeValue?[]? xValues = null;
        if (indexAttr1 > 0)
        {
            xValues = m_attributes![indexAttr1 - 1].GetMAttributeValues();
        }

        if (xValues is not null)
        {
            cols = xValues.Length;
            log.Info("X - " + m_attributes![indexAttr1 - 1].Name + " #" + xValues.Length);
        }

        //	y dimension
        var rows = 2;
        MAttributeValue?[]? yValues = null;
        if (indexAttr2 > 0)
        {
            yValues = m_attributes![indexAttr2 - 1].GetMAttributeValues();
        }

        if (yValues is not null)
        {
            rows = yValues.Length;
            log.Info("Y - " + m_attributes![indexAttr2 - 1].Name + " #" + yValues.Length);
        }

        //
        m_gridPanel.Controls.Clear();
        //	Java (VAttributeGrid.java:349): grid = new CPanel(new GridLayout(rows, cols, 5, 5)).
        var grid = new CPanel { Dock = DockStyle.Fill, AutoSize = true };
        var gridLayout = new Compiere.Swing.Layout.GridLayout(rows, cols, 5, 5);
        grid.SetLayout(gridLayout);
        var gridScroll = new CScrollPane(grid)
        {
            Dock = DockStyle.Fill,
        };
        m_modePanel.Dock = DockStyle.Top;
        m_gridPanel.Controls.Add(gridScroll);
        m_gridPanel.Controls.Add(m_modePanel);
        //
        log.Info("Rows=" + rows + " - Cols=" + cols);
        for (var row = 0; row < rows; row++)
        {
            for (var col = 0; col < cols; col++)
            {
                MAttributeValue? xValue = null;
                if (xValues is not null && col < xValues.Length)
                {
                    xValue = xValues[col];
                }

                MAttributeValue? yValue = null;
                if (yValues is not null && row < yValues.Length)
                {
                    yValue = yValues[row];
                }

                //
                if (row == 0 && col == 0)
                {
                    //	Java: descr = new CPanel(new GridLayout(2, 1, 0, 0)).
                    var descr = new CPanel { AutoSize = true };
                    var descrLayout = new Compiere.Swing.Layout.GridLayout(2, 1, 0, 0);
                    descr.SetLayout(descrLayout);
                    if (xValues is not null)
                    {
                        descrLayout.Add(descr, new CLabel(m_attributes![indexAttr1 - 1].Name, SwingConstants.TRAILING));
                    }

                    if (yValues is not null)
                    {
                        descrLayout.Add(descr, new CLabel(m_attributes![indexAttr2 - 1].Name));
                    }

                    gridLayout.Add(grid, descr);
                }
                else if (row == 0)  //	column labels
                {
                    if (xValue is not null)
                    {
                        gridLayout.Add(grid, new CLabel(xValue.Name, SwingConstants.TRAILING));
                    }
                    else
                    {
                        gridLayout.Add(grid, new CLabel());
                    }
                }
                else if (col == 0)  //	row labels
                {
                    if (yValue is not null)
                    {
                        gridLayout.Add(grid, new CLabel(yValue.Name));
                    }
                    else
                    {
                        gridLayout.Add(grid, new CLabel());
                    }
                }
                else
                {
                    gridLayout.Add(grid, GetGridElement(xValue, yValue));
                }
            }
        }

        //
        m_tabbedPane.SelectedIndex = 1;
        m_setting = false;
        m_frame?.Pack();
    }	//	createGrid

    /// <summary>
    /// Builds one grid cell with the products that carry the two attribute values (Java <c>getGridElement</c>).
    /// </summary>
    /// <param name="xValue">the x attribute value, or <see langword="null"/>.</param>
    /// <param name="yValue">the y attribute value, or <see langword="null"/>.</param>
    /// <returns>the cell panel.</returns>
    private CPanel GetGridElement(MAttributeValue? xValue, MAttributeValue? yValue)
    {
        var element = new CPanel
        {
            AutoSize = true,
        };
        element.SetBorder(BorderFactory.CreateLineBorder(global::Adempiere.Plaf.AdempierePLAF.GetTextColor_Normal(), 2));
        //	Java (VAttributeGrid.java:411-413): element.setLayout(new BoxLayout(element, BoxLayout.Y_AXIS)).
        var elementLayout = new Compiere.Swing.Layout.BoxLayout(Compiere.Swing.Layout.BoxLayout.Y_AXIS);
        element.SetLayout(elementLayout);

        var sql = "SELECT * FROM M_Product WHERE IsActive='Y'";
        //	Product Attributes
        if (xValue is not null)
        {
            sql += " AND M_AttributeSetInstance_ID IN "
                + "(SELECT M_AttributeSetInstance_ID "
                + "FROM M_AttributeInstance "
                + "WHERE M_Attribute_ID=" + xValue.M_Attribute_ID
                + " AND M_AttributeValue_ID=" + xValue.M_AttributeValue_ID + ")";
        }

        if (yValue is not null)
        {
            sql += " AND M_AttributeSetInstance_ID IN "
                + "(SELECT M_AttributeSetInstance_ID "
                + "FROM M_AttributeInstance "
                + "WHERE M_Attribute_ID=" + yValue.M_Attribute_ID
                + " AND M_AttributeValue_ID=" + yValue.M_AttributeValue_ID + ")";
        }

        sql = MRole.GetDefault().AddAccessSQL(sql, "M_Product", MRole.SQL_NOTQUALIFIED, MRole.SQL_RO);

        var noProducts = 0;
        try
        {
            using var pstmt = DB.PrepareStatement(sql);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var product = new MProduct(Env.GetCtx(), rs, null);
                AddProduct(elementLayout, element, product);
                noProducts++;
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }

        var mode = m_modeCombo.SelectedIndex;
        //	No Products
        if (noProducts == 0 && mode == MODE_VIEW)
        {
            //	Java keeps the (commented-out) "new" button branch here; nothing is added.
        }
        else
        {
            //	Additional Elements: Java's MODE_PRICE/MODE_PO branches are empty.
        }

        return element;
    }	//	getGridElement

    /// <summary>
    /// Adds one product cell (value/price, name/quantity) to a grid element (Java <c>addProduct</c>).
    /// </summary>
    /// <param name="element">the grid element's stack.</param>
    /// <param name="product">the product.</param>
    private void AddProduct(Compiere.Swing.Layout.BoxLayout element, CPanel elementPanel, MProduct product)
    {
        var ii = new Padding(4, 2, 4, 2);
        var m_Product_ID = product.M_Product_ID;
        //	Java (VAttributeGrid.java:493-495): pe = new CPanel(); pe.setLayout(new GridBagLayout());
        //	pe.setBorder(BorderFactory.createLineBorder(Color.BLUE, 1)).
        var pe = new CPanel { AutoSize = true };
        var peLayout = new Compiere.Swing.Layout.GridBagLayout();
        pe.SetLayout(peLayout);
        pe.SetBorder(BorderFactory.CreateLineBorder(global::Adempiere.Plaf.AdempierePLAF.GetPrimary2(), 1));

        //	Product Value - Price
        var valueLabel = new CLabel(product.Value)
        {
            Margin = ii,
            Dock = DockStyle.Fill,
        };
        peLayout.Add(pe, valueLabel, new Compiere.Swing.Layout.GridBagConstraints(0, 0, 1, 1, 0.0, 0.0,
            Compiere.Swing.Layout.GridBagConstraints.WEST, Compiere.Swing.Layout.GridBagConstraints.NONE, ii, 0, 0));

        var formatted = "";
        if (m_M_PriceList_Version_ID != 0)
        {
            var pp = MProductPrice.Get(Env.GetCtx(), m_M_PriceList_Version_ID, m_Product_ID, null);
            formatted = pp is not null ? m_price.Format(pp.PriceStd ?? 0m) : "-";
        }

        var priceLabel = new CLabel(formatted, SwingConstants.RIGHT)
        {
            Margin = ii,
            Dock = DockStyle.Fill,
        };
        peLayout.Add(pe, priceLabel, new Compiere.Swing.Layout.GridBagConstraints(1, 0, 1, 1, 1.0, 0.0,
            Compiere.Swing.Layout.GridBagConstraints.EAST, Compiere.Swing.Layout.GridBagConstraints.NONE, ii, 0, 0));

        //	Product Name - Qty
        var nameLabel = new CLabel(product.Name)
        {
            Margin = ii,
            Dock = DockStyle.Fill,
        };
        peLayout.Add(pe, nameLabel, new Compiere.Swing.Layout.GridBagConstraints(0, 1, 1, 1, 0.0, 0.0,
            Compiere.Swing.Layout.GridBagConstraints.WEST, Compiere.Swing.Layout.GridBagConstraints.NONE, ii, 0, 0));

        formatted = "";
        if (m_M_Warehouse_ID != 0)
        {
            var qty = MStorage.GetQtyAvailable(m_M_Warehouse_ID, m_Product_ID, 0, null);
            formatted = qty is null ? "-" : m_qty.Format(qty.Value);
        }

        var qtyLabel = new CLabel(formatted, SwingConstants.RIGHT)
        {
            Margin = ii,
            Dock = DockStyle.Fill,
        };
        peLayout.Add(pe, qtyLabel, new Compiere.Swing.Layout.GridBagConstraints(1, 1, 1, 1, 1.0, 0.0,
            Compiere.Swing.Layout.GridBagConstraints.EAST, Compiere.Swing.Layout.GridBagConstraints.NONE, ii, 0, 0));
        //
        element.Add(elementPanel, pe);
    }	//	addProduct

    /// <summary>
    /// The key-name pair of an attribute (substitute for the unported <c>MAttribute.getKeyNamePair</c>).
    /// </summary>
    /// <param name="attribute">the attribute.</param>
    /// <returns>the pair (id and name).</returns>
    private static KeyNamePair GetKeyNamePair(MAttribute attribute)
        => new(attribute.M_Attribute_ID, attribute.Name);

    /*************************************************************************
     * 	Test
     */

    /// <summary>
    /// Java's test harness (Java <c>main</c>); it opens the registered attribute-grid form. It keeps its Java body but
    /// cannot be named <c>Main</c>: the assembly's entry point is <c>Adempiere.Main</c>, and a second <c>Main</c> would make
    /// the entry point ambiguous (CS0017).
    /// </summary>
    /// <param name="args">ignored.</param>
    public static void MainTest(string[] args)
    {
        _ = args;
        Adempiere.Startup(true);
        Env.SetContext(Env.GetCtx(), "#AD_Client_ID", 11);
        var ff = new FormFrame(0);
        ff.OpenForm(1111);
        ff.Pack();
        if (ff.GetWindow() is { } window)
        {
            AEnv.ShowCenterScreen(window);
        }
    }	//	main

    /// <summary>
    /// The window number (Java keeps the field only; the port exposes it so the dialogs can use it).
    /// </summary>
    /// <returns>the window number.</returns>
    public int GetWindowNo() => m_WindowNo;

    /// <summary>
    /// Confirms panel callback: forwards the Java action command (the <see cref="AppsAction.ActionListenerHandler"/>
    /// shape).
    /// </summary>
    /// <param name="actionCommand">the Java action command.</param>
    /// <param name="source">the control that raised it (unused).</param>
    private void OnActionPerformed(string actionCommand, Control? source)
    {
        _ = source;
        ActionPerformed(actionCommand);
    }
}	//	VAttributeTable
