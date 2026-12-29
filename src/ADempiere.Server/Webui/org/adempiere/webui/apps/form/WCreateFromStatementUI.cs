using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Model.Lookup;
using Compiere.Process;
using Compiere.Util;
using org.adempiere.webui.@event;
using org.adempiere.webui.editor;
using org.adempiere.webui.panel;
using Component = org.adempiere.webui.component;

namespace org.adempiere.webui.apps.form;

/// <summary>Port of <c>org.adempiere.webui.apps.form.WCreateFromStatementUI</c> (332 J): the (deprecated) create-from-statement
/// form. Extends the ported <see cref="Compiere.Apps.Forms.CreateFromStatement"/> controller (bank-payment query, bank
/// account default, save, column names); adds the web form: the Refresh button, the bank account / document number /
/// document type / authorization / tender type / amount / business partner / transaction date filters, the bank-payment
/// table (loaded in <see cref="dynInit"/> through <see cref="loadBankAccount"/>), and the event and info handling.</summary>
/// <remarks>
/// <para>Java marks the class <c>@Deprecated</c> (FR [ 441 ]: Create From for C_BankStatement was replaced by a Smart
/// Browse); the port keeps it for the deprecated code path and repeats the note. The constructor creates the create-from
/// panel and the anonymous <c>CustomForm</c> container whose <c>setProcessInfo</c> validates the table/record and then
/// runs <see cref="dynInit"/> and <see cref="zkInit"/>.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>org.compiere.apps.form.ICreateFrom</c> and the ZK <c>EventListener</c> are not implemented: the ported
/// WinForms-project <c>Compiere.Apps.Forms.ICreateFrom</c> (PascalCase members) is not referenced by the Server project
/// and the partial <see cref="WCreateFromPanel"/> keeps its <c>createFrom</c> as <see cref="object"/>; the ZK listener
/// contract is the ported <c>addEventListener(string, object?)</c> registration plus the public <see cref="onEvent"/>
/// (as in the sibling WCreateFrom*UI ports). Only <see cref="IFormController"/> is implemented.</item>
/// <item><c>Events.ON_CLICK</c>/<c>Events.ON_CHANGE</c> → the event-name strings <c>"onClick"</c>/<c>"onChange"</c>;
/// the ZK <c>Event</c> passed to <see cref="onEvent"/> is read through <see cref="ZkEvent"/> (target), or the target
/// component / button id is accepted directly.</item>
/// <item><c>Vector&lt;?&gt;</c> → <see cref="List{T}"/> of <see cref="List{T}"/> of <see cref="object"/>?;
/// <c>BigDecimal</c> → <see cref="decimal"/>; <c>java.sql.Timestamp</c> → <see cref="DateTime"/>?.</item>
/// <item><c>MLookupFactory.get(...)</c> → <see cref="MLookupFactory.Get(IDictionary{string,object?}, int, int, int, int)"/>;
/// <c>MColumn.getColumn_ID</c> → <see cref="MColumn.GetColumn_ID"/>; <c>Env.getContextAsDate</c> →
/// <see cref="Env.GetContextAsDate(IDictionary{string,object?}?, int, string?)"/>; <c>DisplayType.getNumberFormat</c> →
/// <see cref="DisplayType.GetNumberFormat(int)"/> and <c>format.format(total)</c> →
/// <see cref="DecimalFormat.Format"/>.</item>
/// <item><c>WTableDirEditor</c>/<c>WStringEditor</c>/<c>WNumberEditor</c>/<c>WDateEditor</c>/<c>WSearchEditor</c> → the
/// ported editors; <c>getComponent()</c> is nullable for some of them (the ported WStringEditor returns the inner
/// Textbox), so listeners and tooltips are attached through <c>?.</c>; <c>WDateEditor.getComponent()</c> is the
/// <see cref="Component.Datebox"/> stand-in, to which the minimal <see cref="Component.Datebox.setTooltiptext"/>/
/// <see cref="Component.Datebox.getTooltiptext"/> accessors were added so the DateFrom/DateTo tooltips are recorded.</item>
/// <item><c>new ListModelTable(data)</c> → the collection constructor of <see cref="Component.ListModelTable{T}"/>.
/// Java's <c>getModel().removeTableModelListener(v_CreateFromPanel)</c> / <c>model.addTableModelListener(v_CreateFromPanel)</c>
/// become remove/add of this form as <see cref="WTableModelListener"/> because the partial
/// <see cref="WCreateFromPanel"/> exposes only <c>tableChanged(object?)</c> and does not implement the interface; the
/// form's <see cref="tableChanged"/> forwards to <c>v_CreateFromPanel.tableChanged(e)</c>, so the panel's info line still
/// refreshes on cell changes.</item>
/// <item><c>Borderlayout</c>/<c>Center</c>/<c>GridFactory</c>/<c>Grid</c>/<c>Rows</c>/<c>Row</c>/<c>Hbox</c>/<c>Panel</c>/
/// <c>Label</c>/<c>Button</c>/<c>ConfirmPanel</c> → the port's component stand-ins; the ZK client DOM is not built, the
/// in-memory component tree is. <c>Label.rightAlign()</c> returns the aligned label object, which is what the rows
/// append.</item>
/// <item>The nested <c>CustomForm</c> container sets both <c>p_WindowNo</c> and the form's protected <c>m_WindowNo</c>
/// from the <see cref="ProcessInfo"/> (as the sibling WCreateFrom*UI ports do); Java's anonymous override only assigns
/// <c>p_WindowNo</c>, so its <c>getWindowNo()</c> returned the desktop-registered form window number.</item>
/// <item><c>v_CreateFromPanel.setWidth("100%")</c>/<c>setHeight("100%")</c> → the minimal
/// <see cref="WCreateFromPanel.setWidth"/>/<see cref="WCreateFromPanel.setHeight"/> members added to the partial panel
/// (it is a plain stand-in, not a ZK component); <c>v_Container.appendChild(v_CreateFromPanel)</c> uses the ported
/// ADForm child list.</item>
/// </list>
/// </remarks>
[Obsolete("Deprecated in Java (FR [ 441 ] - Create From for C_BankStatement replaced by a Smart Browse).")]
public class WCreateFromStatementUI : Compiere.Apps.Forms.CreateFromStatement, IFormController, WTableModelListener
{
    /// <summary>Java ctor: creates the create-from panel and the container form (setProcessInfo runs validTable, dynInit,
    /// zkInit).</summary>
    public WCreateFromStatementUI()
    {
        try
        {
            v_CreateFromPanel = new WCreateFromPanel(this);
            v_Container = new StatementContainer(this);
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

    /// <summary>Java CLogger log (created per form class).</summary>
    private new readonly CLogger log = CLogger.GetCLogger(typeof(WCreateFromStatementUI));

    /// <summary>Java Label bankAccountLabel.</summary>
    private Component.Label bankAccountLabel = new();

    /// <summary>Java WTableDirEditor bankAccountField.</summary>
    private WTableDirEditor? bankAccountField;

    /// <summary>Java Label documentNoLabel (translated "DocumentNo").</summary>
    private Component.Label documentNoLabel = new(Msg.Translate(Env.GetCtx(), "DocumentNo"));

    /// <summary>Java WStringEditor documentNoField.</summary>
    private WStringEditor documentNoField = new();

    /// <summary>Java Label documentTypeLabel.</summary>
    private Component.Label documentTypeLabel = new();

    /// <summary>Java WTableDirEditor documentTypeField.</summary>
    private WTableDirEditor? documentTypeField;

    /// <summary>Java Label authorizationLabel.</summary>
    private Component.Label authorizationLabel = new();

    /// <summary>Java WStringEditor authorizationField.</summary>
    private WStringEditor authorizationField = new();

    /// <summary>Java Label tenderTypeLabel.</summary>
    private Component.Label tenderTypeLabel = new();

    /// <summary>Java WTableDirEditor tenderTypeField.</summary>
    private WTableDirEditor? tenderTypeField;

    /// <summary>Java Label amtFromLabel (translated "PayAmt").</summary>
    private Component.Label amtFromLabel = new(Msg.Translate(Env.GetCtx(), "PayAmt"));

    /// <summary>Java WNumberEditor amtFromField (DisplayType.Amount, title "AmtFrom").</summary>
    private WNumberEditor amtFromField = new("AmtFrom", false, false, true, DisplayType.Amount,
        Msg.Translate(Env.GetCtx(), "AmtFrom"));

    /// <summary>Java Label amtToLabel ("-").</summary>
    private Component.Label amtToLabel = new("-");

    /// <summary>Java WNumberEditor amtToField (DisplayType.Amount, title "AmtTo").</summary>
    private WNumberEditor amtToField = new("AmtTo", false, false, true, DisplayType.Amount,
        Msg.Translate(Env.GetCtx(), "AmtTo"));

    /// <summary>Java Label BPartner_idLabel (translated "BPartner").</summary>
    private Component.Label BPartner_idLabel = new(Msg.Translate(Env.GetCtx(), "BPartner"));

    /// <summary>Java WEditor bPartnerLookup.</summary>
    private WEditor? bPartnerLookup;

    /// <summary>Java Label dateFromLabel (translated "DateTrx").</summary>
    private Component.Label dateFromLabel = new(Msg.Translate(Env.GetCtx(), "DateTrx"));

    /// <summary>Java WDateEditor dateFromField (title "DateFrom").</summary>
    private WDateEditor dateFromField = new("DateFrom", false, false, true,
        Msg.Translate(Env.GetCtx(), "DateFrom"));

    /// <summary>Java Label dateToLabel ("-").</summary>
    private Component.Label dateToLabel = new("-");

    /// <summary>Java WDateEditor dateToField (title "DateTo").</summary>
    private WDateEditor dateToField = new("DateTo", false, false, true, Msg.Translate(Env.GetCtx(), "DateTo"));

    /// <summary>Java anonymous <c>CustomForm</c> subclass: <c>setProcessInfo(ProcessInfo pi)</c> records the window
    /// number, validates the table/record, then runs dynInit and zkInit.</summary>
    private sealed class StatementContainer : CustomForm
    {
        private readonly WCreateFromStatementUI owner;

        public StatementContainer(WCreateFromStatementUI owner) => this.owner = owner;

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

    /// <summary>Java <c>dynInit()</c>: adds the Refresh button to the confirm panel (click listener), creates the
    /// C_BankAccount_ID table-direct editor (column 4917) with the statement's bank account as default, the authorization
    /// string editor, the C_DocType_ID table-direct editor (MPayment.C_DocType_ID), the TenderType list editor
    /// (MPayment.TenderType), the C_BPartner_ID search editor (column 3499), defaults the transaction-date-to field from
    /// the window context's StatementDate, loads the bank-account payments and returns true.</summary>
    public bool dynInit()
    {
        log.Config("");

        // Refresh button
        if (v_CreateFromPanel is not null)
        {
            var confirmPanel = v_CreateFromPanel.getConfirmPanel();
            var refreshButton = confirmPanel.createButton(Component.ConfirmPanel.A_REFRESH);
            refreshButton.addEventListener("onClick", this);
            confirmPanel.addButton(refreshButton);
        }

        const int AD_Column_ID = 4917; // C_BankStatement.C_BankAccount_ID
        var lookup = MLookupFactory.Get(Env.GetCtx(), p_WindowNo, 0, AD_Column_ID, DisplayType.TableDir);
        bankAccountField = new WTableDirEditor("C_BankAccount_ID", true, true, true, lookup);
        // Set Default
        bankAccountField.setValue(GetC_BankAccount_ID());
        // initial Loading
        authorizationField = new WStringEditor("authorization", false, false, true, 10, 30, null, null);
        authorizationField.getComponent()?.addEventListener("onChange", this);

        lookup = MLookupFactory.Get(Env.GetCtx(), p_WindowNo, 0,
            MColumn.GetColumn_ID(MPayment.Table_Name, MPayment.COLUMNNAME_C_DocType_ID), DisplayType.TableDir);
        documentTypeField = new WTableDirEditor(MPayment.COLUMNNAME_C_DocType_ID, false, false, true, lookup);
        documentTypeField.getComponent()?.addEventListener("onChange", this);

        lookup = MLookupFactory.Get(Env.GetCtx(), p_WindowNo, 0,
            MColumn.GetColumn_ID(MPayment.Table_Name, MPayment.COLUMNNAME_TenderType), DisplayType.List);
        tenderTypeField = new WTableDirEditor(MPayment.COLUMNNAME_TenderType, false, false, true, lookup);
        tenderTypeField.getComponent()?.addEventListener("onChange", this);

        lookup = MLookupFactory.Get(Env.GetCtx(), p_WindowNo, 0, 3499, DisplayType.Search);
        bPartnerLookup = new WSearchEditor("C_BPartner_ID", false, false, true, lookup);

        var date = Env.GetContextAsDate(Env.GetCtx(), p_WindowNo, MBankStatement.COLUMNNAME_StatementDate);
        dateToField.setValue(date);

        loadBankAccount();

        return true;
    }   // dynInit

    /// <summary>Java <c>zkInit()</c>: sets the parameter labels and the date/amount tooltips, then builds the parameter
    /// layout: a 120px-high, full-width border layout with the grid panel in its center, five grid rows holding the
    /// right-aligned labels and editor components (bank account + document no; document type + authorization; tender type
    /// + amount-from/amount-to hbox; business partner + date-from/date-to hbox), and adds the full-size create-from panel
    /// to the container form.</summary>
    protected void zkInit()
    {
        bankAccountLabel.setText(Msg.Translate(Env.GetCtx(), "C_BankAccount_ID"));
        authorizationLabel.setText(Msg.Translate(Env.GetCtx(), "R_AuthCode"));

        documentTypeLabel.setText(Msg.Translate(Env.GetCtx(), "C_DocType_ID"));
        tenderTypeLabel.setText(Msg.Translate(Env.GetCtx(), "TenderType"));

        dateFromField.getComponent()?.setTooltiptext(Msg.Translate(Env.GetCtx(), "DateFrom"));
        dateToField.getComponent()?.setTooltiptext(Msg.Translate(Env.GetCtx(), "DateTo"));

        amtFromField.getComponent()?.setTooltiptext(Msg.Translate(Env.GetCtx(), "AmtFrom"));
        amtToField.getComponent()?.setTooltiptext(Msg.Translate(Env.GetCtx(), "AmtTo"));

        var parameterLayout = new Component.Borderlayout();
        parameterLayout.setHeight("120px");
        parameterLayout.setWidth("100%");
        var parameterPanel = v_CreateFromPanel?.getParameterPanel();
        parameterPanel?.appendChild(parameterLayout);

        var parameterBankLayout = Component.GridFactory.newGridLayout();
        var parameterBankPanel = new Component.Panel();
        parameterBankPanel.appendChild(parameterBankLayout);

        var center = new Component.Center();
        parameterLayout.appendChild(center);
        center.appendChild(parameterBankPanel);

        var rows = parameterBankLayout.newRows();
        var row = rows.newRow();
        row.appendChild(bankAccountLabel.rightAlign());
        row.appendChild(bankAccountField?.getComponent());
        row.appendChild(documentNoLabel.rightAlign());
        row.appendChild(documentNoField.getComponent());

        row = rows.newRow();
        row.appendChild(documentTypeLabel.rightAlign());
        row.appendChild(documentTypeField?.getComponent());
        row.appendChild(authorizationLabel.rightAlign());
        row.appendChild(authorizationField.getComponent());

        row = rows.newRow();
        row.appendChild(tenderTypeLabel.rightAlign());
        row.appendChild(tenderTypeField?.getComponent());

        row.appendChild(amtFromLabel.rightAlign());
        var hbox = new Component.Hbox();
        hbox.appendChild(amtFromField.getComponent());
        hbox.appendChild(amtToLabel.rightAlign());
        hbox.appendChild(amtToField.getComponent());
        row.appendChild(hbox);

        row = rows.newRow();
        row.appendChild(BPartner_idLabel.rightAlign());
        row.appendChild(bPartnerLookup?.getComponent());
        row.appendChild(dateFromLabel.rightAlign());

        hbox = new Component.Hbox();
        hbox.appendChild(dateFromField.getComponent());
        hbox.appendChild(dateToLabel.rightAlign());
        hbox.appendChild(dateToField.getComponent());
        row.appendChild(hbox);

        // Add to Main
        if (v_CreateFromPanel is not null)
        {
            v_CreateFromPanel.setWidth("100%");
            v_CreateFromPanel.setHeight("100%");
            v_Container?.appendChild(v_CreateFromPanel);
        }
    }

    /// <summary>Java <c>onEvent(Event e)</c>: logs the action target and, when the Refresh button was pressed, reloads the
    /// bank account's payment rows and refreshes the create-from panel's info line. The ZK event target is read from a
    /// <see cref="ZkEvent"/> or taken as the argument itself (a button, or a button id such as "Refresh").</summary>
    public void onEvent(object? e)
    {
        object? target = e is ZkEvent zkEvent ? zkEvent.getTarget() : e;
        var targetId = target switch
        {
            Component.Button button => button.getId(),
            Component.HtmlBasedComponent component => component.getId(),
            string id => id,
            _ => null,
        };
        log.Config("Action=" + targetId);

        if (target is string targetName)
        {
            target = v_CreateFromPanel?.getConfirmPanel().getButton(targetName);
        }

        if (target is not null
            && ReferenceEquals(target, v_CreateFromPanel?.getConfirmPanel().getButton(Component.ConfirmPanel.A_REFRESH)))
        {
            loadBankAccount();
            v_CreateFromPanel?.tableChanged(null);
        }
    }

    /// <summary>Java <c>WTableModelListener.tableChanged(WTableModelEvent e)</c> implementation: Java registers the
    /// create-from panel itself as the table-model listener; the partial <see cref="WCreateFromPanel"/> exposes only
    /// <c>tableChanged(object?)</c>, so the form implements the listener and forwards the event to the panel (which
    /// refreshes its info line).</summary>
    public void tableChanged(WTableModelEvent e) => v_CreateFromPanel?.tableChanged(e);

    /// <summary>Java private <c>loadBankAccount()</c>: loads the bank account's payment rows with the current values of the
    /// form filters (document number, business partner, date from/to, amount from/to, document type, tender type,
    /// authorization code).</summary>
    private void loadBankAccount()
    {
        loadTableOIS(GetBankData(documentNoField.getValue()?.ToString() ?? string.Empty, bPartnerLookup?.getValue(),
            dateFromField.getValue(), dateToField.getValue(), amtFromField.getValue(), amtToField.getValue(),
            documentTypeField?.getValue(), tenderTypeField?.getValue(),
            authorizationField.getValue()?.ToString() ?? string.Empty));
    }

    /// <summary>Java private <c>loadTableOIS(Vector&lt;?&gt; data)</c>: clears the table, removes this form's listener from
    /// the previous model, replaces the model with one built from the rows (and adds the listener), applies the OIS
    /// column names and configures the mini table.</summary>
    private void loadTableOIS(List<List<object?>> data)
    {
        if (v_CreateFromPanel is null)
        {
            return;
        }

        var wListbox = v_CreateFromPanel.getWListbox();
        wListbox.clear();

        // Remove previous listeners
        if (wListbox.getModel() is Component.ListModelTable<object?> previous)
        {
            previous.removeTableModelListener(this);
        }

        // Set Model
        var model = new Component.ListModelTable<object?>(data);
        model.addTableModelListener(this);
        wListbox.setData(model, GetOISColumnNames());
        //

        ConfigureMiniTable(wListbox);
    }

    /// <summary>Java <c>info()</c>: sums the amount (column 4) of the checked rows (column 0) and sets the create-from
    /// panel's status line to "count - Sum  total" with the amount-formatted total; returns false when the panel is not
    /// available.</summary>
    public bool info()
    {
        // Valid null
        if (v_CreateFromPanel is null)
        {
            return false;
        }

        var format = DisplayType.GetNumberFormat(DisplayType.Amount);

        var total = 0m;
        var wListbox = v_CreateFromPanel.getWListbox();
        var rows = wListbox.getRowCount();
        var count = 0;
        for (var i = 0; i < rows; i++)
        {
            if ((bool)wListbox.getValueAt(i, 0)!)
            {
                total = total + (decimal)wListbox.getValueAt(i, 4)!;
                count++;
            }
        }

        v_CreateFromPanel.setStatusLine(count, Msg.GetMsg(Env.GetCtx(), "Sum") + "  " + format.Format(total));
        // Default return true for update panel from it method
        return true;
    }   // infoStatement

    /// <summary>Java <c>getWindowNo()</c>: the container form's window number.</summary>
    public int getWindowNo() => v_Container?.getWindowNo() ?? p_WindowNo;

    /// <summary>Java <c>dispose()</c>: disposes the container form.</summary>
    public void dispose() => v_Container?.dispose();

    /// <summary>Java <c>getForm()</c>: the container form.</summary>
    public ADForm? getForm() => v_Container;

    /// <summary>IFormController (the port interface uses the PascalCase <c>GetForm</c>): the container form.</summary>
    public ADForm? GetForm() => v_Container;
}
