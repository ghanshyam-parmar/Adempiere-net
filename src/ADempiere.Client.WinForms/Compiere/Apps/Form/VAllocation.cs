using System.Globalization;
using Adempiere.Plaf;
using Compiere.Apps;
using Compiere.Apps.Search;
using Compiere.Grid.Ed;
using Compiere.MiniGrid;
using Compiere.Model.Lookup;
using Compiere.Plaf;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps.Forms;

/// <summary>
/// Manual payment-allocation window: parameter area (business partner, date, currency, organisation, AR/AP filter), the
/// payment and invoice tables and the allocation footer (difference, charge, organisation, description, confirm buttons).
/// Port of <c>org.compiere.apps.form.VAllocation</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <see cref="Allocation"/> and implements <c>FormPanel</c>, <c>ActionListener</c>,
/// <c>TableModelListener</c> and <c>VetoableChangeListener</c>. The port extends <see cref="Allocation"/>, implements
/// <see cref="FormPanel"/> and <see cref="IVetoableChangeListener"/>, and exposes the two listener callbacks as methods
/// (<see cref="ActionPerformed"/>, <see cref="TableChanged"/>) because C# uses delegates/events instead of listener
/// interfaces.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>BorderLayout</c> → <see cref="DockStyle"/>: the parameter panel is top-docked (auto-sized), the split pane
/// fills and the allocation footer is bottom-docked, exactly the Java NORTH/CENTER/SOUTH arrangement. The Java
/// <c>paymentLayout</c>/<c>invoiceLayout</c> (label north, scroll pane centre, info south) become the same dock values on
/// the two split-pane panels.</item>
/// <item><c>GridBagLayout</c> + <c>GridBagConstraints</c> → a <see cref="TableLayoutPanel"/> with the same explicit
/// rows/columns; <c>Insets</c> → <see cref="Control.Margin"/>; the cell anchors (EAST/WEST/CENTER) are reproduced with
/// <see cref="Control.Dock"/> = <see cref="DockStyle.Fill"/> plus the label/text alignment. Cells that Java left empty
/// stay empty in the table layout.</item>
/// <item><c>JSplitPane</c> (vertical split, continuous layout, divider at 110) → <see cref="SplitContainer"/> with
/// <see cref="Orientation.Horizontal"/> and <see cref="SplitContainer.SplitterDistance"/> 110;
/// <c>setContinuousLayout</c> is WinForms' default behaviour and <c>BorderFactory.createEtchedBorder()</c> becomes the
/// split container's <see cref="BorderStyle.Fixed3D"/>.</item>
/// <item><c>JLabel</c> → <see cref="CLabel"/>; <c>setHorizontalAlignment(RIGHT)</c>/<c>setHorizontalTextPosition</c> →
/// <see cref="Label.TextAlign"/> (the text position has no counterpart and is dropped);
/// <c>setRequestFocusEnabled</c> has no counterpart and is dropped.</item>
/// <item><c>JScrollPane</c> → <see cref="CScrollPane"/>; <c>getViewport().add(table, null)</c> becomes the viewport's
/// control collection; <c>setPreferredSize(Dimension)</c> → <see cref="Control.MinimumSize"/> (the split pane sizes the
/// tables).</item>
/// <item><c>JCheckBox</c> → <see cref="CCheckBox"/>; <c>setSelected</c>/<c>isSelected</c> → <see cref="CheckBox.Checked"/>
/// and <c>addActionListener(this)</c> → <see cref="CheckBox.CheckedChanged"/>.</item>
/// <item><c>JTextField</c> → <see cref="CTextField"/>; <c>setColumns</c> → <see cref="CTextField.SetColumns"/>,
/// <c>setEditable(false)</c> → <see cref="CTextField.SetReadWrite(bool)"/>, <c>setHorizontalAlignment(RIGHT)</c> →
/// <see cref="TextBox.TextAlign"/>, <c>setBackground(Color)</c> → <see cref="Control.BackColor"/>.</item>
/// <item><c>TableModelListener</c>/<c>TableModelEvent</c>/<c>DefaultTableModel</c> have no port: the ported
/// <see cref="MiniTable"/> is a <see cref="CTable"/> without a table model. The model of Java's
/// <c>new DefaultTableModel(data, columnNames)</c> is built with <see cref="MiniTable.AddColumn"/> plus
/// <see cref="MiniTable.SetRowCount"/>/<see cref="MiniTable.SetValueAt"/> (the private <see cref="FillTable"/>), and the
/// change listener is the <see cref="DataGridView.CellValueChanged"/> event wired to <see cref="TableChanged"/> (the Java
/// event's source/row/column are passed explicitly; every WinForms cell change is an <c>UPDATE</c>). The
/// <c>tableChanged</c> entry point is kept for callers that want to drive the recalculation directly.</item>
/// <item><c>VetoableChangeListener</c> → <see cref="IVetoableChangeListener"/> and
/// <see cref="VetoableChange"/>; <c>PropertyChangeEvent.getPropertyName/getNewValue</c> →
/// <see cref="PropertyChangeEvent.PropertyName"/>/<see cref="PropertyChangeEvent.NewValue"/>.</item>
/// <item><c>MLookupFactory.get(ctx, windowNo, 0, AD_Column_ID, displayType)</c> →
/// <see cref="MLookupFactory.Get(IDictionary{string,object?},int,int,int,int)"/>; <c>VLookup</c>/<c>VDate</c> are the
/// ported editors (<see cref="VLookup"/>, <see cref="VDate"/>) and <c>getDisplay</c>/<c>setValue</c> keep their Java
/// names as <see cref="VLookup.GetDisplay"/>/<see cref="VLookup.SetValue"/>.</item>
/// <item><c>Env.getContextAsDate(ctx, "#Date")</c> → the ported
/// <see cref="Env.GetContextAsDate(IDictionary{string,object?},string?)"/>. (Historical note: it was implemented
/// locally — reported as a gap).</item>
/// <item><c>Trx.run(new TrxRunnable(){ run(trxName) })</c> → <see cref="Trx.Run(Action{string})"/> with a typed
/// <see cref="Action{T}"/> local (the two <c>Run</c> overloads are otherwise ambiguous for a lambda).</item>
/// <item>Java's 4-argument <c>ADialog.error(WindowNo, parent, AD_Message, detail)</c> is not declared by the ported
/// <see cref="ADialog"/>; the private <see cref="ShowError"/> helper folds the detail into the translated text and calls
/// <see cref="ADialog.Error(int,IWin32Window?,string?)"/> (the same substitution as <c>VCreateFromPanel</c>).</item>
/// <item><c>JCheckBox.setToolTipText(...)</c> → the WinForms <see cref="ToolTip"/> provider (see <see cref="m_toolTip"/>),
/// because <see cref="CCheckBox"/> exposes no writable tooltip property.</item>
/// <item><c>CompiereColor.setBackground(panel)</c> → <see cref="CompiereColor.SetBackground(Control)"/>;
/// <c>dispose()</c> keeps its Java name as <see cref="Dispose"/>.</item>
/// </list>
/// <para>Java's <c>init</c> is <see cref="Init"/>; the class has no constant and no nested type in Java.</para>
/// </remarks>
public class VAllocation : Allocation, FormPanel, IVetoableChangeListener
{
    /// <summary>The form's content panel (Java <c>panel</c>).</summary>
    private readonly CPanel m_panel = new();

    /// <summary>The hosting form frame (Java <c>frame</c>).</summary>
    private FormFrame? m_frame;

    /// <summary>Main panel (Java <c>mainPanel</c>).</summary>
    private readonly CPanel m_mainPanel = new();

    /// <summary>Parameter panel (Java <c>parameterPanel</c>).</summary>
    private readonly CPanel m_parameterPanel = new();

    /// <summary>Allocation footer panel (Java <c>allocationPanel</c>).</summary>
    private readonly CPanel m_allocationPanel = new();

    /// <summary>Parameter layout (Java <c>parameterLayout</c>, a <c>GridBagLayout</c>).</summary>
    private readonly TableLayoutPanel m_parameterLayout = new();

    /// <summary>Business partner label (Java <c>bpartnerLabel</c>).</summary>
    private readonly CLabel m_bpartnerLabel = new();

    /// <summary>Business partner lookup (Java <c>bpartnerSearch</c>).</summary>
    private VLookup? m_bpartnerSearch;

    /// <summary>Invoice table (Java <c>invoiceTable</c>).</summary>
    private readonly MiniTable m_invoiceTable = new();

    /// <summary>Payment table (Java <c>paymentTable</c>).</summary>
    private readonly MiniTable m_paymentTable = new();

    /// <summary>Vertical split pane of the two tables (Java <c>infoPanel</c>).</summary>
    private readonly SplitContainer m_infoPanel = new();

    /// <summary>Payment panel (Java <c>paymentPanel</c>).</summary>
    private readonly CPanel m_paymentPanel = new();

    /// <summary>Invoice panel (Java <c>invoicePanel</c>).</summary>
    private readonly CPanel m_invoicePanel = new();

    /// <summary>Payment label (Java <c>paymentLabel</c>).</summary>
    private readonly CLabel m_paymentLabel = new();

    /// <summary>Invoice label (Java <c>invoiceLabel</c>).</summary>
    private readonly CLabel m_invoiceLabel = new();

    /// <summary>Payment summary label (Java <c>paymentInfo</c>).</summary>
    private readonly CLabel m_paymentInfo = new();

    /// <summary>Invoice summary label (Java <c>invoiceInfo</c>).</summary>
    private readonly CLabel m_invoiceInfo = new();

    /// <summary>Payment scroll pane (Java <c>paymentScrollPane</c>).</summary>
    private readonly CScrollPane m_paymentScrollPane = new();

    /// <summary>Invoice scroll pane (Java <c>invoiceScrollPane</c>).</summary>
    private readonly CScrollPane m_invoiceScrollPane = new();

    /// <summary>Allocation layout (Java <c>allocationLayout</c>, a <c>GridBagLayout</c>).</summary>
    private readonly TableLayoutPanel m_allocationLayout = new();

    /// <summary>Difference label (Java <c>differenceLabel</c>).</summary>
    private readonly CLabel m_differenceLabel = new();

    /// <summary>Difference field (Java <c>differenceField</c>).</summary>
    private readonly CTextField m_differenceField = new();

    /// <summary>Currency label (Java <c>currencyLabel</c>).</summary>
    private readonly CLabel m_currencyLabel = new();

    /// <summary>Currency lookup (Java <c>currencyPick</c>).</summary>
    private VLookup? m_currencyPick;

    /// <summary>Multi-currency check box (Java <c>multiCurrency</c>).</summary>
    private readonly CCheckBox m_multiCurrency = new();

    /// <summary>Charge label (Java <c>chargeLabel</c>).</summary>
    private readonly CLabel m_chargeLabel = new();

    /// <summary>Charge lookup (Java <c>chargePick</c>).</summary>
    private VLookup? m_chargePick;

    /// <summary>Write organisation label (Java <c>orgWriteLabel</c>).</summary>
    private readonly CLabel m_orgWriteLabel = new();

    /// <summary>Write organisation lookup (Java <c>orgWritePick</c>).</summary>
    private VLookup? m_orgWritePick;

    /// <summary>Description label (Java <c>descriptionLabel</c>).</summary>
    private readonly CLabel m_descriptionLabel = new();

    /// <summary>Description field (Java <c>descriptionField</c>).</summary>
    private readonly CTextField m_descriptionField = new();

    /// <summary>Allocation currency label (Java <c>allocCurrencyLabel</c>).</summary>
    private readonly CLabel m_allocCurrencyLabel = new();

    /// <summary>Status bar (Java <c>statusBar</c>).</summary>
    private readonly StatusBar m_statusBar = new();

    /// <summary>Date label (Java <c>dateLabel</c>).</summary>
    private readonly CLabel m_dateLabel = new();

    /// <summary>Date field (Java <c>dateField</c>).</summary>
    private readonly VDate m_dateField = new();

    /// <summary>Auto write-off check box (Java <c>autoWriteOff</c>).</summary>
    private readonly CCheckBox m_autoWriteOff = new();

    /// <summary>
    /// Tooltip service of the parameter editors (the port's replacement for <c>setToolTipText</c>: a WinForms control has
    /// no tooltip property, tooltips are shown through a <see cref="ToolTip"/> provider).
    /// </summary>
    private readonly ToolTip m_toolTip = new();

    /// <summary>Organisation filter label (Java <c>organizationLabel</c>).</summary>
    private readonly CLabel m_organizationLabel = new();

    /// <summary>Organisation filter lookup (Java <c>organizationPick</c>).</summary>
    private VLookup? m_organizationPick;

    /// <summary>AR/AP filter label (Java <c>aparLabel</c>).</summary>
    private readonly CLabel m_aparLabel = new();

    /// <summary>AR/AP filter lookup (Java <c>aparPick</c>).</summary>
    private VLookup? m_aparPick;

    /// <summary>Confirm panel (Java <c>confirmPanel</c>).</summary>
    private readonly ConfirmPanel m_confirmPanel = new(true);

    /// <summary>Re-entrancy guard of the table-change handler (Java relied on the model's own event ordering).</summary>
    private bool m_handlingTableChange;

    /// <summary>
    /// Initialises the panel (Java <c>init</c>).
    /// </summary>
    /// <param name="windowNo">the window number.</param>
    /// <param name="frame">the hosting form frame.</param>
    public void Init(int windowNo, FormFrame frame)
    {
        SetWindowNo(windowNo);
        m_frame = frame;
        try
        {
            base.DynInit();
            SetFromPO(frame.GetProcessInfo());
            DynInit();
            JbInit();
            if (IsFromParent())
            {
                LoadBPartner();
                SetDefaultRecord(m_paymentTable, m_invoiceTable);
            }
            else
            {
                Calculate();
            }

            var contentPane = frame.GetContentPane();
            if (contentPane is not null)
            {
                contentPane.Controls.Add(m_mainPanel);
                contentPane.Controls.Add(m_statusBar);
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, string.Empty, e);
        }
    }   //	init

    /// <summary>
    /// Builds the UI (Java <c>jbInit</c>).
    /// </summary>
    private void JbInit()
    {
        CompiereColor.SetBackground(m_panel);

        //	Add
        m_confirmPanel.AddActionListener(OnActionPerformed);
        m_confirmPanel.WireButton(m_confirmPanel.GetOKButton(), ConfirmPanel.A_OK);
        m_confirmPanel.WireButton(m_confirmPanel.GetCancelButton(), ConfirmPanel.A_CANCEL);
        //
        m_paymentTable.SetMultiSelection(true);  // Should be performed before the class is set.
        m_invoiceTable.SetMultiSelection(true);  // Should be performed before the class is set.
        //
        m_mainPanel.Dock = DockStyle.Fill;

        //	Date row
        m_dateLabel.Text = Msg.GetMsg(Env.GetCtx(), "Date");
        m_dateLabel.ToolTipText = Msg.GetMsg(Env.GetCtx(), "AllocDate", false);
        m_autoWriteOff.Checked = false;
        m_autoWriteOff.Text = Msg.GetMsg(Env.GetCtx(), "AutoWriteOff", true);
        m_toolTip.SetToolTip(m_autoWriteOff, Msg.GetMsg(Env.GetCtx(), "AutoWriteOff", false));
        //
        m_parameterPanel.Dock = DockStyle.Top;
        m_parameterPanel.AutoSize = true;
        m_parameterPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        m_parameterPanel.Controls.Add(m_parameterLayout);
        m_allocationPanel.Dock = DockStyle.Bottom;
        m_allocationPanel.AutoSize = true;
        m_allocationPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        m_allocationPanel.Controls.Add(m_allocationLayout);
        //
        m_bpartnerLabel.Text = Msg.Translate(Env.GetCtx(), "C_BPartner_ID");
        m_paymentLabel.Text = " " + Msg.Translate(Env.GetCtx(), "C_Payment_ID");
        m_invoiceLabel.Text = " " + Msg.Translate(Env.GetCtx(), "C_Invoice_ID");

        m_paymentPanel.Dock = DockStyle.Fill;
        m_invoicePanel.Dock = DockStyle.Fill;
        m_invoiceInfo.TextAlign = ContentAlignment.MiddleRight;
        m_invoiceInfo.Text = ".";
        m_paymentInfo.TextAlign = ContentAlignment.MiddleRight;
        m_paymentInfo.Text = ".";
        m_chargeLabel.Text = Msg.Translate(Env.GetCtx(), "C_Charge_ID");
        m_chargeLabel.ToolTipText = Msg.GetMsg(Env.GetCtx(), "ChargeDifference", false);
        m_orgWriteLabel.Text = Msg.Translate(Env.GetCtx(), "AD_Org_ID");
        m_descriptionLabel.Text = Msg.GetMsg(Env.GetCtx(), "Description");
        m_descriptionField.SetColumns(20);
        m_differenceLabel.Text = Msg.GetMsg(Env.GetCtx(), "Difference");
        m_differenceField.BackColor = AdempierePLAF.GetFieldBackground_Inactive();
        m_differenceField.SetReadWrite(false);
        m_differenceField.Text = "0";
        m_differenceField.SetColumns(8);
        m_differenceField.TextAlign = HorizontalAlignment.Right;
        m_currencyLabel.Text = Msg.Translate(Env.GetCtx(), "C_Currency_ID");
        m_multiCurrency.Text = Msg.GetMsg(Env.GetCtx(), "MultiCurrency");
        m_multiCurrency.Checked = IsDefaultMultiCurrency();
        m_multiCurrency.CheckedChanged += (_, _) => LoadBPartner();
        m_allocCurrencyLabel.Text = ".";
        m_paymentScrollPane.MinimumSize = new Size(200, 200);
        m_invoiceScrollPane.MinimumSize = new Size(200, 200);

        //	Parameter area: Java's GridBagConstraints grid, row by row.
        ConfigureParameterLayout();

        //	Allocation footer
        ConfigureAllocationLayout();

        //	Payment / invoice panels
        m_paymentLabel.Dock = DockStyle.Top;
        m_paymentInfo.Dock = DockStyle.Bottom;
        m_paymentScrollPane.Dock = DockStyle.Fill;
        m_paymentScrollPane.GetViewport().Controls.Add(m_paymentTable);
        m_paymentPanel.Controls.Add(m_paymentScrollPane);
        m_paymentPanel.Controls.Add(m_paymentLabel);
        m_paymentPanel.Controls.Add(m_paymentInfo);

        m_invoiceLabel.Dock = DockStyle.Top;
        m_invoiceInfo.Dock = DockStyle.Bottom;
        m_invoiceScrollPane.Dock = DockStyle.Fill;
        m_invoiceScrollPane.GetViewport().Controls.Add(m_invoiceTable);
        m_invoicePanel.Controls.Add(m_invoiceScrollPane);
        m_invoicePanel.Controls.Add(m_invoiceLabel);
        m_invoicePanel.Controls.Add(m_invoiceInfo);

        //	Split pane
        m_infoPanel.Dock = DockStyle.Fill;
        m_infoPanel.Orientation = Orientation.Horizontal;
        m_infoPanel.BorderStyle = BorderStyle.Fixed3D;
        m_infoPanel.Panel1.Controls.Add(m_paymentPanel);
        m_infoPanel.Panel2.Controls.Add(m_invoicePanel);
        m_infoPanel.SplitterDistance = 110;

        //	Tables report their changes to the view (Java's TableModelListener).
        m_paymentTable.CellValueChanged += (_, e) => OnCellValueChanged(m_paymentTable, e);
        m_invoiceTable.CellValueChanged += (_, e) => OnCellValueChanged(m_invoiceTable, e);

        //	Java BorderLayout: NORTH parameter area, CENTER split pane, SOUTH allocation footer.
        m_mainPanel.Controls.Add(m_infoPanel);
        m_mainPanel.Controls.Add(m_parameterPanel);
        m_mainPanel.Controls.Add(m_allocationPanel);

        //	Java adds statusBar to the content pane's SOUTH; the port docks it there as well.
        m_statusBar.Dock = DockStyle.Bottom;
        m_panel.Dock = DockStyle.Fill;
        m_panel.Controls.Add(m_mainPanel);
    }   //  jbInit

    /// <summary>
    /// Builds the parameter grid (Java's <c>parameterPanel</c> <c>GridBagLayout</c>).
    /// </summary>
    private void ConfigureParameterLayout()
    {
        m_parameterLayout.Dock = DockStyle.Fill;
        m_parameterLayout.AutoSize = true;
        m_parameterLayout.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        m_parameterLayout.ColumnCount = 6;
        for (var column = 0; column < m_parameterLayout.ColumnCount; column++)
        {
            m_parameterLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        }

        m_parameterLayout.RowCount = 3;
        AddParameterCell(m_organizationLabel, 4, 0);
        AddParameterCell(m_organizationPick, 5, 0);
        AddParameterCell(m_aparLabel, 4, 1);
        AddParameterCell(m_aparPick, 5, 1);
        AddParameterCell(m_bpartnerLabel, 0, 0);
        AddParameterCell(m_bpartnerSearch, 1, 0);
        AddParameterCell(m_dateLabel, 2, 0);
        AddParameterCell(m_dateField, 3, 0);
        AddParameterCell(m_currencyLabel, 0, 1);
        AddParameterCell(m_currencyPick, 1, 1);
        AddParameterCell(m_multiCurrency, 3, 1);
        AddParameterCell(m_autoWriteOff, 1, 2);

        m_organizationLabel.Text = Msg.Translate(Env.GetCtx(), "AD_Org_ID");
        m_aparLabel.Text = Msg.Translate(Env.GetCtx(), "APAR");
    }

    /// <summary>
    /// Builds the allocation footer grid (Java's <c>allocationPanel</c> <c>GridBagLayout</c>).
    /// </summary>
    private void ConfigureAllocationLayout()
    {
        m_allocationLayout.Dock = DockStyle.Fill;
        m_allocationLayout.AutoSize = true;
        m_allocationLayout.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        m_allocationLayout.ColumnCount = 11;
        for (var column = 0; column < m_allocationLayout.ColumnCount; column++)
        {
            m_allocationLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        }

        m_allocationLayout.RowCount = 1;
        AddAllocationCell(m_differenceLabel, 0);
        AddAllocationCell(m_allocCurrencyLabel, 1);
        AddAllocationCell(m_differenceField, 2);
        AddAllocationCell(m_chargeLabel, 3);
        AddAllocationCell(m_chargePick, 4);
        AddAllocationCell(m_orgWriteLabel, 5);
        AddAllocationCell(m_orgWritePick, 6);
        AddAllocationCell(m_descriptionLabel, 7);
        AddAllocationCell(m_descriptionField, 8);
        AddAllocationCell(m_confirmPanel, 10);
    }

    /// <summary>Adds a control to a parameter-grid cell.</summary>
    /// <param name="control">the control (may be <see langword="null"/>).</param>
    /// <param name="column">the column.</param>
    /// <param name="row">the row.</param>
    private void AddParameterCell(Control? control, int column, int row)
    {
        if (control is null)
        {
            return;
        }

        control.Margin = new Padding(5, 5, 5, 5);
        m_parameterLayout.Controls.Add(control, column, row);
    }

    /// <summary>Adds a control to an allocation-footer cell.</summary>
    /// <param name="control">the control (may be <see langword="null"/>).</param>
    /// <param name="column">the column.</param>
    private void AddAllocationCell(Control? control, int column)
    {
        if (control is null)
        {
            return;
        }

        control.Margin = new Padding(5, 5, 5, 5);
        m_allocationLayout.Controls.Add(control, column, 0);
    }

    /// <summary>
    /// Disposes the hosting frame (Java <c>dispose</c>).
    /// </summary>
    public void Dispose()
    {
        m_frame?.Dispose();
        m_frame = null;
    }   //	dispose

    /// <summary>
    /// Builds the lookups (Java <c>dynInit</c>, declared <c>throws Exception</c>; the port has no checked exceptions).
    /// </summary>
    public override void DynInit()
    {
        //  Currency
        var adColumnId = 3505;    //  C_Invoice.C_Currency_ID
        var lookupCur = MLookupFactory.Get(Env.GetCtx(), GetWindowNo(), 0, adColumnId, DisplayType.TableDir);
        m_currencyPick = new VLookup("C_Currency_ID", true, false, true, lookupCur);
        m_currencyPick.SetValue(CurrencyId);
        m_currencyPick.AddVetoableChangeListener(this);

        // Organization filter selection
        adColumnId = 839; //C_Period.AD_Org_ID (needed to allow org 0)
        var lookupOrg = MLookupFactory.Get(Env.GetCtx(), GetWindowNo(), 0, adColumnId, DisplayType.TableDir);
        m_organizationPick = new VLookup("AD_Org_ID", true, false, true, lookupOrg);
        m_organizationPick.SetValue(OrgId);
        m_organizationPick.AddVetoableChangeListener(this);

        //  BPartner
        adColumnId = 3499;        //  C_Invoice.C_BPartner_ID
        var lookupBP = MLookupFactory.Get(Env.GetCtx(), GetWindowNo(), 0, adColumnId, DisplayType.Search);
        m_bpartnerSearch = new VLookup("C_BPartner_ID", true, false, true, lookupBP);
        m_bpartnerSearch.AddVetoableChangeListener(this);
        if (BPartnerId > 0)
        {
            m_bpartnerSearch.SetValue(BPartnerId);
        }

        if (IsFromParent())
        {
            m_bpartnerSearch.SetReadWrite(false);
        }

        //  Translation
        m_statusBar.SetStatusLine(Msg.GetMsg(Env.GetCtx(), "AllocateStatus"));
        m_statusBar.SetStatusDB(string.Empty);

        //  Date set to Login Date
        m_dateField.SetValue(Env.GetContextAsDate(Env.GetCtx(), "#Date"));
        m_dateField.AddVetoableChangeListener(this);

        adColumnId = 61804; // C_AllocationLine.C_Charge_ID

        var lookupCharge = MLookupFactory.Get(Env.GetCtx(), GetWindowNo(), 0, adColumnId, DisplayType.TableDir);
        m_chargePick = new VLookup("C_Charge_ID", false, false, true, lookupCharge);
        m_chargePick.SetValue(ChargeId);
        m_chargePick.AddVetoableChangeListener(this);

        // Organization filter selection
        adColumnId = 3863; //C_Period.AD_Org_ID
        var lookupOrgWrite = MLookupFactory.Get(Env.GetCtx(), GetWindowNo(), 0, adColumnId, DisplayType.TableDir);
        m_orgWritePick = new VLookup("AD_OrgTrx_ID", false, false, true, lookupOrgWrite);
        m_orgWritePick.AddVetoableChangeListener(this);

        //	APAR
        adColumnId = 14082;    //  T_InvoiceGL.APAR
        var lookupAPAR = MLookupFactory.Get(Env.GetCtx(), GetWindowNo(), 0, adColumnId, DisplayType.List);
        m_aparPick = new VLookup("APAR", true, false, true, lookupAPAR);
        m_aparPick.SetValue(APAR_A);
        m_aparPick.AddVetoableChangeListener(this);
    }   //  dynInit

    /**************************************************************************
     *  Action Listener.
     *  - MultiCurrency
     *  - Allocate
     */

    /// <summary>
    /// Handles the panel's action commands (Java <c>actionPerformed</c>). The Multi-currency check box is wired through
    /// its <c>CheckedChanged</c> event, so only OK and Cancel arrive here.
    /// </summary>
    /// <param name="actionCommand">the Java action command.</param>
    public void ActionPerformed(string actionCommand)
    {
        log.Config(string.Empty);
        //	Allocate
        if (actionCommand == ConfirmPanel.A_CANCEL)
        {
            Dispose();
        }
        else if (actionCommand == ConfirmPanel.A_OK)
        {
            m_confirmPanel.GetOKButton().Enabled = false;
            Description = m_descriptionField.Text;
            SaveData();
        }
    }   //  actionPerformed

    /// <summary>
    /// Recalculates the totals after a table change (Java <c>tableChanged</c>).
    /// </summary>
    /// <param name="table">the table that changed (Java's event source, the model).</param>
    /// <param name="row">the first changed row, or -1 for a non-update event.</param>
    /// <param name="col">the changed column, or -1 for a non-update event.</param>
    public void TableChanged(MiniTable table, int row, int col)
    {
        var isUpdate = row >= 0 && col >= 0;

        //  Not a table update
        if (!isUpdate)
        {
            Calculate();
            return;
        }

        if (m_handlingTableChange)
        {
            return;
        }

        m_handlingTableChange = true;
        try
        {
            var isInvoice = ReferenceEquals(table, m_invoiceTable);
            var isAutoWriteOff = m_autoWriteOff.Checked;

            var msg = WriteOff(row, col, isInvoice, m_paymentTable, m_invoiceTable, isAutoWriteOff);
            if (!string.IsNullOrEmpty(msg))
            {
                ADialog.Warn(GetWindowNo(), m_panel, "AllocationWriteOffWarn");
            }

            Calculate();
        }
        finally
        {
            m_handlingTableChange = false;
        }
    }   //  tableChanged

    /// <summary>
    /// Cell-change handler of the two tables (Java's <c>TableModelListener</c> registration).
    /// </summary>
    /// <param name="table">the table.</param>
    /// <param name="e">the cell event.</param>
    private void OnCellValueChanged(MiniTable table, DataGridViewCellEventArgs e)
    {
        TableChanged(table, e.RowIndex, e.ColumnIndex);
    }

    /// <summary>
    /// Reacts to a lookup/date change (Java <c>vetoableChange</c>).
    /// </summary>
    /// <param name="e">the change event.</param>
    public void VetoableChange(PropertyChangeEvent e)
    {
        var name = e.PropertyName;
        var value = e.NewValue;
        log.Config(name + "=" + value);

        if (value is null)
        {
            return;
        }

        // Organization
        if (name == "AD_Org_ID")
        {
            SetAD_Org_ID(Convert.ToInt32(value, CultureInfo.InvariantCulture));
            LoadBPartner();
        }
        else if (name == "C_Charge_ID")
        {
            ChargeId = Convert.ToInt32(value, CultureInfo.InvariantCulture);
            SetAllocateButton();
        }
        else if (name == "AD_OrgTrx_ID")
        {
            OrgWriteId = Convert.ToInt32(value, CultureInfo.InvariantCulture);
        }

        //  BPartner
        if (name == "C_BPartner_ID")
        {
            m_bpartnerSearch?.SetValue(value);
            BPartnerId = Convert.ToInt32(value, CultureInfo.InvariantCulture);
            LoadBPartner();
        }
        //	Currency
        else if (name == "C_Currency_ID")
        {
            CurrencyId = Convert.ToInt32(value, CultureInfo.InvariantCulture);
            LoadBPartner();
        }
        //	Date for Multi-Currency
        else if (name == "Date" && m_multiCurrency.Checked)
        {
            LoadBPartner();
        }
        else if (name == "APAR")
        {
            var text = value.ToString() ?? string.Empty;
            Apar = text.Length == 0 ? APAR_A : text;
            LoadBPartner();
        }
    }   //  vetoableChange

    /// <summary>
    /// Reloads both tables for the current partner, currency and date (Java <c>loadBPartner</c>).
    /// </summary>
    public void LoadBPartner()
    {
        CheckBPartner();

        var data = GetPaymentData(m_multiCurrency.Checked, m_dateField.GetValue(), m_paymentTable);
        var columnNames = GetPaymentColumnNames(m_multiCurrency.Checked);

        //  Set Model
        FillTable(m_paymentTable, columnNames, data);
        SetPaymentColumnClass(m_paymentTable, m_multiCurrency.Checked);
        //

        data = GetInvoiceData(m_multiCurrency.Checked, m_dateField.GetValue(), m_invoiceTable);
        columnNames = GetInvoiceColumnNames(m_multiCurrency.Checked);

        //  Set Model
        FillTable(m_invoiceTable, columnNames, data);
        SetInvoiceColumnClass(m_invoiceTable, m_multiCurrency.Checked);
        //

        ChangeIndexForTables(m_multiCurrency.Checked);

        //  Calculate Totals
        Calculate();
    }

    /// <summary>
    /// Recalculates both totals, the allocation date, the currency label and the difference (Java <c>calculate</c>).
    /// </summary>
    public void Calculate()
    {
        AllocDate = null;

        m_paymentInfo.Text = CalculatePayment(m_paymentTable, m_multiCurrency.Checked);
        m_invoiceInfo.Text = CalculateInvoice(m_invoiceTable, m_multiCurrency.Checked);

        //	Set AllocationDate
        if (AllocDate is not null)
        {
            m_dateField.SetValue(AllocDate);
        }

        //  Set Allocation Currency
        m_allocCurrencyLabel.Text = m_currencyPick?.GetDisplay() ?? string.Empty;

        //  Difference
        TotalDiff = TotalPay - TotalInv;
        m_differenceField.Text = Format.Format(TotalDiff);
    }

    /// <summary>
    /// Enables the OK button only when the allocation balances or a charge is set (Java <c>setAllocateButton</c>).
    /// </summary>
    private void SetAllocateButton()
    {
        if ((TotalDiff == 0m) ^ (ChargeId > 0))
        {
            m_confirmPanel.GetOKButton().Enabled = true;
        }
        else
        {
            m_confirmPanel.GetOKButton().Enabled = false;
        }

        if (TotalDiff == 0m)
        {
            m_chargePick?.SetValue(null);
            ChargeId = 0;
        }
    }

    /**************************************************************************
     *  Save Data
     */

    /// <summary>
    /// Saves the allocation in a transaction and reloads the tables (Java <c>saveData()</c>).
    /// </summary>
    public void SaveData()
    {
        SetAD_Org_ID();
        try
        {
            //	Java: Trx.run(new TrxRunnable() { run(trxName) { statusBar.setStatusLine(saveData(...)); } })
            Action<string> saveInTransaction = trxName =>
                m_statusBar.SetStatusLine(
                    SaveData(GetWindowNo(), m_dateField.GetValue(), m_paymentTable, m_invoiceTable, trxName));
            Trx.Run(saveInTransaction);

            //	If Ok
            LoadBPartner();
        }
        catch (Exception e)
        {
            ShowError(GetWindowNo(), "Error", e.Message);
        }
        finally
        {
            m_confirmPanel.GetOKButton().Enabled = true;
        }
    }   //  saveData

    /// <summary>
    /// Fills a mini table from the row lists the model produces (substitute for Java's
    /// <c>new DefaultTableModel(data, columnNames)</c> + <c>setModel</c>, which the ported
    /// <see cref="MiniTable"/> does not have).
    /// </summary>
    /// <param name="table">the table.</param>
    /// <param name="columnNames">the headers.</param>
    /// <param name="data">the rows.</param>
    private static void FillTable(MiniTable table, List<string> columnNames, List<List<object?>> data)
    {
        table.Columns.Clear();
        table.Rows.Clear();

        foreach (var columnName in columnNames)
        {
            table.AddColumn(columnName);
        }

        table.SetRowCount(data.Count);
        for (var row = 0; row < data.Count; row++)
        {
            var cells = data[row];
            for (var col = 0; col < cells.Count && col < table.Columns.Count; col++)
            {
                table.SetValueAt(cells[col], row, col);
            }
        }
    }

    /// <summary>
    /// Confirms panel callback: forwards the Java action command (the <see cref="AppsAction.ActionListenerHandler"/>
    /// shape).
    /// </summary>
    /// <param name="actionCommand">the Java action command.</param>
    /// <param name="source">the control that raised it (unused).</param>
    private void OnActionPerformed(string actionCommand, Control? source)
    {
        _ = source;
        ActionPerformed(actionCommand);
    }

    /// <summary>
    /// Shows an error dialog with an additional detail (substitute for the unported 4-argument
    /// <c>ADialog.error</c>).
    /// </summary>
    /// <param name="windowNo">the window number.</param>
    /// <param name="adMessage">the message or <c>@AD_Message@</c> token.</param>
    /// <param name="detail">the additional detail, or <see langword="null"/>.</param>
    private void ShowError(int windowNo, string adMessage, string? detail)
    {
        var text = Msg.GetMsg(Env.GetCtx(), adMessage);
        if (!string.IsNullOrEmpty(detail))
        {
            text += Environment.NewLine + detail;
        }

        ADialog.Error(windowNo, m_panel, text);
    }
}
