using Compiere.Apps.Search;
using Compiere.Grid.Ed;
using Compiere.MiniGrid;
using Compiere.Model.Documents;
using Compiere.Plaf;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps.Forms;

/// <summary>
/// Manual matching form: the match-from/match-to/match-mode parameters, the two mini tables (to be matched / matching),
/// the quantity fields and the process action. Port of <c>org.compiere.apps.form.VMatch</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <see cref="Match"/> and implements <c>FormPanel</c>, <c>ActionListener</c>,
/// <c>TableModelListener</c> and <c>ListSelectionListener</c>; the port implements <see cref="FormPanel"/> and maps the
/// three listeners to <see cref="ActionPerformed(string, Control?)"/>, <see cref="ValueChanged"/> and
/// <see cref="TableChanged"/>.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>BorderLayout</c> → <see cref="DockStyle"/>; <c>GridBagLayout</c>/<c>Insets</c> → a
/// <see cref="TableLayoutPanel"/> with the same column/row coordinates and <see cref="Control.Margin"/>; the Java
/// <c>FlowLayout</c> of <c>xPanel</c> → a <see cref="FlowLayoutPanel"/>.</item>
/// <item><c>TitledBorder</c> on the <c>JScrollPane</c>: the ported <see cref="CScrollPane"/> declares no border, so each
/// scroll pane is wrapped in a <see cref="CPanel"/> that carries the <see cref="TitledBorder"/>. The ported
/// <see cref="TitledBorder"/> has no <c>setTitle</c>, so a title change installs a new border on that panel
/// (<see cref="SetXMatchedTitle"/>/<see cref="SetXMatchedToTitle"/>), which is exactly what Java's
/// <c>setTitle</c> + <c>repaint</c> pair did.</item>
/// <item><c>JCheckBox</c> → <see cref="CCheckBox"/> (<c>isSelected</c>/<c>setSelected</c> →
/// <see cref="CheckBox.Checked"/>); <c>JComboBox</c> → <see cref="CComboBox"/>
/// (<c>getSelectedItem</c>/<c>getSelectedIndex</c>/<c>setModel</c> → <see cref="ListControl.SelectedItem"/>,
/// <see cref="ListControl.SelectedIndex"/> and <see cref="CComboBox.SetModel(IList{object?})"/>).</item>
/// <item><c>DefaultComboBoxModel</c> → <see cref="CComboBox.SetModel(IList{object?})"/> with the list from
/// <see cref="Match.CmdMatchFrom"/>.</item>
/// <item><c>TableModelListener</c> → <see cref="DataGridView.CellValueChanged"/> (the ported <see cref="MiniTable"/> has
/// no table model) <i>plus</i> <see cref="DataGridView.SelectionChanged"/>: the ported mini table toggles an
/// <see cref="IDColumn"/> by mutating it, which invalidates the row instead of raising a cell-value change, so the
/// selection change is the event the recalculation has to hang on as well (it is idempotent).
/// <c>ListSelectionListener</c> → <see cref="DataGridView.SelectionChanged"/>.</item>
/// <item>Java's zero-argument <c>cmd_searchTo()</c> is ported as <see cref="CmdSearchToSelection"/>: a method with the
/// same name but another signature would hide the inherited
/// <see cref="Match.CmdSearchTo"/> for simple-name lookup in C#.</item>
/// <item><c>Integer getValue()</c> of the lookups is read through <see cref="ToIntOrNull"/>; <c>Env.ZERO</c> is written
/// as <c>0m</c> because the ported <see cref="Env"/> has no such constant.</item>
/// <item>Java's anonymous <c>new Thread() { run() … }.start()</c> → a background <see cref="Thread"/> with the same
/// body (<see cref="MMatchPO.Consolidate"/>).</item>
/// <item><c>panel.setCursor(Cursor.getPredefinedCursor(WAIT_CURSOR))</c>/<c>setCursor(getDefaultCursor())</c> →
/// <see cref="Control.Cursor"/> with <see cref="Cursors.WaitCursor"/>/<see cref="Cursors.Default"/>.</item>
/// <item><c>scrollPane.setPreferredSize(new Dimension(450, 200))</c> has no counterpart on the ported
/// <see cref="CScrollPane"/> (WinForms lays a docked panel out): the table area is a three-row
/// <see cref="TableLayoutPanel"/> with 45 %/10 %/45 % rows, which gives each table the same share of the space the two
/// preferred sizes asked for.</item>
/// </list>
/// <para>The class keeps Java's two local constants (<c>MODE_NOTMATCHED</c>/<c>MODE_MATCHED</c>) and the two column
/// indexes <c>I_QTY</c>/<c>I_MATCHED</c>; it has no nested type.</para>
/// </remarks>
public class VMatch : Match, FormPanel
{
    /// <summary>The main panel (Java <c>panel</c>).</summary>
    private readonly CPanel m_panel = new();

    /// <summary>Window number (Java <c>m_WindowNo</c>).</summary>
    private int m_WindowNo;

    /// <summary>The hosting frame (Java <c>m_frame</c>).</summary>
    private FormFrame? m_frame;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(VMatch));

    /// <summary>Client of the session (Java <c>m_AD_Client_ID</c>).</summary>
    private readonly int m_AD_Client_ID = Env.GetAD_Client_ID(Env.GetCtx());

    /// <summary>Organisation of the session (Java <c>m_AD_Org_ID</c>).</summary>
    private readonly int m_AD_Org_ID = Env.GetAD_Org_ID(Env.GetCtx());

    /// <summary>User of the session (Java <c>m_by</c>).</summary>
    private readonly int m_by = Env.GetAD_User_ID(Env.GetCtx());

    /// <summary>Match options of the form (Java <c>m_matchOptions</c>; it shadows the base field of the same name).</summary>
    private readonly string[] m_matchOptions =
    [
        Msg.GetElement(Env.GetCtx(), "C_Invoice_ID", false),
        Msg.GetElement(Env.GetCtx(), "M_InOut_ID", false),
        Msg.GetElement(Env.GetCtx(), "C_Order_ID", false),
    ];

    /// <summary>Match-mode items (Java <c>m_matchMode</c>).</summary>
    private readonly string[] m_matchModeItems =
    [
        Msg.Translate(Env.GetCtx(), "NotMatched"),
        Msg.Translate(Env.GetCtx(), "Matched"),
    ];

    /// <summary>Show the not-matched records (Java <c>MODE_NOTMATCHED</c>).</summary>
    private const int MODE_NOTMATCHED = 0;

    /// <summary>Show the matched records (Java <c>MODE_MATCHED</c>).</summary>
    private const int MODE_MATCHED = 1;

    /// <summary>Quantity column index (Java <c>I_QTY</c>).</summary>
    private const int I_QTY = 6;

    /// <summary>Matched-quantity column index (Java <c>I_MATCHED</c>).</summary>
    private const int I_MATCHED = 7;

    /// <summary>Quantity still to be matched (Java <c>m_xMatched</c>).</summary>
    private decimal m_xMatched;

    /// <summary>Quantity selected to match (Java <c>m_xMatchedTo</c>).</summary>
    private decimal m_xMatchedTo;

    /// <summary>The status bar (Java <c>statusBar</c>).</summary>
    private readonly StatusBar m_statusBar = new();

    /// <summary>The north parameter panel (Java <c>northPanel</c>).</summary>
    private readonly CPanel m_northPanel = new();

    /// <summary>The north parameter grid (Java <c>northLayout</c>, a <c>GridBagLayout</c>).</summary>
    private readonly TableLayoutPanel m_northLayout = new();

    /// <summary>The "match from" label (Java <c>matchFromLabel</c>).</summary>
    private readonly CLabel m_matchFromLabel = new();

    /// <summary>The "match from" combo (Java <c>matchFrom</c>).</summary>
    private readonly CComboBox m_matchFrom;

    /// <summary>The "match to" label (Java <c>matchToLabel</c>).</summary>
    private readonly CLabel m_matchToLabel = new();

    /// <summary>The "match to" combo (Java <c>matchTo</c>).</summary>
    private readonly CComboBox m_matchTo = new();

    /// <summary>The match mode label (Java <c>matchModeLabel</c>).</summary>
    private readonly CLabel m_matchModeLabel = new();

    /// <summary>The match mode combo (Java <c>matchMode</c>).</summary>
    private readonly CComboBox m_matchMode;

    /// <summary>The business partner lookup (Java <c>onlyVendor</c>).</summary>
    private VLookup? m_onlyVendor;

    /// <summary>The product lookup (Java <c>onlyProduct</c>).</summary>
    private VLookup? m_onlyProduct;

    /// <summary>The business partner label (Java <c>onlyVendorLabel</c>).</summary>
    private readonly CLabel m_onlyVendorLabel = new();

    /// <summary>The product label (Java <c>onlyProductLabel</c>).</summary>
    private readonly CLabel m_onlyProductLabel = new();

    /// <summary>The date-from label (Java <c>dateFromLabel</c>).</summary>
    private readonly CLabel m_dateFromLabel = new();

    /// <summary>The date-to label (Java <c>dateToLabel</c>).</summary>
    private readonly CLabel m_dateToLabel = new();

    /// <summary>The date-from field (Java <c>dateFrom</c>).</summary>
    private readonly VDate m_dateFrom = new("DateFrom", false, false, true, DisplayType.Date, "DateFrom");

    /// <summary>The date-to field (Java <c>dateTo</c>).</summary>
    private readonly VDate m_dateTo = new("DateTo", false, false, true, DisplayType.Date, "DateTo");

    /// <summary>The search button (Java <c>bSearch</c>).</summary>
    private readonly CButton m_bSearch = new();

    /// <summary>The south quantity panel (Java <c>southPanel</c>).</summary>
    private readonly CPanel m_southPanel = new();

    /// <summary>The south quantity grid (Java <c>southLayout</c>, a <c>GridBagLayout</c>).</summary>
    private readonly TableLayoutPanel m_southLayout = new();

    /// <summary>The "to be matched" quantity label (Java <c>xMatchedLabel</c>).</summary>
    private readonly CLabel m_xMatchedLabel = new();

    /// <summary>The "matching" quantity label (Java <c>xMatchedToLabel</c>).</summary>
    private readonly CLabel m_xMatchedToLabel = new();

    /// <summary>The difference label (Java <c>differenceLabel</c>).</summary>
    private readonly CLabel m_differenceLabel = new();

    /// <summary>The "to be matched" quantity field (Java <c>xMatched</c>).</summary>
    private readonly VNumber m_xMatchedField = new("xMatched", false, true, false, DisplayType.Quantity, "xMatched");

    /// <summary>The "matching" quantity field (Java <c>xMatchedTo</c>).</summary>
    private readonly VNumber m_xMatchedToField = new("xMatchedTo", false, true, false, DisplayType.Quantity, "xMatchedTo");

    /// <summary>The difference field (Java <c>difference</c>).</summary>
    private readonly VNumber m_differenceField = new("Difference", false, true, false, DisplayType.Quantity, "Difference");

    /// <summary>The process button (Java <c>bProcess</c>).</summary>
    private readonly CButton m_bProcess = new();

    /// <summary>The table area (Java <c>centerPanel</c>).</summary>
    private readonly CPanel m_centerPanel = new();

    /// <summary>The table area grid (Java <c>centerLayout</c>, a <c>BorderLayout(5,5)</c>).</summary>
    private readonly TableLayoutPanel m_centerLayout = new();

    /// <summary>The "to be matched" scroll pane (Java <c>xMatchedScrollPane</c>).</summary>
    private readonly CScrollPane m_xMatchedScrollPane = new();

    /// <summary>The "to be matched" titled border (Java <c>xMatchedBorder</c>).</summary>
    private TitledBorder m_xMatchedBorder = new("xMatched");

    /// <summary>The "to be matched" table (Java <c>xMatchedTable</c>).</summary>
    private MiniTable m_xMatchedTable = new();

    /// <summary>The panel that carries the "to be matched" titled border (port-only, see the type remarks).</summary>
    private readonly CPanel m_xMatchedBorderPanel = new();

    /// <summary>The "matching" scroll pane (Java <c>xMatchedToScrollPane</c>).</summary>
    private readonly CScrollPane m_xMatchedToScrollPane = new();

    /// <summary>The "matching" titled border (Java <c>xMatchedToBorder</c>).</summary>
    private TitledBorder m_xMatchedToBorder = new("xMatchedTo");

    /// <summary>The "matching" table (Java <c>xMatchedToTable</c>).</summary>
    private MiniTable m_xMatchedToTable = new();

    /// <summary>The panel that carries the "matching" titled border (port-only, see the type remarks).</summary>
    private readonly CPanel m_xMatchedToBorderPanel = new();

    /// <summary>The same-criteria panel (Java <c>xPanel</c>).</summary>
    private readonly CPanel m_xPanel = new();

    /// <summary>The same-criteria flow (Java <c>xLayout</c>, a <c>FlowLayout</c>).</summary>
    private readonly FlowLayoutPanel m_xFlow = new();

    /// <summary>The same-product check box (Java <c>sameProduct</c>).</summary>
    private readonly CCheckBox m_sameProduct = new();

    /// <summary>The same-business-partner check box (Java <c>sameBPartner</c>).</summary>
    private readonly CCheckBox m_sameBPartner = new();

    /// <summary>The same-quantity check box (Java <c>sameQty</c>).</summary>
    private readonly CCheckBox m_sameQty = new();

    /// <summary>
    /// Creates the form and the two combos that Java initialises from its option arrays (Java field initialisers
    /// <c>new CComboBox(m_matchOptions)</c>/<c>new CComboBox(m_matchMode)</c>; a C# field initialiser cannot read another
    /// instance field).
    /// </summary>
    public VMatch()
    {
        m_matchFrom = new CComboBox(m_matchOptions);
        m_matchMode = new CComboBox(m_matchModeItems);
    }

    /// <summary>
    /// Initialises the panel (Java <c>init</c>).
    /// </summary>
    /// <param name="WindowNo">the window number.</param>
    /// <param name="frame">the hosting form frame.</param>
    public void Init(int WindowNo, FormFrame frame)
    {
        m_WindowNo = WindowNo;
        m_frame = frame;
        log.Info("WinNo=" + m_WindowNo
            + " - AD_Client_ID=" + m_AD_Client_ID + ", AD_Org_ID=" + m_AD_Org_ID + ", By=" + m_by);
        Env.SetContext(Env.GetCtx(), m_WindowNo, "IsSOTrx", "N");

        try
        {
            //	UI
            m_onlyVendor = VLookup.CreateBPartner(m_WindowNo);
            m_onlyProduct = VLookup.CreateProduct(m_WindowNo);
            JbInit();
            //
            DynInit();
            var content = frame.GetContentPane();
            if (content is not null)
            {
                content.Controls.Add(m_panel);
                content.Controls.Add(m_statusBar);
            }

            //	Java: new Thread() { run() { MMatchPO.consolidate(...) } }.start().
            var worker = new Thread(() =>
            {
                log.Info("Starting ...");
                MMatchPO.Consolidate(Env.GetCtx());
                log.Info("... Done");
            })
            {
                IsBackground = true,
            };
            worker.Start();
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, string.Empty, e);
        }
    }

    /// <summary>
    /// Builds the UI (Java <c>jbInit</c>): north parameters, centre tables, south quantities.
    /// </summary>
    private void JbInit()
    {
        m_panel.Dock = DockStyle.Fill;
        m_northPanel.Dock = DockStyle.Top;
        m_northPanel.AutoSize = true;
        m_northPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        m_northLayout.Dock = DockStyle.Fill;
        m_northLayout.AutoSize = true;
        m_northLayout.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        m_northLayout.ColumnCount = 5;
        m_northLayout.RowCount = 4;
        for (var column = 0; column < 5; column++)
        {
            m_northLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        }

        for (var row = 0; row < 4; row++)
        {
            m_northLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        }

        m_northPanel.Controls.Add(m_northLayout);
        //
        m_matchFromLabel.Text = Msg.Translate(Env.GetCtx(), "MatchFrom");
        m_matchToLabel.Text = Msg.Translate(Env.GetCtx(), "MatchTo");
        m_matchModeLabel.Text = Msg.Translate(Env.GetCtx(), "MatchMode");
        m_onlyVendorLabel.Text = Msg.Translate(Env.GetCtx(), "C_BPartner_ID");
        m_onlyProductLabel.Text = Msg.Translate(Env.GetCtx(), "M_Product_ID");
        m_dateFromLabel.Text = Msg.Translate(Env.GetCtx(), "DateFrom");
        m_dateToLabel.Text = Msg.Translate(Env.GetCtx(), "DateTo");
        m_bSearch.Text = Msg.Translate(Env.GetCtx(), "Search");
        //
        m_southPanel.Dock = DockStyle.Bottom;
        m_southPanel.AutoSize = true;
        m_southPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        m_southLayout.Dock = DockStyle.Fill;
        m_southLayout.AutoSize = true;
        m_southLayout.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        m_southLayout.ColumnCount = 7;
        m_southLayout.RowCount = 1;
        for (var column = 0; column < 7; column++)
        {
            m_southLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        }

        m_southLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        m_southPanel.Controls.Add(m_southLayout);
        //
        m_xMatchedLabel.Text = Msg.Translate(Env.GetCtx(), "ToBeMatched");
        m_xMatchedToLabel.Text = Msg.Translate(Env.GetCtx(), "Matching");
        m_differenceLabel.Text = Msg.Translate(Env.GetCtx(), "Difference");
        m_bProcess.Text = Msg.Translate(Env.GetCtx(), "Process");
        //
        m_centerPanel.Dock = DockStyle.Fill;
        m_centerLayout.Dock = DockStyle.Fill;
        m_centerLayout.ColumnCount = 1;
        m_centerLayout.RowCount = 3;
        m_centerLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        m_centerLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 45F));
        m_centerLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 10F));
        m_centerLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 45F));
        m_centerPanel.Controls.Add(m_centerLayout);
        //
        m_xMatchedBorderPanel.Dock = DockStyle.Fill;
        m_xMatchedBorderPanel.SetBorder(m_xMatchedBorder);
        m_xMatchedScrollPane.Dock = DockStyle.Fill;
        m_xMatchedScrollPane.Controls.Add(m_xMatchedTable);
        m_xMatchedTable.Dock = DockStyle.Fill;
        m_xMatchedBorderPanel.Controls.Add(m_xMatchedScrollPane);
        //
        m_xMatchedToBorderPanel.Dock = DockStyle.Fill;
        m_xMatchedToBorderPanel.SetBorder(m_xMatchedToBorder);
        m_xMatchedToScrollPane.Dock = DockStyle.Fill;
        m_xMatchedToScrollPane.Controls.Add(m_xMatchedToTable);
        m_xMatchedToTable.Dock = DockStyle.Fill;
        m_xMatchedToBorderPanel.Controls.Add(m_xMatchedToScrollPane);
        //
        m_sameProduct.Checked = true;
        m_sameProduct.Text = Msg.Translate(Env.GetCtx(), "SameProduct");
        m_sameBPartner.Checked = true;
        m_sameBPartner.Text = Msg.Translate(Env.GetCtx(), "SameBPartner");
        m_sameQty.Checked = false;
        m_sameQty.Text = Msg.Translate(Env.GetCtx(), "SameQty");
        m_xPanel.Dock = DockStyle.Fill;
        m_xFlow.Dock = DockStyle.Fill;
        m_xFlow.FlowDirection = FlowDirection.LeftToRight;
        m_xFlow.WrapContents = false;
        m_xFlow.AutoSize = true;
        m_xFlow.Controls.Add(m_sameBPartner);
        m_xFlow.Controls.Add(m_sameProduct);
        m_xFlow.Controls.Add(m_sameQty);
        m_xPanel.Controls.Add(m_xFlow);

        //	Java's mainLayout: NORTH parameters, CENTER tables, SOUTH quantities.
        m_panel.Controls.Add(m_centerPanel);
        m_panel.Controls.Add(m_southPanel);
        m_panel.Controls.Add(m_northPanel);

        //	Java's northLayout grid, row by row.
        AddField(m_northLayout, m_matchFromLabel, 0, 0);
        AddField(m_northLayout, m_matchFrom, 1, 0);
        AddField(m_northLayout, m_matchToLabel, 2, 0);
        AddField(m_northLayout, m_matchTo, 3, 0);
        AddField(m_northLayout, m_matchModeLabel, 0, 1);
        AddField(m_northLayout, m_matchMode, 1, 1);
        AddField(m_northLayout, m_onlyVendorLabel, 0, 2);
        AddField(m_northLayout, m_onlyVendor, 1, 2);
        AddField(m_northLayout, m_onlyProductLabel, 2, 2);
        AddField(m_northLayout, m_onlyProduct, 3, 2);
        AddField(m_northLayout, m_dateFromLabel, 0, 3);
        AddField(m_northLayout, m_dateFrom, 1, 3);
        AddField(m_northLayout, m_dateToLabel, 2, 3);
        AddField(m_northLayout, m_dateTo, 3, 3);
        AddField(m_northLayout, m_bSearch, 4, 3);

        //	Java's southLayout grid.
        AddField(m_southLayout, m_xMatchedLabel, 0, 0);
        AddField(m_southLayout, m_xMatchedField, 1, 0);
        AddField(m_southLayout, m_xMatchedToLabel, 2, 0);
        AddField(m_southLayout, m_xMatchedToField, 3, 0);
        AddField(m_southLayout, m_differenceLabel, 4, 0);
        AddField(m_southLayout, m_differenceField, 5, 0);
        AddField(m_southLayout, m_bProcess, 6, 0);

        //	Java's centerLayout: the two tables with the same-criteria panel between them.
        m_centerLayout.Controls.Add(m_xMatchedBorderPanel, 0, 0);
        m_centerLayout.Controls.Add(m_xPanel, 0, 1);
        m_centerLayout.Controls.Add(m_xMatchedToBorderPanel, 0, 2);

        m_statusBar.Dock = DockStyle.Bottom;
    }

    /// <summary>
    /// Adds a control to a parameter grid (port of the Java <c>panel.add(control, GridBagConstraints)</c> calls).
    /// </summary>
    /// <param name="layout">the grid.</param>
    /// <param name="control">the control, or <see langword="null"/>.</param>
    /// <param name="column">the column.</param>
    /// <param name="row">the row.</param>
    private static void AddField(TableLayoutPanel layout, Control? control, int column, int row)
    {
        if (control is null)
        {
            return;
        }

        var isLabel = control is CLabel;
        control.Anchor = isLabel ? AnchorStyles.Right : AnchorStyles.Left;
        control.Margin = new Padding(5, row == 0 ? 5 : 0, 5, 5);
        layout.Controls.Add(control, column, row);
    }

    /// <summary>
    /// Dynamic initialisation: table layouts, visual settings and listeners (Java <c>dynInit</c>).
    /// </summary>
    private void DynInit()
    {
        var ctx = Env.GetCtx();
        ColumnInfo[] layout =
        [
            new ColumnInfo(" ", ".", typeof(IDColumn), false, false, string.Empty),
            new ColumnInfo(Msg.Translate(ctx, "DocumentNo"), ".", typeof(string)),                          //  1
            new ColumnInfo(Msg.Translate(ctx, "Date"), ".", typeof(DateTime)),
            new ColumnInfo(Msg.Translate(ctx, "C_BPartner_ID"), ".", typeof(KeyNamePair), "."),              //  3
            new ColumnInfo(Msg.Translate(ctx, "Line"), ".", typeof(KeyNamePair), "."),
            new ColumnInfo(Msg.Translate(ctx, "M_Product_ID"), ".", typeof(KeyNamePair), "."),               //  5
            new ColumnInfo(Msg.Translate(ctx, "Qty"), ".", typeof(decimal)),
            new ColumnInfo(Msg.Translate(ctx, "Matched"), ".", typeof(decimal)),
            new ColumnInfo(Msg.Translate(ctx, "AD_Org_ID"), ".", typeof(KeyNamePair), "."),
        ];

        m_xMatchedTable.PrepareTable(layout, string.Empty, string.Empty, false, string.Empty);
        m_xMatchedToTable.PrepareTable(layout, string.Empty, string.Empty, true, string.Empty);

        //	Visual
        CompiereColor.SetBackground(m_panel);

        //	Listener
        m_matchFrom.SelectedIndexChanged += (_, _) => ActionPerformed(string.Empty, m_matchFrom);
        m_matchTo.SelectedIndexChanged += (_, _) => ActionPerformed(string.Empty, m_matchTo);
        m_bSearch.Click += (_, _) => ActionPerformed(string.Empty, m_bSearch);
        m_xMatchedTable.SelectionChanged += (_, _) => ValueChanged();
        m_xMatchedToTable.CellValueChanged += (_, e) => TableChanged(e);
        //	Java's TableModelListener also fired when the ID column was toggled; the ported MiniTable only invalidates
        //	the row on a toggle (it mutates the IDColumn instead of replacing the cell value), so the row-selection change
        //	is the port's event for it. The recalculation is idempotent.
        m_xMatchedToTable.SelectionChanged += (_, _) => TableChanged();
        m_bProcess.Click += (_, _) => ActionPerformed(string.Empty, m_bProcess);
        m_sameBPartner.CheckedChanged += (_, _) => ActionPerformed(string.Empty, m_sameBPartner);
        m_sameProduct.CheckedChanged += (_, _) => ActionPerformed(string.Empty, m_sameProduct);
        m_sameQty.CheckedChanged += (_, _) => ActionPerformed(string.Empty, m_sameQty);

        //	Init
        m_matchTo.SetModel(CmdMatchFrom(m_matchFrom.SelectedItem as string).Cast<object?>().ToList());

        //	Set Title
        SetXMatchedTitle(m_matchFrom.SelectedItem as string);

        //	Reset Table
        m_xMatchedTable.SetRowCount(0);

        CmdMatchTo();
        m_statusBar.SetStatusLine(string.Empty);
        m_statusBar.SetStatusDB(0);
    }

    /// <summary>
    /// Disposes the hosting frame (Java <c>dispose</c>).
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
    /// Handles every action of the form (Java <c>actionPerformed</c>): the source identifies the control, exactly as the
    /// Java <c>e.getSource()</c> comparisons do.
    /// </summary>
    /// <param name="actionCommand">the Java action command (empty for the control events).</param>
    /// <param name="source">the control that raised the action, or <see langword="null"/>.</param>
    public void ActionPerformed(string actionCommand, Control? source)
    {
        _ = actionCommand;
        m_panel.Cursor = Cursors.WaitCursor;
        var product = ToIntOrNull(m_onlyProduct?.GetValue());
        var vendor = ToIntOrNull(m_onlyVendor?.GetValue());
        var from = m_dateFrom.GetTimestamp();
        var to = m_dateTo.GetTimestamp();
        if (source == m_matchFrom)
        {
            var selection = m_matchFrom.SelectedItem as string;
            m_matchTo.SetModel(CmdMatchFrom(selection).Cast<object?>().ToList());
            //	Set Title
            SetXMatchedTitle(selection);
            //	Reset Table
            m_xMatchedTable.SetRowCount(0);
            //	sync To
            CmdMatchTo();
        }
        else if (source == m_matchTo)
        {
            CmdMatchTo();
        }
        else if (source == m_bSearch)
        {
            m_xMatchedTable = (MiniTable)CmdSearch(m_xMatchedTable, m_matchFrom.SelectedIndex,
                m_matchTo.SelectedItem as string, product, vendor, from, to,
                m_matchMode.SelectedIndex == MODE_MATCHED);
            m_xMatchedField.SetValue(0m);
            //	Status Info
            ShowSearchStatus();
        }
        else if (source == m_bProcess)
        {
            CmdProcess(m_xMatchedTable, m_xMatchedToTable, m_matchMode.SelectedIndex, m_matchFrom.SelectedIndex,
                m_matchTo.SelectedItem, m_xMatched);
            m_xMatchedTable = (MiniTable)CmdSearch(m_xMatchedTable, m_matchFrom.SelectedIndex,
                m_matchTo.SelectedItem as string, product, vendor, from, to,
                m_matchMode.SelectedIndex == MODE_MATCHED);
            m_xMatchedField.SetValue(0m);
            //	Status Info
            ShowSearchStatus();
        }
        else if (source == m_sameBPartner || source == m_sameProduct || source == m_sameQty)
        {
            m_xMatchedTable = (MiniTable)CmdSearch(m_xMatchedTable, m_matchFrom.SelectedIndex,
                m_matchTo.SelectedItem as string, product, vendor, from, to,
                m_matchMode.SelectedIndex == MODE_MATCHED);
        }

        m_panel.Cursor = Cursors.Default;
    }

    /// <summary>
    /// Sets the status line of the "to be matched" search (the repeated Java block of
    /// <see cref="ActionPerformed(string, Control?)"/>).
    /// </summary>
    private void ShowSearchStatus()
    {
        m_statusBar.SetStatusLine((m_matchFrom.SelectedItem?.ToString() ?? string.Empty)
            + "# = " + m_xMatchedTable.GetRowCount(),
            m_xMatchedTable.GetRowCount() == 0);
        m_statusBar.SetStatusDB(0);
    }

    /// <summary>
    /// Sets the "to be matched" table title (Java <c>xMatchedBorder.setTitle(...)</c> + <c>xMatchedScrollPane.repaint()</c>).
    /// </summary>
    /// <param name="title">the title, or <see langword="null"/>.</param>
    private void SetXMatchedTitle(string? title)
    {
        m_xMatchedBorder = new TitledBorder(title);
        m_xMatchedBorderPanel.SetBorder(m_xMatchedBorder);
        m_xMatchedScrollPane.Refresh();
    }

    /// <summary>
    /// Sets the "matching" table title (Java <c>xMatchedToBorder.setTitle(...)</c> + <c>xMatchedToScrollPane.repaint()</c>).
    /// </summary>
    /// <param name="title">the title, or <see langword="null"/>.</param>
    private void SetXMatchedToTitle(string? title)
    {
        m_xMatchedToBorder = new TitledBorder(title);
        m_xMatchedToBorderPanel.SetBorder(m_xMatchedToBorder);
        m_xMatchedToScrollPane.Refresh();
    }

    /// <summary>
    /// The "match to" changed: sets the title and clears the table (Java <c>cmd_matchTo</c>).
    /// </summary>
    private void CmdMatchTo()
    {
        var selection = m_matchTo.SelectedItem as string;
        SetXMatchedToTitle(selection);
        //	Reset Table
        m_xMatchedToTable.SetRowCount(0);
    }

    /// <summary>
    /// The selected "to be matched" row changed (Java <c>valueChanged</c>, a <c>ListSelectionListener</c>): searches the
    /// matching rows.
    /// </summary>
    public void ValueChanged()
    {
        m_panel.Cursor = Cursors.WaitCursor;
        CmdSearchToSelection();
        m_panel.Cursor = Cursors.Default;
    }

    /// <summary>
    /// Fills the "matching" table for the selected "to be matched" row (Java <c>cmd_searchTo</c>; see the type remarks for
    /// the name).
    /// </summary>
    private void CmdSearchToSelection()
    {
        var row = m_xMatchedTable.GetSelectedRow();
        log.Config("Row=" + row);

        decimal? qty = 0m;
        if (row < 0)
        {
            m_xMatchedToTable.SetRowCount(0);
        }
        else
        {
            //	** Create SQL **
            var displayString = m_matchTo.SelectedItem as string;
            var matchToType = m_matchFrom.SelectedIndex;
            var docQty = ToDecimal(GetValueAt(m_xMatchedTable, row, I_QTY));
            var matchedQty = ToDecimal(GetValueAt(m_xMatchedTable, row, I_MATCHED));
            qty = (docQty ?? 0m) - (matchedQty ?? 0m);
            //	Java: xMatchedToTable = (MiniTable)cmd_searchTo(...) — the field is assignable here because the ported
            //	Match.CmdSearchTo returns the (possibly rebuilt) table.
            m_xMatchedToTable = (MiniTable)CmdSearchTo(m_xMatchedTable, m_xMatchedToTable, displayString, matchToType,
                m_sameBPartner.Checked, m_sameProduct.Checked, m_sameQty.Checked,
                m_matchMode.SelectedIndex == MODE_MATCHED);
        }

        //	Display To be Matched Qty
        m_xMatched = qty ?? 0m;
        m_xMatchedField.SetValue(m_xMatched);
        m_xMatchedToField.SetValue(0m);
        m_differenceField.SetValue(m_xMatched);
        //	Status Info
        m_statusBar.SetStatusLine((m_matchFrom.SelectedItem?.ToString() ?? string.Empty)
            + "# = " + m_xMatchedTable.GetRowCount() + " - "
            + (m_matchTo.SelectedItem?.ToString() ?? string.Empty)
            + "# = " + m_xMatchedToTable.GetRowCount(),
            m_xMatchedToTable.GetRowCount() == 0);
        m_statusBar.SetStatusDB(0);
    }

    /// <summary>
    /// A cell of the "matching" table changed (Java <c>tableChanged</c>, a <c>TableModelListener</c>): recalculates the
    /// matched quantity when the selection column changed.
    /// </summary>
    /// <param name="e">the cell event.</param>
    public void TableChanged(DataGridViewCellEventArgs e)
    {
        if (e.ColumnIndex != 0)
        {
            return;
        }

        log.Config("Row=" + e.RowIndex + ", Col=" + e.ColumnIndex);
        TableChanged();
    }

    /// <summary>
    /// Recalculates the matched quantity of the current selection (the body of Java <c>tableChanged</c>; also reached from
    /// the row-selection change the port's ID column toggle raises).
    /// </summary>
    public void TableChanged()
    {
        m_panel.Cursor = Cursors.WaitCursor;

        //	Matched From
        var matchedRow = m_xMatchedTable.GetSelectedRow();
        if (matchedRow < 0 || GetValueAt(m_xMatchedTable, matchedRow, 5) is not KeyNamePair product)
        {
            m_panel.Cursor = Cursors.Default;
            return;
        }

        //	Matched To
        decimal? qty = 0m;
        var noRows = 0;
        for (var row = 0; row < m_xMatchedToTable.GetRowCount(); row++)
        {
            if (GetValueAt(m_xMatchedToTable, row, 0) is not IDColumn id || !id.IsSelected())
            {
                continue;
            }

            if (GetValueAt(m_xMatchedToTable, row, 5) is not KeyNamePair productCompare
                || product.Key != productCompare.Key)
            {
                id.SetSelected(false);
            }
            else
            {
                var docQty = ToDecimal(GetValueAt(m_xMatchedToTable, row, I_QTY));
                var matchedQty = ToDecimal(GetValueAt(m_xMatchedToTable, row, I_MATCHED));

                if (m_matchMode.SelectedIndex == MODE_NOTMATCHED)
                {
                    qty = (qty ?? 0m) + (docQty ?? 0m); //	doc
                }

                qty = (qty ?? 0m) - (matchedQty ?? 0m); //	matched
                noRows++;
            }
        }

        //	update quantities
        m_xMatchedTo = qty ?? 0m;
        m_xMatchedToField.SetValue(m_xMatchedTo);
        m_differenceField.SetValue(m_xMatched - m_xMatchedTo);
        m_bProcess.Enabled = noRows != 0;
        m_panel.Cursor = Cursors.Default;
        //	Status
        m_statusBar.SetStatusDB(noRows);
    }

    /// <summary>
    /// Converts a lookup value to an <see cref="int"/> (Java's <c>Integer</c> cast of <c>getValue()</c>).
    /// </summary>
    /// <param name="value">the lookup value, or <see langword="null"/>.</param>
    /// <returns>the number, or <see langword="null"/> when the lookup is empty.</returns>
    private static int? ToIntOrNull(object? value) => value switch
    {
        null => null,
        int intValue => intValue,
        decimal decimalValue => decimal.ToInt32(decimalValue),
        _ => Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture),
    };
}
