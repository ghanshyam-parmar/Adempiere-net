using System.Globalization;
using Adempiere.Core.Domains.Models;
using Compiere.MiniGrid;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Model.Documents;
using Compiere.Model.Lookup;
using Compiere.Process;
using Compiere.Util;
using org.adempiere.webui.@event;
using org.adempiere.webui.apps;
using org.adempiere.webui.component;
using org.adempiere.webui.desktop;
using org.adempiere.webui.editor;
using org.adempiere.webui.panel;
using org.adempiere.webui.session;
using org.adempiere.webui.window;
using LogLevel = Compiere.Util.LogLevel;

namespace org.adempiere.webui.apps.form;

/// <summary>
/// Port of <c>org.adempiere.webui.apps.form.WPaySelect</c> (636 J): the manual payment-selection form
/// (<c>extends org.compiere.apps.form.PaySelect implements IFormController, EventListener, ValueChangeListener,
/// WTableModelListener, ASyncProcess</c>). It lets the user filter open invoices by bank account, business partner,
/// document type, payment rule, pay date and "only due", loads them into the <see cref="WListbox"/> mini table, shows the
/// selection total and generates the <c>C_PaySelection</c> header (then launches the create-payment process and the
/// payment-print form).
/// </summary>
/// <remarks>
/// <para><b>Faithful port:</b> all Java fields, methods and bodies are kept (camelCase Java names included). Java's base
/// class <c>org.compiere.apps.form.PaySelect</c> is ported only in the WinForms assembly
/// (<c>Compiere.Apps.Forms.PaySelect</c>), which the Server project does not reference; its model (<c>GetBankAccountData</c>,
/// <c>GetBPartnerData</c>, <c>GetDocTypeData</c>, <c>GetPaymentRuleData</c>, <c>PrepareTable</c>, <c>LoadTableInfo</c>,
/// <c>CalculateSelection</c>, <c>GeneratePaySelect</c>, <c>m_WindowNo</c>, <c>m_format</c>, <c>m_noSelected</c>,
/// <c>m_ps</c>, <c>trx</c>, nested <c>BankInfo</c>) is therefore inlined at the bottom of this class from that ported
/// source (de-duplicate at integration if the base is moved to Core/Server). The only adaptation there is
/// <see cref="GetValueAt"/>: the ported Server <see cref="IMiniTable"/> exposes <c>GetValueAt</c> (the WinForms port
/// needed a cast to the WinForms-only <c>MiniTable</c>). The class no longer declares <c>: PaySelect</c> because the base
/// type does not exist in this assembly. The ZK
/// <c>EventListener</c> interface is not ported (as in the other ported forms): <see cref="onEvent"/> accepts a
/// <see cref="ZkEvent"/> (the ZK Event stand-in), a raw target component, or a confirm-panel button id string.</para>
/// <para><b>Documented substitutions / gaps:</b></para>
/// <list type="bullet">
/// <item><b>ZK widgets / layout:</b> the ported stand-ins are used (<see cref="Borderlayout"/>, <see cref="North"/>,
/// <see cref="South"/>, <see cref="Center"/>, <see cref="Grid"/>, <see cref="Rows"/>/<see cref="Row"/>,
/// <see cref="Panel"/>, <see cref="Label"/>, <see cref="Checkbox"/>, <see cref="Listbox"/>, <see cref="WListbox"/>,
/// <see cref="ConfirmPanel"/>, <see cref="Separator"/>). The DOM is not rendered; the component tree/state is kept.
/// ZK's <c>Space</c> is replaced by a <see cref="Separator"/> (the WFactReconcile/WPayPrint convention).</item>
/// <item><b>ConfirmPanel:</b> the Java 7-argument constructor
/// <c>new ConfirmPanel(true, false, false, false, false, false, false)</c> (withCancel, no optional buttons) is the
/// ported <see cref="ConfirmPanel(bool)"/> with <c>withCancel=true</c>; <c>A_PROCESS</c>/<c>A_REFRESH</c> are added with
/// <c>createButton</c> exactly as in Java.</item>
/// <item><b>Field initialiser order:</b> Java initialises <c>bCancel</c>/<c>bGenerate</c>/<c>bRefresh</c> from
/// <c>commandPanel</c> at field-initialisation time. C# instance field initialisers cannot reference another instance
/// field, so the three buttons are created at the top of <see cref="zkInit"/>; <c>fieldBPartner</c> is created by the
/// static factory <c>WSearchEditor.createBPartner(0)</c> in its field initialiser (as in Java).</item>
/// <item><b>Dates:</b> Java <c>java.sql.Timestamp</c> / <c>new Timestamp(System.currentTimeMillis())</c> are
/// <see cref="DateTime"/> and <see cref="DateTime.Now"/>; <c>fieldPayDate.getComponent().getValue().getTime()</c>
/// (a <c>Datebox</c> value) is read as <see cref="DateTime"/>.</item>
/// <item><b>Events:</b> a ZK <c>Event</c> (name + target) is a <see cref="ZkEvent"/>; <c>Component.getAttribute("fieldName")</c>
/// is read through a private helper because the ported widgets do not share a common ZK base. <see cref="valueChange"/>
/// wraps the editor component in <c>new ZkEvent("onChange", component, null)</c> and calls <see cref="onEvent"/>, as
/// Java wraps it in <c>new Event("onChange", component)</c>.</item>
/// <item><b>Process dialog:</b> Java's 6-argument <c>ProcessModalDialog(this, m_WindowNo, 155,
/// X_C_PaySelection.Table_ID, C_PaySelection_ID, false)</c> builds a <c>ProcessInfo</c> internally; the ported
/// <see cref="ProcessModalDialog"/> has the 4-argument <c>(asyncProcess, windowNo, pi, autoStart)</c> constructor, so
/// the same <see cref="ProcessInfo"/>(null, 155, 426, id, false) is built explicitly. <c>setPage(form.getPage())</c> and
/// <c>doModal()</c> have no ported counterpart (no ZK Page/modal loop); the valid dialog is shown through
/// <see cref="AEnv.showWindow(object?)"/> like the other ported forms. The Java <c>SuspendNotAllowedException</c> /
/// <c>InterruptedException</c> catches become one <see cref="Exception"/> catch. <c>Clients.showBusy</c> is not ported
/// (the busy indicator has no stand-in; comment kept).</item>
/// <item><b>Selecting PayPrint after the process:</b> Java calls <c>SessionManager.getAppDesktop().openForm(106)</c> and
/// casts <c>form.getICustomForm()</c> to <c>WPayPrint</c>. The ported <c>IDesktop.openForm</c>/<c>ADForm.openForm</c>
/// do not yet instantiate <c>IFormController</c>-based forms (a reported gap in <c>ADForm</c>). The port therefore
/// follows the Java path first (desktop <c>openForm</c>, then <c>ADForm.openForm</c>, then <c>getICustomForm()</c>) and
/// falls back to creating <see cref="WPayPrint"/> directly and showing its form on the desktop when the lookup yields
/// no <see cref="WPayPrint"/>.</item>
/// <item><b>FDialog:</b> the ported <see cref="FDialog.ask(int, object?, string?, string?)"/> records the question and
/// returns the default answer <see langword="false"/> (the browser dialog layer is not ported), so the
/// "VPaySelectGenerate?" question keeps its Java short-circuit: the create-payment process is only launched if the ask
/// returns true.</item>
/// </list>
/// </remarks>
public class WPaySelect : IFormController, WTableModelListener, ValueChangeListener, Compiere.Util.ASyncProcess
{
    /// <summary>Java <c>serialVersionUID</c>.</summary>
    private const long serialVersionUID = -6031404894392912610L;

    /// <summary>Logger (Java <c>PaySelect.log</c>, inherited by WPaySelect).</summary>
    public static readonly CLogger log = CLogger.GetCLogger(typeof(WPaySelect));

    /// <summary>Java <c>CustomForm form</c>.</summary>
    private CustomForm form = new();

    /// <summary>Java <c>boolean m_loadedOK</c>.</summary>
    private bool m_loadedOK = false;

    /// <summary>Java <c>Panel mainPanel</c>.</summary>
    private Panel mainPanel = new();

    /// <summary>Java <c>Borderlayout mainLayout</c>.</summary>
    private Borderlayout mainLayout = new();

    /// <summary>Java <c>Panel parameterPanel</c>.</summary>
    private Panel parameterPanel = new();

    /// <summary>Java <c>Label labelBankAccount</c>.</summary>
    private Label labelBankAccount = new();

    /// <summary>Java <c>Listbox fieldBankAccount</c>.</summary>
    private Listbox fieldBankAccount = ListboxFactory.newDropdownListbox();

    /// <summary>Java <c>Grid parameterLayout</c>.</summary>
    private Grid parameterLayout = GridFactory.newGridLayout();

    /// <summary>Java <c>Label labelBankBalance</c>.</summary>
    private Label labelBankBalance = new();

    /// <summary>Java <c>Label labelCurrency</c>.</summary>
    private Label labelCurrency = new();

    /// <summary>Java <c>Label labelBalance</c>.</summary>
    private Label labelBalance = new();

    /// <summary>Java <c>Checkbox onlyDue</c>.</summary>
    private Checkbox onlyDue = new();

    /// <summary>Java <c>Label labelBPartner</c>.</summary>
    private Label labelBPartner = new();

    /// <summary>Java <c>WSearchEditor fieldBPartner = WSearchEditor.createBPartner(0)</c> (nullable: the factory
    /// returns <see langword="null"/> when the lookup cannot be created; Java would fail in <see cref="zkInit"/>).</summary>
    private WSearchEditor? fieldBPartner = WSearchEditor.createBPartner(0);

    /// <summary>Java <c>Label dataStatus</c>.</summary>
    private Label dataStatus = new();

    /// <summary>Java <c>WListbox miniTable = ListboxFactory.newDataTable()</c>.</summary>
    private WListbox miniTable = ListboxFactory.newDataTable();

    /// <summary>Java <c>ConfirmPanel commandPanel = new ConfirmPanel(true, false, false, false, false, false, false)</c>.</summary>
    private ConfirmPanel commandPanel = new(true);

    /// <summary>Java <c>Button bCancel = commandPanel.getButton(ConfirmPanel.A_CANCEL)</c>.</summary>
    private Button bCancel = null!;

    /// <summary>Java <c>Button bGenerate = commandPanel.createButton(ConfirmPanel.A_PROCESS)</c>.</summary>
    private Button bGenerate = null!;

    /// <summary>Java <c>Button bRefresh = commandPanel.createButton(ConfirmPanel.A_REFRESH)</c>.</summary>
    private Button bRefresh = null!;

    /// <summary>Java <c>Label labelPayDate</c>.</summary>
    private Label labelPayDate = new();

    /// <summary>Java <c>WDateEditor fieldPayDate = new WDateEditor()</c>.</summary>
    private WDateEditor fieldPayDate = new();

    /// <summary>Java <c>Label labelPaymentRule</c>.</summary>
    private Label labelPaymentRule = new();

    /// <summary>Java <c>Listbox fieldPaymentRule</c>.</summary>
    private Listbox fieldPaymentRule = ListboxFactory.newDropdownListbox();

    /// <summary>Java <c>Label labelDtype</c>.</summary>
    private Label labelDtype = new();

    /// <summary>Java <c>Listbox fieldDtype</c>.</summary>
    private Listbox fieldDtype = ListboxFactory.newDropdownListbox();

    /// <summary>Java <c>Panel southPanel</c> (created in <see cref="zkInit"/>).</summary>
    private Panel? southPanel;

    /// <summary>Java <c>ProcessInfo m_pi</c> (assigned by <see cref="unlockUI"/>; Java never reads it either).</summary>
    private ProcessInfo? m_pi;

    /// <summary>Java <c>boolean m_isLock</c>.</summary>
    private bool m_isLock;

    /// <summary>Java <c>Checkbox checkAutoQuery</c>.</summary>
    private Checkbox checkAutoQuery = new();

    /// <summary>Java <c>static String SYSCONFIG_INFO_AUTO_QUERY</c>.</summary>
    private const string SYSCONFIG_INFO_AUTO_QUERY = "INFO_AUTO_QUERY";

    /// <summary>
    /// Initialize Panel (Java <c>WPaySelect()</c>): runs <see cref="zkInit"/> and <see cref="dynInit"/>, marks the form
    /// loaded and, when the AutoQuery check box is selected, records the old field values and loads the table.
    /// Exceptions are logged severe (as Java).
    /// </summary>
    public WPaySelect()
    {
        try
        {
            zkInit();
            dynInit();
            m_loadedOK = true;

            if (checkAutoQuery.isSelected())
            {
                setFieldOldValues();
                loadTableInfo();
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, "", e);
        }
    }	//	init

    /// <summary>
    /// Static Init (Java <c>zkInit</c>): builds the form layout (top criteria grid, center mini table, south status +
    /// command panel), sets the label texts, the lookup component attributes/widths, the check boxes and the action
    /// listeners (the ZK DOM is substituted by the ported component stand-ins).
    /// </summary>
    private void zkInit()
    {
        //	Java field initialisers that depend on commandPanel (created at the top of zkInit in the port).
        bCancel = commandPanel.getButton(ConfirmPanel.A_CANCEL)!;
        bGenerate = commandPanel.createButton(ConfirmPanel.A_PROCESS);
        bRefresh = commandPanel.createButton(ConfirmPanel.A_REFRESH);
        //
        form.appendChild(mainPanel);
        mainPanel.appendChild(mainLayout);
        mainPanel.setStyle("width: 100%; height: 100%; padding: 0; margin: 0");
        mainLayout.setHeight("100%");
        mainLayout.setWidth("99%");
        parameterPanel.appendChild(parameterLayout);
        //
        labelBankAccount.setText(Msg.Translate(Env.GetCtx(), "C_BankAccount_ID"));
        fieldBankAccount.addActionListener(this);
        fieldBankAccount.setAttribute("zk_component_ID", "Lookup_Criteria_C_BankAccount_ID");
        fieldBankAccount.setAttribute("zk_component_prefix", "Lookup_");
        fieldBankAccount.setAttribute("IsDynamic", "False");
        fieldBankAccount.setAttribute("fieldName", "fieldBankAccount");
        fieldBankAccount.setWidth("200px");
        //
        labelBPartner.setText(Msg.Translate(Env.GetCtx(), "C_BPartner_ID"));
        fieldBPartner!.addValueChangeListener(this);
        fieldBPartner.getComponent().setAttribute("zk_component_ID", "Lookup_Criteria_C_BPartner_ID");
        fieldBPartner.getComponent().setAttribute("zk_component_prefix", "Lookup_");
        fieldBPartner.getComponent().setAttribute("IsDynamic", "False");
        fieldBPartner.getComponent().setAttribute("fieldName", "fieldBPartner");
        fieldBPartner.getComponent().setWidth("200px");
        //
        bRefresh.addActionListener(this);
        //
        labelPayDate.setText(Msg.Translate(Env.GetCtx(), "PayDate"));
        fieldPayDate.addValueChangeListener(this);
        fieldPayDate.getComponent()?.setAttribute("zk_component_ID", "Lookup_Criteria_PayDate");
        fieldPayDate.getComponent()?.setAttribute("zk_component_prefix", "Lookup_");
        fieldPayDate.getComponent()?.setAttribute("IsDynamic", "False");
        fieldPayDate.getComponent()?.setAttribute("fieldName", "fieldPayDate");
        fieldPayDate.getComponent()?.setWidth("200px");
        //
        labelPaymentRule.setText(Msg.Translate(Env.GetCtx(), "PaymentRule"));
        fieldPaymentRule.addActionListener(this);
        fieldPaymentRule.setAttribute("zk_component_ID", "Lookup_Criteria_PaymentRule");
        fieldPaymentRule.setAttribute("zk_component_prefix", "Lookup_");
        fieldPaymentRule.setAttribute("IsDynamic", "False");
        fieldPaymentRule.setAttribute("fieldName", "fieldPaymentRule");
        fieldPaymentRule.setWidth("200px");
        //
        labelDtype.setText(Msg.Translate(Env.GetCtx(), "C_DocType_ID"));
        fieldDtype.addActionListener(this);
        fieldDtype.setAttribute("zk_component_ID", "Lookup_Criteria_C_DocType_ID");
        fieldDtype.setAttribute("zk_component_prefix", "Lookup_");
        fieldDtype.setAttribute("IsDynamic", "False");
        fieldDtype.setAttribute("fieldName", "fieldDtype");
        //
        labelBankBalance.setText(Msg.Translate(Env.GetCtx(), "CurrentBalance"));
        labelBalance.setText("0");
        labelBalance.setAttribute("zk_component_ID", "Lookup_Criteria_CurrentBalance");
        labelBalance.setAttribute("zk_component_prefix", "Lookup_");
        labelBalance.setAttribute("IsDynamic", "False");
        labelBalance.setAttribute("fieldName", "labelBalance");
        //
        onlyDue.setText(Msg.GetMsg(Env.GetCtx(), "OnlyDue"));
        onlyDue.addActionListener(this);
        onlyDue.setAttribute("zk_component_ID", "Lookup_Criteria_OnlyDue");
        onlyDue.setAttribute("fieldName", "onlyDue");
        onlyDue.setName("OnlyDue");
        onlyDue.setTooltiptext(Msg.GetMsg(Env.GetCtx(), "OnlyDue"));
        //
        checkAutoQuery.setText(Msg.GetMsg(Env.GetCtx(), "AutoRefresh"));
        checkAutoQuery.addActionListener(this);
        checkAutoQuery.setAttribute("zk_component_ID", "Lookup_Criteria_AutoRefresh");
        checkAutoQuery.setName("AutoQuery");
        checkAutoQuery.setSelected(MSysConfig.GetValue(SYSCONFIG_INFO_AUTO_QUERY, "Y", Env.GetAD_Client_ID(Env.GetCtx())) == "Y");
        //
        dataStatus.setText(" ");
        dataStatus.setPre(true);
        dataStatus.setAttribute("zk_component_ID", "Lookup_Criteria_DataStatus");
        dataStatus.setAttribute("zk_component_prefix", "Lookup_");
        dataStatus.setAttribute("IsDynamic", "False");
        dataStatus.setAttribute("fieldName", "dataStatus");
        //
        bGenerate.addActionListener(this);
        bCancel.addActionListener(this);
        //
        var north = new North();
        north.setStyle("border: none");
        mainLayout.appendChild(north);
        north.appendChild(parameterPanel);
        //
        var rows = parameterLayout.newRows();
        var row = rows.newRow();
        row.appendChild(labelBankAccount.rightAlign());
        row.appendChild(fieldBankAccount);
        row.appendChild(labelBankBalance.rightAlign());
        var balancePanel = new Panel();
        balancePanel.appendChild(labelCurrency);
        balancePanel.appendChild(labelBalance);
        row.appendChild(balancePanel);
        row.appendChild(new Separator());	//	Java: new Space()
        //
        row = rows.newRow();
        row.appendChild(labelBPartner.rightAlign());
        row.appendChild(fieldBPartner.getComponent());
        row.appendChild(new Separator());	//	Java: new Space()
        row.appendChild(new Separator());	//	Java: new Space()
        row.appendChild(new Separator());	//	Java: new Space()
        //
        row = rows.newRow();
        row.appendChild(labelDtype.rightAlign());
        row.appendChild(fieldDtype);
        row.appendChild(labelPaymentRule.rightAlign());
        row.appendChild(fieldPaymentRule);
        row.appendChild(checkAutoQuery);
        //
        row = rows.newRow();
        row.appendChild(labelPayDate.rightAlign());
        row.appendChild(fieldPayDate.getComponent());
        row.appendChild(new Separator());	//	Java: new Space()
        row.appendChild(onlyDue);
        row.appendChild(bRefresh);
        //
        commandPanel.addButton(bGenerate);
        commandPanel.getButton(ConfirmPanel.A_OK)?.setVisible(false);
        //
        southPanel = new Panel();
        southPanel.appendChild(dataStatus);
        southPanel.appendChild(new Separator());
        southPanel.appendChild(commandPanel);
        //
        var south = new South();
        south.setStyle("border: none");
        mainLayout.appendChild(south);
        south.appendChild(southPanel);
        //
        var center = new Center();
        mainLayout.appendChild(center);
        center.appendChild(miniTable);
    }   //  zkInit

    /// <summary>
    /// Dynamic Init (Java <c>dynInit</c>): loads the bank accounts (error when none), the bank info, the document types
    /// and the mini table layout, registers the table model listener, marks the pay date mandatory and defaults it to now.
    /// </summary>
    private void dynInit()
    {
        var bankAccountData = GetBankAccountData();
        foreach (var bi in bankAccountData)
        {
            _ = fieldBankAccount.appendItem(bi.ToString(), bi);
        }

        if (fieldBankAccount.getItemCount() == 0)
        {
            FDialog.error(m_WindowNo, form, "VPaySelectNoBank");
        }
        else
        {
            fieldBankAccount.setSelectedIndex(0);
        }

        loadBankInfo();

        var docTypeData = GetDocTypeData();
        foreach (var pp in docTypeData)
        {
            _ = fieldDtype.appendItem(pp.Name, pp);
        }

        PrepareTable(miniTable);

        if (miniTable.getModel() is ListModelTable<object?> model)
        {
            model.addTableModelListener(this);
        }
        //
        fieldPayDate.setMandatory(true);
        fieldPayDate.setValue(DateTime.Now);
    }   //  dynInit

    /// <summary>
    /// Load Bank Info - Load Info from Bank Account and valid Documents (PaymentRule) (Java <c>loadBankInfo</c>).
    /// </summary>
    private void loadBankInfo()
    {
        if (fieldBankAccount.getSelectedItem()?.Value is not BankInfo bi)
        {
            return;
        }

        labelCurrency.setText(bi.Currency);
        labelBalance.setText(m_format.Format(bi.Balance));

        //  PaymentRule
        fieldPaymentRule.removeAllItems();

        var paymentRuleData = GetPaymentRuleData(bi) ?? [];
        foreach (var vp in paymentRuleData)
        {
            _ = fieldPaymentRule.appendItem(vp.Name, vp);
        }

        fieldPaymentRule.setSelectedIndex(0);
    }   //  loadBankInfo

    /// <summary>
    /// Query and create TableInfo (Java <c>loadTableInfo</c>): reads the criteria fields, loads the mini table through
    /// the base model and recalculates the selection totals.
    /// </summary>
    private void loadTableInfo()
    {
        DateTime? payDate = fieldPayDate.getValue() is DateTime dateValue ? dateValue : null;
        miniTable.setColorCompare(payDate);
        log.Config("PayDate=" + payDate);

        if (fieldBankAccount.getSelectedItem()?.Value is not BankInfo bi)
        {
            //	Java would dereference a null BankInfo in the base LoadTableInfo; guard keeps the form usable when no
            //	account is available (VPaySelectNoBank was already reported in dynInit).
            return;
        }

        var paymentRule = fieldPaymentRule.getSelectedItem()?.Value as ValueNamePair;
        var docType = fieldDtype.getSelectedItem()?.Value as KeyNamePair;

        var c_bpartner_id = 0;
        if (fieldBPartner?.getValue() is not null)
        {
            c_bpartner_id = Convert.ToInt32(fieldBPartner.getValue(), CultureInfo.InvariantCulture);
        }

        LoadTableInfo(bi, payDate, paymentRule, onlyDue.isSelected(), c_bpartner_id, docType, miniTable);

        calculateSelection();
    }   //  loadTableInfo

    /// <summary>
    /// Dispose (Java <c>dispose</c>): closes the active desktop window.
    /// </summary>
    public void dispose()
    {
        if (SessionManager.getAppDesktop() is IDesktop desktop)
        {
            _ = desktop.closeActiveWindow();
        }
    }	//	dispose

    /// <summary>
    /// Action Listener (Java <c>onEvent(Event e)</c>): handles criteria component changes (refresh when autoquery is
    /// selected, reload the bank info when the bank account changed) and the Generate / Cancel / Refresh buttons. The
    /// event may be a <see cref="ZkEvent"/> (name + target), a raw target component, or a button id string.
    /// </summary>
    public void onEvent(object? e)
    {
        var triggerRefresh = false;

        if (!m_loadedOK)
        {
            return;
        }

        if (e is not null)
        {
            var component = e is ZkEvent zkEvent ? zkEvent.getTarget() : e;
            var eventName = e is ZkEvent namedEvent ? namedEvent.getName() : null;

            if (component is not null)
            {
                //  Generic components in the criteria fields
                if (component is Textbox tb)
                {
                    if (tb.hasChanged())
                    {
                        triggerRefresh = true;
                    }
                    else
                    {
                        // Special case where text fields don't change but cause an event
                        // Interpret this as a click of the OK button and close EXCEPT
                        // if the dialog was opened from a menu.
                        return;
                    }
                }
                else if (component is Checkbox cb)
                {
                    //  Check box changes generally always cause a refresh
                    //  Capture changes that don't in a specific event handler
                    triggerRefresh = true;

                    if (cb.getName() is not null && cb.getName() == "AutoQuery")
                    {
                        //  Only trigger a refresh if the check box is selected
                        if (!cb.isSelected())
                        {
                            return;
                        }
                    }
                }
                else
                {
                    //  Assume another type of component
                    if (eventName == "onChange" || eventName == "onSelect")
                    {
                        triggerRefresh = true;
                    }
                }

                var fieldName = getFieldName(component) ?? string.Empty;
                if (triggerRefresh && fieldName == "fieldBankAccount")
                {
                    loadBankInfo();
                }

                //  Generate PaySelection
                if (ReferenceEquals(component, bGenerate))
                {
                    generatePaySelect();
                    dispose();
                }
                else if (ReferenceEquals(component, bCancel))
                {
                    dispose();
                }

                // Refresh if the autoquery feature is selected or the refresh button is clicked.
                if (ReferenceEquals(component, bRefresh) || (checkAutoQuery.isSelected() && triggerRefresh))
                {
                    setFieldOldValues();
                    loadTableInfo();
                }
            }
        }
    }   //  actionPerformed

    /// <summary>
    /// Table Model Listener (Java <c>tableChanged(WTableModelEvent e)</c>): recalculates the selection when the check
    /// column (column 0) changed.
    /// </summary>
    public void tableChanged(WTableModelEvent e)
    {
        if (e.getColumn() == 0)
        {
            calculateSelection();
        }
    }   //  valueChanged

    /// <summary>
    /// Calculate selected rows (Java <c>calculateSelection</c>): shows the base total line and enables Generate when at
    /// least one row is selected.
    /// </summary>
    public void calculateSelection()
    {
        dataStatus.setText(CalculateSelection(miniTable));
        //
        bGenerate.setEnabled(m_noSelected != 0);
    }   //  calculateSelection

    /// <summary>
    /// Generate PaySelection (Java <c>generatePaySelect</c>): selects the first row if nothing is selected, creates the
    /// payment-selection header/lines through the base model, asks whether to create the payments and launches the
    /// <c>C_PaySelection_CreatePayment</c> process (id 155) through <see cref="ProcessModalDialog"/>.
    /// </summary>
    private void generatePaySelect()
    {
        if (miniTable.getRowCount() == 0)
        {
            return;
        }

        miniTable.setSelectedIndices([0]);
        calculateSelection();
        if (m_noSelected == 0)
        {
            return;
        }

        var paymentRule = fieldPaymentRule.getSelectedItem()?.Value as ValueNamePair;
        var bi = fieldBankAccount.getSelectedItem()?.Value as BankInfo;
        if (paymentRule is null || bi is null)
        {
            return;
        }

        var payDate = fieldPayDate.getComponent()?.getValue() is DateTime componentDate
            ? componentDate
            : fieldPayDate.getValue() is DateTime valueDate ? valueDate : DateTime.Now;

        var msg = GeneratePaySelect(miniTable, paymentRule, payDate, bi);

        if (!string.IsNullOrEmpty(msg))
        {
            FDialog.error(m_WindowNo, form, "SaveError", msg);
            return;
        }

        //	FR [ 297 ]
        //  Ask to Post it
        if (!FDialog.ask(m_WindowNo, form, "VPaySelectGenerate?", "(" + m_ps?.GetDocumentNo() + ")"))
        {
            return;
        }

        //  Prepare Process
        const int procesId = 155;	//	C_PaySelection_CreatePayment

        //	Execute Process
        //	Java: new ProcessModalDialog(this, m_WindowNo, procesId, X_C_PaySelection.Table_ID,
        //		m_ps.getC_PaySelection_ID(), false) — the ported dialog takes the ProcessInfo built here.
        var pi = new ProcessInfo(null, procesId, X_C_PaySelection.Table_ID, m_ps?.C_PaySelection_ID ?? 0, false);
        var processModalDialog = new ProcessModalDialog(this, m_WindowNo, pi, false);
        if (processModalDialog.isValidDialog())
        {
            try
            {
                processModalDialog.setWidth("500px");
                _ = processModalDialog.setVisible(true);
                //	Java: processModalDialog.setPage(form.getPage()); processModalDialog.doModal();
                //	The ZK Page / modal loop are not ported; show the dialog like the other ported forms.
                AEnv.showWindow(processModalDialog);
            }
            catch (Exception e)
            {
                //	Java catches SuspendNotAllowedException / InterruptedException; C# has no checked exceptions.
                log.Log(LogLevel.Severe, e.Message, e);
            }
        }
        else
        {
            processModalDialog.runProcess();
        }
    }   //  generatePaySelect

    /// <summary>
    /// Lock User Interface (Java <c>lockUI(ProcessInfo pi)</c>), called from the worker before processing. ZK's
    /// <c>Clients.showBusy(null, true)</c> is not ported (kept as comment).
    /// </summary>
    public void lockUI(ProcessInfo pi)
    {
        if (m_isLock)
        {
            return;
        }

        m_isLock = true;
        //	Java: Clients.showBusy(null, true); - no ZK busy indicator in the port.
        _ = pi;
    }   //  lockUI

    /// <summary>
    /// Unlock User Interface (Java <c>unlockUI(ProcessInfo pi)</c>), called from the worker when processing is done:
    /// clears the busy state, disposes this form and starts the Payment Print/Export form (AD_Form_ID 106) with the
    /// created payment selection. <c>Clients.showBusy(null, false)</c> is not ported. The ported
    /// <c>ADForm.openForm</c> cannot yet instantiate <c>IFormController</c>-based forms, so when the Java lookup path
    /// yields no <see cref="WPayPrint"/> the print form is constructed and shown directly (documented gap).
    /// </summary>
    public void unlockUI(ProcessInfo pi)
    {
        if (!m_isLock)
        {
            return;
        }

        m_isLock = false;
        m_pi = pi;
        //	Java: Clients.showBusy(null, false); - no ZK busy indicator in the port.

        //TODO: The response returned is always Cancel
        //		if (!FDialog.ask(0, form, "VPaySelectPrint?", "(" + m_pi.getSummary() + ")"))
        //		{
        //			dispose();
        //			return;
        //		}

        dispose();

        //  Start PayPrint
        const int AD_Form_ID = 106;	//	Payment Print/Export
        object? opened = null;
        if (SessionManager.getAppDesktop() is IDesktop desktop)
        {
            opened = desktop.openForm(AD_Form_ID);
        }

        var adForm = opened as ADForm ?? ADForm.openForm(AD_Form_ID);
        if (m_ps is not null)
        {
            if (adForm?.getICustomForm() is WPayPrint pp)
            {
                pp.setPaySelection(m_ps.C_PaySelection_ID);
            }
            else if (opened is WPayPrint openedPrint)
            {
                openedPrint.setPaySelection(m_ps.C_PaySelection_ID);
            }
            else
            {
                //	Port gap: the ported ADForm.openForm only handles ADForm subclasses (WPayPrint is an
                //	IFormController); create and show the print form directly so the flow still reaches PayPrint.
                try
                {
                    var printForm = new WPayPrint();
                    printForm.setPaySelection(m_ps.C_PaySelection_ID);
                    if (SessionManager.getAppDesktop() is IDesktop printDesktop)
                    {
                        printDesktop.showWindow(printForm.getForm());
                    }
                }
                catch (Exception e)
                {
                    log.Log(LogLevel.Severe, "", e);
                }
            }
        }
    }

    /// <summary>Java <c>executeASync(ProcessInfo pi)</c> - empty in Java.</summary>
    public void executeASync(ProcessInfo pi)
    {
    }

    /// <summary>Java <c>isUILocked()</c>.</summary>
    public bool isUILocked() => m_isLock;

    /// <summary>Java <c>getForm()</c>: the container form.</summary>
    public ADForm getForm() => form;

    /// <summary>IFormController (the port interface uses the PascalCase <c>GetForm</c>): the container form.</summary>
    public ADForm? GetForm() => form;

    /// <summary>
    /// Capture value changes in WSearchEditor components specifically (Java <c>valueChange(ValueChangeEvent evt)</c>):
    /// maps the editor source to its ZK component and dispatches an <c>onChange</c> event to <see cref="onEvent"/>.
    /// </summary>
    public void valueChange(ValueChangeEvent evt)
    {
        object? c = evt.getSource() switch
        {
            WSearchEditor searchEditor => searchEditor.getComponent(),
            WPAttributeEditor attributeEditor => attributeEditor.getComponent(),
            WDateEditor dateEditor => dateEditor.getComponent(),
            _ => null,
        };

        if (c is null)
        {
            return;
        }

        // Pass it off to the event handler to process.
        onEvent(new ZkEvent("onChange", c, null));
    }  //  valueChange

    /// <summary>
    /// Record outstanding changes by copying the current value to the oldValue on all fields (Java
    /// <c>setFieldOldValues</c>).
    /// </summary>
    protected void setFieldOldValues()
    {
        fieldBankAccount.set_oldValue();
        fieldBPartner!.set_oldValue();
        fieldDtype.set_oldValue();
        fieldPaymentRule.set_oldValue();
        onlyDue.set_oldValue();
    }

    /// <summary>
    /// Java ZK <c>component.getAttribute("fieldName")</c>: the ported criteria widgets do not share a common ZK base,
    /// so the attribute is read from whichever stand-in exposes it (null when the component has no such attribute).
    /// </summary>
    /// <param name="component">the event target.</param>
    /// <returns>the <c>fieldName</c> attribute, or <see langword="null"/>.</returns>
    private static string? getFieldName(object component) => component switch
    {
        Listbox listbox => listbox.getAttribute("fieldName") as string,
        Checkbox checkbox => checkbox.getAttribute("fieldName") as string,
        Datebox datebox => datebox.getAttribute("fieldName") as string,
        Textbox textbox => textbox.getAttribute("fieldName") as string,
        HtmlBasedComponent htmlComponent => htmlComponent.getAttribute("fieldName") as string,
        _ => null,
    };

    /// <summary>ASyncProcess (PascalCase interface): forwards to the Java-named <see cref="lockUI"/>.</summary>
    void Compiere.Util.ASyncProcess.LockUI(ProcessInfo pi) => lockUI(pi);

    /// <summary>ASyncProcess (PascalCase interface): forwards to the Java-named <see cref="unlockUI"/>.</summary>
    void Compiere.Util.ASyncProcess.UnlockUI(ProcessInfo pi) => unlockUI(pi);

    /// <summary>ASyncProcess (PascalCase interface): forwards to the Java-named <see cref="isUILocked"/>.</summary>
    bool Compiere.Util.ASyncProcess.IsUILocked() => isUILocked();

    /// <summary>ASyncProcess (PascalCase interface): forwards to the Java-named <see cref="executeASync"/>.</summary>
    void Compiere.Util.ASyncProcess.ExecuteASync(ProcessInfo pi) => executeASync(pi);

    /**************************************************************************
     *  Inlined model of the Java base class org.compiere.apps.form.PaySelect
     *  (ported in the WinForms assembly as Compiere.Apps.Forms.PaySelect;
     *  the Server project does not reference that assembly).
     **************************************************************************/

    /// <summary>Window number (Java PaySelect <c>m_WindowNo</c>).</summary>
    public int m_WindowNo;

    /// <summary>Amount format (Java PaySelect <c>m_format</c>).</summary>
    public DecimalFormat m_format = DisplayType.GetNumberFormat(DisplayType.Amount);

    /// <summary>Bank balance (Java PaySelect <c>m_bankBalance</c>).</summary>
    private decimal m_bankBalance;

    /// <summary>The mini-table SQL (Java PaySelect <c>m_sql</c>).</summary>
    private string? m_sql;

    /// <summary>Number of selected rows (Java PaySelect <c>m_noSelected</c>).</summary>
    protected int m_noSelected;

    /// <summary>Sum of the selected amounts (Java PaySelect <c>m_sum</c>).</summary>
    protected decimal m_sum;

    /// <summary>Client id (Java PaySelect <c>m_AD_Client_ID</c>).</summary>
    private int m_AD_Client_ID;

    /// <summary>Whether the form is locked while a process runs (Java PaySelect <c>m_isLocked</c>).</summary>
    public bool m_isLocked;

    /// <summary>The created payment selection header (Java PaySelect <c>m_ps</c>).</summary>
    public MPaySelection? m_ps;

    /// <summary>The transaction of the running process (Java PaySelect <c>trx</c>).</summary>
    public Trx? trx;

    /// <summary>The <c>X_C_Order.PAYMENTRULE_DirectDebit</c> value (the port keeps it on the generated interface).</summary>
    private const string X_ORDER_PAYMENTRULE_DIRECTDEBIT = "D";

    /// <summary>
    /// Loads the bank accounts that have active documents (Java PaySelect <c>getBankAccountData</c>).
    /// </summary>
    /// <returns>the bank account info rows.</returns>
    public List<BankInfo> GetBankAccountData()
    {
        var data = new List<BankInfo>();
        //
        m_AD_Client_ID = Env.GetAD_Client_ID(Env.GetCtx());
        //  Bank Account Info
        var sql = MRole.GetDefault().AddAccessSQL(
            "SELECT ba.C_BankAccount_ID,"                       //  1
            + "b.Name || ' ' || ba.AccountNo AS Name,"          //  2
            + "ba.C_Currency_ID, c.ISO_Code,"                   //  3..4
            + "ba.CurrentBalance "                              //  5
            + "FROM C_Bank b, C_BankAccount ba, C_Currency c "
            + "WHERE b.C_Bank_ID=ba.C_Bank_ID"
            + " AND ba.C_Currency_ID=c.C_Currency_ID AND ba.IsActive='Y' "
            + " AND EXISTS (SELECT * FROM C_BankAccountDoc d WHERE d.C_BankAccount_ID=ba.C_BankAccount_ID AND d.IsActive='Y' ) "
            + "ORDER BY 2",
            "b", MRole.SQL_FULLYQUALIFIED, MRole.SQL_RW);
        try
        {
            using var pstmt = DB.PrepareStatement(sql);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                const bool transfers = false;
                var bi = new BankInfo(JdbcRead.GetInt(rs, 1), JdbcRead.GetInt(rs, 3),
                    JdbcRead.GetString(rs, 2) ?? string.Empty, JdbcRead.GetString(rs, 4) ?? string.Empty,
                    JdbcRead.GetDecimal(rs, 5) ?? 0m, transfers);
                data.Add(bi);
            }
        }
        catch (Exception e)
        {
            log.Severe(sql + " - " + e);
        }

        return data;
    }

    /// <summary>
    /// Loads the business partners that have unpaid AP invoices or AR direct-debit invoices (Java PaySelect
    /// <c>getBPartnerData</c>).
    /// </summary>
    /// <returns>the key/name pairs, with an empty entry first.</returns>
    public List<KeyNamePair> GetBPartnerData()
    {
        var data = new List<KeyNamePair>();

        //  Optional BusinessPartner with unpaid AP Invoices
        var pp = new KeyNamePair(0, string.Empty);
        data.Add(pp);

        var sql = MRole.GetDefault().AddAccessSQL(
            "SELECT bp.C_BPartner_ID, bp.Name FROM C_BPartner bp", "bp",
            MRole.SQL_FULLYQUALIFIED, MRole.SQL_RO)
            + " AND EXISTS (SELECT * FROM C_Invoice i WHERE bp.C_BPartner_ID=i.C_BPartner_ID"
            //	X_C_Order.PAYMENTRULE_DirectDebit
            + " AND (i.IsSOTrx='N' OR (i.IsSOTrx='Y' AND i.PaymentRule='D'))"
            + " AND i.IsPaid<>'Y') "
            + "ORDER BY 2";

        try
        {
            using var pstmt = DB.PrepareStatement(sql);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                pp = new KeyNamePair(JdbcRead.GetInt(rs, 1), JdbcRead.GetString(rs, 2));
                data.Add(pp);
            }
        }
        catch (Exception e)
        {
            log.Severe(sql + " - " + e);
        }

        return data;
    }

    /// <summary>
    /// Loads the AP invoice document types (Java PaySelect <c>getDocTypeData</c>).
    /// </summary>
    /// <returns>the key/name pairs, with an empty entry first.</returns>
    public List<KeyNamePair> GetDocTypeData()
    {
        var data = new List<KeyNamePair>();
        string? sql = null;
        //	Document type
        try
        {
            sql = MRole.GetDefault().AddAccessSQL(
                "SELECT doc.c_doctype_id,doc.name FROM c_doctype doc WHERE doc.ad_client_id = ? AND doc.docbasetype in ('API','APC') ORDER BY 2", "doc",
                MRole.SQL_FULLYQUALIFIED, MRole.SQL_RO);

            var dt = new KeyNamePair(0, string.Empty);
            data.Add(dt);
            using var pstmt = DB.PrepareStatement(sql, [m_AD_Client_ID], null);	//	Client
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                dt = new KeyNamePair(JdbcRead.GetInt(rs, 1), JdbcRead.GetString(rs, 2));
                data.Add(dt);
            }
        }
        catch (Exception e)
        {
            log.Severe(sql + " - " + e);
        }

        return data;
    }

    /// <summary>
    /// Prepares the mini table query and layout (Java PaySelect <c>prepareTable</c>).
    /// </summary>
    /// <param name="miniTable">the table to configure.</param>
    public void PrepareTable(IMiniTable miniTable)
    {
        var ctx = Env.GetCtx();
        //  release/380 Improve speed
        var numPayments =
              "COALESCE((SELECT COUNT(ps.C_PaymentTerm_ID)"
            + " 		FROM"
            + " 			C_PaySchedule ps, C_InvoicePaySchedule cips"
            + " 		WHERE"
            + " 			ps.C_PaySchedule_ID = cips.C_PaySchedule_ID"
            + " 			AND cips.C_INVOICE_ID = i.C_Invoice_ID"
            + " 			AND cips.duedate <= i.duedate"
            + " 		GROUP BY ps.C_PaymentTerm_ID),1)  || ' / ' ||"
            + " 		COALESCE((SELECT COUNT(ps.C_PaymentTerm_ID) AS maxpayno"
            + " 		    FROM "
            + " 			C_PaySchedule ps, C_InvoicePaySchedule cips"
            + " 		WHERE "
            + " 			ps.C_PaySchedule_ID = cips.C_PaySchedule_ID"
            + " 			AND cips.C_INVOICE_ID = i.C_Invoice_ID"
            + " 		GROUP BY ps.C_PaymentTerm_ID),1)";

        m_sql = miniTable.PrepareTable(
        [
            //  0..5
            new ColumnInfo(" ", "i.C_Invoice_ID", typeof(IDColumn), true, false, null),
            new ColumnInfo(Msg.Translate(ctx, "DueDate"), "COALESCE(ips.duedate,paymentTermDueDate(i.C_PaymentTerm_ID, i.DateInvoiced)) AS DateDue", typeof(DateTime), true, true, null),
            new ColumnInfo(Msg.Translate(ctx, "C_BPartner_ID"), "bp.Name", typeof(KeyNamePair), true, false, "i.C_BPartner_ID"),
            new ColumnInfo(Msg.Translate(ctx, "DocumentNo"), "i.DocumentNo", typeof(string)),
            new ColumnInfo(Msg.GetMsg(ctx, "Payment #"), numPayments, typeof(KeyNamePair), true, false, "i.C_InvoicePaySchedule_ID"),
            new ColumnInfo(Msg.Translate(ctx, "C_Currency_ID"), "c.ISO_Code", typeof(KeyNamePair), true, false, "i.C_Currency_ID"),
            // 6..11
            new ColumnInfo(Msg.Translate(ctx, "GrandTotal"), "i.GrandTotal", typeof(decimal)),
            new ColumnInfo(Msg.Translate(ctx, "DiscountAmt"), "paymentTermDiscount(i.GrandTotal,i.C_Currency_ID,i.C_PaymentTerm_ID,i.DateInvoiced, ?)", typeof(decimal)),
            new ColumnInfo(Msg.GetMsg(ctx, "DiscountDate"), "SysDate-paymentTermDueDays(i.C_PaymentTerm_ID,i.DateInvoiced,SysDate)", typeof(DateTime)),
            new ColumnInfo(Msg.GetMsg(ctx, "AmountDue"), "currencyConvert(invoiceOpen(i.C_Invoice_ID,i.C_InvoicePaySchedule_ID),i.C_Currency_ID, ?,?,i.C_ConversionType_ID, i.AD_Client_ID,i.AD_Org_ID)", typeof(decimal)),
            new ColumnInfo(Msg.GetMsg(ctx, "AmountPay"), "currencyConvert(invoiceOpen(i.C_Invoice_ID,i.C_InvoicePaySchedule_ID)-paymentTermDiscount(i.GrandTotal,i.C_Currency_ID,i.C_PaymentTerm_ID,i.DateInvoiced, ?),i.C_Currency_ID, ?,?,i.C_ConversionType_ID, i.AD_Client_ID,i.AD_Org_ID)", typeof(decimal)),
            new ColumnInfo(Msg.Translate(ctx, "PaySched_ID"), "i.C_InvoicePaySchedule_ID", typeof(int)),
        ],
        //	FROM
        "C_Invoice_v i"
            + " INNER JOIN C_BPartner bp ON (i.C_BPartner_ID=bp.C_BPartner_ID)"
            + " INNER JOIN C_Currency c ON (i.C_Currency_ID=c.C_Currency_ID)"
            + " INNER JOIN C_PaymentTerm p ON (i.C_PaymentTerm_ID=p.C_PaymentTerm_ID)"
            + " LEFT OUTER JOIN C_InvoicePaySchedule ips ON (i.C_InvoicePaySchedule_ID = ips.C_InvoicePaySchedule_ID)",
        //	WHERE
        "i.IsSOTrx=? AND IsPaid='N'"
            // And a payment is needed
            + " AND invoiceOpen(i.C_Invoice_ID,i.C_InvoicePaySchedule_ID)-paymentTermDiscount(i.GrandTotal,i.C_Currency_ID,i.C_PaymentTerm_ID,i.DateInvoiced, ?) != 0.0"
            //	Different Payment Selection
            //  BR3450248 - Partially paid invoice does not appear in payment selection
            + " AND NOT EXISTS (SELECT * FROM C_PaySelectionLine psl"
            + " INNER JOIN C_PaySelectionCheck psc ON (psl.C_PaySelectionCheck_ID=psc.C_PaySelectionCheck_ID)"
            + " LEFT OUTER JOIN C_Payment pmt ON (pmt.C_Payment_ID=psc.C_Payment_ID)"
            + " WHERE i.C_Invoice_ID=psl.C_Invoice_ID AND (i.C_InvoicePaySchedule_ID IS NULL OR i.C_InvoicePaySchedule_ID=0)"
            + " AND psl.IsActive='Y'"
            + " AND (pmt.DocStatus IS NULL OR pmt.DocStatus NOT IN ('VO','RE'))"
            + " AND psl.differenceamt = 0.0)"
            + " AND i.DocStatus IN ('CO','CL')"
            + " AND i.AD_Client_ID=?",	//	additional where & order in loadTableInfo()
        true, "i");
    }

    /// <summary>
    /// Loads the payment rules that exist for the selected bank account (Java PaySelect <c>getPaymentRuleData</c>).
    /// </summary>
    /// <param name="bi">the bank account info, or <see langword="null"/>.</param>
    /// <returns>the value/name pairs, or <see langword="null"/> when no bank account was given.</returns>
    public List<ValueNamePair>? GetPaymentRuleData(BankInfo? bi)
    {
        if (bi is null)
        {
            return null;
        }

        m_bankBalance = bi.Balance;

        var data = new List<ValueNamePair>();

        const int AD_Reference_ID = 195;  //  MLookupInfo.getAD_Reference_ID("All_Payment Rule");
        var language = Env.GetLanguage(Env.GetCtx());
        var info = MLookupFactory.GetLookup_List(language, AD_Reference_ID);
        var sql = info.Query[..info.Query.IndexOf(" ORDER BY", StringComparison.Ordinal)]
            + " AND " + info.KeyColumn
            + " IN (SELECT PaymentRule FROM C_BankAccountDoc WHERE C_BankAccount_ID=?) "
            + info.Query[info.Query.IndexOf(" ORDER BY", StringComparison.Ordinal)..];
        try
        {
            using var pstmt = DB.PrepareStatement(sql, [bi.C_BankAccount_ID], null);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                //  returns also not active
                var vp = new ValueNamePair(JdbcRead.GetString(rs, 2), JdbcRead.GetString(rs, 3));
                data.Add(vp);
            }
        }
        catch (Exception e)
        {
            log.Severe(sql + " - " + e);
        }

        return data;
    }

    /// <summary>
    /// Queries the open invoices into the mini table (Java PaySelect <c>loadTableInfo</c>).
    /// </summary>
    /// <param name="bi">the bank account info.</param>
    /// <param name="payDate">the payment date.</param>
    /// <param name="paymentRule">the payment rule, or <see langword="null"/>.</param>
    /// <param name="onlyDue">whether only amounts that are due are shown.</param>
    /// <param name="C_BPartner_ID">the business partner filter, or 0.</param>
    /// <param name="docType">the document type filter (first entry means all).</param>
    /// <param name="miniTable">the table to load.</param>
    public void LoadTableInfo(BankInfo bi, DateTime? payDate, ValueNamePair? paymentRule, bool onlyDue,
            int C_BPartner_ID, KeyNamePair? docType, IMiniTable miniTable)
    {
        log.Config("");
        //  not yet initialized
        if (m_sql is null)
        {
            return;
        }

        var sql = m_sql;
        //  Parameters
        var isSOTrx = "N";
        if (paymentRule is not null && paymentRule.Value == X_ORDER_PAYMENTRULE_DIRECTDEBIT)
        {
            isSOTrx = "Y";
            sql += " AND i.PaymentRule='" + X_ORDER_PAYMENTRULE_DIRECTDEBIT + "'";
        }

        //
        if (onlyDue)
        {
            sql += " AND COALESCE(ips.duedate,paymentTermDueDate(i.C_PaymentTerm_ID, i.DateInvoiced)) <= ?";
        }

        //
        if (C_BPartner_ID != 0)
        {
            sql += " AND i.C_BPartner_ID=?";
        }

        //	Document Type
        var c_doctype_id = docType?.Key ?? 0;
        if (c_doctype_id != 0)
        {
            sql += " AND i.c_doctype_id =?";
        }

        sql += " ORDER BY DateDue, bp.Name, i.DocumentNo";

        log.Fine(sql + " - C_Currency_ID=" + bi.C_Currency_ID + ", C_BPartner_ID=" + C_BPartner_ID
            + ", C_doctype_id=" + c_doctype_id);
        //  Get Open Invoices
        try
        {
            var parameters = new List<object?>
            {
                payDate,				//	DiscountAmt
                bi.C_Currency_ID,		//	DueAmt
                payDate,
                payDate,				//	PayAmt
                bi.C_Currency_ID,
                payDate,
                isSOTrx,				//	IsSOTrx
                payDate,
                m_AD_Client_ID,			//	Client
            };
            if (onlyDue)
            {
                parameters.Add(payDate);
            }

            if (C_BPartner_ID != 0)
            {
                parameters.Add(C_BPartner_ID);
            }

            if (c_doctype_id != 0)                    //	Document type
            {
                parameters.Add(c_doctype_id);
            }

            using var pstmt = DB.PrepareStatement(sql, parameters, null);
            using var rs = pstmt.ExecuteReader();
            miniTable.LoadTable(rs);
        }
        catch (Exception e)
        {
            log.Severe(sql + " - " + e);
        }
    }

    /// <summary>
    /// Recalculates the selection totals and returns the status line (Java PaySelect <c>calculateSelection</c>).
    /// </summary>
    /// <param name="miniTable">the table.</param>
    /// <returns>the "n selected - amount, remaining amount" line.</returns>
    public string CalculateSelection(IMiniTable miniTable)
    {
        m_noSelected = 0;
        m_sum = 0m;

        var rows = miniTable.GetRowCount();
        if (rows > 0)
        {
            for (var i = 0; i < rows; i++)  // Count the rest - this will remove de-selections
            {
                var id = (IDColumn?)GetValueAt(miniTable, i, 0);
                if (id is not null && id.IsSelected())
                {
                    var amt = (decimal?)GetValueAt(miniTable, i, 10);
                    if (amt is not null)
                    {
                        m_sum += amt.Value;
                    }

                    m_noSelected++;
                }
            }
        }

        //  Information
        var remaining = m_bankBalance - m_sum;
        var info = new System.Text.StringBuilder();
        info.Append(m_noSelected).Append(' ').Append(Msg.GetMsg(Env.GetCtx(), "Selected")).Append(" - ");
        info.Append(m_format.Format(m_sum)).Append(", ");
        info.Append(Msg.GetMsg(Env.GetCtx(), "Remaining")).Append(' ').Append(m_format.Format(remaining));
        return info.ToString();
    }

    /// <summary>
    /// Creates the payment selection header and its lines from the checked rows (Java PaySelect <c>generatePaySelect</c>).
    /// </summary>
    /// <param name="miniTable">the table.</param>
    /// <param name="paymentRule">the payment rule.</param>
    /// <param name="payDate">the payment date.</param>
    /// <param name="bi">the bank account info.</param>
    /// <returns><see langword="null"/> on success, otherwise the message key of the failed part.</returns>
    public string? GeneratePaySelect(IMiniTable miniTable, ValueNamePair paymentRule, DateTime? payDate, BankInfo bi)
    {
        log.Info("");
        //	String trxName Trx.createTrxName("PaySelect");
        //	Trx trx = Trx.get(trxName, true);	trx needs to be committed too
        string? trxName = null;
        trx = null;

        var PaymentRule = paymentRule.Value;

        //  Create Header
        m_ps = new MPaySelection(Env.GetCtx(), 0, trxName);
        //	FR [ 297 ]
        m_ps.Description = Msg.GetMsg(Env.GetCtx(), "VPaySelect")
            + " - " + paymentRule.Name
            + " - " + payDate;
        m_ps.PayDate = payDate;
        m_ps.C_BankAccount_ID = bi.C_BankAccount_ID;
        m_ps.IsApproved = "Y";
        if (!m_ps.Save())
        {
            m_ps = null;
            return Msg.Translate(Env.GetCtx(), "C_PaySelection_ID");
        }

        log.Config(m_ps.ToString() ?? string.Empty);

        //  Create Lines
        var rows = miniTable.GetRowCount();
        var line = 0;
        for (var i = 0; i < rows; i++)
        {
            var id = (IDColumn?)GetValueAt(miniTable, i, 0);
            var ips_id = GetValueAt(miniTable, i, 11);
            if (id is not null && id.IsSelected())
            {
                line += 10;
                var psl = new MPaySelectionLine(m_ps, line, PaymentRule);
                var C_Invoice_ID = id.GetRecord_ID() ?? 0;
                var C_InvoicePaySchedule_ID = int.Parse(ips_id?.ToString() ?? "0", System.Globalization.CultureInfo.InvariantCulture);
                var OpenAmt = (decimal?)GetValueAt(miniTable, i, 9);
                var PayAmt = (decimal?)GetValueAt(miniTable, i, 10);
                const bool isSOTrx = false;
                //
                psl.SetInvoice(C_Invoice_ID, C_InvoicePaySchedule_ID, isSOTrx,
                        OpenAmt, PayAmt, OpenAmt - PayAmt);
                if (!psl.Save(trxName))
                {
                    return Msg.Translate(Env.GetCtx(), "C_PaySelectionLine_ID");
                }

                log.Fine("C_Invoice_ID=" + C_Invoice_ID + ", PayAmt=" + PayAmt);
            }
        }   //  for all rows in table

        return null;
    }

    /// <summary>
    /// Reads a cell of the mini table (Java <c>IMiniTable.getValueAt</c>): the ported Server <see cref="IMiniTable"/>
    /// exposes <c>GetValueAt</c> (the WinForms port cast to the concrete <c>MiniTable</c> instead).
    /// </summary>
    /// <param name="miniTable">the table.</param>
    /// <param name="row">the row index.</param>
    /// <param name="column">the view column index.</param>
    /// <returns>the cell value.</returns>
    private static object? GetValueAt(IMiniTable miniTable, int row, int column)
        => miniTable.GetValueAt(row, column);

    /// <summary>
    /// Bank account info row (Java nested class <c>PaySelect.BankInfo</c>).
    /// </summary>
    public class BankInfo
    {
        /// <summary>The bank account id (Java <c>C_BankAccount_ID</c>).</summary>
        public int C_BankAccount_ID;

        /// <summary>The currency id (Java <c>C_Currency_ID</c>).</summary>
        public int C_Currency_ID;

        /// <summary>The display name (Java <c>Name</c>).</summary>
        public string? Name;

        /// <summary>The currency ISO code (Java <c>Currency</c>).</summary>
        public string? Currency;

        /// <summary>The current bank balance (Java <c>Balance</c>).</summary>
        public decimal Balance;

        /// <summary>Whether the account is used for transfers (Java <c>Transfers</c>).</summary>
        public bool Transfers;

        /// <summary>
        /// Creates the bank info row (Java <c>BankInfo(int, int, String, String, BigDecimal, boolean)</c>).
        /// </summary>
        /// <param name="newC_BankAccount_ID">the bank account id.</param>
        /// <param name="newC_Currency_ID">the currency id.</param>
        /// <param name="newName">the display name.</param>
        /// <param name="newCurrency">the currency ISO code.</param>
        /// <param name="newBalance">the current balance.</param>
        /// <param name="newTransfers">whether the account is used for transfers.</param>
        public BankInfo(int newC_BankAccount_ID, int newC_Currency_ID,
            string? newName, string? newCurrency, decimal newBalance, bool newTransfers)
        {
            C_BankAccount_ID = newC_BankAccount_ID;
            C_Currency_ID = newC_Currency_ID;
            Name = newName;
            Currency = newCurrency;
            Balance = newBalance;
            Transfers = newTransfers;
        }

        /// <summary>The display name (Java <c>toString</c>).</summary>
        /// <returns>the name.</returns>
        public override string ToString() => Name ?? string.Empty;
    }
}   //  VPaySelect
