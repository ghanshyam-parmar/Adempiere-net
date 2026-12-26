using Component = org.adempiere.webui.component;
using Compiere.Model.Lookup;
using Compiere.Process;
using Compiere.Util;
using org.adempiere.webui.@event;
using org.adempiere.webui.editor;
using org.adempiere.webui.panel;

namespace org.adempiere.webui.apps.form;

/// <summary>Port of <c>org.adempiere.webui.apps.form.WAllocation</c> (671 J): the allocation form. Extends the ported
/// <see cref="Compiere.Apps.Forms.Allocation"/> model (payment/invoice selection, write-off, calculate, save); the ZK
/// layout build-up of zkInit is substituted by the port's Component stand-ins.</summary>
public class WAllocation : Compiere.Apps.Forms.Allocation, IFormController, WTableModelListener, ValueChangeListener
{
    /// <summary>Java CustomForm form (anonymous subclass whose setProcessInfo is delegated by <see cref="setProcessInfo"/>).</summary>
    private CustomForm? form;

    //	Widgets (Java field names; ZK layout only builds/places them)
    private Component.Label bpartnerLabel = new();
    private WSearchEditor? bpartnerSearch;
    private Component.WListbox invoiceTable = new();
    private Component.WListbox paymentTable = new();
    private Component.Label paymentLabel = new();
    private Component.Label invoiceLabel = new();
    private Component.Label chargeLabel = new();
    private WTableDirEditor? chargePick;
    private Component.Label orgWriteLabel = new();
    private WTableDirEditor? orgWritePick;
    private Component.Label paymentInfo = new();
    private Component.Label invoiceInfo = new();
    private Component.Label differenceLabel = new();
    private Component.Textbox differenceField = new();
    private Component.Label descriptionLabel = new();
    private Component.Textbox descriptionField = new();
    private Component.Label currencyLabel = new();
    private WTableDirEditor? currencyPick;
    private Component.Checkbox multiCurrency = new();
    private Component.Label allocCurrencyLabel = new();
    private StatusBarPanel statusBar = new();
    private Component.Label dateLabel = new();
    private WDateEditor dateField = new();
    private Component.Checkbox autoWriteOff = new();
    private Component.Label organizationLabel = new();
    private WTableDirEditor? organizationPick;
    private Component.Label apartLabel = new();
    private WTableDirEditor? aparPick;
    private Component.ConfirmPanel? confirmPanel;

    /// <summary>Java boolean m_isCalculating: guards the write-off re-entrancy of tableChanged.</summary>
    private bool m_isCalculating;

    /// <summary>Java anonymous CustomForm subclass: setProcessInfo is forwarded to the WAllocation form logic.</summary>
    private sealed class AllocationContainer : CustomForm
    {
        private readonly WAllocation owner;

        public AllocationContainer(WAllocation owner) => this.owner = owner;

        /// <inheritdoc />
        public override void setProcessInfo(object? processInfo)
        {
            base.setProcessInfo(processInfo);
            owner.setProcessInfo(processInfo);
        }
    }

    /// <summary>Java <c>WAllocation()</c>: sets the window number, runs the base init and the form's dynInit + zkInit.</summary>
    public WAllocation()
    {
        SetWindowNo(GetWindowNo());
        try
        {
            DynInit();
            dynInit();
            zkInit();
        }
        catch (Exception e)
        {
            log.Severe(e.Message);
        }
    }

    /// <summary>Java <c>setProcessInfo(ProcessInfo pi)</c>: sets the from-PO state (setFromPO), pre-selects the partner,
    /// currency and organisation, then either loads the partner (from parent) or calculates the totals.</summary>
    public void setProcessInfo(object? pi)
    {
        SetFromPO(pi as ProcessInfo);
        if (BPartnerId > 0)
        {
            bpartnerSearch?.setValue(BPartnerId);
        }

        if (CurrencyId > 0)
        {
            currencyPick?.setValue(CurrencyId);
        }

        if (OrgId > 0)
        {
            organizationPick?.setValue(OrgId);
        }

        if (IsFromParent())
        {
            bpartnerSearch?.setReadWrite(false);
            loadBPartner();
            SetDefaultRecord(paymentTable, invoiceTable);
        }
        else
        {
            calculate();
        }
    }

    /// <summary>Java <c>dynInit()</c>: creates the currency, organisation, partner, charge, org-write and APAR editors
    /// from their column lookups, sets the current values and the login-date default, and registers the value-change
    /// listeners.</summary>
    public void dynInit()
    {
        //  Currency
        var lookupCur = MLookupFactory.Get(Env.GetCtx(), GetWindowNo(), 0, 3505, DisplayType.TableDir);
        currencyPick = new WTableDirEditor("C_Currency_ID", true, false, true, lookupCur);
        currencyPick.setValue(CurrencyId);
        currencyPick.addValueChangeListener(this);

        // Organization filter selection
        var lookupOrg = MLookupFactory.Get(Env.GetCtx(), GetWindowNo(), 0, 839, DisplayType.TableDir);
        organizationPick = new WTableDirEditor("AD_Org_ID", true, false, true, lookupOrg);
        organizationPick.setValue(OrgId);
        organizationPick.addValueChangeListener(this);

        //  BPartner
        var lookupBP = MLookupFactory.Get(Env.GetCtx(), GetWindowNo(), 0, 3499, DisplayType.Search);
        bpartnerSearch = new WSearchEditor("C_BPartner_ID", true, false, true, lookupBP);
        bpartnerSearch.addValueChangeListener(this);

        //  Translation
        statusBar.setStatusLine(Msg.GetMsg(Env.GetCtx(), "AllocateStatus"));
        statusBar.setStatusDB("");

        //  Date set to Login Date
        dateField.setValue(Env.GetContextAsDate(Env.GetCtx(), "#Date"));
        dateField.addValueChangeListener(this);

        var lookupCharge = MLookupFactory.Get(Env.GetCtx(), GetWindowNo(), 0, 61804, DisplayType.TableDir);
        chargePick = new WTableDirEditor("C_Charge_ID", true, false, true, lookupCharge);
        chargePick.setValue(ChargeId);
        chargePick.addValueChangeListener(this);

        // Organization set on allocation
        var lookupOrgWrite = MLookupFactory.Get(Env.GetCtx(), GetWindowNo(), 0, 3863, DisplayType.TableDir);
        orgWritePick = new WTableDirEditor("AD_OrgTrx_ID", false, false, true, lookupOrgWrite);
        orgWritePick.addValueChangeListener(this);

        //	APAR
        var lookupAPAR = MLookupFactory.Get(Env.GetCtx(), GetWindowNo(), 0, 14082, DisplayType.List);
        aparPick = new WTableDirEditor("APAR", true, false, true, lookupAPAR);
        aparPick.setValue(APAR_A);
        aparPick.addValueChangeListener(this);
    }

    /// <summary>Java <c>zkInit()</c>: creates the confirm panel and sets the label texts and checkbox states (the ZK
    /// borderlayout/grid placement is not ported).</summary>
    private void zkInit()
    {
        confirmPanel = new Component.ConfirmPanel(true);
        form = new AllocationContainer(this);

        dateLabel.setText(Msg.GetMsg(Env.GetCtx(), "Date"));
        autoWriteOff.setSelected(false);
        autoWriteOff.setText(Msg.GetMsg(Env.GetCtx(), "AutoWriteOff", true));
        autoWriteOff.setTooltiptext(Msg.GetMsg(Env.GetCtx(), "AutoWriteOff", false));
        bpartnerLabel.setText(Msg.Translate(Env.GetCtx(), "C_BPartner_ID"));
        paymentLabel.setText(" " + Msg.Translate(Env.GetCtx(), "C_Payment_ID"));
        invoiceLabel.setText(" " + Msg.Translate(Env.GetCtx(), "C_Invoice_ID"));
        invoiceInfo.setText(".");
        paymentInfo.setText(".");
        chargeLabel.setText(" " + Msg.Translate(Env.GetCtx(), "C_Charge_ID"));
        orgWriteLabel.setText(" " + Msg.Translate(Env.GetCtx(), "AD_Org_ID"));
        differenceLabel.setText(Msg.GetMsg(Env.GetCtx(), "Difference"));
        differenceField.setText("0");
        descriptionLabel.setText(Msg.GetMsg(Env.GetCtx(), "Description"));
        currencyLabel.setText(Msg.Translate(Env.GetCtx(), "C_Currency_ID"));
        multiCurrency.setText(Msg.GetMsg(Env.GetCtx(), "MultiCurrency"));
        multiCurrency.setSelected(IsDefaultMultiCurrency());
        multiCurrency.addActionListener(this);
        allocCurrencyLabel.setText(".");
        organizationLabel.setText(Msg.Translate(Env.GetCtx(), "AD_Org_ID"));
        apartLabel.setText(Msg.Translate(Env.GetCtx(), "APAR"));
        paymentTable.setMultiSelection(true);
        invoiceTable.setMultiSelection(true);
        confirmPanel.addActionListener("onClick", this);
    }

    /// <summary>Java <c>onEvent(Event e)</c>: the multi-currency checkbox reloads the partner data, the Cancel action
    /// disposes the form and the OK action saves the allocation. The ZK Event target is substituted by the event
    /// argument (the checkbox itself, or the confirm-panel action id string "Ok"/"Cancel").</summary>
    public void onEvent(object? e)
    {
        log.Config("");
        if (ReferenceEquals(e, multiCurrency))
        {
            loadBPartner();
        }
        //	Allocate
        else if (e is string action && action == Component.ConfirmPanel.A_CANCEL)
        {
            dispose();
        }
        else if (e is string action2 && action2 == Component.ConfirmPanel.A_OK)
        {
            confirmPanel?.getOKButton()?.setEnabled(false);
            Description = descriptionField.getText();
            saveData();
        }
    }

    /// <summary>Java <c>dispose()</c>: from a parent record the form is disposed, otherwise the active desktop window is
    /// closed.</summary>
    public void dispose()
    {
        if (IsFromParent())
        {
            form?.dispose();
        }
        else
        {
            if (org.adempiere.webui.session.SessionManager.getAppDesktop()
                is org.adempiere.webui.desktop.IDesktop desktop)
            {
                _ = desktop.closeActiveWindow();
            }
        }
    }

    /// <summary>Java <c>tableChanged(WTableModelEvent e)</c>: a non-update event recalculates the totals; an update runs
    /// the write-off for the changed cell (unless already calculating) and recalculates.</summary>
    public void tableChanged(WTableModelEvent e)
    {
        var isUpdate = e.getType() == WTableModelEvent.CONTENTS_CHANGED;
        //  Not a table update
        if (!isUpdate)
        {
            calculate();
            return;
        }

        // The writeoff() function causes additional tableChanged events which can be ignored.
        if (m_isCalculating)
        {
            return;
        }

        m_isCalculating = true;

        var row = e.getFirstRow();
        var col = e.getColumn();
        var isInvoice = ReferenceEquals(e.getSource(), invoiceTable.getModel());
        var isAutoWriteOff = autoWriteOff.isSelected();
        var msg = WriteOff(row, col, isInvoice, paymentTable, invoiceTable, isAutoWriteOff);
        if (!string.IsNullOrEmpty(msg))
        {
            org.adempiere.webui.window.FDialog.warn(GetWindowNo(), "AllocationWriteOffWarn");
        }

        calculate();

        m_isCalculating = false;
    }

    /// <summary>Java <c>valueChange(ValueChangeEvent e)</c>: organisation, business partner, charge, org-write, currency,
    /// date (multi-currency) and APAR changes update the form state and reload or re-enable as needed.</summary>
    public void valueChange(ValueChangeEvent e)
    {
        var name = e.getPropertyName() ?? string.Empty;
        var value = e.getNewValue();
        log.Config(name + "=" + value);

        // Organization
        if (name == "AD_Org_ID")
        {
            if (value == null)
            {
                SetAD_Org_ID(0);
            }
            else
            {
                SetAD_Org_ID(Convert.ToInt32(value));
            }

            loadBPartner();
        }

        //  BPartner
        if (name == "C_BPartner_ID")
        {
            if (value == null)
            {
                BPartnerId = 0;
                bpartnerSearch?.setValue(null);
            }
            else
            {
                BPartnerId = Convert.ToInt32(value);
                bpartnerSearch?.setValue(BPartnerId);
            }

            CheckBPartner();
            loadBPartner();
        }
        else if (name == "C_Charge_ID")
        {
            ChargeId = value == null ? 0 : Convert.ToInt32(value);
            setAllocateButton();
        }
        //	For Org
        else if (name == "AD_OrgTrx_ID")
        {
            OrgWriteId = value == null ? 0 : Convert.ToInt32(value);
        }

        //	Currency
        else if (name == "C_Currency_ID")
        {
            CurrencyId = value == null ? 0 : Convert.ToInt32(value);
            loadBPartner();
        }
        //	Date for Multi-Currency
        else if (name == "Date" && multiCurrency.isSelected())
        {
            loadBPartner();
        }
        else if (name == "APAR")
        {
            Apar = value == null || value.ToString()!.Length == 0 ? APAR_A : value.ToString();
            loadBPartner();
        }
    }

    /// <summary>Java private <c>setAllocateButton()</c>: the OK button is enabled when the difference is zero XOR a
    /// charge is set; a zero difference clears the charge selection.</summary>
    private void setAllocateButton()
    {
        confirmPanel?.getOKButton()?.setEnabled((TotalDiff == 0m) ^ (ChargeId > 0));

        if (TotalDiff == 0m)
        {
            chargePick?.setValue(null);
            ChargeId = 0;
        }
    }

    /// <summary>Java private <c>loadBPartner()</c>: loads the partner's payment and invoice rows into the two listboxes
    /// (column names and classes per multi-currency), re-creates their list heads, applies the multi-currency index
    /// change and calculates the totals.</summary>
    private void loadBPartner()
    {
        var isMultiCurrency = multiCurrency.isSelected();

        var data = GetPaymentData(isMultiCurrency, dateField.getValue(), paymentTable);
        var columnNames = GetPaymentColumnNames(isMultiCurrency);
        paymentTable.clear();
        var modelP = new Component.ListModelTable<object?>();
        modelP.setNoColumns(columnNames.Count);
        modelP.setNoRows(data.Count);
        for (var row = 0; row < data.Count; row++)
        {
            var line = data[row];
            for (var col = 0; col < line.Count && col < columnNames.Count; col++)
            {
                modelP.setDataAt(line[col], row, col);
            }
        }

        modelP.addTableModelListener(this);
        paymentTable.setData(modelP, columnNames);
        SetPaymentColumnClass(paymentTable, isMultiCurrency);
        paymentTable.recreateListHead();

        data = GetInvoiceData(isMultiCurrency, dateField.getValue(), invoiceTable);
        columnNames = GetInvoiceColumnNames(isMultiCurrency);
        invoiceTable.clear();
        var modelI = new Component.ListModelTable<object?>();
        modelI.setNoColumns(columnNames.Count);
        modelI.setNoRows(data.Count);
        for (var row = 0; row < data.Count; row++)
        {
            var line = data[row];
            for (var col = 0; col < line.Count && col < columnNames.Count; col++)
            {
                modelI.setDataAt(line[col], row, col);
            }
        }

        modelI.addTableModelListener(this);
        invoiceTable.setData(modelI, columnNames);
        SetInvoiceColumnClass(invoiceTable, isMultiCurrency);
        invoiceTable.recreateListHead();

        ChangeIndexForTables(isMultiCurrency);

        //  Calculate Totals
        calculate();
    }

    /// <summary>Java <c>calculate()</c>: recalculates the payment and invoice info lines, the allocation date, the
    /// allocation currency, the difference field and the OK button state.</summary>
    public void calculate()
    {
        AllocDate = null;

        paymentInfo.setText(CalculatePayment(paymentTable, multiCurrency.isSelected()));
        invoiceInfo.setText(CalculateInvoice(invoiceTable, multiCurrency.isSelected()));

        //	Set AllocationDate
        if (AllocDate is not null)
        {
            dateField.setValue(AllocDate);
        }

        //  Set Allocation Currency
        allocCurrencyLabel.setText(currencyPick?.getDisplay());
        //  Difference
        TotalDiff = TotalPay - TotalInv;
        differenceField.setText(Format.Format(TotalDiff));

        setAllocateButton();
    }

    /// <summary>Java <c>saveData()</c>: writes the allocation through the base saveData in a transaction, sets the
    /// status line to the message, reloads the partner data and re-enables the OK button; errors are shown in an error
    /// dialog.</summary>
    public void saveData()
    {
        SetAD_Org_ID();
        try
        {
            Trx.Run((string trxName) =>
            {
                statusBar.setStatusLine(SaveData(GetWindowNo(), dateField.getValue(), paymentTable, invoiceTable,
                    trxName));
            });
            //	If is Ok
            loadBPartner();
        }
        catch (Exception e)
        {
            org.adempiere.webui.window.FDialog.error(GetWindowNo(), "Error", e.Message);
        }
        finally
        {
            confirmPanel?.getOKButton()?.setEnabled(true);
        }
    }

    /// <summary>Java <c>getForm()</c>: the container form.</summary>
    public ADForm? getForm() => form;

    /// <summary>IFormController (the port interface uses the PascalCase <c>GetForm</c>): the container form.</summary>
    public ADForm? GetForm() => form;
}
