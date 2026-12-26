using Component = org.adempiere.webui.component;
using Compiere.Model.Lookup;
using Compiere.Process;
using Compiere.Util;
using org.adempiere.webui.@event;
using org.adempiere.webui.editor;
using org.adempiere.webui.panel;

namespace org.adempiere.webui.apps.form;

/// <summary>Port of <c>org.adempiere.webui.apps.form.WCreateFromInvoiceUI</c> (430 J): the (deprecated) create-from-invoice
/// form. Extends the ported <see cref="Compiere.Apps.Forms.CreateFromInvoice"/> model (order/shipment/RMA data, save,
/// columns); the ZK widget build-up of zkInit is substituted by the port's Component stand-ins.</summary>
[Obsolete("Deprecated in Java (FR [ 442 ] - Create From for C_Invoice replaced by a Smart Browse).")]
public class WCreateFromInvoiceUI : Compiere.Apps.Forms.CreateFromInvoice, IFormController, ValueChangeListener
{
    /// <summary>Java ctor: creates the create-from panel and the container form (setProcessInfo runs validTable, dynInit,
    /// zkInit).</summary>
    public WCreateFromInvoiceUI()
    {
        try
        {
            v_CreateFromPanel = new WCreateFromPanel(this);
            v_Container = new InvoiceContainer(this);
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
    private new readonly CLogger log = CLogger.GetCLogger(typeof(WCreateFromInvoiceUI));

    /// <summary>Java Label bPartnerLabel.</summary>
    protected Component.Label bPartnerLabel = new();

    /// <summary>Java WEditor bPartnerField.</summary>
    protected WEditor? bPartnerField;

    /// <summary>Java Label orderLabel.</summary>
    protected Component.Label orderLabel = new();

    /// <summary>Java Listbox orderField (ListboxFactory.newDropdownListbox()).</summary>
    protected Component.Listbox orderField = new();

    /// <summary>Java Label shipmentLabel.</summary>
    protected Component.Label shipmentLabel = new();

    /// <summary>Java Listbox shipmentField.</summary>
    protected Component.Listbox shipmentField = new();

    /// <summary>Java Label rmaLabel.</summary>
    protected Component.Label rmaLabel = new();

    /// <summary>Java Listbox rmaField.</summary>
    protected Component.Listbox rmaField = new();

    /// <summary>Java boolean m_actionActive: prevents re-entrant selection events.</summary>
    private bool m_actionActive;

    /// <summary>Java anonymous CustomForm subclass: setProcessInfo records the window number, validates the table/record
    /// and runs dynInit + zkInit.</summary>
    private sealed class InvoiceContainer : CustomForm
    {
        private readonly WCreateFromInvoiceUI owner;

        public InvoiceContainer(WCreateFromInvoiceUI owner) => this.owner = owner;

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

    /// <summary>Java <c>dynInit()</c>: hides the RMA selection unless the document base type is AP Credit Memo,
    /// initialises the business partner editor/listener and returns true.</summary>
    public bool dynInit()
    {
        log.Config("");

        // RMA Selection option should only be available for AP Credit Memo
        if (Compiere.Model.MDocType.DOCBASETYPE_APCreditMemo != GetDocBaseType())
        {
            rmaLabel.setVisible(false);
            rmaField.setVisible(false);
        }

        initBPartner(true);
        bPartnerField?.addValueChangeListener(this);

        return true;
    }

    /// <summary>Java <c>zkInit()</c>: sets the parameter labels (the ZK borderlayout/grid rows are not ported).</summary>
    protected void zkInit()
    {
        bPartnerLabel.setText(Msg.GetElement(Env.GetCtx(), "C_BPartner_ID"));
        orderLabel.setText(Msg.GetElement(Env.GetCtx(), "C_Order_ID", false));
        shipmentLabel.setText(Msg.GetElement(Env.GetCtx(), "M_InOut_ID", false));
        rmaLabel.setText(Msg.Translate(Env.GetCtx(), "M_RMA_ID"));
    }

    /// <summary>Java <c>onEvent(Event e)</c>: a selection change in the order / shipment / RMA dropdown clears the other two
    /// and loads the selected document's rows. The ZK Event target is substituted by the source component / event name:
    /// the event argument is the dropdown (orderField, shipmentField or rmaField).</summary>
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
            var li = orderField.getSelectedItem();
            var cOrderId = li?.Value is int v ? v : 0;
            //  set Invoice, RMA and Shipment to Null
            rmaField.setSelectedIndex(-1);
            shipmentField.setSelectedIndex(-1);
            loadOrder(cOrderId, true);
        }
        //  Shipment
        else if (ReferenceEquals(e, shipmentField))
        {
            var li = shipmentField.getSelectedItem();
            var mInOutId = li?.Value is int v ? v : 0;
            //  set Order, RMA and Invoice to Null
            orderField.setSelectedIndex(-1);
            rmaField.setSelectedIndex(-1);
            loadShipment(mInOutId);
        }
        //  RMA
        else if (ReferenceEquals(e, rmaField))
        {
            var li = rmaField.getSelectedItem();
            var mRmaId = li?.Value is int v ? v : 0;
            //  set Order and Invoice to Null
            orderField.setSelectedIndex(-1);
            shipmentField.setSelectedIndex(-1);
            loadRMA(mRmaId);
        }

        m_actionActive = false;
    }

    /// <summary>Java <c>valueChange(ValueChangeEvent e)</c>: a C_BPartner_ID change re-initialises the order / shipment /
    /// RMA selections for the partner, then the create-from panel's table info is refreshed.</summary>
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
    /// the current partner and loads the partner-dependent selections.</summary>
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

    /// <summary>Java <c>initBPOrderDetails(int C_BPartner_ID, boolean forInvoice)</c>: fills the order dropdown with the
    /// partner's orders (empty entry first), selects the first entry and loads the shipment/RMA selections.</summary>
    protected void initBPOrderDetails(int C_BPartner_ID, bool forInvoice)
    {
        log.Config("C_BPartner_ID=" + C_BPartner_ID);
        var pp = new KeyNamePair(0, "");
        //  load PO Orders - Closed, Completed
        orderField.removeActionListener(this);
        orderField.removeAllItems();
        orderField.addItem(pp);

        var list = LoadOrderData(C_BPartner_ID, forInvoice, 0);
        foreach (var knp in list)
        {
            orderField.addItem(knp);
        }

        orderField.setSelectedIndex(0);
        orderField.addActionListener(this);

        initBPDetails(C_BPartner_ID);
    }

    /// <summary>Java <c>initBPDetails(int C_BPartner_ID)</c>: fills the shipment and RMA dropdowns for the partner.</summary>
    public void initBPDetails(int C_BPartner_ID)
    {
        initBPShipmentDetails(C_BPartner_ID);
        initBPRMADetails(C_BPartner_ID);
    }

    /// <summary>Java private <c>initBPShipmentDetails(int C_BPartner_ID)</c>: fills the shipment dropdown with the
    /// partner's shipments (empty entry first), selects the first entry.</summary>
    private void initBPShipmentDetails(int C_BPartner_ID)
    {
        log.Config("C_BPartner_ID" + C_BPartner_ID);

        //  load Shipments (Receipts) - Completed, Closed
        shipmentField.removeActionListener(this);
        shipmentField.removeAllItems();
        //	None
        var pp = new KeyNamePair(0, "");
        shipmentField.addItem(pp);

        var list = LoadShipmentData(C_BPartner_ID);
        foreach (var knp in list)
        {
            shipmentField.addItem(knp);
        }

        shipmentField.setSelectedIndex(0);
        shipmentField.addActionListener(this);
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

    /// <summary>Java <c>loadOrder(int C_Order_ID, boolean forInvoice)</c>: loads the order's candidate lines.</summary>
    protected void loadOrder(int C_Order_ID, bool forInvoice)
    {
        loadTableOIS(GetOrderData(C_Order_ID, forInvoice));
    }

    /// <summary>Java <c>loadRMA(int M_RMA_ID)</c>: loads the RMA's candidate lines.</summary>
    protected void loadRMA(int M_RMA_ID)
    {
        loadTableOIS(GetRMAData(M_RMA_ID));
    }

    /// <summary>Java <c>loadShipment(int M_InOut_ID)</c>: loads the shipment's candidate lines.</summary>
    protected void loadShipment(int M_InOut_ID)
    {
        loadTableOIS(GetShipmentData(M_InOut_ID));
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
