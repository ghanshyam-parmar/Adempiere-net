using Compiere.Model.Lookup;
using Compiere.Process;
using Compiere.Util;
using org.adempiere.webui.@event;
using org.adempiere.webui.component;
using org.adempiere.webui.desktop;
using org.adempiere.webui.editor;
using org.adempiere.webui.panel;
using org.adempiere.webui.session;
using org.adempiere.webui.window;
using Spin.Apps.Form;

namespace org.spin.apps.form;

/// <summary>
/// Port of <c>org.spin.apps.form.WBankStatementMatch</c> (Java 586 lines): the ZK bank statement matching form
/// (<c>extends BankStatementMatchController implements IFormController, EventListener, WTableModelListener,
/// ValueChangeListener</c>).
/// </summary>
/// <remarks>
/// <para>The model (payment matching, parameters, saved data) is the ported <see cref="BankStatementMatchController"/>
/// moved to Core (<c>Spin.Apps.Form</c>); this class is its ZK view: the parameter grid (bank account, bpartner, amount
/// and date ranges, match mode), the three payment tables (current / imported / matched), the confirm buttons and the
/// status bar.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item>The ZK widgets are the port's component stand-ins (<see cref="Grid"/>/<see cref="Rows"/>/<see cref="Row"/>,
/// <see cref="Label"/>, <see cref="Listbox"/>, <see cref="WListbox"/>, <see cref="Panel"/>, <see cref="Borderlayout"/>,
/// <see cref="North"/>/<see cref="South"/>/<see cref="Center"/>, <see cref="Separator"/>, <see cref="ConfirmPanel"/>).
/// CSS style strings are omitted; the structure and the state are kept.</item>
/// <item>ZK's <c>East</c> and <c>Space</c> are not ported as such: the east payment panel is a <see cref="Panel"/>
/// appended with <c>appendEast</c>, the spacer is a <see cref="Separator"/>.</item>
/// <item><c>ListModelTable</c> data is <see cref="List{List{object?}}"/> (Java <c>Vector&lt;Vector&lt;Object&gt;&gt;</c>);
/// the model listener removes/adds <c>this</c> as <see cref="WTableModelListener"/>; Java's <c>e.getModel()</c> is the
/// ported <see cref="WTableModelEvent.getSource()"/>.</item>
/// <item><c>Trx.run(TrxRunnable)</c> → <see cref="Trx.Run(Action{string})"/>; <c>Clients.showBusy</c> (browser busy
/// indicator) is not ported; <c>FDialog.error(windowNo, comp, adMessage, msg)</c> → <see cref="FDialog.warn"/> keeping the
/// message text.</item>
/// <item>ZK event targets are dispatched by <c>onEvent</c> from a <see cref="ZkEvent"/> (or directly from the button /
/// id string); the <see cref="ConfirmPanel"/> registers the listener on its buttons.</item>
/// </list>
/// </remarks>
public class WBankStatementMatch : BankStatementMatchController, IFormController, WTableModelListener, ValueChangeListener
{
    /// <summary>Java <c>form</c>: the custom form whose <c>setProcessInfo</c> forwards the process info to the controller
    /// (BankStatementForm below).</summary>
    private BankStatementForm form = null!;

    /// <summary>Java <c>mainLayout</c>.</summary>
    private Borderlayout mainLayout = new();

    /// <summary>Java <c>parameterPanel</c>.</summary>
    private Panel parameterPanel = new();

    /// <summary>Java <c>actionPanel</c>.</summary>
    private Panel actionPanel = new();

    /// <summary>Java <c>parameterLayout</c>.</summary>
    private Grid parameterLayout = GridFactory.newGridLayout();

    /// <summary>Java <c>bpartnerLabel</c>.</summary>
    private Label bpartnerLabel = new();

    /// <summary>Java <c>bpartnerSearch</c>.</summary>
    private WSearchEditor? bpartnerSearch;

    /// <summary>Java <c>dateFromLabel</c>.</summary>
    private Label dateFromLabel = new();

    /// <summary>Java <c>dateToLabel</c>.</summary>
    private Label dateToLabel = new();

    /// <summary>Java <c>bankAccountLabel</c>.</summary>
    private Label bankAccountLabel = new();

    /// <summary>Java <c>matchModeLabel</c>.</summary>
    private Label matchModeLabel = new();

    /// <summary>Java <c>amtFromField</c>.</summary>
    private WNumberEditor amtFromField = new("AmtFrom", false, false, true, DisplayType.Quantity, "xMatched");

    /// <summary>Java <c>amtToField</c>.</summary>
    private WNumberEditor amtToField = new("AmtTo", false, false, true, DisplayType.Quantity, "xMatchedTo");

    /// <summary>Java <c>dateFromField</c>.</summary>
    private WDateEditor dateFromField = new("DateFrom", false, false, true, "DateFrom");

    /// <summary>Java <c>dateToField</c>.</summary>
    private WDateEditor dateToField = new("DateTo", false, false, true, "DateTo");

    /// <summary>Java <c>amtFromLabel</c>.</summary>
    private Label amtFromLabel = new();

    /// <summary>Java <c>amtToLabel</c>.</summary>
    private Label amtToLabel = new();

    /// <summary>Java <c>searchLabel</c>.</summary>
    private Label searchLabel = new();

    /// <summary>Java <c>matchMode</c> (created in the ctor from the controller's <c>m_matchMode</c> labels).</summary>
    private Listbox matchMode = null!;

    /// <summary>Java <c>searchButton</c>.</summary>
    private Button? searchButton;

    /// <summary>Java <c>simulateMatchButton</c>.</summary>
    private Button? simulateMatchButton;

    /// <summary>Java <c>matchedPaymentTable</c>.</summary>
    private WListbox matchedPaymentTable = ListboxFactory.newDataTable();

    /// <summary>Java <c>currentPaymentTable</c>.</summary>
    private WListbox currentPaymentTable = ListboxFactory.newDataTable();

    /// <summary>Java <c>importedPaymentTable</c>.</summary>
    private WListbox importedPaymentTable = ListboxFactory.newDataTable();

    /// <summary>Java <c>importedPaymentPanel</c>.</summary>
    private Panel importedPaymentPanel = new();

    /// <summary>Java <c>matchedPaymentPanel</c>.</summary>
    private Panel matchedPaymentPanel = new();

    /// <summary>Java <c>centerPanel</c>.</summary>
    private Panel centerPanel = new();

    /// <summary>Java <c>matchedPaymentLabel</c>.</summary>
    private Label matchedPaymentLabel = new();

    /// <summary>Java <c>importedPaymentLabel</c>.</summary>
    private Label importedPaymentLabel = new();

    /// <summary>Java <c>currentPaymentLabel</c>.</summary>
    private Label currentPaymentLabel = new();

    /// <summary>Java <c>matchedPaymentLayout</c>.</summary>
    private Borderlayout matchedPaymentLayout = new();

    /// <summary>Java <c>importedPaymentLayout</c>.</summary>
    private Borderlayout importedPaymentLayout = new();

    /// <summary>Java <c>centerPaymentLayout</c>.</summary>
    private Borderlayout centerPaymentLayout = new();

    /// <summary>Java <c>paymentInfo</c>.</summary>
    private Label paymentInfo = new();

    /// <summary>Java <c>invoiceInfo</c>.</summary>
    private Label invoiceInfo = new();

    /// <summary>Java <c>actionLayout</c>.</summary>
    private Grid actionLayout = GridFactory.newGridLayout();

    /// <summary>Java <c>bankAccountField</c>.</summary>
    private WTableDirEditor? bankAccountField;

    /// <summary>Java <c>statusBar</c>.</summary>
    private StatusBarPanel statusBar = new();

    /// <summary>Java <c>confirmPanel</c>.</summary>
    private ConfirmPanel? confirmPanel;

    /// <summary>Java <c>southPanel</c>.</summary>
    private Panel southPanel = new();

    /// <summary>Java <c>WBankStatementMatch()</c>: dynInit + zkInit of the form; the south panel gets the status bar.</summary>
    public WBankStatementMatch()
    {
        form = new BankStatementForm(this);
        matchMode = ListboxFactory.newDropdownListbox(m_matchMode);
        setWindowNo(getWindowNo());
        try
        {
            base.DynInit();
            dynInit();
            zkInit();
            southPanel.appendChild(new Separator());
            southPanel.appendChild(statusBar);
        }
        catch (Exception e)
        {
            Log.Log(Compiere.Util.LogLevel.Severe, "", e);
        }
    }

    /// <summary>Java <c>getWindowNo()</c> (controller).</summary>
    public int getWindowNo() => GetWindowNo();

    /// <summary>Java <c>setWindowNo(int)</c> (controller).</summary>
    public void setWindowNo(int value) => SetWindowNo(value);

    /// <summary>Java <c>getBankAccountId()</c> (controller).</summary>
    public int getBankAccountId() => GetBankAccountId();

    /// <summary>Java <c>isFromStatement()</c> (controller).</summary>
    public bool isFromStatement() => IsFromStatement();

    /// <summary>Java <c>zkInit()</c>: builds the parameter grid, action panel, payment tables and status bar.</summary>
    private void zkInit()
    {
        confirmPanel = new ConfirmPanel(true);
        searchButton = confirmPanel.createButton(ConfirmPanel.A_REFRESH);
        searchButton.addActionListener(this);
        simulateMatchButton = confirmPanel.createButton(ConfirmPanel.A_PROCESS);
        simulateMatchButton.setLabel(GetButtonMatchMessage());
        simulateMatchButton.addActionListener(this);
        //
        dateFromLabel.setText(Msg.Translate(Env.GetCtx(), "DateTrx"));
        dateToLabel.setText("-");
        amtFromLabel.setText(Msg.Translate(Env.GetCtx(), "PayAmt"));
        amtToLabel.setText("-");
        matchModeLabel.setText(Msg.Translate(Env.GetCtx(), "MatchMode"));

        form.appendChild(mainLayout);
        mainLayout.setWidth("100%");
        mainLayout.setHeight("100%");

        parameterPanel.appendChild(parameterLayout);
        actionPanel.appendChild(actionLayout);
        bpartnerLabel.setText(Msg.Translate(Env.GetCtx(), "C_BPartner_ID"));

        matchedPaymentLabel.setText(Msg.Translate(Env.GetCtx(), "BankStatementMatch.Matched"));
        currentPaymentLabel.setText(Msg.Translate(Env.GetCtx(), "BankStatementMatch.Current"));
        importedPaymentLabel.setText(Msg.Translate(Env.GetCtx(), "BankStatementMatch.Imported"));
        importedPaymentPanel.appendChild(importedPaymentLayout);
        matchedPaymentPanel.appendChild(matchedPaymentLayout);
        invoiceInfo.setText(".");
        paymentInfo.setText(".");
        confirmPanel.addActionListener("onClick", this);
        bankAccountLabel.setText(Msg.Translate(Env.GetCtx(), "C_BankAccount_ID"));

        var north = new North();
        north.setStyle("border: none");
        north.appendChild(parameterPanel);

        var rows = parameterLayout.newRows();
        //
        var row = rows.newRow();
        row.appendChild(bankAccountLabel.rightAlign());
        row.appendChild(bankAccountField?.getComponent());
        row.appendChild(bpartnerLabel.rightAlign());
        row.appendChild(bpartnerSearch?.getComponent());
        //  Payment Amount
        row = rows.newRow();
        row.appendChild(amtFromLabel.rightAlign());
        row.appendChild(amtFromField.getComponent());
        row.appendChild(amtToLabel.rightAlign());
        row.appendChild(amtToField.getComponent());
        //  Payment Date
        row = rows.newRow();
        row.appendChild(dateFromLabel.rightAlign());
        row.appendChild(dateFromField.getComponent());
        row.appendChild(dateToLabel.rightAlign());
        row.appendChild(dateToField.getComponent());
        //  Match Mode and Refresh
        row = rows.newRow();
        row.appendChild(matchModeLabel.rightAlign());
        row.appendChild(matchMode);
        row.appendChild(searchLabel.rightAlign());
        row.appendChild(searchButton);
        //
        var south = new South();
        south.setStyle("border: none");
        south.appendChild(southPanel);
        southPanel.appendChild(actionPanel);

        actionPanel.appendChild(actionLayout);
        rows = actionLayout.newRows();
        row = rows.newRow();
        row.appendChild(simulateMatchButton);
        row.appendChild(new Separator());
        row.appendChild(confirmPanel);

        var center = new Center();
        center.appendChild(centerPanel);
        //
        importedPaymentPanel = new Panel();

        var east = new Panel();
        east.appendChild(currentPaymentLabel);
        east.appendChild(currentPaymentTable);
        east.setWidth("70%");
        centerPaymentLayout.appendEast(east);
        centerPaymentLayout.setWidth("100%");
        var paymentTableCenter = new Center();

        var paymentTablePanel = new Panel();
        paymentTableCenter.appendChild(paymentTablePanel);
        paymentTablePanel.appendChild(importedPaymentLabel);
        paymentTablePanel.appendChild(importedPaymentTable);

        centerPaymentLayout.appendCenter(paymentTableCenter);

        var northCenter = new Panel();
        northCenter.setStyle("border: 1px solid #000; height:200px");
        northCenter.appendChild(centerPaymentLayout);
        //
        importedPaymentLayout.setWidth("100%");
        importedPaymentLayout.setHeight("100%");

        matchedPaymentPanel.setWidth("100%");
        matchedPaymentPanel.setHeight("100%");
        matchedPaymentPanel.appendChild(matchedPaymentLabel);
        matchedPaymentPanel.appendChild(matchedPaymentTable);

        centerPanel.appendChild(northCenter);
        centerPanel.appendChild(matchedPaymentPanel);

        matchedPaymentTable.setMultiSelection(true);

        mainLayout.appendChild(north);
        mainLayout.appendChild(center);
        mainLayout.appendChild(south);
    }

    /// <summary>Java <c>dynInit()</c>: creates the bank account (table dir) and bpartner (search) editors from their
    /// column lookups and clears the status bar.</summary>
    public void dynInit()
    {
        //  Currency
        var columnId = 4917;    //  C_BankStatement.C_BankAccount_ID
        var lookupCur = MLookupFactory.Get(Env.GetCtx(), getWindowNo(), 0, columnId, DisplayType.TableDir);
        bankAccountField = new WTableDirEditor("C_BankAccount_ID", true, false, true, lookupCur);
        bankAccountField.setMandatory(true);
        //  BPartner
        columnId = 3499;        //  C_Invoice.C_BPartner_ID
        var lookupBP = MLookupFactory.Get(Env.GetCtx(), getWindowNo(), 0, columnId, DisplayType.Search);
        bpartnerSearch = new WSearchEditor("C_BPartner_ID", true, false, true, lookupBP);
        //  Translation
        statusBar.setStatusLine("");
        statusBar.setStatusDB("");
    }

    /// <summary>Java <c>onEvent(Event e)</c>: Refresh runs the query, Process (simulate/unmatch) runs the match action,
    /// Cancel disposes, OK saves.</summary>
    public void onEvent(object? e)
    {
        Log.Config("");
        var target = e is ZkEvent zkEvent ? zkEvent.getTarget() : e;
        var id = target switch
        {
            ConfirmPanel panel => panel.getId(),
            Button button => button.getId() ?? button.getName(),
            string text => text,
            _ => null,
        };
        if (id == ConfirmPanel.A_REFRESH)
        {
            refresh();
        }
        else if (id == ConfirmPanel.A_PROCESS)
        {
            if (!IsHasSelection())
            {
                statusBar.setStatusLine(Msg.Translate(Env.GetCtx(), "BankStatementMatch.Matched") + ": " + ActionMatchUnMatch());
            }
            else
            {
                statusBar.setStatusLine(Msg.Translate(Env.GetCtx(), "BankStatementMatch.UnMatched") + ": "
                    + ActionUnMatchSelected(matchedPaymentTable));
            }

            loadMatchedPaymentsFromMatch();
            changeMessageButton();
        }
        else if (id == ConfirmPanel.A_CANCEL)
        {
            dispose();
        }
        else if (id == ConfirmPanel.A_OK)
        {
            saveData();
        }
    }

    /// <summary>Java <c>dispose()</c>: closes the form when it was opened from a bank statement, otherwise closes the
    /// active desktop window.</summary>
    public void dispose()
    {
        if (isFromStatement())
        {
            form.dispose();
        }
        else if (SessionManager.getAppDesktop() is IDesktop desktop)
        {
            _ = desktop.closeActiveWindow();
        }
    }

    /// <summary>Java <c>tableChanged(WTableModelEvent e)</c>: on a content change of the current/imported table applies
    /// the row to the match (paymentApplyForMatch / importedPaymentApplyForMatch); on the matched table selects the
    /// current/imported rows of the match (selectFromMatch) and updates the process button message.</summary>
    public void tableChanged(WTableModelEvent e)
    {
        var isUpdate = e.getType() == WTableModelEvent.CONTENTS_CHANGED;
        //  Not a table update
        if (!isUpdate)
        {
            return;
        }

        var isMatched = false;
        var row = e.getFirstRow();
        if (e.getSource() is not null && ReferenceEquals(e.getSource(), currentPaymentTable.getModel()))
        {
            var matchedRow = currentPaymentTable.getSelectedRow();
            if (matchedRow != row)
            {
                return;
            }

            if (matchedRow >= 0 && currentPaymentTable.getValueAt(matchedRow, 0) is IDColumn paymentIdColumn)
            {
                isMatched = PaymentApplyForMatch(paymentIdColumn.GetRecord_ID() ?? 0);
            }
        }
        else if (e.getSource() is not null && ReferenceEquals(e.getSource(), importedPaymentTable.getModel()))
        {
            var matchedRow = importedPaymentTable.getSelectedRow();
            if (matchedRow != row)
            {
                return;
            }

            if (matchedRow >= 0 && importedPaymentTable.getValueAt(matchedRow, 0) is IDColumn importedPaymentIdColumn)
            {
                isMatched = ImportedPaymentApplyForMatch(importedPaymentIdColumn.GetRecord_ID() ?? 0);
            }
        }
        else if (e.getSource() is not null && ReferenceEquals(e.getSource(), matchedPaymentTable.getModel()))
        {
            var matchedRow = matchedPaymentTable.getSelectedRow();
            if (matchedRow != row)
            {
                return;
            }

            if (matchedRow >= 0 && matchedPaymentTable.getValueAt(matchedRow, 0) is IDColumn matchedPaymentIdColumn)
            {
                SelectFromMatch(currentPaymentTable, importedPaymentTable, matchedPaymentIdColumn.GetRecord_ID() ?? 0);
                changeMessageButton();
            }
        }

        //  Validate screen
        if (isMatched)
        {
            loadMatchedPaymentsFromMatch();
        }
    }

    /// <summary>Java <c>valueChange(ValueChangeEvent e)</c>: logs the property name=value.</summary>
    public void valueChange(ValueChangeEvent e)
    {
        var name = e.getPropertyName();
        var value = e.getNewValue();
        Log.Config(name + "=" + value);
    }

    /// <summary>Java <c>saveData()</c>: saves the match in a transaction, sets the status line from the result and
    /// refreshes; closes the form when it was opened from a statement.</summary>
    public void saveData()
    {
        try
        {
            Trx.Run(trxName =>
            {
                statusBar.setStatusLine(SaveData(getWindowNo(), trxName));
            });
            //  If Ok
            refresh();
        }
        catch (Exception e)
        {
            FDialog.error(getWindowNo(), "Error", e.Message);
        }
        finally
        {
            if (isFromStatement())
            {
                dispose();
            }
        }
    }

    /// <summary>Java <c>run(String trxName)</c>: the status line is set to the controller saveData(windowNo, trxName)
    /// result (the body of the Java <c>TrxRunnable</c>).</summary>
    public void run(string? trxName)
    {
        statusBar.setStatusLine(SaveData(getWindowNo(), trxName));
    }

    /// <summary>Java <c>refresh()</c>: clears, reads the parameters, validates them and loads the three payment tables;
    /// on a validation error shows the translated message.</summary>
    private void refresh()
    {
        Clear();
        getParameters();
        var message = ValidateParameters();
        if (string.IsNullOrEmpty(message))
        {
            loadPayments();
            loadImportedPayments();
            loadMatchedPayments();
        }
        else
        {
            FDialog.warn(getWindowNo(), Msg.ParseTranslation(Env.GetCtx(), message), "ValidationError");
        }
    }

    /// <summary>Java <c>getParameters()</c>: reads the editors into the controller, changes the layout and clears the
    /// selection and the status line.</summary>
    private void getParameters()
    {
        SetBankAccountId(bankAccountField?.getValue() is { } accountValue ? Convert.ToInt32(accountValue) : 0);
        SetAmtFrom(amtFromField.getValue() is { } fromValue ? Convert.ToDecimal(fromValue) : null);
        SetAmtTo(amtToField.getValue() is { } toValue ? Convert.ToDecimal(toValue) : null);
        SetDateFrom(dateFromField.getValue() is DateTime fromDate ? fromDate : null);
        SetDateTo(dateToField.getValue() is DateTime toDate ? toDate : null);
        //  Get for matched
        SetMatchMode(matchMode.getSelectedIndex());
        //
        chageLayout();
        //
        SetHasSelection(false);
        statusBar.setStatusLine("");
    }

    /// <summary>Java <c>chageLayout()</c>: when opened from a statement the account is read-only and the to-date
    /// defaults to the statement date; updates the process button label.</summary>
    private void chageLayout()
    {
        //  Disable account
        if (isFromStatement())
        {
            bankAccountField?.setReadWrite(false);
            if (dateToField.getValue() is null)
            {
                dateToField.setValue(GetStatementDate());
            }
        }
        else
        {
            bankAccountField?.setReadWrite(true);
        }

        simulateMatchButton?.setLabel(GetButtonMatchMessage());
    }

    /// <summary>Java <c>loadPayments()</c>: loads the current payments from the controller.</summary>
    private void loadPayments()
    {
        fillPayments(GetPaymentData());
    }

    /// <summary>Java <c>fillPayments(Vector&lt;Vector&lt;Object&gt;&gt;)</c>: replaces the model and listener of the current
    /// payment table and configures its columns.</summary>
    private void fillPayments(List<List<object?>> data)
    {
        //  Remove previous listeners
        if (currentPaymentTable.getModel() is ListModelTable<object?> previous)
        {
            previous.removeTableModelListener(this);
        }

        //  Set Model
        var model = new ListModelTable<object?>(data);
        model.addTableModelListener(this);
        currentPaymentTable.setData(model, GetCurrentPaymentColumnNames());
        //
        ConfigureCurrentPaymentTable(currentPaymentTable);
    }

    /// <summary>Java <c>loadImportedPayments()</c>: loads the imported payments from the controller.</summary>
    private void loadImportedPayments()
    {
        fillImportedPayments(GetImportedPaymentData());
    }

    /// <summary>Java <c>fillImportedPayments(Vector&lt;Vector&lt;Object&gt;&gt;)</c>: replaces the model and listener of the
    /// imported payment table and configures its columns.</summary>
    private void fillImportedPayments(List<List<object?>> data)
    {
        //  Remove previous listeners
        if (importedPaymentTable.getModel() is ListModelTable<object?> previous)
        {
            previous.removeTableModelListener(this);
        }

        //  Set Model
        var model = new ListModelTable<object?>(data);
        model.addTableModelListener(this);
        importedPaymentTable.setData(model, GetImportedPaymentColumnNames());
        //
        ConfigureImportedPaymentTable(importedPaymentTable);
    }

    /// <summary>Java <c>loadMatchedPayments()</c>: clears the matched payments table.</summary>
    private void loadMatchedPayments()
    {
        fillMatchedPayments([]);
    }

    /// <summary>Java <c>loadMatchedPaymentsFromMatch()</c>: reloads the matched payments from the match result.</summary>
    private void loadMatchedPaymentsFromMatch()
    {
        var matchedPayments = GetMatchedPayments();
        fillMatchedPayments(matchedPayments);
    }

    /// <summary>Java <c>fillMatchedPayments(Vector&lt;Vector&lt;Object&gt;&gt;)</c>: replaces the model and listener of the
    /// matched payment table and configures its columns.</summary>
    private void fillMatchedPayments(List<List<object?>> data)
    {
        //  Remove previous listeners
        if (matchedPaymentTable.getModel() is ListModelTable<object?> previous)
        {
            previous.removeTableModelListener(this);
        }

        //  Set Model
        var model = new ListModelTable<object?>(data);
        model.addTableModelListener(this);
        matchedPaymentTable.setData(model, GetMatchedPaymentColumnNames());
        //
        ConfigureMatchedPaymentTable(matchedPaymentTable);
    }

    /// <summary>Java <c>changeMessageButton()</c>: whether any matched row is checked drives <c>hasSelection</c> and the
    /// process button label (match vs. unmatch).</summary>
    private void changeMessageButton()
    {
        var deleteAllocation = false;
        for (var row = 0; row < matchedPaymentTable.getRowCount(); row++)
        {
            if (matchedPaymentTable.getValueAt(row, 0) is IDColumn record && record.IsSelected())
            {
                deleteAllocation = true;
                break;
            }
        }

        SetHasSelection(deleteAllocation);
        //  change button
        simulateMatchButton?.setLabel(GetButtonMatchMessage(deleteAllocation));
    }

    /// <summary>Java <c>getForm()</c>: the custom form hosting the matching view.</summary>
    public ADForm getForm() => form;

    /// <inheritdoc />
    ADForm? IFormController.GetForm() => form;

    /// <summary>Java's anonymous <c>CustomForm</c>: its <c>setProcessInfo(ProcessInfo)</c> forwards to the controller
    /// (<c>setFromPO</c> + <c>setWindowNo</c>) and, when the process info presets a bank account, fills and locks the
    /// bank account field.</summary>
    private sealed class BankStatementForm : CustomForm
    {
        private readonly WBankStatementMatch owner;

        /// <summary>Creates the form for its owning matching view.</summary>
        public BankStatementForm(WBankStatementMatch owner) => this.owner = owner;

        /// <inheritdoc />
        public override void setProcessInfo(object? processInfo)
        {
            base.setProcessInfo(processInfo);
            if (processInfo is not ProcessInfo pi)
            {
                return;
            }

            owner.SetFromPO(pi);
            owner.setWindowNo(pi.GetWindowNo());
            if (owner.getBankAccountId() > 0 && owner.bankAccountField is not null)
            {
                owner.bankAccountField.setValue(owner.getBankAccountId());
                owner.bankAccountField.setReadWrite(false);
            }
        }
    }
}
