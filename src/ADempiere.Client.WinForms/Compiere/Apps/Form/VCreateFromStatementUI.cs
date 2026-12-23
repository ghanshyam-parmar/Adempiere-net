using Compiere.Apps;
using Compiere.Apps.Search;
using Compiere.Grid.Ed;
using Compiere.MiniGrid;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Model.Lookup;
using Compiere.Process;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps.Forms;

/// <summary>
/// "Create From" statement form: payment/bank-statement parameters on the shared <see cref="VCreateFromPanel"/> and the payment
/// selection rows loaded from <see cref="CreateFromStatement"/>. Port of
/// <c>org.compiere.apps.form.VCreateFromStatementUI</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <see cref="CreateFromStatement"/> and implements <c>FormPanel</c>, <c>ICreateFrom</c> and
/// <c>ActionListener</c>; the port implements <see cref="FormPanel"/> and <see cref="ICreateFrom"/> and maps the listener to
/// <see cref="ActionPerformed(string)"/>. Java marks the class <c>@Deprecated</c> (FR [ 441 ] moved the form to a smart
/// browse); the port keeps it for the same compatibility reason.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>BorderLayout</c> → <see cref="DockStyle"/>; <c>GridBagLayout</c>/<c>Insets</c> → a
/// <see cref="TableLayoutPanel"/> with the same 6x4 coordinates and <see cref="Control.Margin"/>.</item>
/// <item><c>JLabel</c> → <see cref="CLabel"/>; <c>CTextField</c>/<c>VLookup</c>/<c>VString</c>/<c>VNumber</c>/<c>VDate</c> are the
/// ported editors.</item>
/// <item><c>DefaultTableModel(data, headers)</c> + <c>miniTable.setModel(model)</c> → <see cref="LoadModel"/> (add columns once,
/// then write rows with <see cref="MiniTable.SetRowCount"/>/<see cref="MiniTable.SetValueAt"/>), the same substitute
/// <c>VCharge</c> uses.</item>
/// <item><c>addMiniTableSelectionListener</c>/<c>removeMiniTableSelectionListener</c> → the ported
/// <see cref="MiniTable.AddMiniTableSelectionListener"/>/<see cref="MiniTable.RemoveMiniTableSelectionListener"/> with the
/// panel's <see cref="VCreateFromPanel.RowSelected"/> callback.</item>
/// <item><c>refreshButton.setDefaultCapable(true)</c> has no WinForms counterpart and is dropped (documented by
/// <c>VCreateFromPanel</c>); <c>setMargin(Insets)</c> → <see cref="Control.Padding"/>; the button is registered with
/// <see cref="ConfirmPanel.AddComponent"/> (the port has no <c>addButton(JButton)</c>).</item>
/// <item><c>Env.getContextAsDate(ctx, windowNo, StatementDate)</c> (not ported) → the window context string is read with
/// <see cref="Env.GetContext(IDictionary{string,object?},int,string?)"/> and parsed with
/// <see cref="DateTime.TryParse(string?,out DateTime)"/>; an unparsable value leaves the date empty, as a missing Java value
/// did. (2026-12-17: <c>Env.GetContextAsDate</c> is now ported and used, so the local read/parse described above is
/// historical.)</item>
/// <item><c>MColumn.getColumn_ID</c> → <see cref="MColumn.GetColumn_ID"/>; <c>MPayment</c> column constants are the generated
/// ones.</item>
/// </list>
/// <para>The class has no constant and no nested type in Java.</para>
/// </remarks>
#pragma warning disable CS0618	//	Java base class is @Deprecated (FR [ 441 ]).
public class VCreateFromStatementUI : CreateFromStatement, FormPanel, ICreateFrom
{
    /// <summary>The hosting frame (Java <c>v_Container</c>).</summary>
    private FormFrame? m_container;

    /// <summary>Window number (Java <c>p_WindowNo</c>).</summary>
    private int m_windowNo;

    /// <summary>The create-from panel (Java <c>v_CreateFromPanel</c>).</summary>
    private readonly VCreateFromPanel m_createFromPanel;

    /// <summary>Bank account label (Java <c>bankAccountLabel</c>).</summary>
    private readonly CLabel m_bankAccountLabel = new();

    /// <summary>Bank account lookup (Java <c>bankAccountField</c>).</summary>
    protected VLookup? bankAccountField;

    /// <summary>Document number label (Java <c>documentNoLabel</c>).</summary>
    private readonly CLabel m_documentNoLabel = new(Msg.Translate(Env.GetCtx(), "DocumentNo"));

    /// <summary>Document number field (Java <c>documentNoField</c>).</summary>
    protected CTextField documentNoField = new(10);

    /// <summary>Document type label (Java <c>documentTypeLabel</c>).</summary>
    private readonly CLabel m_documentTypeLabel = new();

    /// <summary>Document type lookup (Java <c>documentTypeField</c>).</summary>
    protected VLookup? documentTypeField;

    /// <summary>Authorization label (Java <c>authorizationLabel</c>).</summary>
    private readonly CLabel m_authorizationLabel = new();

    /// <summary>Authorization field (Java <c>authorizationField</c>).</summary>
    protected VString authorizationField = new();

    /// <summary>Tender type label (Java <c>tenderTypeLabel</c>).</summary>
    private readonly CLabel m_tenderTypeLabel = new();

    /// <summary>Tender type lookup (Java <c>tenderTypeField</c>).</summary>
    protected VLookup? tenderTypeField;

    /// <summary>Amount-from label (Java <c>amtFromLabel</c>).</summary>
    private readonly CLabel m_amtFromLabel = new(Msg.Translate(Env.GetCtx(), "PayAmt"));

    /// <summary>Amount-from field (Java <c>amtFromField</c>).</summary>
    protected VNumber amtFromField = new("AmtFrom", false, false, true, DisplayType.Amount,
        Msg.Translate(Env.GetCtx(), "AmtFrom"));

    /// <summary>Amount-to label (Java <c>amtToLabel</c>).</summary>
    private readonly CLabel m_amtToLabel = new("-");

    /// <summary>Amount-to field (Java <c>amtToField</c>).</summary>
    protected VNumber amtToField = new("AmtTo", false, false, true, DisplayType.Amount,
        Msg.Translate(Env.GetCtx(), "AmtTo"));

    /// <summary>Business partner label (Java <c>BPartner_idLabel</c>).</summary>
    protected readonly CLabel BPartner_idLabel = new(Msg.Translate(Env.GetCtx(), "BPartner"));

    /// <summary>Business partner lookup (Java <c>bPartnerLookup</c>).</summary>
    protected VLookup? bPartnerLookup;

    /// <summary>
    /// Tooltip service of the parameter fields (the port's replacement for <c>setToolTipText</c>: a WinForms control has no
    /// tooltip property, tooltips are shown through a <see cref="ToolTip"/> provider).
    /// </summary>
    private readonly ToolTip m_toolTip = new();

    /// <summary>Date-from label (Java <c>dateFromLabel</c>).</summary>
    private readonly CLabel m_dateFromLabel = new(Msg.Translate(Env.GetCtx(), "DateTrx"));

    /// <summary>Date-from field (Java <c>dateFromField</c>).</summary>
    protected VDate dateFromField = new("DateFrom", false, false, true, DisplayType.Date,
        Msg.Translate(Env.GetCtx(), "DateFrom"));

    /// <summary>Date-to label (Java <c>dateToLabel</c>).</summary>
    private readonly CLabel m_dateToLabel = new("-");

    /// <summary>Date-to field (Java <c>dateToField</c>).</summary>
    protected VDate dateToField = new("DateTo", false, false, true, DisplayType.Date,
        Msg.Translate(Env.GetCtx(), "DateTo"));

    /// <summary>
    /// Creates the create-from panel (Java <c>VCreateFromStatementUI()</c>).
    /// </summary>
    public VCreateFromStatementUI()
    {
        m_createFromPanel = new VCreateFromPanel(this);
    }

    /// <summary>
    /// Initialises the lookups and loads the rows (Java <c>dynInit</c>).
    /// </summary>
    /// <returns><see langword="true"/> when initialised.</returns>
    public bool DynInit()
    {
        log.Config("");
        //Refresh button
        var refreshButton = ConfirmPanel.CreateRefreshButton(false);
        refreshButton.Padding = new Padding(10, 1, 10, 0);
        refreshButton.Click += (_, _) => ActionPerformed(ConfirmPanel.A_REFRESH);
        m_createFromPanel.GetConfirmPanel().AddComponent(refreshButton);
        //	Add to Main Form
        m_container?.GetContentPane()?.Controls.Add(m_createFromPanel);

        const int AD_Column_ID = 4917;        //  C_BankStatement.C_BankAccount_ID
        var lookup = MLookupFactory.Get(Env.GetCtx(), m_windowNo, 0, AD_Column_ID, DisplayType.TableDir);
        bankAccountField = new VLookup("C_BankAccount_ID", true, true, true, lookup);
        //  Set Default
        bankAccountField.SetValue(GetC_BankAccount_ID());
        //  initial Loading
        authorizationField = new VString("authorization", false, false, true, 10, 30, null, null);
        authorizationField.Click += (_, _) => ActionPerformed("Authorization");

        var lookupDocument = MLookupFactory.Get(Env.GetCtx(), m_windowNo, 0,
            MColumn.GetColumn_ID(MPayment.Table_Name, MPayment.COLUMNNAME_C_DocType_ID), DisplayType.TableDir);
        documentTypeField = new VLookup(MPayment.COLUMNNAME_C_DocType_ID, false, false, true, lookupDocument);
        documentTypeField.Click += (_, _) => ActionPerformed("DocumentType");

        var lookupTender = MLookupFactory.Get(Env.GetCtx(), m_windowNo, 0,
            MColumn.GetColumn_ID(MPayment.Table_Name, MPayment.COLUMNNAME_TenderType), DisplayType.List);
        tenderTypeField = new VLookup(MPayment.COLUMNNAME_TenderType, false, false, true, lookupTender);
        tenderTypeField.Click += (_, _) => ActionPerformed("TenderType");

        bPartnerLookup = new VLookup("C_BPartner_ID", false, false, true,
                MLookupFactory.Get(Env.GetCtx(), m_windowNo, 0, 3499, DisplayType.Search));

        //	Java: Env.getContextAsDate(ctx, windowNo, StatementDate); dateToField.setValue(date)
        dateToField.SetValue(Env.GetContextAsDate(Env.GetCtx(), m_windowNo, MBankStatement.COLUMNNAME_StatementDate));

        LoadBankAccount();

        return true;
    }

    /// <summary>
    /// Builds the parameter block (Java <c>jbInit</c>).
    /// </summary>
    private void JbInit()
    {
        m_bankAccountLabel.Text = Msg.Translate(Env.GetCtx(), "C_BankAccount_ID");
        m_authorizationLabel.Text = Msg.Translate(Env.GetCtx(), "R_AuthCode");

        m_documentTypeLabel.Text = Msg.Translate(Env.GetCtx(), "C_DocType_ID");
        m_tenderTypeLabel.Text = Msg.Translate(Env.GetCtx(), "TenderType");

        m_documentNoLabel.Text = Msg.Translate(Env.GetCtx(), "DocumentNo");
        m_dateFromLabel.Text = Msg.Translate(Env.GetCtx(), "DateTrx");
        m_toolTip.SetToolTip(dateFromField, Msg.Translate(Env.GetCtx(), "DateFrom"));
        m_dateToLabel.Text = "-";
        m_toolTip.SetToolTip(dateToField, Msg.Translate(Env.GetCtx(), "DateTo"));
        m_amtFromLabel.Text = Msg.Translate(Env.GetCtx(), "PayAmt");
        m_toolTip.SetToolTip(amtFromField, Msg.Translate(Env.GetCtx(), "AmtFrom"));
        m_amtToLabel.Text = "-";
        m_toolTip.SetToolTip(amtToField, Msg.Translate(Env.GetCtx(), "AmtTo"));

        //	Java (VCreateFromStatementUI.java): parameterPanel is a BorderLayout whose CENTER holds parameterBankPanel, a GridBagLayout.
        var parameterPanel = m_createFromPanel.GetParameterPanel();
        var parameterBankPanel = new Compiere.Swing.Layout.GridBagLayout();
        var parameterHost = new CPanel();
        parameterHost.SetLayout(parameterBankPanel);
        var parameterBorder = new Compiere.Swing.Layout.BorderLayout();
        parameterPanel.SetLayout(parameterBorder);
        parameterBorder.Add(parameterPanel, parameterHost, Compiere.Swing.Layout.BorderLayout.CENTER);

        AddField(parameterBankPanel, parameterHost, m_bankAccountLabel, 0, 0);
        AddField(parameterBankPanel, parameterHost, bankAccountField, 1, 0);
        AddField(parameterBankPanel, parameterHost, m_documentTypeLabel, 0, 1);
        AddField(parameterBankPanel, parameterHost, documentTypeField, 1, 1);
        AddField(parameterBankPanel, parameterHost, m_tenderTypeLabel, 0, 2);
        AddField(parameterBankPanel, parameterHost, tenderTypeField, 1, 2);
        AddField(parameterBankPanel, parameterHost, BPartner_idLabel, 0, 3);
        AddField(parameterBankPanel, parameterHost, bPartnerLookup, 1, 3);

        AddField(parameterBankPanel, parameterHost, m_documentNoLabel, 2, 0);
        AddField(parameterBankPanel, parameterHost, documentNoField, 3, 0);
        AddField(parameterBankPanel, parameterHost, m_authorizationLabel, 2, 1);
        AddField(parameterBankPanel, parameterHost, authorizationField, 3, 1);
        AddField(parameterBankPanel, parameterHost, m_amtFromLabel, 2, 2);
        AddField(parameterBankPanel, parameterHost, amtFromField, 3, 2);
        AddField(parameterBankPanel, parameterHost, m_amtToLabel, 4, 2);
        AddField(parameterBankPanel, parameterHost, amtToField, 5, 2);
        AddField(parameterBankPanel, parameterHost, m_dateFromLabel, 2, 3);
        AddField(parameterBankPanel, parameterHost, dateFromField, 3, 3);
        AddField(parameterBankPanel, parameterHost, m_dateToLabel, 4, 3);
        AddField(parameterBankPanel, parameterHost, dateToField, 5, 3);
    }

    /// <summary>
    /// Adds a control to the parameter grid (port of the Java <c>parameterBankPanel.add(control, GridBagConstraints)</c> calls).
    /// </summary>
    /// <param name="layout">the grid.</param>
    /// <param name="control">the control, or <see langword="null"/>.</param>
    /// <param name="column">the column.</param>
    /// <param name="row">the row.</param>
    private static void AddField(Compiere.Swing.Layout.GridBagLayout layout, CPanel parent, Control? control, int column, int row)
    {
        if (control is null)
        {
            return;
        }

        //	Java: labels EAST/NONE, fields WEST/HORIZONTAL, Insets(5) on both.
        var isLabel = control is CLabel;
        layout.Add(parent, control, new Compiere.Swing.Layout.GridBagConstraints(column, row, 1, 1, isLabel ? 0.0 : 1.0, 0.0,
            isLabel ? Compiere.Swing.Layout.GridBagConstraints.EAST : Compiere.Swing.Layout.GridBagConstraints.WEST,
            isLabel ? Compiere.Swing.Layout.GridBagConstraints.NONE : Compiere.Swing.Layout.GridBagConstraints.HORIZONTAL,
            new Padding(5), 0, 0));
    }

    /// <summary>
    /// Handles the panel actions (Java <c>actionPerformed</c>).
    /// </summary>
    /// <param name="actionCommand">the Java action command.</param>
    public void ActionPerformed(string actionCommand)
    {
        log.Config("Action=" + actionCommand);
        if (actionCommand == ConfirmPanel.A_REFRESH)
        {
            LoadBankAccount();
            m_createFromPanel.TableChanged(null);
        }
    }

    /// <summary>
    /// Loads the payment rows for the parameter values (Java <c>loadBankAccount</c>).
    /// </summary>
    private void LoadBankAccount()
    {
        LoadTableOIS(GetBankData(documentNoField.Text, bPartnerLookup?.GetValue(), dateFromField.GetValue(),
            dateToField.GetValue(), amtFromField.GetValue(), amtToField.GetValue(), documentTypeField?.GetValue(),
            tenderTypeField?.GetValue(), authorizationField.Text));
    }

    /// <summary>
    /// Fills the mini table with the payment rows (Java <c>loadTableOIS</c>).
    /// </summary>
    /// <param name="data">the rows.</param>
    private void LoadTableOIS(List<List<object?>> data)
    {
        var miniTable = m_createFromPanel.GetMiniTable();
        //  Remove previous listeners
        miniTable.RemoveMiniTableSelectionListener(OnRowSelected);
        //  Set Model
        LoadModel(miniTable, data, GetOISColumnNames());
        //
        ConfigureMiniTable(miniTable);
        miniTable.AddMiniTableSelectionListener(OnRowSelected);
    }

    /// <summary>
    /// Loads the rows and the column headers into the mini table (substitute for the Java <c>DefaultTableModel</c>).
    /// </summary>
    /// <param name="miniTable">the table.</param>
    /// <param name="data">the rows.</param>
    /// <param name="columnNames">the headers.</param>
    private static void LoadModel(MiniTable miniTable, List<List<object?>> data, List<string> columnNames)
    {
        if (miniTable.GetColumnCount() == 0)
        {
            foreach (var columnName in columnNames)
            {
                miniTable.AddColumn(columnName);
            }
        }

        miniTable.SetRowCount(0);
        miniTable.SetRowCount(data.Count);
        for (var row = 0; row < data.Count; row++)
        {
            var line = data[row];
            for (var column = 0; column < line.Count; column++)
            {
                miniTable.SetValueAt(line[column], row, column);
            }
        }
    }

    /// <summary>
    /// The row-selection callback forwarded to the create-from panel (the ported listener delegate).
    /// </summary>
    /// <param name="e">the row-selection event.</param>
    private void OnRowSelected(MiniTable.RowSelectionEvent e) => m_createFromPanel.RowSelected(e);

    /// <summary>
    /// Totals the checked rows and reports them in the status line (Java <c>info</c>).
    /// </summary>
    /// <returns>always <see langword="true"/>, as in Java.</returns>
    public bool Info()
    {
        //	Valid null
        if (m_createFromPanel is null)
        {
            return false;
        }

        var format = DisplayType.GetNumberFormat(DisplayType.Amount);

        var total = 0m;
        var miniTable = m_createFromPanel.GetMiniTable();
        var rows = miniTable.GetRowCount();
        var count = 0;
        for (var i = 0; i < rows; i++)
        {
            if (miniTable.GetValueAt(i, 0) is bool selected && selected)
            {
                total += (decimal?)miniTable.GetValueAt(i, 4) ?? 0m;
                count++;
            }
        }

        m_createFromPanel.SetStatusLine(count, Msg.GetMsg(Env.GetCtx(), "Sum") + "  " + format.Format(total));
        //	Default return true for update panel from it method
        return true;
    }

    /// <summary>
    /// Initialises the form (Java <c>init</c>).
    /// </summary>
    /// <param name="WindowNo">the window number.</param>
    /// <param name="frame">the hosting frame.</param>
    public void Init(int WindowNo, FormFrame frame)
    {
        m_windowNo = WindowNo;
        m_container = frame;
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
            log.Severe("VCreateFromStatementUI.init: " + e);
        }
    }

    /// <summary>
    /// Disposes the form (Java <c>dispose</c>).
    /// </summary>
    public void Dispose()
    {
        if (m_container is not null)
        {
            m_container.Dispose();
        }

        m_container = null;
    }

    /// <summary>
    /// The window number of the form (Java <c>getWindowNo</c>).
    /// </summary>
    /// <returns>the window number.</returns>
    public int GetWindowNo() => m_windowNo;
}
#pragma warning restore CS0618
