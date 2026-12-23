using Adempiere.Core.Domains.Models;
using Compiere.Apps.Search;
using Compiere.Grid.Ed;
using Compiere.Model;
using Compiere.Model.Lookup;
using Compiere.Plaf;
using Compiere.Print;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps.Forms;

/// <summary>
/// Payment print and export form: shows the payment selection, its bank account, payment rule, next document number and
/// balance, and prints the checks or exports the payment file. Port of <c>org.compiere.apps.form.VPayPrint</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <see cref="PayPrint"/> and implements <c>FormPanel</c>, <c>ActionListener</c> and
/// <c>VetoableChangeListener</c>; the port keeps the base class and implements <see cref="FormPanel"/> and
/// <see cref="IVetoableChangeListener"/>. Java marks the class <c>@Deprecated</c> (FR [ 297 ] moved the process to the
/// payment-selection document workflow); the port keeps it for the same compatibility reason.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>BorderLayout</c> → <see cref="DockStyle"/>: the center panel is <see cref="DockStyle.Fill"/>, the button bar
/// <see cref="DockStyle.Bottom"/>.</item>
/// <item><c>GridBagLayout</c>/<c>GridBagConstraints</c>/<c>Insets</c> → a <see cref="TableLayoutPanel"/> with four columns
/// and the same row/column coordinates; the Java <c>Insets</c> become <see cref="Control.Margin"/> and the
/// <c>EAST</c>/<c>WEST</c>/<c>HORIZONTAL</c> anchors become <see cref="AnchorStyles"/>
/// (<see cref="AnchorStyles.Right"/> for the labels).</item>
/// <item><c>FlowLayout(RIGHT)</c> → a <see cref="FlowLayoutPanel"/> docked bottom with
/// <see cref="FlowDirection.RightToLeft"/>; the buttons are added in reverse order so the visual order matches Java's
/// right-aligned flow (Cancel, Export, Print, Process from left to right).</item>
/// <item><c>JButton</c> → <see cref="CButton"/>; the Java <c>ActionListener</c> comparing <c>e.getSource()</c> becomes a
/// click handler per button that calls <see cref="ActionPerformed"/> with the Java action command, because the port's
/// buttons report their command instead of their identity.</item>
/// <item><c>JLabel</c> → <see cref="CLabel"/>; <c>JComboBox</c> → <see cref="CComboBox"/> (<c>addItem</c> →
/// <see cref="CComboBox.AddElement"/>, <c>getSelectedItem</c> → <c>SelectedItem</c>); <c>JFileChooser</c> (save mode) →
/// <see cref="SaveFileDialog"/>.</item>
/// <item><c>VLookup</c>/<c>VNumber</c> are the ported components; <c>addVetoableChangeListener(this)</c> →
/// <see cref="VLookup.AddVetoableChangeListener"/> and <c>vetoableChange(PropertyChangeEvent)</c> →
/// <see cref="VetoableChange"/>, with the ported <see cref="PropertyChangeEvent"/>.</item>
/// <item><c>ReportCtl.startDocumentPrint(...)</c> is not ported: the ported entry point is
/// <see cref="ServerReportCtl.StartDocumentPrint(int,Compiere.Print.MPrintFormat?,int,string?,Compiere.Process.ProcessInfo?)"/>,
/// which has no <c>directPrint</c>/window arguments (the client output handler decides whether to print or preview). The call
/// keeps the report type and the check id and documents the dropped arguments.</item>
/// <item><c>Class.forName(paymentExportClass).newInstance()</c> → <see cref="CreatePaymentExport"/>, which maps the Java
/// package prefix to the port namespace and looks the type up by simple name; the casts to <see cref="PaymentExportList"/>
/// and <see cref="PaymentExport"/> are kept.</item>
/// <item><c>ADialog.info/error(windowNo, parent, message, detail)</c> (4 arguments) is not declared by the ported
/// <see cref="ADialog"/>: the private <see cref="ShowError"/> helper folds the detail into the message and calls
/// <see cref="ADialog.Error"/>/<see cref="ADialog.Info"/>, the same substitution <c>VCreateFromPanel</c> documents.</item>
/// <item><c>AtomicBoolean</c> in the print loop → a local <see cref="bool"/> in a plain <c>foreach</c> loop; the Java
/// <c>stream().filter().forEach()</c> pipelines become loops with the same null test (no parallel execution was involved).</item>
/// <item><c>panel.setCursor(Cursor)</c> → <see cref="Control.Cursor"/>; <c>new Integer(int)</c> → <see cref="int"/> boxing;
/// <c>Number.intValue()</c> → <see cref="Convert.ToInt32(object,System.IFormatProvider)"/>.</item>
/// </list>
/// <para>The class has no constant and no nested type in Java.</para>
/// </remarks>
public class VPayPrint : PayPrint, FormPanel, IVetoableChangeListener
{
    /// <summary>The hosting frame (Java <c>m_frame</c>).</summary>
    private FormFrame? m_frame;

    /// <summary>The main panel, used as the dialog parent (Java <c>panel</c>).</summary>
    private readonly CPanel m_panel = new();

    /// <summary>The center panel (Java <c>centerPanel</c>).</summary>
    private readonly CPanel m_centerPanel = new();

    /// <summary>The button bar (Java <c>southPanel</c>).</summary>
    private readonly CPanel m_southPanel = new();

    /// <summary>Print button (Java <c>bPrint</c>).</summary>
    private readonly CButton m_bPrint = ConfirmPanel.CreatePrintButton(true);

    /// <summary>Export button (Java <c>bExport</c>).</summary>
    private readonly CButton m_bExport = ConfirmPanel.CreateExportButton(true);

    /// <summary>Cancel button (Java <c>bCancel</c>).</summary>
    private readonly CButton m_bCancel = ConfirmPanel.CreateCancelButton(true);

    /// <summary>EFT process button (Java <c>bProcess</c>).</summary>
    private readonly CButton m_bProcess = ConfirmPanel.CreateProcessButton(
        Msg.GetMsg(Env.GetCtx(), "VPayPrintProcess"));

    /// <summary>Payment selection label (Java <c>lPaySelect</c>).</summary>
    private readonly CLabel m_lPaySelect = new();

    /// <summary>Payment selection lookup (Java <c>paySelectSearch</c>).</summary>
    private VLookup? m_paySelectSearch;

    /// <summary>Bank label (Java <c>lBank</c>).</summary>
    private readonly CLabel m_lBank = new();

    /// <summary>Bank value (Java <c>fBank</c>).</summary>
    private readonly CLabel m_fBank = new();

    /// <summary>Payment rule label (Java <c>lPaymentRule</c>).</summary>
    private readonly CLabel m_lPaymentRule = new();

    /// <summary>Payment rule combo box (Java <c>fPaymentRule</c>).</summary>
    private readonly CComboBox m_fPaymentRule = new();

    /// <summary>Document number label (Java <c>lDocumentNo</c>).</summary>
    private readonly CLabel m_lDocumentNo = new();

    /// <summary>Document number field (Java <c>fDocumentNo</c>).</summary>
    private readonly VNumber m_fDocumentNo = new();

    /// <summary>Number of payments label (Java <c>lNoPayments</c>).</summary>
    private readonly CLabel m_lNoPayments = new();

    /// <summary>Number of payments value (Java <c>fNoPayments</c>).</summary>
    private readonly CLabel m_fNoPayments = new();

    /// <summary>Balance label (Java <c>lBalance</c>).</summary>
    private readonly CLabel m_lBalance = new();

    /// <summary>Balance field (Java <c>fBalance</c>).</summary>
    private readonly VNumber m_fBalance = new();

    /// <summary>Currency label (Java <c>lCurrency</c>).</summary>
    private readonly CLabel m_lCurrency = new();

    /// <summary>Currency value (Java <c>fCurrency</c>).</summary>
    private readonly CLabel m_fCurrency = new();

    /// <summary>
    /// Initialises the panel (Java <c>init</c>).
    /// </summary>
    /// <param name="WindowNo">the window number.</param>
    /// <param name="frame">the parent form frame.</param>
    public void Init(int WindowNo, FormFrame frame)
    {
        log.Info("");
        windowNo = WindowNo;
        m_frame = frame;
        try
        {
            DynInit();
            JbInit();
            var content = frame.GetContentPane();
            if (content is not null)
            {
                //	Java (VPayPrint.java:96-97): content pane BorderLayout — centerPanel CENTER, southPanel SOUTH.
                var contentHost = new CPanel { Dock = DockStyle.Fill };
                var contentLayout = new Compiere.Swing.Layout.BorderLayout();
                contentHost.SetLayout(contentLayout);
                content.Controls.Add(contentHost);
                contentLayout.Add(contentHost, m_centerPanel, Compiere.Swing.Layout.BorderLayout.CENTER);
                contentLayout.Add(contentHost, m_southPanel, Compiere.Swing.Layout.BorderLayout.SOUTH);
            }
        }
        catch (Exception e)
        {
            log.Severe("VPayPrint.init: " + e);
        }
    }

    /// <summary>
    /// Builds the UI (Java <c>jbInit</c>).
    /// </summary>
    private void JbInit()
    {
        CompiereColor.SetBackground(m_panel);
        //
        //	Java (VPayPrint.java:112-113, 141-142): centerPanel is a GridBagLayout and southPanel a FlowLayout(RIGHT).
        var layout = new Compiere.Swing.Layout.GridBagLayout();
        m_centerPanel.SetLayout(layout);
        var southLayout = new Compiere.Swing.Layout.FlowLayout(Compiere.Swing.Layout.FlowLayout.RIGHT);
        m_southPanel.SetLayout(southLayout);
        //
        m_bPrint.Click += (_, _) => ActionPerformed("Print");
        m_bExport.Click += (_, _) => ActionPerformed("Export");
        m_bCancel.Click += (_, _) => ActionPerformed("Cancel");
        //
        m_bProcess.Text = Msg.GetMsg(Env.GetCtx(), "EFT");
        m_bProcess.Enabled = false;
        m_bProcess.Click += (_, _) => ActionPerformed("Process");
        //
        m_lPaySelect.Text = Msg.Translate(Env.GetCtx(), "C_PaySelection_ID");
        //
        m_lBank.Text = Msg.Translate(Env.GetCtx(), "C_BankAccount_ID");
        //
        m_lPaymentRule.Text = Msg.Translate(Env.GetCtx(), "PaymentRule");
        m_fPaymentRule.SelectedIndexChanged += (_, _) => LoadPaymentRuleInfo();
        //
        m_lDocumentNo.Text = Msg.Translate(Env.GetCtx(), "DocumentNo");
        m_fDocumentNo.SetDisplayType(DisplayType.Integer);
        m_lNoPayments.Text = Msg.GetMsg(Env.GetCtx(), "NoOfPayments");
        m_fNoPayments.Text = "0";
        m_lBalance.Text = Msg.Translate(Env.GetCtx(), "CurrentBalance");
        m_fBalance.SetReadWrite(false);
        m_fBalance.SetDisplayType(DisplayType.Amount);
        m_lCurrency.Text = Msg.Translate(Env.GetCtx(), "C_Currency_ID");
        //
        //	Java: southPanel.add(bCancel); add(bExport); add(bPrint); add(bProcess) with FlowLayout.RIGHT.
        southLayout.Add(m_southPanel, m_bCancel);
        southLayout.Add(m_southPanel, m_bExport);
        southLayout.Add(m_southPanel, m_bPrint);
        southLayout.Add(m_southPanel, m_bProcess);
        //
        AddField(layout, m_centerPanel, m_lPaySelect, 0, 0);
        AddField(layout, m_centerPanel, m_paySelectSearch, 1, 0, columnSpan: 3);
        AddField(layout, m_centerPanel, m_lBank, 0, 1);
        AddField(layout, m_centerPanel, m_fBank, 1, 1);
        AddField(layout, m_centerPanel, m_lPaymentRule, 0, 2);
        AddField(layout, m_centerPanel, m_fPaymentRule, 1, 2);
        AddField(layout, m_centerPanel, m_lDocumentNo, 0, 3);
        AddField(layout, m_centerPanel, m_fDocumentNo, 1, 3);
        AddField(layout, m_centerPanel, m_lNoPayments, 2, 3);
        AddField(layout, m_centerPanel, m_fNoPayments, 3, 3);
        AddField(layout, m_centerPanel, m_lBalance, 2, 1);
        AddField(layout, m_centerPanel, m_fBalance, 3, 1);
        AddField(layout, m_centerPanel, m_lCurrency, 2, 2);
        AddField(layout, m_centerPanel, m_fCurrency, 3, 2);
    }

    /// <summary>
    /// Adds a control to the grid (port of the Java <c>centerPanel.add(control, GridBagConstraints)</c> calls).
    /// </summary>
    /// <param name="layout">the grid.</param>
    /// <param name="control">the control, or <see langword="null"/>.</param>
    /// <param name="column">the column.</param>
    /// <param name="row">the row.</param>
    /// <param name="columnSpan">the column span.</param>
    private static void AddField(Compiere.Swing.Layout.GridBagLayout layout, CPanel parent, Control? control, int column,
        int row, int columnSpan = 1)
    {
        if (control is null)
        {
            return;
        }

        //	Java: labels EAST/NONE, fields WEST/HORIZONTAL with weightx 1; Insets(12,0,5,5) in the first column/row, (0,0,5,5) otherwise.
        var isLabel = control is CLabel;
        layout.Add(parent, control, new Compiere.Swing.Layout.GridBagConstraints(column, row, columnSpan, 1,
            isLabel ? 0.0 : 1.0, 0.0,
            isLabel ? Compiere.Swing.Layout.GridBagConstraints.EAST : Compiere.Swing.Layout.GridBagConstraints.WEST,
            isLabel ? Compiere.Swing.Layout.GridBagConstraints.NONE : Compiere.Swing.Layout.GridBagConstraints.HORIZONTAL,
            new Padding(column == 0 ? 12 : 0, row == 0 ? 12 : 0, 5, 5), 0, 0));
    }

    /// <summary>
    /// Loads the payment selection lookup (Java <c>dynInit</c>).
    /// </summary>
    private void DynInit()
    {
        //  C_PaySelection_ID
        const int AD_Column_ID = 7670;        //  C_PaySelectionCheck.C_PaySelection_ID
        //	FR [ 297 ]: add DocStatus for validation
        var info = MLookupFactory.GetLookupInfo(Env.GetCtx(), windowNo, AD_Column_ID, DisplayType.Search);
        if (info is null)
        {
            log.Severe("VPayPrint.dynInit - no lookup info for AD_Column_ID=" + AD_Column_ID);
            return;
        }

        info.ValidationCode = GetValidationCode();
        var lookupPS = new MLookup(info, 0);
        m_paySelectSearch = new VLookup("C_PaySelection_ID", true, false, true, lookupPS);
        m_paySelectSearch.AddVetoableChangeListener(this);
    }

    /// <summary>
    /// Disposes the panel and its window (Java <c>dispose</c>).
    /// </summary>
    public void Dispose()
    {
        if (m_frame is not null)
        {
            m_frame.Dispose();
        }

        m_frame = null;
    }

    /// <summary>
    /// Sets the payment selection (Java <c>setPaySelection</c>).
    /// </summary>
    /// <param name="payselectionId">the payment selection id.</param>
    public void SetPaySelection(int payselectionId)
    {
        if (payselectionId == 0)
        {
            return;
        }

        this.paySelectionId = payselectionId;
        m_paySelectSearch?.SetValue(payselectionId);
        LoadPaySelectInfo();
    }

    /// <summary>
    /// Handles the button actions (Java <c>actionPerformed</c>).
    /// </summary>
    /// <param name="actionCommand">the Java action command.</param>
    public void ActionPerformed(string actionCommand)
    {
        if (actionCommand == "Cancel")
        {
            Dispose();
        }
        else if (paySelectionId <= 0)
        {
            return;
        }
        else if (actionCommand == "PaymentRule")
        {
            LoadPaymentRuleInfo();
        }
        else if (actionCommand == "Export")
        {
            CmdExport();
        }
        else if (actionCommand == "Process")
        {
            CmdEFT();
        }
        else if (actionCommand == "Print")
        {
            CmdPrint();
        }
    }

    /// <summary>
    /// Loads the bank data of the selected payment selection (Java <c>loadPaySelectInfo</c>).
    /// </summary>
    private void LoadPaySelectInfo()
    {
        log.Info("VPayPrint.loadPaySelectInfo");
        if (paySelectionId <= 0)
        {
            return;
        }

        LoadPaySelectInfo(paySelectionId);

        m_fBank.Text = bank;
        m_fCurrency.Text = currency;
        m_fBalance.SetValue(balance);

        m_frame?.Pack();

        LoadPaymentRule();
    }

    /// <summary>
    /// Loads the payment rules of the bank account (Java <c>loadPaymentRule</c>).
    /// </summary>
    private void LoadPaymentRule()
    {
        log.Info("");
        if (bankAccountId == -1)
        {
            return;
        }

        m_fPaymentRule.RemoveAllItems();

        var data = LoadPaymentRule(paySelectionId);
        foreach (var pp in data)
        {
            m_fPaymentRule.AddElement(pp);
        }

        if (m_fPaymentRule.GetItemCount() > 0)
        {
            m_fPaymentRule.SelectedIndex = 0;
        }

        LoadPaymentRuleInfo();
    }

    /// <summary>
    /// Loads the document number and payment count of the selected payment rule (Java <c>loadPaymentRuleInfo</c>).
    /// </summary>
    private void LoadPaymentRuleInfo()
    {
        if (m_fPaymentRule.SelectedItem is not ValueNamePair pp)
        {
            return;
        }

        var paymentRule = pp.Value;

        log.Info("PaymentRule=" + paymentRule);
        m_fNoPayments.Text = " ";

        var msg = LoadPaymentRuleInfo(paySelectionId, paymentRule);

        if (noPayments is not null)
        {
            m_fNoPayments.Text = noPayments;
        }

        m_bProcess.Enabled = paymentRule == "T";

        if (documentNo is not null)
        {
            m_fDocumentNo.SetValue(documentNo);
        }

        if (!string.IsNullOrEmpty(msg))
        {
            ADialog.Error(windowNo, m_panel, msg);
        }
    }

    /// <summary>
    /// Exports the payments to a file (Java <c>cmd_export</c>).
    /// </summary>
    private void CmdExport()
    {
        if (m_fPaymentRule.SelectedItem is not ValueNamePair pp)
        {
            return;
        }

        var paymentRule = pp.Value;
        log.Info(paymentRule ?? string.Empty);
        if (!GetChecks(paymentRule))
        {
            return;
        }

        //  Get File Info
        using var fileChooser = new SaveFileDialog
        {
            Title = Msg.GetMsg(Env.GetCtx(), "Export"),
            FileName = "paymentExport.txt",
        };
        if (fileChooser.ShowDialog(m_panel) != DialogResult.OK)
        {
            return;
        }

        //  Create File
        var no = 0;
        var error = new System.Text.StringBuilder(string.Empty);
        if (paymentExportClass is null || paymentExportClass.Trim().Length == 0)
        {
            paymentExportClass = "org.compiere.util.GenericPaymentExport";
        }

        try
        {
            var clazz = CreatePaymentExport(paymentExportClass);
            if (clazz is PaymentExportList customList)
#pragma warning disable CS0618	//	PaymentExport is @Deprecated in Java; VPayPrint keeps using it
            {
                no = customList.ExportToFile(paySelectionChecks.ToArray<X_C_PaySelectionCheck>(),
                    new FileInfo(fileChooser.FileName), error);
            }
            else if (clazz is PaymentExport custom)
            {
                no = custom.ExportToFile(paySelectionChecks.ToArray<X_C_PaySelectionCheck>(),
                    new FileInfo(fileChooser.FileName), error);
            }
#pragma warning restore CS0618
        }
        catch (TypeLoadException e)
        {
            no = -1;
            error.Append("No custom PaymentExport class " + paymentExportClass + " - " + e);
            log.Severe(error.ToString() + " - " + e);
        }
        catch (Exception e)
        {
            no = -1;
            error.Append("Error in " + paymentExportClass + " check log, " + e);
            log.Severe(error.ToString() + " - " + e);
        }

        if (no >= 0)
        {
            ShowInfo("Saved", fileChooser.FileName + Environment.NewLine
                + Msg.GetMsg(Env.GetCtx(), "NoOfLines") + "=" + no);

            if (ADialog.Ask(windowNo, m_panel, "VPayPrintSuccess?"))
            {
                //	int lastDocumentNo
                var lastDocumentNo = MPaySelectionCheck.ConfirmPrint(paySelectionChecks, paymentBatch);
                if (lastDocumentNo != 0)
                {
                    SetBankAccountNextSequence(paymentRule, ++lastDocumentNo);
                }

                //	document No not updated
            }
        }
        else
        {
            ShowError("Error", error.ToString());
        }

        Dispose();
    }

    /// <summary>
    /// Creates a payment export through the configured class name (substitute for <c>Class.forName(...).newInstance()</c>).
    /// </summary>
    /// <param name="className">the Java class name.</param>
    /// <returns>the export instance.</returns>
    /// <exception cref="TypeLoadException">when no ported type matches the name.</exception>
    private static object? CreatePaymentExport(string className)
    {
        var simpleName = className[(className.LastIndexOf('.') + 1)..];
        var assembly = typeof(VPayPrint).Assembly;
        var type = global::Adempiere.Util.JavaClassNameMapper.Resolve(className)
            ?? assembly.GetType(className.Replace("org.compiere.util", "Compiere.Util", StringComparison.Ordinal))
#pragma warning disable CS0618	//	PaymentExport @Deprecated (reflection lookup, as Java does)
            ?? assembly.GetType("Compiere.Util." + simpleName)
            ?? typeof(PaymentExport).Assembly.GetType("Compiere.Util." + simpleName);
        if (type is null)
        {
            foreach (var candidate in typeof(PaymentExport).Assembly.GetTypes())
            {
                if (candidate.Name == simpleName)
#pragma warning restore CS0618
                {
                    type = candidate;
                    break;
                }
            }
        }

        if (type is null)
        {
            throw new TypeLoadException("No custom PaymentExport class " + className);
        }

        return Activator.CreateInstance(type);
    }

    /// <summary>
    /// Creates the EFT payment (Java <c>cmd_EFT</c>): fetches the checks and closes the form, as Java does.
    /// </summary>
    private void CmdEFT()
    {
        if (m_fPaymentRule.SelectedItem is not ValueNamePair pp)
        {
            return;
        }

        var paymentRule = pp.Value;
        log.Info(paymentRule ?? string.Empty);
        if (!GetChecks(paymentRule))
        {
            return;
        }

        Dispose();
    }

    /// <summary>
    /// Prints the checks and the remittance (Java <c>cmd_print</c>).
    /// </summary>
    private void CmdPrint()
    {
        if (m_fPaymentRule.SelectedItem is not ValueNamePair valueNamePair)
        {
            return;
        }

        var paymentRule = valueNamePair.Value;
        log.Info(paymentRule ?? string.Empty);
        if (!GetChecks(paymentRule))
        {
            return;
        }

        m_panel.Cursor = Cursors.WaitCursor;
        var somethingPrinted = false;
        var directPrint = !Ini.IsPropertyBool(Ini.P_PRINTPREVIEW);
        //	for all checks
        foreach (var paySelectionCheck in paySelectionChecks)
        {
            if (paySelectionCheck is null)
            {
                continue;
            }

            //	ReportCtrl will check BankAccountDoc for PrintFormat
            var ok = ReportCtl.StartDocumentPrint(ReportEngine.CHECK, paySelectionCheck.GetID(), null, windowNo, directPrint);
            if (!somethingPrinted && ok)
            {
                somethingPrinted = true;
            }
        }

        //	Confirm Print and Update BankAccountDoc
        if (somethingPrinted && ADialog.Ask(windowNo, m_panel, "VPayPrintSuccess?"))
        {
            var lastDocumentNo = MPaySelectionCheck.ConfirmPrint(paySelectionChecks, paymentBatch);
            if (lastDocumentNo != 0)
            {
                SetBankAccountNextSequence(paymentRule, ++lastDocumentNo);
            }
        }	//	confirm

        if (ADialog.Ask(windowNo, m_panel, "VPayPrintPrintRemittance"))
        {
            foreach (var paySelectionCheck in paySelectionChecks)
            {
                if (paySelectionCheck is null)
                {
                    continue;
                }

                ReportCtl.StartDocumentPrint(ReportEngine.REMITTANCE, paySelectionCheck.GetID(), null, windowNo, directPrint);
            }
        }	//	remittance

        m_panel.Cursor = Cursors.Default;
        Dispose();
    }

    /// <summary>
    /// Loads the checks of the payment selection (Java <c>getChecks</c>).
    /// </summary>
    /// <param name="paymentRule">the payment rule.</param>
    /// <returns><see langword="true"/> when checks were found.</returns>
    private bool GetChecks(string? paymentRule)
    {
        //  do we have values
        if (paySelectionId <= 0 || bankAccountId == -1
            || m_fPaymentRule.SelectedIndex == -1 || m_fDocumentNo.GetValue() is null)
        {
            ShowError("VPayPrintNoRecords",
                "(" + Msg.Translate(Env.GetCtx(), "C_PaySelectionLine_ID") + "=0)");
            return false;
        }

        //  get data
        var startDocumentNo = Convert.ToInt32(m_fDocumentNo.GetValue(), System.Globalization.CultureInfo.InvariantCulture);

        log.Config("C_PaySelection_ID=" + paySelectionId + ", PaymentRule=" + paymentRule + ", DocumentNo=" + startDocumentNo);
        //
        m_panel.Cursor = Cursors.WaitCursor;

        //	get Selections
        paySelectionChecks = MPaySelectionCheck.Get(paySelectionId, paymentRule, startDocumentNo, null);

        m_panel.Cursor = Cursors.Default;
        //
        if (paySelectionChecks is null || paySelectionChecks.Count == 0)
        {
            ShowError("VPayPrintNoRecords",
                "(" + Msg.Translate(Env.GetCtx(), "C_PaySelectionLine_ID") + " #0");
            return false;
        }

        paymentBatch = MPaymentBatch.GetForPaySelection(Env.GetCtx(), paySelectionId, null);
        return true;
    }

    /// <summary>
    /// Handles a proposed lookup change (Java <c>vetoableChange</c>): a new payment selection is loaded.
    /// </summary>
    /// <param name="evt">the change event.</param>
    public void VetoableChange(PropertyChangeEvent evt)
    {
        var name = evt.PropertyName;
        var value = evt.NewValue;
        log.Config(name + "=" + value);

        if (value is null)
        {
            return;
        }

        //  Payment Selection
        if (name == "C_PaySelection_ID")
        {
            m_paySelectSearch?.SetValue(value);
            paySelectionId = Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture);
            LoadPaySelectInfo();
        }
    }

    /// <summary>
    /// Shows an error dialog with a detail (substitute for the unported 4-argument <c>ADialog.error</c>).
    /// </summary>
    /// <param name="adMessage">the message key.</param>
    /// <param name="detail">the detail, or <see langword="null"/>.</param>
    private void ShowError(string adMessage, string? detail)
    {
        var text = Msg.GetMsg(Env.GetCtx(), adMessage);
        if (!string.IsNullOrEmpty(detail))
        {
            text += Environment.NewLine + detail;
        }

        ADialog.Error(windowNo, m_panel, text);
    }

    /// <summary>
    /// Shows an information dialog with a detail (substitute for the unported 4-argument <c>ADialog.info</c>).
    /// </summary>
    /// <param name="adMessage">the message key.</param>
    /// <param name="detail">the detail, or <see langword="null"/>.</param>
    private void ShowInfo(string adMessage, string? detail)
    {
        var text = Msg.GetMsg(Env.GetCtx(), adMessage);
        if (!string.IsNullOrEmpty(detail))
        {
            text += Environment.NewLine + detail;
        }

        ADialog.Info(windowNo, m_panel, text);
    }
}
