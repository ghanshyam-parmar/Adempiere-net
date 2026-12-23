using Compiere.MiniGrid;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Model.Documents;
using Compiere.Model.Lookup;
using Compiere.Util;

namespace Compiere.Apps.Forms;

/// <summary>
/// Payment selection form (manual payment creation from AP invoices / AR credit memos): bank, business-partner and payment
/// rule data, the mini-table query, the selection totals and the creation of the <c>C_PaySelection</c> header and lines. Port
/// of <c>org.compiere.apps.form.PaySelect</c>.
/// </summary>
/// <remarks>
/// <para>Java is the non-visual half of the form; <c>VPaySelect</c> extends it and owns the Swing components. The port keeps
/// that split: the public and protected Java fields are kept with the same names and the same visibility (<c>m_WindowNo</c>,
/// <c>m_format</c>, <c>m_noSelected</c>, <c>m_sum</c>, <c>m_isLocked</c>, <c>m_ps</c>, <c>trx</c>) so the ported
/// <c>VPaySelect</c> derives from this class unchanged.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>BigDecimal</c> → <see cref="decimal"/>; <c>Timestamp</c> → <see cref="DateTime"/>?; <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>? as everywhere in the port.</item>
/// <item><c>ArrayList&lt;T&gt;</c> → <see cref="List{T}"/>.</item>
/// <item><c>PreparedStatement</c>/<c>ResultSet</c> → <see cref="DB.PrepareStatement(string,IReadOnlyList{object?},string?,int)"/>
/// with the positional parameter list plus a <see cref="System.Data.Common.DbDataReader"/> and the 0-based
/// <see cref="JdbcRead"/> accessors; <c>SQLException</c> → <see cref="Exception"/>.</item>
/// <item><c>Class&lt;?&gt;</c> column types (<c>IDColumn.class</c>, <c>KeyNamePair.class</c>, <c>Timestamp.class</c>,
/// <c>BigDecimal.class</c>, <c>Integer.class</c>, <c>String.class</c>) → <see cref="Type"/> instances of
/// <see cref="IDColumn"/>, <see cref="KeyNamePair"/>, <see cref="DateTime"/>, <see cref="decimal"/>, <see cref="int"/>,
/// <see cref="string"/>.</item>
/// <item><c>DecimalFormat.format</c> → <see cref="DecimalFormat.Format"/>; <c>DisplayType.getNumberFormat</c> →
/// <see cref="DisplayType.GetNumberFormat(int)"/>.</item>
/// <item><c>MPaySelectionLine.save(trxName)</c> → <see cref="PO.Save(string?)"/> with the same nullable transaction name;
/// <c>MPaySelection.save()</c> → <see cref="PO.Save()"/>.</item>
/// <item><c>X_C_Order.PAYMENTRULE_DirectDebit</c> is inlined as the <c>"D"</c> literal with a comment, because the ported
/// <c>X_C_Order</c> used by the caller keeps the generated constants on the interface, not on the class (same as the port's
/// other payment classes).</item>
/// <item><c>new BigDecimal(0.0)</c> → <c>0m</c>; <c>Env.getLanguage</c> → <see cref="Env.GetLanguage"/>.</item>
/// </list>
/// <para>The nested <see cref="BankInfo"/> class keeps the Java fields; the three Java package-private fields
/// (<c>C_BankAccount_ID</c>, <c>C_Currency_ID</c>, <c>Name</c>, <c>Transfers</c>) are public here because the ported
/// <c>VPaySelect</c> reads them from another namespace-visible position, as Java's package access allowed.</para>
/// </remarks>
public class PaySelect
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 2872767371244295934L;

    /// <summary>Logger (Java <c>log</c>).</summary>
    public static readonly CLogger log = CLogger.GetCLogger(typeof(PaySelect));

    /// <summary>Window number (Java <c>m_WindowNo</c>).</summary>
    public int m_WindowNo;

    /// <summary>Amount format (Java <c>m_format</c>).</summary>
    public DecimalFormat m_format = DisplayType.GetNumberFormat(DisplayType.Amount);

    /// <summary>Bank balance (Java <c>m_bankBalance</c>).</summary>
    private decimal m_bankBalance;

    /// <summary>The mini-table SQL (Java <c>m_sql</c>).</summary>
    private string? m_sql;

    /// <summary>Number of selected rows (Java <c>m_noSelected</c>).</summary>
    protected int m_noSelected;

    /// <summary>Sum of the selected amounts (Java <c>m_sum</c>).</summary>
    protected decimal m_sum;

    /// <summary>Client id (Java <c>m_AD_Client_ID</c>).</summary>
    private int m_AD_Client_ID;

    /// <summary>Whether the form is locked while a process runs (Java <c>m_isLocked</c>).</summary>
    public bool m_isLocked;

    /// <summary>The created payment selection header (Java <c>m_ps</c>).</summary>
    public MPaySelection? m_ps;

    /// <summary>The transaction of the running process (Java <c>trx</c>).</summary>
    public Trx? trx;

    /// <summary>
    /// Loads the bank accounts that have active documents (Java <c>getBankAccountData</c>).
    /// </summary>
    /// <returns>the bank account info rows.</returns>
    public List<BankInfo> GetBankAccountData()
    {
        var data = new List<BankInfo>();
        //
        m_AD_Client_ID = Env.GetAD_Client_ID(Env.GetCtx());
        //  Bank Account Info
        var sql = MRole.GetDefault().AddAccessSQL(
            "SELECT ba.C_BankAccount_ID,"                       //  1
            + "b.Name || ' ' || ba.AccountNo AS Name,"          //  2
            + "ba.C_Currency_ID, c.ISO_Code,"                   //  3..4
            + "ba.CurrentBalance "                              //  5
            + "FROM C_Bank b, C_BankAccount ba, C_Currency c "
            + "WHERE b.C_Bank_ID=ba.C_Bank_ID"
            + " AND ba.C_Currency_ID=c.C_Currency_ID AND ba.IsActive='Y' "
            + " AND EXISTS (SELECT * FROM C_BankAccountDoc d WHERE d.C_BankAccount_ID=ba.C_BankAccount_ID AND d.IsActive='Y' ) "
            + "ORDER BY 2",
            "b", MRole.SQL_FULLYQUALIFIED, MRole.SQL_RW);
        try
        {
            using var pstmt = DB.PrepareStatement(sql);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                const bool transfers = false;
                var bi = new BankInfo(JdbcRead.GetInt(rs, 1), JdbcRead.GetInt(rs, 3),
                    JdbcRead.GetString(rs, 2) ?? string.Empty, JdbcRead.GetString(rs, 4) ?? string.Empty,
                    JdbcRead.GetDecimal(rs, 5) ?? 0m, transfers);
                data.Add(bi);
            }
        }
        catch (Exception e)
        {
            log.Severe(sql + " - " + e);
        }

        return data;
    }

    /// <summary>
    /// Loads the business partners that have unpaid AP invoices or AR direct-debit invoices (Java <c>getBPartnerData</c>).
    /// </summary>
    /// <returns>the key/name pairs, with an empty entry first.</returns>
    public List<KeyNamePair> GetBPartnerData()
    {
        var data = new List<KeyNamePair>();

        //  Optional BusinessPartner with unpaid AP Invoices
        var pp = new KeyNamePair(0, string.Empty);
        data.Add(pp);

        var sql = MRole.GetDefault().AddAccessSQL(
            "SELECT bp.C_BPartner_ID, bp.Name FROM C_BPartner bp", "bp",
            MRole.SQL_FULLYQUALIFIED, MRole.SQL_RO)
            + " AND EXISTS (SELECT * FROM C_Invoice i WHERE bp.C_BPartner_ID=i.C_BPartner_ID"
            //	X_C_Order.PAYMENTRULE_DirectDebit
            + " AND (i.IsSOTrx='N' OR (i.IsSOTrx='Y' AND i.PaymentRule='D'))"
            + " AND i.IsPaid<>'Y') "
            + "ORDER BY 2";

        try
        {
            using var pstmt = DB.PrepareStatement(sql);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                pp = new KeyNamePair(JdbcRead.GetInt(rs, 1), JdbcRead.GetString(rs, 2));
                data.Add(pp);
            }
        }
        catch (Exception e)
        {
            log.Severe(sql + " - " + e);
        }

        return data;
    }

    /// <summary>
    /// Loads the AP invoice document types (Java <c>getDocTypeData</c>).
    /// </summary>
    /// <returns>the key/name pairs, with an empty entry first.</returns>
    public List<KeyNamePair> GetDocTypeData()
    {
        var data = new List<KeyNamePair>();
        string? sql = null;
        //	Document type
        try
        {
            sql = MRole.GetDefault().AddAccessSQL(
                "SELECT doc.c_doctype_id,doc.name FROM c_doctype doc WHERE doc.ad_client_id = ? AND doc.docbasetype in ('API','APC') ORDER BY 2", "doc",
                MRole.SQL_FULLYQUALIFIED, MRole.SQL_RO);

            var dt = new KeyNamePair(0, string.Empty);
            data.Add(dt);
            using var pstmt = DB.PrepareStatement(sql, [m_AD_Client_ID], null);	//	Client
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                dt = new KeyNamePair(JdbcRead.GetInt(rs, 1), JdbcRead.GetString(rs, 2));
                data.Add(dt);
            }
        }
        catch (Exception e)
        {
            log.Severe(sql + " - " + e);
        }

        return data;
    }

    /// <summary>
    /// Prepares the mini table query and layout (Java <c>prepareTable</c>).
    /// </summary>
    /// <param name="miniTable">the table to configure.</param>
    public void PrepareTable(IMiniTable miniTable)
    {
        var ctx = Env.GetCtx();
        //  release/380 Improve speed
        var numPayments =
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

        m_sql = miniTable.PrepareTable(
        [
            //  0..5
            new ColumnInfo(" ", "i.C_Invoice_ID", typeof(IDColumn), true, false, null),
            new ColumnInfo(Msg.Translate(ctx, "DueDate"), "COALESCE(ips.duedate,paymentTermDueDate(i.C_PaymentTerm_ID, i.DateInvoiced)) AS DateDue", typeof(DateTime), true, true, null),
            new ColumnInfo(Msg.Translate(ctx, "C_BPartner_ID"), "bp.Name", typeof(KeyNamePair), true, false, "i.C_BPartner_ID"),
            new ColumnInfo(Msg.Translate(ctx, "DocumentNo"), "i.DocumentNo", typeof(string)),
            new ColumnInfo(Msg.GetMsg(ctx, "Payment #"), numPayments, typeof(KeyNamePair), true, false, "i.C_InvoicePaySchedule_ID"),
            new ColumnInfo(Msg.Translate(ctx, "C_Currency_ID"), "c.ISO_Code", typeof(KeyNamePair), true, false, "i.C_Currency_ID"),
            // 6..11
            new ColumnInfo(Msg.Translate(ctx, "GrandTotal"), "i.GrandTotal", typeof(decimal)),
            new ColumnInfo(Msg.Translate(ctx, "DiscountAmt"), "paymentTermDiscount(i.GrandTotal,i.C_Currency_ID,i.C_PaymentTerm_ID,i.DateInvoiced, ?)", typeof(decimal)),
            new ColumnInfo(Msg.GetMsg(ctx, "DiscountDate"), "SysDate-paymentTermDueDays(i.C_PaymentTerm_ID,i.DateInvoiced,SysDate)", typeof(DateTime)),
            new ColumnInfo(Msg.GetMsg(ctx, "AmountDue"), "currencyConvert(invoiceOpen(i.C_Invoice_ID,i.C_InvoicePaySchedule_ID),i.C_Currency_ID, ?,?,i.C_ConversionType_ID, i.AD_Client_ID,i.AD_Org_ID)", typeof(decimal)),
            new ColumnInfo(Msg.GetMsg(ctx, "AmountPay"), "currencyConvert(invoiceOpen(i.C_Invoice_ID,i.C_InvoicePaySchedule_ID)-paymentTermDiscount(i.GrandTotal,i.C_Currency_ID,i.C_PaymentTerm_ID,i.DateInvoiced, ?),i.C_Currency_ID, ?,?,i.C_ConversionType_ID, i.AD_Client_ID,i.AD_Org_ID)", typeof(decimal)),
            new ColumnInfo(Msg.Translate(ctx, "PaySched_ID"), "i.C_InvoicePaySchedule_ID", typeof(int)),
        ],
        //	FROM
        "C_Invoice_v i"
            + " INNER JOIN C_BPartner bp ON (i.C_BPartner_ID=bp.C_BPartner_ID)"
            + " INNER JOIN C_Currency c ON (i.C_Currency_ID=c.C_Currency_ID)"
            + " INNER JOIN C_PaymentTerm p ON (i.C_PaymentTerm_ID=p.C_PaymentTerm_ID)"
            + " LEFT OUTER JOIN C_InvoicePaySchedule ips ON (i.C_InvoicePaySchedule_ID = ips.C_InvoicePaySchedule_ID)",
        //	WHERE
        "i.IsSOTrx=? AND IsPaid='N'"
            // And a payment is needed
            + " AND invoiceOpen(i.C_Invoice_ID,i.C_InvoicePaySchedule_ID)-paymentTermDiscount(i.GrandTotal,i.C_Currency_ID,i.C_PaymentTerm_ID,i.DateInvoiced, ?) != 0.0"
            //	Different Payment Selection
            //  BR3450248 - Partially paid invoice does not appear in payment selection
            + " AND NOT EXISTS (SELECT * FROM C_PaySelectionLine psl"
            + " INNER JOIN C_PaySelectionCheck psc ON (psl.C_PaySelectionCheck_ID=psc.C_PaySelectionCheck_ID)"
            + " LEFT OUTER JOIN C_Payment pmt ON (pmt.C_Payment_ID=psc.C_Payment_ID)"
            + " WHERE i.C_Invoice_ID=psl.C_Invoice_ID AND (i.C_InvoicePaySchedule_ID IS NULL OR i.C_InvoicePaySchedule_ID=0)"
            + " AND psl.IsActive='Y'"
            + " AND (pmt.DocStatus IS NULL OR pmt.DocStatus NOT IN ('VO','RE'))"
            + " AND psl.differenceamt = 0.0)"
            + " AND i.DocStatus IN ('CO','CL')"
            + " AND i.AD_Client_ID=?",	//	additional where & order in loadTableInfo()
        true, "i");
    }

    /// <summary>
    /// Loads the payment rules that exist for the selected bank account (Java <c>getPaymentRuleData</c>).
    /// </summary>
    /// <param name="bi">the bank account info, or <see langword="null"/>.</param>
    /// <returns>the value/name pairs, or <see langword="null"/> when no bank account was given.</returns>
    public List<ValueNamePair>? GetPaymentRuleData(BankInfo? bi)
    {
        if (bi is null)
        {
            return null;
        }

        m_bankBalance = bi.Balance;

        var data = new List<ValueNamePair>();

        const int AD_Reference_ID = 195;  //  MLookupInfo.getAD_Reference_ID("All_Payment Rule");
        var language = Env.GetLanguage(Env.GetCtx());
        var info = MLookupFactory.GetLookup_List(language, AD_Reference_ID);
        var sql = info.Query[..info.Query.IndexOf(" ORDER BY", StringComparison.Ordinal)]
            + " AND " + info.KeyColumn
            + " IN (SELECT PaymentRule FROM C_BankAccountDoc WHERE C_BankAccount_ID=?) "
            + info.Query[info.Query.IndexOf(" ORDER BY", StringComparison.Ordinal)..];
        try
        {
            using var pstmt = DB.PrepareStatement(sql, [bi.C_BankAccount_ID], null);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                //  returns also not active
                var vp = new ValueNamePair(JdbcRead.GetString(rs, 2), JdbcRead.GetString(rs, 3));
                data.Add(vp);
            }
        }
        catch (Exception e)
        {
            log.Severe(sql + " - " + e);
        }

        return data;
    }

    /// <summary>
    /// Queries the open invoices into the mini table (Java <c>loadTableInfo</c>).
    /// </summary>
    /// <param name="bi">the bank account info.</param>
    /// <param name="payDate">the payment date.</param>
    /// <param name="paymentRule">the payment rule, or <see langword="null"/>.</param>
    /// <param name="onlyDue">whether only amounts that are due are shown.</param>
    /// <param name="C_BPartner_ID">the business partner filter, or 0.</param>
    /// <param name="docType">the document type filter (first entry means all).</param>
    /// <param name="miniTable">the table to load.</param>
    public void LoadTableInfo(BankInfo bi, DateTime? payDate, ValueNamePair? paymentRule, bool onlyDue,
            int C_BPartner_ID, KeyNamePair? docType, IMiniTable miniTable)
    {
        log.Config("");
        //  not yet initialized
        if (m_sql is null)
        {
            return;
        }

        var sql = m_sql;
        //  Parameters
        var isSOTrx = "N";
        if (paymentRule is not null && paymentRule.Value == X_ORDER_PAYMENTRULE_DIRECTDEBIT)
        {
            isSOTrx = "Y";
            sql += " AND i.PaymentRule='" + X_ORDER_PAYMENTRULE_DIRECTDEBIT + "'";
        }

        //
        if (onlyDue)
        {
            sql += " AND COALESCE(ips.duedate,paymentTermDueDate(i.C_PaymentTerm_ID, i.DateInvoiced)) <= ?";
        }

        //
        if (C_BPartner_ID != 0)
        {
            sql += " AND i.C_BPartner_ID=?";
        }

        //	Document Type
        var c_doctype_id = docType?.Key ?? 0;
        if (c_doctype_id != 0)
        {
            sql += " AND i.c_doctype_id =?";
        }

        sql += " ORDER BY DateDue, bp.Name, i.DocumentNo";

        log.Fine(sql + " - C_Currency_ID=" + bi.C_Currency_ID + ", C_BPartner_ID=" + C_BPartner_ID
            + ", C_doctype_id=" + c_doctype_id);
        //  Get Open Invoices
        try
        {
            var parameters = new List<object?>
            {
                payDate,				//	DiscountAmt
                bi.C_Currency_ID,		//	DueAmt
                payDate,
                payDate,				//	PayAmt
                bi.C_Currency_ID,
                payDate,
                isSOTrx,				//	IsSOTrx
                payDate,
                m_AD_Client_ID,			//	Client
            };
            if (onlyDue)
            {
                parameters.Add(payDate);
            }

            if (C_BPartner_ID != 0)
            {
                parameters.Add(C_BPartner_ID);
            }

            if (c_doctype_id != 0)                    //	Document type
            {
                parameters.Add(c_doctype_id);
            }

            using var pstmt = DB.PrepareStatement(sql, parameters, null);
            using var rs = pstmt.ExecuteReader();
            miniTable.LoadTable(rs);
        }
        catch (Exception e)
        {
            log.Severe(sql + " - " + e);
        }
    }

    /// <summary>
    /// Recalculates the selection totals and returns the status line (Java <c>calculateSelection</c>).
    /// </summary>
    /// <param name="miniTable">the table.</param>
    /// <returns>the "n selected - amount, remaining amount" line.</returns>
    public string CalculateSelection(IMiniTable miniTable)
    {
        m_noSelected = 0;
        m_sum = 0m;

        var rows = miniTable.GetRowCount();
        if (rows > 0)
        {
            for (var i = 0; i < rows; i++)  // Count the rest - this will remove de-selections
            {
                var id = (IDColumn?)GetValueAt(miniTable, i, 0);
                if (id is not null && id.IsSelected())
                {
                    var amt = (decimal?)GetValueAt(miniTable, i, 10);
                    if (amt is not null)
                    {
                        m_sum += amt.Value;
                    }

                    m_noSelected++;
                }
            }
        }

        //  Information
        var remaining = m_bankBalance - m_sum;
        var info = new System.Text.StringBuilder();
        info.Append(m_noSelected).Append(' ').Append(Msg.GetMsg(Env.GetCtx(), "Selected")).Append(" - ");
        info.Append(m_format.Format(m_sum)).Append(", ");
        info.Append(Msg.GetMsg(Env.GetCtx(), "Remaining")).Append(' ').Append(m_format.Format(remaining));
        return info.ToString();
    }

    /// <summary>
    /// Creates the payment selection header and its lines from the checked rows (Java <c>generatePaySelect</c>).
    /// </summary>
    /// <param name="miniTable">the table.</param>
    /// <param name="paymentRule">the payment rule.</param>
    /// <param name="payDate">the payment date.</param>
    /// <param name="bi">the bank account info.</param>
    /// <returns><see langword="null"/> on success, otherwise the message key of the failed part.</returns>
    public string? GeneratePaySelect(IMiniTable miniTable, ValueNamePair paymentRule, DateTime? payDate, BankInfo bi)
    {
        log.Info("");
        //	String trxName Trx.createTrxName("PaySelect");
        //	Trx trx = Trx.get(trxName, true);	trx needs to be committed too
        string? trxName = null;
        trx = null;

        var PaymentRule = paymentRule.Value;

        //  Create Header
        m_ps = new MPaySelection(Env.GetCtx(), 0, trxName);
        //	FR [ 297 ]
        m_ps.Description = Msg.GetMsg(Env.GetCtx(), "VPaySelect")
            + " - " + paymentRule.Name
            + " - " + payDate;
        m_ps.PayDate = payDate;
        m_ps.C_BankAccount_ID = bi.C_BankAccount_ID;
        m_ps.IsApproved = "Y";
        if (!m_ps.Save())
        {
            m_ps = null;
            return Msg.Translate(Env.GetCtx(), "C_PaySelection_ID");
        }

        log.Config(m_ps.ToString() ?? string.Empty);

        //  Create Lines
        var rows = miniTable.GetRowCount();
        var line = 0;
        for (var i = 0; i < rows; i++)
        {
            var id = (IDColumn?)GetValueAt(miniTable, i, 0);
            var ips_id = GetValueAt(miniTable, i, 11);
            if (id is not null && id.IsSelected())
            {
                line += 10;
                var psl = new MPaySelectionLine(m_ps, line, PaymentRule);
                var C_Invoice_ID = id.GetRecord_ID() ?? 0;
                var C_InvoicePaySchedule_ID = int.Parse(ips_id?.ToString() ?? "0", System.Globalization.CultureInfo.InvariantCulture);
                var OpenAmt = (decimal?)GetValueAt(miniTable, i, 9);
                var PayAmt = (decimal?)GetValueAt(miniTable, i, 10);
                const bool isSOTrx = false;
                //
                psl.SetInvoice(C_Invoice_ID, C_InvoicePaySchedule_ID, isSOTrx,
                        OpenAmt, PayAmt, OpenAmt - PayAmt);
                if (!psl.Save(trxName))
                {
                    return Msg.Translate(Env.GetCtx(), "C_PaySelectionLine_ID");
                }

                log.Fine("C_Invoice_ID=" + C_Invoice_ID + ", PayAmt=" + PayAmt);
            }
        }   //  for all rows in table

        return null;
    }

    /// <summary>The <c>X_C_Order.PAYMENTRULE_DirectDebit</c> value (the port keeps it on the generated interface).</summary>
    private const string X_ORDER_PAYMENTRULE_DIRECTDEBIT = "D";

    /// <summary>
    /// Reads a cell of the mini table (Java's <c>IMiniTable.getValueAt</c>): the ported <see cref="IMiniTable"/> declares
    /// <see cref="IMiniTable.SetValueAt"/> but not the getter, which only the concrete <see cref="MiniTable"/> keeps. This is a
    /// reported gap of the ported grid interface; the payment-selection form always uses a <see cref="MiniTable"/>.
    /// </summary>
    /// <param name="miniTable">the table.</param>
    /// <param name="row">the row index.</param>
    /// <param name="column">the view column index.</param>
    /// <returns>the cell value, or <see langword="null"/> for a table that is not a <see cref="MiniTable"/>.</returns>
    private static object? GetValueAt(IMiniTable miniTable, int row, int column)
        => miniTable is MiniTable table ? table.GetValueAt(row, column) : null;

    /// <summary>
    /// Bank account info row (Java nested class <c>PaySelect.BankInfo</c>).
    /// </summary>
    public class BankInfo
    {
        /// <summary>The bank account id (Java <c>C_BankAccount_ID</c>).</summary>
        public int C_BankAccount_ID;

        /// <summary>The currency id (Java <c>C_Currency_ID</c>).</summary>
        public int C_Currency_ID;

        /// <summary>The display name (Java <c>Name</c>).</summary>
        public string? Name;

        /// <summary>The currency ISO code (Java <c>Currency</c>).</summary>
        public string? Currency;

        /// <summary>The current bank balance (Java <c>Balance</c>).</summary>
        public decimal Balance;

        /// <summary>Whether the account is used for transfers (Java <c>Transfers</c>).</summary>
        public bool Transfers;

        /// <summary>
        /// Creates the bank info row (Java <c>BankInfo(int, int, String, String, BigDecimal, boolean)</c>).
        /// </summary>
        /// <param name="newC_BankAccount_ID">the bank account id.</param>
        /// <param name="newC_Currency_ID">the currency id.</param>
        /// <param name="newName">the display name.</param>
        /// <param name="newCurrency">the currency ISO code.</param>
        /// <param name="newBalance">the current balance.</param>
        /// <param name="newTransfers">whether the account is used for transfers.</param>
        public BankInfo(int newC_BankAccount_ID, int newC_Currency_ID,
            string? newName, string? newCurrency, decimal newBalance, bool newTransfers)
        {
            C_BankAccount_ID = newC_BankAccount_ID;
            C_Currency_ID = newC_Currency_ID;
            Name = newName;
            Currency = newCurrency;
            Balance = newBalance;
            Transfers = newTransfers;
        }

        /// <summary>The display name (Java <c>toString</c>).</summary>
        /// <returns>the name.</returns>
        public override string ToString() => Name ?? string.Empty;
    }
}
