using System.Globalization;
using Adempiere.Core.Domains.Models;
using Compiere.Apps;
using Compiere.Apps.Search;
using Compiere.Grid.Ed;
using Compiere.MiniGrid;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Model.Lookup;
using Compiere.Plaf;
using Compiere.Process;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps.Forms;

/// <summary>
/// Create manual payments from (AP) invoices or (AR) credit memos: selects the bank account, payment rule, document type,
/// pay date and due-only flag, lists the candidate invoices and generates the pay selection. Port of
/// <c>org.compiere.apps.form.VPaySelect</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <see cref="PaySelect"/> and implements <c>FormPanel</c>, <c>ActionListener</c>,
/// <c>ASyncProcess</c>, <c>PropertyChangeListener</c> and <c>MiniTableSelectionListener</c>. The port extends
/// <see cref="PaySelect"/>, implements <see cref="FormPanel"/> and <see cref="ASyncProcess"/>, and keeps the listener
/// callbacks as methods (<see cref="ActionPerformed"/>, <see cref="PropertyChange"/>, <see cref="RowSelected"/>) because
/// C# uses events/delegates instead of listener interfaces.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>FormPanel.dispose()</c> is implemented explicitly (<c>void FormPanel.Dispose()</c>) because a
/// <see cref="Control"/> already has <see cref="Control.Dispose()"/> — this class is not a control but the interface is
/// shared with the control-based forms, so the explicit form is used consistently.</item>
/// <item><c>BorderLayout</c> → <see cref="DockStyle"/>: the parameter panel is top-docked in the main panel, the data pane
/// fills, the data-status label is bottom-docked, and the command panel is bottom-docked in the content pane.
/// <c>GridBagLayout</c>/<c>GridBagConstraints</c> for the parameters → a <see cref="TableLayoutPanel"/> with the same
/// rows/columns and <see cref="Control.Margin"/> for <c>Insets</c>; <c>GridBagConstraints.HORIZONTAL</c> →
/// <see cref="DockStyle.Fill"/>.</item>
/// <item><c>JComboBox</c> → <see cref="VComboBox"/>; <c>JCheckBox</c> → <see cref="VCheckBox"/>; <c>JLabel</c> →
/// <see cref="CLabel"/>; <c>JButton</c> → <see cref="CButton"/> (created with the <see cref="ConfirmPanel"/> factories);
/// <c>JScrollPane</c> → <see cref="CScrollPane"/>.</item>
/// <item><c>ActionListener</c> on the tabled editors: the ported editors lack Java's event plumbing, so each combo/check
/// box is wired to its own <c>…Changed</c> event which raises <see cref="ActionPerformed"/> with a distinct action command
/// (<c>BankAccount</c>, <c>BPartner</c>, <c>DocType</c>, <c>PayDate</c>, <c>PaymentRule</c>, <c>OnlyDue</c>,
/// <c>AutoQuery</c>, <c>Refresh</c>, <c>Generate</c>, <c>Cancel</c>). Java's event-source dispatch and its
/// <c>hasChanged</c> tests are reproduced by calling <see cref="VComboBox.HasChanged"/> (the ported editors keep the old
/// value).</item>
/// <item><c>miniTable.addPropertyChangeListener(this)</c> (property <c>p_table_update</c>) → the mini table's
/// <see cref="DataGridView.CellValueChanged"/> event calling <see cref="PropertyChange(object?)"/>, and
/// <c>addMiniTableSelectionListener(this)</c> → the ported
/// <see cref="MiniTable.MiniTableSelectionListener"/> delegate over <see cref="RowSelected"/>.</item>
/// <item><c>Toolkit.getDefaultToolkit().getScreenSize()</c> → <see cref="Screen.PrimaryScreen"/> bounds.</item>
/// <item><c>AEnv.addToWindowManager(FormFrame)</c>: the ported <see cref="AEnv"/> only registers an
/// <see cref="AWindow"/>, so the registration of the pay-print frame is omitted and the frame is shown with
/// <see cref="AEnv.ShowCenterScreen"/> (implemented locally — reported as a gap). The pay-print panel is reached through
/// <see cref="FormFrame.GetFormPanel"/> and set with <c>VPayPrint.SetPaySelection</c>.</item>
/// <item><c>ADialog.ask(windowNo, parent, message, detail)</c> and <c>ADialog.error(windowNo, parent, message, detail)</c>:
/// the ported <see cref="ADialog"/> only declares the three-argument forms, so the private <see cref="AskWithDetail"/>/
/// <see cref="ShowError"/> helpers fold the detail into the message (the same substitution as the other ported forms).</item>
/// <item><c>JCheckBox.setToolTipText/CTextField.setToolTipText</c> → the WinForms <see cref="ToolTip"/> provider (see
/// <see cref="m_toolTip"/>), because the ported editors expose no writable tooltip property.</item>
/// <item><c>m_frame.getTitle()</c> → <see cref="FormFrame.GetTitle"/>; <c>X_C_PaySelection.Table_ID</c> is the ported
/// domain constant; <c>ProcessInfo</c>/<c>ProcessPanel</c>/<c>ProcessCtl</c> are the ported process classes;
/// <c>Trx</c> is the inherited <see cref="PaySelect.trx"/>.</item>
/// </list>
/// <para><b>Constants:</b> <see cref="SerialVersionUid"/>, <see cref="SYSCONFIG_INFO_AUTO_QUERY"/> (kept on the
/// <see cref="FormPanel"/> interface as well, see <see cref="FormPanel.SYSCONFIG_INFO_AUTO_QUERY"/>),
/// <see cref="SCREEN_WIDTH"/> and <see cref="SCREEN_HEIGHT"/>, which keep the Java computation. The class has no nested
/// type in Java.</para>
/// </remarks>
[Obsolete("Deprecated in Java (org.compiere.apps.form.VPaySelect).")]
public class VPaySelect : PaySelect, FormPanel, ASyncProcess
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = 753140085162228653L;

    /// <summary>System configuration key of the auto-query flag (Java <c>SYSCONFIG_INFO_AUTO_QUERY</c>).</summary>
    public const string SYSCONFIG_INFO_AUTO_QUERY = "INFO_AUTO_QUERY";

    /// <summary>Width used when the window is opened (Java <c>SCREEN_WIDTH</c>).</summary>
    public static readonly int SCREEN_WIDTH = Screen.PrimaryScreen is { } screen && screen.Bounds.Width > 1000
        ? 1000
        : (Screen.PrimaryScreen?.Bounds.Width ?? 1000) - 100;

    /// <summary>Height used when the window is opened (Java <c>SCREEN_HEIGHT</c>).</summary>
    public static readonly int SCREEN_HEIGHT = Screen.PrimaryScreen is { } primary && primary.Bounds.Height > 1000
        ? 800
        : (Screen.PrimaryScreen?.Bounds.Height ?? 800) - 100;

    /// <summary>The content panel (Java <c>panel</c>).</summary>
    private readonly CPanel m_panel = new();

    /// <summary>Whether the form finished loading (Java <c>m_loadedOK</c>).</summary>
    private bool m_loadedOK;

    /// <summary>The hosting form frame (Java <c>m_frame</c>).</summary>
    private FormFrame? m_frame;

    /// <summary>Main panel (Java <c>mainPanel</c>).</summary>
    private readonly CPanel m_mainPanel = new();

    /// <summary>Parameter panel (Java <c>parameterPanel</c>).</summary>
    private readonly CPanel m_parameterPanel = new();

    /// <summary>Bank account label (Java <c>labelBankAccount</c>).</summary>
    private readonly CLabel m_labelBankAccount = new();

    /// <summary>Bank account combo (Java <c>fieldBankAccount</c>).</summary>
    private readonly VComboBox m_fieldBankAccount = new();

    /// <summary>Bank balance label (Java <c>labelBankBalance</c>).</summary>
    private readonly CLabel m_labelBankBalance = new();

    /// <summary>Currency label (Java <c>labelCurrency</c>).</summary>
    private readonly CLabel m_labelCurrency = new();

    /// <summary>Balance label (Java <c>labelBalance</c>).</summary>
    private readonly CLabel m_labelBalance = new();

    /// <summary>Only-due check box (Java <c>onlyDue</c>).</summary>
    private readonly VCheckBox m_onlyDue = new();

    /// <summary>Business partner label (Java <c>labelBPartner</c>).</summary>
    private readonly CLabel m_labelBPartner = new();

    /// <summary>Business partner lookup (Java <c>fieldBPartner</c>).</summary>
    private VLookup? m_fieldBPartner;

    /// <summary>Document type label (Java <c>labelDtype</c>).</summary>
    private readonly CLabel m_labelDtype = new();

    /// <summary>Document type combo (Java <c>fieldDtype</c>).</summary>
    private readonly VComboBox m_fieldDtype = new();

    /// <summary>Data status label (Java <c>dataStatus</c>).</summary>
    private readonly CLabel m_dataStatus = new();

    /// <summary>Data scroll pane (Java <c>dataPane</c>).</summary>
    private readonly CScrollPane m_dataPane = new();

    /// <summary>Invoice table (Java <c>miniTable</c>).</summary>
    private readonly MiniTable m_miniTable = new();

    /// <summary>Command panel (Java <c>commandPanel</c>).</summary>
    private readonly CPanel m_commandPanel = new();

    /// <summary>Cancel button (Java <c>bCancel</c>).</summary>
    private readonly CButton m_bCancel = ConfirmPanel.CreateCancelButton(true);

    /// <summary>Generate button (Java <c>bGenerate</c>).</summary>
    private readonly CButton m_bGenerate = ConfirmPanel.CreateProcessButton(true);

    /// <summary>Refresh button (Java <c>bRefresh</c>).</summary>
    private readonly CButton m_bRefresh = ConfirmPanel.CreateRefreshButton(true);

    /// <summary>Pay-date label (Java <c>labelPayDate</c>).</summary>
    private readonly CLabel m_labelPayDate = new();

    /// <summary>Pay-date field (Java <c>fieldPayDate</c>).</summary>
    private readonly VDate m_fieldPayDate = new();

    /// <summary>Payment-rule label (Java <c>labelPaymentRule</c>).</summary>
    private readonly CLabel m_labelPaymentRule = new();

    /// <summary>Payment-rule combo (Java <c>fieldPaymentRule</c>).</summary>
    private readonly VComboBox m_fieldPaymentRule = new();

    /// <summary>Auto-query check box (Java <c>checkAutoQuery</c>).</summary>
    private readonly VCheckBox m_checkAutoQuery = new();

    /// <summary>
    /// Tooltip service of the parameter editors (the port's replacement for <c>setToolTipText</c>: a WinForms control has
    /// no tooltip property, tooltips are shown through a <see cref="ToolTip"/> provider).
    /// </summary>
    private readonly ToolTip m_toolTip = new();

    /// <summary>The ported selection-listener delegate (Java registers the form itself).</summary>
    private MiniTable.MiniTableSelectionListener? m_selectionListener;

    /// <summary>
    /// Initialises the form (Java <c>init</c>).
    /// </summary>
    /// <param name="windowNo">the window number.</param>
    /// <param name="frame">the hosting form frame.</param>
    public void Init(int windowNo, FormFrame frame)
    {
        log.Info(string.Empty);
        m_WindowNo = windowNo;
        m_frame = frame;

        try
        {
            JbInit();
            DynInit();
            m_loadedOK = true;

            if (m_checkAutoQuery.Checked)
            {
                SetFieldOldValues();
                LoadTableInfo();
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, string.Empty, e);
        }
    }	//	init

    /// <summary>
    /// Builds the UI (Java <c>jbInit</c>).
    /// </summary>
    private void JbInit()
    {
        CompiereColor.SetBackground(m_panel);
        //
        m_mainPanel.Dock = DockStyle.Fill;
        m_parameterPanel.Dock = DockStyle.Top;
        m_parameterPanel.AutoSize = true;
        m_parameterPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        //
        m_labelBankAccount.Text = Msg.Translate(Env.GetCtx(), "C_BankAccount_ID");
        m_fieldBankAccount.SelectedIndexChanged += (_, _) => ActionPerformed("BankAccount");
        //
        m_labelBPartner.Text = Msg.Translate(Env.GetCtx(), "C_BPartner_ID");
        m_fieldBPartner = new VLookup("C_BPartner_ID", false, false, true,
            MLookupFactory.Get(Env.GetCtx(), m_WindowNo, 0,
                MColumn.GetColumn_ID(MBPartner.Table_Name, MBPartner.COLUMNNAME_C_BPartner_ID),
                DisplayType.Search));
        m_fieldBPartner.AddActionListener((_, _) => ActionPerformed("BPartner"));
        //
        m_bRefresh.Click += (_, _) => ActionPerformed("Refresh");
        //
        m_labelDtype.Text = Msg.Translate(Env.GetCtx(), "C_DocType_ID");
        m_fieldDtype.SelectedIndexChanged += (_, _) => ActionPerformed("DocType");
        //
        m_labelPayDate.Text = Msg.Translate(Env.GetCtx(), "PayDate");
        m_fieldPayDate.AddActionListener((_, _) => ActionPerformed("PayDate"));
        //
        m_labelPaymentRule.Text = Msg.Translate(Env.GetCtx(), "PaymentRule");
        m_fieldPaymentRule.SelectedIndexChanged += (_, _) => ActionPerformed("PaymentRule");
        //
        m_labelBankBalance.Text = Msg.Translate(Env.GetCtx(), "CurrentBalance");
        m_labelBalance.Text = "0";
        //
        m_onlyDue.Text = Msg.GetMsg(Env.GetCtx(), "OnlyDue");
        m_onlyDue.CheckedChanged += (_, _) => ActionPerformed("OnlyDue");
        //
        m_dataStatus.Text = " ";
        //
        m_checkAutoQuery.Text = Msg.GetMsg(Env.GetCtx(), "AutoRefresh");
        m_toolTip.SetToolTip(m_checkAutoQuery, Msg.GetMsg(Env.GetCtx(), "AutoRefresh"));
        m_checkAutoQuery.Name = "AutoQuery";
        m_checkAutoQuery.Checked = MSysConfig.GetValue(SYSCONFIG_INFO_AUTO_QUERY, "Y",
            Env.GetAD_Client_ID(Env.GetCtx())) == "Y";
        m_checkAutoQuery.CheckedChanged += (_, _) => ActionPerformed("AutoQuery");
        //
        m_bGenerate.Click += (_, _) => ActionPerformed("Generate");
        m_bCancel.Click += (_, _) => ActionPerformed("Cancel");
        //
        m_selectionListener = RowSelected;
        m_miniTable.AddMiniTableSelectionListener(m_selectionListener);
        m_miniTable.CellValueChanged += (_, _) => PropertyChange(null);

        //
        //	Java (VPaySelect.java): the parameter panel is a BorderLayout whose CENTER holds a GridBagLayout with the five columns of
        //	label/field pairs. The port uses the ported managers.
        var parameterLayout = new Compiere.Swing.Layout.GridBagLayout();
        var parameterHost = new CPanel();
        parameterHost.SetLayout(parameterLayout);
        m_parameterPanel.SetLayout(new Compiere.Swing.Layout.BorderLayout());
        ((Compiere.Swing.Layout.BorderLayout)m_parameterPanel.GetLayout()!)
            .Add(m_parameterPanel, parameterHost, Compiere.Swing.Layout.BorderLayout.CENTER);

        void AddParameter(Control control, int column, int row)
        {
            //	Java: labels EAST/NONE, fields WEST/HORIZONTAL, Insets(5).
            var isLabel = control is CLabel;
            parameterLayout.Add(parameterHost, control, new Compiere.Swing.Layout.GridBagConstraints(column, row, 1, 1,
                isLabel ? 0.0 : 1.0, 0.0,
                isLabel ? Compiere.Swing.Layout.GridBagConstraints.EAST : Compiere.Swing.Layout.GridBagConstraints.WEST,
                isLabel ? Compiere.Swing.Layout.GridBagConstraints.NONE : Compiere.Swing.Layout.GridBagConstraints.HORIZONTAL,
                new Padding(5), 0, 0));
        }

        AddParameter(m_labelBankAccount, 0, 0);
        AddParameter(m_fieldBankAccount, 1, 0);
        AddParameter(m_labelBankBalance, 2, 0);
        AddParameter(m_labelCurrency, 4, 0);
        AddParameter(m_labelBalance, 3, 0);
        AddParameter(m_labelBPartner, 0, 1);
        AddParameter(m_fieldBPartner, 1, 1);
        AddParameter(m_labelDtype, 0, 2);
        AddParameter(m_fieldDtype, 1, 2);
        AddParameter(m_labelPaymentRule, 2, 2);
        AddParameter(m_fieldPaymentRule, 3, 2);
        AddParameter(m_checkAutoQuery, 4, 2);
        AddParameter(m_labelPayDate, 0, 3);
        AddParameter(m_fieldPayDate, 1, 3);
        AddParameter(m_onlyDue, 3, 3);
        AddParameter(m_bRefresh, 4, 3);

        //
        m_mainPanel.MinimumSize = new Size(SCREEN_WIDTH, SCREEN_HEIGHT);

        m_dataStatus.Dock = DockStyle.Bottom;
        m_dataPane.Dock = DockStyle.Fill;
        m_dataPane.GetViewport().Controls.Add(m_miniTable);
        m_miniTable.Dock = DockStyle.Fill;
        m_mainPanel.Controls.Add(m_dataPane);
        m_mainPanel.Controls.Add(m_parameterPanel);
        m_mainPanel.Controls.Add(m_dataStatus);

        //
        m_commandPanel.Dock = DockStyle.Bottom;
        m_commandPanel.Height = 34;
        var commandLayout = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            AutoSize = true,
        };
        m_commandPanel.Controls.Add(commandLayout);
        commandLayout.Controls.Add(m_bCancel);
        commandLayout.Controls.Add(m_bGenerate);

        var contentPane = m_frame?.GetContentPane();
        contentPane?.Controls.Add(m_commandPanel);
        contentPane?.Controls.Add(m_mainPanel);
    }   //  jbInit

    /// <summary>
    /// Loads the bank info, the document types and the table (Java <c>dynInit</c>).
    /// </summary>
    private void DynInit()
    {
        var bankAccountData = GetBankAccountData();
        foreach (var bi in bankAccountData)
        {
            m_fieldBankAccount.AddElement(bi);
        }

        if (m_fieldBankAccount.GetItemCount() == 0)
        {
            ShowError(m_WindowNo, "VPaySelectNoBank");
        }
        else
        {
            m_fieldBankAccount.SelectedIndex = 0;
        }

        LoadBankInfo();

        var docTypeData = GetDocTypeData();
        foreach (var pp in docTypeData)
        {
            m_fieldDtype.AddElement(pp);
        }

        PrepareTable(m_miniTable);

        //
        m_fieldPayDate.SetMandatory(true);
        m_fieldPayDate.SetValue(DateTime.Now);
    }   //  dynInit

    /// <summary>
    /// Loads the bank info and the valid payment rules (Java <c>loadBankInfo</c>).
    /// </summary>
    private void LoadBankInfo()
    {
        m_loadedOK = false; // Prevent event processing

        log.Fine(string.Empty);
        var bi = m_fieldBankAccount.SelectedItem as BankInfo;
        if (bi is null)
        {
            return;
        }

        m_labelCurrency.Text = bi.Currency ?? string.Empty;
        m_labelBalance.Text = m_format.Format(bi.Balance);

        //  PaymentRule
        m_fieldPaymentRule.RemoveAllItems();

        var paymentRuleData = GetPaymentRuleData(bi);
        if (paymentRuleData is not null)
        {
            foreach (var vp in paymentRuleData)
            {
                m_fieldPaymentRule.AddElement(vp);
            }
        }

        m_fieldPaymentRule.SelectedIndex = 0;

        m_loadedOK = true; // Enable event processing
    }   //  loadBankInfo

    /// <summary>
    /// Queries the invoices and fills the table (Java <c>loadTableInfo()</c>).
    /// </summary>
    private void LoadTableInfo()
    {
        var payDate = m_fieldPayDate.GetTimestamp();
        m_miniTable.SetColorCompare(payDate);
        log.Config("PayDate=" + payDate);

        var bi = m_fieldBankAccount.SelectedItem as BankInfo;

        var paymentRule = m_fieldPaymentRule.SelectedItem as ValueNamePair;
        var docType = m_fieldDtype.SelectedItem as KeyNamePair;

        var c_bpartner_id = 0;
        if (m_fieldBPartner?.GetValue() is not null)
        {
            c_bpartner_id = Convert.ToInt32(m_fieldBPartner.GetValue(), CultureInfo.InvariantCulture);
        }

        LoadTableInfo(bi!, payDate, paymentRule, m_onlyDue.Checked, c_bpartner_id, docType, m_miniTable);

        CalculateSelection();
    }   //  loadTableInfo

    /// <summary>
    /// Disposes the hosting frame (Java <c>dispose</c>; explicit because the shared interface declares it).
    /// </summary>
    void FormPanel.Dispose()
    {
        if (m_frame is not null)
        {
            m_frame.Dispose();
        }

        m_frame = null;
    }	//	dispose

    /**************************************************************************
     *  ActionListener
     */

    /// <summary>
    /// Handles the form's actions (Java <c>actionPerformed</c>, which dispatched on the event source).
    /// </summary>
    /// <param name="actionCommand">the action command.</param>
    public void ActionPerformed(string actionCommand)
    {
        var triggerRefresh = false;

        if (!m_loadedOK)
        {
            return;
        }

        //  Trigger an update if any criteria change
        if (actionCommand == "BankAccount")
        {
            if (m_fieldBankAccount.HasChanged())
            {
                triggerRefresh = true;
            }
        }
        else if (actionCommand == "BPartner")
        {
            var value = m_fieldBPartner?.GetValue();
            if (value is not null && !m_fieldBPartner!.HasChanged())
            {
                return;
            }

            triggerRefresh = value is not null;
        }
        else if (actionCommand is "DocType" or "PaymentRule")
        {
            var combo = actionCommand == "DocType" ? m_fieldDtype : m_fieldPaymentRule;
            if (!combo.HasChanged())
            {
                return;
            }

            triggerRefresh = true;
        }
        else if (actionCommand == "PayDate")
        {
            triggerRefresh = true;
        }
        else if (actionCommand == "OnlyDue")
        {
            //  Check box changes generally always cause a refresh
            triggerRefresh = true;
        }
        else if (actionCommand == "AutoQuery")
        {
            //  Only trigger a refresh if the check box is selected
            if (!m_checkAutoQuery.Checked)
            {
                return;
            }

            triggerRefresh = true;
        }

        if (triggerRefresh && actionCommand == "BankAccount")
        {
            LoadBankInfo();
        }

        //  Generate PaySelection
        if (actionCommand == "Generate")
        {
            GeneratePaySelection();
            ((FormPanel)this).Dispose();
        }
        else if (actionCommand == "Cancel")
        {
            ((FormPanel)this).Dispose();
        }

        // Refresh if the autoquery feature is selected or the refresh button is clicked.
        if (actionCommand == "Refresh" || (m_checkAutoQuery.Checked && triggerRefresh))
        {
            SetFieldOldValues();
            LoadTableInfo();
        }
    }   //  actionPerformed

    /// <summary>
    /// Table property-change handler (Java <c>propertyChange</c>, for the <c>p_table_update</c> property).
    /// </summary>
    /// <param name="source">the event source (unused).</param>
    public void PropertyChange(object? source)
    {
        _ = source;
        // Respond to updates to the table
        CalculateSelection();
    }

    /// <summary>
    /// Sums the selected rows and updates the status (Java <c>calculateSelection()</c>).
    /// </summary>
    public void CalculateSelection()
    {
        m_dataStatus.Text = CalculateSelection(m_miniTable);
        //
        m_bGenerate.Enabled = m_noSelected != 0;
    }   //  calculateSelection

    /// <summary>
    /// Generates the pay selection and hands it to the payment-print form (Java <c>generatePaySelect</c>).
    /// </summary>
    private void GeneratePaySelection()
    {
        m_miniTable.StopEditor(true);
        if (m_miniTable.GetRowCount() == 0)
        {
            return;
        }

        SelectFirstRow();
        CalculateSelection();
        if (m_noSelected == 0)
        {
            return;
        }

        var msg = GeneratePaySelect(m_miniTable,
            (m_fieldPaymentRule.SelectedItem as ValueNamePair)!,	//	Java assumed a selection
            m_fieldPayDate.GetTimestamp(),
            m_fieldBankAccount.SelectedItem as BankInfo ?? new PaySelect.BankInfo(0, 0, null, null, 0m, false));

        if (!string.IsNullOrEmpty(msg))
        {
            ShowError(m_WindowNo, "SaveError", msg);
            return;
        }

        //	FR [ 297 ]
        //  Ask to Post it
        if (!AskWithDetail(m_WindowNo, "VPaySelectGenerate?", "(" + m_ps?.GetDocumentNo() + ")"))
        {
            return;
        }

        //  Prepare Process
        const int adProcessId = 155;    //	C_PaySelection_CreatePayment
        var pi = new ProcessInfo(m_frame?.GetTitle(), adProcessId,
            X_C_PaySelection.Table_ID, m_ps?.C_PaySelection_ID ?? 0);
        pi.SetAD_User_ID(Env.GetAD_User_ID(Env.GetCtx()));
        pi.SetAD_Client_ID(Env.GetAD_Client_ID(Env.GetCtx()));

        var pp = new ProcessPanel(m_WindowNo, pi);
        //	Execute Process
        //	BR [ 265 ]
        //	Execute Process — Java resolves the 4-argument overload because ProcessPanel extends the parameter contract;
        //	the ported 5-argument overload takes the parameter panel and its ProcessInfo explicitly.
        ProcessCtl.Process(this, m_WindowNo, pp, pi, trx);
    }   //  generatePaySelect

    /// <summary>
    /// Locks the UI before the worker runs (Java <c>lockUI</c>).
    /// </summary>
    /// <param name="pi">the process info.</param>
    public void LockUI(ProcessInfo pi)
    {
        _ = pi;
        m_panel.Enabled = false;
        m_isLocked = true;
    }   //  lockUI

    /// <summary>
    /// Unlocks the UI when the worker is done and offers to print the payments (Java <c>unlockUI</c>).
    /// </summary>
    /// <param name="pi">the process info.</param>
    public void UnlockUI(ProcessInfo pi)
    {
        //  Ask to Print it		//	Window is disposed
        if (!AskWithDetail(0, "VPaySelectPrint?", "(" + pi.GetSummary() + ")"))
        {
            return;
        }

        //  Start PayPrint
        const int adFormId = 106;   //	Payment Print/Export
        var ff = new FormFrame(0);
        ff.OpenForm(adFormId);
        //	Set Parameter
        if (m_ps is not null)
        {
            var pp = ff.GetFormPanel() as VPayPrint;
            pp?.SetPaySelection(m_ps.C_PaySelection_ID);
        }

        //
        ff.Pack();
        m_panel.Visible = false;
        //	AEnv.addToWindowManager has no FormFrame overload in the port; the frame is shown centred instead.
        if (ff.GetWindow() is { } window)
        {
            AEnv.ShowCenterScreen(window);
        }

        ((FormPanel)this).Dispose();
    }   //  unlockUI

    /// <summary>
    /// Whether the UI is locked (Java <c>isUILocked</c>).
    /// </summary>
    /// <returns>the flag.</returns>
    public bool IsUILocked() => m_isLocked;

    /// <summary>
    /// Method executed asynchronously by the worker (Java <c>executeASync</c>).
    /// </summary>
    /// <param name="pi">the process info.</param>
    public void ExecuteASync(ProcessInfo pi)
    {
        _ = pi;
        log.Config("-");
    }   //  executeASync

    /// <summary>
    /// Mini-table selection listener (Java <c>rowSelected</c>).
    /// </summary>
    /// <param name="e">the row selection event.</param>
    public void RowSelected(MiniTable.RowSelectionEvent e)
    {
        _ = e;
        CalculateSelection();
    }

    /// <summary>
    /// Copies the current value of every field to the old value, so the next change can be detected (Java
    /// <c>setFieldOldValues</c>).
    /// </summary>
    protected void SetFieldOldValues()
    {
        m_fieldBankAccount.Set_oldValue();
        m_fieldBPartner?.Set_oldValue();
        m_fieldDtype.Set_oldValue();
        m_fieldPaymentRule.Set_oldValue();
        m_onlyDue.Set_oldValue();
    }

    /// <summary>
    /// Selects the first row of the table, as Java's <c>setRowSelectionInterval(0, 0)</c> did.
    /// </summary>
    private void SelectFirstRow()
    {
        m_miniTable.ClearSelection();
        if (m_miniTable.GetRowCount() > 0 && m_miniTable.Columns.Count > 0)
        {
            m_miniTable.CurrentCell = m_miniTable.Rows[0].Cells[0];
            m_miniTable.Rows[0].Selected = true;
        }
    }

    /// <summary>
    /// Asks a question with an additional detail (substitute for the unported 4-argument <c>ADialog.ask</c>).
    /// </summary>
    /// <param name="windowNo">the window number.</param>
    /// <param name="adMessage">the message or <c>@AD_Message@</c> token.</param>
    /// <param name="detail">the additional detail, or <see langword="null"/>.</param>
    /// <returns>whether the user confirmed.</returns>
    private bool AskWithDetail(int windowNo, string adMessage, string? detail)
    {
        var text = Msg.GetMsg(Env.GetCtx(), adMessage);
        if (!string.IsNullOrEmpty(detail))
        {
            text += " " + detail;
        }

        return ADialog.Ask(windowNo, m_panel, text);
    }

    /// <summary>
    /// Shows an error dialog with an additional detail (substitute for the unported 4-argument <c>ADialog.error</c>).
    /// </summary>
    /// <param name="windowNo">the window number.</param>
    /// <param name="adMessage">the message or <c>@AD_Message@</c> token.</param>
    /// <param name="detail">the additional detail, or <see langword="null"/>.</param>
    private void ShowError(int windowNo, string adMessage, string? detail = null)
    {
        var text = Msg.GetMsg(Env.GetCtx(), adMessage);
        if (!string.IsNullOrEmpty(detail))
        {
            text += Environment.NewLine + detail;
        }

        ADialog.Error(windowNo, m_panel, text);
    }
}
