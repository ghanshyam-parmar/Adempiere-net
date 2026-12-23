using System.Data.Common;
using System;
using System.Collections.Generic;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Acct.Core;
using Compiere.Model.Cost;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Acct
{
    /// <summary>
    /// Post Allocation Documents.
    /// <code>
    /// Table:              C_AllocationHdr
    /// Document Types:     CMA
    /// </code>
    /// </summary>
    /// <remarks>
    /// <para>Line-for-line port of <c>org.compiere.acct.Doc_AllocationHdr</c> (1,116 Java lines), including the
    /// package-private helper class <see cref="Doc_AllocationTax"/> that lives in the same Java file.</para>
    /// <para>Substitutions and documented gaps:</para>
    /// <list type="bullet">
    /// <item><description><c>BigDecimal</c> → <see cref="decimal"/> (nullable <c>decimal?</c> wherever the Java value can
    /// be null, e.g. <c>MInvoice.getGrandTotal()</c>); amounts coming from <c>DocLine</c>/<c>FactLine</c> accessors are
    /// coalesced with <c>0m</c> exactly where the Java code would have relied on a non-null value.</description></item>
    /// <item><description><c>Env.ZERO</c> → <c>0m</c> (this port has no <c>Env.ZERO</c>; see the compiled
    /// <c>MAllocationHdr</c> remark), <c>new BigDecimal(x)</c> → <c>(decimal)x</c>,
    /// <c>RoundingMode.HALF_UP</c> → <see cref="MidpointRounding.AwayFromZero"/>,
    /// <c>BigDecimal.scale() &gt; precision</c> tests → unconditional rounding (the value is unchanged when the scale is
    /// already within the precision).</description></item>
    /// <item><description><c>MCashLine</c> is not ported: <c>isInterOrg</c> reads the cash line org with
    /// <c>SELECT AD_Org_ID FROM C_CashLine WHERE C_CashLine_ID=?</c> instead of constructing an <c>MCashLine</c>
    /// (same value, no new model class).</description></item>
    /// <item><description><c>DB.prepareStatement(sql)</c> + <c>setInt</c> → <c>DB.PrepareStatement(sql, [params], trxName)</c>;
    /// <c>ResultSet</c> → <see cref="System.Data.Common.DbDataReader"/>; <c>DB.close(rs, pstmt)</c> → <c>using</c>;
    /// <c>Level.SEVERE</c> → <see cref="LogLevel.Severe"/>.</description></item>
    /// <item><description>Java's <c>getClass()</c>-based class logger becomes <c>Log</c> from the base contract.</description></item>
    /// </list>
    /// <para>Base contract members relied on (written against the parallel <c>Compiere.Acct.Doc</c>/<c>DocLine</c>/
    /// <c>Fact</c>/<c>FactLine</c> ports; reconcile here if the base differs):</para>
    /// <list type="bullet">
    /// <item><description><c>protected Doc(MAcctSchema[] ass, Type clazz, DbDataReader rs, string? defaultDocumentType, string? trxName)</c> and the subclass ctor <c>(MAcctSchema[] ass, DbDataReader rs, string? trxName)</c> that <c>DocFactory</c> resolves reflectively
    /// — Java's ctor takes <c>Class, ResultSet, defaultDocumentType</c>; the default document type parameter is required
    /// because <c>C_AllocationHdr</c> has no <c>C_DocType_ID</c>.</description></item>
    /// <item><description>fields <c>p_lines</c> (<c>DocLine[]?</c>, alias <c>PLines</c>), <c>p_Error</c> (<c>string?</c>, alias <c>P_Error</c>), <c>log</c>
    /// (<c>CLogger</c>); members <c>GetPO()</c>, <c>GetCtx()</c>, <c>GetTrxName()</c>, <c>Get_ID()</c>,
    /// <c>GetAD_Org_ID()</c>, <c>GetAD_Client_ID()</c>, <c>GetDocumentType()</c>,
    /// <c>protected abstract string? LoadDocumentDetails()</c> plus the base <c>internal string? LoadDocumentDetailsInternal()</c> bridge (Java's same-package call to <c>Doc_Invoice.loadDocumentDetails()</c>),
    /// <c>GetBalance()</c>, <c>CreateFacts(MAcctSchema)</c>, <c>GetAccount(int, MAcctSchema)</c>,
    /// <c>SetDateDoc(DateTime?)</c>, <c>GetDateAcct()</c>, <c>SetAmount(int, decimal?)</c>, <c>GetAmount(int)</c>,
    /// <c>GetQty()</c>, <c>SetQty(decimal?)</c>, <c>SetC_Currency_ID(int)</c>, <c>GetC_Currency_ID()</c>,
    /// <c>SetC_BPartner_ID(int)</c>, <c>GetC_BPartner_ID()</c>, <c>SetC_BankAccount_ID(int)</c>,
    /// <c>GetC_BankAccount_ID()</c>, <c>SetC_CashBook_ID(int)</c>, <c>GetC_CashBook_ID()</c>,
    /// <c>SetIsMultiCurrency(bool)</c>, <c>IsInterOrg(MAcctSchema)</c> is private here, and the constants
    /// <c>DOCTYPE_Allocation</c>, <c>DOCTYPE_APPayment</c>, <c>ACCTTYPE_*</c>.</description></item>
    /// <item><description><c>Doc.Get(MAcctSchema[], int AD_Table_ID, int Record_ID, string? trxName)</c> static factory (returns <c>Doc?</c>, hence the nullable cast and <c>?.</c> calls);
    /// <c>Doc_Invoice.LoadDocumentDetailsInternal()</c>/<c>CreateFactCash(MAcctSchema, Fact, decimal?)</c>;
    /// <c>Doc_Order.GetCommitmentRelease(MAcctSchema, Doc, decimal?, int, decimal?)</c> (Java's package-protected
    /// static; the port exposes it as <c>internal static</c>, verified in <c>Doc_Order.cs</c>).</description></item>
    /// <item><description><c>Fact</c>: ctor <c>(Doc, MAcctSchema, string)</c>, <c>POST_Actual</c>,
    /// <c>CreateLine(DocLine?, MAccount?, int, decimal?, decimal?)</c>,
    /// <c>CreateLine(DocLine?, MAccount?, MAccount?, int, decimal?)</c>,
    /// <c>CreateLine(DocLine?, MAccount?, int, decimal?)</c>, <c>GetLines()</c>, <c>Remove(FactLine)</c>,
    /// <c>GetSourceBalance()</c>, <c>Get_TrxName()</c>.</description></item>
    /// <item><description><c>FactLine</c>: <c>GetAcctBalance()</c>, <c>GetSourceBalance()</c>, <c>GetAmtSourceDr()</c>,
    /// <c>GetAmtSourceCr()</c>, <c>SetAD_Org_ID(int)</c>, <c>SetDescription(string?)</c>, <c>GetAccount()</c>,
    /// and the dimension getters used by <c>EqualFactLineIDs</c> (<c>GetA_Asset_ID</c>, <c>GetAccount_ID</c>,
    /// <c>GetAD_Client_ID</c>, <c>GetAD_Org_ID</c>, <c>GetAD_OrgTrx_ID</c>, <c>GetC_AcctSchema_ID</c>,
    /// <c>GetC_Activity_ID</c>, <c>GetC_BPartner_ID</c>, <c>GetC_Campaign_ID</c>, <c>GetC_Currency_ID</c>,
    /// <c>GetC_LocFrom_ID</c>, <c>GetC_LocTo_ID</c>, <c>GetC_Period_ID</c>, <c>GetC_Project_ID</c>,
    /// <c>GetC_ProjectPhase_ID</c>, <c>GetC_ProjectTask_ID</c>, <c>GetC_SalesRegion_ID</c>, <c>GetC_SubAcct_ID</c>,
    /// <c>GetC_Tax_ID</c>, <c>GetC_UOM_ID</c>, <c>GetGL_Budget_ID</c>, <c>GetGL_Category_ID</c>,
    /// <c>GetM_Locator_ID</c>, <c>GetM_Product_ID</c>, <c>GetUserElement1_ID</c>, <c>GetUserElement2_ID</c>,
    /// <c>GetUser1_ID</c>..<c>GetUser4_ID</c>).</description></item>
    /// <item><description><c>DocLine_Allocation</c> (same batch): <c>GetC_Payment_ID()</c>, <c>GetC_Invoice_ID()</c>,
    /// <c>GetC_Order_ID()</c>, <c>GetC_CashLine_ID()</c>, <c>GetC_Charge_ID()</c>, <c>GetDiscountAmt()</c>,
    /// <c>GetWriteOffAmt()</c>, <c>GetOverUnderAmt()</c>, <c>GetInvoiceC_Currency_ID()</c>,
    /// <c>SetC_ConversionType_ID(int)</c>; base <c>DocLine</c>: <c>GetAmtSource()</c>, <c>GetC_BPartner_ID()</c>,
    /// <c>GetC_Currency_ID()</c>, <c>GetAD_Org_ID()</c>, <c>Get_ID()</c>,
    /// <c>GetChargeAccount(MAcctSchema, decimal?)</c>, <c>ToString()</c>.</description></item>
    /// </list>
    /// </remarks>
    public class Doc_AllocationHdr : Doc
    {
        /// <summary>Constructor.</summary>
        /// <param name="ass">Accounting schemata.</param>
        /// <param name="rs">Reader positioned on the <c>C_AllocationHdr</c> row.</param>
        /// <param name="trxName">Transaction.</param>
        public Doc_AllocationHdr(MAcctSchema[] ass, DbDataReader rs, string? trxName)
            : base(ass, typeof(MAllocationHdr), rs, DOCTYPE_Allocation, trxName)
        {
        }   //  Doc_Allocation

        /**	Tolerance G&amp;L				*/
        private const decimal TOLERANCE = 0.02m;
        /** Facts						*/
        private List<Fact>? m_facts;

        /// <summary>
        /// Load Specific Document Details.
        /// </summary>
        /// <returns>error message or null</returns>
        protected override string? LoadDocumentDetails()
        {
            var alloc = (MAllocationHdr)GetPO()!;
            SetDateDoc(alloc.DateTrx);
            //	Contained Objects
            PLines = LoadLines(alloc);
            return null;
        }   //  loadDocumentDetails

        /// <summary>
        /// Load Invoice Line.
        /// </summary>
        /// <param name="alloc">header</param>
        /// <returns>DocLine Array</returns>
        private DocLine[] LoadLines(MAllocationHdr alloc)
        {
            var list = new List<DocLine>();
            var lines = alloc.GetLines(false);
            for (var i = 0; i < lines.Length; i++)
            {
                var line = lines[i];
                var docLine = new DocLine_Allocation(line, this);

                //	Get Payment Conversion Rate
                if (line.C_Payment_ID != 0)
                {
                    var payment = new MPayment(GetCtx(), line.C_Payment_ID, GetTrxName());
                    var cConversionTypeId = payment.C_ConversionType_ID;
                    docLine.SetC_ConversionType_ID(cConversionTypeId);
                }
                //
                Log.Fine(docLine.ToString());
                list.Add(docLine);
            }

            //	Return Array
            return list.ToArray();
        }	//	loadLines

        /// <summary>
        /// Get Source Currency Balance - subtracts line and tax amounts from total - no rounding.
        /// </summary>
        /// <returns>positive amount, if total invoice is bigger than lines</returns>
        public override decimal GetBalance()
        {
            return 0m;
        }   //  getBalance

        /// <summary>
        /// Create Facts (the accounting logic) for CMA.
        /// <code>
        ///  AR_Invoice_Payment
        ///      UnAllocatedCash DR
        ///      or C_Prepayment
        ///      DiscountExp     DR
        ///      WriteOff        DR
        ///      Receivables             CR
        ///  AR_Invoice_Cash
        ///      CashTransfer    DR
        ///      DiscountExp     DR
        ///      WriteOff        DR
        ///      Receivables             CR
        ///
        ///  AP_Invoice_Payment
        ///      Liability       DR
        ///      DiscountRev             CR
        ///      WriteOff                CR
        ///      PaymentSelect           CR
        ///      or V_Prepayment
        ///  AP_Invoice_Cash
        ///      Liability       DR
        ///      DiscountRev             CR
        ///      WriteOff                CR
        ///      CashTransfer            CR
        ///  CashBankTransfer
        ///      -
        ///  ==============================
        ///  Realized Gain &amp; Loss
        /// 		AR/AP			DR		CR
        /// 		Realized G/L	DR		CR
        /// </code>
        /// Tax needs to be corrected for discount &amp; write-off; Currency gain &amp; loss is realized here.
        /// </summary>
        /// <param name="as_">accounting schema</param>
        /// <returns>Fact</returns>
        public override List<Fact>? CreateFacts(MAcctSchema as_)
        {
            var facts = new List<Fact>();
            m_facts = facts;

            //  create Fact Header
            var fact = new Fact(this, as_, Fact.POST_Actual);
            var factForRGL = new Fact(this, as_, Fact.POST_Actual); // dummy fact (not posted) to calculate Realized Gain & Loss
            var isInterOrg = IsInterOrg(as_);

            var pLines = PLines ?? Array.Empty<DocLine>();
            for (var i = 0; i < pLines.Length; i++)
            {
                var line = (DocLine_Allocation)pLines[i];
                SetC_BPartner_ID(line.GetC_BPartner_ID());

                //  CashBankTransfer - all references null and Discount/WriteOff = 0
                if (line.GetC_Payment_ID() != 0
                    && line.GetC_Invoice_ID() == 0 && line.GetC_Order_ID() == 0
                    && line.GetC_CashLine_ID() == 0 && line.GetC_BPartner_ID() == 0
                    && decimal.Zero.CompareTo(line.GetDiscountAmt() ?? 0m) == 0
                    && decimal.Zero.CompareTo(line.GetWriteOffAmt() ?? 0m) == 0)
                    continue;

                //	Receivables/Liability Amt
                var allocationSource = line.GetAmtSource()
                    + (line.GetDiscountAmt() ?? 0m)
                    + (line.GetWriteOffAmt() ?? 0m);
                var allocationSourceForRGL = allocationSource; // for realized gain & loss purposes
                decimal allocationAccounted = 0m;	// AR/AP balance corrected
                decimal allocationAccountedForRGL = 0m; // for realized gain & loss purposes

                FactLine? fl = null;
                FactLine? flForRGL = null;
                MAccount? bpAcct = null;		//	Liability/Receivables
                //
                MPayment? payment = null;
                if (line.GetC_Payment_ID() != 0)
                    payment = new MPayment(GetCtx(), line.GetC_Payment_ID(), GetTrxName());
                MInvoice? invoice = null;
                if (line.GetC_Invoice_ID() != 0)
                    invoice = new MInvoice(GetCtx(), line.GetC_Invoice_ID(), GetTrxName());

                //	No Invoice
                if (invoice is null)
                {
                    /**
                     * Adaxa: Paul
                     * Allocate to charges
                     */
                    if (line.GetC_Invoice_ID() == 0 && line.GetC_Payment_ID() == 0 && line.GetC_Charge_ID() != 0)
                    {
                        fl = fact.CreateLine(line, line.GetChargeAccount(as_, line.GetAmtSource()),
                            GetC_Currency_ID(), line.GetAmtSource());
                    }
                    //	Payment Only
                    else if (line.GetC_Invoice_ID() == 0 && line.GetC_Payment_ID() != 0)
                    {
                        if (line.GetAmtSource() >= 0m)
                            fl = fact.CreateLine(line, GetPaymentAcct(as_, line.GetC_Payment_ID()), GetC_Currency_ID(), line.GetAmtSource(), null);
                        else
                            fl = fact.CreateLine(line, GetPaymentAcct(as_, line.GetC_Payment_ID()), GetC_Currency_ID(), null, -line.GetAmtSource());

                        if (fl is not null && payment is not null)
                            fl.SetAD_Org_ID(payment.AD_Org_ID);
                    }
                    else
                    {
                        p_Error = "Cannot determine SO/PO";
                        Log.Log(LogLevel.Severe, "Cannot determine SO/PO");
                        return null;
                    }
                }
                //	Sales Invoice
                else if (invoice.isSOTrx())
                {
                    // Avoid usage of clearing accounts
                    // If both accounts Unallocated Cash and Receivable are equal
                    // then don't post

                    MAccount? acctUnallocatedCash = null;
                    if (line.GetC_Payment_ID() != 0)
                        acctUnallocatedCash = GetPaymentAcct(as_, line.GetC_Payment_ID());
                    else if (line.GetC_CashLine_ID() != 0)
                        acctUnallocatedCash = GetCashAcct(as_, line.GetC_CashLine_ID());
                    var acctReceivable = GetAccount(ACCTTYPE_C_Receivable, as_);

                    if (!(as_.IsPostIfClearingEqual == "Y") && acctUnallocatedCash is not null
                        && acctUnallocatedCash.Equals(acctReceivable) && !isInterOrg)
                    {
                        // if not using clearing accounts, then don't post amtsource
                        // change the allocationsource to be writeoff + discount
                        allocationSource = (line.GetDiscountAmt() ?? 0m) + (line.GetWriteOffAmt() ?? 0m);
                    }
                    else
                    {
                        // Normal behavior -- unchanged if using clearing accounts

                        //	Payment/Cash	DR
                        if (line.GetC_Payment_ID() != 0)
                        {
                            fl = fact.CreateLine(line, GetPaymentAcct(as_, line.GetC_Payment_ID()),
                                GetC_Currency_ID(), line.GetAmtSource(), null);
                            if (fl is not null && payment is not null)
                                fl.SetAD_Org_ID(payment.AD_Org_ID);
                        }
                        else if (line.GetC_CashLine_ID() != 0)
                        {
                            fl = fact.CreateLine(line, GetCashAcct(as_, line.GetC_CashLine_ID()),
                                GetC_Currency_ID(), line.GetAmtSource(), null);
                            var cashLineOrgId = DB.GetSQLValue(GetTrxName(),
                                "SELECT AD_Org_ID FROM C_CashLine WHERE C_CashLine_ID=?", line.GetC_CashLine_ID());
                            if (fl is not null && cashLineOrgId != 0)
                                fl.SetAD_Org_ID(cashLineOrgId);
                        }
                    }
                    // End Avoid usage of clearing accounts

                    //	Discount		DR
                    if (decimal.Zero.CompareTo(line.GetDiscountAmt() ?? 0m) != 0)
                    {
                        fl = fact.CreateLine(line, GetAccount(ACCTTYPE_DiscountExp, as_),
                            GetC_Currency_ID(), line.GetDiscountAmt(), null);
                        if (fl is not null && payment is not null)
                            fl.SetAD_Org_ID(payment.AD_Org_ID);
                    }
                    //	Write off		DR
                    if (decimal.Zero.CompareTo(line.GetWriteOffAmt() ?? 0m) != 0)
                    {
                        fl = fact.CreateLine(line, GetAccount(ACCTTYPE_WriteOff, as_),
                            GetC_Currency_ID(), line.GetWriteOffAmt(), null);
                        if (fl is not null && payment is not null)
                            fl.SetAD_Org_ID(payment.AD_Org_ID);
                    }

                    //	AR Invoice Amount	CR
                    if (as_.IsAccrual == "Y")
                    {
                        bpAcct = GetAccount(ACCTTYPE_C_Receivable, as_);
                        if (allocationSource >= 0m)
                            fl = fact.CreateLine(line, bpAcct, GetC_Currency_ID(), null, allocationSource);		//	payment currency
                        else
                            fl = fact.CreateLine(line, bpAcct, GetC_Currency_ID(), -allocationSource, null);		//	payment currency

                        if (fl is not null)
                            allocationAccounted = -(fl.GetAcctBalance());
                        if (fl is not null && invoice is not null)
                            fl.SetAD_Org_ID(invoice.AD_Org_ID);

                        // for Realized Gain & Loss
                        flForRGL = factForRGL.CreateLine(line, bpAcct,
                            GetC_Currency_ID(), null, allocationSourceForRGL);		//	payment currency
                        if (flForRGL is not null)
                            allocationAccountedForRGL = -(flForRGL.GetAcctBalance());
                    }
                    else	//	Cash Based
                    {
                        allocationAccounted = CreateCashBasedAcct(as_, fact, invoice, allocationSource) ?? 0m;
                        allocationAccountedForRGL = allocationAccounted;
                    }
                }
                //	Purchase Invoice
                else
                {
                    // Avoid usage of clearing accounts
                    // If both accounts Payment Select and Liability are equal
                    // then don't post

                    MAccount? acctPaymentSelect = null;
                    if (line.GetC_Payment_ID() != 0)
                        acctPaymentSelect = GetPaymentAcct(as_, line.GetC_Payment_ID());
                    else if (line.GetC_CashLine_ID() != 0)
                        acctPaymentSelect = GetCashAcct(as_, line.GetC_CashLine_ID());
                    var acctLiability = GetAccount(ACCTTYPE_V_Liability, as_);
                    var isUsingClearing = true;

                    // Save original allocation source for realized gain & loss purposes
                    allocationSourceForRGL = -allocationSourceForRGL;

                    if (!(as_.IsPostIfClearingEqual == "Y") && acctPaymentSelect is not null
                        && acctPaymentSelect.Equals(acctLiability) && !isInterOrg)
                    {
                        // if not using clearing accounts, then don't post amtsource
                        // change the allocationsource to be writeoff + discount
                        allocationSource = (line.GetDiscountAmt() ?? 0m) + (line.GetWriteOffAmt() ?? 0m);
                        isUsingClearing = false;
                    }
                    // End Avoid usage of clearing accounts

                    allocationSource = -allocationSource;	//	allocation is negative
                    //	AP Invoice Amount	DR
                    if (as_.IsAccrual == "Y")
                    {
                        bpAcct = GetAccount(ACCTTYPE_V_Liability, as_);
                        if (allocationSource >= 0m)
                            fl = fact.CreateLine(line, bpAcct, GetC_Currency_ID(), allocationSource, null);		//	payment currency
                        else
                            fl = fact.CreateLine(line, bpAcct, GetC_Currency_ID(), null, -allocationSource);		//	payment currency

                        if (fl is not null)
                            allocationAccounted = fl.GetAcctBalance();
                        if (fl is not null && invoice is not null)
                            fl.SetAD_Org_ID(invoice.AD_Org_ID);

                        // for Realized Gain & Loss
                        flForRGL = factForRGL.CreateLine(line, bpAcct,
                            GetC_Currency_ID(), allocationSourceForRGL, null);		//	payment currency
                        if (flForRGL is not null)
                            allocationAccountedForRGL = flForRGL.GetAcctBalance();
                    }
                    else	//	Cash Based
                    {
                        allocationAccounted = CreateCashBasedAcct(as_, fact, invoice, allocationSource) ?? 0m;
                        allocationAccountedForRGL = allocationAccounted;
                    }

                    //	Discount		CR
                    if (decimal.Zero.CompareTo(line.GetDiscountAmt() ?? 0m) != 0)
                    {
                        fl = fact.CreateLine(line, GetAccount(ACCTTYPE_DiscountRev, as_),
                            GetC_Currency_ID(), null, -(line.GetDiscountAmt() ?? 0m));
                        if (fl is not null && payment is not null)
                            fl.SetAD_Org_ID(payment.AD_Org_ID);
                    }
                    //	Write off		CR
                    if (decimal.Zero.CompareTo(line.GetWriteOffAmt() ?? 0m) != 0)
                    {
                        fl = fact.CreateLine(line, GetAccount(ACCTTYPE_WriteOff, as_),
                            GetC_Currency_ID(), null, -(line.GetWriteOffAmt() ?? 0m));
                        if (fl is not null && payment is not null)
                            fl.SetAD_Org_ID(payment.AD_Org_ID);
                    }
                    //	Payment/Cash	CR
                    if (isUsingClearing && line.GetC_Payment_ID() != 0) // Avoid usage of clearing accounts
                    {
                        fl = fact.CreateLine(line, GetPaymentAcct(as_, line.GetC_Payment_ID()),
                            GetC_Currency_ID(), null, -line.GetAmtSource());
                        if (fl is not null && payment is not null)
                            fl.SetAD_Org_ID(payment.AD_Org_ID);
                    }
                    else if (isUsingClearing && line.GetC_CashLine_ID() != 0) // Avoid usage of clearing accounts
                    {
                        fl = fact.CreateLine(line, GetCashAcct(as_, line.GetC_CashLine_ID()),
                            GetC_Currency_ID(), null, -line.GetAmtSource());
                        var cashLineOrgId = DB.GetSQLValue(GetTrxName(),
                            "SELECT AD_Org_ID FROM C_CashLine WHERE C_CashLine_ID=?", line.GetC_CashLine_ID());
                        if (fl is not null && cashLineOrgId != 0)
                            fl.SetAD_Org_ID(cashLineOrgId);
                    }
                }

                //	VAT Tax Correction
                if (invoice is not null && as_.IsTaxCorrection())
                {
                    decimal taxCorrectionAmt = 0m;
                    if (as_.IsTaxCorrectionDiscount())
                        taxCorrectionAmt = line.GetDiscountAmt() ?? 0m;
                    if (as_.IsTaxCorrectionWriteOff())
                        taxCorrectionAmt += line.GetWriteOffAmt() ?? 0m;
                    //
                    if (taxCorrectionAmt != 0m)
                    {
                        if (!CreateTaxCorrection(as_, fact, line,
                            GetAccount(invoice.isSOTrx() ? ACCTTYPE_DiscountExp : ACCTTYPE_DiscountRev, as_),
                            GetAccount(ACCTTYPE_WriteOff, as_), invoice.isSOTrx()))
                        {
                            p_Error = "Cannot create Tax correction";
                            return null;
                        }
                    }
                }

                //	Realized Gain & Loss
                if (invoice is not null
                    && (GetC_Currency_ID() != as_.C_Currency_ID			//	payment allocation in foreign currency
                        || GetC_Currency_ID() != line.GetInvoiceC_Currency_ID()))	//	allocation <> invoice currency
                {
                    p_Error = CreateRealizedGainLoss(line, as_, fact, bpAcct, invoice,
                        allocationSource, allocationAccounted);
                    if (p_Error is not null)
                        return null;
                }

            }	//	for all lines

            // FR [ 1840016 ] Avoid usage of clearing accounts - subject to C_AcctSchema.IsPostIfClearingEqual
            if (!(as_.IsPostIfClearingEqual == "Y") && pLines.Length > 0 && !isInterOrg)
            {
                var allEquals = true;
                // more than one line (i.e. crossing one payment+ with a payment-, or an invoice against a credit memo)
                // verify if the sum of all facts is zero net
                var factLines = fact.GetLines();
                decimal netBalance = 0m;
                FactLine? prevFactLine = null;
                foreach (var factLine in factLines)
                {
                    netBalance = netBalance + (factLine.GetAmtSourceDr() ?? 0m) - (factLine.GetAmtSourceCr() ?? 0m);
                    if (prevFactLine is not null)
                    {
                        if (!EqualFactLineIDs(prevFactLine, factLine))
                        {
                            allEquals = false;
                            break;
                        }
                    }
                    prevFactLine = factLine;
                }
                if (netBalance.CompareTo(decimal.Zero) == 0 && allEquals)
                {
                    // delete the postings
                    foreach (var factLine in factLines)
                        fact.Remove(factLine);
                }
            }

            //	reset line info
            SetC_BPartner_ID(0);
            //
            facts.Add(fact);
            return facts;
        }   //  createFact

        /// <summary>Verify if the posting involves two or more organizations.</summary>
        /// <returns>true if there are more than one org involved on the posting</returns>
        private bool IsInterOrg(MAcctSchema as_)
        {
            var elementOrg = as_.GetAcctSchemaElement(MAcctSchemaElement.ELEMENTTYPE_Organization);
            if (elementOrg is null || elementOrg.IsBalanced != "Y")
            {
                // no org element or not need to be balanced
                return false;
            }

            var pLines = PLines ?? Array.Empty<DocLine>();
            if (pLines.Length <= 0)
            {
                // no lines
                return false;
            }

            var startorg = pLines[0].GetAD_Org_ID();
            // validate if the allocation involves more than one org
            for (var i = 0; i < pLines.Length; i++)
            {
                var line = (DocLine_Allocation)pLines[i];
                var orgpayment = startorg;
                if (line.GetC_Payment_ID() != 0)
                {
                    var payment = new MPayment(GetCtx(), line.GetC_Payment_ID(), GetTrxName());
                    orgpayment = payment.AD_Org_ID;
                }
                var orginvoice = startorg;
                if (line.GetC_Invoice_ID() != 0)
                {
                    var invoice = new MInvoice(GetCtx(), line.GetC_Invoice_ID(), GetTrxName());
                    orginvoice = invoice.AD_Org_ID;
                }
                var orgcashline = startorg;
                if (line.GetC_CashLine_ID() != 0)
                {
                    //	Substitution: MCashLine is not ported; same column read.
                    orgcashline = DB.GetSQLValue(GetTrxName(),
                        "SELECT AD_Org_ID FROM C_CashLine WHERE C_CashLine_ID=?", line.GetC_CashLine_ID());
                }
                var orgorder = startorg;
                if (line.GetC_Order_ID() != 0)
                {
                    var order = new MOrder(GetCtx(), line.GetC_Order_ID(), GetTrxName());
                    orgorder = order.AD_Org_ID;
                }

                if (line.GetAD_Org_ID() != startorg
                    || orgpayment != startorg
                    || orginvoice != startorg
                    || orgcashline != startorg
                    || orgorder != startorg)
                    return true;
            }

            return false;
        }

        /// <summary>
        /// Compare the dimension ID's from two factlines.
        /// </summary>
        /// <param name="prevFactLine">previous fact line</param>
        /// <param name="factLine">current fact line</param>
        /// <returns>boolean indicating if both dimension ID's are equal</returns>
        private bool EqualFactLineIDs(FactLine prevFactLine, FactLine factLine)
        {
            return factLine.GetA_Asset_ID() == prevFactLine.GetA_Asset_ID()
                   && factLine.GetAccount_ID() == prevFactLine.GetAccount_ID()
                   && factLine.GetAD_Client_ID() == prevFactLine.GetAD_Client_ID()
                   && factLine.GetAD_Org_ID() == prevFactLine.GetAD_Org_ID()
                   && factLine.GetAD_OrgTrx_ID() == prevFactLine.GetAD_OrgTrx_ID()
                   && factLine.GetC_AcctSchema_ID() == prevFactLine.GetC_AcctSchema_ID()
                   && factLine.GetC_Activity_ID() == prevFactLine.GetC_Activity_ID()
                   && factLine.GetC_BPartner_ID() == prevFactLine.GetC_BPartner_ID()
                   && factLine.GetC_Campaign_ID() == prevFactLine.GetC_Campaign_ID()
                   && factLine.GetC_Currency_ID() == prevFactLine.GetC_Currency_ID()
                   && factLine.GetC_LocFrom_ID() == prevFactLine.GetC_LocFrom_ID()
                   && factLine.GetC_LocTo_ID() == prevFactLine.GetC_LocTo_ID()
                   && factLine.GetC_Period_ID() == prevFactLine.GetC_Period_ID()
                   && factLine.GetC_Project_ID() == prevFactLine.GetC_Project_ID()
                   && factLine.GetC_ProjectPhase_ID() == prevFactLine.GetC_ProjectPhase_ID()
                   && factLine.GetC_ProjectTask_ID() == prevFactLine.GetC_ProjectTask_ID()
                   && factLine.GetC_SalesRegion_ID() == prevFactLine.GetC_SalesRegion_ID()
                   && factLine.GetC_SubAcct_ID() == prevFactLine.GetC_SubAcct_ID()
                   && factLine.GetC_Tax_ID() == prevFactLine.GetC_Tax_ID()
                   && factLine.GetC_UOM_ID() == prevFactLine.GetC_UOM_ID()
                   && factLine.GetGL_Budget_ID() == prevFactLine.GetGL_Budget_ID()
                   && factLine.GetGL_Category_ID() == prevFactLine.GetGL_Category_ID()
                   && factLine.GetM_Locator_ID() == prevFactLine.GetM_Locator_ID()
                   && factLine.GetM_Product_ID() == prevFactLine.GetM_Product_ID()
                   && factLine.GetUserElement1_ID() == prevFactLine.GetUserElement1_ID()
                   && factLine.GetUserElement2_ID() == prevFactLine.GetUserElement2_ID()
                   && factLine.GetUser1_ID() == prevFactLine.GetUser1_ID()
                   && factLine.GetUser2_ID() == prevFactLine.GetUser2_ID()
                   && factLine.GetUser3_ID() == prevFactLine.GetUser3_ID()
                   && factLine.GetUser4_ID() == prevFactLine.GetUser4_ID();
        }

        /// <summary>
        /// Create Cash Based Acct.
        /// </summary>
        /// <param name="as_">accounting schema</param>
        /// <param name="fact">fact</param>
        /// <param name="invoice">invoice</param>
        /// <param name="allocationSource">allocation amount (incl discount, writeoff)</param>
        /// <returns>Accounted Amt</returns>
        private decimal? CreateCashBasedAcct(MAcctSchema as_, Fact fact, MInvoice invoice,
            decimal allocationSource)
        {
            decimal allocationAccounted = 0m;
            //	Multiplier
            var percent = (double)(invoice.GrandTotal ?? 0m) / (double)allocationSource;
            if (percent > 0.99 && percent < 1.01)
                percent = 1.0;
            Log.Config("Multiplier=" + percent + " - GrandTotal=" + invoice.GrandTotal
                + " - Allocation Source=" + allocationSource);

            //	Get Invoice Postings
            var docInvoice = (Doc_Invoice?)Doc.Get(new[] { as_ },
                X_C_Invoice.Table_ID, invoice.C_Invoice_ID, GetTrxName());
            docInvoice?.LoadDocumentDetailsInternal();
            allocationAccounted = docInvoice?.CreateFactCash(as_, fact, (decimal)percent) ?? 0m;
            Log.Config("Allocation Accounted=" + allocationAccounted);

            //	Cash Based Commitment Release
            if (as_.IsCreatePOCommitment() && !invoice.isSOTrx())
            {
                var lines = invoice.getLines();
                for (var i = 0; i < lines.Length; i++)
                {
                    var factC = Doc_Order.GetCommitmentRelease(as_, this,
                        lines[i].QtyInvoiced, lines[i].C_InvoiceLine_ID, (decimal)percent);
                    if (factC is null)
                        return null;
                    m_facts!.Add(factC);
                }
            }	//	Commitment

            return allocationAccounted;
        }	//	createCashBasedAcct

        /// <summary>
        /// Get Payment (Unallocated Payment or Payment Selection) Acct of Bank Account.
        /// </summary>
        /// <param name="as_">accounting schema</param>
        /// <param name="paymentId">payment</param>
        /// <returns>acct</returns>
        private MAccount? GetPaymentAcct(MAcctSchema as_, int paymentId)
        {
            SetC_BankAccount_ID(0);
            //	Doc.ACCTTYPE_UnallocatedCash (AR) or C_Prepayment
            //	or Doc.ACCTTYPE_PaymentSelect (AP) or V_Prepayment
            var accountType = ACCTTYPE_UnallocatedCash;
            //
            const string sql = "SELECT p.C_BankAccount_ID, d.DocBaseType, p.IsReceipt, p.IsPrepayment, p.IsUnidentifiedPayment "
                               + "FROM C_Payment p INNER JOIN C_DocType d ON (p.C_DocType_ID=d.C_DocType_ID) "
                               + "WHERE C_Payment_ID=?";
            try
            {
                using var pstmt = DB.PrepareStatement(sql, [paymentId], GetTrxName());
                using var rs = pstmt.ExecuteReader();
                if (rs.Read())
                {
                    SetC_BankAccount_ID(rs.GetInt32(0));
                    if ("Y".Equals(rs.IsDBNull(4) ? null : rs.GetString(4)))
                    {
                        accountType = ACCTTYPE_BankUnidentified;
                    }
                    else
                    {
                        if (DOCTYPE_APPayment.Equals(rs.IsDBNull(1) ? null : rs.GetString(1)))
                            accountType = ACCTTYPE_PaymentSelect;
                        //	Prepayment
                        if ("Y".Equals(rs.IsDBNull(3) ? null : rs.GetString(3)))	// Prepayment
                        {
                            if ("Y".Equals(rs.IsDBNull(2) ? null : rs.GetString(2)))	//	Receipt
                                accountType = ACCTTYPE_C_Prepayment;
                            else
                                accountType = ACCTTYPE_V_Prepayment;
                        }
                    }
                }
            }
            catch (Exception e)
            {
                Log.Log(LogLevel.Severe, sql, e);
            }
            //
            if (GetC_BankAccount_ID() <= 0)
            {
                Log.Log(LogLevel.Severe, "NONE for C_Payment_ID=" + paymentId);
                return null;
            }
            return GetAccount(accountType, as_);
        }	//	getPaymentAcct

        /// <summary>
        /// Get Cash (Transfer) Acct of CashBook.
        /// </summary>
        /// <param name="as_">accounting schema</param>
        /// <param name="cCashLineId">C_CashLine_ID</param>
        /// <returns>acct</returns>
        private MAccount? GetCashAcct(MAcctSchema as_, int cCashLineId)
        {
            const string sql = "SELECT c.C_CashBook_ID "
                               + "FROM C_Cash c, C_CashLine cl "
                               + "WHERE c.C_Cash_ID=cl.C_Cash_ID AND cl.C_CashLine_ID=?";
            SetC_CashBook_ID(DB.GetSQLValue(null, sql, cCashLineId));
            if (GetC_CashBook_ID() <= 0)
            {
                Log.Log(LogLevel.Severe, "NONE for C_CashLine_ID=" + cCashLineId);
                return null;
            }
            return GetAccount(ACCTTYPE_CashTransfer, as_);
        }	//	getCashAcct

        /// <summary>
        /// Create Realized Gain &amp; Loss. Compares the Accounted Amount of the Invoice to the Accounted Amount of the
        /// Allocation.
        /// </summary>
        /// <param name="line">allocation line</param>
        /// <param name="acctSchema">accounting schema</param>
        /// <param name="fact">fact</param>
        /// <param name="account">account</param>
        /// <param name="invoice">invoice</param>
        /// <param name="allocationSource">source amt</param>
        /// <param name="allocationAccounted">acct amt</param>
        /// <returns>Error Message or null if OK</returns>
        private string? CreateRealizedGainLoss(DocLine line, MAcctSchema acctSchema, Fact fact, MAccount? account,
            MInvoice invoice, decimal allocationSource, decimal allocationAccounted)
        {
            decimal? invoiceSource;
            decimal? invoiceAccounted;
            //
            var sql = "SELECT "
                      + (invoice.isSOTrx()
                          ? "SUM(AmtSourceDr), SUM(AmtAcctDr)"	//	so
                          : "SUM(AmtSourceCr), SUM(AmtAcctCr)")	// po
                      + " FROM Fact_Acct "
                      + "WHERE AD_Table_ID=318 AND Record_ID=?"	//	Invoice
                      + " AND C_AcctSchema_ID=?"
                      + " AND PostingType='A'";
            //AND C_Currency_ID=102
            try
            {
                using var pstmt = DB.PrepareStatement(sql, [invoice.C_Invoice_ID, acctSchema.C_AcctSchema_ID], GetTrxName());
                using var rs = pstmt.ExecuteReader();
                if (rs.Read())
                {
                    invoiceSource = rs.IsDBNull(0) ? null : rs.GetDecimal(0);
                    invoiceAccounted = rs.IsDBNull(1) ? null : rs.GetDecimal(1);
                }
                else
                {
                    invoiceSource = null;
                    invoiceAccounted = null;
                }
            }
            catch (Exception e)
            {
                Log.Log(LogLevel.Severe, sql, e);
                invoiceSource = null;
                invoiceAccounted = null;
            }
            // 	Requires that Invoice is Posted
            if (invoiceSource is null || invoiceAccounted is null)
                return "Gain/Loss - Invoice not posted yet";
            var invoiceSourceAmt = invoiceSource ?? 0m;
            var invoiceAccountedAmt = invoiceAccounted ?? 0m;
            //
            var description = "Invoice=(" + invoice.C_Currency_ID + ")" + invoiceSource + "/" + invoiceAccounted
                              + " - Allocation=(" + GetC_Currency_ID() + ")" + allocationSource + "/" + allocationAccounted;
            Log.Fine(description);
            //	Allocation not Invoice Currency
            if (GetC_Currency_ID() != invoice.C_Currency_ID)
            {
                var allocationSourceNew = MConversionRate.Convert(GetCtx(),
                    allocationSource, GetC_Currency_ID(),
                    invoice.C_Currency_ID, GetDateAcct(),
                    invoice.C_ConversionType_ID, invoice.AD_Client_ID, invoice.AD_Org_ID);
                if (allocationSourceNew is null)
                    return "Gain/Loss - No Conversion from Allocation->Invoice";
                var d2 = "Allocation=(" + GetC_Currency_ID() + ")" + allocationSource
                         + "->(" + invoice.C_Currency_ID + ")" + allocationSourceNew;
                Log.Fine(d2);
                description += " - " + d2;
                allocationSource = allocationSourceNew ?? 0m;
            }

            decimal acctDifference;	//	gain is negative
            //	Full Payment in currency
            if (allocationSource.CompareTo(invoiceSourceAmt) == 0)
            {
                acctDifference = invoiceAccountedAmt - allocationAccounted;	//	gain is negative
                var d2 = "(full) = " + acctDifference;
                Log.Fine(d2);
                description += " - " + d2;
            }
            else	//	partial or MC
            {
                //	percent of total payment
                var multiplier = (double)allocationSource / (double)invoiceSourceAmt;
                //	Reduce Orig Invoice Accounted
                var reducedInvoiceAccounted = invoiceAccountedAmt * (decimal)multiplier;
                //	Difference based on percentage of Orig Invoice
                acctDifference = reducedInvoiceAccounted - allocationAccounted;	//	gain is negative
                //	ignore Tolerance
                if (Math.Abs(acctDifference) < TOLERANCE)
                    acctDifference = 0m;
                //	Round
                var precision = acctSchema.GetStdPrecision();
                acctDifference = Math.Round(acctDifference, precision, MidpointRounding.AwayFromZero);
                var d2 = "(partial) = " + acctDifference + " - Multiplier=" + multiplier;
                Log.Fine(d2);
                description += " - " + d2;
            }

            if (acctDifference == 0m)
            {
                Log.Fine("No Difference");
                return null;
            }

            var gain = MAccount.GetValidCombination(acctSchema.GetCtx(),
                acctSchema.GetAcctSchemaDefault().GetRealizedGain_Acct(acctSchema.C_Currency_ID), GetTrxName());
            var loss = MAccount.GetValidCombination(acctSchema.GetCtx(),
                acctSchema.GetAcctSchemaDefault().GetRealizedLoss_Acct(acctSchema.C_Currency_ID), GetTrxName());
            //
            if (invoice.isSOTrx())
            {
                var fl = fact.CreateLine(line, loss, gain,
                    acctSchema.C_Currency_ID, acctDifference);
                fl?.SetDescription(description);
                fact.CreateLine(line, account,
                    acctSchema.C_Currency_ID, -acctDifference);
                fl?.SetDescription(description);
            }
            else
            {
                fact.CreateLine(line, account,
                    acctSchema.C_Currency_ID, acctDifference);
                //	Java assigns the returned line to an unused local here; the call is the only effect.
                fact.CreateLine(line, loss, gain,
                    acctSchema.C_Currency_ID, -acctDifference);
            }
            return null;
        }	//	createRealizedGainLoss

        /// <summary>
        /// Create Tax Correction. Requirement: Adjust the tax amount, if you did not receive the full amount of the
        /// invoice (payment discount, write-off). Applies to many countries with VAT.
        /// Example: Invoice: Net $100 + Tax1 $15 + Tax2 $5 = Total $120; Payment: $115 (i.e. $5 underpayment);
        /// Tax Adjustment = Tax1 = 0.63 (15/120*5) Tax2 = 0.21 (5/120/5).
        /// </summary>
        /// <param name="as_">accounting schema</param>
        /// <param name="fact">fact</param>
        /// <param name="line">Allocation line</param>
        /// <param name="discountAccount">discount acct</param>
        /// <param name="writeOffAccoint">write off acct</param>
        /// <param name="isSOTrx">sales trx</param>
        /// <returns>true if created</returns>
        private bool CreateTaxCorrection(MAcctSchema as_, Fact fact,
            DocLine_Allocation line,
            MAccount? discountAccount, MAccount? writeOffAccoint, bool isSOTrx)
        {
            Log.Info(line.ToString());
            decimal discount = 0m;
            if (as_.IsTaxCorrectionDiscount())
                discount = line.GetDiscountAmt() ?? 0m;
            decimal writeOff = 0m;
            if (as_.IsTaxCorrectionWriteOff())
                writeOff = line.GetWriteOffAmt() ?? 0m;

            var tax = new Doc_AllocationTax(
                discountAccount, discount, writeOffAccoint, writeOff, isSOTrx);

            //	Get Source Amounts with account
            const string sql = "SELECT * "
                               + "FROM Fact_Acct "
                               + "WHERE AD_Table_ID=318 AND Record_ID=?"	//	Invoice
                               + " AND C_AcctSchema_ID=?"
                               + " AND Line_ID IS NULL";	//	header lines like tax or total
            try
            {
                using var pstmt = DB.PrepareStatement(sql, [line.GetC_Invoice_ID(), as_.C_AcctSchema_ID], GetTrxName());
                using var rs = pstmt.ExecuteReader();
                while (rs.Read())
                    tax.AddInvoiceFact(new MFactAcct(GetCtx(), rs, fact.Get_TrxName()));
            }
            catch (Exception e)
            {
                Log.Log(LogLevel.Severe, sql, e);
            }
            //	Invoice Not posted
            if (tax.GetLineCount() == 0)
            {
                Log.Warning("Invoice not posted yet - " + line);
                return false;
            }
            //	size = 1 if no tax
            if (tax.GetLineCount() < 2)
                return true;
            return tax.CreateEntries(as_, fact, line);
        }	//	createTaxCorrection
    }   //  Doc_Allocation

    /// <summary>
    /// Allocation Document Tax Handing.
    /// </summary>
    /// <remarks>
    /// Port of the package-private <c>Doc_AllocationTax</c> class in <c>Doc_AllocationHdr.java</c> (lines 913-1116).
    /// Substitutions: <c>BigDecimal</c> → <see cref="decimal"/>, <c>MFactAcct.getAmtSourceDr()/getAmtSourceCr()</c> →
    /// generated properties <c>AmtSourceDr</c>/<c>AmtSourceCr</c> (<c>decimal?</c>, coalesced with <c>0m</c>),
    /// <c>MFactAcct.getMAccount()</c> → <c>GetMAccount()</c> (nullable),
    /// <c>RoundingMode.HALF_UP</c> → <see cref="MidpointRounding.AwayFromZero"/>.
    /// </remarks>
    internal class Doc_AllocationTax
    {
        /// <summary>
        /// Allocation Tax Adjustment.
        /// </summary>
        /// <param name="discountAccount">discount acct</param>
        /// <param name="discountAmt">discount amt</param>
        /// <param name="writeOffAccount">write off acct</param>
        /// <param name="writeOffAmt">write off amt</param>
        /// <param name="isSOTrx">sales trx</param>
        public Doc_AllocationTax(MAccount? discountAccount, decimal discountAmt,
            MAccount? writeOffAccount, decimal writeOffAmt, bool isSOTrx)
        {
            m_DiscountAccount = discountAccount;
            m_DiscountAmt = discountAmt;
            m_WriteOffAccount = writeOffAccount;
            m_WriteOffAmt = writeOffAmt;
            m_IsSOTrx = isSOTrx;
        }	//	Doc_AllocationTax

        private static readonly CLogger s_log = CLogger.GetCLogger(typeof(Doc_AllocationTax));

        private readonly MAccount? m_DiscountAccount;
        private readonly decimal m_DiscountAmt;
        private readonly MAccount? m_WriteOffAccount;
        private readonly decimal m_WriteOffAmt;
        private readonly bool m_IsSOTrx;

        private readonly List<MFactAcct> m_facts = new();
        private int m_totalIndex = 0;

        /// <summary>
        /// Add Invoice Fact Line.
        /// </summary>
        /// <param name="fact">fact line</param>
        public void AddInvoiceFact(MFactAcct fact)
        {
            m_facts.Add(fact);
        }	//	addInvoiceLine

        /// <summary>
        /// Get Line Count.
        /// </summary>
        /// <returns>number of lines</returns>
        public int GetLineCount()
        {
            return m_facts.Count;
        }	//	getLineCount

        /// <summary>
        /// Create Accounting Entries.
        /// </summary>
        /// <param name="as_">account schema</param>
        /// <param name="fact">fact to add lines</param>
        /// <param name="line">line</param>
        /// <returns>true if created</returns>
        public bool CreateEntries(MAcctSchema as_, Fact fact, DocLine line)
        {
            //	get total index (the Receivables/Liabilities line)
            decimal total = 0m;
            for (var i = 0; i < m_facts.Count; i++)
            {
                var factAcct = m_facts[i];
                if ((factAcct.AmtSourceDr ?? 0m).CompareTo(total) > 0)
                {
                    total = factAcct.AmtSourceDr ?? 0m;
                    m_totalIndex = i;
                }
                if ((factAcct.AmtSourceCr ?? 0m).CompareTo(total) > 0)
                {
                    total = factAcct.AmtSourceCr ?? 0m;
                    m_totalIndex = i;
                }
            }

            var totalFactAcct = m_facts[m_totalIndex];
            s_log.Info("Total Invoice = " + total + " - " + totalFactAcct);
            var precision = as_.GetStdPrecision();
            for (var i = 0; i < m_facts.Count; i++)
            {
                //	No Tax Line
                if (i == m_totalIndex)
                    continue;

                var factAcct = m_facts[i];
                s_log.Info(i + ": " + factAcct);

                //	Create Tax Account
                var taxAcct = factAcct.GetMAccount();
                if (taxAcct is null || taxAcct.GetID() == 0)
                {
                    s_log.Severe("Tax Account not found/created");
                    return false;
                }

                //	Discount Amount
                if (m_DiscountAmt != 0m)
                {
                    //	Original Tax is DR - need to correct it CR
                    if (decimal.Zero.CompareTo(factAcct.AmtSourceDr ?? 0m) != 0)
                    {
                        var amount = CalcAmount(factAcct.AmtSourceDr ?? 0m,
                            total, m_DiscountAmt, precision);
                        if (amount != 0m)
                        {
                            //for sales actions
                            if (m_IsSOTrx)
                            {
                                fact.CreateLine(line, m_DiscountAccount,
                                    as_.C_Currency_ID, amount, null);
                                fact.CreateLine(line, taxAcct,
                                    as_.C_Currency_ID, null, amount);
                            }
                            else
                            {
                                //for purchase actions
                                fact.CreateLine(line, m_DiscountAccount,
                                    as_.C_Currency_ID, -amount, null);
                                fact.CreateLine(line, taxAcct,
                                    as_.C_Currency_ID, null, -amount);
                            }
                        }
                    }
                    //	Original Tax is CR - need to correct it DR
                    else
                    {
                        var amount = CalcAmount(factAcct.AmtSourceCr ?? 0m,
                            total, m_DiscountAmt, precision);
                        if (amount != 0m)
                        {
                            //						for sales actions
                            if (m_IsSOTrx)
                            {
                                fact.CreateLine(line, taxAcct,
                                    as_.C_Currency_ID, amount, null);
                                fact.CreateLine(line, m_DiscountAccount,
                                    as_.C_Currency_ID, null, amount);
                            }
                            else
                            {
                                fact.CreateLine(line, taxAcct,
                                    as_.C_Currency_ID, -amount, null);
                                fact.CreateLine(line, m_DiscountAccount,
                                    as_.C_Currency_ID, null, -amount);
                            }
                        }
                    }
                }	//	Discount

                //	WriteOff Amount
                if (m_WriteOffAmt != 0m)
                {
                    //	Original Tax is DR - need to correct it CR
                    if (decimal.Zero.CompareTo(factAcct.AmtSourceDr ?? 0m) != 0)
                    {
                        var amount = CalcAmount(factAcct.AmtSourceDr ?? 0m,
                            total, m_WriteOffAmt, precision);
                        if (amount != 0m)
                        {
                            fact.CreateLine(line, m_WriteOffAccount,
                                as_.C_Currency_ID, amount, null);
                            fact.CreateLine(line, taxAcct,
                                as_.C_Currency_ID, null, amount);
                        }
                    }
                    //	Original Tax is CR - need to correct it DR
                    else
                    {
                        var amount = CalcAmount(factAcct.AmtSourceCr ?? 0m,
                            total, m_WriteOffAmt, precision);
                        if (amount != 0m)
                        {
                            fact.CreateLine(line, taxAcct,
                                as_.C_Currency_ID, amount, null);
                            fact.CreateLine(line, m_WriteOffAccount,
                                as_.C_Currency_ID, null, amount);
                        }
                    }
                }	//	WriteOff
            }	//	for all lines
            return true;
        }	//	createEntries

        /// <summary>
        /// Calc Amount tax / total * amt.
        /// </summary>
        /// <param name="tax">tax</param>
        /// <param name="total">total</param>
        /// <param name="amt">reduction amt</param>
        /// <param name="precision">precision</param>
        /// <returns>tax / total * amt</returns>
        private decimal CalcAmount(decimal tax, decimal total, decimal amt, int precision)
        {
            s_log.Fine("Amt=" + amt + " - Total=" + total + ", Tax=" + tax);
            if (tax == 0m
                || total == 0m
                || amt == 0m)
                return 0m;
            //
            var multiplier = Math.Round(tax / total, 10, MidpointRounding.AwayFromZero);
            var retValue = multiplier * amt;
            retValue = Math.Round(retValue, precision, MidpointRounding.AwayFromZero);
            s_log.Fine(retValue + " (Mult=" + multiplier + "(Prec=" + precision + ")");
            return retValue;
        }	//	calcAmount
    }	//	Doc_AllocationTax
}
