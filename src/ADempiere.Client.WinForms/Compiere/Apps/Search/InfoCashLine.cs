using System.Globalization;
using System.Text;
using Adempiere.Plaf;
using Compiere.Db.Core;
using Compiere.Grid.Ed;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Model.Lookup;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps.Search;

/// <summary>
/// Cash-line search window: finds <c>C_CashLine</c> records by cash journal, cash book, invoice, payment, bank account,
/// charge, statement-date range and amount range (optionally on the absolute amount). Port of
/// <c>org.compiere.apps.search.InfoCashLine</c>.
/// </summary>
/// <remarks>
/// <para>The Java window extends the ported <see cref="Info"/> dialog and contributes the criteria fields it adds to
/// <see cref="Info.p_criteriaGrid"/>, the cash-line table layout (whose invoice/payment columns are built from
/// <c>DB.TO_CHAR</c> expressions), and the SQL where/parameter pair.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JDialog</c> → the ported <see cref="Info"/> (a <see cref="Form"/>); <c>setTitle</c> → <see cref="Form.Text"/>,
/// whose ported override strips the mnemonic marker exactly like Java's <c>setTitle</c>.</item>
/// <item><c>JPanel</c> → <see cref="CPanel"/>; <c>JLabel</c> → <see cref="CLabel"/>; <c>VLookup</c>, <c>VDate</c>,
/// <c>VNumber</c> and <c>VCheckBox</c> → the ported editors of the same names; <c>setToolTipText</c> on a date/number
/// editor → the ported <see cref="ToolTip"/> provider, because those editors are composite panels with no tooltip property,
/// and on the absolute-amount check box the same provider is used because the ported <see cref="VCheckBox"/> keeps Java's
/// tooltip text in a get-only property (the same substitution the ported <see cref="Info"/> makes for its auto-refresh check
/// box).</item>
/// <item><c>p_criteriaGrid.add(field, new ALayoutConstraint(row, col))</c>: <see cref="Info"/> creates its
/// <c>p_criteriaGrid</c> as a plain <see cref="CPanel"/> and its own remarks record that Java's
/// <c>p_criteriaGrid.setLayout(new ALayout())</c> (done by <c>Info.jbInit</c>, and by this class's own <c>statInit</c>, in Java) has no port counterpart - a
/// <see cref="Control"/>'s layout engine cannot be replaced after construction. This class therefore installs the ported
/// <see cref="ALayout"/> on a <see cref="CPanel"/> that is docked to fill <c>p_criteriaGrid</c> and adds the criteria there
/// (<see cref="AddCriteria"/>): the same manager, the same <see cref="ALayoutConstraint"/> row/column values and the same
/// arrangement as Java. The composite date and amount panels Java also gives an <c>ALayout(0, 0, true)</c> are constructed <i>with</i> their engine (<see cref="AddField"/>).</item>
/// <item><c>DB.TO_CHAR(column, displayType, AD_Language)</c> is not declared by the ported <see cref="DB"/>; the local
/// <see cref="ToChar"/> helper delegates to the configured database, exactly like the port's other SQL builders
/// (<c>CreateFrom.ToChar</c>, <c>CreateFromHelper.ToChar</c> and <c>MSystem.ToChar</c>).</item>
/// <item><c>ActionListener</c> → the ported editors' action events; all of them call
/// <see cref="Info.ActionPerformed"/>(command, source), the port's counterpart of <c>actionPerformed(ActionEvent)</c>. Java
/// does not override <c>actionPerformed</c> in this class.</item>
/// <item><c>BigDecimal</c> → <see cref="decimal"/>; <c>Timestamp</c> → <see cref="DateTime"/>; <c>Integer</c> →
/// <see cref="int"/>; <c>Class&lt;?&gt;</c> → <see cref="Type"/> (<c>String.class</c> → <see cref="string"/>,
/// <c>Timestamp.class</c> → <see cref="DateTime"/>, <c>Integer.class</c> → <see cref="int"/>,
/// <c>BigDecimal.class</c> → <see cref="decimal"/>, <c>IDColumn.class</c> → <see cref="IDColumn"/>).
/// <c>BigDecimal.abs()</c> → <see cref="Math.Abs(decimal)"/>, <c>BigDecimal.compareTo</c> →
/// <see cref="decimal.CompareTo(decimal)"/>.</item>
/// <item><c>PreparedStatement</c> → the ported <see cref="DB"/> API; the Java abstract
/// <c>setParameters(PreparedStatement, boolean)</c> becomes <see cref="SetParameters"/>(<c>bool forCount</c>) returning the
/// positional parameter list (see <see cref="Info"/>'s remarks).</item>
/// <item><c>Env.getContext(ctx, WindowNo, TabNo, context, onlyTab)</c> is ported, so the context reads use
/// <see cref="Env.GetContextAsInt(IDictionary{string,object?}?,int,int,string?)"/> directly (a <c>Env.TAB_INFO</c> key
/// never falls back — teo_sarca BF [ 2017987 ] — and the call sites pass <c>onlyTab = true</c>, so there is no
/// window/global fallback); the <c>C_CashBook_ID</c> default is the ported window overload.</item>
/// <item><c>Util.replace</c> → the ported <c>Compiere.Util.Util.Replace</c> (spelled with its full name because
/// <c>Util</c> is also a namespace of the enclosing <c>Compiere</c> namespace).</item>
/// <item>Java's <c>protected</c> constructors are widened to <c>protected internal</c> so that the same-namespace
/// <see cref="Info.Create"/> factory can construct the window — Java's <c>protected</c> also grants package access — the
/// same widening the ported <c>CDialog</c> and <c>VLookup</c> record.</item>
/// <item><c>AEnv.positionCenterWindow(frame, this)</c> → <see cref="AEnv.PositionCenterWindow"/>, the ported
/// owner-relative centring (screen-centred when there is no owner) — the same call the ported <see cref="Info.Create"/>
/// makes for the same Java method.</item>
/// </list>
/// <para><b>Kept Java behaviour and port gaps:</b></para>
/// <list type="bullet">
/// <item>Java builds the where clause from <c>p_whereClause</c> (the parsed clause of the base class), not from the
/// constructor argument; the port keeps that (<see cref="Info.GetWhereClause"/>).</item>
/// <item>The column array <c>s_Layout</c> is a static initializer that asks the configured database for the
/// <c>TO_CHAR</c> syntax, exactly like Java's <c>static final</c> field — so the type must be initialised while a database
/// connection is configured, which is the case whenever an info window is opened.</item>
/// <item>The context lookups read tab <see cref="Info.p_TabNo"/>, which the ported <see cref="Info"/> cannot determine (it is
/// 0 — a documented gap of the base class), so those criteria are normally not pre-filled.</item>
/// <item><c>Integer C_CashLine_ID = record_ID; if (C_CashLine_ID == null) return;</c> in <c>zoom</c> can never fire — the
/// parameter is a primitive <c>int</c> — so the dead test is not carried over.</item>
/// </list>
/// </remarks>
public class InfoCashLine : Info
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = -3315036454469996930L;

    /// <summary>The "AND" criteria layout of <c>p_criteriaGrid</c> (see the type remarks).</summary>
    private ALayout m_criteriaLayout = null!;

    /// <summary>The panel that carries the criteria layout (docked to fill <c>p_criteriaGrid</c>; see the type
    /// remarks).</summary>
    private CPanel m_criteriaPanel = null!;

    /// <summary>Tooltip provider for the composite editors and the check box, which have no settable tooltip property (Java
    /// <c>setToolTipText</c>).</summary>
    private readonly ToolTip m_criteriaToolTip = new();

    /// <summary>The record to find, or 0 (Java <c>fieldID</c>).</summary>
    private int fieldID;

    /// <summary>Cash journal label (Java <c>lCash_ID</c>).</summary>
    private readonly CLabel lCash_ID = new(Msg.Translate(Env.GetCtx(), "Name"));

    /// <summary>Cash journal lookup (Java <c>fCash_ID</c>), created in <see cref="StatInit"/>.</summary>
    private VLookup fCash_ID = null!;

    /// <summary>Cash book label (Java <c>lCashBook_ID</c>).</summary>
    private readonly CLabel lCashBook_ID = new(Msg.Translate(Env.GetCtx(), "C_CashBook_ID"));

    /// <summary>Cash book lookup (Java <c>fCashBook_ID</c>), created in <see cref="StatInit"/>.</summary>
    private VLookup fCashBook_ID = null!;

    /// <summary>Invoice label (Java <c>lInvoice_ID</c>).</summary>
    private readonly CLabel lInvoice_ID = new(Msg.Translate(Env.GetCtx(), "C_Invoice_ID"));

    /// <summary>Invoice lookup (Java <c>fInvoice_ID</c>), created in <see cref="StatInit"/>.</summary>
    private VLookup fInvoice_ID = null!;

    /// <summary>Payment label (Java <c>lPayment_ID</c>).</summary>
    private readonly CLabel lPayment_ID = new(Msg.Translate(Env.GetCtx(), "C_Payment_ID"));

    /// <summary>Payment lookup (Java <c>fPayment_ID</c>), created in <see cref="StatInit"/>.</summary>
    private VLookup fPayment_ID = null!;

    /// <summary>Charge label (Java <c>lCharge_ID</c>).</summary>
    private readonly CLabel lCharge_ID = new(Msg.Translate(Env.GetCtx(), "C_Charge_ID"));

    /// <summary>Charge lookup (Java <c>fCharge_ID</c>), created in <see cref="StatInit"/>.</summary>
    private VLookup fCharge_ID = null!;

    /// <summary>Bank account label (Java <c>lBankAccount_ID</c>).</summary>
    private readonly CLabel lBankAccount_ID = new(Msg.Translate(Env.GetCtx(), "C_BankAccount_ID"));

    /// <summary>Bank account lookup (Java <c>fBankAccount_ID</c>), created in <see cref="StatInit"/>.</summary>
    private VLookup fBankAccount_ID = null!;

    /// <summary>The "absolute amount" check box (Java <c>cbAbsolute</c>).</summary>
    private readonly VCheckBox cbAbsolute = new();

    /// <summary>Statement-date from label (Java <c>lDateFrom</c>).</summary>
    private readonly CLabel lDateFrom = new(Msg.Translate(Env.GetCtx(), "StatementDate"));

    /// <summary>Statement-date from editor (Java <c>fDateFrom</c>).</summary>
    private readonly VDate fDateFrom = new("DateFrom", false, false, true, DisplayType.Date,
        Msg.Translate(Env.GetCtx(), "DateFrom"));

    /// <summary>Range separator label (Java <c>lDateTo</c>).</summary>
    private readonly CLabel lDateTo = new("-  ");

    /// <summary>Statement-date to editor (Java <c>fDateTo</c>).</summary>
    private readonly VDate fDateTo = new("DateTo", false, false, true, DisplayType.Date,
        Msg.Translate(Env.GetCtx(), "DateTo"));

    /// <summary>Amount from label (Java <c>lAmtFrom</c>).</summary>
    private readonly CLabel lAmtFrom = new(Msg.Translate(Env.GetCtx(), "Amount"));

    /// <summary>Amount from editor (Java <c>fAmtFrom</c>).</summary>
    private readonly VNumber fAmtFrom = new("AmtFrom", false, false, true, DisplayType.Amount,
        Msg.Translate(Env.GetCtx(), "AmtFrom"));

    /// <summary>Amount separator label (Java <c>lAmtTo</c>).</summary>
    private readonly CLabel lAmtTo = new("-  ");

    /// <summary>Amount to editor (Java <c>fAmtTo</c>).</summary>
    private readonly VNumber fAmtTo = new("AmtTo", false, false, true, DisplayType.Amount,
        Msg.Translate(Env.GetCtx(), "AmtTo"));

    /// <summary>From clause (Java <c>s_From</c>).</summary>
    private static readonly string s_From = "C_CashLine cl INNER JOIN C_Cash c ON (cl.C_Cash_ID=c.C_Cash_ID)";

    /// <summary>Order clause (Java <c>s_Order</c>).</summary>
    private static readonly string s_Order = "2,3,cl.Line";

    /// <summary>Column info array (Java <c>s_Layout</c>).</summary>
    private static readonly Info_Column[] s_Layout =
    {
        new(" ", "cl.C_CashLine_ID", typeof(IDColumn)),
        new(Msg.Translate(Env.GetCtx(), "C_CashBook_ID"),
            "(SELECT cb.Name FROM C_CashBook cb WHERE cb.C_CashBook_ID=c.C_CashBook_ID)", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "C_Cash_ID"), "c.Name", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "StatementDate"), "c.StatementDate", typeof(DateTime)),
        new(Msg.Translate(Env.GetCtx(), "Line"), "cl.Line", typeof(int)),
        new(Msg.Translate(Env.GetCtx(), "CashType"),
            "(SELECT arl.Name AS list_value FROM AD_Ref_List arl, AD_Reference ar WHERE"
            + " arl.AD_Reference_ID = ar.AD_Reference_ID AND ar.Name = 'C_Cash Trx Type' AND arl.Value = cl.CashType)",
            typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "Amount"), "cl.Amount", typeof(decimal), true, true, null),
        //
        new(Msg.Translate(Env.GetCtx(), "C_Invoice_ID"),
            "(SELECT i.DocumentNo||'_'||" + ToChar("i.DateInvoiced", DisplayType.Date, Env.GetAD_Language(Env.GetCtx()))
            + "||'_'||" + ToChar("i.GrandTotal", DisplayType.Amount, Env.GetAD_Language(Env.GetCtx()))
            + " FROM C_Invoice i WHERE i.C_Invoice_ID=cl.C_Invoice_ID)", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "C_Payment_ID"),
            "(SELECT p.DocumentNo||'_'||" + ToChar("p.DateTrx", DisplayType.Date, Env.GetAD_Language(Env.GetCtx()))
            + "||'_'||" + ToChar("p.PayAmt", DisplayType.Amount, Env.GetAD_Language(Env.GetCtx()))
            + " FROM C_Payment p WHERE p.C_Payment_ID=cl.C_Payment_ID)", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "C_Charge_ID"),
            "(SELECT ca.Name FROM C_Charge ca WHERE ca.C_Charge_ID=cl.C_Charge_ID)", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "C_BankAccount_ID"),
            "(SELECT b.Name||' '||ba.AccountNo FROM C_Bank b, C_BankAccount ba WHERE b.C_Bank_ID=ba.C_Bank_ID AND ba.C_BankAccount_ID=cl.C_BankAccount_ID)",
            typeof(string)),
        //
        new(Msg.Translate(Env.GetCtx(), "DiscountAmt"), "cl.DiscountAmt", typeof(decimal)),
        new(Msg.Translate(Env.GetCtx(), "WriteOffAmt"), "cl.WriteOffAmt", typeof(decimal)),
        new(Msg.Translate(Env.GetCtx(), "Description"), "cl.Description", typeof(string)),
    };

    /// <summary>
    /// Detail constructor without a record id (Java <c>InfoCashLine(Frame, boolean, int, String, boolean, String)</c>,
    /// deprecated in Java in favour of the overload that takes a record id).
    /// </summary>
    /// <param name="frame">parent frame.</param>
    /// <param name="modal">whether the dialog is modal.</param>
    /// <param name="windowNo">window number.</param>
    /// <param name="value">query value to find.</param>
    /// <param name="multiSelection">whether multiple selection is allowed.</param>
    /// <param name="whereClause">where clause.</param>
    [Obsolete("Deprecated in Java: use the overload that takes a record id.")]
    protected internal InfoCashLine(Form? frame, bool modal, int windowNo, string? value, bool multiSelection,
        string? whereClause)
        : this(frame, modal, windowNo, 0, value, multiSelection, true, whereClause)
    {
    }

    /// <summary>
    /// Detail constructor (Java <c>InfoCashLine(Frame, boolean, int, int, String, boolean, boolean, String)</c>).
    /// </summary>
    /// <param name="frame">parent frame.</param>
    /// <param name="modal">whether the dialog is modal.</param>
    /// <param name="windowNo">window number.</param>
    /// <param name="record_id">the record id to find.</param>
    /// <param name="value">query value to find, exclusive of <paramref name="record_id"/>.</param>
    /// <param name="multiSelection">whether multiple selection is allowed.</param>
    /// <param name="saveResults">whether the results are saved (false for info only).</param>
    /// <param name="whereClause">where clause.</param>
    protected internal InfoCashLine(Form? frame, bool modal, int windowNo, int record_id, string? value,
        bool multiSelection, bool saveResults, string? whereClause)
        : base(frame, modal, windowNo, "cl", "C_CashLine_ID", multiSelection, saveResults, whereClause)
    {
        log.Info("InfoCashLine");
        Text = Msg.GetMsg(Env.GetCtx(), "InfoCashLine");
        //
        var where = new StringBuilder("cl.IsActive='Y'");
        var baseWhereClause = GetWhereClause() ?? "";
        if (baseWhereClause.Length > 0)
        {
            _ = where.Append(" AND ").Append(Compiere.Util.Util.Replace(baseWhereClause, "C_CashLine.", "cl."));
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
        m_heldLastFocus = fCash_ID;

        //	AutoQuery
        if (AutoQuery() || record_id != 0)
        {
            ExecuteQuery();
        }

        p_loadedOK = true;

        AEnv.PositionCenterWindow(frame, this);
    }   //  InfoCashLine

    /// <summary>Static setup: creates the criteria fields and adds them to the parameter panel (Java
    /// <c>statInit</c>).</summary>
    private void StatInit()
    {
        //  Setup the Grid (Java: Info.jbInit installs a new ALayout() on p_criteriaGrid - see the type remarks)
        m_criteriaLayout = new ALayout();
        m_criteriaPanel = new CPanel(m_criteriaLayout);
        p_criteriaGrid.Controls.Add(m_criteriaPanel);
        m_criteriaPanel.Dock = DockStyle.Fill;
        //
        //  5241 - C_Cash.C_Cash_ID
        fCash_ID = new VLookup("C_Cash_ID", false, false, true,
            MLookupFactory.Get(Env.GetCtx(), p_WindowNo, p_TabNo,
                MColumn.GetColumn_ID(MCash.Table_Name, MCash.COLUMNNAME_C_Cash_ID),
                DisplayType.Search));
        lCash_ID.SetLabelFor(fCash_ID);
        fCash_ID.SetBackground(AdempierePLAF.GetInfoBackground());
        fCash_ID.AddActionListener((_, _) => ActionPerformed(string.Empty, fCash_ID));
        //	5249 - C_Cash.C_CashBook_ID
        fCashBook_ID = new VLookup("C_CashBook_ID", false, false, true,
            MLookupFactory.Get(Env.GetCtx(), p_WindowNo, 0,
                MColumn.GetColumn_ID(MCash.Table_Name, MCash.COLUMNNAME_C_CashBook_ID),
                DisplayType.TableDir));
        lCashBook_ID.SetLabelFor(fCashBook_ID);
        fCashBook_ID.SetBackground(AdempierePLAF.GetInfoBackground());
        fCashBook_ID.AddActionListener((_, _) => ActionPerformed(string.Empty, fCashBook_ID));
        //	5354 - C_CashLine.C_Invoice_ID
        fInvoice_ID = new VLookup("C_Invoice_ID", false, false, true,
            MLookupFactory.Get(Env.GetCtx(), p_WindowNo, 0,
                MColumn.GetColumn_ID(MCashLine.Table_Name, MCashLine.COLUMNNAME_C_Invoice_ID),
                DisplayType.Search));
        lInvoice_ID.SetLabelFor(fInvoice_ID);
        fInvoice_ID.SetBackground(AdempierePLAF.GetInfoBackground());
        fInvoice_ID.AddActionListener((_, _) => ActionPerformed(string.Empty, fInvoice_ID));
        //  54090 - C_CashLine.C_Payment_ID
        fPayment_ID = new VLookup("C_Payment_ID", false, false, true,
            MLookupFactory.Get(Env.GetCtx(), p_WindowNo, 0,
                MColumn.GetColumn_ID(MCashLine.Table_Name, MCashLine.COLUMNNAME_C_Payment_ID),
                DisplayType.Search));
        lPayment_ID.SetLabelFor(fPayment_ID);
        fPayment_ID.SetBackground(AdempierePLAF.GetInfoBackground());
        fPayment_ID.AddActionListener((_, _) => ActionPerformed(string.Empty, fPayment_ID));
        //	5295 - C_CashLine.C_BankAccount_ID
        fBankAccount_ID = new VLookup("C_BankAccount_ID", false, false, true,
            MLookupFactory.Get(Env.GetCtx(), p_WindowNo, 0,
                MColumn.GetColumn_ID(MCashLine.Table_Name, MCashLine.COLUMNNAME_C_BankAccount_ID),
                DisplayType.TableDir));
        lBankAccount_ID.SetLabelFor(fBankAccount_ID);
        fBankAccount_ID.SetBackground(AdempierePLAF.GetInfoBackground());
        fBankAccount_ID.AddActionListener((_, _) => ActionPerformed(string.Empty, fBankAccount_ID));
        //	5296 - C_CashLine.C_Charge_ID
        fCharge_ID = new VLookup(MCashLine.COLUMNNAME_C_Charge_ID, false, false, true,
            MLookupFactory.Get(Env.GetCtx(), p_WindowNo, 0,
                MColumn.GetColumn_ID(MCashLine.Table_Name, MCashLine.COLUMNNAME_C_Charge_ID),
                DisplayType.TableDir));
        fCharge_ID.SetBackground(AdempierePLAF.GetInfoBackground());
        fCharge_ID.AddActionListener((_, _) => ActionPerformed(string.Empty, fCharge_ID));
        //
        lDateFrom.SetLabelFor(fDateFrom);
        fDateFrom.SetBackground(AdempierePLAF.GetInfoBackground());
        m_criteriaToolTip.SetToolTip(fDateFrom, Msg.Translate(Env.GetCtx(), "DateFrom"));
        fDateFrom.AddActionListener((_, _) => ActionPerformed(string.Empty, fDateFrom));
        lDateTo.SetLabelFor(fDateTo);
        fDateTo.SetBackground(AdempierePLAF.GetInfoBackground());
        m_criteriaToolTip.SetToolTip(fDateTo, Msg.Translate(Env.GetCtx(), "DateTo"));
        fDateTo.AddActionListener((_, _) => ActionPerformed(string.Empty, fDateTo));
        lAmtFrom.SetLabelFor(fAmtFrom);
        fAmtFrom.SetBackground(AdempierePLAF.GetInfoBackground());
        m_criteriaToolTip.SetToolTip(fAmtFrom, Msg.Translate(Env.GetCtx(), "AmtFrom"));
        fAmtFrom.AddActionListener((_, _) => ActionPerformed(string.Empty, fAmtFrom));
        lAmtTo.SetLabelFor(fAmtTo);
        fAmtTo.SetBackground(AdempierePLAF.GetInfoBackground());
        m_criteriaToolTip.SetToolTip(fAmtTo, Msg.Translate(Env.GetCtx(), "AmtTo"));
        fAmtTo.AddActionListener((_, _) => ActionPerformed(string.Empty, fAmtTo));
        //
        cbAbsolute.Text = Msg.Translate(Env.GetCtx(), "AbsoluteAmt");
        cbAbsolute.SetName("AbsoluteAmt");
        m_criteriaToolTip.SetToolTip(cbAbsolute, Msg.GetMsg(Env.GetCtx(), "AbsoluteAmt"));
        cbAbsolute.Checked = false;
        cbAbsolute.AddActionListener((_, _) => ActionPerformed(string.Empty, cbAbsolute));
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
        AddCriteria(lCashBook_ID, new ALayoutConstraint(0, 0));
        AddCriteria(fCashBook_ID, null);
        AddCriteria(lCash_ID, null);
        AddCriteria(fCash_ID, null);
        //  2nd Row
        AddCriteria(lInvoice_ID, new ALayoutConstraint(1, 0));
        AddCriteria(fInvoice_ID, null);
        AddCriteria(lPayment_ID, null);
        AddCriteria(fPayment_ID, null);
        //  3rd Row
        AddCriteria(lBankAccount_ID, new ALayoutConstraint(2, 0));
        AddCriteria(fBankAccount_ID, null);
        AddCriteria(lDateFrom, null);
        AddCriteria(datePanel, null);
        //  4th Row
        AddCriteria(lCharge_ID, new ALayoutConstraint(3, 0));
        AddCriteria(fCharge_ID, null);
        AddCriteria(lAmtFrom, null);
        AddCriteria(amtPanel, null);
        AddCriteria(cbAbsolute, new ALayoutConstraint(3, 5));

    }   //  statInit

    /// <summary>General init: pre-fills the criteria from the record or the context (Java <c>initInfo</c>).</summary>
    /// <param name="record_id">the id of the record to display, or 0.</param>
    /// <param name="value">the value to search for.</param>
    protected override void InitInfo(int record_id, string? value)
    {
        if (record_id != 0 && !string.IsNullOrEmpty(value))
        {
            log.Severe("Received both a record_id and a value: " + record_id + " - " + value);
        }

        //  Set values
        if (record_id != 0)     //  A record is defined
        {
            fieldID = record_id;
        }
        else
        {
            if (!string.IsNullOrEmpty(value))
            {
                //  Have nothing to do with a value
            }
            else
            {
                //  Try to find other criteria in the context
                //  C_CashLine_ID - only if visible
                var cashLineId = Env.GetContextAsInt(Env.GetCtx(), p_WindowNo, p_TabNo, "C_CashLine_ID");
                if (cashLineId > 0)
                {
                    fieldID = cashLineId;
                }

                //  C_Cash_ID
                var cashId = Env.GetContextAsInt(Env.GetCtx(), p_WindowNo, p_TabNo, "C_Cash_ID");
                if (cashId > 0)
                {
                    fCash_ID.SetValue(cashId);
                }

                //  C_Invoice_ID
                var invoiceId = Env.GetContextAsInt(Env.GetCtx(), p_WindowNo, p_TabNo, "C_Invoice_ID");
                if (invoiceId > 0)
                {
                    fInvoice_ID.SetValue(invoiceId);
                }

                //  C_Payment_ID
                var paymentId = Env.GetContextAsInt(Env.GetCtx(), p_WindowNo, p_TabNo, "C_Payment_ID");
                if (paymentId > 0)
                {
                    fPayment_ID.SetValue(paymentId);
                }

                //  C_Cashbook_ID - general - as a default
                var cashBookId = Env.GetContextAsInt(Env.GetCtx(), p_WindowNo, "C_CashBook_ID");
                if (cashBookId > 0)
                {
                    fCashBook_ID.SetValue(cashBookId);
                }

                //  C_BankAccount_ID - window only
                var bankAccountId = Env.GetContextAsInt(Env.GetCtx(), p_WindowNo, p_TabNo, "C_BankAccount_ID");
                if (bankAccountId > 0)
                {
                    fBankAccount_ID.SetValue(bankAccountId);
                }

                //  C_Charge_ID
                var chargeId = Env.GetContextAsInt(Env.GetCtx(), p_WindowNo, p_TabNo, "C_Charge_ID");
                if (chargeId > 0)
                {
                    fCharge_ID.SetValue(chargeId);
                }
            }
        }
    }   //  initInfo

    /// <summary>Zooms to the cash line of a record (Java <c>zoom</c>).</summary>
    /// <param name="record_id">the record id to zoom to.</param>
    protected override void Zoom(int record_id)
    {
        log.Info("InfoCashLine.zoom");
        //  Java: Integer C_CashLine_ID = record_ID; if (C_CashLine_ID == null) return; — the parameter is a primitive int,
        //  so the dead null test is not carried over.
        var query = new MQuery("C_CashLine");
        query.SetZoomTableName("C_CashLine");
        query.SetZoomColumnName("C_CashLine_ID");
        query.SetZoomValue(record_id);
        query.AddRestriction("C_CashLine_ID", MQuery.EQUAL, record_id);
        query.SetRecordCount(1);
        var adWindowNo = GetAD_Window_ID("C_Cash", true);   //	SO
        Zoom(adWindowNo, query);
    }   //  zoom

    /// <summary>Whether the dialog has a zoom (Java <c>hasZoom</c>).</summary>
    /// <returns><see langword="true"/>.</returns>
    protected override bool HasZoom() => true;

    /// <summary>
    /// Builds the dynamic where clause, including the leading AND (Java <c>getSQLWhere</c>).
    /// </summary>
    /// <returns>the SQL where clause.</returns>
    protected override string GetSQLWhere()
    {
        var sql = new StringBuilder();
        //
        if (IsResetRecordID())
        {
            fieldID = 0;
        }

        if (fieldID != 0)
        {
            _ = sql.Append(" AND cl.C_CashLine_ID = ?");
        }

        //
        if (fCash_ID.GetValue() is not null)
        {
            _ = sql.Append(" AND c.C_Cash_ID=?");
        }

        //
        if (fCashBook_ID.GetValue() is not null)
        {
            _ = sql.Append(" AND c.C_CashBook_ID=?");
        }

        //
        if (fBankAccount_ID.GetValue() is not null)
        {
            _ = sql.Append(" AND cl.C_BankAccount_ID=?");
        }

        //
        if (fCharge_ID.GetValue() is not null)
        {
            _ = sql.Append(" AND cl.C_Charge_ID=?");
        }

        //
        if (fInvoice_ID.GetValue() is not null && fPayment_ID.GetValue() is null)
        {
            _ = sql.Append(" AND cl.C_Invoice_ID=?");
        }
        else if (fInvoice_ID.GetValue() is null && fPayment_ID.GetValue() is not null)
        {
            _ = sql.Append(" AND cl.C_Payment_ID=?");
        }
        else if (fInvoice_ID.GetValue() is not null && fPayment_ID.GetValue() is not null)
        {
            _ = sql.Append(" AND (cl.C_Invoice_ID=?");
            _ = sql.Append(" OR cl.C_Payment_ID=?)");
        }

        //
        if (fDateFrom.GetValue() is not null || fDateTo.GetValue() is not null)
        {
            var from = fDateFrom.GetTimestamp();
            var to = fDateTo.GetTimestamp();
            if (from is null && to is not null)
            {
                _ = sql.Append(" AND TRUNC(c.StatementDate, 'DD') <= ?");
            }
            else if (from is not null && to is null)
            {
                _ = sql.Append(" AND TRUNC(c.StatementDate, 'DD') >= ?");
            }
            else if (from is not null && to is not null)
            {
                _ = sql.Append(" AND TRUNC(c.StatementDate, 'DD') BETWEEN ? AND ?");
            }
        }

        //
        if (fAmtFrom.GetValue() is not null || fAmtTo.GetValue() is not null)
        {
            var fromValue = fAmtFrom.GetValue();
            var toValue = fAmtTo.GetValue();
            var from = fromValue is null ? (decimal?)null : (decimal)fromValue;
            var to = toValue is null ? (decimal?)null : (decimal)toValue;
            if (cbAbsolute.Checked)
            {
                _ = sql.Append(" AND ABS(cl.Amount)");
            }
            else
            {
                _ = sql.Append(" AND cl.Amount");
            }

            //
            if (from is null && to is not null)
            {
                _ = sql.Append(" <=?");
            }
            else if (from is not null && to is null)
            {
                _ = sql.Append(" >=?");
            }
            else if (from is not null && to is not null)
            {
                if (from.Value.CompareTo(to.Value) == 0)
                {
                    _ = sql.Append(" =?");
                }
                else
                {
                    _ = sql.Append(" BETWEEN ? AND ?");
                }
            }
        }

        log.Fine(sql.ToString());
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
        if (fieldID != 0)
        {
            parameters.Add(fieldID);
        }

        //
        var cashValue = fCash_ID.GetValue();
        if (cashValue is not null)
        {
            var i = (int)cashValue;
            parameters.Add(i);
            log.Fine("Cash Journal=" + i);
        }

        //
        var cashBookValue = fCashBook_ID.GetValue();
        if (cashBookValue is not null)
        {
            var i = (int)cashBookValue;
            parameters.Add(i);
            log.Fine("CashBook=" + i);
        }

        //
        var bankAccountValue = fBankAccount_ID.GetValue();
        if (bankAccountValue is not null)
        {
            var i = (int)bankAccountValue;
            parameters.Add(i);
            log.Fine("BankAccount=" + i);
        }

        //
        var chargeValue = fCharge_ID.GetValue();
        if (chargeValue is not null)
        {
            var i = (int)chargeValue;
            parameters.Add(i);
            log.Fine("Charge=" + i);
        }

        //
        var invoiceValue = fInvoice_ID.GetValue();
        if (invoiceValue is not null)
        {
            var i = (int)invoiceValue;
            parameters.Add(i);
            log.Fine("Invoice=" + i);
        }

        //
        var paymentValue = fPayment_ID.GetValue();
        if (paymentValue is not null)
        {
            var i = (int)paymentValue;
            parameters.Add(i);
            log.Fine("Payment=" + i);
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
            if (cbAbsolute.Checked)
            {
                if (from is not null)
                {
                    from = Math.Abs(from.Value);
                }

                if (to is not null)
                {
                    to = Math.Abs(to.Value);
                }
            }

            log.Fine("Amt From=" + from + ", To=" + to + ", Absolute=" + cbAbsolute.Checked);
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
                if (from.Value.CompareTo(to.Value) == 0)
                {
                    parameters.Add(from);
                }
                else
                {
                    parameters.Add(from);
                    parameters.Add(to);
                }
            }
        }

        return parameters;
    }   //  setParameters

    /// <summary>
    /// Whether the parameter panel has outstanding changes that have not been used in a query (Java
    /// <c>hasOutstandingChanges</c>).
    /// </summary>
    /// <returns><see langword="true"/> when there are outstanding changes.</returns>
    protected override bool HasOutstandingChanges()
        => fAmtFrom.HasChanged()
            || fAmtTo.HasChanged()
            || fBankAccount_ID.HasChanged()
            || fCash_ID.HasChanged()
            || fCashBook_ID.HasChanged()
            || fCharge_ID.HasChanged()
            || fDateFrom.HasChanged()
            || fDateTo.HasChanged()
            || fInvoice_ID.HasChanged()
            || fPayment_ID.HasChanged()
            || cbAbsolute.HasChanged();

    /// <summary>
    /// Records the outstanding changes by copying the current value to the old value on all fields (Java
    /// <c>setFieldOldValues</c>).
    /// </summary>
    protected override void SetFieldOldValues()
    {
        fAmtFrom.Set_oldValue();
        fAmtTo.Set_oldValue();
        fBankAccount_ID.Set_oldValue();
        fCash_ID.Set_oldValue();
        fCashBook_ID.Set_oldValue();
        fCharge_ID.Set_oldValue();
        fDateFrom.Set_oldValue();
        fDateTo.Set_oldValue();
        fInvoice_ID.Set_oldValue();
        fPayment_ID.Set_oldValue();
        cbAbsolute.Set_oldValue();
    }

    /// <summary>Clears all fields and sets the default values in the check boxes (Java <c>clearParameters</c>).</summary>
    protected override void ClearParameters()
    {
        //  Clear fields and set defaults
        fAmtFrom.SetValue(null);
        fAmtTo.SetValue(null);
        fBankAccount_ID.SetValue(null);
        fCash_ID.SetValue(null);
        fCashBook_ID.SetValue(null);
        fCharge_ID.SetValue(null);
        fDateFrom.SetValue(null);
        fDateTo.SetValue(null);
        fInvoice_ID.SetValue(null);
        fPayment_ID.SetValue(null);
        cbAbsolute.Checked = false;
    }

    /// <summary>
    /// Builds a <c>TO_CHAR</c> expression for a column (the unported <c>DB.TO_CHAR</c>; Java throws
    /// <c>IllegalArgumentException</c> when a required parameter is missing, then delegates to the database).
    /// </summary>
    /// <param name="columnName">the column name.</param>
    /// <param name="displayType">the display type.</param>
    /// <param name="adLanguage">the language.</param>
    /// <returns>the SQL expression.</returns>
    private static string ToChar(string columnName, int displayType, string? adLanguage)
    {
        if (columnName.Length == 0 || adLanguage is null)
        {
            throw new ArgumentException("Required parameter missing");
        }

        //	Java: DB.TO_CHAR -> s_cc.getDatabase().TO_CHAR (a NullReferenceException when no connection is configured).
        return CConnection.Get().GetDatabase()!.TO_CHAR(columnName, displayType, adLanguage);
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

    /// <summary>Disposes the criteria tooltip provider the port created outside the control tree (see
    /// <see cref="Info.DisposePortComponents"/>).</summary>
    protected override void DisposePortComponents() => m_criteriaToolTip.Dispose();
}
