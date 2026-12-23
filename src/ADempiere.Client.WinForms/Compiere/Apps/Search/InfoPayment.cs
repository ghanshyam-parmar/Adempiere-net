using System.Globalization;
using System.Text;
using Adempiere.Plaf;
using Compiere.Grid.Ed;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Model.Lookup;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps.Search;

/// <summary>
/// Payment search window: finds <c>C_Payment_v</c> records by document number, business partner, bank account, transaction
/// date range, amount range and the mutually exclusive "only receipts" / "only payments" flags. Port of
/// <c>org.compiere.apps.search.InfoPayment</c>.
/// </summary>
/// <remarks>
/// <para>The Java window extends the ported <see cref="Info"/> dialog and contributes the criteria fields it adds to
/// <see cref="Info.p_criteriaGrid"/>, the payment table layout, the exclusivity of its two check boxes and the SQL
/// where/parameter pair.</para>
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
/// <item><c>ActionListener</c> → the ported editors' action events; <c>setActionCommand("OnlyReceipt")</c> and the
/// <c>e.getActionCommand() == …</c> identity tests have no counterpart on the ported <see cref="VCheckBox"/>, so the command
/// string is carried explicitly in the click handler (and compared by value, which is what Java's identity test achieves
/// for the literal it stores).</item>
/// <item><c>BigDecimal</c> → <see cref="decimal"/>; <c>Timestamp</c> → <see cref="DateTime"/>; <c>Integer</c> →
/// <see cref="int"/>; <c>Class&lt;?&gt;</c> → <see cref="Type"/> (<c>String.class</c> → <see cref="string"/>,
/// <c>Timestamp.class</c> → <see cref="DateTime"/>, <c>BigDecimal.class</c> → <see cref="decimal"/>,
/// <c>Boolean.class</c> → <see cref="bool"/>, <c>IDColumn.class</c> → <see cref="IDColumn"/>).</item>
/// <item><c>PreparedStatement</c> → the ported <see cref="DB"/> API; the Java abstract
/// <c>setParameters(PreparedStatement, boolean)</c> becomes <see cref="SetParameters"/>(<c>bool forCount</c>) returning the
/// positional parameter list (see <see cref="Info"/>'s remarks).</item>
/// <item><c>Env.getContext(ctx, WindowNo, TabNo, context, onlyTab)</c> is ported, so the context reads use
/// <see cref="Env.GetContextAsInt(IDictionary{string,object?}?,int,int,string?)"/> directly (a <c>Env.TAB_INFO</c> key
/// never falls back — teo_sarca BF [ 2017987 ] — and the call sites pass <c>onlyTab = true</c>, so there is no
/// window/global fallback).</item>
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
/// <item>Java overrides <c>Info.actionPerformed</c> to keep the two check boxes exclusive; the ported
/// <see cref="Info.ActionPerformed"/> is not virtual, so <see cref="ActionPerformed"/> is declared with <c>new</c> (the same
/// convention as the ported <c>RecordInfo</c>/<c>Waiting</c>). The criteria controls declared here are wired to this method,
/// which forwards to the base exactly like Java's <c>super.actionPerformed(e)</c>.</item>
/// <item>The <c>C_BPartner_ID</c>, <c>C_Payment_ID</c> and <c>C_BankAccount_ID</c> context lookups read tab
/// <see cref="Info.p_TabNo"/>, which the ported <see cref="Info"/> cannot determine (it is 0 — a documented gap of the base
/// class), so those criteria are normally not pre-filled.</item>
/// <item>The Java source constructs the payment with <c>record_id</c> (not with the context id it just read) in the
/// <c>C_Payment_ID</c> branch of <c>initInfo</c>; that is kept verbatim.</item>
/// <item><c>Integer C_Payment_ID = record_ID; if (C_Payment_ID == null) return;</c> in <c>zoom</c> can never fire — the
/// parameter is a primitive <c>int</c> — so the dead test is not carried over.</item>
/// </list>
/// </remarks>
public class InfoPayment : Info
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = -2917241055484901704L;

    /// <summary>The action command of the "only receipts" check box (Java's <c>setActionCommand("OnlyReceipt")</c>).</summary>
    private const string COMMAND_ONLY_RECEIPT = "OnlyReceipt";

    /// <summary>The action command of the "only payments" check box (Java's <c>setActionCommand("OnlyPayment")</c>).</summary>
    private const string COMMAND_ONLY_PAYMENT = "OnlyPayment";

    /// <summary>The "AND" criteria layout of <c>p_criteriaGrid</c> (see the type remarks).</summary>
    private ALayout m_criteriaLayout = null!;

    /// <summary>The panel that carries the criteria layout (docked to fill <c>p_criteriaGrid</c>; see the type
    /// remarks).</summary>
    private CPanel m_criteriaPanel = null!;

    /// <summary>Tooltip provider for the composite editors, which have no tooltip property of their own (Java
    /// <c>setToolTipText</c>).</summary>
    private readonly ToolTip m_criteriaToolTip = new();

    /// <summary>Sales-order transaction (Java <c>m_isSOTrx</c>, never assigned there — it keeps its <c>false</c>
    /// default).</summary>
    private bool m_isSOTrx = false;

    /// <summary>The record to find, or 0 (Java <c>fieldID</c>).</summary>
    private int fieldID;

    /// <summary>Document number label (Java <c>lDocumentNo</c>).</summary>
    private readonly CLabel lDocumentNo = new(Msg.Translate(Env.GetCtx(), "DocumentNo"));

    /// <summary>Document number field (Java <c>fDocumentNo</c>).</summary>
    private readonly CTextField fDocumentNo = new(10);

    /// <summary>Bank account label (Java <c>lBankAccount_ID</c>).</summary>
    private readonly CLabel lBankAccount_ID = new(Msg.Translate(Env.GetCtx(), "C_BankAccount_ID"));

    /// <summary>Bank account lookup (Java <c>fBankAccount_ID</c>), created in <see cref="StatInit"/>.</summary>
    private VLookup fBankAccount_ID = null!;

    /// <summary>Business partner label (Java <c>lBPartner_ID</c>).</summary>
    private readonly CLabel lBPartner_ID = new(Msg.Translate(Env.GetCtx(), "BPartner"));

    /// <summary>Business partner lookup (Java <c>fBPartner_ID</c>), created in <see cref="StatInit"/>.</summary>
    private VLookup fBPartner_ID = null!;

    /// <summary>Transaction-date from label (Java <c>lDateFrom</c>).</summary>
    private readonly CLabel lDateFrom = new(Msg.Translate(Env.GetCtx(), "DateTrx"));

    /// <summary>Transaction-date from editor (Java <c>fDateFrom</c>).</summary>
    private readonly VDate fDateFrom = new("DateFrom", false, false, true, DisplayType.Date,
        Msg.Translate(Env.GetCtx(), "DateFrom"));

    /// <summary>Range separator label (Java <c>lDateTo</c>).</summary>
    private readonly CLabel lDateTo = new("-  ");

    /// <summary>Transaction-date to editor (Java <c>fDateTo</c>).</summary>
    private readonly VDate fDateTo = new("DateTo", false, false, true, DisplayType.Date,
        Msg.Translate(Env.GetCtx(), "DateTo"));

    /// <summary>Amount from label (Java <c>lAmtFrom</c>).</summary>
    private readonly CLabel lAmtFrom = new(Msg.Translate(Env.GetCtx(), "PayAmt"));

    /// <summary>Amount from editor (Java <c>fAmtFrom</c>).</summary>
    private readonly VNumber fAmtFrom = new("AmtFrom", false, false, true, DisplayType.Amount,
        Msg.Translate(Env.GetCtx(), "AmtFrom"));

    /// <summary>Amount separator label (Java <c>lAmtTo</c>).</summary>
    private readonly CLabel lAmtTo = new("-  ");

    /// <summary>Amount to editor (Java <c>fAmtTo</c>).</summary>
    private readonly VNumber fAmtTo = new("AmtTo", false, false, true, DisplayType.Amount,
        Msg.Translate(Env.GetCtx(), "AmtTo"));

    /// <summary>The "only receipts" check box (Java <c>fcheckReceipt</c>).</summary>
    private readonly VCheckBox fcheckReceipt = new("IsReceipt", false, false, true,
        Msg.Translate(Env.GetCtx(), "OnlyReceipt"), "", false);

    /// <summary>The "only payments" check box (Java <c>fcheckPayment</c>).</summary>
    private readonly VCheckBox fcheckPayment = new("IsReceipt", false, false, true,
        Msg.Translate(Env.GetCtx(), "OnlyPayment"), "", false);

    /// <summary>From clause (Java <c>s_From</c>).</summary>
    private static readonly string s_From = " C_Payment_v p";

    /// <summary>Order clause (Java <c>s_Order</c>).</summary>
    private static readonly string s_Order = " p.DateTrx desc, p.DocumentNo";

    /// <summary>Column info array (Java <c>s_Layout</c>).</summary>
    private static readonly Info_Column[] s_Layout =
    {
        new(" ", "p.C_Payment_ID", typeof(IDColumn)),
        new(Msg.Translate(Env.GetCtx(), "C_BankAccount_ID"),
            "(SELECT b.Name || ' ' || ba.AccountNo FROM C_Bank b, C_BankAccount ba WHERE b.C_Bank_ID=ba.C_Bank_ID AND ba.C_BankAccount_ID=p.C_BankAccount_ID)",
            typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "C_BPartner_ID"),
            "(SELECT Name FROM C_BPartner bp WHERE bp.C_BPartner_ID=p.C_BPartner_ID)", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "DateTrx"), "p.DateTrx", typeof(DateTime)),
        new(Msg.Translate(Env.GetCtx(), "DocumentNo"), "p.DocumentNo", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "IsReceipt"), "p.IsReceipt", typeof(bool)),
        new(Msg.Translate(Env.GetCtx(), "C_Currency_ID"),
            "(SELECT ISO_Code FROM C_Currency c WHERE c.C_Currency_ID=p.C_Currency_ID)", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "PayAmt"), "p.PayAmt", typeof(decimal)),
        new(Msg.Translate(Env.GetCtx(), "ConvertedAmount"),
            "currencyBase(p.PayAmt,p.C_Currency_ID,p.DateTrx, p.AD_Client_ID,p.AD_Org_ID)", typeof(decimal)),
        new(Msg.Translate(Env.GetCtx(), "DiscountAmt"), "p.DiscountAmt", typeof(decimal)),
        new(Msg.Translate(Env.GetCtx(), "WriteOffAmt"), "p.WriteOffAmt", typeof(decimal)),
        new(Msg.Translate(Env.GetCtx(), "IsAllocated"), "p.IsAllocated", typeof(bool)),
        new(Msg.Translate(Env.GetCtx(), "DocStatus"), "docstatus", typeof(string)),
    };

    /// <summary>
    /// Detail constructor without a record id (Java <c>InfoPayment(Frame, boolean, int, String, boolean, String)</c>,
    /// deprecated in Java in favour of the overload that takes a record id).
    /// </summary>
    /// <param name="frame">parent frame.</param>
    /// <param name="modal">whether the dialog is modal.</param>
    /// <param name="windowNo">window number.</param>
    /// <param name="value">query value to find.</param>
    /// <param name="multiSelection">whether multiple selection is allowed.</param>
    /// <param name="whereClause">where clause.</param>
    [Obsolete("Deprecated in Java: use the overload that takes a record id.")]
    protected internal InfoPayment(Form? frame, bool modal, int windowNo, string? value, bool multiSelection,
        string? whereClause)
        : this(frame, modal, windowNo, 0, value, multiSelection, true, whereClause)
    {
    }

    /// <summary>
    /// Detail constructor (Java <c>InfoPayment(Frame, boolean, int, int, String, boolean, boolean, String)</c>).
    /// </summary>
    /// <param name="frame">parent frame.</param>
    /// <param name="modal">whether the dialog is modal.</param>
    /// <param name="windowNo">window number.</param>
    /// <param name="record_id">the record id to find.</param>
    /// <param name="value">query value to find, exclusive of <paramref name="record_id"/>.</param>
    /// <param name="multiSelection">whether multiple selection is allowed.</param>
    /// <param name="saveResults">whether the results are saved (false for info only).</param>
    /// <param name="whereClause">where clause.</param>
    protected internal InfoPayment(Form? frame, bool modal, int windowNo, int record_id, string? value,
        bool multiSelection, bool saveResults, string? whereClause)
        : base(frame, modal, windowNo, "p", "C_Payment_ID", multiSelection, saveResults, whereClause)
    {
        log.Info("InfoPayment");
        Text = Msg.GetMsg(Env.GetCtx(), "InfoPayment");
        //
        var where = new StringBuilder("p.IsActive='Y'");
        if (!string.IsNullOrEmpty(whereClause))
        {
            _ = where.Append(" AND ").Append(Compiere.Util.Util.Replace(whereClause, "C_Payment.", "p."));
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
    }   //  InfoPayment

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
        lDocumentNo.SetLabelFor(fDocumentNo);
        fDocumentNo.BackColor = AdempierePLAF.GetInfoBackground();
        AddEnterAction(fDocumentNo);
        fcheckReceipt.Checked = true;
        fcheckReceipt.AddActionListener((_, _) => ActionPerformed(COMMAND_ONLY_RECEIPT, fcheckReceipt));
        fcheckPayment.Checked = false;
        fcheckPayment.AddActionListener((_, _) => ActionPerformed(COMMAND_ONLY_PAYMENT, fcheckPayment));
        //
        fBankAccount_ID = new VLookup("C_BankAccount_ID", false, false, true,
            MLookupFactory.Get(Env.GetCtx(), p_WindowNo, 0,
                MColumn.GetColumn_ID(MPayment.Table_Name, MPayment.COLUMNNAME_C_BankAccount_ID),
                DisplayType.TableDir));
        lBankAccount_ID.SetLabelFor(fBankAccount_ID);
        fBankAccount_ID.SetBackground(AdempierePLAF.GetInfoBackground());
        fBankAccount_ID.AddActionListener((_, _) => ActionPerformed(string.Empty, fBankAccount_ID));
        fBPartner_ID = new VLookup("C_BPartner_ID", false, false, true,
            MLookupFactory.Get(Env.GetCtx(), p_WindowNo, 0,
                MColumn.GetColumn_ID(MPayment.Table_Name, MPayment.COLUMNNAME_C_BPartner_ID),
                DisplayType.Search));
        lBPartner_ID.SetLabelFor(fBPartner_ID);
        fBPartner_ID.SetBackground(AdempierePLAF.GetInfoBackground());
        fBPartner_ID.AddActionListener((_, _) => ActionPerformed(string.Empty, fBPartner_ID));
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
        fAmtFrom.SetBorder(fDateFrom.GetBorder());  //  Not sure why this is necessary?  The border is not visible otherwise.
        fAmtFrom.AddActionListener((_, _) => ActionPerformed(string.Empty, fAmtFrom));
        lAmtTo.SetLabelFor(fAmtTo);
        fAmtTo.SetBackground(AdempierePLAF.GetInfoBackground());
        m_criteriaToolTip.SetToolTip(fAmtTo, Msg.Translate(Env.GetCtx(), "AmtTo"));
        fAmtTo.SetBorder(fDateFrom.GetBorder());    //  Not sure why this is necessary?  The border is not visible otherwise.
        fAmtTo.AddActionListener((_, _) => ActionPerformed(string.Empty, fAmtTo));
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
        //
        //  First Row
        AddCriteria(lDocumentNo, new ALayoutConstraint(0, 0));
        AddCriteria(fDocumentNo, null);
        AddCriteria(lBPartner_ID, null);
        AddCriteria(fBPartner_ID, null);
        AddCriteria(fcheckReceipt, new ALayoutConstraint(0, 5));
        //  2nd Row
        AddCriteria(lBankAccount_ID, new ALayoutConstraint(1, 0));
        AddCriteria(fBankAccount_ID, null);     //  Java: p_criteriaGrid.add(fBankAccount_ID) — no constraint
        AddCriteria(lDateFrom, null);
        AddCriteria(datePanel, null);
        AddCriteria(fcheckPayment, new ALayoutConstraint(1, 5));
        //  3rd Row
        AddCriteria(lAmtFrom, new ALayoutConstraint(2, 2));
        AddCriteria(amtPanel, null);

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
            var trxName = Trx.CreateTrxName();
            var payment = new MPayment(Env.GetCtx(), record_id, trxName);
            fcheckReceipt.Checked = string.Equals(payment.IsReceipt, "Y", StringComparison.Ordinal);
            fcheckPayment.Checked = !string.Equals(payment.IsReceipt, "Y", StringComparison.Ordinal);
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

            //  The value passed in from the field
            if (!string.IsNullOrEmpty(value))
            {
                fDocumentNo.SetValue(value);
            }
            else
            {
                //  C_Payment_ID
                var paymentId = Env.GetContextAsInt(Env.GetCtx(), p_WindowNo, p_TabNo, "C_Payment_ID");
                if (paymentId > 0)
                {
                    fieldID = paymentId;
                    //  Java passes record_id here, not paymentId — kept verbatim
                    var trxName = Trx.CreateTrxName();
                    var payment = new MPayment(Env.GetCtx(), record_id, trxName);
                    fcheckReceipt.Checked = string.Equals(payment.IsReceipt, "Y", StringComparison.Ordinal);
                    fcheckPayment.Checked = !string.Equals(payment.IsReceipt, "Y", StringComparison.Ordinal);
                    Trx.Get(trxName, false)?.Close();
                }

                //  C_BankAccount_ID
                var bankAccountId = Env.GetContextAsInt(Env.GetCtx(), p_WindowNo, p_TabNo, "C_BankAccount_ID");
                if (bankAccountId > 0)
                {
                    fBankAccount_ID.SetValue(bankAccountId);
                }
            }
        }
    }   //  initInfo

    /// <summary>
    /// Action listener of the criteria controls: keeps the two receipt/payment check boxes exclusive and then lets the base
    /// class decide (Java <c>actionPerformed</c>, whose <c>super.actionPerformed(e)</c> is the last call).
    /// </summary>
    /// <param name="actionCommand">the action command; the two check-box commands are
    /// <see cref="COMMAND_ONLY_RECEIPT"/> and <see cref="COMMAND_ONLY_PAYMENT"/>.</param>
    /// <param name="source">the control that raised the action, or <see langword="null"/>.</param>
    /// <remarks>See the type remarks: the ported <see cref="Info.ActionPerformed"/> is not virtual, so this member is
    /// declared with <see langword="new"/>.</remarks>
    public new void ActionPerformed(string actionCommand, Control? source)
    {
        //  Make the checkboxes exclusive
        if (string.Equals(actionCommand, COMMAND_ONLY_RECEIPT, StringComparison.Ordinal))
        {
            if (fcheckReceipt.Checked)
            {
                fcheckPayment.Checked = false;
            }
        }

        if (string.Equals(actionCommand, COMMAND_ONLY_PAYMENT, StringComparison.Ordinal))
        {
            if (fcheckPayment.Checked)
            {
                fcheckReceipt.Checked = false;
            }
        }

        base.ActionPerformed(actionCommand, source);
    }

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
            _ = sql.Append(" AND p.C_Payment_ID = ?");
        }

        //
        if (IsValidSQLText(fDocumentNo))
        {
            _ = sql.Append(" AND UPPER(p.DocumentNo) LIKE ?");
        }

        //
        if (fBPartner_ID.GetValue() is not null)
        {
            _ = sql.Append(" AND p.C_BPartner_ID=?");
        }

        //
        if (fBankAccount_ID.GetValue() is not null)
        {
            _ = sql.Append(" AND p.C_BankAccount_ID=?");
        }

        //
        if (fDateFrom.GetValue() is not null || fDateTo.GetValue() is not null)
        {
            var from = fDateFrom.GetTimestamp();
            var to = fDateTo.GetTimestamp();
            if (from is null && to is not null)
            {
                _ = sql.Append(" AND TRUNC(p.DateTrx, 'DD') <= ?");
            }
            else if (from is not null && to is null)
            {
                _ = sql.Append(" AND TRUNC(p.DateTrx, 'DD') >= ?");
            }
            else if (from is not null && to is not null)
            {
                _ = sql.Append(" AND TRUNC(p.DateTrx, 'DD') BETWEEN ? AND ?");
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
                _ = sql.Append(" AND p.PayAmt <= ?");
            }
            else if (from is not null && to is null)
            {
                _ = sql.Append(" AND p.PayAmt >= ?");
            }
            else if (from is not null && to is not null)
            {
                _ = sql.Append(" AND p.PayAmt BETWEEN ? AND ?");
            }
        }

        if (fcheckReceipt.Checked && fcheckPayment.Checked)
        {
            log.Severe("Both Only Receipt and Only Payment selected at the same time.");
        }

        //	Static SQL
        if (fcheckReceipt.Checked)
        {
            _ = sql.Append(" AND ");
            _ = sql.Append("p.IsReceipt='Y'");
        }

        if (fcheckPayment.Checked)
        {
            _ = sql.Append(" AND ");
            _ = sql.Append("p.IsReceipt='N'");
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
        //  => ID
        if (fieldID != 0)
        {
            parameters.Add(fieldID);
        }

        //
        if (IsValidSQLText(fDocumentNo))
        {
            parameters.Add(GetSQLText(fDocumentNo));
        }

        //
        var bpartnerValue = fBPartner_ID.GetValue();
        if (bpartnerValue is not null)
        {
            var id = (int)bpartnerValue;
            parameters.Add(id);
            log.Fine("BPartner=" + id);
        }

        //
        var bankAccountValue = fBankAccount_ID.GetValue();
        if (bankAccountValue is not null)
        {
            var id = (int)bankAccountValue;
            parameters.Add(id);
            log.Fine("BankAccount=" + id);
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

        return parameters;
    }   //  setParameters

    /// <summary>Zooms to the payment of a record (Java <c>zoom</c>).</summary>
    /// <param name="record_id">the record id to zoom to.</param>
    protected override void Zoom(int record_id)
    {
        log.Info("InfoPayment.zoom");
        //  Java: Integer C_Payment_ID = record_ID; if (C_Payment_ID == null) return; — the parameter is a primitive int, so
        //  the dead null test is not carried over.
        var query = new MQuery("C_Payment");
        query.AddRestriction("C_Payment_ID", MQuery.EQUAL, record_id);
        query.SetRecordCount(1);
        var adWindowNo = GetAD_Window_ID("C_Payment",
            (m_isSOTrx && fcheckReceipt.Checked) || (!m_isSOTrx && !fcheckReceipt.Checked));
        Zoom(adWindowNo, query);
    }   //  zoom

    /// <summary>Whether the dialog has a zoom (Java <c>hasZoom</c>).</summary>
    /// <returns><see langword="true"/>.</returns>
    protected override bool HasZoom() => true;

    /// <summary>
    /// Whether the parameter panel has outstanding changes that have not been used in a query (Java
    /// <c>hasOutstandingChanges</c>).
    /// </summary>
    /// <returns><see langword="true"/> when there are outstanding changes.</returns>
    protected override bool HasOutstandingChanges()
        => fDocumentNo.HasChanged()
            || fBankAccount_ID.HasChanged()
            || fcheckPayment.HasChanged()
            || fcheckReceipt.HasChanged()
            || fBPartner_ID.HasChanged()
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
        fBankAccount_ID.Set_oldValue();
        fcheckPayment.Set_oldValue();
        fcheckReceipt.Set_oldValue();
        fBPartner_ID.Set_oldValue();
        fDateFrom.Set_oldValue();
        fDateTo.Set_oldValue();
    }

    /// <summary>Clears all fields and sets the default values in the check boxes (Java <c>clearParameters</c>).</summary>
    protected override void ClearParameters()
    {
        //  Clear fields and set defaults
        fDocumentNo.SetValue("");
        fAmtFrom.SetValue(null);
        fAmtTo.SetValue(null);
        fBPartner_ID.SetValue(null);
        fBankAccount_ID.SetValue(null);
        fDateFrom.SetValue(null);
        fDateTo.SetValue(null);
        fcheckReceipt.Checked = true;
        fcheckPayment.Checked = false;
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
