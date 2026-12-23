using System.Globalization;
using Compiere.Apps;
using Compiere.Apps.Search;
using Compiere.MiniGrid;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Model.Lookup;
using Compiere.Process;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps.Forms;

/// <summary>
/// Create-From UI of the (deprecated) invoice form: parameter area (business partner, order, receipt, RMA) plus the shared
/// <see cref="VCreateFromPanel"/> with its mini table. Port of <c>org.compiere.apps.form.VCreateFromInvoiceUI</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <see cref="CreateFromInvoice"/> and implements <c>FormPanel</c>, <c>ICreateFrom</c>,
/// <c>ActionListener</c> and <c>VetoableChangeListener</c>. The port extends <see cref="CreateFromInvoice"/>, implements
/// <see cref="FormPanel"/> and <see cref="ICreateFrom"/>, and keeps the callbacks as methods
/// (<see cref="ActionPerformed"/>, <see cref="VetoableChange"/>).</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>BorderLayout</c> + <c>GridBagLayout</c>/<c>GridBagConstraints</c> → a <see cref="TableLayoutPanel"/> with the
/// same four columns and four rows (the receipt on row 2, the RMA on row 3, the order on row 0); <c>Insets</c> →
/// <see cref="Control.Margin"/>, <c>HORIZONTAL</c>/<c>WEST</c> fill the cell.</item>
/// <item><c>JLabel</c> → <see cref="CLabel"/>; <c>JComboBox</c> → <see cref="CComboBox"/> (Java's
/// <c>removeActionListener</c>/<c>addActionListener</c> pair becomes a dedicated
/// <see cref="ComboBox.SelectedIndexChanged"/> handler that is detached while the list is refilled);
/// <c>VLookup</c> is the ported lookup.</item>
/// <item><c>DefaultTableModel</c> has no port: the rows are loaded into the mini table with
/// <see cref="MiniTable.AddColumn"/> + <see cref="MiniTable.SetRowCount"/> + <see cref="MiniTable.SetValueAt"/> (the
/// private <see cref="FillTable"/>), and the selection listener is the ported
/// <see cref="MiniTable.MiniTableSelectionListener"/> delegate over <see cref="VCreateFromPanel.RowSelected"/>.</item>
/// <item><c>MDocType.DOCBASETYPE_APCreditMemo</c> is the ported <see cref="MDocType.DOCBASETYPE_APCreditMemo"/>; the RMA
/// label and combo are hidden for every other base type, exactly as in Java.</item>
/// <item><c>ICreateFrom</c> is the ported <see cref="ICreateFrom"/> of this package; <c>dispose()</c> keeps its Java name as
/// <see cref="Dispose"/>; <c>ProcessInfo</c>/<c>FormFrame</c> are the ported classes.</item>
/// </list>
/// <para>The class has no constant and no nested type in Java.</para>
/// </remarks>
[Obsolete("Deprecated in Java (FR [ 442 ] - Create From for C_Invoice replaced by a Smart Browse).")]
public class VCreateFromInvoiceUI : CreateFromInvoice, FormPanel, ICreateFrom, IVetoableChangeListener
{
    /// <summary>The hosting form frame (Java <c>v_Container</c>).</summary>
    private FormFrame? v_Container;

    /// <summary>Shared create-from panel (Java <c>v_CreateFromPanel</c>).</summary>
    private readonly VCreateFromPanel v_CreateFromPanel;

    /// <summary>Window number (Java <c>p_WindowNo</c>).</summary>
    private int p_WindowNo;

    /// <summary>Logger (Java <c>log</c>, created per instance from the runtime class).</summary>
    private new readonly CLogger log = CLogger.GetCLogger(typeof(VCreateFromInvoiceUI));

    /// <summary>Business partner label (Java <c>bPartnerLabel</c>).</summary>
    private readonly CLabel m_bPartnerLabel = new();

    /// <summary>Business partner lookup (Java <c>bPartnerField</c>).</summary>
    private VLookup? m_bPartnerField;

    /// <summary>Order label (Java <c>orderLabel</c>).</summary>
    private readonly CLabel m_orderLabel = new();

    /// <summary>Order combo (Java <c>orderField</c>).</summary>
    private readonly CComboBox m_orderField = new();

    /// <summary>Receipt label (Java <c>shipmentLabel</c>).</summary>
    private readonly CLabel m_shipmentLabel = new();

    /// <summary>Receipt combo (Java <c>shipmentField</c>).</summary>
    private readonly CComboBox m_shipmentField = new();

    /// <summary>RMA label (Java <c>rmaLabel</c>).</summary>
    private readonly CLabel m_rmaLabel = new();

    /// <summary>RMA combo (Java <c>rmaField</c>).</summary>
    private readonly CComboBox m_rmaField = new();

    /// <summary>Whether an action is being processed (Java <c>m_actionActive</c>).</summary>
    private bool m_actionActive;

    /// <summary>The selection listener the shared panel is registered as (Java registers the panel itself).</summary>
    private readonly MiniTable.MiniTableSelectionListener m_selectionListener;

    /// <summary>
    /// Creates the form and its shared panel (Java <c>VCreateFromInvoiceUI()</c>).
    /// </summary>
    public VCreateFromInvoiceUI()
    {
        v_CreateFromPanel = new VCreateFromPanel(this);
        m_selectionListener = v_CreateFromPanel.RowSelected;
    }

    /// <summary>
    /// Initialises the form (Java <c>dynInit</c>, declared <c>throws Exception</c>; the port has no checked exceptions).
    /// </summary>
    /// <returns><see langword="true"/>, as in Java.</returns>
    public bool DynInit()
    {
        log.Config(string.Empty);

        // RMA Selection option should only be available for AP Credit Memo
        if (!string.Equals(MDocType.DOCBASETYPE_APCreditMemo, GetDocBaseType(), StringComparison.Ordinal))
        {
            m_rmaLabel.Visible = false;
            m_rmaField.Visible = false;
        }

        InitBPartner(true);
        m_bPartnerField!.AddVetoableChangeListener(this);

        return true;
    }   //  dynInit

    /// <summary>
    /// Builds the parameter area (Java <c>jbInit</c>).
    /// </summary>
    private void JbInit()
    {
        m_bPartnerLabel.Text = Msg.GetElement(Env.GetCtx(), "C_BPartner_ID");
        m_orderLabel.Text = Msg.GetElement(Env.GetCtx(), "C_Order_ID", false);
        m_shipmentLabel.Text = Msg.GetElement(Env.GetCtx(), "M_InOut_ID", false);
        m_rmaLabel.Text = Msg.Translate(Env.GetCtx(), "M_RMA_ID");

        //	Add to Main Form
        v_Container?.GetContentPane()?.Controls.Add(v_CreateFromPanel);

        //	
        //	Java (VCreateFromInvoiceUI.java:136-140): parameterPanel is a BorderLayout whose CENTER holds parameterStdPanel, a
        //	GridBagLayout with the two label/field column pairs.
        var parameterPanel = v_CreateFromPanel.GetParameterPanel();
        var parameterStdPanel = new Compiere.Swing.Layout.GridBagLayout();
        var parameterHost = new CPanel();
        parameterHost.SetLayout(parameterStdPanel);
        var parameterBorder = new Compiere.Swing.Layout.BorderLayout();
        parameterPanel.SetLayout(parameterBorder);
        parameterBorder.Add(parameterPanel, parameterHost, Compiere.Swing.Layout.BorderLayout.CENTER);

        AddCell(parameterStdPanel, parameterHost, m_bPartnerLabel, 0, 0, label: true);
        AddCell(parameterStdPanel, parameterHost, m_bPartnerField, 1, 0, label: false);
        AddCell(parameterStdPanel, parameterHost, m_orderLabel, 2, 0, label: true);
        AddCell(parameterStdPanel, parameterHost, m_orderField, 3, 0, label: false);
        AddCell(parameterStdPanel, parameterHost, m_shipmentLabel, 2, 2, label: true);
        AddCell(parameterStdPanel, parameterHost, m_shipmentField, 3, 2, label: false);
        // Add RMA document selection to panel
        AddCell(parameterStdPanel, parameterHost, m_rmaLabel, 2, 3, label: true);
        AddCell(parameterStdPanel, parameterHost, m_rmaField, 3, 3, label: false);
    }   //  jbInit

    /// <summary>
    /// Adds a control to a parameter-grid cell.
    /// </summary>
    /// <param name="layout">the layout.</param>
    /// <param name="control">the control (may be <see langword="null"/>).</param>
    /// <param name="column">the column.</param>
    /// <param name="row">the row.</param>
    private static void AddCell(Compiere.Swing.Layout.GridBagLayout layout, CPanel parent, Control? control,
        int column, int row, bool label)
    {
        if (control is null)
        {
            return;
        }

        //	Java: labels EAST/NONE with Insets(5,5,5,5); fields WEST/HORIZONTAL with Insets(5,0,5,5).
        layout.Add(parent, control, new Compiere.Swing.Layout.GridBagConstraints(column, row, 1, 1, 0.0, 0.0,
            label ? Compiere.Swing.Layout.GridBagConstraints.EAST : Compiere.Swing.Layout.GridBagConstraints.WEST,
            label ? Compiere.Swing.Layout.GridBagConstraints.NONE : Compiere.Swing.Layout.GridBagConstraints.HORIZONTAL,
            label ? new Padding(5) : new Padding(0, 5, 5, 5), 0, 0));
    }

    /*************************************************************************/

    /// <summary>
    /// Handles the parameter changes (Java <c>actionPerformed</c>, which dispatched on the event source).
    /// </summary>
    /// <param name="actionCommand">the action command: <c>Order</c>, <c>Shipment</c> or <c>RMA</c>.</param>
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
            m_shipmentField.SelectedIndex = -1;
            LoadOrder(c_Order_ID, true);
        }
        //  Shipment
        else if (actionCommand == "Shipment")
        {
            var pp = m_shipmentField.SelectedItem as KeyNamePair;
            var m_InOut_ID = pp?.Key ?? 0;
            //  set Order, RMA and Invoice to Null
            m_orderField.SelectedIndex = -1;
            m_rmaField.SelectedIndex = -1;
            LoadShipment(m_InOut_ID);
        }
        //  RMA
        else if (actionCommand == "RMA")
        {
            var pp = m_rmaField.SelectedItem as KeyNamePair;
            var m_RMA_ID = pp?.Key ?? 0;
            //  set Order and Invoice to Null
            m_orderField.SelectedIndex = -1;
            m_shipmentField.SelectedIndex = -1;
            LoadRMA(m_RMA_ID);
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
            InitBPOrderDetails(c_BPartner_ID, true);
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
    /// Reloads the order/receipt/RMA lists of a business partner (Java <c>initBPOrderDetails</c>).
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
        //	For Invoice dot use Warehouse
        var list = LoadOrderData(cBPartner_ID, forInvoice, 0);
        foreach (var knp in list)
        {
            m_orderField.AddElement(knp);
        }

        m_orderField.SelectedIndex = 0;
        m_orderField.SelectedIndexChanged += OnOrderFieldChanged;

        InitBPDetails(cBPartner_ID);
    }   //  initBPartnerOIS

    /// <summary>
    /// Reloads the receipt and RMA lists (Java <c>initBPDetails</c>).
    /// </summary>
    /// <param name="cBPartner_ID">the business partner.</param>
    public void InitBPDetails(int cBPartner_ID)
    {
        InitBPShipmentDetails(cBPartner_ID);
        InitBPRMADetails(cBPartner_ID);
    }

    /// <summary>
    /// Reloads the receipt list (Java <c>initBPShipmentDetails</c>).
    /// </summary>
    /// <param name="cBPartner_ID">the business partner.</param>
    private void InitBPShipmentDetails(int cBPartner_ID)
    {
        log.Config("C_BPartner_ID" + cBPartner_ID);

        //  load Shipments (Receipts) - Completed, Closed
        m_shipmentField.SelectedIndexChanged -= OnShipmentFieldChanged;
        m_shipmentField.RemoveAllItems();
        //	None
        var pp = new KeyNamePair(0, "");
        m_shipmentField.AddElement(pp);

        var list = LoadShipmentData(cBPartner_ID);
        foreach (var knp in list)
        {
            m_shipmentField.AddElement(knp);
        }

        m_shipmentField.SelectedIndex = 0;
        m_shipmentField.SelectedIndexChanged += OnShipmentFieldChanged;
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

    /// <summary>Combo change forwarder for the order list.</summary>
    /// <param name="sender">the combo.</param>
    /// <param name="e">the event.</param>
    private void OnOrderFieldChanged(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        ActionPerformed("Order");
    }

    /// <summary>Combo change forwarder for the receipt list.</summary>
    /// <param name="sender">the combo.</param>
    /// <param name="e">the event.</param>
    private void OnShipmentFieldChanged(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        ActionPerformed("Shipment");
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

    /// <summary>
    /// Loads the order lines (Java <c>loadOrder</c>).
    /// </summary>
    /// <param name="c_Order_ID">the order.</param>
    /// <param name="forInvoice">whether the invoice match is used.</param>
    protected void LoadOrder(int c_Order_ID, bool forInvoice)
    {
        LoadTableOIS(GetOrderData(c_Order_ID, forInvoice));
    }   //  LoadOrder

    /// <summary>
    /// Loads the RMA lines (Java <c>loadRMA</c>).
    /// </summary>
    /// <param name="m_RMA_ID">the RMA.</param>
    protected void LoadRMA(int m_RMA_ID)
    {
        LoadTableOIS(GetRMAData(m_RMA_ID));
    }

    /// <summary>
    /// Loads the receipt lines (Java <c>loadShipment</c>).
    /// </summary>
    /// <param name="m_InOut_ID">the receipt.</param>
    protected void LoadShipment(int m_InOut_ID)
    {
        LoadTableOIS(GetShipmentData(m_InOut_ID));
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
    /// Forwards the selection to the shared panel (Java <c>info()</c>).
    /// </summary>
    /// <returns><see langword="false"/>, as in Java.</returns>
    public bool Info() => false;   //  infoStatement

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
}
