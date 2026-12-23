using Adempiere.Exceptions;
using Adempiere.Plaf;
using Compiere.Apps;
using Compiere.Apps.Forms;
using Compiere.Apps.Search;
using Compiere.Grid.Ed;
using Compiere.MiniGrid;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Model.Documents;
using Compiere.Model.Lookup;
using Compiere.Model.Process;
using Compiere.Plaf;
using Compiere.Print;
using Compiere.Process;
using Compiere.Swing;
using Compiere.Util;

namespace Eevolution.Form;

/// <summary>
/// Manual shipment / invoice generation ("Generate Shipments/Invoices (manual)"): a tabbed form whose selection tab lists the
/// candidate orders (or vendor RMAs) with warehouse, business-partner and document-type criteria, and whose generate tab shows
/// the process log. It creates the <c>T_Selection</c> rows and runs the <c>M_InOut_Generate</c>/<c>C_InvoiceCreate</c> process
/// (or their RMA counterparts), printing the generated documents when asked. Port of
/// <c>org.eevolution.form.VInOutInvoiceGen</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <see cref="CPanel"/> and implements <c>FormPanel</c>, <c>ActionListener</c>, <c>VetoableChangeListener</c>,
/// <c>ChangeListener</c>, <c>TableModelListener</c> and <c>ASyncProcess</c>. The port keeps that shape: it derives from
/// <see cref="CPanel"/>, implements <see cref="FormPanel"/>, <see cref="IVetoableChangeListener"/> and
/// <see cref="ASyncProcess"/>, and keeps every field and method (<c>init</c>, <c>jbInit</c>, <c>fillPicks</c>,
/// <c>dynInit</c>, the two SQL builders, <c>executeQuery</c>, <c>dispose</c>, the listeners, <c>saveSelection</c>,
/// <c>generateShipments</c>/<c>generateShipments_complete</c>, <c>generateInvoices</c>/<c>generateInvoice_complete</c> and the
/// four <c>ASyncProcess</c> members).</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>FormPanel.init(int, FormFrame)</c>/<c>dispose()</c> → <see cref="Init"/>/<see cref="Dispose"/>; the tabbed pane and
/// the status bar are added to the frame's content pane by docking (fill first, then bottom).</item>
/// <item><c>BorderLayout</c>/<c>FlowLayout</c> → docking and a <see cref="FlowLayoutPanel"/>; <c>JTabbedPane</c> →
/// <see cref="CTabbedPane"/> with a <see cref="TabPage"/> per Java <c>add(comp, title)</c>; <c>JScrollPane</c> →
/// <see cref="CScrollPane"/>; <c>JLabel</c> → <see cref="CLabel"/>; <c>CTextPane</c>/<c>MiniTable</c>/<c>ConfirmPanel</c>/
/// <c>StatusBar</c> → the ported components.</item>
/// <item><c>ActionListener.actionPerformed(ActionEvent)</c> → <see cref="ActionPerformed"/> with the action command and the
/// source, since Java tested both (<c>ConfirmPanel.A_CANCEL</c> and the document-type combo box). The confirm panels wire
/// their listener through <see cref="ConfirmPanel.AddActionListener"/>.</item>
/// <item><c>VetoableChangeListener</c> → <see cref="IVetoableChangeListener.VetoableChange"/>; <c>ChangeListener.stateChanged</c>
/// (tab change) → <see cref="StateChanged"/> on the tab control's <see cref="TabControl.SelectedIndexChanged"/>;
/// <c>TableModelListener.tableChanged</c> → <see cref="TableChanged"/> on the grid's
/// <see cref="DataGridView.CellValueChanged"/> (the port's grid is unbound), with a fill guard so loading the rows does not
/// update the status bar cell by cell.</item>
/// <item><c>JOptionPane</c>-based <c>ADialogDialog</c> (the "printout OK?" loop) is not ported in this checkout, so
/// <see cref="ADialog.Ask"/> asks the same question and the print loop stops when the answer is no — the Java loop's
/// <c>ADialogDialog.A_CANCEL</c> repeat becomes one confirmation per print run (documented gap: no "print again" dialog).</item>
/// <item><c>ADialog.ask(windowNo, comp, message)</c> → <see cref="ADialog.Ask"/>; <c>ADialog.error</c> is not used by this
/// class.</item>
/// <item><c>Env.getWindowNo(this)</c> → <see cref="Env.GetWindowNo"/>; <c>Env.getHeader</c> is only used for the unported
/// dialog's title, so it is not needed; <c>Env.getCtx().get("#M_Warehouse_ID")</c> → <see cref="Env.GetCtx"/> with
/// <see cref="IDictionary{TKey,TValue}.TryGetValue"/>.</item>
/// <item><c>MPrivateAccess.getLockedRecordWhere</c> returns a non-null string in the port (Java returns <see langword="null"/>
/// when nothing is locked), so the guard is <see cref="string.IsNullOrEmpty"/> — the same "no locked records" condition.</item>
/// <item><c>PreparedStatement</c>/<c>ResultSet</c> → <see cref="DB.PrepareStatement(string,string?)"/> with the positional
/// parameter list and the <see cref="JdbcRead"/> accessors; <c>DB.close</c> collapses into <c>using</c>;
/// <c>BigDecimal</c> → <see cref="decimal"/>; <c>Timestamp</c> → <see cref="DateTime"/>.</item>
/// <item><c>MiniTable.getModel().addTableModelListener</c>/<c>editingStopped</c> → the grid's cell events and
/// <see cref="DataGridView.EndEdit"/>; <c>setColumnClass(Class)</c> → the port's
/// <see cref="MiniTable.SetColumnClass(int,Type?,bool,string?)"/> with the same value types.</item>
/// <item><c>StringBuffer</c> → <see cref="System.Text.StringBuilder"/>; <c>ArrayList&lt;Integer&gt;</c> →
/// <see cref="List{T}"/>; <c>serialVersionUID</c> → <see cref="SerialVersionUid"/>.</item>
/// </list>
/// </remarks>
public class VInOutInvoiceGen : CPanel, FormPanel, IVetoableChangeListener, ASyncProcess
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = -2327667535691916715L;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(VInOutInvoiceGen));

    /// <summary>Window number (Java <c>m_WindowNo</c>).</summary>
    private int m_WindowNo;

    /// <summary>The hosting frame, or <see langword="null"/> (Java <c>m_frame</c>).</summary>
    private FormFrame? m_frame;

    /// <summary>Whether the selection tab is active (Java <c>m_selectionActive</c>).</summary>
    private bool m_selectionActive = true;

    /// <summary>Selected warehouse, or <see langword="null"/> (Java <c>m_M_Warehouse_ID</c>).</summary>
    private object? m_M_Warehouse_ID;

    /// <summary>Selected business partner, or <see langword="null"/> (Java <c>m_C_BPartner_ID</c>).</summary>
    private object? m_C_BPartner_ID;

    /// <summary>Tabbed pane (Java <c>tabbedPane</c>).</summary>
    private readonly CTabbedPane m_tabbedPane = new();

    /// <summary>Selection panel (Java <c>selPanel</c>).</summary>
    private readonly CPanel m_selPanel = new();

    /// <summary>North panel of the criteria (Java <c>selNorthPanel</c>).</summary>
    private readonly CPanel m_selNorthPanel = new();

    /// <summary>Warehouse label (Java <c>lWarehouse</c>).</summary>
    private readonly CLabel m_lWarehouse = new();

    /// <summary>Warehouse lookup (Java <c>fWarehouse</c>).</summary>
    private VLookup? m_fWarehouse;

    /// <summary>Business partner label (Java <c>lBPartner</c>).</summary>
    private readonly CLabel m_lBPartner = new();

    /// <summary>Business partner lookup (Java <c>fBPartner</c>).</summary>
    private VLookup? m_fBPartner;

    /// <summary>Selection confirm panel (Java <c>confirmPanelSel</c>).</summary>
    private readonly ConfirmPanel m_confirmPanelSel = new(true);

    /// <summary>Generate confirm panel (Java <c>confirmPanelGen</c>, refresh only).</summary>
    private readonly ConfirmPanel m_confirmPanelGen = new(false, true, false, false, false, false, true);

    /// <summary>Status bar (Java <c>statusBar</c>).</summary>
    private readonly StatusBar m_statusBar = new();

    /// <summary>Generate panel (Java <c>genPanel</c>).</summary>
    private readonly CPanel m_genPanel = new();

    /// <summary>Process log pane (Java <c>info</c>).</summary>
    private readonly CTextPane m_info = new();

    /// <summary>Scroll pane of the grid (Java <c>scrollPane</c>).</summary>
    private readonly CScrollPane m_scrollPane = new();

    /// <summary>The candidate orders/RMA grid (Java <c>miniTable</c>).</summary>
    private readonly MiniTable m_miniTable = new();

    /// <summary>Document-type label (Java <c>lDocType</c>).</summary>
    private readonly CLabel m_lDocType = new();

    /// <summary>Document-type selector (Java <c>cmbDocType</c>).</summary>
    private readonly VComboBox m_cmbDocType = new();

    /// <summary>User selection (Java <c>selection</c>).</summary>
    private List<int>? m_selection;

    /// <summary>Process log text accumulator (Java <c>iText</c>).</summary>
    private readonly System.Text.StringBuilder m_iText = new();

    /// <summary>Whether the grid is being filled, so the cell listener stays quiet (see the class remarks).</summary>
    private bool m_filling;

    /// <summary>
    /// Initializes the panel (Java <c>FormPanel.init(int, FormFrame)</c>): the lookups, the UI, the dynamic init and the frame
    /// content.
    /// </summary>
    /// <param name="WindowNo">the window number.</param>
    /// <param name="frame">the hosting frame.</param>
    public void Init(int WindowNo, FormFrame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);

        s_log.Info("");
        m_WindowNo = WindowNo;
        m_frame = frame;
        Env.SetContext(Env.GetCtx(), m_WindowNo, "IsSOTrx", "Y");
        try
        {
            FillPicks();
            JbInit();
            DynInit();
            var contentPane = frame.GetContentPane();
            if (contentPane is not null)
            {
                //	Java: contentPane.add(tabbedPane, CENTER) and add(statusBar, SOUTH). The fill child is added first so the
                //	bottom child keeps its edge space (WinForms dock layout order).
                m_statusBar.Dock = DockStyle.Bottom;
                contentPane.Controls.Add(m_tabbedPane);
                contentPane.Controls.Add(m_statusBar);
            }
        }
        catch (Exception ex)
        {
            s_log.Log(LogLevel.Severe, "init", ex);
        }
    }

    /// <summary>
    /// Static init: builds the selection and generate tabs (Java <c>jbInit</c>).
    /// </summary>
    private void JbInit()
    {
        CompiereColor.SetBackground(this);
        //
        m_selPanel.Dock = DockStyle.Fill;
        m_lWarehouse.SetLabelFor(m_fWarehouse);
        m_lBPartner.SetLabelFor(m_fBPartner);
        m_lBPartner.Text = "BPartner";
        m_selNorthPanel.Dock = DockStyle.Top;
        m_selNorthPanel.AutoSize = true;
        m_selNorthPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        m_tabbedPane.Dock = DockStyle.Fill;
        m_tabbedPane.TabPages.Add(new TabPage(Msg.GetMsg(Env.GetCtx(), "Select")));
        m_tabbedPane.TabPages[0].Controls.Add(m_selPanel);

        //	Java: selPanel BorderLayout — selNorthPanel NORTH, confirmPanelSel SOUTH, scrollPane CENTER. The fill child is
        //	added first so the docked children keep their edges (WinForms dock layout order).
        m_scrollPane.Dock = DockStyle.Fill;
        m_selPanel.Controls.Add(m_scrollPane);
        m_selPanel.Name = "selPanel";
        m_confirmPanelSel.Dock = DockStyle.Bottom;
        m_selPanel.Controls.Add(m_confirmPanelSel);
        m_selPanel.Controls.Add(m_selNorthPanel);
        m_scrollPane.GetViewport().Controls.Add(m_miniTable);
        m_miniTable.Dock = DockStyle.Fill;
        m_confirmPanelSel.AddActionListener((actionCommand, source) => ActionPerformed(source, actionCommand));

        //	The criteria row (Java: FlowLayout.LEFT with the labels and lookups).
        var northPanelLayout = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Dock = DockStyle.Fill,
        };
        m_selNorthPanel.Controls.Add(northPanelLayout);
        AddToCriteria(northPanelLayout, m_lWarehouse);
        AddToCriteria(northPanelLayout, m_fWarehouse);
        AddToCriteria(northPanelLayout, m_lBPartner);
        AddToCriteria(northPanelLayout, m_fBPartner);
        AddToCriteria(northPanelLayout, m_lDocType);
        AddToCriteria(northPanelLayout, m_cmbDocType);

        //	Generate tab.
        m_tabbedPane.TabPages.Add(new TabPage(Msg.GetMsg(Env.GetCtx(), "Generate")));
        m_tabbedPane.TabPages[1].Controls.Add(m_genPanel);
        m_genPanel.Dock = DockStyle.Fill;
        m_genPanel.Enabled = false;
        m_info.Dock = DockStyle.Fill;
        m_info.BackColor = AdempierePLAF.GetFieldBackground_Inactive();
        m_info.SetEditable(false);
        m_confirmPanelGen.Dock = DockStyle.Bottom;
        m_genPanel.Controls.Add(m_info);
        m_genPanel.Controls.Add(m_confirmPanelGen);
        m_confirmPanelGen.AddActionListener((actionCommand, source) => ActionPerformed(source, actionCommand));
    }

    /// <summary>Adds a control to the criteria flow row, skipping a lookup that could not be created.</summary>
    /// <param name="panel">the flow panel.</param>
    /// <param name="control">the control, or <see langword="null"/>.</param>
    private static void AddToCriteria(FlowLayoutPanel panel, Control? control)
    {
        if (control is not null)
        {
            panel.Controls.Add(control);
        }
    }

    /// <summary>
    /// Fill picks: the warehouse and business-partner lookups and the document-type items (Java <c>fillPicks</c>).
    /// </summary>
    private void FillPicks()
    {
        //	C_OrderLine.M_Warehouse_ID
        var orgL = MLookupFactory.Get(Env.GetCtx(), m_WindowNo, 0, 2223, DisplayType.TableDir);
        m_fWarehouse = new VLookup("M_Warehouse_ID", true, false, true, orgL);
        m_lWarehouse.Text = Msg.Translate(Env.GetCtx(), "M_Warehouse_ID");
        m_fWarehouse.AddVetoableChangeListener(this);
        m_M_Warehouse_ID = m_fWarehouse.GetValue();
        //	C_Order.C_BPartner_ID
        var bpL = MLookupFactory.Get(Env.GetCtx(), m_WindowNo, 0, 2762, DisplayType.Search);
        m_fBPartner = new VLookup("C_BPartner_ID", false, false, true, bpL);
        m_lBPartner.Text = Msg.Translate(Env.GetCtx(), "C_BPartner_ID");
        m_fBPartner.AddVetoableChangeListener(this);
        //	Document Type Sales Order/Vendor RMA
        m_lDocType.Text = Msg.Translate(Env.GetCtx(), "C_DocType_ID");
        m_cmbDocType.AddElement(new KeyNamePair(MOrder.Table_ID, Msg.Translate(Env.GetCtx(), "Order")));
        m_cmbDocType.AddElement(new KeyNamePair(MRMA.Table_ID, Msg.Translate(Env.GetCtx(), "VendorRMA")));
        m_cmbDocType.SelectedIndexChanged += (_, _) => ActionPerformed(m_cmbDocType, null);
    }

    /// <summary>
    /// Dynamic init: the grid columns, the status bar and the tab listener, plus the auto-query with the context warehouse
    /// (Java <c>dynInit</c>).
    /// </summary>
    private void DynInit()
    {
        //  create Columns
        m_miniTable.AddColumn("C_Order_ID");
        m_miniTable.AddColumn("AD_Org_ID");
        m_miniTable.AddColumn("C_DocType_ID");
        m_miniTable.AddColumn("DocumentNo");
        m_miniTable.AddColumn("C_BPartner_ID");
        m_miniTable.AddColumn("DateOrdered");
        m_miniTable.AddColumn("TotalLines");
        //
        m_miniTable.SetMultiSelection(true);
        //  set details
        m_miniTable.SetColumnClass(0, typeof(IDColumn), false, " ");
        m_miniTable.SetColumnClass(1, typeof(string), true, Msg.Translate(Env.GetCtx(), "AD_Org_ID"));
        m_miniTable.SetColumnClass(2, typeof(string), true, Msg.Translate(Env.GetCtx(), "C_DocType_ID"));
        m_miniTable.SetColumnClass(3, typeof(string), true, Msg.Translate(Env.GetCtx(), "DocumentNo"));
        m_miniTable.SetColumnClass(4, typeof(string), true, Msg.Translate(Env.GetCtx(), "C_BPartner_ID"));
        m_miniTable.SetColumnClass(5, typeof(DateTime), true, Msg.Translate(Env.GetCtx(), "DateOrdered"));
        m_miniTable.SetColumnClass(6, typeof(decimal), true, Msg.Translate(Env.GetCtx(), "TotalLines"));
        //
        m_miniTable.AutoSize();
        m_miniTable.CellValueChanged += (_, _) => TableChanged();
        //	Info
        m_statusBar.SetStatusLine(Msg.GetMsg(Env.GetCtx(), "InOutGenerateSel"));
        m_statusBar.SetStatusDB(" ");
        //	Tabbed Pane Listener
        m_tabbedPane.SelectedIndexChanged += (_, _) => StateChanged();

        //	AutoQuery with default from ctx:
        if (((FormPanel)this).AutoQuery())
        {
            m_fWarehouse!.Set_oldValue();
            m_fWarehouse.SetValue(GetContextValue("#M_Warehouse_ID"));
            m_M_Warehouse_ID = m_fWarehouse.GetValue();
            ExecuteQuery();
        }
    }

    /// <summary>Reads a session-context value (Java <c>Env.getCtx().get(name)</c>).</summary>
    /// <param name="name">the context key.</param>
    /// <returns>the value, or <see langword="null"/>.</returns>
    private static object? GetContextValue(string name)
        => Env.GetCtx().TryGetValue(name, out var value) ? value : null;

    /// <summary>
    /// SQL of the orders that need to be shipped (Java <c>getOrderSQL</c>).
    /// </summary>
    /// <returns>the SQL.</returns>
    private string GetOrderSql()
    {
        // Create SQL
        var sql = new System.Text.StringBuilder(
            "SELECT C_Order_ID, o.Name, dt.Name, DocumentNo, bp.Name, DateOrdered, TotalLines "
            + "FROM M_InOut_Candidate_v ic, AD_Org o, C_BPartner bp, C_DocType dt "
            + "WHERE ic.AD_Org_ID=o.AD_Org_ID"
            + " AND ic.C_BPartner_ID=bp.C_BPartner_ID"
            + " AND ic.C_DocType_ID=dt.C_DocType_ID"
            + " AND ic.AD_Client_ID=?");

        if (m_M_Warehouse_ID is not null)
        {
            _ = sql.Append(" AND ic.M_Warehouse_ID=").Append(m_M_Warehouse_ID);
        }

        if (m_C_BPartner_ID is not null)
        {
            _ = sql.Append(" AND ic.C_BPartner_ID=").Append(m_C_BPartner_ID);
        }

        // bug - [ 1713317 ] Generate Shipments (manual) show locked records
        /* begin - Exclude locked records; @Trifon */
        var AD_User_ID = Env.GetContextAsInt(Env.GetCtx(), "#AD_User_ID");
        var lockedIDs = MPrivateAccess.GetLockedRecordWhere(MOrder.Table_ID, AD_User_ID);
        if (!string.IsNullOrEmpty(lockedIDs))
        {
            if (sql.Length > 0)
            {
                _ = sql.Append(" AND ");
            }

            _ = sql.Append("C_Order_ID").Append(lockedIDs);
        }
        /* eng - Exclude locked records; @Trifon */

        //
        _ = sql.Append(" ORDER BY o.Name,bp.Name,DateOrdered");

        return sql.ToString();
    }

    /// <summary>
    /// SQL of the vendor RMAs that need to be shipped (Java <c>getRMASql</c>).
    /// </summary>
    /// <returns>the SQL.</returns>
    private string GetRmaSql()
    {
        var sql = new System.Text.StringBuilder();

        _ = sql.Append("SELECT rma.M_RMA_ID, org.Name, dt.Name, rma.DocumentNo, bp.Name, rma.Created, rma.Amt ");
        _ = sql.Append("FROM M_RMA rma INNER JOIN AD_Org org ON rma.AD_Org_ID=org.AD_Org_ID ");
        _ = sql.Append("INNER JOIN C_DocType dt ON rma.C_DocType_ID=dt.C_DocType_ID ");
        _ = sql.Append("INNER JOIN C_BPartner bp ON rma.C_BPartner_ID=bp.C_BPartner_ID ");
        _ = sql.Append("INNER JOIN M_InOut io ON rma.InOut_ID=io.M_InOut_ID ");
        _ = sql.Append("WHERE rma.DocStatus='CO' ");
        _ = sql.Append("AND dt.DocBaseType = 'POO' ");
        _ = sql.Append("AND EXISTS (SELECT * FROM M_RMA r INNER JOIN M_RMALine rl ");
        _ = sql.Append("ON r.M_RMA_ID=rl.M_RMA_ID WHERE r.M_RMA_ID=rma.M_RMA_ID ");
        _ = sql.Append("AND rl.IsActive='Y' AND rl.M_InOutLine_ID > 0 AND rl.QtyDelivered < rl.Qty) ");
        _ = sql.Append("AND NOT EXISTS (SELECT * FROM M_InOut oio WHERE oio.M_RMA_ID=rma.M_RMA_ID ");
        _ = sql.Append("AND oio.DocStatus IN ('IP', 'CO', 'CL')) ");
        _ = sql.Append("AND rma.AD_Client_ID=?");

        if (m_M_Warehouse_ID is not null)
        {
            _ = sql.Append(" AND io.M_Warehouse_ID=").Append(m_M_Warehouse_ID);
        }

        if (m_C_BPartner_ID is not null)
        {
            _ = sql.Append(" AND bp.C_BPartner_ID=").Append(m_C_BPartner_ID);
        }

        var AD_User_ID = Env.GetContextAsInt(Env.GetCtx(), "#AD_User_ID");
        var lockedIDs = MPrivateAccess.GetLockedRecordWhere(MRMA.Table_ID, AD_User_ID);
        if (!string.IsNullOrEmpty(lockedIDs))
        {
            _ = sql.Append(" AND rma.M_RMA_ID").Append(lockedIDs);
        }

        _ = sql.Append(" ORDER BY org.Name, bp.Name, rma.Created ");

        return sql.ToString();
    }

    /// <summary>
    /// Queries the candidates into the grid (Java <c>executeQuery</c>).
    /// </summary>
    private void ExecuteQuery()
    {
        s_log.Info("");
        var AD_Client_ID = Env.GetAD_Client_ID(Env.GetCtx());

        var sql = "";

        var docTypeKNPair = m_cmbDocType.SelectedItem as KeyNamePair;

        if (docTypeKNPair?.Key == MRMA.Table_ID)
        {
            sql = GetRmaSql();
        }
        else
        {
            sql = GetOrderSql();
        }

        s_log.Fine(sql);
        // reset table
        var row = 0;
        m_filling = true;
        m_miniTable.SetRowCount(row);
        // Execute
        try
        {
            var parameters = new List<object?> { AD_Client_ID };
            using var pstmt = DB.PrepareStatement(sql, parameters);
            using var rs = pstmt.ExecuteReader();
            //
            while (rs.Read())
            {
                // extend table
                m_miniTable.SetRowCount(row + 1);
                // set values
                m_miniTable.SetValueAt(new IDColumn(JdbcRead.GetInt(rs, 0)), row, 0);	// C_Order_ID
                m_miniTable.SetValueAt(JdbcRead.GetString(rs, 1), row, 1);	// Org
                m_miniTable.SetValueAt(JdbcRead.GetString(rs, 2), row, 2);	// DocType
                m_miniTable.SetValueAt(JdbcRead.GetString(rs, 3), row, 3);	// Doc No
                m_miniTable.SetValueAt(JdbcRead.GetString(rs, 4), row, 4);	// BPartner
                m_miniTable.SetValueAt(JdbcRead.GetTimestamp(rs, 5), row, 5);	// DateOrdered
                m_miniTable.SetValueAt(JdbcRead.GetDecimal(rs, 6), row, 6);	// TotalLines
                // prepare next
                row++;
            }
        }
        catch (Exception e) when (e is System.Data.Common.DbException or InvalidOperationException)
        {
            s_log.Log(LogLevel.Severe, sql, e);
        }
        finally
        {
            m_filling = false;
        }

        //
        m_miniTable.AutoSize();
        // statusBar.setStatusDB(String.valueOf(miniTable.getRowCount()));
    }

    /// <summary>
    /// Releases the panel (Java <c>FormPanel.dispose()</c>): the hosting frame is disposed and forgotten.
    /// </summary>
    /// <remarks>
    /// The method is implemented explicitly (<see cref="FormPanel.Dispose"/>) because the class derives from
    /// <see cref="CPanel"/> and therefore already has the inherited <see cref="Control.Dispose()"/> — the convention the ported
    /// <see cref="FormPanel"/> documents; <see cref="DisposeForm"/> is the internal entry point.
    /// </remarks>
    void FormPanel.Dispose() => DisposeForm();

    /// <summary>Body of <see cref="FormPanel.Dispose"/> (Java <c>dispose</c>).</summary>
    private void DisposeForm()
    {
        if (m_frame is not null)
        {
            m_frame.Dispose();
        }

        m_frame = null;
    }

    /// <summary>
    /// Action listener of the confirm panels and of the document-type selector (Java <c>actionPerformed</c>).
    /// </summary>
    /// <param name="source">the control that raised the action (Java's <c>e.getSource()</c>), or <see langword="null"/>.</param>
    /// <param name="actionCommand">the action command (Java's <c>e.getActionCommand()</c>).</param>
    public void ActionPerformed(Control? source, string? actionCommand)
    {
        s_log.Info("Cmd=" + actionCommand);
        //
        if (ConfirmPanel.A_CANCEL.Equals(actionCommand, StringComparison.Ordinal))
        {
            DisposeForm();
            return;
        }

        if (ReferenceEquals(source, m_cmbDocType))
        {
            ExecuteQuery();
            return;
        }

        //
        SaveSelection();
        if (m_selection is { Count: > 0 } && m_selectionActive	// on selection tab
            && m_M_Warehouse_ID is not null)
        {
            GenerateShipments();
        }
        else
        {
            DisposeForm();
        }
    }

    /// <summary>
    /// Vetoable change listener — requery (Java <c>vetoableChange</c>).
    /// </summary>
    /// <param name="evt">the event.</param>
    public void VetoableChange(PropertyChangeEvent evt)
    {
        ArgumentNullException.ThrowIfNull(evt);

        s_log.Info(evt.PropertyName + "=" + evt.NewValue);
        if (string.Equals(evt.PropertyName, "M_Warehouse_ID", StringComparison.Ordinal))
        {
            m_M_Warehouse_ID = evt.NewValue;
        }

        if (string.Equals(evt.PropertyName, "C_BPartner_ID", StringComparison.Ordinal))
        {
            m_C_BPartner_ID = evt.NewValue;
            m_fBPartner?.SetValue(m_C_BPartner_ID);	// display value
        }

        ExecuteQuery();
    }

    /// <summary>
    /// Change listener of the tabbed pane (Java <c>stateChanged</c>): the selection tab is index 0.
    /// </summary>
    public void StateChanged()
    {
        var index = m_tabbedPane.SelectedIndex;
        m_selectionActive = index == 0;
    }

    /// <summary>
    /// Table model listener: shows the number of selected rows in the status bar (Java <c>tableChanged</c>).
    /// </summary>
    public void TableChanged()
    {
        if (m_filling)
        {
            return;
        }

        var rowsSelected = 0;
        var rows = m_miniTable.GetRowCount();
        for (var i = 0; i < rows; i++)
        {
            if (m_miniTable.GetValueAt(i, 0) is IDColumn id && id.IsSelected())
            {
                rowsSelected++;
            }
        }

        m_statusBar.SetStatusDB(" " + rowsSelected + " ");
    }

    /// <summary>
    /// Saves the selection into <see cref="m_selection"/> (Java <c>saveSelection</c>).
    /// </summary>
    private void SaveSelection()
    {
        s_log.Info("");
        // ID selection may be pending
        m_miniTable.EndEdit();
        // Array of Integers
        var results = new List<int>();
        m_selection = null;

        // Get selected entries
        var rows = m_miniTable.GetRowCount();
        for (var i = 0; i < rows; i++)
        {
            // ID in column 0
            if (m_miniTable.GetValueAt(i, 0) is IDColumn id && id.IsSelected()
                && id.GetRecord_ID() is int recordId)
            {
                results.Add(recordId);
            }
        }

        if (results.Count == 0)
        {
            return;
        }

        s_log.Config("Selected #" + results.Count);
        m_selection = results;
    }

    /// <summary>
    /// Generates the shipments: creates the process instance and the <c>T_Selection</c> rows and runs
    /// <c>M_InOut_Generate</c>/<c>M_InOut_GenerateRMA</c> (Java <c>generateShipments</c>).
    /// </summary>
    private void GenerateShipments()
    {
        s_log.Info("M_Warehouse_ID=" + m_M_Warehouse_ID);
        var trxName = Trx.CreateTrxName("IOG");
        var trx = Trx.Get(trxName, true);	// trx needs to be committed too
        if (trx is null || m_selection is null)
        {
            return;
        }

        m_selectionActive = false;	// prevents from being called twice
        m_statusBar.SetStatusLine(Msg.GetMsg(Env.GetCtx(), "InOutGenerateGen"));
        m_statusBar.SetStatusDB(m_selection.Count.ToString(System.Globalization.CultureInfo.InvariantCulture));

        // Prepare Process
        int AD_Process_ID;
        var docTypeKNPair = m_cmbDocType.SelectedItem as KeyNamePair;

        if (docTypeKNPair?.Key == MRMA.Table_ID)
        {
            AD_Process_ID = 52001;	// M_InOut_GenerateRMA - org.adempiere.process.InOutGenerateRMA
        }
        else
        {
            AD_Process_ID = 199;	// M_InOut_Generate - org.compiere.process.InOutGenerate
        }

        var instance = new MPInstance(Env.GetCtx(), AD_Process_ID, 0);
        if (!instance.Save())
        {
            m_info.SetText(Msg.GetMsg(Env.GetCtx(), "ProcessNoInstance"));
            return;
        }

        // insert selection
        if (!InsertSelection(instance.AD_PInstance_ID, m_selection, trxName, trx))
        {
            return;
        }

        // call process
        var pi = new ProcessInfo("VInOutGen", AD_Process_ID);
        pi.SetAD_PInstance_ID(instance.AD_PInstance_ID);

        // Add Parameter - Selection=Y
        var ip = new MPInstancePara(instance, 10);
        ip.SetParameter("Selection", "Y");
        if (!ip.Save())
        {
            const string msg = "No Parameter added";	// not translated
            m_info.SetText(msg);
            s_log.Log(LogLevel.Severe, msg);
            return;
        }

        // Add Parameter - M_Warehouse_ID=x
        ip = new MPInstancePara(instance, 20);
        ip.SetParameter("M_Warehouse_ID",
            int.Parse(m_M_Warehouse_ID!.ToString() ?? "0", System.Globalization.CultureInfo.InvariantCulture));        if (!ip.Save())
        {
            const string msg = "No Parameter added";	// not translated
            m_info.SetText(msg);
            s_log.Log(LogLevel.Severe, msg);
            return;
        }

        // Execute Process
        var worker = new ProcessCtl(this, Env.GetWindowNo(this), pi, trx);
        worker.Start();	// complete tasks in unlockUI / generateShipments_complete
        //
    }

    /// <summary>
    /// Inserts the selected ids into <c>T_Selection</c> in batches of 1000 (Java's inline insert loop).
    /// </summary>
    /// <param name="adPInstanceId">the instance id.</param>
    /// <param name="selection">the selected ids.</param>
    /// <param name="trxName">the transaction name.</param>
    /// <param name="trx">the transaction.</param>
    /// <returns><see langword="true"/> when every batch was written.</returns>
    private bool InsertSelection(int adPInstanceId, List<int> selection, string? trxName, Trx trx)
    {
        var insert = new System.Text.StringBuilder();
        _ = insert.Append("INSERT INTO T_SELECTION(AD_PINSTANCE_ID, T_SELECTION_ID) ");
        var counter = 0;
        foreach (var selectedId in selection)
        {
            counter++;
            if (counter > 1)
            {
                _ = insert.Append(" UNION ");
            }

            _ = insert.Append("SELECT ");
            _ = insert.Append(adPInstanceId);
            _ = insert.Append(", ");
            _ = insert.Append(selectedId);
            _ = insert.Append(" FROM DUAL ");

            if (counter == 1000)
            {
                if (DB.ExecuteUpdate(insert.ToString(), parameters: null, trxName) < 0)
                {
                    const string msg = "No Shipments";	// not translated!
                    s_log.Config(msg);
                    m_info.SetText(msg);
                    _ = trx.Rollback();
                    return false;
                }

                insert = new System.Text.StringBuilder();
                _ = insert.Append("INSERT INTO T_SELECTION(AD_PINSTANCE_ID, T_SELECTION_ID) ");
                counter = 0;
            }
        }

        if (counter > 0 && DB.ExecuteUpdate(insert.ToString(), parameters: null, trxName) < 0)
        {
            const string msg = "No Shipments";	// not translated!
            s_log.Config(msg);
            m_info.SetText(msg);
            _ = trx.Rollback();
            return false;
        }

        return true;
    }

    /// <summary>
    /// Completes the shipment generation: shows the log and prints the generated shipments (Java
    /// <c>generateShipments_complete</c>).
    /// </summary>
    /// <param name="pi">the process info.</param>
    private void GenerateShipmentsComplete(ProcessInfo pi)
    {
        // Switch Tabs
        m_tabbedPane.SelectedIndex = 1;
        _ = m_iText.Append("<b>").Append(pi.GetSummary())
            .Append("</b><br>(")
            .Append(Msg.GetMsg(Env.GetCtx(), "InOutGenerateInfo"))
            //  Shipments are generated depending on the Delivery Rule selection in the Order
            .Append(")<br>")
            .Append(pi.GetLogInfo(true));
        m_info.SetText(m_iText.ToString());

        // Get results
        var ids = pi.GetIDs();
        if (ids is null || ids.Length == 0)
        {
            return;
        }

        s_log.Config("PrintItems=" + ids.Length);

        m_confirmPanelGen.GetOKButton().Enabled = false;
        // OK to print shipments
        if (ADialog.Ask(m_WindowNo, this, "PrintShipments"))
        {
            Cursor = Cursors.WaitCursor;
            //	Java loops on ADialogDialog.A_CANCEL (the dialog is not ported; see the class remarks).
            foreach (var M_InOut_ID in ids)
            {
                _ = ReportCtl.StartDocumentPrint(ReportEngine.SHIPMENT, M_InOut_ID, this, Env.GetWindowNo(this), true);
            }

            Cursor = Cursors.Default;
        }

        //
        m_confirmPanelGen.GetOKButton().Enabled = true;
    }

    /// <summary>
    /// Generates the invoices from the selected shipments: creates the process instance and the <c>T_Selection</c> rows and
    /// runs <c>C_InvoiceCreate</c>/<c>C_Invoice_GenerateRMA</c> (Java <c>generateInvoices</c>).
    /// </summary>
    private void GenerateInvoices()
    {
        var trxName = Trx.CreateTrxName("IVG");
        var trx = Trx.Get(trxName, true);	// trx needs to be committed too
        if (trx is null || m_selection is null)
        {
            return;
        }

        m_selectionActive = false;	// prevents from being called twice
        m_statusBar.SetStatusLine(Msg.GetMsg(Env.GetCtx(), "InvGenerateGen"));
        m_statusBar.SetStatusDB(m_selection.Count.ToString(System.Globalization.CultureInfo.InvariantCulture));

        // Prepare Process
        int AD_Process_ID;
        var docTypeKNPair = m_cmbDocType.SelectedItem as KeyNamePair;

        if (docTypeKNPair?.Key == MRMA.Table_ID)
        {
            AD_Process_ID = 52002;	// C_Invoice_GenerateRMA - org.adempiere.process.InvoiceGenerateRMA
        }
        else
        {
            AD_Process_ID = 134;	// HARDCODED C_InvoiceCreate
        }

        var instance = new MPInstance(Env.GetCtx(), AD_Process_ID, 0);
        if (!instance.Save())
        {
            m_info.SetText(Msg.GetMsg(Env.GetCtx(), "ProcessNoInstance"));
            return;
        }

        // insert selection (Selection exist from shipment)
        if (!InsertSelection(instance.AD_PInstance_ID, m_selection, trxName, trx))
        {
            return;
        }

        var pi = new ProcessInfo("", AD_Process_ID);
        pi.SetAD_PInstance_ID(instance.AD_PInstance_ID);

        // Add Parameters
        var para = new MPInstancePara(instance, 10);
        para.SetParameter("Selection", "Y");
        if (!para.Save())
        {
            const string msg = "No Selection Parameter added";	// not translated
            m_info.SetText(msg);
            s_log.Log(LogLevel.Severe, msg);
            return;
        }

        para = new MPInstancePara(instance, 20);
        para.SetParameter("DocAction", "CO");
        if (!para.Save())
        {
            const string msg = "No DocAction Parameter added";	// not translated
            m_info.SetText(msg);
            s_log.Log(LogLevel.Severe, msg);
            return;
        }

        // Execute Process
        var worker = new ProcessCtl(this, Env.GetWindowNo(this), pi, trx);
        worker.Start();	// complete tasks in unlockUI / generateInvoice_complete
    }

    /// <summary>
    /// Completes the invoice generation: shows the log and prints the generated invoices (Java
    /// <c>generateInvoice_complete</c>).
    /// </summary>
    /// <param name="pi">the process info.</param>
    private void GenerateInvoiceComplete(ProcessInfo pi)
    {
        // Switch Tabs
        m_tabbedPane.SelectedIndex = 1;
        _ = m_iText.Append("<b>").Append(pi.GetSummary())
            .Append("</b><br>(")
            .Append(Msg.GetMsg(Env.GetCtx(), "InvGenerateInfo"))
            //	Invoices are generated depending on the Invoicing Rule selection in the Order
            .Append(")<br>")
            .Append(pi.GetLogInfo(true));
        m_info.SetText(m_iText.ToString());

        // Get results
        var ids = pi.GetIDs();
        if (ids is null || ids.Length == 0)
        {
            return;
        }

        m_confirmPanelGen.GetOKButton().Enabled = false;
        // OK to print invoices
        if (ADialog.Ask(m_WindowNo, this, "PrintInvoices"))
        {
            Cursor = Cursors.WaitCursor;
            //	Java loops on ADialogDialog.A_CANCEL (the dialog is not ported; see the class remarks).
            foreach (var C_Invoice_ID in ids)
            {
                _ = ReportCtl.StartDocumentPrint(ReportEngine.INVOICE, C_Invoice_ID, this, Env.GetWindowNo(this), true);
            }

            Cursor = Cursors.Default;
        }

        //
        m_confirmPanelGen.GetOKButton().Enabled = true;
    }

    /// <summary>
    /// Locks the user interface while the process runs (Java <c>lockUI</c>).
    /// </summary>
    /// <param name="pi">the process info.</param>
    public void LockUI(ProcessInfo pi)
    {
        _ = pi;
        Cursor = Cursors.WaitCursor;
        Enabled = false;
    }

    /// <summary>
    /// Unlocks the user interface and completes the generation (Java <c>unlockUI</c>).
    /// </summary>
    /// <param name="pi">the process info.</param>
    public void UnlockUI(ProcessInfo pi)
    {
        if (pi.GetAD_Process_ID() == 199)
        {
            GenerateShipmentsComplete(pi);
            GenerateInvoices();
        }

        if (pi.GetAD_Process_ID() == 134)
        {
            GenerateInvoiceComplete(pi);
            Enabled = true;
            Cursor = Cursors.Default;
        }
    }

    /// <summary>
    /// Whether the UI is locked — the Java body returns the panel's enabled state (kept verbatim).
    /// </summary>
    /// <returns>the panel's <see cref="Control.Enabled"/> state.</returns>
    public bool IsUILocked() => Enabled;

    /// <summary>Asynchronous process hook (Java <c>executeASync</c>): nothing to do.</summary>
    /// <param name="pi">the process info.</param>
    public void ExecuteASync(ProcessInfo pi) => _ = pi;

    /// <summary>The string representation (kept for logging parity).</summary>
    /// <returns>the text.</returns>
    public override string ToString() => "VInOutInvoiceGen[" + m_WindowNo + "]";
}
