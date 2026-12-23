using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Automatic Allocation Process.
/// Port of <c>org.compiere.process.AllocationAuto</c>.
/// </summary>
/// <remarks>
/// Line-for-line port. Language mappings: <c>Properties</c> → <see cref="IDictionary{TKey,TValue}"/> of string/object;
/// <c>BigDecimal</c> → <see cref="decimal"/>/<see cref="decimal"/>?; <c>Timestamp</c> → <see cref="DateTime"/>?;
/// <c>PreparedStatement</c> → <see cref="DB.PrepareStatement(string, IReadOnlyList{object}, string)"/>;
/// <c>ResultSet</c> → <see cref="System.Data.Common.DbDataReader"/>; <c>Env.ZERO</c> → <c>0m</c>;
/// <c>ArrayList&lt;MPayment&gt;</c> → <see cref="List{T}"/>.
/// <para>
/// Substitutions for model classes that are not on disk:
/// <list type="bullet">
/// <item><c>MPayment</c> → <see cref="X_C_Payment"/>; <c>MInvoice</c> → <see cref="X_C_Invoice"/> (the generated
/// classes supply every column these methods read).</item>
/// <item><c>MPayment.getAllocatedAmt()</c> and <c>MInvoice.getAllocatedAmt(boolean)</c>/<c>getOpenAmt(boolean,
/// Timestamp)</c> are reproduced as the private SQL helpers <c>GetPaymentAllocatedAmt</c>,
/// <c>GetInvoiceAllocatedAmt</c> and <c>GetInvoiceOpenAmt</c>, using the same <c>currencyConvert</c> statements and the
/// same null-to-zero coercion. <c>MInvoice.isCreditMemo()</c> is reproduced from the invoice's <see cref="MDocType"/>.</item>
/// <item><c>MAllocationHdr</c>/<c>MAllocationLine</c> → <see cref="X_C_AllocationHdr"/>/<see cref="X_C_AllocationLine"/>.
/// The generated classes expose most of these columns as read-only, so the rows are written with
/// <see cref="PO.Set_ValueOfColumn(string, object?)"/> exactly as <c>MAllocationLine</c>'s constructor writes them.</item>
/// <item><c>MClient.getC_Currency_ID()</c> is read from AD_ClientInfo's accounting schema
/// (<c>AD_Client</c> has no currency column in this dictionary).</item>
/// </list>
/// </para>
/// <para>
/// Documented gaps:
/// <list type="bullet">
/// <item><c>allocateBPPaymentWithInfo()</c> (Java lines 353-453) is not ported: it drives <c>MPayment.allocateIt()</c>
/// (the payment-allocation engine) and <c>MPaySelectionCheck</c>, neither of which exists on disk. The first step of
/// <c>allocateBP</c> is therefore kept as a comment with <c>count = 0</c>.</item>
/// <item><c>MAllocationHdr.processIt(DOCACTION_Complete)</c> and the allocation accounting are not ported, so
/// <c>processAllocation</c> saves the header (which leaves it in draft) instead of completing it.</item>
/// </list>
/// </para>
/// </remarks>
public class AllocationAuto : SvrProcess
{
    /// <summary>Only AP transactions.</summary>
    private const string OnlyAP = "P";

    /// <summary>Only AR transactions.</summary>
    private const string OnlyAR = "R";

    /// <summary>BP Group.</summary>
    private int p_C_BP_Group_ID;

    /// <summary>BPartner.</summary>
    private int p_C_BPartner_ID;

    /// <summary>Allocate Oldest Setting.</summary>
    private bool p_AllocateOldest = true;

    /// <summary>Only AP/AR Transactions.</summary>
    private string? p_APAR = "A";

    /// <summary>Payments.</summary>
    private X_C_Payment?[] m_payments = [];

    /// <summary>Invoices.</summary>
    private X_C_Invoice?[] m_invoices = [];

    /// <summary>Allocation.</summary>
    private X_C_AllocationHdr? m_allocation;

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        var para = GetParameter();
        for (var i = 0; i < para.Length; i++)
        {
            var name = para[i].GetParameterName();
            if (para[i].GetParameter() is null)
            {
                //	Nothing to do.
            }
            else if (name == "C_BP_Group_ID")
            {
                p_C_BP_Group_ID = para[i].GetParameterAsInt();
            }
            else if (name == "C_BPartner_ID")
            {
                p_C_BPartner_ID = para[i].GetParameterAsInt();
            }
            else if (name == "AllocateOldest")
            {
                p_AllocateOldest = para[i].GetParameterAsBoolean();
            }
            else if (name == "APAR")
            {
                p_APAR = para[i].GetParameterAsString();
            }
            else
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }
    }   //	prepare

    /// <summary>
    /// Process.
    /// </summary>
    /// <returns>Message.</returns>
    protected override string? DoIt()
    {
        log.Info("C_BP_Group_ID=" + p_C_BP_Group_ID
                                  + ", C_BPartner_ID=" + p_C_BPartner_ID
                                  + ", Oldest=" + p_AllocateOldest
                                  + ", AP/AR=" + p_APAR);
        var countBP = 0;
        var countAlloc = 0;
        if (p_C_BPartner_ID != 0)
        {
            countAlloc = AllocateBP(p_C_BPartner_ID);
            if (countAlloc > 0)
            {
                countBP++;
            }
        }
        else if (p_C_BP_Group_ID != 0)
        {
            var sql = "SELECT C_BPartner_ID FROM C_BPartner WHERE C_BP_Group_ID=? ORDER BY Value";
            try
            {
                using var preparedStatement = DB.PrepareStatement(sql, new object?[] { p_C_BP_Group_ID }, Get_TrxName());
                using var resultSet = preparedStatement.ExecuteReader();
                while (resultSet.Read())
                {
                    var C_BPartner_ID = resultSet.GetInt32(0);
                    var count = AllocateBP(C_BPartner_ID);
                    if (count > 0)
                    {
                        countBP++;
                        countAlloc += count;
                        CommitEx();
                    }
                }
            }
            catch (Exception e)
            {
                log.Log(LogLevel.Severe, sql, e);
            }
            //	Java's finally calls DB.close(resultSet, preparedStatement); the using declarations dispose both.
        }
        else
        {
            var sql = "SELECT C_BPartner_ID FROM C_BPartner WHERE AD_Client_ID=? ORDER BY Value";
            try
            {
                using var preparedStatement = DB.PrepareStatement(sql, new object?[] { Env.GetAD_Client_ID(GetCtx()) }, Get_TrxName());
                using var resultSet = preparedStatement.ExecuteReader();
                while (resultSet.Read())
                {
                    var C_BPartner_ID = resultSet.GetInt32(0);
                    var count = AllocateBP(C_BPartner_ID);
                    if (count > 0)
                    {
                        countBP++;
                        countAlloc += count;
                        CommitEx();
                    }
                }
            }
            catch (Exception e)
            {
                log.Log(LogLevel.Severe, sql, e);
            }
            //	Java's finally calls DB.close(resultSet, preparedStatement); the using declarations dispose both.
        }

        //
        return "@Created@ #" + countBP + "/" + countAlloc;
    }   //	doIt

    /// <summary>
    /// Allocate BP.
    /// </summary>
    /// <param name="C_BPartner_ID">Business partner.</param>
    /// <returns>Number of allocations.</returns>
    /// <remarks>
    /// Gap: Java's first step, <c>allocateBPPaymentWithInfo()</c>, is not ported (see the type remarks); Java's
    /// <c>count</c> therefore starts at zero in this port.
    /// </remarks>
    private int AllocateBP(int C_BPartner_ID)
    {
        GetPayments(C_BPartner_ID);
        GetInvoices(C_BPartner_ID);
        log.Info("(1) - C_BPartner_ID=" + C_BPartner_ID
                                        + " - #Payments=" + m_payments.Length + ", #Invoices=" + m_invoices.Length);
        if (m_payments.Length + m_invoices.Length < 2)
        {
            return 0;
        }

        //	Payment Info - Invoice or Pay Selection
        //	allocateBPPaymentWithInfo() is not ported (see the type remarks).
        var count = 0;

        //	All
        var newCount = AllocateBPartnerAll();
        if (newCount != 0)
        {
            count += newCount;
            GetPayments(C_BPartner_ID);		//	for next
            GetInvoices(C_BPartner_ID);
            ProcessAllocation();
            log.Info("(3) - C_BPartner_ID=" + C_BPartner_ID
                                            + " - #Payments=" + m_payments.Length + ", #Invoices=" + m_invoices.Length);
            if (m_payments.Length + m_invoices.Length < 2)
            {
                return count;
            }
        }

        //	One:One
        newCount = AllocateBPOneToOne();
        if (newCount != 0)
        {
            count += newCount;
            GetPayments(C_BPartner_ID);		//	for next
            GetInvoices(C_BPartner_ID);
            ProcessAllocation();
            log.Info("(4) - C_BPartner_ID=" + C_BPartner_ID
                                            + " - #Payments=" + m_payments.Length + ", #Invoices=" + m_invoices.Length);
            if (m_payments.Length + m_invoices.Length < 2)
            {
                return count;
            }
        }

        //	Oldest First
        if (p_AllocateOldest)
        {
            newCount = AllocateBPOldestFirst();
            if (newCount != 0)
            {
                count += newCount;
                GetPayments(C_BPartner_ID);		//	for next
                GetInvoices(C_BPartner_ID);
                ProcessAllocation();
                log.Info("(5) - C_BPartner_ID=" + C_BPartner_ID
                                                + " - #Payments=" + m_payments.Length + ", #Invoices=" + m_invoices.Length);
                if (m_payments.Length + m_invoices.Length < 2)
                {
                    return count;
                }
            }
        }

        //	Other, e.g.
        //	Allocation if "close" % and $

        return count;
    }   //	alloc

    /// <summary>
    /// Get Payments of BP.
    /// </summary>
    /// <param name="C_BPartner_ID">Business partner.</param>
    /// <returns>Unallocated payments.</returns>
    private X_C_Payment?[] GetPayments(int C_BPartner_ID)
    {
        var list = new List<X_C_Payment>();
        var sql = "SELECT * FROM C_Payment "
                  + "WHERE IsAllocated='N' AND Processed='Y' AND C_BPartner_ID=?"
                  + " AND IsPrepayment='N' AND C_Charge_ID IS NULL ";
        if (OnlyAP == p_APAR)
        {
            sql += "AND IsReceipt='N' ";
        }
        else if (OnlyAR == p_APAR)
        {
            sql += "AND IsReceipt='Y' ";
        }

        sql += "ORDER BY DateTrx";
        try
        {
            using var preparedStatement = DB.PrepareStatement(sql, new object?[] { C_BPartner_ID }, Get_TrxName());
            using var resultSet = preparedStatement.ExecuteReader();
            while (resultSet.Read())
            {
                var payment = new X_C_Payment(GetCtx(), resultSet, Get_TrxName());
                var allocated = GetPaymentAllocatedAmt(payment);
                if (allocated is not null && allocated == (payment.PayAmt ?? 0m))
                {
                    payment.IsAllocated = "Y";
                    payment.SaveEx();
                }
                else
                {
                    list.Add(payment);
                }
            }
            //	Java's finally calls DB.close(resultSet, preparedStatement); the using declarations dispose both.
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }

        m_payments = [.. list];
        return m_payments;
    }   //	getPayments

    /// <summary>
    /// Get Invoices of BP.
    /// </summary>
    /// <param name="C_BPartner_ID">Business partner.</param>
    /// <returns>Unallocated invoices.</returns>
    private X_C_Invoice?[] GetInvoices(int C_BPartner_ID)
    {
        var list = new List<X_C_Invoice>();
        var sql = "SELECT * FROM C_Invoice "
                  + "WHERE IsPaid='N' AND Processed='Y' AND C_BPartner_ID=? ";
        if (OnlyAP == p_APAR)
        {
            sql += "AND IsSOTrx='N' ";
        }
        else if (OnlyAR == p_APAR)
        {
            sql += "AND IsSOTrx='Y' ";
        }

        sql += "ORDER BY DateInvoiced";
        try
        {
            using var preparedStatement = DB.PrepareStatement(sql, new object?[] { p_C_BP_Group_ID }, Get_TrxName());
            using var resultSet = preparedStatement.ExecuteReader();
            while (resultSet.Read())
            {
                var invoice = new X_C_Invoice(GetCtx(), resultSet, Get_TrxName());
                if ((GetInvoiceOpenAmt(invoice, false) ?? 0m) == 0m)
                {
                    invoice.IsPaid = "Y";
                    invoice.SaveEx();
                }
                else
                {
                    list.Add(invoice);
                }
            }
            //	Java's finally calls DB.close(resultSet, preparedStatement); the using declarations dispose both.
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }

        m_invoices = [.. list];
        return m_invoices;
    }   //	getInvoices

    /// <summary>
    /// Allocate Payment:Invoice 1:1.
    /// </summary>
    /// <returns>Allocations.</returns>
    private int AllocateBPOneToOne()
    {
        var count = 0;
        for (var p = 0; p < m_payments.Length; p++)
        {
            var payment = m_payments[p];
            if (payment is null || IsAllocated(payment))
            {
                continue;
            }

            var allocatedAmt = GetPaymentAllocatedAmt(payment);
            log.Info(payment + ", Allocated=" + allocatedAmt);
            if (allocatedAmt is not null && allocatedAmt != 0m)
            {
                continue;
            }

            var availableAmt = (payment.PayAmt ?? 0m)
                               + (payment.DiscountAmt ?? 0m)
                               + (payment.WriteOffAmt ?? 0m)
                               + (payment.OverUnderAmt ?? 0m);
            if (payment.IsReceipt != "Y")
            {
                availableAmt = -availableAmt;
            }

            log.Fine("Available=" + availableAmt);
            for (var i = 0; i < m_invoices.Length; i++)
            {
                var invoice = m_invoices[i];
                if (invoice is null || IsPaid(invoice))
                {
                    continue;
                }

                if (payment.C_Currency_ID == invoice.C_Currency_ID)
                {
                    //	log.fine("allocateBPartnerAll - " + invoice);
                    var openAmt = GetInvoiceOpenAmt(invoice, true) ?? 0m;
                    if (invoice.IsSOTrx != "Y")
                    {
                        openAmt = -openAmt;
                    }

                    var difference = Math.Abs(availableAmt - openAmt);
                    log.Fine(invoice + ", Open=" + openAmt + " - Difference=" + difference);
                    if (difference == 0m)
                    {
                        var dateAcct = payment.DateAcct;
                        if (invoice.DateAcct > dateAcct)
                        {
                            dateAcct = invoice.DateAcct;
                        }

                        if (!CreateAllocation(payment.C_Currency_ID, "1:1 (" + availableAmt + ")",
                            dateAcct, availableAmt, null, null, null,
                            invoice.C_BPartner_ID, payment.C_Payment_ID,
                            invoice.C_Invoice_ID, invoice.AD_Org_ID))
                        {
                            throw new AdempiereException("Cannot create Allocation");
                        }

                        ProcessAllocation();
                        count++;
                        m_invoices[i] = null;		//	remove invoice
                        m_payments[p] = null;
                        payment = null;
                        break;
                    }
                }
                else	//	Multi-Currency
                {
                    //	Nothing to do.
                }
            }	//	for all invoices
        }	//	for all payments

        return count;
    }   //	allocateOneToOne

    /// <summary>
    /// Allocate all Payments/Invoices using Accounting currency.
    /// </summary>
    /// <returns>Allocations.</returns>
    private int AllocateBPartnerAll()
    {
        var C_Currency_ID = GetClientCurrencyId();
        DateTime? dateAcct = null;
        //	Payments
        var totalPayments = 0m;
        for (var p = 0; p < m_payments.Length; p++)
        {
            var payment = m_payments[p];
            if (payment is null || IsAllocated(payment))
            {
                continue;
            }

            var allocatedAmt = GetPaymentAllocatedAmt(payment);
            //	log.info("allocateBPartnerAll - " + payment + ", Allocated=" + allocatedAmt);
            if (allocatedAmt is not null && allocatedAmt != 0m)
            {
                continue;
            }

            var availableAmt = (payment.PayAmt ?? 0m)
                               + (payment.DiscountAmt ?? 0m)
                               + (payment.WriteOffAmt ?? 0m)
                               + (payment.OverUnderAmt ?? 0m);
            if (payment.IsReceipt != "Y")
            {
                availableAmt = -availableAmt;
            }

            //	Foreign currency
            if (payment.C_Currency_ID != C_Currency_ID)
            {
                continue;
            }

            //	log.fine("allocateBPartnerAll - Available=" + availableAmt);
            if (dateAcct is null || payment.DateAcct > dateAcct)
            {
                dateAcct = payment.DateAcct;
            }

            totalPayments = totalPayments + availableAmt;
        }

        //	Invoices
        var totalInvoices = 0m;
        for (var i = 0; i < m_invoices.Length; i++)
        {
            var invoice = m_invoices[i];
            if (invoice is null || IsPaid(invoice))
            {
                continue;
            }

            //	log.info("allocateBPartnerAll - " + invoice);
            var openAmt = GetInvoiceOpenAmt(invoice, true) ?? 0m;
            if (invoice.IsSOTrx != "Y")
            {
                openAmt = -openAmt;
            }

            //	Foreign currency
            if (invoice.C_Currency_ID != C_Currency_ID)
            {
                continue;
            }

            //	log.fine("allocateBPartnerAll - Open=" + openAmt);
            if (dateAcct is null || invoice.DateAcct > dateAcct)
            {
                dateAcct = invoice.DateAcct;
            }

            totalInvoices = totalInvoices + openAmt;
        }

        var difference = totalInvoices - totalPayments;
        log.Info("= Invoices=" + totalInvoices
                                + " - Payments=" + totalPayments
                                + " = Difference=" + difference);

        if (difference == 0m)
        {
            for (var p = 0; p < m_payments.Length; p++)
            {
                var payment = m_payments[p];
                if (payment is null || IsAllocated(payment))
                {
                    continue;
                }

                var allocatedAmt = GetPaymentAllocatedAmt(payment);
                if (allocatedAmt is not null && allocatedAmt != 0m)
                {
                    continue;
                }

                var availableAmt = (payment.PayAmt ?? 0m)
                                   + (payment.DiscountAmt ?? 0m)
                                   + (payment.WriteOffAmt ?? 0m)
                                   + (payment.OverUnderAmt ?? 0m);
                if (payment.IsReceipt != "Y")
                {
                    availableAmt = -availableAmt;
                }

                //	Foreign currency
                if (payment.C_Currency_ID != C_Currency_ID)
                {
                    continue;
                }

                if (!CreateAllocation(C_Currency_ID, "BP All",
                    dateAcct, availableAmt, null, null, null,
                    payment.C_BPartner_ID, payment.C_Payment_ID, 0, payment.AD_Org_ID))
                {
                    throw new AdempiereException("Cannot create Allocation");
                }
            }	//	for all payments

            //
            for (var i = 0; i < m_invoices.Length; i++)
            {
                var invoice = m_invoices[i];
                if (invoice is null || IsPaid(invoice))
                {
                    continue;
                }

                var openAmt = GetInvoiceOpenAmt(invoice, true) ?? 0m;
                if (invoice.IsSOTrx != "Y")
                {
                    openAmt = -openAmt;
                }

                //	Foreign currency
                if (invoice.C_Currency_ID != C_Currency_ID)
                {
                    continue;
                }

                if (!CreateAllocation(C_Currency_ID, "BP All",
                    dateAcct, openAmt, null, null, null,
                    invoice.C_BPartner_ID, 0, invoice.C_Invoice_ID, invoice.AD_Org_ID))
                {
                    throw new AdempiereException("Cannot create Allocation");
                }
            }	//	for all invoices

            ProcessAllocation();
            return 1;
        }	//	Difference OK

        return 0;
    }   //	allocateBPartnerAll

    /// <summary>
    /// Allocate Oldest First using Accounting currency.
    /// </summary>
    /// <returns>Allocations.</returns>
    private int AllocateBPOldestFirst()
    {
        var C_Currency_ID = GetClientCurrencyId();
        DateTime? dateAcct = null;
        //	Payments
        var totalPayments = 0m;
        for (var p = 0; p < m_payments.Length; p++)
        {
            var payment = m_payments[p];
            if (payment is null || IsAllocated(payment))
            {
                continue;
            }

            if (payment.C_Currency_ID != C_Currency_ID)
            {
                continue;
            }

            var allocatedAmt = GetPaymentAllocatedAmt(payment);
            log.Info(payment + ", Allocated=" + allocatedAmt);
            var availableAmt = (payment.PayAmt ?? 0m)
                               + (payment.DiscountAmt ?? 0m)
                               + (payment.WriteOffAmt ?? 0m)
                               + (payment.OverUnderAmt ?? 0m);
            //	Java subtracts a possibly null allocated amount (NullPointerException); the port treats null as zero.
            availableAmt = availableAmt - (allocatedAmt ?? 0m);
            if (payment.IsReceipt != "Y")
            {
                availableAmt = -availableAmt;
            }

            log.Fine("Available=" + availableAmt);
            if (dateAcct is null || payment.DateAcct > dateAcct)
            {
                dateAcct = payment.DateAcct;
            }

            totalPayments = totalPayments + availableAmt;
        }

        //	Invoices
        var totalInvoices = 0m;
        for (var i = 0; i < m_invoices.Length; i++)
        {
            var invoice = m_invoices[i];
            if (invoice is null || IsPaid(invoice))
            {
                continue;
            }

            if (invoice.C_Currency_ID != C_Currency_ID)
            {
                continue;
            }

            var openAmt = GetInvoiceOpenAmt(invoice, true) ?? 0m;
            log.Fine("" + invoice);
            if (invoice.IsSOTrx != "Y")
            {
                openAmt = -openAmt;
            }

            //	Foreign currency
            log.Fine("Open=" + openAmt);
            if (dateAcct is null || invoice.DateAcct > dateAcct)
            {
                dateAcct = invoice.DateAcct;
            }

            totalInvoices = totalInvoices + openAmt;
        }

        //	must be either AP or AR balance
        if (Math.Sign(totalInvoices) != Math.Sign(totalPayments))
        {
            log.Fine("Signum - Invoices=" + Math.Sign(totalInvoices)
                                            + " <> Payments=" + Math.Sign(totalPayments));
            return 0;
        }

        var difference = totalInvoices - totalPayments;
        var maxAmt = Math.Min(Math.Abs(totalInvoices), Math.Abs(totalPayments));
        if (totalInvoices < 0m)
        {
            maxAmt = -maxAmt;
        }

        log.Info("= Invoices=" + totalInvoices
                                + " - Payments=" + totalPayments
                                + " = Difference=" + difference + " - Max=" + maxAmt);

        //	Allocate Payments up to max
        var allocatedPayments = 0m;
        for (var p = 0; p < m_payments.Length; p++)
        {
            var payment = m_payments[p];
            if (payment is null || IsAllocated(payment))
            {
                continue;
            }

            if (payment.C_Currency_ID != C_Currency_ID)
            {
                continue;
            }

            var allocatedAmt = GetPaymentAllocatedAmt(payment);
            // comment following lines to allow partial allocation
            // if (allocatedAmt != null && allocatedAmt.signum() != 0)
            // 	continue;
            var availableAmt = (payment.PayAmt ?? 0m)
                               + (payment.DiscountAmt ?? 0m)
                               + (payment.WriteOffAmt ?? 0m)
                               + (payment.OverUnderAmt ?? 0m);
            availableAmt = availableAmt - (allocatedAmt ?? 0m);
            if (payment.IsReceipt != "Y")
            {
                availableAmt = -availableAmt;
            }

            allocatedPayments = allocatedPayments + availableAmt;
            if ((totalInvoices > 0m && allocatedPayments > maxAmt)
                || (totalInvoices < 0m && allocatedPayments < maxAmt))
            {
                var diff = allocatedPayments - maxAmt;
                availableAmt = availableAmt - diff;
                allocatedPayments = allocatedPayments - diff;
            }

            log.Fine("Payment Allocated=" + availableAmt);
            if (!CreateAllocation(C_Currency_ID, "BP Oldest (" + Math.Abs(difference) + ")",
                dateAcct, availableAmt, null, null, null,
                payment.C_BPartner_ID, payment.C_Payment_ID, 0, payment.AD_Org_ID))
            {
                throw new AdempiereException("Cannot create Allocation");
            }

            if (allocatedPayments == maxAmt)
            {
                break;
            }
        }	//	for all payments

        //	Allocated Invoices up to max
        var allocatedInvoices = 0m;
        for (var i = 0; i < m_invoices.Length; i++)
        {
            var invoice = m_invoices[i];
            if (invoice is null || IsPaid(invoice))
            {
                continue;
            }

            if (invoice.C_Currency_ID != C_Currency_ID)
            {
                continue;
            }

            var openAmt = GetInvoiceOpenAmt(invoice, true) ?? 0m;
            if (invoice.IsSOTrx != "Y")
            {
                openAmt = -openAmt;
            }

            allocatedInvoices = allocatedInvoices + openAmt;
            if ((totalInvoices > 0m && allocatedInvoices > maxAmt)
                || (totalInvoices < 0m && allocatedInvoices < maxAmt))
            {
                var diff = allocatedInvoices - maxAmt;
                openAmt = openAmt - diff;
                allocatedInvoices = allocatedInvoices - diff;
            }

            if (openAmt == 0m)
            {
                break;
            }

            log.Fine("Invoice Allocated=" + openAmt);
            if (!CreateAllocation(C_Currency_ID, "BP Oldest (" + Math.Abs(difference) + ")",
                dateAcct, openAmt, null, null, null,
                invoice.C_BPartner_ID, 0, invoice.C_Invoice_ID, invoice.AD_Org_ID))
            {
                throw new AdempiereException("Cannot create Allocation");
            }

            if (allocatedInvoices == maxAmt)
            {
                break;
            }
        }	//	for all invoices

        if (allocatedPayments != allocatedInvoices)
        {
            throw new AdempiereException("Allocated Payments=" + allocatedPayments
                                         + " <> Invoices=" + allocatedInvoices);
        }

        ProcessAllocation();
        return 1;
    }   //	allocateOldestFirst

    /// <summary>
    /// Create Allocation allocation.
    /// </summary>
    /// <param name="C_Currency_ID">Currency.</param>
    /// <param name="description">Description.</param>
    /// <param name="dateAcct">Accounting date.</param>
    /// <param name="Amount">Amount.</param>
    /// <param name="DiscountAmt">Discount.</param>
    /// <param name="WriteOffAmt">Write off.</param>
    /// <param name="OverUnderAmt">Over under.</param>
    /// <param name="C_BPartner_ID">Partner.</param>
    /// <param name="C_Payment_ID">Payment.</param>
    /// <param name="C_Invoice_ID">Invoice.</param>
    /// <param name="AD_Org_ID">Organization.</param>
    /// <returns><see langword="true"/> if created.</returns>
    /// <remarks>
    /// Substitutions: <c>MAllocationHdr</c>/<c>MAllocationLine</c> →
    /// <see cref="X_C_AllocationHdr"/>/<see cref="X_C_AllocationLine"/>. The Java constructors also set the client and
    /// organization defaults; those are applied by <see cref="PO"/>'s standard defaults for a new record.
    /// </remarks>
    private bool CreateAllocation(int C_Currency_ID, string? description,
        DateTime? dateAcct, decimal Amount,
        decimal? DiscountAmt, decimal? WriteOffAmt, decimal? OverUnderAmt,
        int C_BPartner_ID, int C_Payment_ID, int C_Invoice_ID, int AD_Org_ID)
    {
        //	Process old Allocation
        if (m_allocation is not null
            && m_allocation.C_Currency_ID != C_Currency_ID)
        {
            ProcessAllocation();
        }

        //	New Allocation
        if (m_allocation is null)
        {
            m_allocation = new X_C_AllocationHdr(GetCtx(), 0, Get_TrxName());
            m_allocation.C_Currency_ID = C_Currency_ID;
            m_allocation.DateAcct = dateAcct;
            m_allocation.Description = "Auto " + description;
            m_allocation.Set_ValueOfColumn(X_C_AllocationHdr.COLUMNNAME_AD_Org_ID, AD_Org_ID);
            if (!m_allocation.Save())
            {
                return false;
            }
        }

        //	New Allocation Line
        var aLine = new X_C_AllocationLine(GetCtx(), 0, Get_TrxName());
        aLine.Set_ValueOfColumn(X_C_AllocationLine.COLUMNNAME_C_AllocationHdr_ID, m_allocation.GetID());
        aLine.Set_ValueOfColumn(X_C_AllocationLine.COLUMNNAME_Amount, Amount);
        aLine.Set_ValueOfColumn(X_C_AllocationLine.COLUMNNAME_DiscountAmt, DiscountAmt);
        aLine.Set_ValueOfColumn(X_C_AllocationLine.COLUMNNAME_WriteOffAmt, WriteOffAmt);
        aLine.Set_ValueOfColumn(X_C_AllocationLine.COLUMNNAME_OverUnderAmt, OverUnderAmt);
        aLine.Set_ValueOfColumn(X_C_AllocationLine.COLUMNNAME_C_BPartner_ID, C_BPartner_ID);
        aLine.Set_ValueOfColumn(X_C_AllocationLine.COLUMNNAME_C_Payment_ID, C_Payment_ID);
        aLine.Set_ValueOfColumn(X_C_AllocationLine.COLUMNNAME_C_Invoice_ID, C_Invoice_ID);
        return aLine.Save();
    }   //	createAllocation

    /// <summary>
    /// Process Allocation.
    /// </summary>
    /// <returns><see langword="true"/> if processed/saved or none.</returns>
    /// <remarks>
    /// Gap: Java calls <c>m_allocation.processIt(MAllocationHdr.DOCACTION_Complete)</c> first; that method and the
    /// allocation accounting are not ported, so the port saves the header as it stands (leaving the allocation in draft)
    /// and reports the save result.
    /// </remarks>
    private bool ProcessAllocation()
    {
        if (m_allocation is null)
        {
            return true;
        }

        var success = m_allocation.Save();
        AddLog(0, m_allocation.DateAcct, null, m_allocation.Description);
        m_allocation = null;
        return success;
    }   //	processAllocation

    /// <summary>
    /// Returns whether a payment is allocated (Java's <c>MPayment.isAllocated()</c>).
    /// </summary>
    /// <param name="payment">Payment.</param>
    /// <returns><see langword="true"/> when the flag is <c>Y</c>.</returns>
    private static bool IsAllocated(X_C_Payment payment) => payment.IsAllocated == "Y";

    /// <summary>
    /// Returns whether an invoice is paid (Java's <c>MInvoice.isPaid()</c>).
    /// </summary>
    /// <param name="invoice">Invoice.</param>
    /// <returns><see langword="true"/> when the flag is <c>Y</c>.</returns>
    private static bool IsPaid(X_C_Invoice invoice) => invoice.IsPaid == "Y";

    /// <summary>
    /// Returns whether an invoice is a credit memo (port of <c>MInvoice.isCreditMemo()</c>).
    /// </summary>
    /// <param name="invoice">Invoice.</param>
    /// <returns><see langword="true"/> for an AP/AR credit memo.</returns>
    private bool IsCreditMemo(X_C_Invoice invoice)
    {
        var docType = MDocType.Get(GetCtx(), invoice.C_DocType_ID);
        return docType.DocBaseType == MDocType.DOCBASETYPE_ARCreditMemo
               || docType.DocBaseType == MDocType.DOCBASETYPE_APCreditMemo;
    }

    /// <summary>
    /// Returns the accounting currency of the client (port of <c>MClient.getC_Currency_ID()</c>).
    /// </summary>
    /// <returns>The currency id, or <c>0</c>.</returns>
    /// <remarks>
    /// <c>AD_Client</c> has no currency column in this dictionary, so the value comes from the client's accounting
    /// schema (AD_ClientInfo.C_AcctSchema1_ID → C_AcctSchema.C_Currency_ID), which is what the Java client-info chain
    /// resolves as well.
    /// </remarks>
    private int GetClientCurrencyId()
    {
        const string Sql = "SELECT s.C_Currency_ID FROM AD_ClientInfo ci"
                           + " INNER JOIN C_AcctSchema s ON (ci.C_AcctSchema1_ID=s.C_AcctSchema_ID)"
                           + " WHERE ci.AD_Client_ID=?";
        return DB.GetSQLValue(Get_TrxName(), Sql, Env.GetAD_Client_ID(GetCtx()));
    }

    /// <summary>
    /// Returns the allocated amount of a payment in its own currency (port of <c>MPayment.getAllocatedAmt()</c>).
    /// </summary>
    /// <param name="payment">Payment.</param>
    /// <returns>The allocated amount (zero when no allocation row exists or the query fails).</returns>
    private decimal? GetPaymentAllocatedAmt(X_C_Payment payment)
    {
        decimal? retValue = null;
        if (payment.C_Charge_ID != 0)
        {
            return payment.PayAmt;
        }

        //
        var sql = "SELECT SUM(currencyConvert(al.Amount,"
                  + "ah.C_Currency_ID, p.C_Currency_ID,ah.DateTrx,p.C_ConversionType_ID, al.AD_Client_ID,al.AD_Org_ID)) "
                  + "FROM C_AllocationLine al"
                  + " INNER JOIN C_AllocationHdr ah ON (al.C_AllocationHdr_ID=ah.C_AllocationHdr_ID) "
                  + " INNER JOIN C_Payment p ON (al.C_Payment_ID=p.C_Payment_ID) "
                  + "WHERE al.C_Payment_ID=?"
                  + " AND ah.IsActive='Y'  AND ah.DocStatus IN ('CO','CL') AND al.IsActive='Y'";
        //	+ " AND al.C_Invoice_ID IS NOT NULL";
        try
        {
            using var preparedStatement = DB.PrepareStatement(sql, new object?[] { payment.C_Payment_ID }, Get_TrxName());
            using var resultSet = preparedStatement.ExecuteReader();
            if (resultSet.Read())
            {
                retValue = resultSet.IsDBNull(0) ? null : resultSet.GetDecimal(0);
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, "getAllocatedAmt", e);
        }

        //	log.fine("getAllocatedAmt - " + retValue);
        //	? ROUND(NVL(v_AllocatedAmt,0), 2);
        if (retValue is null)
        {
            retValue = 0m;
        }

        return retValue;
    }   //	getAllocatedAmt

    /// <summary>
    /// Returns the allocated amount of an invoice in its own currency (port of
    /// <c>MInvoice.getAllocatedAmt(boolean)</c>).
    /// </summary>
    /// <param name="invoice">Invoice.</param>
    /// <param name="allocationProcessed">Only include processed allocations.</param>
    /// <returns>The allocated amount, or <see langword="null"/> when there is none.</returns>
    private decimal? GetInvoiceAllocatedAmt(X_C_Invoice invoice, bool allocationProcessed)
    {
        var sql = new StringBuilder();
        sql.Append("SELECT SUM(currencyConvert(al.Amount+al.DiscountAmt+al.WriteOffAmt,")
            .Append("ah.C_Currency_ID, i.C_Currency_ID,ah.DateTrx,COALESCE(i.C_ConversionType_ID,0), al.AD_Client_ID,al.AD_Org_ID)) ")
            .Append("FROM C_AllocationLine al")
            .Append(" INNER JOIN C_AllocationHdr ah ON (al.C_AllocationHdr_ID=ah.C_AllocationHdr_ID)")
            .Append(" INNER JOIN C_Invoice i ON (al.C_Invoice_ID=i.C_Invoice_ID) ")
            .Append("WHERE al.C_Invoice_ID=?");
        // Only for allocation processed
        if (allocationProcessed)
        {
            sql.Append(" AND ah.DocStatus IN ('CO','CL') ");
        }

        //Should be include Allocation with any document status to allow processing direct allocation of payment with invoice
        sql.Append(" AND ah.IsActive='Y' AND al.IsActive='Y'"); //Should be include Allocation with any document status to allow processing direct allocation of payment with invoice
        //	log.fine("getAllocatedAmt - " + retValue);
        //	? ROUND(NVL(v_AllocatedAmt,0), 2);
        return DB.GetSQLValueBDEx(Get_TrxName(), sql.ToString(), invoice.C_Invoice_ID);
    }   //	getAllocatedAmt

    /// <summary>
    /// Returns the open amount of an invoice (port of <c>MInvoice.getOpenAmt(boolean, Timestamp)</c>).
    /// </summary>
    /// <param name="invoice">Invoice.</param>
    /// <param name="creditMemoAdjusted">Adjust for credit memos (negative).</param>
    /// <returns>The open amount.</returns>
    private decimal? GetInvoiceOpenAmt(X_C_Invoice invoice, bool creditMemoAdjusted)
    {
        if (IsPaid(invoice))
        {
            return 0m;
        }

        //
        var openAmount = invoice.GrandTotal ?? 0m;
        //	Java's paymentDate branch is empty (Payment Discount / Payment Schedule are comments).
        var allocated = GetInvoiceAllocatedAmt(invoice, true); // Include Allocation processed
        if (allocated is decimal allocatedAmount)
        {
            openAmount = openAmount - Math.Abs(allocatedAmount);	//	is absolute
        }

        //
        if (!creditMemoAdjusted)
        {
            return openAmount;
        }

        if (IsCreditMemo(invoice))
        {
            return -openAmount;
        }

        return openAmount;
    }   //	getOpenAmt
}   //	AllocationAuto
