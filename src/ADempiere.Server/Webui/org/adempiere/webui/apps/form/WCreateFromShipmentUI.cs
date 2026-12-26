using Component = org.adempiere.webui.component;
using Compiere.Model;
using Compiere.Model.Lookup;
using Compiere.Process;
using Compiere.Util;
using org.adempiere.webui.@event;
using org.adempiere.webui.editor;
using org.adempiere.webui.panel;

namespace org.adempiere.webui.apps.form;

/// <summary>Port of <c>org.adempiere.webui.apps.form.WCreateFromShipmentUI</c> (598 J): the (deprecated) create-from-shipment
/// form. Extends the ported <see cref="Compiere.Apps.Forms.CreateFromShipment"/> model (order/invoice/RMA data, save,
/// columns); the ZK widget build-up of zkInit is substituted by the port's Component stand-ins.</summary>
[Obsolete("Deprecated in Java (FR [ 327 ] - Create From in M_InOut replaced by a Smart Browse).")]
public class WCreateFromShipmentUI : Compiere.Apps.Forms.CreateFromShipment, IFormController, ValueChangeListener
{
    /// <summary>Java ctor: creates the create-from panel and the container form (setProcessInfo runs validTable, dynInit,
    /// zkInit).</summary>
    public WCreateFromShipmentUI()
    {
        try
        {
            v_CreateFromPanel = new WCreateFromPanel(this);
            v_Container = new ShipmentContainer(this);
        }
        catch (Exception e)
        {
            log.Severe(e.Message);
        }
    }

    /// <summary>The container form (Java CustomForm v_Container).</summary>
    private CustomForm? v_Container;

    /// <summary>Main panel for create from (Java WCreateFromPanel v_CreateFromPanel).</summary>
    private WCreateFromPanel? v_CreateFromPanel;

    /// <summary>Window No (Java p_WindowNo).</summary>
    private int p_WindowNo;

    /// <summary>Java CLogger log.</summary>
    private new readonly CLogger log = CLogger.GetCLogger(typeof(WCreateFromShipmentUI));

    /// <summary>Java Label bPartnerLabel.</summary>
    protected Component.Label bPartnerLabel = new();

    /// <summary>Java WEditor bPartnerField.</summary>
    protected WEditor? bPartnerField;

    /// <summary>Java Label orderLabel.</summary>
    protected Component.Label orderLabel = new();

    /// <summary>Java Listbox orderField (ListboxFactory.newDropdownListbox()).</summary>
    protected Component.Listbox orderField = new();

    /// <summary>Java Label rmaLabel.</summary>
    protected Component.Label rmaLabel = new();

    /// <summary>Java Listbox rmaField.</summary>
    protected Component.Listbox rmaField = new();

    /// <summary>Java Label invoiceLabel.</summary>
    protected Component.Label invoiceLabel = new();

    /// <summary>Java Listbox invoiceField.</summary>
    protected Component.Listbox invoiceField = new();

    /// <summary>Java Checkbox sameWarehouseCb.</summary>
    protected Component.Checkbox sameWarehouseCb = new();

    /// <summary>Java Label locatorLabel.</summary>
    protected Component.Label locatorLabel = new();

    /// <summary>Java WLocatorEditor locatorField.</summary>
    protected WLocatorEditor locatorField = new();

    /// <summary>Java Label upcLabel.</summary>
    protected Component.Label upcLabel = new();

    /// <summary>Java WStringEditor upcField.</summary>
    protected WStringEditor upcField = new();

    /// <summary>Java boolean m_actionActive: prevents re-entrant selection events.</summary>
    private bool m_actionActive;

    /// <summary>Java anonymous CustomForm subclass: setProcessInfo records the window number, validates the table/record
    /// and runs dynInit + zkInit.</summary>
    private sealed class ShipmentContainer : CustomForm
    {
        private readonly WCreateFromShipmentUI owner;

        public ShipmentContainer(WCreateFromShipmentUI owner) => this.owner = owner;

        /// <inheritdoc />
        public override void setProcessInfo(object? processInfo)
        {
            base.setProcessInfo(processInfo);
            if (processInfo is not ProcessInfo pi)
            {
                return;
            }

            owner.p_WindowNo = pi.GetWindowNo();
            m_WindowNo = pi.GetWindowNo();
            try
            {
                // Valid for launched from a window
                owner.ValidTable(pi.GetTable_ID(), pi.GetRecord_ID());
                // Init
                if (!owner.dynInit())
                {
                    return;
                }

                owner.zkInit();
            }
            catch (Exception e)
            {
                owner.log.Severe(e.Message);
            }
        }
    }

    /// <summary>Java <c>setProcessInfo(ProcessInfo pi)</c>: delegated to the container form.</summary>
    public void setProcessInfo(ProcessInfo pi) => v_Container?.setProcessInfo(pi);

    /// <summary>Java <c>dynInit()</c>: selects the same-warehouse checkbox and registers its listener, creates the
    /// locator editor (MLocatorLookup), initialises the business partner editor/listener, marks the locator label
    /// mandatory and creates the UPC string editor with its onChange listener.</summary>
    public bool dynInit()
    {
        log.Config("");

        sameWarehouseCb.setSelected(true);
        sameWarehouseCb.addActionListener(this);
        //  load Locator
        var locator = new MLocatorLookup(Env.GetCtx(), p_WindowNo);
        locatorField = new WLocatorEditor("M_Locator_ID", true, false, true, locator, p_WindowNo);

        initBPartner(false);
        bPartnerField?.addValueChangeListener(this);
        locatorLabel.setMandatory(true);

        upcField = new WStringEditor("UPC", false, false, true, 10, 30, null, null);
        upcField.getComponent()?.addEventListener("onChange", this);

        return true;
    }

    /// <summary>Java <c>zkInit()</c>: sets the parameter label texts and the same-warehouse checkbox text/tooltip (the ZK
    /// borderlayout/grid rows are not ported).</summary>
    protected void zkInit()
    {
        _ = IsRMA();

        bPartnerLabel.setText(Msg.GetElement(Env.GetCtx(), "C_BPartner_ID"));
        orderLabel.setText(Msg.GetElement(Env.GetCtx(), "C_Order_ID", false));
        invoiceLabel.setText(Msg.GetElement(Env.GetCtx(), "C_Invoice_ID", false));
        rmaLabel.setText(Msg.Translate(Env.GetCtx(), "M_RMA_ID"));
        locatorLabel.setText(Msg.Translate(Env.GetCtx(), "M_Locator_ID"));
        sameWarehouseCb.setText(Msg.GetMsg(Env.GetCtx(), "FromSameWarehouseOnly", true));
        sameWarehouseCb.setTooltiptext(Msg.GetMsg(Env.GetCtx(), "FromSameWarehouseOnly", false));
        upcLabel.setText(Msg.GetElement(Env.GetCtx(), "UPC", false));
    }

    /// <summary>Java <c>onEvent(Event e)</c>: a selection change in the order / invoice / RMA dropdown clears the other
    /// two and loads the selected document's rows for the locator; the same-warehouse checkbox re-initialises the order
    /// list; a change in the UPC field checks the products by UPC. The ZK Event target is substituted by the event
    /// argument (one of the fields / the UPC textbox).</summary>
    public void onEvent(object? e)
    {
        if (m_actionActive)
        {
            return;
        }

        m_actionActive = true;

        //  Order
        if (ReferenceEquals(e, orderField))
        {
            var pp = orderField.getSelectedItem()?.toKeyNamePair();
            if (pp is not null && pp.Key != 0)
            {
                var cOrderId = pp.Key;
                //  set Invoice and Shipment to Null
                invoiceField.setSelectedIndex(-1);
                rmaField.setSelectedIndex(-1);
                loadOrder(cOrderId, false, getLocatorId());
            }
        }
        //  Invoice
        else if (ReferenceEquals(e, invoiceField))
        {
            var pp = invoiceField.getSelectedItem()?.toKeyNamePair();
            if (pp is not null && pp.Key != 0)
            {
                var cInvoiceId = pp.Key;
                //  set Order and Shipment to Null
                orderField.setSelectedIndex(-1);
                rmaField.setSelectedIndex(-1);
                loadInvoice(cInvoiceId, getLocatorId());
            }
        }
        // RMA
        else if (ReferenceEquals(e, rmaField))
        {
            var pp = rmaField.getSelectedItem()?.toKeyNamePair();
            if (pp is not null && pp.Key != 0)
            {
                var mRmaId = pp.Key;
                //  set Order and Shipment to Null
                orderField.setSelectedIndex(-1);
                invoiceField.setSelectedIndex(-1);
                loadRMA(mRmaId, getLocatorId());
            }
        }
        //sameWarehouseCb
        else if (ReferenceEquals(e, sameWarehouseCb))
        {
            var bpartner = bPartnerField?.getValue() is int bp ? bp : 0;
            initBPOrderDetails(bpartner, false);
        }
        else if (upcField.getComponent() is not null && ReferenceEquals(e, upcField.getComponent()))
        {
            checkProductUsingUPC();
        }

        m_actionActive = false;
    }

    /// <summary>The locator field's value as an int (0 when none).</summary>
    private int getLocatorId() => locatorField.getValue() is int id ? id : 0;

    /// <summary>Java private <c>checkProductUsingUPC()</c>: finds the products of the UPC in the model and checks their rows
    /// (setting the quantity value at column 1), then clears the UPC field and keeps focus.</summary>
    private void checkProductUsingUPC()
    {
        var upc = upcField.getDisplay();
        var model = v_CreateFromPanel?.getWListbox().getModel() as Component.ListModelTable<object?>;
        if (model is null)
        {
            return;
        }

        // Lookup UPC
        var products = Compiere.Model.Product.MProduct.GetByUPC(Env.GetCtx(), upc, null);
        foreach (var product in products)
        {
            var row = findProductRow(product.GetID());
            if (row >= 0)
            {
                var qty = model.getValueAt(row, 1);
                model.setValueAt(qty, row, 1);
                model.setValueAt(true, row, 0);
                model.updateComponent(row, row);
            }
        }

        upcField.setValue("");
        upcField.setHasFocus(true);
    }

    /// <summary>Java private <c>findProductRow(int M_Product_ID)</c>: the row whose column 4 KeyNamePair has the product
    /// key, or -1 when not found.</summary>
    private int findProductRow(int M_Product_ID)
    {
        var model = v_CreateFromPanel?.getWListbox().getModel() as Component.ListModelTable<object?>;
        if (model is null)
        {
            return -1;
        }

        for (var i = 0; i < model.getRowCount(); i++)
        {
            if (model.getValueAt(i, 4) is KeyNamePair kp && kp.Key == M_Product_ID)
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>Java <c>valueChange(ValueChangeEvent e)</c>: a C_BPartner_ID change re-initialises the order/invoice/RMA
    /// selections, then the create-from panel's table info is refreshed.</summary>
    public void valueChange(ValueChangeEvent evt)
    {
        log.Config(evt.getPropertyName() + "=" + evt.getNewValue());

        //  BPartner - load Order/Invoice/Shipment
        if ("C_BPartner_ID".Equals(evt.getPropertyName()))
        {
            var cBPartnerId = evt.getNewValue() is int v ? v : Convert.ToInt32(evt.getNewValue() ?? 0);
            initBPOrderDetails(cBPartnerId, true);
        }

        v_CreateFromPanel?.tableChanged(null);
    }

    /// <summary>Java <c>initBPartner(boolean forInvoice)</c>: creates the C_BPartner_ID search editor (column 3499), sets
    /// the current partner and loads the partner-dependent order/invoice/RMA selections.</summary>
    protected void initBPartner(bool forInvoice)
    {
        //  load BPartner
        const int AD_Column_ID = 3499; //  C_Invoice.C_BPartner_ID
        var lookup = MLookupFactory.Get(Env.GetCtx(), p_WindowNo, 0, AD_Column_ID, DisplayType.Search);
        var editor = new WSearchEditor("C_BPartner_ID", true, false, true, lookup);
        bPartnerField = editor;
        //
        var cBPartnerId = GetC_BPartner_ID();
        editor.setValue(cBPartnerId);

        //  initial loading
        initBPOrderDetails(cBPartnerId, forInvoice);
    }

    /// <summary>Java private <c>initBPInvoiceDetails(int C_BPartner_ID)</c>: fills the invoice dropdown with the partner's
    /// unshipped invoices (empty entry first), selects the first entry and registers the UPC value listener.</summary>
    private void initBPInvoiceDetails(int C_BPartner_ID)
    {
        log.Config("C_BPartner_ID" + C_BPartner_ID);

        //  load Shipments (Receipts) - Completed, Closed
        invoiceField.removeActionListener(this);
        invoiceField.removeAllItems();
        //	None
        var pp = new KeyNamePair(0, "");
        invoiceField.addItem(pp);

        var list = LoadInvoiceData(C_BPartner_ID);
        foreach (var knp in list)
        {
            invoiceField.addItem(knp);
        }

        invoiceField.setSelectedIndex(0);
        invoiceField.addActionListener(this);
        upcField.addValueChangeListener(this);
    }

    /// <summary>Java <c>initBPOrderDetails(int C_BPartner_ID, boolean forInvoice)</c>: fills the order dropdown with the
    /// partner's orders (same-warehouse filter when checked), selects the first entry and loads the invoice/RMA
    /// selections.</summary>
    protected void initBPOrderDetails(int C_BPartner_ID, bool forInvoice)
    {
        log.Config("C_BPartner_ID=" + C_BPartner_ID);
        var pp = new KeyNamePair(0, "");
        //  load PO Orders - Closed, Completed
        orderField.removeActionListener(this);
        orderField.removeAllItems();
        orderField.addItem(pp);
        //	Validate Same Warehouse
        var mWarehouseId = 0;
        if (sameWarehouseCb.Selected)
        {
            mWarehouseId = GetM_Warehouse_ID();
        }

        var list = LoadOrderData(C_BPartner_ID, forInvoice, mWarehouseId);
        foreach (var knp in list)
        {
            orderField.addItem(knp);
        }

        orderField.setSelectedIndex(0);
        orderField.addActionListener(this);

        initBPDetails(C_BPartner_ID);
    }

    /// <summary>Java <c>initBPDetails(int C_BPartner_ID)</c>: fills the invoice and RMA dropdowns for the partner.</summary>
    public void initBPDetails(int C_BPartner_ID)
    {
        initBPInvoiceDetails(C_BPartner_ID);
        initBPRMADetails(C_BPartner_ID);
    }

    /// <summary>Java private <c>initBPRMADetails(int C_BPartner_ID)</c>: fills the RMA dropdown with the partner's RMA
    /// candidates (empty entry first), selects the first entry.</summary>
    private void initBPRMADetails(int C_BPartner_ID)
    {
        rmaField.removeActionListener(this);
        rmaField.removeAllItems();
        //  None
        var pp = new KeyNamePair(0, "");
        rmaField.addItem(pp);

        var list = LoadRMAData(C_BPartner_ID);
        foreach (var knp in list)
        {
            rmaField.addItem(knp);
        }

        rmaField.setSelectedIndex(0);
        rmaField.addActionListener(this);
    }

    /// <summary>Java <c>loadOrder(int C_Order_ID, boolean forInvoice, int M_Locator_ID)</c>: loads the order's candidate
    /// lines for the locator.</summary>
    protected void loadOrder(int C_Order_ID, bool forInvoice, int M_Locator_ID)
    {
        loadTableOIS(GetOrderData(C_Order_ID, forInvoice, M_Locator_ID));
    }

    /// <summary>Java <c>loadRMA(int M_RMA_ID, int M_Locator_ID)</c>: loads the RMA's candidate lines for the locator.</summary>
    protected void loadRMA(int M_RMA_ID, int M_Locator_ID)
    {
        loadTableOIS(GetRMAData(M_RMA_ID, M_Locator_ID));
    }

    /// <summary>Java <c>loadInvoice(int C_Invoice_ID, int M_Locator_ID)</c>: loads the invoice's candidate lines for the
    /// locator.</summary>
    protected void loadInvoice(int C_Invoice_ID, int M_Locator_ID)
    {
        loadTableOIS(GetInvoiceData(C_Invoice_ID, M_Locator_ID));
    }

    /// <summary>Java <c>loadTableOIS(Vector&lt;?&gt; data)</c>: clears the table, sets a fresh ListModelTable with the rows
    /// and the OIS column names, and configures the mini table.</summary>
    protected void loadTableOIS(List<List<object?>> data)
    {
        if (v_CreateFromPanel is null)
        {
            return;
        }

        var wListbox = v_CreateFromPanel.getWListbox();
        wListbox.clear();

        //  Set Model
        var columnNames = GetOISColumnNames();
        var model = new Component.ListModelTable<object?>();
        model.setNoColumns(columnNames.Count);
        model.setNoRows(data.Count);
        for (var row = 0; row < data.Count; row++)
        {
            var line = data[row];
            for (var col = 0; col < line.Count && col < columnNames.Count; col++)
            {
                model.setDataAt(line[col], row, col);
            }
        }

        wListbox.setData(model, columnNames);

        ConfigureMiniTable(wListbox);
    }

    /// <summary>Java <c>info()</c> - false.</summary>
    public bool info() => false;

    /// <summary>Java <c>getWindowNo()</c>: the container form's window number.</summary>
    public int getWindowNo() => v_Container?.getWindowNo() ?? p_WindowNo;

    /// <summary>Java <c>dispose()</c>: disposes the container form.</summary>
    public void dispose() => v_Container?.dispose();

    /// <summary>Java <c>getForm()</c>: the container form.</summary>
    public ADForm? getForm() => v_Container;

    /// <summary>IFormController (the port interface uses the PascalCase <c>GetForm</c>): the container form.</summary>
    public ADForm? GetForm() => v_Container;
}
