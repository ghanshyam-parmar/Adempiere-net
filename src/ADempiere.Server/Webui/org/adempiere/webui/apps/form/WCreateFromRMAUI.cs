using Component = org.adempiere.webui.component;
using Compiere.Model.Lookup;
using Compiere.Process;
using Compiere.Util;
using org.adempiere.webui.@event;
using org.adempiere.webui.editor;
using org.adempiere.webui.panel;

namespace org.adempiere.webui.apps.form;

/// <summary>Port of <c>org.adempiere.webui.apps.form.WCreateFromRMAUI</c> (231 J): the (deprecated) create-from-RMA form.
/// Extends the ported <see cref="Compiere.Apps.Forms.CreateFromRMA"/> model (RMA candidate rows, save, columns); the ZK
/// widget build-up of zkInit is substituted by the port's Component stand-ins.</summary>
public class WCreateFromRMAUI : Compiere.Apps.Forms.CreateFromRMA, IFormController, ValueChangeListener
{
    /// <summary>Logger (Java log).</summary>
    private new static readonly CLogger log = CLogger.GetCLogger(typeof(WCreateFromRMAUI));

    /// <summary>Main panel for create from (Java WCreateFromPanel v_CreateFromPanel).</summary>
    private WCreateFromPanel? v_CreateFromPanel;

    /// <summary>The container form (Java CustomForm v_Container: anonymous subclass overriding setProcessInfo).</summary>
    private RmaContainer? v_Container;

    /// <summary>Window No (Java p_WindowNo).</summary>
    private int p_WindowNo;

    /// <summary>Java Label bPartnerLabel.</summary>
    protected Component.Label bPartnerLabel = new();

    /// <summary>Java WEditor bPartnerField.</summary>
    protected WEditor? bPartnerField;

    /// <summary>Java ctor: creates the create-from panel and the container form whose <c>setProcessInfo</c> runs
    /// validTable, dynInit and zkInit.</summary>
    public WCreateFromRMAUI()
    {
        try
        {
            v_CreateFromPanel = new WCreateFromPanel(this);
            v_Container = new RmaContainer(this);
        }
        catch (Exception e)
        {
            log.Severe(e.Message);
        }
    }

    /// <summary>Java anonymous <c>CustomForm</c> subclass: <c>setProcessInfo(ProcessInfo pi)</c> records the window number,
    /// validates the table/record, then runs dynInit and zkInit.</summary>
    private sealed class RmaContainer : CustomForm
    {
        private readonly WCreateFromRMAUI owner;

        public RmaContainer(WCreateFromRMAUI owner) => this.owner = owner;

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
                log.Severe(e.Message);
            }
        }
    }

    /// <summary>Java <c>setProcessInfo(ProcessInfo pi)</c>: delegated to the container form.</summary>
    public void setProcessInfo(ProcessInfo pi) => v_Container?.setProcessInfo(pi);

    /// <summary>Java <c>dynInit()</c>: initialises the business-partner editor, registers the value-change listener and
    /// loads the RMA data.</summary>
    public bool dynInit()
    {
        log.Config("");
        //	Init BPartner
        initBPartner(true);
        bPartnerField?.addValueChangeListener(this);
        //	Load RMA
        loadRMA();
        //	Return
        return true;
    }

    /// <summary>Java <c>zkInit()</c>: sets the business partner label text and lays out the parameter panel (the ZK
    /// borderlayout/grid rows are not ported; the parameter panel is the port's Panel stand-in).</summary>
    protected void zkInit()
    {
        bPartnerLabel.setText(Msg.GetElement(Env.GetCtx(), "C_BPartner_ID"));
    }

    /// <summary>Java <c>valueChange(ValueChangeEvent e)</c>: a C_BPartner_ID change reloads the RMA data, then the
    /// create-from panel's table info is refreshed.</summary>
    public void valueChange(ValueChangeEvent evt)
    {
        log.Config(evt.getPropertyName() + "=" + evt.getNewValue());

        //  BPartner - load Order/Invoice/Shipment
        if ("C_BPartner_ID".Equals(evt.getPropertyName()))
        {
            loadRMA();
        }

        v_CreateFromPanel?.tableChanged(null);
    }

    /// <summary>Java <c>initBPartner(boolean forInvoice)</c>: creates the C_BPartner_ID search editor (column 3499) and
    /// initialises it from the window context.</summary>
    protected void initBPartner(bool forInvoice)
    {
        //  load BPartner
        const int AD_Column_ID = 3499; //  C_Invoice.C_BPartner_ID
        var lookup = MLookupFactory.Get(Env.GetCtx(), p_WindowNo, 0, AD_Column_ID, DisplayType.Search);
        var editor = new WSearchEditor("C_BPartner_ID", true, false, true, lookup);
        bPartnerField = editor;
        var cBPartnerId = Env.GetContextAsInt(Env.GetCtx(), p_WindowNo, "C_BPartner_ID");
        editor.setValue(cBPartnerId);
    }

    /// <summary>Java <c>loadRMA()</c>: loads the RMA candidate rows into the table.</summary>
    protected void loadRMA() => loadTableOIS(GetRMAData());

    /// <summary>Java <c>loadTableOIS(Vector&lt;?&gt; data)</c>: clears the table, sets a fresh ListModelTable with the RMA
    /// rows and the OIS column names, and configures the mini table.</summary>
    protected void loadTableOIS(List<List<object?>> data)
    {
        if (v_CreateFromPanel is null)
        {
            return;
        }

        var wListbox = v_CreateFromPanel.getWListbox();
        wListbox.clear();

        //  Remove previous listeners: Java removes v_CreateFromPanel from the old model's table model listeners; the
        //  port's ListModelTable listeners require the WTableModelListener interface (WCreateFromPanel exposes only
        //  tableChanged(object?)), so the old model is replaced below and tableChanged is invoked directly when needed.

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

    /// <summary>Java <c>info()</c> - false (no total-amount line).</summary>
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
