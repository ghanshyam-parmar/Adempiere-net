using System.Globalization;
using System.Text;
using Adempiere.Plaf;
using Compiere.Grid.Ed;
using Compiere.MiniGrid;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Model.Lookup;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps.Search;

/// <summary>
/// Invoice search window: finds <c>C_Invoice</c> records by document number, description, business partner, order, date
/// range, amount range and the paid / sales-order flags, and shows the selected invoice's payment schedule in the detail
/// pane. Port of <c>org.compiere.apps.search.InfoInvoice</c>.
/// </summary>
/// <remarks>
/// <para>The Java window extends the ported <see cref="Info"/> dialog and contributes: the criteria fields it adds to
/// <see cref="Info.p_criteriaGrid"/>, the invoice table layout, the payment-schedule (<c>C_Invoice_v</c>) detail table that
/// is loaded whenever the lead row changes, and the SQL where/parameter pair.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JDialog</c> → the ported <see cref="Info"/> (a <see cref="Form"/>); <c>setTitle</c> → <see cref="Form.Text"/>,
/// whose ported override strips the mnemonic marker exactly like Java's <c>setTitle</c>.</item>
/// <item><c>JPanel</c> → <see cref="CPanel"/>; <c>JLabel</c> → <see cref="CLabel"/>; <c>CTextField</c>,
/// <c>VLookup</c>, <c>VDate</c>, <c>VNumber</c> and <c>VCheckBox</c> → the ported editors of the same names;
/// <c>setBackground(Color)</c> on a text field → <see cref="Control.BackColor"/> (the ported <see cref="CTextField"/> has no
/// <c>setBackground(Color)</c>; its <c>SetBackground(bool)</c> is the error state); <c>setToolTipText</c> on a date/number
/// editor → the ported <see cref="ToolTip"/> provider, because those editors are composite panels with no tooltip property
/// (the same substitution the ported <see cref="Info"/> makes for its auto-refresh check box).</item>
/// <item><c>p_criteriaGrid.add(field, new ALayoutConstraint(row, col))</c>: <see cref="Info"/> creates its
/// <c>p_criteriaGrid</c> as a plain <see cref="CPanel"/> and its own remarks record that Java's
/// <c>p_criteriaGrid.setLayout(new ALayout())</c> (done by <c>Info.jbInit</c> in Java) has no port counterpart - a
/// <see cref="Control"/>'s layout engine cannot be replaced after construction. This class therefore installs the ported
/// <see cref="ALayout"/> on a <see cref="CPanel"/> that is docked to fill <c>p_criteriaGrid</c> and adds the criteria there
/// (<see cref="AddCriteria"/>): the same manager, the same <see cref="ALayoutConstraint"/> row/column values and the same
/// arrangement as Java. The composite date and amount panels Java also gives an <c>ALayout(0, 0, true)</c> are constructed <i>with</i> their engine (<see cref="AddField"/>).</item>
/// <item><c>MiniTable</c> → the ported <see cref="MiniTable"/>; <c>prepareTable</c>/<c>loadTable</c>/<c>autoSize</c>/
/// <c>setShowTotals</c>/<c>getSelectedRowKey</c>/<c>getLeadRowKey</c> → the ported <c>PascalCase</c> members.
/// <c>setRowSelectionAllowed(true)</c> has no member: the ported <see cref="MiniTable.PrepareTable"/> already puts the grid
/// into full-row selection (its own remarks record that).</item>
/// <item><c>JScrollPane</c> → <see cref="CScrollPane"/>; <c>BorderLayout</c> has no WinForms value counterpart, so the
/// arrangement is expressed with <see cref="Control.Dock"/> (CENTER → <see cref="DockStyle.Fill"/>);
/// <c>TableLayoutPanel</c>/<c>CollapsiblePanel</c> carry the detail pane, whose SwingX <c>setTitle</c> is
/// <see cref="CollapsiblePanel.SetTitle"/> and whose <c>add</c> is <see cref="CollapsiblePanel.Add"/> (the ported
/// <c>JXTaskPane</c> substitute documented by <see cref="Info"/>).</item>
/// <item><c>Dimension</c> → <see cref="Size"/>. Java's <c>tablePanel.setPreferredSize(...)</c> has no WinForms counterpart —
/// a control's preferred size is read-only — so the same values drive <see cref="Control.MinimumSize"/>, the substitution
/// the port's other forms document (<c>AChat</c>, <c>PAPanel</c>).</item>
/// <item><c>ActionListener</c> → the ported editors' action events: <c>addActionListener</c> on
/// <c>VLookup</c>/<c>VDate</c>/<c>VNumber</c>/<c>VCheckBox</c> is <c>AddActionListener(EventHandler)</c>, and on a
/// <c>CTextField</c> (a WinForms text field has no action event) the Swing "action on ENTER" is reproduced by
/// <see cref="AddEnterAction"/> (a <c>KeyDown</c> handler); all of them call <see cref="Info.ActionPerformed"/>(command,
/// source), the port's counterpart of <c>actionPerformed(ActionEvent)</c>. Java does not override
/// <c>actionPerformed</c> in this class.</item>
/// <item><c>SwingUtilities.invokeLater</c> → <see cref="Control.BeginInvoke(Delegate)"/> (the ported <c>WFPanel</c> mapping);
/// when the window has no handle yet the work runs inline, which is the same "deferred to the event loop" ordering for a
/// dialog that is still being constructed.</item>
/// <item><c>DB.prepareStatement(sql, null)</c>/<c>pstmt.setInt(1, …)</c>/<c>scheduleTbl.loadTable(rs)</c> → the ported
/// <see cref="DB.PrepareStatement(string,IReadOnlyList{object?},string?,int)"/> with its positional parameter list and a
/// <see cref="System.Data.Common.DbDataReader"/>; <c>DB.close(rs, pstmt)</c> becomes the <c>using</c> scopes.</item>
/// <item><c>BigDecimal</c> → <see cref="decimal"/>; <c>Timestamp</c> → <see cref="DateTime"/>; <c>Integer</c> →
/// <see cref="int"/>; <c>Class&lt;?&gt;</c> → <see cref="Type"/>; <c>ColumnInfo</c> → the ported
/// <see cref="Compiere.MiniGrid.ColumnInfo"/> (the sub-table keeps Java's plain <c>ColumnInfo</c>, the main table its
/// <see cref="Info_Column"/> subclass).</item>
/// <item><c>Env.TAB_INFO</c> and <c>Env.getContext(ctx, WindowNo, TabNo, context, onlyTab)</c> are ported and used
/// directly; the <c>"WinNo|TabNo|Context"</c> reads go through <see cref="Env.GetContextAsInt(IDictionary{string,object?}?,int,int,string?)"/>.</item>
/// <item>Java's <c>protected</c> constructors are widened to <c>protected internal</c> so that the same-namespace
/// <see cref="Info.Create"/> factory can construct the window — Java's <c>protected</c> also grants package access — the
/// same widening the ported <c>CDialog</c> and <c>VLookup</c> record.</item>
/// <item><c>AEnv.positionCenterWindow(frame, this)</c> → <see cref="AEnv.PositionCenterWindow"/>, the ported
/// owner-relative centring (screen-centred when there is no owner) — the same call the ported <see cref="Info.Create"/>
/// makes for the same Java method.</item>
/// </list>
/// <para><b>Kept Java behaviour and port gaps:</b></para>
/// <list type="bullet">
/// <item>Java's <c>scanParam</c>-style context tests compare <c>id == "Y"</c> by reference; the port compares the values
/// (<see cref="string.Equals(string?,string?,StringComparison)"/>), which is what those identity tests achieve when the
/// context value is the interned literal Java stores.</item>
/// <item>The <c>C_BPartner_ID</c>, <c>C_Order_ID</c> and <c>C_Invoice_ID</c> context lookups read tab
/// <see cref="Info.p_TabNo"/>, which the ported <see cref="Info"/> cannot determine (it is 0 — a documented gap of the base
/// class), so those criteria are normally not pre-filled.</item>
/// <item><c>scheduleTbl.addMouseListener(this)</c> → the ported <see cref="Info.MouseClicked"/> is wired to the schedule
/// table's double click; Java handed <c>this</c> to both tables, and that listener only ever looks at
/// <c>p_table</c>'s selected row, so the behaviour is the same.</item>
/// <item>Java's private <c>refresh</c> cannot keep its name: <see cref="Control.Refresh()"/> is a public member of the
/// ported form hierarchy, so the deferred call is <see cref="RefreshSchedule"/> and its body <see cref="LoadSchedule"/> (the
/// same reason the ported <see cref="Info"/> renames Java's <c>dispose</c>).</item>
/// <item>The Java source constructs the invoice with <c>record_id</c> (not with the context id it just read) in the
/// <c>C_Invoice_ID</c> branch of <c>initInfo</c>; that is kept verbatim.</item>
/// </list>
/// </remarks>
public class InfoInvoice : Info
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = 2119484421367033632L;

    /// <summary>The "AND" criteria layout of <c>p_criteriaGrid</c> (see the type remarks).</summary>
    private ALayout m_criteriaLayout = null!;

    /// <summary>The panel that carries the criteria layout (docked to fill <c>p_criteriaGrid</c>; see the type
    /// remarks).</summary>
    private CPanel m_criteriaPanel = null!;

    /// <summary>Tooltip provider for the composite editors, which have no tooltip property of their own (Java
    /// <c>setToolTipText</c>).</summary>
    private readonly ToolTip m_criteriaToolTip = new();

    /// <summary>The record to find, or 0 (Java <c>fieldID</c>).</summary>
    private int fieldID;

    /// <summary>Document number label (Java <c>lDocumentNo</c>).</summary>
    private readonly CLabel lDocumentNo = new(Msg.Translate(Env.GetCtx(), "DocumentNo"));

    /// <summary>Document number field (Java <c>fDocumentNo</c>).</summary>
    private readonly CTextField fDocumentNo = new(10);

    /// <summary>Description label (Java <c>lDescription</c>).</summary>
    private readonly CLabel lDescription = new(Msg.Translate(Env.GetCtx(), "Description"));

    /// <summary>Description field (Java <c>fDescription</c>).</summary>
    private readonly CTextField fDescription = new(10);

    /// <summary>Business partner label (Java <c>lBPartner_ID</c>).</summary>
    private readonly CLabel lBPartner_ID = new(Msg.Translate(Env.GetCtx(), "BPartner"));

    /// <summary>Business partner lookup (Java <c>fBPartner_ID</c>), created in <see cref="StatInit"/>.</summary>
    private VLookup fBPartner_ID = null!;

    /// <summary>Order label (Java <c>lOrder_ID</c>).</summary>
    private readonly CLabel lOrder_ID = new(Msg.Translate(Env.GetCtx(), "C_Order_ID"));

    /// <summary>Order lookup (Java <c>fOrder_ID</c>), created in <see cref="StatInit"/>.</summary>
    private VLookup fOrder_ID = null!;

    /// <summary>Paid check box (Java <c>fIsPaid</c>).</summary>
    private readonly VCheckBox fIsPaid = new("IsPaid", false, false, true, Msg.Translate(Env.GetCtx(), "IsPaid"), "",
        false);

    /// <summary>Sales-order check box (Java <c>fIsSOTrx</c>).</summary>
    private readonly VCheckBox fIsSOTrx = new("IsSOTrx", false, false, true, Msg.Translate(Env.GetCtx(), "IsSOTrx"), "",
        false);

    /// <summary>Invoice-date from label (Java <c>lDateFrom</c>).</summary>
    private readonly CLabel lDateFrom = new(Msg.Translate(Env.GetCtx(), "DateInvoiced"));

    /// <summary>Invoice-date from editor (Java <c>fDateFrom</c>).</summary>
    private readonly VDate fDateFrom = new("DateFrom", false, false, true, DisplayType.Date,
        Msg.Translate(Env.GetCtx(), "DateFrom"));

    /// <summary>Range separator label (Java <c>lDateTo</c>).</summary>
    private readonly CLabel lDateTo = new("-  ");

    /// <summary>Invoice-date to editor (Java <c>fDateTo</c>).</summary>
    private readonly VDate fDateTo = new("DateTo", false, false, true, DisplayType.Date,
        Msg.Translate(Env.GetCtx(), "DateTo"));

    /// <summary>Amount from label (Java <c>lAmtFrom</c>).</summary>
    private readonly CLabel lAmtFrom = new(Msg.Translate(Env.GetCtx(), "GrandTotal"));

    /// <summary>Amount from editor (Java <c>fAmtFrom</c>).</summary>
    private readonly VNumber fAmtFrom = new("AmtFrom", false, false, true, DisplayType.Amount,
        Msg.Translate(Env.GetCtx(), "AmtFrom"));

    /// <summary>Amount separator label (Java <c>lAmtTo</c>).</summary>
    private readonly CLabel lAmtTo = new("-  ");

    /// <summary>Amount to editor (Java <c>fAmtTo</c>).</summary>
    private readonly VNumber fAmtTo = new("AmtTo", false, false, true, DisplayType.Amount,
        Msg.Translate(Env.GetCtx(), "AmtTo"));

    /// <summary>The invoice whose payment schedule is shown, or 0 (Java <c>m_C_Invoice_ID</c>).</summary>
    private int m_C_Invoice_ID;

    /// <summary>The payment-schedule table (Java <c>scheduleTbl</c>).</summary>
    private readonly MiniTable scheduleTbl = new();

    /// <summary>The select statement of the payment-schedule table (Java <c>m_sqlSchedule</c>), built in
    /// <see cref="StatInit"/>.</summary>
    private string? m_sqlSchedule;

    /// <summary>The panel that holds the payment-schedule scroll pane (Java <c>tablePanel</c>).</summary>
    private readonly CPanel tablePanel = new();

    /// <summary>From clause (Java <c>s_From</c>).</summary>
    private static readonly string s_From = " C_Invoice i";

    /// <summary>Order clause (Java <c>s_Order</c>).</summary>
    private static readonly string s_Order = " i.DateInvoiced desc, i.DocumentNo";

    /// <summary>Column info array of the invoice table (Java <c>s_Layout</c>).</summary>
    private static readonly Info_Column[] s_Layout =
    {
        new(" ", "i.C_Invoice_ID", typeof(IDColumn)),
        new(Msg.Translate(Env.GetCtx(), "C_BPartner_ID"),
            "(SELECT Name FROM C_BPartner bp WHERE bp.C_BPartner_ID=i.C_BPartner_ID)", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "DateInvoiced"), "i.DateInvoiced", typeof(DateTime)),
        new(Msg.Translate(Env.GetCtx(), "DocumentNo"), "i.DocumentNo", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "C_Currency_ID"),
            "(SELECT ISO_Code FROM C_Currency c WHERE c.C_Currency_ID=i.C_Currency_ID)", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "GrandTotal"), "i.GrandTotal", typeof(decimal)),
        new(Msg.Translate(Env.GetCtx(), "ConvertedAmount"),
            "currencyBase(i.GrandTotal, i.C_Currency_ID, i.DateAcct, i.AD_Client_ID, i.AD_Org_ID)", typeof(decimal)),
        new(Msg.Translate(Env.GetCtx(), "OpenAmt"), "invoiceOpen(C_Invoice_ID,0)", typeof(decimal), true, true, null),
        new(Msg.Translate(Env.GetCtx(), "C_PaymentTerm_ID"),
            "(SELECT pt.Name FROM C_PaymentTerm pt WHERE pt.C_PaymentTerm_ID = i.C_PaymentTerm_ID)", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "IsPaid"), "i.IsPaid", typeof(bool)),
        new(Msg.Translate(Env.GetCtx(), "IsSOTrx"), "i.IsSOTrx", typeof(bool)),
        new(Msg.Translate(Env.GetCtx(), "Description"), "i.Description", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "POReference"), "i.POReference", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "DocStatus"), "i.docstatus", typeof(string)),
    };

    //  Invoice payment schedule info
    /// <summary>From clause of the payment-schedule table (Java <c>s_subFrom</c>).</summary>
    private static readonly string s_subFrom = " C_Invoice_v i";

    /// <summary>Where clause of the payment-schedule table (Java <c>s_subWhere</c>).</summary>
    private static readonly string s_subWhere = "i.C_Invoice_ID = ?";

    /// <summary>The "payment # / #payments" SQL expression of the payment-schedule table (Java <c>numPayments</c>).</summary>
    private static readonly string numPayments =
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

    /// <summary>Column info array of the payment-schedule table (Java <c>s_subLayout</c>).</summary>
    private static readonly ColumnInfo[] s_subLayout =
    {
        new(" ", "i.C_InvoicePaySchedule_ID", typeof(IDColumn)),
        new(Msg.GetMsg(Env.GetCtx(), "Payment #"), numPayments, typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "DueDate"), "i.DueDate", typeof(DateTime)),
        new(Msg.Translate(Env.GetCtx(), "C_Currency_ID"),
            "(SELECT ISO_Code FROM C_Currency c WHERE c.C_Currency_ID=i.C_Currency_ID)", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "GrandTotal"), "i.GrandTotal", typeof(decimal)),
        new(Msg.Translate(Env.GetCtx(), "ConvertedAmount"),
            "currencyBase(i.GrandTotal, i.C_Currency_ID, i.DateAcct, i.AD_Client_ID, i.AD_Org_ID)", typeof(decimal)),
        new(Msg.Translate(Env.GetCtx(), "OpenAmt"), "invoiceOpen(C_Invoice_ID,C_InvoicePaySchedule_ID)",
            typeof(decimal), true, true, null),
        new(Msg.Translate(Env.GetCtx(), "IsPaid"),
            "CASE WHEN invoiceOpen(C_Invoice_ID,C_InvoicePaySchedule_ID) <= 0 THEN 'Y' ELSE 'N' END", typeof(bool)),
    };

    /// <summary>
    /// Detail constructor without a record id (Java <c>InfoInvoice(Frame, boolean, int, String, boolean, String)</c>,
    /// deprecated in Java in favour of the overload that takes a record id).
    /// </summary>
    /// <param name="frame">parent frame.</param>
    /// <param name="modal">whether the dialog is modal.</param>
    /// <param name="windowNo">window number.</param>
    /// <param name="value">query value to find.</param>
    /// <param name="multiSelection">whether multiple selection is allowed.</param>
    /// <param name="whereClause">where clause.</param>
    [Obsolete("Deprecated in Java: use the overload that takes a record id.")]
    protected internal InfoInvoice(Form? frame, bool modal, int windowNo, string? value, bool multiSelection,
        string? whereClause)
        : this(frame, modal, windowNo, 0, value, multiSelection, true, whereClause)
    {
    }

    /// <summary>
    /// Detail constructor (Java <c>InfoInvoice(Frame, boolean, int, int, String, boolean, boolean, String)</c>).
    /// </summary>
    /// <param name="frame">parent frame.</param>
    /// <param name="modal">whether the dialog is modal.</param>
    /// <param name="windowNo">window number.</param>
    /// <param name="record_id">the record id to find.</param>
    /// <param name="value">query value to find, exclusive of <paramref name="record_id"/>.</param>
    /// <param name="multiSelection">whether multiple selection is allowed.</param>
    /// <param name="saveResults">whether the results are saved (false for info only).</param>
    /// <param name="whereClause">where clause.</param>
    protected internal InfoInvoice(Form? frame, bool modal, int windowNo, int record_id, string? value,
        bool multiSelection, bool saveResults, string? whereClause)
        : base(frame, modal, windowNo, "i", "C_Invoice_ID", multiSelection, saveResults, whereClause)
    {
        Text = Msg.GetMsg(Env.GetCtx(), "InfoInvoice");
        //
        var where = new StringBuilder("i.IsActive='Y'");
        if (!string.IsNullOrEmpty(whereClause))
        {
            _ = where.Append(" AND ").Append(Compiere.Util.Util.Replace(whereClause, "C_Invoice.", "i."));
        }

        SetWhereClause(where.ToString());
        SetTableLayout(s_Layout);
        SetFromClause(s_From);
        SetOrderClause(s_Order);
        //
        SetShowTotals(true);
        StatInit();
        InitInfo(record_id, value);

        //  To get the focus after the table update
        m_heldLastFocus = fDocumentNo;

        //	AutoQuery
        if (AutoQuery() || record_id != 0
            || (!string.IsNullOrEmpty(value) && !string.Equals(value, "%", StringComparison.Ordinal)))
        {
            ExecuteQuery();
        }

        p_loadedOK = true;

        AEnv.PositionCenterWindow(frame, this);
    }   //  InfoInvoice

    /// <summary>Static setup: creates the criteria fields and the payment-schedule table (Java <c>statInit</c>).</summary>
    private void StatInit()
    {
        //  Setup the Grid (Java: Info.jbInit installs a new ALayout() on p_criteriaGrid - see the type remarks)
        m_criteriaLayout = new ALayout();
        m_criteriaPanel = new CPanel(m_criteriaLayout);
        p_criteriaGrid.Controls.Add(m_criteriaPanel);
        m_criteriaPanel.Dock = DockStyle.Fill;
        //
        lDocumentNo.SetLabelFor(fDocumentNo);
        fDocumentNo.BackColor = AdempierePLAF.GetInfoBackground();
        AddEnterAction(fDocumentNo);
        lDescription.SetLabelFor(fDescription);
        fDescription.BackColor = AdempierePLAF.GetInfoBackground();
        AddEnterAction(fDescription);
        fIsPaid.Checked = false;
        fIsPaid.AddActionListener((_, _) => ActionPerformed(string.Empty, fIsPaid));
        fIsSOTrx.Checked = !string.Equals(Env.GetContext(Env.GetCtx(), p_WindowNo, "IsSOTrx"), "N",
            StringComparison.Ordinal);
        fIsSOTrx.AddActionListener((_, _) => ActionPerformed(string.Empty, fIsSOTrx));
        //
        //	C_Invoice.C_BPartner_ID
        fBPartner_ID = new VLookup("C_BPartner_ID", false, false, true,
            MLookupFactory.Get(Env.GetCtx(), p_WindowNo, 0,
                MColumn.GetColumn_ID(MInvoice.Table_Name, MInvoice.COLUMNNAME_C_BPartner_ID),
                DisplayType.Search));
        lBPartner_ID.SetLabelFor(fBPartner_ID);
        fBPartner_ID.SetBackground(AdempierePLAF.GetInfoBackground());
        fBPartner_ID.AddActionListener((_, _) => ActionPerformed(string.Empty, fBPartner_ID));
        //	C_Invoice.C_Order_ID
        fOrder_ID = new VLookup("C_Order_ID", false, false, true,
            MLookupFactory.Get(Env.GetCtx(), p_WindowNo, 0,
                MColumn.GetColumn_ID(MInvoice.Table_Name, MInvoice.COLUMNNAME_C_Order_ID),
                DisplayType.Search));
        lOrder_ID.SetLabelFor(fOrder_ID);
        fOrder_ID.SetBackground(AdempierePLAF.GetInfoBackground());
        fOrder_ID.AddActionListener((_, _) => ActionPerformed(string.Empty, fOrder_ID));
        //
        lDateFrom.SetLabelFor(fDateFrom);
        fDateFrom.SetBackground(AdempierePLAF.GetInfoBackground());
        m_criteriaToolTip.SetToolTip(fDateFrom, Msg.Translate(Env.GetCtx(), "DateFrom"));
        lDateTo.SetLabelFor(fDateTo);
        fDateTo.SetBackground(AdempierePLAF.GetInfoBackground());
        m_criteriaToolTip.SetToolTip(fDateTo, Msg.Translate(Env.GetCtx(), "DateTo"));
        lAmtFrom.SetLabelFor(fAmtFrom);
        fAmtFrom.SetBackground(AdempierePLAF.GetInfoBackground());
        m_criteriaToolTip.SetToolTip(fAmtFrom, Msg.Translate(Env.GetCtx(), "AmtFrom"));
        lAmtTo.SetLabelFor(fAmtTo);
        fAmtTo.SetBackground(AdempierePLAF.GetInfoBackground());
        m_criteriaToolTip.SetToolTip(fAmtTo, Msg.Translate(Env.GetCtx(), "AmtTo"));

        //
        var amtLayout = new ALayout(0, 0, true);
        var amtPanel = new CPanel(amtLayout);
        AddField(amtLayout, amtPanel, fAmtFrom, new ALayoutConstraint(0, 0));
        AddField(amtLayout, amtPanel, lAmtTo, null);
        AddField(amtLayout, amtPanel, fAmtTo, null);

        var dateLayout = new ALayout(0, 0, true);
        var datePanel = new CPanel(dateLayout);
        AddField(dateLayout, datePanel, fDateFrom, new ALayoutConstraint(0, 0));
        AddField(dateLayout, datePanel, lDateTo, null);
        AddField(dateLayout, datePanel, fDateTo, null);

        //  First Row
        AddCriteria(lDocumentNo, new ALayoutConstraint(0, 0));
        AddCriteria(fDocumentNo, null);
        AddCriteria(lBPartner_ID, null);
        AddCriteria(fBPartner_ID, null);
        AddCriteria(fIsSOTrx, new ALayoutConstraint(0, 5));
        //  2nd Row
        AddCriteria(lDescription, new ALayoutConstraint(1, 0));
        AddCriteria(fDescription, null);
        AddCriteria(lDateFrom, null);
        AddCriteria(datePanel, null);
        AddCriteria(fIsPaid, new ALayoutConstraint(1, 5));
        //  3rd Row
        AddCriteria(lOrder_ID, new ALayoutConstraint(2, 0));
        AddCriteria(fOrder_ID, null);
        AddCriteria(lAmtFrom, null);
        AddCriteria(amtPanel, null);


        m_sqlSchedule = scheduleTbl.PrepareTable(s_subLayout, s_subFrom, s_subWhere, false, "i");
        //  Java: scheduleTbl.setRowSelectionAllowed(true) — the ported PrepareTable already selects full rows.
        scheduleTbl.SetMultiSelection(false);
        AddInfoMouseListener(scheduleTbl);
        scheduleTbl.SetShowTotals(true);
        scheduleTbl.AutoSize();

        //  Java: tablePanel.setPreferredSize(new Dimension(INFO_WIDTH, SCREEN_HEIGHT > 600 ? 255 : 110)) — a WinForms
        //  preferred size is read-only, so the same values drive MinimumSize (the substitution AChat/PAPanel document).
        tablePanel.MinimumSize = new Size(INFO_WIDTH, SCREEN_HEIGHT > 600 ? 255 : 110);
        var scheduleScroll = new CScrollPane(scheduleTbl);
        scheduleTbl.Dock = DockStyle.Fill;
        tablePanel.Controls.Add(scheduleScroll);
        scheduleScroll.Dock = DockStyle.Fill;

        //  Add the details to the p_detailTaskPane
        p_detailTaskPane.SetTitle(Msg.Translate(Env.GetCtx(), "C_InvoicePaySchedule_ID"));
        p_detailTaskPane.Add(tablePanel);
        tablePanel.Dock = DockStyle.Fill;
        p_detailTaskPane.Visible = true;
    }   //  statInit

    /// <summary>General init: pre-fills the criteria from the record or the context (Java <c>initInfo</c>).</summary>
    /// <param name="record_id">the id of the record to display, or 0.</param>
    /// <param name="value">the value to search for.</param>
    protected override void InitInfo(int record_id, string? value)
    {
        //
        if (record_id != 0 && !string.IsNullOrEmpty(value))
        {
            log.Severe("Received both a record_id and a value: " + record_id + " - " + value);
        }

        //  Set values
        if (record_id != 0)     //  A record is defined
        {
            fieldID = record_id;

            //  Have to set isPaid and isSOTrx to match or the query will return no results
            var trxName = Trx.CreateTrxName();
            var invoice = new MInvoice(Env.GetCtx(), record_id, trxName);
            fIsPaid.SetValue(string.Equals(invoice.IsPaid, "Y", StringComparison.Ordinal));
            fIsSOTrx.SetValue(invoice.isSOTrx());
            Trx.Get(trxName, false)?.Close();
        }
        else    //  Try to find other criteria in the context
        {
            //  C_BPartner_ID
            var bpartnerId = Env.GetContextAsInt(Env.GetCtx(), p_WindowNo, p_TabNo, "C_BPartner_ID");
            if (bpartnerId > 0)
            {
                fBPartner_ID.SetValue(bpartnerId);
            }

            //  C_Order_ID
            var orderId = Env.GetContextAsInt(Env.GetCtx(), p_WindowNo, p_TabNo, "C_Order_ID");
            if (orderId > 0)
            {
                fOrder_ID.SetValue(orderId);
            }

            //  IsSOTrx - Window context (Java tests the value by identity; the port compares the values)
            var isSOTrx = Env.GetContext(Env.GetCtx(), p_WindowNo, "IsSOTrx", true);
            if (string.Equals(isSOTrx, "Y", StringComparison.Ordinal)
                || string.Equals(isSOTrx, "N", StringComparison.Ordinal))
            {
                fIsSOTrx.Checked = string.Equals(isSOTrx, "Y", StringComparison.Ordinal);
            }

            //  The value passed in from the field
            if (!string.IsNullOrEmpty(value))
            {
                fDocumentNo.SetValue(value);
            }
            else
            {
                //  C_Invoice_ID
                var invoiceId = Env.GetContextAsInt(Env.GetCtx(), p_WindowNo, p_TabNo, "C_Invoice_ID");
                if (invoiceId > 0)
                {
                    fieldID = invoiceId;

                    //  Have to set isPaid and isSOTrx to match or the query will return no results
                    //  (Java passes record_id here, not invoiceId — kept verbatim)
                    var trxName = Trx.CreateTrxName();
                    var invoice = new MInvoice(Env.GetCtx(), record_id, trxName);
                    fIsPaid.SetValue(string.Equals(invoice.IsPaid, "Y", StringComparison.Ordinal));
                    fIsSOTrx.SetValue(invoice.isSOTrx());
                    Trx.Get(trxName, false)?.Close();
                }
            }
        }
    }   //  initInfo

    /// <summary>
    /// A record was selected — synchronises the payment-schedule table (Java <c>recordSelected</c>).
    /// </summary>
    /// <param name="key">the key of the selected record.</param>
    protected override void RecordSelected(int key)
    {
        //  Found and selected the same record or selected the first record
        if (m_C_Invoice_ID != key)
        {
            RefreshSchedule();
        }

        p_detailTaskPane.SetCollapsed(false);
    }

    /// <summary>No record was selected — closes the detail panel (Java <c>noRecordSelected</c>).</summary>
    protected override void NoRecordSelected()
    {
        //  Nothing was selected, or the query is empty
        //  - close the panel
        m_C_Invoice_ID = 0;
        p_detailTaskPane.SetCollapsed(true);
    }

    /// <summary>
    /// Refreshes the payment-schedule table of the lead row (Java <c>refresh</c>); named <see cref="RefreshSchedule"/>
    /// because <see cref="Control.Refresh()"/> is a public member of the ported form hierarchy (see the type remarks).
    /// </summary>
    /// <remarks>Java defers the work with <c>SwingUtilities.invokeLater</c> "to not delay events"; the ported counterpart is
    /// <see cref="Control.BeginInvoke(Delegate)"/>. Without a window handle the work runs inline, which keeps the same
    /// ordering for a dialog that is still being constructed.</remarks>
    private void RefreshSchedule()
    {
        //	Java's invokeLater posts to the EDT unconditionally; a disposed WinForms control cannot queue work and the
        //	controls the reload touches are gone, so the post is dropped (the same re-entrancy guard the base worker uses).
        if (IsDisposed || Disposing)
        {
            return;
        }

        if (IsHandleCreated)
        {
            BeginInvoke(new Action(LoadSchedule));
            return;
        }

        LoadSchedule();
    }

    /// <summary>Reloads the payment schedule of the lead row (the body of Java <c>refresh</c>'s runnable).</summary>
    private void LoadSchedule()
    {
        var table = p_table;
        if (table is null)
        {
            return;
        }

        var leadRowKey = table.GetLeadRowKey();
        if (m_C_Invoice_ID == leadRowKey)
        {
            return;
        }

        m_C_Invoice_ID = leadRowKey;

        //  Payment Schedule table
        var sql = m_sqlSchedule;
        log.Finest(sql ?? string.Empty);
        try
        {
            using var pstmt = DB.PrepareStatement(sql ?? string.Empty, [m_C_Invoice_ID], null);
            using var rs = pstmt.ExecuteReader();
            scheduleTbl.LoadTable(rs);
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Warning, sql ?? string.Empty, e);
        }
    }   //  refreshSchedule

    /// <summary>
    /// Builds the dynamic where clause, including the leading AND (Java <c>getSQLWhere</c>).
    /// </summary>
    /// <returns>the SQL where clause.</returns>
    protected override string GetSQLWhere()
    {
        var sql = new StringBuilder();
        //  => ID
        if (IsResetRecordID())
        {
            fieldID = 0;
        }

        if (fieldID != 0)
        {
            _ = sql.Append(" AND i.C_Invoice_ID = ?");
        }

        //
        if (IsValidSQLText(fDocumentNo))
        {
            _ = sql.Append(" AND UPPER(i.DocumentNo) LIKE ?");
        }

        //
        if (IsValidSQLText(fDescription))
        {
            _ = sql.Append(" AND UPPER(i.Description) LIKE ?");
        }

        //
        if (fBPartner_ID.GetValue() is not null)
        {
            _ = sql.Append(" AND i.C_BPartner_ID=?");
        }

        //
        if (fOrder_ID.GetValue() is not null)
        {
            _ = sql.Append(" AND i.C_Order_ID=?");
        }

        //
        if (fDateFrom.GetValue() is not null || fDateTo.GetValue() is not null)
        {
            var from = fDateFrom.GetTimestamp();
            var to = fDateTo.GetTimestamp();
            if (from is null && to is not null)
            {
                _ = sql.Append(" AND TRUNC(i.DateInvoiced, 'DD') <= ?");
            }
            else if (from is not null && to is null)
            {
                _ = sql.Append(" AND TRUNC(i.DateInvoiced, 'DD') >= ?");
            }
            else if (from is not null && to is not null)
            {
                _ = sql.Append(" AND TRUNC(i.DateInvoiced, 'DD') BETWEEN ? AND ?");
            }
        }

        //
        if (fAmtFrom.GetValue() is not null || fAmtTo.GetValue() is not null)
        {
            var fromValue = fAmtFrom.GetValue();
            var toValue = fAmtTo.GetValue();
            var from = fromValue is null ? (decimal?)null : (decimal)fromValue;
            var to = toValue is null ? (decimal?)null : (decimal)toValue;
            if (from is null && to is not null)
            {
                _ = sql.Append(" AND i.GrandTotal <= ?");
            }
            else if (from is not null && to is null)
            {
                _ = sql.Append(" AND i.GrandTotal >= ?");
            }
            else if (from is not null && to is not null)
            {
                _ = sql.Append(" AND i.GrandTotal BETWEEN ? AND ?");
            }
        }

        //
        _ = sql.Append(" AND i.IsPaid=? AND i.IsSOTrx=?");

        return sql.ToString();
    }   //  getSQLWhere

    /// <summary>
    /// Returns the positional parameters of <see cref="GetSQLWhere"/>, in placeholder order (Java <c>setParameters</c>).
    /// </summary>
    /// <param name="forCount">whether the count statement is being bound (unused, as in Java).</param>
    /// <returns>the parameter list.</returns>
    protected override IReadOnlyList<object?> SetParameters(bool forCount)
    {
        _ = forCount;   //  Java ignores the flag too
        var parameters = new List<object?>();
        //  => ID
        if (fieldID != 0)
        {
            parameters.Add(fieldID);
        }

        if (IsValidSQLText(fDocumentNo))
        {
            parameters.Add(GetSQLText(fDocumentNo));
        }

        if (IsValidSQLText(fDescription))
        {
            parameters.Add(GetSQLText(fDescription));
        }

        //
        var bpartnerValue = fBPartner_ID.GetValue();
        if (bpartnerValue is not null)
        {
            var bpartner = (int)bpartnerValue;
            parameters.Add(bpartner);
            log.Fine("BPartner=" + bpartner);
        }

        //
        var orderValue = fOrder_ID.GetValue();
        if (orderValue is not null)
        {
            var order = (int)orderValue;
            parameters.Add(order);
            log.Fine("Order=" + order);
        }

        //
        if (fDateFrom.GetValue() is not null || fDateTo.GetValue() is not null)
        {
            var from = fDateFrom.GetTimestamp();
            var to = fDateTo.GetTimestamp();
            log.Fine("Date From=" + from + ", To=" + to);
            if (from is null && to is not null)
            {
                parameters.Add(to);
            }
            else if (from is not null && to is null)
            {
                parameters.Add(from);
            }
            else if (from is not null && to is not null)
            {
                parameters.Add(from);
                parameters.Add(to);
            }
        }

        //
        if (fAmtFrom.GetValue() is not null || fAmtTo.GetValue() is not null)
        {
            var fromValue = fAmtFrom.GetValue();
            var toValue = fAmtTo.GetValue();
            var from = fromValue is null ? (decimal?)null : (decimal)fromValue;
            var to = toValue is null ? (decimal?)null : (decimal)toValue;
            log.Fine("Amt From=" + from + ", To=" + to);
            if (from is null && to is not null)
            {
                parameters.Add(to);
            }
            else if (from is not null && to is null)
            {
                parameters.Add(from);
            }
            else if (from is not null && to is not null)
            {
                parameters.Add(from);
                parameters.Add(to);
            }
        }

        parameters.Add(fIsPaid.Checked ? "Y" : "N");
        parameters.Add(fIsSOTrx.Checked ? "Y" : "N");
        return parameters;
    }   //  setParameters

    /// <summary>Zooms to the invoice of a record (Java <c>zoom</c>).</summary>
    /// <param name="record_id">the record id to zoom to.</param>
    protected override void Zoom(int record_id)
    {
        log.Info("InfoInvoice.zoom");
        //  Java: Integer C_Invoice_ID = record_ID; if (C_Invoice_ID == null) return; — the parameter is a primitive int, so
        //  the dead null test is not carried over.
        var query = new MQuery("C_Invoice");
        query.AddRestriction("C_Invoice_ID", MQuery.EQUAL, record_id);
        query.SetRecordCount(1);
        var adWindowNo = GetAD_Window_ID("C_Invoice", fIsSOTrx.Checked);
        Zoom(adWindowNo, query);
    }   //  zoom

    /// <summary>Whether the dialog has a zoom (Java <c>hasZoom</c>).</summary>
    /// <returns><see langword="true"/>.</returns>
    protected override bool HasZoom() => true;

    /// <summary>
    /// Saves the selected invoice and payment schedule in the context for the callouts to read (Java
    /// <c>saveSelectionDetail</c>).
    /// </summary>
    protected override void SaveSelectionDetail()
    {
        //  publish for Callout to read
        var id = GetSelectedRowKey();
        Env.SetContext(Env.GetCtx(), p_WindowNo, Env.TAB_INFO, "C_Invoice_ID",
            id is null ? "0" : id.Value.ToString(CultureInfo.InvariantCulture));
        //
        var payScheduleId = scheduleTbl.GetSelectedRowKey() ?? 0;
        Env.SetContext(Env.GetCtx(), p_WindowNo, Env.TAB_INFO, "C_InvoicePaySchedule_ID",
            payScheduleId <= 0 ? "0" : payScheduleId.ToString(CultureInfo.InvariantCulture));
    }   //  saveSelectionDetail

    /// <summary>
    /// Whether the parameter panel has outstanding changes that have not been used in a query (Java
    /// <c>hasOutstandingChanges</c>).
    /// </summary>
    /// <returns><see langword="true"/> when there are outstanding changes.</returns>
    protected override bool HasOutstandingChanges()
        => fDocumentNo.HasChanged()
            || fDescription.HasChanged()
            || fIsPaid.HasChanged()
            || fIsSOTrx.HasChanged()
            || fBPartner_ID.HasChanged()
            || fOrder_ID.HasChanged()
            || fAmtFrom.HasChanged()
            || fAmtTo.HasChanged()
            || fDateFrom.HasChanged()
            || fDateTo.HasChanged();

    /// <summary>
    /// Records the outstanding changes by copying the current value to the old value on all fields (Java
    /// <c>setFieldOldValues</c>).
    /// </summary>
    protected override void SetFieldOldValues()
    {
        fAmtFrom.Set_oldValue();
        fAmtTo.Set_oldValue();
        fDocumentNo.Set_oldValue();
        fDescription.Set_oldValue();
        fIsPaid.Set_oldValue();
        fIsSOTrx.Set_oldValue();
        fBPartner_ID.Set_oldValue();
        fOrder_ID.Set_oldValue();
        fDateFrom.Set_oldValue();
        fDateTo.Set_oldValue();
    }

    /// <summary>Clears all fields and sets the default values in the check boxes (Java <c>clearParameters</c>).</summary>
    protected override void ClearParameters()
    {
        //  Clear fields and set defaults
        fDocumentNo.SetValue("");
        fDescription.SetValue("");
        fIsPaid.Checked = false;
        fBPartner_ID.SetValue(null);
        fOrder_ID.SetValue(null);
        fDateFrom.SetValue(null);
        fDateTo.SetValue(null);
        fIsSOTrx.Checked = !string.Equals(Env.GetContext(Env.GetCtx(), p_WindowNo, "IsSOTrx"), "N",
            StringComparison.Ordinal);
    }

    /// <summary>
    /// Adds a criteria field to <see cref="Info.p_criteriaGrid"/> at a Java <c>ALayoutConstraint</c> position (Java
    /// <c>p_criteriaGrid.add(comp, constraint)</c>).
    /// </summary>
    /// <param name="control">the field or label.</param>
    /// <param name="constraint">the grid position, or <see langword="null"/> to append to the last row (as in Java).</param>
    private void AddCriteria(Control control, ALayoutConstraint? constraint)
    {
        //  The constraint is registered before the control is added so that the engine does not also append a
        //  constraint-less entry for it (the layout's component check).
        m_criteriaLayout.AddLayoutComponent(control, constraint);
        m_criteriaPanel.Controls.Add(control);
    }

    /// <summary>
    /// Adds a field to one of the composite criteria panels the same way (Java
    /// <c>panel.add(field, new ALayoutConstraint(row, col))</c> on a panel that has its own <c>ALayout</c>).
    /// </summary>
    /// <param name="layout">the layout engine of the panel.</param>
    /// <param name="panel">the panel.</param>
    /// <param name="field">the field or label.</param>
    /// <param name="constraint">the grid position, or <see langword="null"/> to append.</param>
    private static void AddField(ALayout layout, CPanel panel, Control field, ALayoutConstraint? constraint)
    {
        layout.AddLayoutComponent(field, constraint);
        panel.Controls.Add(field);
    }

    /// <summary>
    /// Subscribes the three mouse callbacks Java's <c>addMouseListener(this)</c> added to the detail table, so they call the
    /// inherited <see cref="Info.MouseClicked"/>/<see cref="Info.MousePressed"/>/<see cref="Info.MouseReleased"/> exactly as
    /// Java did (those handlers work on the main table, not on the event source - the same Java behaviour).
    /// </summary>
    /// <param name="table">the table.</param>
    private void AddInfoMouseListener(MiniTable table)
    {
        table.MouseDoubleClick += (_, e) => MouseClicked(e);
        table.MouseDown += (_, e) => MousePressed(e);
        table.MouseUp += (_, e) => MouseReleased(e);
    }

    /// <summary>
    /// Wires a criteria text field's ENTER key to the base class's action analysis (Java
    /// <c>fDocumentNo.addActionListener(this)</c>): a WinForms text field has no action event, so the key is trapped
    /// instead. Java's <c>JTextField</c> reports its text as the action command; the action is delivered without a command
    /// here so that a document number equal to a confirm-panel command cannot act as that button.
    /// </summary>
    /// <param name="field">the text field.</param>
    private void AddEnterAction(CTextField field)
    {
        field.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                ActionPerformed(string.Empty, field);
            }
        };
    }

    /// <summary>Disposes the criteria tooltip provider the port created outside the control tree (see
    /// <see cref="Info.DisposePortComponents"/>).</summary>
    protected override void DisposePortComponents() => m_criteriaToolTip.Dispose();
}
