using System.Globalization;
using Compiere.Apps;
using Compiere.Apps.Search;
using Compiere.Grid.Ed;
using Compiere.MiniGrid;
using Compiere.Model;
using Compiere.Model.Lookup;
using Compiere.Model.Product;
using Compiere.Process;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps.Forms;

/// <summary>
/// Create-From UI of the receipt form: parameter area (business partner, order, invoice, RMA, locator, same-warehouse,
/// UPC), the shared <see cref="VCreateFromPanel"/> with its mini table and the confirm panel. Port of
/// <c>org.compiere.apps.form.VCreateFromShipmentUI</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <see cref="CreateFromShipment"/> and implements <c>FormPanel</c>, <c>ICreateFrom</c>,
/// <c>ActionListener</c> and <c>VetoableChangeListener</c>. The port extends <see cref="CreateFromShipment"/>, implements
/// <see cref="FormPanel"/> and <see cref="ICreateFrom"/>, and keeps the action/veto callbacks as methods
/// (<see cref="ActionPerformed"/>, <see cref="VetoableChange"/>) because C# uses delegates/events instead of listener
/// interfaces.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>BorderLayout</c> + <c>GridBagLayout</c>/<c>GridBagConstraints</c> in the parameter panel → a
/// <see cref="TableLayoutPanel"/> with the same explicit rows/columns (four columns, four rows); the RMA row is only
/// filled when the receipt is a return (<see cref="CreateFromShipment.IsRMA"/>), exactly as in Java, and the cells
/// Java left empty stay empty. <c>Insets</c> → <see cref="Control.Margin"/>.</item>
/// <item><c>JLabel</c> → <see cref="CLabel"/>; <c>JComboBox</c> → <see cref="CComboBox"/> (Java's
/// <c>removeActionListener</c>/<c>addActionListener</c> pair becomes a flag-guarded
/// <see cref="ComboBox.SelectedIndexChanged"/> handler); <c>JTextField</c> → <see cref="CTextField"/>;
/// <c>JCheckBox</c> → <see cref="CCheckBox"/>; <c>VLookup</c>/<c>VLocator</c> are the ported editors.</item>
/// <item><c>DefaultTableModel</c> has no port: the rows returned by the model half are loaded with
/// <see cref="MiniTable.AddColumn"/> + <see cref="MiniTable.SetRowCount"/> + <see cref="MiniTable.SetValueAt"/> (the
/// private <see cref="FillTable"/>), and the selection listener is the ported
/// <see cref="MiniTable.MiniTableSelectionListener"/> delegate over <see cref="VCreateFromPanel.RowSelected"/>.</item>
/// <item>Java's custom cell editor (<c>InnerLocatorTableCellEditor</c>, an <c>AbstractCellEditor</c> that turns the typed
/// text into a locator) has no WinForms counterpart that can be attached to a <see cref="DataGridViewColumn"/> without a
/// new editing-control class; the port keeps the same behaviour in <see cref="ApplyLocatorEditor"/>, called from the mini
/// table's <see cref="DataGridView.CellEndEdit"/> event: the typed text is looked up with the same
/// <c>M_Locator.Value</c> query and replaced by the locator key-name pair (invalid text shows the same message box; the
/// port uses <see cref="ADialog"/> where Java used <c>JOptionPane</c>). The nested editor class therefore has no direct
/// port — its member set (value, editor text, get/set) is covered by the event method (reported as a gap).</item>
/// <item><c>ICreateFrom</c> is the ported <see cref="ICreateFrom"/> of this package (not the obsolete
/// <c>Compiere.Grid.ICreateFrom</c>); <c>dispose()</c> keeps its Java name as <see cref="Dispose"/>.</item>
/// <item><c>ProcessInfo</c> is the ported <see cref="ProcessInfo"/>; <c>FormFrame.getContentPane()</c> →
/// <see cref="FormFrame.GetContentPane"/> plus docking.</item>
/// <item><c>MProduct.getByUPC</c> keeps its Java name as <see cref="MProduct.GetByUPC"/>;
/// <c>Query(...).setParameters(...).setClient_ID().first()</c> → <see cref="Query.SetParameters(object?[])"/>,
/// <see cref="Query.SetClient_ID"/> and <see cref="Query.First{T}"/>.</item>
/// </list>
/// <para><b>Constants:</b> the Java <c>serialVersionUID</c> of the nested editor
/// (<see cref="InnerLocatorTableCellEditorSerialVersionUid"/>) is kept although the class is replaced. The class has no
/// other constant and no nested type of its own in the port.</para>
/// </remarks>
[Obsolete("Deprecated in Java (FR [ 327 ] - Create From for M_InOut replaced by a Smart Browse).")]
public class VCreateFromShipmentUI : CreateFromShipment, FormPanel, ICreateFrom, IVetoableChangeListener
{
    /// <summary>Serial version UID of the Java nested editor (Java <c>InnerLocatorTableCellEditor.serialVersionUID</c>).</summary>
    public const long InnerLocatorTableCellEditorSerialVersionUid = -7143484413792778213L;

    /// <summary>The hosting form frame (Java <c>v_Container</c>).</summary>
    private FormFrame? v_Container;

    /// <summary>Shared create-from panel (Java <c>v_CreateFromPanel</c>).</summary>
    private readonly VCreateFromPanel v_CreateFromPanel;

    /// <summary>Window number (Java <c>p_WindowNo</c>).</summary>
    private int p_WindowNo;

    /// <summary>Logger (Java <c>log</c>, created per instance from the runtime class).</summary>
    private new readonly CLogger log = CLogger.GetCLogger(typeof(VCreateFromShipmentUI));

    /// <summary>Business partner label (Java <c>bPartnerLabel</c>).</summary>
    private readonly CLabel m_bPartnerLabel = new();

    /// <summary>Business partner lookup (Java <c>bPartnerField</c>).</summary>
    private VLookup? m_bPartnerField;

    /// <summary>Order label (Java <c>orderLabel</c>).</summary>
    private readonly CLabel m_orderLabel = new();

    /// <summary>Order combo box (Java <c>orderField</c>).</summary>
    private readonly CComboBox m_orderField = new();

    /// <summary>Invoice label (Java <c>invoiceLabel</c>).</summary>
    private readonly CLabel m_invoiceLabel = new();

    /// <summary>Invoice combo box (Java <c>invoiceField</c>).</summary>
    private readonly CComboBox m_invoiceField = new();

    /// <summary>RMA label (Java <c>rmaLabel</c>).</summary>
    private readonly CLabel m_rmaLabel = new();

    /// <summary>RMA combo box (Java <c>rmaField</c>).</summary>
    private readonly CComboBox m_rmaField = new();

    /// <summary>UPC label (Java <c>upcLabel</c>).</summary>
    private readonly CLabel m_upcLabel = new();

    /// <summary>UPC field (Java <c>upcField</c>).</summary>
    private readonly CTextField m_upcField = new();

    /// <summary>Same-warehouse check box (Java <c>sameWarehouseCb</c>).</summary>
    private readonly CCheckBox m_sameWarehouseCb = new();

    /// <summary>
    /// Tooltip service of the parameter editors (the port's replacement for <c>setToolTipText</c>: a WinForms control has
    /// no tooltip property, tooltips are shown through a <see cref="ToolTip"/> provider).
    /// </summary>
    private readonly ToolTip m_toolTip = new();

    /// <summary>Locator label (Java <c>locatorLabel</c>).</summary>
    private readonly CLabel m_locatorLabel = new();

    /// <summary>Locator editor (Java <c>locatorField</c>).</summary>
    private VLocator? m_locatorField;

    /// <summary>Whether an action is being processed (Java <c>m_actionActive</c>).</summary>
    private bool m_actionActive;

    /// <summary>
    /// Creates the form and its shared panel (Java <c>VCreateFromShipmentUI()</c>).
    /// </summary>
    public VCreateFromShipmentUI()
    {
        v_CreateFromPanel = new VCreateFromPanel(this);
        m_selectionListener = v_CreateFromPanel.RowSelected;
    }

    /// <summary>
    /// Initialises the lookups (Java <c>dynInit</c>, declared <c>throws Exception</c>; the port has no checked
    /// exceptions).
    /// </summary>
    /// <returns><see langword="true"/>, as in Java.</returns>
    public bool DynInit()
    {
        log.Config(string.Empty);

        //  load Locator
        var locator = new MLocatorLookup(Env.GetCtx(), p_WindowNo);
        m_locatorField = new VLocator("M_Locator_ID", true, false, true, locator, p_WindowNo);
        m_sameWarehouseCb.Checked = true;
        m_sameWarehouseCb.CheckedChanged += (_, _) => ActionPerformed("SameWarehouse");

        InitBPartner(false);
        m_bPartnerField!.AddVetoableChangeListener(this);

        return true;
    }   //  dynInit

    /// <summary>
    /// Builds the parameter area (Java <c>jbInit</c>).
    /// </summary>
    private void JbInit()
    {
        //	Yamel Senih FR [ 114 ] remove hardcode
        var isRMAWindow = IsRMA();

        m_bPartnerLabel.Text = Msg.GetElement(Env.GetCtx(), "C_BPartner_ID");
        m_orderLabel.Text = Msg.GetElement(Env.GetCtx(), "C_Order_ID", false);
        m_locatorLabel.Text = Msg.Translate(Env.GetCtx(), "M_Locator_ID");
        m_invoiceLabel.Text = Msg.GetElement(Env.GetCtx(), "C_Invoice_ID", false);
        m_sameWarehouseCb.Text = Msg.GetMsg(Env.GetCtx(), "FromSameWarehouseOnly", true);
        m_toolTip.SetToolTip(m_sameWarehouseCb, Msg.GetMsg(Env.GetCtx(), "FromSameWarehouseOnly", false));
        m_rmaLabel.Text = Msg.Translate(Env.GetCtx(), "M_RMA_ID");
        m_upcLabel.Text = Msg.GetElement(Env.GetCtx(), "UPC", false);

        //	Add to Main Form
        v_Container?.GetContentPane()?.Controls.Add(v_CreateFromPanel);

        //	
        //	Java (VCreateFromShipmentUI.java): parameterPanel is a BorderLayout whose CENTER holds parameterStdPanel, a GridBagLayout.
        var parameterPanel = v_CreateFromPanel.GetParameterPanel();
        var parameterStdPanel = new Compiere.Swing.Layout.GridBagLayout();
        var parameterHost = new CPanel();
        parameterHost.SetLayout(parameterStdPanel);
        var parameterBorder = new Compiere.Swing.Layout.BorderLayout();
        parameterPanel.SetLayout(parameterBorder);
        parameterBorder.Add(parameterPanel, parameterHost, Compiere.Swing.Layout.BorderLayout.CENTER);

        AddCell(parameterStdPanel, parameterHost, m_bPartnerLabel, 0, 0);
        AddCell(parameterStdPanel, parameterHost, m_bPartnerField, 1, 0);

        if (!isRMAWindow)
        {
            AddCell(parameterStdPanel, parameterHost, m_orderLabel, 2, 0);
            AddCell(parameterStdPanel, parameterHost, m_orderField, 3, 0);

            AddCell(parameterStdPanel, parameterHost, m_invoiceLabel, 2, 1);
            AddCell(parameterStdPanel, parameterHost, m_invoiceField, 3, 1);
        }

        AddCell(parameterStdPanel, parameterHost, m_locatorLabel, 0, 1);
        AddCell(parameterStdPanel, parameterHost, m_locatorField, 1, 1);
        AddCell(parameterStdPanel, parameterHost, m_sameWarehouseCb, 1, 2);
        AddCell(parameterStdPanel, parameterHost, m_upcLabel, 0, 3);
        AddCell(parameterStdPanel, parameterHost, m_upcField, 1, 3);

        if (isRMAWindow)
        {
            // Add RMA document selection to panel
            AddCell(parameterStdPanel, parameterHost, m_rmaLabel, 2, 2);
            AddCell(parameterStdPanel, parameterHost, m_rmaField, 3, 2);
        }

        //	Locator cell of the mini table (Java's InnerLocatorTableCellEditor, see ApplyLocatorEditor).
        var miniTable = v_CreateFromPanel.GetMiniTable();
        miniTable.CellEndEdit += (_, e) =>
        {
            if (e.ColumnIndex == miniTable.ConvertColumnIndexToView(3))
            {
                ApplyLocatorEditor(e.RowIndex);
            }
        };
    }   //  jbInit

    /// <summary>
    /// Adds a control to a parameter-grid cell.
    /// </summary>
    /// <param name="layout">the layout.</param>
    /// <param name="control">the control (may be <see langword="null"/>).</param>
    /// <param name="column">the column.</param>
    /// <param name="row">the row.</param>
    private static void AddCell(Compiere.Swing.Layout.GridBagLayout layout, CPanel parent, Control? control, int column, int row)
    {
        if (control is null)
        {
            return;
        }

        //	Java: labels EAST/NONE, fields WEST/HORIZONTAL, Insets(5) on both.
        var isLabel = control is CLabel;
        layout.Add(parent, control, new Compiere.Swing.Layout.GridBagConstraints(column, row, 1, 1, isLabel ? 0.0 : 1.0, 0.0,
            isLabel ? Compiere.Swing.Layout.GridBagConstraints.EAST : Compiere.Swing.Layout.GridBagConstraints.WEST,
            isLabel ? Compiere.Swing.Layout.GridBagConstraints.NONE : Compiere.Swing.Layout.GridBagConstraints.HORIZONTAL,
            new Padding(5), 0, 0));
    }

    /*************************************************************************/

    /// <summary>
    /// Handles the parameter changes (Java <c>actionPerformed</c>, which dispatched on the event source).
    /// </summary>
    /// <param name="actionCommand">the action command: <c>Order</c>, <c>Invoice</c>, <c>RMA</c>, <c>SameWarehouse</c>,
    /// <c>Upc</c> or the confirm panel's <c>Ok</c>/<c>Cancel</c>.</param>
    public void ActionPerformed(string actionCommand)
    {
        log.Config("Action=" + actionCommand);

        if (m_actionActive)
        {
            return;
        }

        m_actionActive = true;
        //  Order
        if (actionCommand == "Order")
        {
            var pp = m_orderField.SelectedItem as KeyNamePair;
            var c_Order_ID = pp?.Key ?? 0;
            //  set Invoice, RMA and Shipment to Null
            m_rmaField.SelectedIndex = -1;
            m_invoiceField.SelectedIndex = -1;
            LoadOrder(c_Order_ID, false, GetLocatorId());
        }
        //  Invoice
        else if (actionCommand == "Invoice")
        {
            var pp = m_invoiceField.SelectedItem as KeyNamePair;
            var c_Invoice_ID = pp?.Key ?? 0;
            //  set Order, RMA to Null
            m_orderField.SelectedIndex = -1;
            m_rmaField.SelectedIndex = -1;
            LoadInvoice(c_Invoice_ID, GetLocatorId());
        }
        //  RMA
        else if (actionCommand == "RMA")
        {
            var pp = m_rmaField.SelectedItem as KeyNamePair;
            var m_RMA_ID = pp?.Key ?? 0;
            //  set Order and Invoice to Null
            m_orderField.SelectedIndex = -1;
            m_invoiceField.SelectedIndex = -1;
            LoadRMA(m_RMA_ID, GetLocatorId());
        }
        //sameWarehouseCb
        else if (actionCommand == "SameWarehouse")
        {
            InitBPOrderDetails(Convert.ToInt32(m_bPartnerField?.GetValue() ?? 0, CultureInfo.InvariantCulture), false);
        }
        else if (actionCommand == "Upc")
        {
            CheckProductUsingUPC();
        }

        m_actionActive = false;
    }   //  actionPerformed

    /// <summary>
    /// Reacts to a lookup change (Java <c>vetoableChange</c>).
    /// </summary>
    /// <param name="e">the change event.</param>
    public void VetoableChange(PropertyChangeEvent e)
    {
        log.Config(e.PropertyName + "=" + e.NewValue);

        //  BPartner - load Order/Invoice/Shipment
        if (e.PropertyName == "C_BPartner_ID")
        {
            var c_BPartner_ID = Convert.ToInt32(e.NewValue ?? 0, CultureInfo.InvariantCulture);
            InitBPOrderDetails(c_BPartner_ID, false);
        }

        v_CreateFromPanel.TableChanged(null);
    }   //  vetoableChange

    /**************************************************************************
     *  Load BPartner Field
     */

    /// <summary>
    /// Loads the business partner lookup and the dependent lists (Java <c>initBPartner</c>).
    /// </summary>
    /// <param name="forInvoice">whether invoices are created.</param>
    protected void InitBPartner(bool forInvoice)
    {
        //  load BPartner
        var ad_Column_ID = 3499;        //  C_Invoice.C_BPartner_ID
        var lookup = MLookupFactory.Get(Env.GetCtx(), p_WindowNo, 0, ad_Column_ID, DisplayType.Search);
        m_bPartnerField = new VLookup("C_BPartner_ID", true, false, true, lookup);
        //
        var c_BPartner_ID = GetC_BPartner_ID();
        m_bPartnerField.SetValue(c_BPartner_ID);

        //  initial loading
        InitBPOrderDetails(c_BPartner_ID, forInvoice);
    }   //  initBPartner

    /// <summary>
    /// Reloads the order/invoice/RMA lists of a business partner (Java <c>initBPOrderDetails</c>).
    /// </summary>
    /// <param name="cBPartner_ID">the business partner.</param>
    /// <param name="forInvoice">whether invoices are created.</param>
    protected void InitBPOrderDetails(int cBPartner_ID, bool forInvoice)
    {
        log.Config("C_BPartner_ID=" + cBPartner_ID);
        var pp = new KeyNamePair(0, "");
        //  load PO Orders - Closed, Completed
        m_orderField.SelectedIndexChanged -= OnOrderFieldChanged;
        m_orderField.RemoveAllItems();
        m_orderField.AddElement(pp);
        var m_M_Warehouse_ID = 0;
        //	Validate Same Warehouse
        if (m_sameWarehouseCb.Checked)
        {
            m_M_Warehouse_ID = GetM_Warehouse_ID();
        }

        //	Get Data from Order
        var list = LoadOrderData(cBPartner_ID, forInvoice, m_M_Warehouse_ID);
        foreach (var knp in list)
        {
            m_orderField.AddElement(knp);
        }

        m_orderField.SelectedIndex = 0;
        m_orderField.SelectedIndexChanged += OnOrderFieldChanged;

        InitBPDetails(cBPartner_ID);
    }   //  initBPartnerOIS

    /// <summary>
    /// Reloads the invoice and RMA lists (Java <c>initBPDetails</c>).
    /// </summary>
    /// <param name="cBPartner_ID">the business partner.</param>
    public void InitBPDetails(int cBPartner_ID)
    {
        InitBPInvoiceDetails(cBPartner_ID);
        InitBPRMADetails(cBPartner_ID);
    }

    /// <summary>
    /// Reloads the invoice list (Java <c>initBPInvoiceDetails</c>).
    /// </summary>
    /// <param name="cBPartner_ID">the business partner.</param>
    private void InitBPInvoiceDetails(int cBPartner_ID)
    {
        log.Config("C_BPartner_ID" + cBPartner_ID);

        //  load Shipments (Receipts) - Completed, Closed
        m_invoiceField.SelectedIndexChanged -= OnInvoiceFieldChanged;
        m_invoiceField.RemoveAllItems();
        //	None
        var pp = new KeyNamePair(0, "");
        m_invoiceField.AddElement(pp);

        var list = LoadInvoiceData(cBPartner_ID);
        foreach (var knp in list)
        {
            m_invoiceField.AddElement(knp);
        }

        m_invoiceField.SelectedIndex = 0;
        m_invoiceField.SelectedIndexChanged += OnInvoiceFieldChanged;
        m_upcField.KeyDown += OnUpcFieldKeyDown;
    }

    /// <summary>
    /// Reloads the RMA list (Java <c>initBPRMADetails</c>).
    /// </summary>
    /// <param name="cBPartner_ID">the business partner.</param>
    private void InitBPRMADetails(int cBPartner_ID)
    {
        m_rmaField.SelectedIndexChanged -= OnRmaFieldChanged;
        m_rmaField.RemoveAllItems();
        //  None
        var pp = new KeyNamePair(0, "");
        m_rmaField.AddElement(pp);

        var list = LoadRMAData(cBPartner_ID);
        foreach (var knp in list)
        {
            m_rmaField.AddElement(knp);
        }

        m_rmaField.SelectedIndex = 0;
        m_rmaField.SelectedIndexChanged += OnRmaFieldChanged;
    }

    /// <summary>Combo change forwarder for the order list (Java <c>actionPerformed</c> on <c>orderField</c>).</summary>
    /// <param name="sender">the combo.</param>
    /// <param name="e">the event.</param>
    private void OnOrderFieldChanged(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        ActionPerformed("Order");
    }

    /// <summary>Combo change forwarder for the invoice list.</summary>
    /// <param name="sender">the combo.</param>
    /// <param name="e">the event.</param>
    private void OnInvoiceFieldChanged(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        ActionPerformed("Invoice");
    }

    /// <summary>Combo change forwarder for the RMA list.</summary>
    /// <param name="sender">the combo.</param>
    /// <param name="e">the event.</param>
    private void OnRmaFieldChanged(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        ActionPerformed("RMA");
    }

    /// <summary>Enter-key forwarder of the UPC field.</summary>
    /// <param name="sender">the field.</param>
    /// <param name="e">the key event.</param>
    private void OnUpcFieldKeyDown(object? sender, KeyEventArgs e)
    {
        _ = sender;
        if (e.KeyCode == Keys.Enter)
        {
            ActionPerformed("Upc");
        }
    }

    /// <summary>
    /// Loads the order lines (Java <c>loadOrder</c>).
    /// </summary>
    /// <param name="c_Order_ID">the order.</param>
    /// <param name="forInvoice">whether the invoice match is used.</param>
    /// <param name="m_Locator_ID">the default locator.</param>
    protected void LoadOrder(int c_Order_ID, bool forInvoice, int m_Locator_ID)
    {
        LoadTableOIS(GetOrderData(c_Order_ID, forInvoice, m_Locator_ID));
    }   //  LoadOrder

    /// <summary>
    /// Loads the RMA lines (Java <c>loadRMA</c>).
    /// </summary>
    /// <param name="m_RMA_ID">the RMA.</param>
    /// <param name="m_Locator_ID">the default locator.</param>
    protected void LoadRMA(int m_RMA_ID, int m_Locator_ID)
    {
        LoadTableOIS(GetRMAData(m_RMA_ID, m_Locator_ID));
    }

    /// <summary>
    /// Loads the invoice lines (Java <c>loadInvoice</c>).
    /// </summary>
    /// <param name="c_Invoice_ID">the invoice.</param>
    /// <param name="m_Locator_ID">the default locator.</param>
    protected void LoadInvoice(int c_Invoice_ID, int m_Locator_ID)
    {
        LoadTableOIS(GetInvoiceData(c_Invoice_ID, m_Locator_ID));
    }

    /// <summary>
    /// Fills the mini table with the loaded rows (Java <c>loadTableOIS</c>).
    /// </summary>
    /// <param name="data">the rows.</param>
    protected void LoadTableOIS(List<List<object?>> data)
    {
        var miniTable = v_CreateFromPanel.GetMiniTable();
        //  Remove previous listeners
        miniTable.RemoveMiniTableSelectionListener(m_selectionListener);
        //  Set Model
        FillTable(miniTable, GetOISColumnNames(), data);
        // 
        ConfigureMiniTable(miniTable);
        miniTable.AddMiniTableSelectionListener(m_selectionListener);
    }   //  loadOrder

    /// <summary>
    /// Checks the UPC value and selects the matching product rows (Java <c>checkProductUsingUPC</c>).
    /// </summary>
    private void CheckProductUsingUPC()
    {
        var upc = m_upcField.Text;
        var miniTable = v_CreateFromPanel.GetMiniTable();
        // Lookup UPC
        var products = MProduct.GetByUPC(Env.GetCtx(), upc, null);
        foreach (var product in products)
        {
            var row = FindProductRow(product.GetID());
            if (row >= 0)
            {
                var qty = miniTable.GetValueAt(row, 1);
                miniTable.SetValueAt(qty, row, 1);
                miniTable.SetValueAt(true, row, 0);
                miniTable.InvalidateRow(row);
            }
        }

        m_upcField.Text = string.Empty;
        m_upcField.Focus();
    }

    /// <summary>
    /// Finds the row of a product, or -1 (Java <c>findProductRow</c>).
    /// </summary>
    /// <param name="m_Product_ID">the product.</param>
    /// <returns>the row index, or -1.</returns>
    private int FindProductRow(int m_Product_ID)
    {
        var miniTable = v_CreateFromPanel.GetMiniTable();
        for (var i = 0; i < miniTable.GetRowCount(); i++)
        {
            if (miniTable.GetValueAt(i, 4) is KeyNamePair kp && kp.Key == m_Product_ID)
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>
    /// Configures the mini table and installs the locator editing behaviour (Java <c>configureMiniTable</c> with the
    /// custom cell editor).
    /// </summary>
    /// <param name="miniTable">the table.</param>
    protected override void ConfigureMiniTable(IMiniTable miniTable)
    {
        base.ConfigureMiniTable(miniTable);
        //	Java installs InnerLocatorTableCellEditor on column 3; WinForms has no compatible cell editor for the ported
        //	MiniTable, so the same logic runs from CellEndEdit (see ApplyLocatorEditor and JbInit).
    }

    /// <summary>
    /// Replaces the typed locator text by the locator key-name pair (Java <c>InnerLocatorTableCellEditor.getCellEditorValue</c>).
    /// </summary>
    /// <param name="row">the edited row.</param>
    private void ApplyLocatorEditor(int row)
    {
        const int locatorColumn = 3;
        var miniTable = v_CreateFromPanel.GetMiniTable();
        var value = miniTable.GetValueAt(row, locatorColumn) as KeyNamePair;
        var locatorValue = value?.Name ?? miniTable.GetValueAt(row, locatorColumn)?.ToString() ?? string.Empty;

        try
        {
            // Lookup locator using value
            var loc = new Query(Env.GetCtx(), MLocator.Table_Name, "value=?", null)
                .SetParameters(locatorValue)
                .SetClient_ID()
                .First<MLocator>();

            // Set new keyNamePair for minitable
            if (loc is not null)
            {
                miniTable.SetValueAt(GetLocatorKeyNamePair(loc.GetID()), row, locatorColumn);
            }
        }
        catch (Exception)
        {
            var message = Msg.GetMsg(Env.GetCtx(), "Invalid") + " " + locatorValue;
            ADialog.Error(GetWindowNo(), v_CreateFromPanel, message);
        }
    }

    /// <summary>
    /// Forwards the selection to the shared panel (Java <c>ICreateFrom.info</c>).
    /// </summary>
    /// <returns><see langword="false"/>, as in Java.</returns>
    public bool Info() => false;

    /// <summary>
    /// Initialises the form (Java <c>init</c>).
    /// </summary>
    /// <param name="windowNo">the window number.</param>
    /// <param name="frame">the hosting form frame.</param>
    public void Init(int windowNo, FormFrame frame)
    {
        p_WindowNo = windowNo;
        v_Container = frame;
        var info = frame.GetProcessInfo();
        try
        {
            //	Valid for launched from a window
            if (info is not null)
            {
                //	Valid Table and Record
                ValidTable(info.GetTable_ID(), info.GetRecord_ID());
            }

            //	Init
            if (!DynInit())
            {
                return;
            }

            JbInit();
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, string.Empty, e);
        }
    }

    /// <summary>
    /// Disposes the hosting frame (Java <c>dispose</c>).
    /// </summary>
    public void Dispose()
    {
        if (v_Container is not null)
        {
            v_Container.Dispose();
        }

        v_Container = null;
    }

    /// <summary>
    /// The window number (Java <c>getWindowNo</c>).
    /// </summary>
    /// <returns>the window number.</returns>
    public int GetWindowNo() => p_WindowNo;

    /// <summary>
    /// The selected locator from the locator field, or 0 (Java's
    /// <c>locatorField.getValue() != null ? ((Integer)…).intValue() : 0</c>).
    /// </summary>
    /// <returns>the locator id, or 0.</returns>
    private int GetLocatorId()
    {
        var value = m_locatorField?.GetValue();
        return value is null ? 0 : Convert.ToInt32(value, CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Loads a list of rows into a mini table (substitute for Java's <c>new DefaultTableModel(data, columnNames)</c>).
    /// </summary>
    /// <param name="table">the table.</param>
    /// <param name="columnNames">the headers.</param>
    /// <param name="data">the rows.</param>
    private static void FillTable(MiniTable table, List<string> columnNames, List<List<object?>> data)
    {
        table.Columns.Clear();
        table.Rows.Clear();

        foreach (var columnName in columnNames)
        {
            table.AddColumn(columnName);
        }

        table.SetRowCount(data.Count);
        for (var row = 0; row < data.Count; row++)
        {
            var cells = data[row];
            for (var col = 0; col < cells.Count && col < table.Columns.Count; col++)
            {
                table.SetValueAt(cells[col], row, col);
            }
        }
    }

    /// <summary>
    /// The selection listener the shared panel is registered as (Java <c>addMiniTableSelectionListener(v_CreateFromPanel)</c>).
    /// </summary>
    private readonly MiniTable.MiniTableSelectionListener m_selectionListener;

}
