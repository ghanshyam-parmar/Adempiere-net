using Compiere.Apps;
using Compiere.Apps.Forms;
using Compiere.Apps.Search;
using Compiere.Grid.Ed;
using Compiere.MiniGrid;
using Compiere.Model.Documents;
using Compiere.Model.Lookup;
using Compiere.Plaf;
using Compiere.Swing;
using Compiere.Util;

namespace Spin.Apps.Form;

/// <summary>
/// Bank statement matcher form: the imported bank-statement payments, the current (system) payments and the matched pairs are
/// shown side by side, with the amount/date/business-partner/bank-account criteria above them and the search/match
/// simulation buttons below. Port of <c>org.spin.apps.form.VBankStatementMatch</c>.
/// </summary>
/// <remarks>
/// <para>Java extends the already ported <see cref="BankStatementMatchController"/> (the model) and implements
/// <c>FormPanel</c>, <c>ActionListener</c>, <c>TableModelListener</c> and <c>VetoableChangeListener</c>. The port keeps that
/// shape: it derives from <see cref="BankStatementMatchController"/>, implements <see cref="FormPanel"/> and
/// <see cref="IVetoableChangeListener"/>, and keeps every field, <c>init</c>, <c>jbInit</c>, <c>dynInit</c>,
/// <c>actionPerformed</c>, <c>refresh</c>, <c>getParameters</c>, <c>chageLayout</c> (Java's spelling), the four <c>fill*</c>
/// methods, <c>tableChanged</c>, <c>selectFromMatch</c>, <c>changeMessageButton</c>, <c>vetoableChange</c> and
/// <c>saveData</c>.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>FormPanel.init(int, FormFrame)</c>/<c>dispose()</c> → <see cref="Init"/>/<see cref="Dispose"/>; <c>super.init(...)</c>
/// → <see cref="BankStatementMatchController.Init"/>, <c>frame.setMaximize(true)</c> → <see cref="FormFrame.SetMaximize"/>.
/// </item>
/// <item><c>ActionListener.actionPerformed(ActionEvent)</c> → <see cref="ActionPerformed"/> taking the source control and the
/// action command: Java tested both <c>e.getSource()</c> (search/simulate buttons) and <c>e.getActionCommand()</c> (the
/// <see cref="ConfirmPanel"/>'s OK/Cancel).</item>
/// <item><c>TableModelListener.tableChanged(TableModelEvent)</c> → <see cref="TableChanged"/> taking the table and the changed
/// cell: the ported <see cref="MiniTable"/> is unbound, so the cell edit is delivered by
/// <see cref="DataGridView.CellValueChanged"/> (Java's <c>UPDATE</c> event) and there is no separate model object to compare —
/// the table itself identifies the source. Java's <c>e.getColumn() != 0</c> guard, the selected-row test and the three
/// branches are kept.</item>
/// <item><c>DefaultTableModel</c> + <c>table.setModel(...)</c> → the ported <see cref="MiniTable"/>'s columns are rebuilt
/// (<see cref="DataGridViewColumnCollection.Clear"/> plus <see cref="MiniTable.AddColumn"/>) and the rows are written with
/// <see cref="MiniTable.SetValueAt(object?,int,int)"/>; the listeners are wired once in <c>jbInit</c> instead of being
/// detached/attached per model (an unbound grid keeps its handlers). The <c>m_filling</c> flag suppresses the change
/// notification while the rows are written — the same effect Java got from firing no per-cell model events during
/// <c>setDataVector</c>.</item>
/// <item><c>JScrollPane</c> → <see cref="CScrollPane"/> (its own viewport); <c>JSplitPane</c> (HORIZONTAL_SPLIT) →
/// <see cref="SplitContainer"/> with <see cref="SplitContainer.Orientation"/> vertical; the Java
/// <c>setContinuousLayout(true)</c> is the WinForms splitter's default and the etched border becomes
/// <see cref="BorderStyle.Fixed3D"/>.</item>
/// <item><c>GridBagLayout</c>/<c>GridLayout(0,2)</c>/<c>FlowLayout(LEFT)</c>/<c>BorderLayout</c> → <see cref="TableLayoutPanel"/>
/// grids with the same coordinates, a two-column <see cref="TableLayoutPanel"/> for the match panel, a
/// <see cref="FlowLayoutPanel"/> for the left process panel and docking for the border layout (fill children first, then the
/// north/south children).</item>
/// <item><c>JLabel</c> → <see cref="CLabel"/>; <c>CButton</c>/<c>ConfirmPanel</c> → the ported ones; <c>CComboBox</c> → the
/// ported <see cref="CComboBox"/> (Java's field name <c>matchMode</c> becomes <see cref="m_matchModeCombo"/> because the
/// controller's <c>m_matchMode</c> label array would otherwise collide after the port's <c>m_</c> naming convention).</item>
/// <item><c>VLookup</c>/<c>VDate</c>/<c>VNumber</c> → the ported editors; <c>MLookupFactory.get(ctx, WindowNo, 0, columnId,
/// displayType)</c> → the port's 5-argument <see cref="MLookupFactory.Get"/>.</item>
/// <item><c>ADialog.ask(windowNo, comp, "SaveChanges?", msg)</c> and <c>ADialog.error(windowNo, comp, "Error", msg)</c> — the
/// ported <see cref="ADialog"/> has only the one-argument forms, so the same dialogs are shown with
/// <see cref="MessageBox"/>: the title from <c>Msg.getMsg</c> of the Java message key and the body of the Java message
/// (already translated by <see cref="Msg.ParseTranslation"/> where Java parsed it).</item>
/// <item><c>setToolTipText</c> on the <c>VDate</c>/<c>VNumber</c> editors has no counterpart: the ported editors are
/// <see cref="CPanel"/>s without a tooltip property (the same gap <c>VEditor</c> documents); the four tooltips are
/// therefore not set (cosmetic).</item>
/// <item><c>SwingUtilities.invokeLater</c> (the divider position) → a one-shot callback on the panel's
/// <see cref="Control.HandleCreated"/> event, which runs after the frame has laid the form out.</item>
/// <item><c>Cursor.getPredefinedCursor(WAIT_CURSOR)</c> → <see cref="Cursors.WaitCursor"/>; <c>Util.isEmpty</c> →
/// <see cref="Compiere.Util.Util.IsEmpty(string?,bool)"/>; <c>Trx.run(TrxRunnable)</c> → the ported
/// <see cref="Trx.Run(Action{string})"/>.</item>
/// <item><c>public static CLogger log</c> is renamed <see cref="s_log"/>: the ported controller already exposes an instance
/// <c>Log</c> property, which a same-named static field would hide.</item>
/// </list>
/// </remarks>
public class VBankStatementMatch : BankStatementMatchController, FormPanel, IVetoableChangeListener
{
    /// <summary>Logger (Java <c>public static CLogger log</c>; renamed, see the class remarks).</summary>
    public static readonly CLogger s_log = CLogger.GetCLogger(typeof(VBankStatementMatch));

    /// <summary>The hosting frame, or <see langword="null"/> (Java <c>frame</c>).</summary>
    private FormFrame? m_frame;

    /// <summary>System payments table (Java <c>currentPaymentTable</c>).</summary>
    private readonly MiniTable m_currentPaymentTable = new();

    /// <summary>System payments panel (Java <c>currentPaymentPanel</c>).</summary>
    private readonly CPanel m_currentPaymentPanel = new();

    /// <summary>System payments label (Java <c>currentPaymentLabel</c>).</summary>
    private readonly CLabel m_currentPaymentLabel = new();

    /// <summary>System payments scroll pane (Java <c>currentPaymentScrollPane</c>).</summary>
    private readonly CScrollPane m_currentPaymentScrollPane = new();

    /// <summary>Imported payments table (Java <c>importedPaymentTable</c>).</summary>
    private readonly MiniTable m_importedPaymentTable = new();

    /// <summary>Imported payments panel (Java <c>importedPaymentPanel</c>).</summary>
    private readonly CPanel m_importedPaymentPanel = new();

    /// <summary>Imported payments label (Java <c>importedPaymentLabel</c>).</summary>
    private readonly CLabel m_importedPaymentLabel = new();

    /// <summary>Imported payments scroll pane (Java <c>importedPaymentScrollPane</c>).</summary>
    private readonly CScrollPane m_importedPaymentScrollPane = new();

    /// <summary>Matched payments table (Java <c>matchedPaymentTable</c>).</summary>
    private readonly MiniTable m_matchedPaymentTable = new();

    /// <summary>Matched payments panel (Java <c>matchedPaymentPanel</c>).</summary>
    private readonly CPanel m_matchedPaymentPanel = new();

    /// <summary>Matched payments label (Java <c>matchedPaymentLabel</c>).</summary>
    private readonly CLabel m_matchedPaymentLabel = new();

    /// <summary>Matched payments scroll pane (Java <c>matchedPaymentScrollPane</c>).</summary>
    private readonly CScrollPane m_matchedPaymentScrollPane = new();

    /// <summary>Centre panel (Java <c>centerPanel</c>).</summary>
    private readonly CPanel m_centerPanel = new();

    /// <summary>Comparison split pane (Java <c>comparePanel</c>).</summary>
    private readonly SplitContainer m_comparePanel = new();

    /// <summary>Status bar (Java <c>statusBar</c>).</summary>
    private readonly StatusBar m_statusBar = new();

    /// <summary>Main panel (Java <c>mainPanel</c>).</summary>
    private readonly CPanel m_mainPanel = new();

    /// <summary>Parameter panel (Java <c>parameterPanel</c>).</summary>
    private readonly CPanel m_parameterPanel = new();

    /// <summary>Left process panel with the simulate button (Java <c>leftProcessPanel</c>).</summary>
    private readonly CPanel m_leftProcessPanel = new();

    /// <summary>Right process panel with OK/Cancel (Java <c>rightProcessPanel</c>).</summary>
    private readonly ConfirmPanel m_rightProcessPanel = new();

    /// <summary>Match panel with the process buttons (Java <c>matchPanel</c>).</summary>
    private readonly CPanel m_matchPanel = new();

    /// <summary>Match-mode label (Java <c>matchTypeLabel</c>).</summary>
    private readonly CLabel m_matchTypeLabel = new();

    /// <summary>Match-mode selector (Java <c>matchMode</c>; renamed, see the class remarks).</summary>
    private readonly CComboBox m_matchModeCombo;

    /// <summary>Bank account label (Java <c>bankAccountLabel</c>).</summary>
    private readonly CLabel m_bankAccountLabel = new();

    /// <summary>Bank account lookup (Java <c>bankAccountField</c>).</summary>
    private VLookup? m_bankAccountField;

    /// <summary>Amount-from label (Java <c>amtFromLabel</c>).</summary>
    private readonly CLabel m_amtFromLabel = new(Msg.Translate(Env.GetCtx(), "PayAmt"));

    /// <summary>Amount-from editor (Java <c>amtFromField</c>).</summary>
    private readonly VNumber m_amtFromField = new("AmtFrom", false, false, true, DisplayType.Amount,
        Msg.Translate(Env.GetCtx(), "AmtFrom"));

    /// <summary>Amount-to label (Java <c>amtToLabel</c>).</summary>
    private readonly CLabel m_amtToLabel = new("-");

    /// <summary>Amount-to editor (Java <c>amtToField</c>).</summary>
    private readonly VNumber m_amtToField = new("AmtTo", false, false, true, DisplayType.Amount,
        Msg.Translate(Env.GetCtx(), "AmtTo"));

    /// <summary>Business partner label (Java <c>bpartnerLabel</c>).</summary>
    private readonly CLabel m_bPartnerLabel = new(Msg.Translate(Env.GetCtx(), "BPartner"));

    /// <summary>Business partner lookup (Java <c>bPartnerLookup</c>).</summary>
    private VLookup? m_bPartnerLookup;

    /// <summary>Date-from label (Java <c>dateFromLabel</c>).</summary>
    private readonly CLabel m_dateFromLabel = new(Msg.Translate(Env.GetCtx(), "DateTrx"));

    /// <summary>Date-from editor (Java <c>dateFromField</c>).</summary>
    private readonly VDate m_dateFromField = new("DateFrom", false, false, true, DisplayType.Date,
        Msg.Translate(Env.GetCtx(), "DateFrom"));

    /// <summary>Date-to label (Java <c>dateToLabel</c>).</summary>
    private readonly CLabel m_dateToLabel = new("-");

    /// <summary>Date-to editor (Java <c>dateToField</c>).</summary>
    private readonly VDate m_dateToField = new("DateTo", false, false, true, DisplayType.Date,
        Msg.Translate(Env.GetCtx(), "DateTo"));

    /// <summary>Search/refresh button (Java <c>searchButton</c>).</summary>
    private readonly CButton m_searchButton = ConfirmPanel.CreateRefreshButton(true);

    /// <summary>Simulate match/unmatch button (Java <c>simulateMatchButton</c>).</summary>
    private readonly CButton m_simulateMatchButton = ConfirmPanel.CreateProcessButton(true);

    /// <summary>Whether the tables are being filled, so the cell-change handling stays quiet (see the class remarks).</summary>
    private bool m_filling;

    /// <summary>Creates the form; the match-mode items come from the controller's labels (Java's field initialiser).</summary>
    public VBankStatementMatch()
    {
        m_matchModeCombo = new CComboBox(m_matchMode.Cast<object?>().ToArray());
    }

    /// <summary>
    /// Initializes the form (Java <c>FormPanel.init(int, FormFrame)</c>): initialises the controller with the frame's process
    /// info, builds the UI and adds it to the frame.
    /// </summary>
    /// <param name="windowNo">the window number.</param>
    /// <param name="frame">the hosting frame.</param>
    public void Init(int windowNo, FormFrame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);

        base.Init(windowNo, frame.GetProcessInfo());
        m_frame = frame;
        try
        {
            DynInitView();
            JbInit();
            var contentPane = frame.GetContentPane();
            if (contentPane is not null)
            {
                //	Java: contentPane.add(mainPanel, CENTER) and add(statusBar, SOUTH). The fill child is added first so the
                //	bottom child keeps its edge space (WinForms dock layout order).
                m_statusBar.Dock = DockStyle.Bottom;
                contentPane.Controls.Add(m_mainPanel);
                contentPane.Controls.Add(m_statusBar);
            }

            frame.SetMaximize(true);
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, "", e);
        }
    }

    /// <summary>
    /// Dynamic init: the bank-account and business-partner lookups (Java <c>dynInit</c>; the name is
    /// <see cref="DynInitView"/> because the controller already declares a non-virtual <c>DynInit</c>).
    /// </summary>
    private void DynInitView()
    {
        var columnId = 4917;	//  C_BankStatement.C_BankAccount_ID
        var lookup = MLookupFactory.Get(Env.GetCtx(), GetWindowNo(), 0, columnId, DisplayType.TableDir);

        m_bankAccountField = new VLookup("C_BankAccount_ID", true, false, true, lookup);
        m_bankAccountField.AddActionListener((_, _) => ActionPerformed(m_bankAccountField, null));
        m_bankAccountField.Size = new Size(m_bankAccountField.Width + 10, m_bankAccountField.Height + 10);
        if (GetBankAccountId() > 0)
        {
            m_bankAccountField.SetValue(GetBankAccountId());
        }

        m_bPartnerLookup = new VLookup("C_BPartner_ID", false, false, true,
            MLookupFactory.Get(Env.GetCtx(), GetWindowNo(), 0, 3499, DisplayType.Search));
        m_bPartnerLabel.SetLabelFor(m_bPartnerLookup);
        //
        m_matchModeCombo.SetMandatory(true);
    }

    /// <summary>
    /// Static init: lays the form out (Java <c>jbInit</c>).
    /// </summary>
    private void JbInit()
    {
        CompiereColor.SetBackground(m_mainPanel);
        m_simulateMatchButton.Text = GetButtonMatchMessage();
        m_simulateMatchButton.ToolTipText = GetButtonMatchMessage();
        m_rightProcessPanel.SetOKVisible(true);
        m_rightProcessPanel.SetCancelVisible(true);

        m_matchedPaymentTable.SetMultiSelection(true);

        m_bankAccountLabel.Text = Msg.Translate(Env.GetCtx(), "C_BankAccount_ID");
        m_importedPaymentLabel.Text = Msg.Translate(Env.GetCtx(), "BankStatementMatch.Imported");
        m_currentPaymentLabel.Text = Msg.Translate(Env.GetCtx(), "BankStatementMatch.Current");
        m_matchedPaymentLabel.Text = Msg.Translate(Env.GetCtx(), "BankStatementMatch.Matched");

        m_dateFromLabel.SetLabelFor(m_dateFromField);
        m_dateToLabel.SetLabelFor(m_dateToField);
        m_amtFromLabel.SetLabelFor(m_amtFromField);
        m_amtToLabel.SetLabelFor(m_amtToField);

        m_matchTypeLabel.Text = Msg.Translate(Env.GetCtx(), "MatchMode");
        //
        m_searchButton.Click += (_, _) => ActionPerformed(m_searchButton, null);
        m_simulateMatchButton.Click += (_, _) => ActionPerformed(m_simulateMatchButton, null);
        m_rightProcessPanel.AddActionListener((actionCommand, source) => ActionPerformed(source, actionCommand));
        //
        BuildParameterPanel();
        BuildComparePanel();
        BuildMatchPanel();
        //
        //	Java: mainPanel BorderLayout — parameterPanel NORTH, centerPanel CENTER, matchPanel SOUTH. The fill child is added
        //	first so the docked children keep their edges (WinForms dock layout order).
        m_mainPanel.Dock = DockStyle.Fill;
        m_centerPanel.Dock = DockStyle.Fill;
        m_matchPanel.Dock = DockStyle.Bottom;
        m_parameterPanel.Dock = DockStyle.Top;
        m_mainPanel.Controls.Add(m_centerPanel);
        m_mainPanel.Controls.Add(m_matchPanel);
        m_mainPanel.Controls.Add(m_parameterPanel);
        //
        //	Java: centerPanel — comparePanel CENTER, matchedPaymentPanel SOUTH.
        m_matchedPaymentPanel.Dock = DockStyle.Bottom;
        m_centerPanel.Controls.Add(m_comparePanel);
        m_centerPanel.Controls.Add(m_matchedPaymentPanel);
        //
        //	The three tables notify the cell changes (Java's table model listener).
        m_currentPaymentTable.CellValueChanged += (_, e) => TableChanged(m_currentPaymentTable, e.RowIndex, e.ColumnIndex);
        m_importedPaymentTable.CellValueChanged += (_, e) => TableChanged(m_importedPaymentTable, e.RowIndex, e.ColumnIndex);
        m_matchedPaymentTable.CellValueChanged += (_, e) => TableChanged(m_matchedPaymentTable, e.RowIndex, e.ColumnIndex);
        //	Java: SwingUtilities.invokeLater(...) — set the divider once the frame has laid the form out.
        if (m_mainPanel.IsHandleCreated)
        {
            m_mainPanel.BeginInvoke(new Action(SetDivider));
        }
        else
        {
            m_mainPanel.HandleCreated += OnHandleCreated;
        }

        //	Java: chageLayout().
        ChageLayout();
    }

    /// <summary>Sets the divider to half the frame height (the <c>SwingUtilities.invokeLater</c> block of Java's <c>jbInit</c>).</summary>
    private void SetDivider()
    {
        var height = m_frame?.GetContainer()?.Height ?? 0;
        if (height > 0)
        {
            m_comparePanel.SplitterDistance = Math.Max(1, height / 2);
        }
    }

    /// <summary>Runs <see cref="SetDivider"/> once the handle exists.</summary>
    /// <param name="sender">the panel.</param>
    /// <param name="e">the event arguments.</param>
    private void OnHandleCreated(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        m_mainPanel.HandleCreated -= OnHandleCreated;
        m_mainPanel.BeginInvoke(new Action(SetDivider));
    }

    /// <summary>Builds the GridBag parameter grid (Java's GridBagLayout coordinates).</summary>
    private void BuildParameterPanel()
    {
        //	Java (VBankStatementMatch.java): the parameter panel is a GridBagLayout with the coordinates used below.
        var layout = new Compiere.Swing.Layout.GridBagLayout();
        m_parameterPanel.SetLayout(layout);
        m_parameterPanel.Dock = DockStyle.Top;
        m_parameterPanel.AutoSize = true;
        m_parameterPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        //	Java: (0,0) bankAccountLabel EAST, (1,0) bankAccountField, (2,0) bpartnerLabel EAST, (3,0) bPartnerLookup.
        AddParameter(layout, m_parameterPanel, m_bankAccountLabel, 0, 0, true);
        AddParameter(layout, m_parameterPanel, m_bankAccountField, 1, 0, false);
        AddParameter(layout, m_parameterPanel, m_bPartnerLabel, 2, 0, true);
        AddParameter(layout, m_parameterPanel, m_bPartnerLookup, 3, 0, false);
        //	(0,1) amtFromLabel, (1,1) amtFromField, (2,1) amtToLabel, (3,1) amtToField.
        AddParameter(layout, m_parameterPanel, m_amtFromLabel, 0, 1, true);
        AddParameter(layout, m_parameterPanel, m_amtFromField, 1, 1, false);
        AddParameter(layout, m_parameterPanel, m_amtToLabel, 2, 1, true);
        AddParameter(layout, m_parameterPanel, m_amtToField, 3, 1, false);
        //	(0,2) dateFromLabel, (1,2) dateFromField, (2,2) dateToLabel, (3,2) dateToField.
        AddParameter(layout, m_parameterPanel, m_dateFromLabel, 0, 2, true);
        AddParameter(layout, m_parameterPanel, m_dateFromField, 1, 2, false);
        AddParameter(layout, m_parameterPanel, m_dateToLabel, 2, 2, true);
        AddParameter(layout, m_parameterPanel, m_dateToField, 3, 2, false);
        //	(0,3) matchTypeLabel, (1,3) matchMode, (4,3) searchButton.
        AddParameter(layout, m_parameterPanel, m_matchTypeLabel, 0, 3, true);
        AddParameter(layout, m_parameterPanel, m_matchModeCombo, 1, 3, false);
        AddParameter(layout, m_parameterPanel, m_searchButton, 4, 3, true);
    }

    /// <summary>
    /// Adds one parameter control to the grid (Java's <c>parameterPanel.add(comp, GridBagConstraints)</c>): the label column
    /// is right-aligned, the editor column fills its cell.
    /// </summary>
    /// <param name="layout">the grid.</param>
    /// <param name="control">the control, or <see langword="null"/> when the lookup could not be created.</param>
    /// <param name="column">the grid column.</param>
    /// <param name="row">the grid row.</param>
    /// <param name="rightAligned">whether the control is a right-aligned label.</param>
    private static void AddParameter(Compiere.Swing.Layout.GridBagLayout layout, CPanel parent, Control? control, int column,
        int row, bool rightAligned)
    {
        if (control is null)
        {
            return;
        }

        //	Java: labels EAST/NONE, editors WEST/HORIZONTAL, Insets(5) on both.
        layout.Add(parent, control, new Compiere.Swing.Layout.GridBagConstraints(column, row, 1, 1, rightAligned ? 0.0 : 1.0, 0.0,
            rightAligned ? Compiere.Swing.Layout.GridBagConstraints.EAST : Compiere.Swing.Layout.GridBagConstraints.WEST,
            rightAligned ? Compiere.Swing.Layout.GridBagConstraints.NONE : Compiere.Swing.Layout.GridBagConstraints.HORIZONTAL,
            new Padding(5), 0, 0));
    }

    /// <summary>Builds the split compare panel and the matched table panel (Java's BorderLayout/JSplitPane block).</summary>
    private void BuildComparePanel()
    {
        //	Java: imported/current panels with a NORTH label and a CENTER scroll pane.
        m_importedPaymentPanel.MinimumSize = new Size(300, 600);	//	PreferredSize is read-only in WinForms.
        m_importedPaymentLabel.Dock = DockStyle.Top;
        m_importedPaymentScrollPane.Dock = DockStyle.Fill;
        m_importedPaymentTable.Dock = DockStyle.Fill;
        m_importedPaymentScrollPane.GetViewport().Controls.Add(m_importedPaymentTable);
        m_importedPaymentPanel.Controls.Add(m_importedPaymentScrollPane);
        m_importedPaymentPanel.Controls.Add(m_importedPaymentLabel);

        m_currentPaymentPanel.MinimumSize = new Size(300, 600);
        m_currentPaymentLabel.Dock = DockStyle.Top;
        m_currentPaymentScrollPane.Dock = DockStyle.Fill;
        m_currentPaymentTable.Dock = DockStyle.Fill;
        m_currentPaymentScrollPane.GetViewport().Controls.Add(m_currentPaymentTable);
        m_currentPaymentPanel.Controls.Add(m_currentPaymentScrollPane);
        m_currentPaymentPanel.Controls.Add(m_currentPaymentLabel);

        m_matchedPaymentPanel.MinimumSize = new Size(400, 300);
        m_matchedPaymentLabel.Dock = DockStyle.Top;
        m_matchedPaymentScrollPane.Dock = DockStyle.Fill;
        m_matchedPaymentTable.Dock = DockStyle.Fill;
        m_matchedPaymentScrollPane.GetViewport().Controls.Add(m_matchedPaymentTable);
        m_matchedPaymentPanel.Controls.Add(m_matchedPaymentScrollPane);
        m_matchedPaymentPanel.Controls.Add(m_matchedPaymentLabel);

        //	Java: comparePanel = new JSplitPane(HORIZONTAL_SPLIT) with the etched border and the continuous layout.
        m_comparePanel.Dock = DockStyle.Fill;
        m_comparePanel.Orientation = Orientation.Vertical;	//	JSplitPane.VERTICAL_SPLIT → horizontal divider
        m_comparePanel.BorderStyle = BorderStyle.Fixed3D;	//	Java: BorderFactory.createEtchedBorder()
        m_comparePanel.Panel1.Controls.Add(m_importedPaymentPanel);
        m_comparePanel.Panel2.Controls.Add(m_currentPaymentPanel);
        m_comparePanel.MinimumSize = new Size(2048, 1536);
    }

    /// <summary>Builds the match panel with the simulate button and the confirm panel (Java's matchPanel block).</summary>
    private void BuildMatchPanel()
    {
        //	Java: matchPanel.setLayout(new GridLayout(0, 2)) with leftProcessPanel and rightProcessPanel. The port uses the ported
        //	GridLayout (rows 0 = as many as needed, 2 columns); the left panel is a FlowLayout(LEFT) holding the simulate button.
        var matchLayout = new Compiere.Swing.Layout.GridLayout(0, 2);
        m_matchPanel.SetLayout(matchLayout);
        m_matchPanel.AutoSize = true;
        m_matchPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        //
        var leftLayout = new Compiere.Swing.Layout.FlowLayout(Compiere.Swing.Layout.FlowLayout.LEFT);
        m_leftProcessPanel.SetLayout(leftLayout);
        m_leftProcessPanel.AutoSize = true;
        m_leftProcessPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        leftLayout.Add(m_leftProcessPanel, m_simulateMatchButton);
        matchLayout.Add(m_matchPanel, m_leftProcessPanel);
        matchLayout.Add(m_matchPanel, m_rightProcessPanel);
    }

    /// <summary>
    /// Releases the form (Java <c>FormPanel.dispose()</c>): the hosting frame is disposed and forgotten.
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
    /// Action listener of the buttons and of the confirm panel (Java <c>actionPerformed</c>).
    /// </summary>
    /// <param name="source">the control that raised the action (Java's <c>e.getSource()</c>).</param>
    /// <param name="actionCommand">the action command (Java's <c>e.getActionCommand()</c>).</param>
    public void ActionPerformed(Control? source, string? actionCommand)
    {
        s_log.Config("");
        if (ReferenceEquals(source, m_searchButton))
        {
            s_log.Config("search");
            m_mainPanel.Cursor = Cursors.WaitCursor;
            Refresh();
            m_mainPanel.Cursor = Cursors.Default;
        }
        else if (ReferenceEquals(source, m_simulateMatchButton))
        {
            m_mainPanel.Cursor = Cursors.WaitCursor;
            if (!IsHasSelection())
            {
                m_statusBar.SetStatusLine(
                    Msg.Translate(Env.GetCtx(), "BankStatementMatch.Matched") + ": " + ActionMatchUnMatch());
            }
            else
            {
                m_statusBar.SetStatusLine(
                    Msg.Translate(Env.GetCtx(), "BankStatementMatch.UnMatched") + ": "
                    + ActionUnMatchSelected(m_matchedPaymentTable));
            }

            LoadMatchedPaymentsFromMatch();
            ChangeMessageButton();
            m_mainPanel.Cursor = Cursors.Default;
        }
        else if (ConfirmPanel.A_OK.Equals(actionCommand, StringComparison.Ordinal))
        {
            //	Java: ADialog.ask(getWindowNo(), frame.getContainer(), "SaveChanges?", getAskMatchMessage()) — see the remarks.
            var answer = MessageBox.Show(m_frame?.GetContainer(), GetAskMatchMessage(),
                Msg.GetMsg(Env.GetCtx(), "SaveChanges?"), MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (answer == DialogResult.Yes)
            {
                m_mainPanel.Cursor = Cursors.WaitCursor;
                SaveDataView();
                m_mainPanel.Cursor = Cursors.Default;
            }
        }
        else if (ConfirmPanel.A_CANCEL.Equals(actionCommand, StringComparison.Ordinal))
        {
            Dispose();
        }
    }

    /// <summary>
    /// Refreshes the data (Java <c>refresh</c>).
    /// </summary>
    private void Refresh()
    {
        Clear();
        GetParameters();
        var message = ValidateParameters();
        if (Compiere.Util.Util.IsEmpty(message, false))
        {
            LoadPayments();
            LoadImportedPayments();
            LoadMatchedPayments();
        }
        else
        {
            //	Java: ADialog.error(getWindowNo(), frame.getContainer(), "ValidationError",
            //	Msg.parseTranslation(Env.getCtx(), message)) — see the class remarks.
            _ = MessageBox.Show(m_frame?.GetContainer(), Msg.ParseTranslation(Env.GetCtx(), message),
                Msg.GetMsg(Env.GetCtx(), "ValidationError"), MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    /// <summary>
    /// Reads the search parameters from the editors (Java <c>getParameters</c>).
    /// </summary>
    private void GetParameters()
    {
        SetBankAccountId(m_bankAccountField?.GetValue() is { } account ? Convert.ToInt32(account, System.Globalization.CultureInfo.InvariantCulture) : 0);
        SetAmtFrom(ToDecimal(m_amtFromField.GetValue()));
        SetAmtTo(ToDecimal(m_amtToField.GetValue()));
        SetDateFrom(ToTimestamp(m_dateFromField.GetValue()));
        SetDateTo(ToTimestamp(m_dateToField.GetValue()));
        //	Get for matched
        SetMatchMode(m_matchModeCombo.SelectedIndex);
        //
        ChageLayout();
        //
        SetHasSelection(false);
        m_statusBar.SetStatusLine("");
    }

    /// <summary>
    /// Applies the statement-mode changes to the view (Java <c>chageLayout</c> — Java's spelling kept).
    /// </summary>
    private void ChageLayout()
    {
        //	Disable account
        if (IsFromStatement())
        {
            if (m_bankAccountField is not null)
            {
                m_bankAccountField.Enabled = false;
                m_bankAccountField.SetReadWrite(false);
            }

            if (m_dateToField.GetValue() is null)
            {
                m_dateToField.SetValue(GetStatementDate());
            }
        }
        else
        {
            if (m_bankAccountField is not null)
            {
                m_bankAccountField.Enabled = true;
                m_bankAccountField.SetReadWrite(true);
            }
        }

        m_simulateMatchButton.Text = GetButtonMatchMessage();
        m_simulateMatchButton.ToolTipText = GetButtonMatchMessage();
    }

    /// <summary>Loads the system payments (Java <c>loadPayments</c>).</summary>
    private void LoadPayments() => FillPayments(GetPaymentData());

    /// <summary>Fills the system payments table (Java <c>fillPayments</c>).</summary>
    /// <param name="data">the rows.</param>
    private void FillPayments(List<List<object?>> data)
    {
        FillTable(m_currentPaymentTable, GetCurrentPaymentColumnNames(), data);
        ConfigureCurrentPaymentTable(m_currentPaymentTable);
        m_currentPaymentTable.AutoSize();
    }

    /// <summary>Loads the imported payments (Java <c>loadImportedPayments</c>).</summary>
    private void LoadImportedPayments() => FillImportedPayments(GetImportedPaymentData());

    /// <summary>Fills the imported payments table (Java <c>fillImportedPayments</c>).</summary>
    /// <param name="data">the rows.</param>
    private void FillImportedPayments(List<List<object?>> data)
    {
        FillTable(m_importedPaymentTable, GetImportedPaymentColumnNames(), data);
        ConfigureImportedPaymentTable(m_importedPaymentTable);
        m_importedPaymentTable.AutoSize();
    }

    /// <summary>Loads the matched payments (Java <c>loadMatchedPayments</c>).</summary>
    private void LoadMatchedPayments() => FillMatchedPayments([]);

    /// <summary>Loads the matched payments of the last match run (Java <c>loadMatchedPaymentsFromMatch</c>).</summary>
    private void LoadMatchedPaymentsFromMatch() => FillMatchedPayments(GetMatchedPayments());

    /// <summary>Fills the matched payments table (Java <c>fillMatchedPayments</c>).</summary>
    /// <param name="data">the rows.</param>
    private void FillMatchedPayments(List<List<object?>> data)
    {
        FillTable(m_matchedPaymentTable, GetMatchedPaymentColumnNames(), data);
        ConfigureMatchedPaymentTable(m_matchedPaymentTable);
        m_matchedPaymentTable.AutoSize();
    }

    /// <summary>
    /// Rebuilds a table's columns and rows — the port's substitute for Java's
    /// <c>table.setModel(new DefaultTableModel(data, columnNames))</c> (see the class remarks).
    /// </summary>
    /// <param name="table">the table.</param>
    /// <param name="columnNames">the column headers.</param>
    /// <param name="data">the rows.</param>
    private void FillTable(MiniTable table, List<string> columnNames, List<List<object?>> data)
    {
        m_filling = true;
        try
        {
            table.SetRowCount(0);
            table.Columns.Clear();
            foreach (var header in columnNames)
            {
                table.AddColumn(header);
            }

            foreach (var row in data)
            {
                var rowIndex = table.GetRowCount();
                table.SetRowCount(rowIndex + 1);
                for (var column = 0; column < row.Count && column < table.GetColumnCount(); column++)
                {
                    table.SetValueAt(row[column], rowIndex, column);
                }
            }
        }
        finally
        {
            m_filling = false;
        }
    }

    /// <summary>
    /// Table model listener (Java <c>tableChanged</c>): reacts to the selection column and re-loads the matches.
    /// </summary>
    /// <param name="table">the table whose cell changed (Java's <c>e.getSource()</c> compared with the models).</param>
    /// <param name="row">the row that changed (Java's <c>e.getFirstRow()</c>).</param>
    /// <param name="column">the column that changed (Java's <c>e.getColumn()</c>).</param>
    public void TableChanged(MiniTable table, int row, int column)
    {
        if (m_filling)
        {
            //	Rows written by FillTable are not user edits (Java's model fired no per-cell event there).
            return;
        }

        if (column != 0)
        {
            return;
        }

        s_log.Config("Row=" + row + ", Col=" + column + ", Type=UPDATE");
        //	A cell change is Java's TableModelEvent.UPDATE (INSERT/DELETE only came from the model replacement).
        var isMatched = false;
        if (ReferenceEquals(table, m_currentPaymentTable))
        {
            var matchedRow = m_currentPaymentTable.GetSelectedRow();
            if (matchedRow != row)
            {
                return;
            }

            if (matchedRow >= 0 && m_currentPaymentTable.GetValueAt(matchedRow, 0) is IDColumn paymentIdColumn)
            {
                isMatched = PaymentApplyForMatch(paymentIdColumn.GetRecord_ID() ?? 0);
            }
        }
        else if (ReferenceEquals(table, m_importedPaymentTable))
        {
            var matchedRow = m_importedPaymentTable.GetSelectedRow();
            if (matchedRow != row)
            {
                return;
            }

            if (matchedRow >= 0 && m_importedPaymentTable.GetValueAt(matchedRow, 0) is IDColumn importedPaymentIdColumn)
            {
                isMatched = ImportedPaymentApplyForMatch(importedPaymentIdColumn.GetRecord_ID() ?? 0);
            }
        }
        else if (ReferenceEquals(table, m_matchedPaymentTable))
        {
            var matchedRow = m_matchedPaymentTable.GetSelectedRow();
            if (matchedRow != row)
            {
                return;
            }

            if (matchedRow >= 0 && m_matchedPaymentTable.GetValueAt(matchedRow, 0) is IDColumn matchedPaymentIdColumn)
            {
                SelectFromMatch(matchedPaymentIdColumn.GetRecord_ID() ?? 0);
                ChangeMessageButton();
            }
        }

        //	Validate screen
        if (isMatched)
        {
            LoadMatchedPaymentsFromMatch();
        }
    }

    /// <summary>
    /// Selects the system payment and its imported counterpart (Java <c>selectFromMatch</c>).
    /// </summary>
    /// <param name="paymentId">the payment id.</param>
    private void SelectFromMatch(int paymentId)
    {
        for (var row = 0; row < m_currentPaymentTable.GetRowCount(); row++)
        {
            if (m_currentPaymentTable.GetValueAt(row, 0) is IDColumn record
                && (record.GetRecord_ID() ?? 0) == paymentId)
            {
                m_currentPaymentTable.Rows[row].Selected = true;
            }
        }

        var importedPaymentId = GetImportedPaymentId(paymentId);
        if (importedPaymentId > 0)
        {
            for (var row = 0; row < m_importedPaymentTable.GetRowCount(); row++)
            {
                if (m_importedPaymentTable.GetValueAt(row, 0) is IDColumn record
                    && (record.GetRecord_ID() ?? 0) == importedPaymentId)
                {
                    m_importedPaymentTable.Rows[row].Selected = true;
                }
            }
        }
    }

    /// <summary>
    /// Updates the match button message from the matched rows' selection (Java <c>changeMessageButton</c>).
    /// </summary>
    private void ChangeMessageButton()
    {
        var deleteAllocation = false;
        for (var row = 0; row < m_matchedPaymentTable.GetRowCount(); row++)
        {
            if (m_matchedPaymentTable.GetValueAt(row, 0) is IDColumn record && record.IsSelected())
            {
                deleteAllocation = true;
                break;
            }
        }

        SetHasSelection(deleteAllocation);
        //	change button
        m_simulateMatchButton.Text = GetButtonMatchMessage(deleteAllocation);
        m_simulateMatchButton.ToolTipText = GetButtonMatchMessage(deleteAllocation);
    }

    /// <summary>
    /// Vetoable change listener (Java <c>vetoableChange</c>); the Java body only logs the change.
    /// </summary>
    /// <param name="evt">the event.</param>
    public void VetoableChange(PropertyChangeEvent evt)
    {
        ArgumentNullException.ThrowIfNull(evt);

        var name = evt.PropertyName;
        var value = evt.NewValue;
        s_log.Config(name + "=" + value);
    }

    /// <summary>
    /// Saves the data (Java <c>saveData()</c>): runs the controller's save in a transaction, then refreshes.
    /// </summary>
    public void SaveDataView()
    {
        try
        {
            Trx.Run(trxName => m_statusBar.SetStatusLine(SaveData(GetWindowNo(), trxName)));
            //	If Ok
            Refresh();
        }
        catch (Exception e)
        {
            //	Java: ADialog.error(getWindowNo(), mainPanel, "Error", e.getLocalizedMessage()) — see the class remarks.
            _ = MessageBox.Show(m_mainPanel, e.Message, Msg.GetMsg(Env.GetCtx(), "Error"),
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            if (IsFromStatement())
            {
                Dispose();
            }
        }
    }

    /// <summary>Converts an editor value to the amount used by the controller (Java's <c>(BigDecimal)</c> cast).</summary>
    /// <param name="value">the editor value.</param>
    /// <returns>the amount, or <see langword="null"/>.</returns>
    private static decimal? ToDecimal(object? value) => value switch
    {
        null => null,
        decimal amount => amount,
        _ => Convert.ToDecimal(value, System.Globalization.CultureInfo.InvariantCulture),
    };

    /// <summary>Converts an editor value to the timestamp used by the controller (Java's <c>(Timestamp)</c> cast).</summary>
    /// <param name="value">the editor value.</param>
    /// <returns>the timestamp, or <see langword="null"/>.</returns>
    private static DateTime? ToTimestamp(object? value) => value switch
    {
        null => null,
        DateTime timestamp => timestamp,
        _ => Convert.ToDateTime(value, System.Globalization.CultureInfo.InvariantCulture),
    };
}
