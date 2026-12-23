using System.Globalization;
using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.MiniGrid;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Model.Documents;
using Compiere.Process;
using Compiere.Util;
using Task = System.Threading.Tasks.Task;

namespace Compiere.Apps.Forms;

/// <summary>
/// Model of the manual payment-allocation form: loads the business partner's open payments and invoices, distributes the
/// applied/discount/write-off/over-under amounts and saves the resulting allocation. Port of
/// <c>org.compiere.apps.form.Allocation</c>.
/// </summary>
/// <remarks>
/// <para>Java is a plain controller (no Swing type except the mini-table contract); the view
/// <c>VAllocation</c> extends it and builds the UI. The port keeps the same shape: the state fields the view reads and
/// writes, the two data loaders, the two column layouts, the cell-level write-off arithmetic and the save routine.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item>Java's public fields <c>format</c>, <c>currencyId</c>, <c>bPartnerId</c>, <c>chargeId</c>, <c>orgWriteId</c>,
/// <c>description</c>, <c>totalInv</c>, <c>totalPay</c>, <c>totalDiff</c>, <c>allocDate</c>, <c>orgId</c> and
/// <c>apar</c> become the properties <see cref="Format"/>, <see cref="CurrencyId"/>, <see cref="BPartnerId"/>,
/// <see cref="ChargeId"/>, <see cref="OrgWriteId"/>, <see cref="Description"/>, <see cref="TotalInv"/>,
/// <see cref="TotalPay"/>, <see cref="TotalDiff"/>, <see cref="AllocDate"/>, <see cref="OrgId"/> and
/// <see cref="Apar"/>; the private <c>isSOTrx</c>/<c>windowNo</c>/<c>poFrom</c> state keep their Java names as private
/// fields because the view never touches them (Java has <c>setWindowNo</c>/<c>getWindowNo</c> for the window number and
/// they are kept as <see cref="SetWindowNo"/>/<see cref="GetWindowNo"/>).</item>
/// <item><c>BigDecimal</c> → <see cref="decimal"/>; Java's <c>signum()</c>/<c>abs()</c>/<c>negate()</c>/<c>compareTo</c>
/// become <see cref="Math.Sign(decimal)"/>/<see cref="Math.Abs(decimal)"/> and the unary minus/relational operators;
/// <c>Env.ZERO</c> → <c>0m</c> (the ported <see cref="Env"/> has no <c>ZERO</c> constant, and <see cref="decimal"/> is a
/// value type).</item>
/// <item><c>Timestamp</c> → <see cref="DateTime"/>?; <c>DecimalFormat.format</c> → <see cref="DecimalFormat.Format"/>.</item>
/// <item><c>Vector&lt;Vector&lt;Object&gt;&gt;</c> → <see cref="List{T}"/> of <see cref="List{T}"/> of
/// <see cref="object"/>?; <c>Vector&lt;String&gt;</c> → <see cref="List{T}"/> of <see cref="string"/>;
/// <c>ArrayList&lt;Integer&gt;</c>/<c>ArrayList&lt;BigDecimal&gt;</c> → <see cref="List{T}"/> of <see cref="int"/>/
/// <see cref="decimal"/>; <c>StringBuffer</c> → <see cref="StringBuilder"/>.</item>
/// <item><c>PreparedStatement</c>/<c>ResultSet</c> → <see cref="DB.PrepareStatement(string,IReadOnlyList{object?},string?,int)"/>
/// with a positional parameter list and a <see cref="System.Data.Common.DbDataReader"/>; Java's 1-based
/// <c>setXxx</c> ordinals become parameter-list positions, Java's named <c>ResultSet</c> getters become
/// <see cref="JdbcRead"/> calls (the timestamp/decimal getters take a 0-based reader ordinal, obtained with
/// <see cref="System.Data.Common.DbDataReader.GetOrdinal(string)"/>), and <c>rs.close()</c>/<c>pstmt.close()</c> become
/// <c>using</c> scopes. Java catches <c>SQLException</c>; the ported statement reports SQL failures as exceptions too, so
/// the blocks catch <see cref="Exception"/> (the same substitution as the port's other query builders).</item>
/// <item><c>IMiniTable.getValueAt(int,int)</c> is not declared by the ported <see cref="IMiniTable"/>; the private
/// <see cref="GetValueAt"/> resolves it through <see cref="MiniTable"/>, the single implementation (the same substitution
/// as <c>CreateFromInvoice</c>/<c>CreateFromStatement</c>). <c>setValueAt</c>/<c>isRowChecked</c>/<c>setRowChecked</c>/
/// <c>getRowKey</c>/<c>getSelectedKeys</c>/<c>convertColumnIndexToView</c> are declared by the interface and keep their
/// Java meaning.</item>
/// <item><c>IDColumn.class</c>/<c>Timestamp.class</c>/<c>BigDecimal.class</c>/<c>String.class</c> become
/// <c>typeof(IDColumn)</c>/<c>typeof(DateTime)</c>/<c>typeof(decimal)</c>/<c>typeof(string)</c>.</item>
/// <item><c>new Thread(){ run() { … } }.start()</c> in <see cref="CheckBPartner"/> → <see cref="Task.Run(Action)"/>; the
/// work is the same asynchronous refresh of the partner's allocation flags.</item>
/// <item><c>MRole.getDefault(…).addAccessSQL(…)</c> → <see cref="MRole.GetDefault(IDictionary{string,object?},bool)"/> and
/// <see cref="MRole.AddAccessSQL"/> with the same <see cref="MRole.SQL_FULLYQUALIFIED"/>/<see cref="MRole.SQL_RO"/>
/// arguments.</item>
/// <item><c>MOrg.get(ctx,id).getName()</c> → <see cref="MOrg.Get(IDictionary{string,object?},int)"/> and the
/// <c>Name</c> row property; <c>MTable.get(ctx,tableId).getPO(recordId,null)</c> →
/// <see cref="MTable.Get(IDictionary{string,object?},int)"/> and <see cref="MTable.GetPO(int,string?)"/>.</item>
/// <item><c>PO.get_ValueAsInt(String)</c>/<c>PO.get_ValueAsBoolean(String)</c> are not declared by the ported
/// <see cref="PO"/> in the column-name form; the port resolves the column index with <see cref="PO.GetColumnIndex"/>
/// first (the boolean accessor exists in both forms).</item>
/// <item><c>MAllocationHdr.setAD_Org_ID</c> → <see cref="PO.Set_ValueOfColumn"/> with
/// <c>COLUMNNAME_AD_Org_ID</c>, because the ported generated row exposes <c>AD_Org_ID</c> read-only (the same
/// substitution as <c>CreateFromRMA</c>). <c>setDescription</c> is the generated <c>Description</c> property.</item>
/// <item><c>DocAction.ACTION_Complete</c> is the ported <see cref="DocAction"/> constant;
/// <c>AdempiereException</c> is <see cref="AdempiereException"/>.</item>
/// <item>Java's <c>saveData</c> reads two cells with the model column index (not the view index) — a Java quirk kept
/// verbatim, because the ported <see cref="MiniTable"/> converts view indexes to model indexes internally and the two
/// coincide as long as no column is reordered.</item>
/// </list>
/// <para><b>Constants:</b> <see cref="APAR_A"/>, <see cref="APAR_P"/>, <see cref="APAR_R"/> (Java <c>public static final
/// String</c>) and the private <c>payment*Index</c>/<c>invoice*Index</c> column indexes, which keep their Java names and
/// defaults.</para>
/// <para>The class has no nested type in Java. <see cref="CheckBPartner"/> is asynchronous in both implementations, so the
/// ported caller is not required to await anything.</para>
/// </remarks>
public class Allocation
{
    /// <summary>Amount format used for the totals (Java <c>public DecimalFormat format</c>).</summary>
    public DecimalFormat Format { get; set; } = DisplayType.GetNumberFormat(DisplayType.Amount);

    /// <summary>Logger (Java <c>public static CLogger log</c>).</summary>
    public static readonly CLogger log = CLogger.GetCLogger(typeof(Allocation));

    /// <summary>Re-entrancy guard of the cell arithmetic (Java <c>calculating</c>).</summary>
    private bool m_calculating;

    /// <summary>Currency of the allocation (Java <c>public int currencyId</c>).</summary>
    public int CurrencyId { get; set; }

    /// <summary>Business partner (Java <c>public int bPartnerId</c>).</summary>
    public int BPartnerId { get; set; }

    /// <summary>Charge used for the unmatched remainder (Java <c>public int chargeId</c>).</summary>
    public int ChargeId { get; set; }

    /// <summary>Organisation to write, 0 for the window's organisation (Java <c>public int orgWriteId</c>).</summary>
    public int OrgWriteId { get; set; }

    /// <summary>Allocation description (Java <c>public String description</c>).</summary>
    public string? Description { get; set; }

    /// <summary>Whether the form is a sales transaction (Java <c>private boolean isSOTrx</c>).</summary>
    private bool m_isSOTrx;

    /// <summary>Number of selected invoices of the last calculation (Java <c>noInvoices</c>).</summary>
    private int m_noInvoices;

    /// <summary>Number of selected payments of the last calculation (Java <c>noPayments</c>).</summary>
    private int m_noPayments;

    /// <summary>Total applied invoices (Java <c>public BigDecimal totalInv</c>).</summary>
    public decimal TotalInv { get; set; }

    /// <summary>Total applied payments (Java <c>public BigDecimal totalPay</c>).</summary>
    public decimal TotalPay { get; set; }

    /// <summary>Difference between the totals (Java <c>public BigDecimal totalDiff</c>).</summary>
    public decimal TotalDiff { get; set; }

    /// <summary>Latest transaction date of the selection (Java <c>public Timestamp allocDate</c>).</summary>
    public DateTime? AllocDate { get; set; }

    /// <summary>Index of the applied column of the payment table (Java <c>paymentPaidIndex</c>, default 8).</summary>
    private int m_paymentPaidIndex = 8;

    /// <summary>Index of the open column of the payment table (Java <c>paymentOpenIndex</c>, default 7).</summary>
    private int m_paymentOpenIndex = 7;

    /// <summary>Index of the open column of the invoice table (Java <c>invoiceOpenIndex</c>, default 6).</summary>
    private int m_invoiceOpenIndex = 6;

    /// <summary>Index of the discount column of the invoice table (Java <c>invoiceDiscountIndex</c>, default 7).</summary>
    private int m_invoiceDiscountIndex = 7;

    /// <summary>Index of the write-off column of the invoice table (Java <c>invoiceWriteOffIndex</c>, default 8).</summary>
    private int m_invoiceWriteOffIndex = 8;

    /// <summary>Index of the applied column of the invoice table (Java <c>invoiceAppliedIndex</c>, default 9).</summary>
    private int m_invoiceAppliedIndex = 9;

    /// <summary>Index of the over/under column of the invoice table (Java <c>invoiceOverUnderIndex</c>, default 10).</summary>
    private int m_invoiceOverUnderIndex = 10;

    /// <summary>Organisation of the form (Java <c>public int orgId</c>).</summary>
    public int OrgId { get; set; }

    /// <summary>Receivables/payables filter: <see cref="APAR_A"/>, <see cref="APAR_P"/>, <see cref="APAR_R"/> or
    /// <see langword="null"/> (Java <c>public String apar</c>).</summary>
    public string? Apar { get; set; }

    /// <summary>Window number (Java <c>windowNo</c>).</summary>
    private int m_windowNo;

    /// <summary>Record the form was opened from, or <see langword="null"/> (Java <c>poFrom</c>).</summary>
    private PO? m_poFrom;

    /// <summary>Receivables &amp; payables (Java <c>APAR_A</c>).</summary>
    public const string APAR_A = "A";

    /// <summary>Payables only (Java <c>APAR_P</c>).</summary>
    public const string APAR_P = "P";

    /// <summary>Receivables only (Java <c>APAR_R</c>).</summary>
    public const string APAR_R = "R";

    /// <summary>Business partners whose allocation flags were already refreshed (Java <c>bpartnerCheck</c>).</summary>
    private readonly List<int> m_bpartnerCheck = [];

    /// <summary>
    /// Initialises the form (Java <c>dynInit</c>, declared <c>throws Exception</c>; the port has no checked exceptions).
    /// </summary>
    /// <remarks>
    /// Java declares <c>dynInit</c> again in the view <c>VAllocation</c> and relies on virtual dispatch, so the port makes
    /// it <see langword="virtual"/> for the same reason.
    /// </remarks>
    public virtual void DynInit()
    {
        SetFromPO(null);
        //
        log.Info("Currency=" + CurrencyId);
    }

    /// <summary>
    /// Initialises the form from the record it was opened from (Java <c>setFromPO</c>).
    /// </summary>
    /// <param name="processInfo">the process info describing the source record, or <see langword="null"/>.</param>
    public void SetFromPO(ProcessInfo? processInfo)
    {
        if (processInfo is not null
            && processInfo.GetTable_ID() > 0
            && processInfo.GetRecord_ID() > 0)
        {
            m_poFrom = MTable.Get(Env.GetCtx(), processInfo.GetTable_ID())
                ?.GetPO(processInfo.GetRecord_ID(), null);
            //
            BPartnerId = GetDefaultBPartnerId();
            OrgId = GetDefaultOrgId();
            CurrencyId = GetDefaultCurrencyId();
            //
            m_isSOTrx = IsDefaultSOTrx();
        }
        else
        {
            BPartnerId = -1;
            OrgId = Env.GetAD_Org_ID(Env.GetCtx());
            CurrencyId = Env.GetContextAsInt(Env.GetCtx(), "$C_Currency_ID");   //  default
        }

        //
        Env.SetContext(Env.GetCtx(), GetWindowNo(), "IsSOTrx", m_isSOTrx ? "Y" : "N");   //  defaults to no
    }

    /// <summary>
    /// Default business partner of the source record (Java <c>getDefaultBPartnerId</c>).
    /// </summary>
    /// <returns>the partner id, -1 without a source record, 0 when the column is absent.</returns>
    private int GetDefaultBPartnerId()
    {
        if (m_poFrom is null)
        {
            return -1;
        }

        //	Java: poFrom.get_ValueAsInt(COLUMNNAME) — the ported PO resolves the value through the column index.
        var index = m_poFrom.GetColumnIndex(I_C_Payment.COLUMNNAME_C_BPartner_ID);
        return index >= 0 ? m_poFrom.Get_ValueAsInt(index) : 0;
    }

    /// <summary>
    /// Default organisation of the source record (Java <c>getDefaultOrgId</c>).
    /// </summary>
    /// <returns>the organisation id, -1 without a source record, 0 when the column is absent.</returns>
    private int GetDefaultOrgId()
    {
        if (m_poFrom is null)
        {
            return -1;
        }

        var index = m_poFrom.GetColumnIndex(I_C_Payment.COLUMNNAME_AD_Org_ID);
        return index >= 0 ? m_poFrom.Get_ValueAsInt(index) : 0;
    }

    /// <summary>
    /// Default currency of the source record (Java <c>getDefaultCurrencyId</c>).
    /// </summary>
    /// <returns>the currency id, -1 without a source record, 0 when the column is absent.</returns>
    private int GetDefaultCurrencyId()
    {
        if (m_poFrom is null)
        {
            return -1;
        }

        var index = m_poFrom.GetColumnIndex(I_C_Payment.COLUMNNAME_C_Currency_ID);
        return index >= 0 ? m_poFrom.Get_ValueAsInt(index) : 0;
    }

    /// <summary>
    /// Whether the source record is a sales transaction (Java <c>isDefaultSOTrx</c>).
    /// </summary>
    /// <returns>the flag; <see langword="false"/> without a source record.</returns>
    private bool IsDefaultSOTrx()
    {
        if (m_poFrom is null)
        {
            return false;
        }

        var index = m_poFrom.GetColumnIndex(I_C_Payment.COLUMNNAME_IsReceipt);
        if (index > 0)
        {
            return m_poFrom.Get_ValueAsBoolean(I_C_Payment.COLUMNNAME_IsReceipt);
        }

        index = m_poFrom.GetColumnIndex(I_C_Invoice.COLUMNNAME_IsSOTrx);

        //	get
        if (index > 0)
        {
            return m_poFrom.Get_ValueAsBoolean(I_C_Invoice.COLUMNNAME_IsSOTrx);
        }

        //	Default
        return false;
    }

    /// <summary>
    /// Whether the source record's currency differs from the context currency (Java <c>isDefaultMultiCurrency</c>).
    /// </summary>
    /// <returns>the flag.</returns>
    public bool IsDefaultMultiCurrency()
    {
        var defaultCurrencyId = GetDefaultCurrencyId();
        if (defaultCurrencyId > 0)
        {
            var currencyId = Env.GetContextAsInt(Env.GetCtx(), "$C_Currency_ID");
            return currencyId != defaultCurrencyId;
        }

        //	Default Return
        return false;
    }

    /// <summary>
    /// Whether the form was opened from a parent record (Java <c>isFromParent</c>).
    /// </summary>
    /// <returns>the flag.</returns>
    public bool IsFromParent() => m_poFrom is not null;

    /// <summary>Sets the window number (Java <c>setWindowNo</c>).</summary>
    /// <param name="windowNo">the window number.</param>
    public void SetWindowNo(int windowNo) => m_windowNo = windowNo;

    /// <summary>The window number (Java <c>getWindowNo</c>).</summary>
    /// <returns>the window number.</returns>
    public int GetWindowNo() => m_windowNo;

    /// <summary>
    /// Copies the organisation into the window context (Java <c>setAD_Org_ID()</c>).
    /// </summary>
    public void SetAD_Org_ID()
    {
        if (OrgId > 0)
        {
            Env.SetContext(Env.GetCtx(), GetWindowNo(), "AD_Org_ID", OrgId);
        }
        else
        {
            Env.SetContext(Env.GetCtx(), GetWindowNo(), "AD_Org_ID", "");
        }
    }

    /// <summary>The organisation (Java <c>getAD_Org_ID</c>).</summary>
    /// <returns>the organisation id.</returns>
    public int GetAD_Org_ID() => OrgId;

    /// <summary>Sets the organisation (Java <c>setAD_Org_ID(int)</c>).</summary>
    /// <param name="orgId">the organisation id.</param>
    public void SetAD_Org_ID(int orgId) => OrgId = orgId;

    /// <summary>
    /// Selects the source record in the tables when the form was opened from it (Java <c>setDefaultRecord</c>).
    /// </summary>
    /// <param name="payment">the payment table.</param>
    /// <param name="invoice">the invoice table.</param>
    public void SetDefaultRecord(IMiniTable payment, IMiniTable invoice)
    {
        if (!IsFromParent())
        {
            return;
        }

        //
        if (m_poFrom!.Get_Table_ID() == I_C_Payment.Table_ID)
        {
            for (var row = 0; row < payment.GetRowCount(); row++)
            {
                var paymentId = payment.GetRowKey(row);
                if (paymentId == m_poFrom.GetID())
                {
                    payment.SetRowChecked(row, true);
                }
            }
        }
        else if (m_poFrom.Get_Table_ID() == I_C_Invoice.Table_ID)
        {
            for (var row = 0; row < invoice.GetRowCount(); row++)
            {
                var invoiceId = invoice.GetRowKey(row);
                if (invoiceId == m_poFrom.GetID())
                {
                    invoice.SetRowChecked(row, true);
                }
            }
        }
    }

    /// <summary>
    /// Refreshes the partner's allocation flags in the background, once per partner (Java <c>checkBPartner</c>).
    /// </summary>
    public void CheckBPartner()
    {
        log.Config("BPartner=" + BPartnerId + ", Cur=" + CurrencyId);

        //  Need to have both values
        if (BPartnerId == 0 || CurrencyId == 0)
        {
            return;
        }

        //	Async BPartner Test
        if (!m_bpartnerCheck.Contains(BPartnerId))
        {
            _ = Task.Run(() =>
            {
                MPayment.SetIsAllocated(Env.GetCtx(), BPartnerId, null);
                MInvoice.setIsPaid(Env.GetCtx(), BPartnerId, null);
            });
            m_bpartnerCheck.Add(BPartnerId);
        }
    }

    /// <summary>
    /// Loads the partner's unallocated payments (Java <c>getPaymentData</c>).
    /// </summary>
    /// <param name="isMultiCurrency">whether the transaction currency differs from the allocation currency.</param>
    /// <param name="date">the allocation date (a <see cref="DateTime"/>).</param>
    /// <param name="paymentTable">the payment table (unused by the Java body).</param>
    /// <returns>the rows: id, transaction date, AR/AP, organisation, document no, description, (currency, amount,)
    /// converted amount, available, applied.</returns>
    public List<List<object?>> GetPaymentData(bool isMultiCurrency, object? date, IMiniTable paymentTable)
    {
        _ = paymentTable;
        /********************************
         *  Load unallocated Payments
         *      1-TrxDate, 2-DocumentNo, (3-Currency, 4-PayAmt,)
         *      5-ConvAmt, 6-ConvOpen, 7-Allocated
         */
        var data = new List<List<object?>>();
        var sql = new StringBuilder("SELECT p.DateTrx,p.DocumentNo,p.C_Payment_ID,"  //  1..3
            + "c.ISO_Code,p.PayAmt,"                            //  4..5
            + "currencyConvert(p.PayAmt,p.C_Currency_ID,?,?,p.C_ConversionType_ID,p.AD_Client_ID,p.AD_Org_ID) AS ConvertedAmt,"//  6   #1, #2
            + "currencyConvert(paymentAvailable(C_Payment_ID),p.C_Currency_ID,?,?,p.C_ConversionType_ID,p.AD_Client_ID,p.AD_Org_ID) AS AvailableAmt,"  //  7   #3, #4
            + "p.MultiplierAP, p.IsReceipt, p.AD_Org_ID, p.Description " // 8..11
            + "FROM C_Payment_v p"      //	Corrected for AP/AR
            + " INNER JOIN C_Currency c ON (p.C_Currency_ID=c.C_Currency_ID) "
            + "WHERE p.IsAllocated='N' AND p.Processed='Y'"
            + " AND p.C_Charge_ID IS NULL"      //	Prepayments OK
            + " AND p.C_BPartner_ID=?");                    //      #5
        if (!isMultiCurrency)
        {
            sql.Append(" AND p.C_Currency_ID=?");               //      #6
        }

        if (OrgId != 0)
        {
            sql.Append(" AND p.AD_Org_ID=" + OrgId);
        }

        if (Apar is not null
            && !string.Equals(Apar, APAR_A, StringComparison.Ordinal))
        {
            sql.Append(" AND p.IsReceipt= '" + (string.Equals(Apar, APAR_R, StringComparison.Ordinal) ? "Y" : "N") + "'");
        }

        sql.Append(" ORDER BY p.DateTrx,p.DocumentNo");

        // role security
        var sqlAccess = new StringBuilder(MRole.GetDefault(Env.GetCtx(), false)
            .AddAccessSQL(sql.ToString(), "p", MRole.SQL_FULLYQUALIFIED, MRole.SQL_RO));

        log.Fine("PaySQL=" + sqlAccess);

        var timeStamp = date as DateTime? ?? (date is DateTime value ? value : (DateTime?)null);
        var parameters = new List<object?>
        {
            CurrencyId,
            timeStamp,
            CurrencyId,
            timeStamp,
            BPartnerId,
        };
        if (!isMultiCurrency)
        {
            parameters.Add(CurrencyId);
        }

        try
        {
            using var pstmt = DB.PrepareStatement(sqlAccess.ToString(), parameters);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var line = new List<object?>
                {
                    new IDColumn(JdbcRead.GetInt(rs, "C_Payment_ID")),                      //  0-C_Payment_ID
                    JdbcRead.GetTimestamp(rs, rs.GetOrdinal("DateTrx")),                    //  1-TrxDate
                };
                if (string.Equals(JdbcRead.GetString(rs, "IsReceipt"), "Y", StringComparison.Ordinal))  //  Ar/Ap
                {
                    line.Add("AR");
                }
                else
                {
                    line.Add("AP");
                }

                var orgId = JdbcRead.GetInt(rs, "AD_Org_ID");               // 10 AD_Org_ID
                if (orgId == 0)
                {
                    line.Add("*");
                }
                else
                {
                    line.Add(MOrg.Get(Env.GetCtx(), orgId).Name);
                }

                var pp = new KeyNamePair(JdbcRead.GetInt(rs, "C_Payment_ID"), JdbcRead.GetString(rs, "DocumentNo"));
                line.Add(pp);                                           //  4-DocumentNo
                line.Add(JdbcRead.GetString(rs, "Description"));        //  5-Description
                //
                if (isMultiCurrency)
                {
                    line.Add(JdbcRead.GetString(rs, "ISO_Code"));                                  //  6-Currency
                    line.Add(JdbcRead.GetDecimal(rs, rs.GetOrdinal("PayAmt")));                    //  7-PayAmt
                }

                line.Add(JdbcRead.GetDecimal(rs, rs.GetOrdinal("ConvertedAmt")));       //  6/8-ConvertedAmt
                var available = JdbcRead.GetDecimal(rs, rs.GetOrdinal("AvailableAmt"));
                if (available is null || available.Value == 0m) //	nothing available
                {
                    continue;
                }

                line.Add(available);                    //  7/9-ConvOpen/Available
                line.Add(0m);                           //  8/10-PaymentAmt
                //
                data.Add(line);
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sqlAccess.ToString(), e);
        }

        return data;
    }

    /// <summary>
    /// Headers of the payment table (Java <c>getPaymentColumnNames</c>).
    /// </summary>
    /// <param name="isMultiCurrency">whether the currency and original amount columns are shown.</param>
    /// <returns>the headers.</returns>
    public List<string> GetPaymentColumnNames(bool isMultiCurrency)
    {
        //  Header Info
        var columnNames = new List<string>
        {
            Msg.GetMsg(Env.GetCtx(), "Select"),
            Msg.Translate(Env.GetCtx(), "Date"),
            Msg.GetElement(Env.GetCtx(), "APAR"),
            Msg.GetElement(Env.GetCtx(), "AD_Org_ID"),
            Compiere.Util.Util.CleanAmp(Msg.Translate(Env.GetCtx(), "DocumentNo")) ?? string.Empty,
            Msg.GetElement(Env.GetCtx(), "Description"),
        };
        if (isMultiCurrency)
        {
            columnNames.Add(Msg.GetMsg(Env.GetCtx(), "TrxCurrency"));
            columnNames.Add(Msg.Translate(Env.GetCtx(), "Amount"));
        }

        columnNames.Add(Msg.GetMsg(Env.GetCtx(), "ConvertedAmount"));
        columnNames.Add(Msg.GetMsg(Env.GetCtx(), "OpenAmt"));
        columnNames.Add(Msg.GetMsg(Env.GetCtx(), "AppliedAmt"));
        return columnNames;
    }

    /// <summary>
    /// Configures the payment table's columns (Java <c>setPaymentColumnClass</c>).
    /// </summary>
    /// <param name="paymentTable">the payment table.</param>
    /// <param name="isMultiCurrency">whether the currency and original amount columns are shown.</param>
    public void SetPaymentColumnClass(IMiniTable paymentTable, bool isMultiCurrency)
    {
        var names = GetPaymentColumnNames(isMultiCurrency);
        var i = 0;
        paymentTable.SetKeyColumnIndex(i);
        paymentTable.SetColumnClass(i, typeof(IDColumn), true, names[i++]);         //  0-Selection
        paymentTable.SetColumnClass(i, typeof(DateTime), true, names[i++]);         //  1-TrxDate
        paymentTable.SetColumnClass(i, typeof(string), true, names[i++]);           //  Ar/Ap
        paymentTable.SetColumnClass(i, typeof(string), true, names[i++]);           //  Org
        paymentTable.SetColumnClass(i, typeof(string), true, names[i++]);           //  2-Value
        paymentTable.SetColumnClass(i, typeof(string), true, names[i++]);           //  3-Description
        if (isMultiCurrency)
        {
            paymentTable.SetColumnClass(i, typeof(string), true, names[i++]);       //  4-Currency
            paymentTable.SetColumnClass(i, typeof(decimal), true, names[i++]);      //  5-PayAmt
        }

        paymentTable.SetColumnClass(i, typeof(decimal), true, names[i++]);          //  6-ConvAmt
        paymentTable.SetColumnClass(i, typeof(decimal), true, names[i++]);          //  7-ConvOpen
        paymentTable.SetColumnClass(i, typeof(decimal), false, names[i++]);         //  8-Allocated
        //
        m_paymentPaidIndex = isMultiCurrency ? 10 : 8;

        //  Table UI
        paymentTable.AutoSize();
    }

    /// <summary>
    /// Loads the partner's unpaid invoices (Java <c>getInvoiceData</c>).
    /// </summary>
    /// <param name="isMultiCurrency">whether the transaction currency differs from the allocation currency.</param>
    /// <param name="date">the allocation date (a <see cref="DateTime"/>).</param>
    /// <param name="invoiceTable">the invoice table (unused by the Java body).</param>
    /// <returns>the rows: id, invoice date, AR/AP, organisation, document no, description, (currency, original amount,)
    /// converted amount, open, discount, write-off, applied, over/under.</returns>
    public List<List<object?>> GetInvoiceData(bool isMultiCurrency, object? date, IMiniTable invoiceTable)
    {
        _ = invoiceTable;
        /********************************
         *  Load unpaid Invoices
         *      1-TrxDate, 2-Value, (3-Currency, 4-InvAmt,)
         *      5-ConvAmt, 6-ConvOpen, 7-ConvDisc, 8-WriteOff, 9-Applied
         */
        var data = new List<List<object?>>();
        var sql = new StringBuilder("SELECT i.DateInvoiced,i.DocumentNo, i.Description, i.C_Invoice_ID," //  1..3
            + "c.ISO_Code, (i.GrandTotal*i.MultiplierAP) AS OriginalAmt, "                            //  4..5    Orig Currency
            + "currencyConvert(i.GrandTotal*i.MultiplierAP,i.C_Currency_ID,?,?,i.C_ConversionType_ID,i.AD_Client_ID,i.AD_Org_ID) AS ConvertedAmt, " //  6   #1  Converted, #2 Date
            + "(currencyConvert(invoiceOpen(C_Invoice_ID,C_InvoicePaySchedule_ID),i.C_Currency_ID,?,?,i.C_ConversionType_ID,i.AD_Client_ID,i.AD_Org_ID)*i.MultiplierAP) AS OpenAmt, "  //  7   #3, #4  Converted Open
            + "(currencyConvert(invoiceDiscount"                               //  8       AllowedDiscount
            + "(i.C_Invoice_ID,?,C_InvoicePaySchedule_ID),i.C_Currency_ID,?,i.DateInvoiced,i.C_ConversionType_ID,i.AD_Client_ID,i.AD_Org_ID)*i.Multiplier*i.MultiplierAP) AS DiscountAmt,"               //  #5, #6
            + "i.MultiplierAP, i.IsSoTrx, i.AD_Org_ID " // 9..11
            + "FROM C_Invoice_v i"      //  corrected for CM/Split
            + " INNER JOIN C_Currency c ON (i.C_Currency_ID=c.C_Currency_ID) "
            + "WHERE i.IsPaid='N' AND i.Processed='Y'"
            + " AND i.C_BPartner_ID=?");                                            //  #7
        if (!isMultiCurrency)
        {
            sql.Append(" AND i.C_Currency_ID=?");                                   //  #8
        }

        if (OrgId != 0)
        {
            sql.Append(" AND i.AD_Org_ID=" + OrgId);
        }

        if (Apar is not null
            && !string.Equals(Apar, APAR_A, StringComparison.Ordinal))
        {
            sql.Append(" AND i.IsSoTrx='" + (string.Equals(Apar, APAR_R, StringComparison.Ordinal) ? "Y" : "N") + "'");
        }

        sql.Append(" ORDER BY i.DateInvoiced, i.DocumentNo");
        log.Fine("InvSQL=" + sql);

        // role security
        var sqlAccess = new StringBuilder(MRole.GetDefault(Env.GetCtx(), false)
            .AddAccessSQL(sql.ToString(), "i", MRole.SQL_FULLYQUALIFIED, MRole.SQL_RO));

        var timeStamp = date as DateTime? ?? (date is DateTime value ? value : (DateTime?)null);
        var parameters = new List<object?>
        {
            CurrencyId,
            timeStamp,
            CurrencyId,
            timeStamp,
            timeStamp,
            CurrencyId,
            BPartnerId,
        };
        if (!isMultiCurrency)
        {
            parameters.Add(CurrencyId);
        }

        try
        {
            using var pstmt = DB.PrepareStatement(sqlAccess.ToString(), parameters);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var line = new List<object?>
                {
                    new IDColumn(JdbcRead.GetInt(rs, "C_Invoice_ID")),                       //  0-C_Invoice_ID
                    JdbcRead.GetTimestamp(rs, rs.GetOrdinal("DateInvoiced")),                //  1-TrxDate
                };
                if (string.Equals(JdbcRead.GetString(rs, "IsSoTrx"), "Y", StringComparison.Ordinal))  //  Ar/Ap
                {
                    line.Add("AR");
                }
                else
                {
                    line.Add("AP");
                }

                var orgId = JdbcRead.GetInt(rs, "AD_Org_ID");           // 1-AD_Org_ID
                if (orgId == 0)
                {
                    line.Add("*");
                }
                else
                {
                    line.Add(MOrg.Get(Env.GetCtx(), orgId).Name);
                }

                var pp = new KeyNamePair(JdbcRead.GetInt(rs, "C_Invoice_ID"), JdbcRead.GetString(rs, "DocumentNo"));
                line.Add(pp);                                   //  2-Value
                line.Add(JdbcRead.GetString(rs, "Description"));    //	3-Description
                if (isMultiCurrency)
                {
                    line.Add(JdbcRead.GetString(rs, "ISO_Code"));                              //  4-Currency
                    line.Add(JdbcRead.GetDecimal(rs, rs.GetOrdinal("OriginalAmt")));            //  5-Orig Amount
                }

                line.Add(JdbcRead.GetDecimal(rs, rs.GetOrdinal("ConvertedAmt")));     //  4/6-ConvAmt
                var open = JdbcRead.GetDecimal(rs, rs.GetOrdinal("OpenAmt")) ?? 0m;    //	no conversion rate
                line.Add(open);                                     //  5/7-ConvOpen
                var discount = JdbcRead.GetDecimal(rs, rs.GetOrdinal("DiscountAmt")) ?? 0m;    //	no conversion rate
                line.Add(discount);                                 //  6/8-ConvAllowedDisc
                line.Add(0m);                                       //  7/9-WriteOff
                line.Add(0m);                                       //  8/10-Applied
                line.Add(open);                                     //  9/11-OverUnder

                //	Add when open <> 0 (i.e. not if no conversion rate)
                if (open != 0m)
                {
                    data.Add(line);
                }
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sqlAccess.ToString(), e);
        }

        return data;
    }

    /// <summary>
    /// Headers of the invoice table (Java <c>getInvoiceColumnNames</c>).
    /// </summary>
    /// <param name="isMultiCurrency">whether the currency and original amount columns are shown.</param>
    /// <returns>the headers.</returns>
    public List<string> GetInvoiceColumnNames(bool isMultiCurrency)
    {
        //  Header Info
        var columnNames = new List<string>
        {
            Msg.GetMsg(Env.GetCtx(), "Select"),
            Msg.Translate(Env.GetCtx(), "Date"),
            Msg.GetElement(Env.GetCtx(), "APAR"),
            Msg.GetElement(Env.GetCtx(), "AD_Org_ID"),
            Compiere.Util.Util.CleanAmp(Msg.Translate(Env.GetCtx(), "DocumentNo")) ?? string.Empty,
            Msg.GetElement(Env.GetCtx(), "Description"),
        };
        if (isMultiCurrency)
        {
            columnNames.Add(Msg.GetMsg(Env.GetCtx(), "TrxCurrency"));
            columnNames.Add(Msg.Translate(Env.GetCtx(), "Amount"));
        }

        columnNames.Add(Msg.GetMsg(Env.GetCtx(), "ConvertedAmount"));
        columnNames.Add(Msg.GetMsg(Env.GetCtx(), "OpenAmt"));
        columnNames.Add(Msg.GetMsg(Env.GetCtx(), "Discount"));
        columnNames.Add(Msg.GetMsg(Env.GetCtx(), "WriteOff"));
        columnNames.Add(Msg.GetMsg(Env.GetCtx(), "AppliedAmt"));
        columnNames.Add(Msg.GetMsg(Env.GetCtx(), "OverUnderAmt"));
        return columnNames;
    }

    /// <summary>
    /// Configures the invoice table's columns (Java <c>setInvoiceColumnClass</c>).
    /// </summary>
    /// <param name="invoiceTable">the invoice table.</param>
    /// <param name="isMultiCurrency">whether the currency and original amount columns are shown.</param>
    public void SetInvoiceColumnClass(IMiniTable invoiceTable, bool isMultiCurrency)
    {
        var names = GetInvoiceColumnNames(isMultiCurrency);
        var i = 0;
        invoiceTable.SetKeyColumnIndex(i);
        invoiceTable.SetColumnClass(i, typeof(IDColumn), true, names[i++]);         //  0-C_Invoice_ID
        invoiceTable.SetColumnClass(i, typeof(DateTime), true, names[i++]);         //  1-TrxDate
        invoiceTable.SetColumnClass(i, typeof(string), true, names[i++]);           //  Ar/Ap
        invoiceTable.SetColumnClass(i, typeof(string), true, names[i++]);           //  Org
        invoiceTable.SetColumnClass(i, typeof(string), true, names[i++]);           //  2-Value
        invoiceTable.SetColumnClass(i, typeof(string), true, names[i++]);           //  3-Description
        if (isMultiCurrency)
        {
            invoiceTable.SetColumnClass(i, typeof(string), true, names[i++]);       //  4-Currency
            invoiceTable.SetColumnClass(i, typeof(decimal), true, names[i++]);      //  5-Amt
        }

        invoiceTable.SetColumnClass(i, typeof(decimal), true, names[i++]);          //  6-ConvAmt
        invoiceTable.SetColumnClass(i, typeof(decimal), true, names[i++]);          //  7-ConvAmt Open
        invoiceTable.SetColumnClass(i, typeof(decimal), false, names[i++]);         //  8-Conv Discount
        invoiceTable.SetColumnClass(i, typeof(decimal), false, names[i++]);         //  9-Conv WriteOff
        invoiceTable.SetColumnClass(i, typeof(decimal), false, names[i++]);         //  10-Conv Applied
        invoiceTable.SetColumnClass(i, typeof(decimal), true, names[i++]);          //  11-Conv OverUnder

        //  Table UI
        invoiceTable.AutoSize();
    }

    /// <summary>
    /// Shifts the column indexes when the multi-currency layout is used (Java <c>changeIndexForTables</c>).
    /// </summary>
    /// <param name="isMultiCurrency">whether the currency and original amount columns are shown.</param>
    public void ChangeIndexForTables(bool isMultiCurrency)
    {
        m_paymentOpenIndex = isMultiCurrency ? 9 : 7;
        m_invoiceOpenIndex = isMultiCurrency ? 9 : 7;
        m_invoiceDiscountIndex = isMultiCurrency ? 10 : 8;
        m_invoiceWriteOffIndex = isMultiCurrency ? 11 : 9;
        m_invoiceAppliedIndex = isMultiCurrency ? 12 : 10;
        m_invoiceOverUnderIndex = isMultiCurrency ? 13 : 11;
    }   //  loadBPartner

    /// <summary>
    /// Recomputes the amounts of one row after it was selected or edited (Java <c>writeOff</c>).
    /// </summary>
    /// <param name="row">the row.</param>
    /// <param name="col">the view column that changed (0 is the selection column).</param>
    /// <param name="isInvoice">whether the row belongs to the invoice table.</param>
    /// <param name="payment">the payment table.</param>
    /// <param name="invoice">the invoice table.</param>
    /// <param name="isAutoWriteOff">whether the remaining difference is written off automatically.</param>
    /// <returns>a message code (for example <c>AllocationWriteOffWarn</c>) or an empty string.</returns>
    public string WriteOff(int row, int col, bool isInvoice, IMiniTable payment, IMiniTable invoice,
        bool isAutoWriteOff)
    {
        var msg = string.Empty;
        /**
         *  Setting defaults
         */
        if (m_calculating)  //  Avoid recursive calls
        {
            return msg;
        }

        m_calculating = true;

        log.Config("Row=" + row
            + ", Col=" + col + ", InvoiceTable=" + isInvoice);

        //  Payments
        if (!isInvoice)
        {
            var open = ToDecimal(GetValueAt(payment, row, payment.ConvertColumnIndexToView(m_paymentOpenIndex)));
            var applied = ToDecimal(GetValueAt(payment, row, payment.ConvertColumnIndexToView(m_paymentPaidIndex)));

            if (col == 0)
            {
                // selection of payment row
                if (payment.IsRowChecked(row))
                {
                    applied = open;   //  Open Amount
                    if (Math.Abs(TotalDiff) < Math.Abs(applied)              // where less is available to allocate than open
                        && Math.Sign(TotalDiff) == -Math.Sign(applied))     // and the available amount has the opposite sign
                    {
                        applied = -TotalDiff;                               // reduce the amount applied to what's available
                    }
                }
                else    //  de-selected
                {
                    applied = 0m;
                }
            }

            if (col == payment.ConvertColumnIndexToView(m_paymentPaidIndex))
            {
                if (Math.Sign(applied) == -Math.Sign(open))
                {
                    applied = -applied;
                }

                if (Math.Abs(open) < Math.Abs(applied))
                {
                    applied = open;
                }
            }

            payment.SetValueAt(applied, row, payment.ConvertColumnIndexToView(m_paymentPaidIndex));
        }

        //  Invoice
        else
        {
            var selected = invoice.IsRowChecked(row);
            var open = ToDecimal(GetValueAt(invoice, row, invoice.ConvertColumnIndexToView(m_invoiceOpenIndex)));
            var discount = ToDecimal(GetValueAt(invoice, row, invoice.ConvertColumnIndexToView(m_invoiceDiscountIndex)));
            var applied = ToDecimal(GetValueAt(invoice, row, invoice.ConvertColumnIndexToView(m_invoiceAppliedIndex)));
            var writeOff = ToDecimal(GetValueAt(invoice, row, invoice.ConvertColumnIndexToView(m_invoiceWriteOffIndex)));
            var overUnder = ToDecimal(GetValueAt(invoice, row, invoice.ConvertColumnIndexToView(m_invoiceOverUnderIndex)));
            var openSign = Math.Sign(open);

            if (col == 0)  //selection
            {
                //  selected - set applied amount
                if (selected)
                {
                    applied = open;    //  Open Amount
                    applied -= discount;
                    writeOff = 0m;  //  to be sure
                    overUnder = 0m;

                    if (Math.Abs(TotalDiff) < Math.Abs(applied)             // where less is available to allocate than open
                        && Math.Sign(TotalDiff) == Math.Sign(applied))      // and the available amount has the same sign
                    {
                        applied = TotalDiff;                                // reduce the amount applied to what's available
                    }

                    if (isAutoWriteOff)
                    {
                        writeOff = open - (applied + discount);
                    }
                    else
                    {
                        overUnder = open - (applied + discount);
                    }
                }
                else    //  de-selected
                {
                    writeOff = 0m;
                    applied = 0m;
                    overUnder = 0m;
                }
            }

            // check entered values are sensible and possibly auto write-off
            if (selected && col != 0)
            {
                // values should have same sign as open except possibly over/under
                if (Math.Sign(discount) == -openSign)
                {
                    discount = -discount;
                }

                if (Math.Sign(writeOff) == -openSign)
                {
                    writeOff = -writeOff;
                }

                if (Math.Sign(applied) == -openSign)
                {
                    applied = -applied;
                }

                // discount and write-off must be less than open amount
                if (Math.Abs(discount) > Math.Abs(open))
                {
                    discount = open;
                }

                if (Math.Abs(writeOff) > Math.Abs(open))
                {
                    writeOff = open;
                }

                /*
                 * Two rules to maintain:
                 *
                 * 1) |writeOff + discount| < |open|
                 * 2) discount + writeOff + overUnder + applied = 0
                 *
                 *   As only one column is edited at a time and the initial position was one of compliance
                 *   with the rules, we only need to redistribute the increase/decrease in the edited column to
                 *   the others.
                */
                var newTotal = discount + writeOff + applied + overUnder;  // all have same sign
                var difference = newTotal - open;

                // rule 2
                var diffWOD = writeOff + discount - open;

                if (Math.Sign(diffWOD) == Math.Sign(open))  // writeOff and discount are too large
                {
                    if (col == invoice.ConvertColumnIndexToView(m_invoiceDiscountIndex))       // then edit writeoff
                    {
                        writeOff -= diffWOD;
                    }
                    else                            // col = i_writeoff
                    {
                        discount -= diffWOD;
                    }

                    difference -= diffWOD;
                }

                // rule 1
                if (col == invoice.ConvertColumnIndexToView(m_invoiceAppliedIndex))
                {
                    overUnder -= difference;
                }
                else
                {
                    applied -= difference;
                }
            }

            //	Warning if write Off > 30%
            if (isAutoWriteOff && open != 0m && (double)writeOff / (double)open > .30)
            {
                msg = "AllocationWriteOffWarn";
            }

            invoice.SetValueAt(discount, row, invoice.ConvertColumnIndexToView(m_invoiceDiscountIndex));
            invoice.SetValueAt(applied, row, invoice.ConvertColumnIndexToView(m_invoiceAppliedIndex));
            invoice.SetValueAt(writeOff, row, invoice.ConvertColumnIndexToView(m_invoiceWriteOffIndex));
            invoice.SetValueAt(overUnder, row, invoice.ConvertColumnIndexToView(m_invoiceOverUnderIndex));

            //invoice.repaint(); //  update r/o
        }

        m_calculating = false;

        return msg;
    }

    /// <summary>
    /// Sums the applied payments and returns the status text (Java <c>calculatePayment</c>).
    /// </summary>
    /// <param name="payment">the payment table.</param>
    /// <param name="isMultiCurrency">whether the converted amounts depend on the date (they do not then).</param>
    /// <returns>the number of selected payments, the sum label and the formatted total.</returns>
    public string CalculatePayment(IMiniTable payment, bool isMultiCurrency)
    {
        log.Config(string.Empty);

        //  Payment
        TotalPay = 0m;
        var rows = payment.GetRowCount();
        m_noPayments = 0;
        for (var i = 0; i < rows; i++)
        {
            if (payment.IsRowChecked(i))
            {
                var ts = ToTimestamp(GetValueAt(payment, i, payment.ConvertColumnIndexToView(1)));
                if (!isMultiCurrency)  // the converted amounts are only valid for the selected date
                {
                    AllocDate = TimeUtil.Max(AllocDate, ts);
                }

                var bd = ToDecimal(GetValueAt(payment, i, payment.ConvertColumnIndexToView(m_paymentPaidIndex)));
                TotalPay += bd;  //  Applied Pay
                m_noPayments++;
                log.Fine("Payment_" + i + " = " + bd + " - Total=" + TotalPay);
            }
        }

        return m_noPayments.ToString(CultureInfo.InvariantCulture) + " - "
            + Msg.GetMsg(Env.GetCtx(), "Sum") + "  " + Format.Format(TotalPay) + " ";
    }

    /// <summary>
    /// Sums the applied invoices and returns the status text (Java <c>calculateInvoice</c>).
    /// </summary>
    /// <param name="invoice">the invoice table.</param>
    /// <param name="isMultiCurrency">whether the converted amounts depend on the date (they do not then).</param>
    /// <returns>the number of selected invoices, the sum label and the formatted total.</returns>
    public string CalculateInvoice(IMiniTable invoice, bool isMultiCurrency)
    {
        //  Invoices
        TotalInv = 0m;
        var rows = invoice.GetRowCount();
        m_noInvoices = 0;

        for (var i = 0; i < rows; i++)
        {
            if (invoice.IsRowChecked(i))
            {
                var ts = ToTimestamp(GetValueAt(invoice, i, invoice.ConvertColumnIndexToView(1)));
                if (!isMultiCurrency)  // converted amounts only valid for selected date
                {
                    AllocDate = TimeUtil.Max(AllocDate, ts);
                }

                var bd = ToDecimal(GetValueAt(invoice, i, invoice.ConvertColumnIndexToView(m_invoiceAppliedIndex)));
                TotalInv += bd;  //  Applied Inv
                m_noInvoices++;
                log.Fine("Invoice_" + i + " = " + bd + " - Total=" + TotalPay);
            }
        }

        return m_noInvoices.ToString(CultureInfo.InvariantCulture) + " - "
            + Msg.GetMsg(Env.GetCtx(), "Sum") + "  " + Format.Format(TotalInv) + " ";
    }

    /**************************************************************************
     *  Save Data
     */

    /// <summary>
    /// Reads an integer window-context value — the ported <see cref="Env"/> declares only
    /// <see cref="Env.GetContextAsInt(IDictionary{string,object?},string?)"/>, so Java's
    /// <c>Env.getContextAsInt(ctx, windowNo, name)</c> is reproduced by reading the window context value and parsing it
    /// (the same local substitute other ported callouts use).
    /// </summary>
    /// <param name="windowNo">the window number.</param>
    /// <param name="name">the context key.</param>
    /// <returns>the value, or <c>0</c> when it is absent or not a number.</returns>
    private static int GetWindowContextAsInt(int windowNo, string name)
    {
        var text = Env.GetContext(Env.GetCtx(), windowNo, name);
        if (text.Length == 0)
        {
            return 0;
        }

        try
        {
            return int.Parse(text, CultureInfo.InvariantCulture);
        }
        catch (FormatException e)
        {
            log.Log(LogLevel.Severe, "(" + name + ") = " + text, e);
            return 0;
        }
    }

    /// <summary>
    /// Creates and completes the allocation from the selected rows (Java <c>saveData</c>).
    /// </summary>
    /// <param name="windowNo">the window number used to read the context.</param>
    /// <param name="date">the allocation date (a <see cref="DateTime"/>).</param>
    /// <param name="payment">the payment table.</param>
    /// <param name="invoice">the invoice table.</param>
    /// <param name="trxName">the transaction name, or <see langword="null"/>.</param>
    /// <returns>the completion message, or an empty string when nothing is selected.</returns>
    /// <exception cref="AdempiereException">when the organisation is not set or the allocation cannot be completed.</exception>
    public string SaveData(int windowNo, object? date, IMiniTable payment, IMiniTable invoice, string? trxName)
    {
        if (m_noInvoices + m_noPayments == 0)
        {
            return string.Empty;
        }

        //  fixed fields
        var adClientId = GetWindowContextAsInt(windowNo, "AD_Client_ID");
        var orgId = OrgWriteId;
        if (orgId == 0)
        {
            orgId = GetWindowContextAsInt(windowNo, "AD_Org_ID");
        }

        var orderId = 0;
        var cashLineId = 0;
        var dateTrx = ToDateTime(date);
        //
        if (orgId == 0)
        {
            throw new AdempiereException("@Org0NotAllowed@");
        }

        //
        log.Config("Client=" + adClientId + ", Org=" + orgId
            + ", BPartner=" + BPartnerId + ", Date=" + dateTrx);

        //  Payment - Loop and add them to paymentList/amountList
        var pRows = payment.GetRowCount();
        var amountList = new List<decimal>(pRows);
        var paymentAppliedAmt = 0m;

        var paymentList = payment.GetSelectedKeys() ?? [];

        // Sum up the payment and applied amounts.
        for (var i = 0; i < pRows; i++)
        {
            if (payment.IsRowChecked(i))
            {
                var paymentAmt = ToDecimal(GetValueAt(payment, i, m_paymentPaidIndex));  //  Applied Payment
                amountList.Add(paymentAmt);
                //
                paymentAppliedAmt += paymentAmt;
                //
                log.Fine("C_Payment_ID=" + payment.GetRowKey(i)
                    + " - PaymentAmt=" + paymentAmt);
            }
        }

        log.Config("Number of Payments=" + paymentList.Count + " - Total=" + paymentAppliedAmt);

        //  Invoices - Loop and generate allocations
        var iRows = invoice.GetRowCount();

        //	Create Allocation
        var alloc = new MAllocationHdr(Env.GetCtx(), true,    //	manual
            dateTrx, CurrencyId, Env.GetContext(Env.GetCtx(), "#AD_User_Name"), trxName);
        alloc.Set_ValueOfColumn(MAllocationHdr.COLUMNNAME_AD_Org_ID, orgId);
        //	Set Description
        if (!Compiere.Util.Util.IsEmpty(Description))
        {
            alloc.Description = Description;
        }

        alloc.SaveEx();

        //	For all invoices
        var unmatchedApplied = 0m;
        for (var i = 0; i < iRows; i++)
        {
            //  Invoice line is selected
            if (invoice.IsRowChecked(i))
            {
                //  Invoice variables
                var cInvoiceId = (GetValueAt(invoice, i, invoice.GetKeyColumnIndex()) as IDColumn)
                    ?.GetRecord_ID() ?? 0;
                var appliedAmt = ToDecimal(GetValueAt(invoice, i, m_invoiceAppliedIndex));

                //  semi-fixed fields (reset after first invoice)
                var discountAmt = ToDecimal(GetValueAt(invoice, i, m_invoiceDiscountIndex));
                var writeOffAmt = ToDecimal(GetValueAt(invoice, i, m_invoiceWriteOffIndex));

                //	OverUnderAmt needs to be in Allocation Currency
                var overUnderAmt = ToDecimal(GetValueAt(invoice, i, m_invoiceOpenIndex))
                    - appliedAmt - discountAmt - writeOffAmt;

                log.Config("Invoice #" + i + " - AppliedAmt=" + appliedAmt);

                //  loop through all payments until invoice applied
                for (var j = 0; j < paymentList.Count && appliedAmt != 0m; j++)
                {
                    var paymentId = paymentList[j];
                    var paymentAmt = amountList[j];
                    if (Math.Sign(paymentAmt) == Math.Sign(appliedAmt))  // only match same sign (otherwise appliedAmt increases)
                    {                                                   // and not zero (appliedAmt was checked earlier)
                        log.Config(".. with payment #" + j + ", Amt=" + paymentAmt);

                        var amount = appliedAmt;
                        if (Math.Abs(amount) > Math.Abs(paymentAmt))  // if there's more open on the invoice
                        {
                            amount = paymentAmt;                        // than left in the payment
                        }

                        //	Allocation Line
                        var aLine = new MAllocationLine(alloc, amount,
                            discountAmt, writeOffAmt, overUnderAmt);
                        aLine.SetDocInfo(BPartnerId, orderId, cInvoiceId);
                        aLine.SetPaymentInfo(paymentId, cashLineId);
                        aLine.SaveEx();

                        //  Apply Discounts and WriteOff only first time
                        discountAmt = 0m;
                        writeOffAmt = 0m;

                        //  subtract amount from Payment/Invoice
                        appliedAmt -= amount;
                        paymentAmt -= amount;
                        log.Fine("Allocation Amount=" + amount + " - Remaining  Applied=" + appliedAmt + ", Payment=" + paymentAmt);
                        amountList[j] = paymentAmt;  //  update
                    }   //	for all applied amounts
                }   //	loop through payments for invoice

                if (appliedAmt == 0m && discountAmt == 0m && writeOffAmt == 0m)
                {
                    continue;
                }
                else
                {           // remainder will need to match against other invoices
                    var cPaymentId = 0;

                    //	Allocation Line
                    var aLine = new MAllocationLine(alloc, appliedAmt,
                        discountAmt, writeOffAmt, overUnderAmt);
                    aLine.SetDocInfo(BPartnerId, orderId, cInvoiceId);
                    aLine.SetPaymentInfo(cPaymentId, cashLineId);
                    aLine.SaveEx();
                    log.Fine("Allocation Amount=" + appliedAmt);
                    unmatchedApplied += appliedAmt;
                }
            }   //  invoice selected
        }   //  invoice loop

        // check for unapplied payment amounts (eg from payment reversals)
        for (var i = 0; i < paymentList.Count; i++)
        {
            var payAmt = amountList[i];
            if (payAmt == 0m)
            {
                continue;
            }

            var paymentId = paymentList[i];
            log.Fine("Payment=" + paymentId
                + ", Amount=" + payAmt);

            //	Allocation Line
            var aLine = new MAllocationLine(alloc, payAmt,
                0m, 0m, 0m);
            aLine.SetDocInfo(BPartnerId, 0, 0);
            aLine.SetPaymentInfo(paymentId, 0);
            aLine.SaveEx();
            unmatchedApplied -= payAmt;
        }

        // check for charge amount
        if (ChargeId > 0 && unmatchedApplied != 0m)
        {
            var chargeAmt = TotalDiff;

            //	Allocation Line
            var aLine = new MAllocationLine(alloc, -chargeAmt,
                0m, 0m, 0m);
            aLine.Set_CustomColumn("C_Charge_ID", ChargeId);
            aLine.SetC_BPartner_ID(BPartnerId);
            aLine.SaveEx(trxName);
            unmatchedApplied += chargeAmt;
        }

        if (unmatchedApplied != 0m)
        {
            log.Log(LogLevel.Severe, "Allocation not balanced -- out by " + unmatchedApplied);
        }

        //	Should start WF
        if (alloc.GetID() != 0)
        {
            if (!alloc.ProcessIt(DocAction.ACTION_Complete)) //@Trifon
            {
                throw new AdempiereException("@ProcessFailed@: " + alloc.GetProcessMsg()); //@Trifon
            }

            alloc.SaveEx();
        }

        //  Test/Set IsPaid for Invoice - requires that allocation is posted
        for (var i = 0; i < iRows; i++)
        {
            //  Invoice line is selected
            if (invoice.IsRowChecked(i))
            {
                //  Invoice variables
                var cInvoiceId = (GetValueAt(invoice, i, invoice.GetKeyColumnIndex()) as IDColumn)
                    ?.GetRecord_ID() ?? 0;
                var sql = "SELECT invoiceOpen(C_Invoice_ID, 0) "
                    + "FROM C_Invoice WHERE C_Invoice_ID=?";
                var open = DB.GetSQLValueBDEx(trxName, sql, cInvoiceId);
                if (open is not null && open.Value == 0m)
                {
                    sql = "UPDATE C_Invoice SET IsPaid='Y' "
                        + "WHERE C_Invoice_ID=" + cInvoiceId;
                    var no = DB.ExecuteUpdate(sql, trxName: trxName);
                    log.Config("Invoice #" + i + " is paid - updated=" + no);
                }
                else
                {
                    log.Config("Invoice #" + i + " is not paid - " + open);
                }
            }
        }

        //  Test/Set Payment is fully allocated
        for (var i = 0; i < paymentList.Count; i++)
        {
            var paymentId = paymentList[i];
            var pay = new MPayment(Env.GetCtx(), paymentId, trxName);
            if (pay.TestAllocation())
            {
                pay.SaveEx();
            }

            log.Config("Payment #" + i + (pay.IsAllocated == "Y" ? " not" : " is")
                + " fully allocated");
        }

        paymentList.Clear();
        amountList.Clear();

        //	Return
        return Msg.ParseTranslation(Env.GetCtx(), "@C_AllocationHdr_ID@ @Created@: " + alloc.GetDocumentNo());
    }   //  saveData

    /// <summary>
    /// Reads a cell of a selection table (substitute for the <c>getValueAt</c> that the ported
    /// <see cref="IMiniTable"/> does not declare).
    /// </summary>
    /// <param name="miniTable">the selection table.</param>
    /// <param name="row">the row.</param>
    /// <param name="column">the column.</param>
    /// <returns>the cell value.</returns>
    /// <exception cref="NotSupportedException">when the table is not a <see cref="MiniTable"/>.</exception>
    private static object? GetValueAt(IMiniTable miniTable, int row, int column)
    {
        if (miniTable is MiniTable table)
        {
            return table.GetValueAt(row, column);
        }

        throw new NotSupportedException(
            "IMiniTable.getValueAt is not declared by the ported IMiniTable; pass a MiniGrid.MiniTable.");
    }

    /// <summary>Converts a cell value to <see cref="decimal"/> (Java's <c>(BigDecimal)</c> cast).</summary>
    /// <param name="value">the cell value.</param>
    /// <returns>the decimal, 0 when the cell is empty.</returns>
    private static decimal ToDecimal(object? value) => value switch
    {
        decimal decimalValue => decimalValue,
        null => 0m,
        _ => Convert.ToDecimal(value, CultureInfo.InvariantCulture),
    };

    /// <summary>Converts a cell value to <see cref="DateTime"/> (Java's <c>(Timestamp)</c> cast).</summary>
    /// <param name="value">the cell value.</param>
    /// <returns>the date, or <see langword="null"/>.</returns>
    private static DateTime? ToTimestamp(object? value) => value is DateTime dateTime ? dateTime : null;

    /// <summary>Converts a parameter to <see cref="DateTime"/> (Java's <c>(Timestamp)date</c> cast).</summary>
    /// <param name="value">the parameter value.</param>
    /// <returns>the date, or <see langword="null"/>.</returns>
    private static DateTime? ToDateTime(object? value) => value is DateTime dateTime ? dateTime : null;
}
