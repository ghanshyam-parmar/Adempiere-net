using System.Data.Common;
using System;
using System.Collections.Generic;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Acct.Core;
using Compiere.Model.Cost;
using Compiere.Model.Documents;
using Compiere.Model.Product;
using Compiere.Util;

namespace Compiere.Acct
{
    /// <summary>
    /// Post MatchInv Documents.
    /// <code>
    /// Table:              M_MatchInv (472)
    /// Document Types:     MXI
    /// </code>
    /// Update Costing Records.
    /// </summary>
    /// <remarks>
    /// <para>Line-for-line port of <c>org.compiere.acct.Doc_MatchInv</c> (447 Java lines), including the
    /// <c>AZ Goodwill</c> multi-currency flag and the "avoid usage of clearing accounts" block.</para>
    /// <para>Substitutions and documented gaps:</para>
    /// <list type="bullet">
    /// <item><description><c>ProductCost</c> is ported (<c>Compiere.Model.Cost.ProductCost</c>) and used exactly as in
    /// Java: <c>m_pc</c> is constructed in <c>LoadDocumentDetails</c> from the document product/ASI and
    /// <c>setQty(getQty())</c>, and <c>createFacts</c> calls <c>m_pc.getAccount(ProductCost.ACCTTYPE_P_*, as)</c> and
    /// <c>m_pc.isService()</c>.</description></item>
    /// <item><description><c>MInOutLine</c>/<c>MInvoiceLine</c>/<c>MInvoice</c>/<c>MInOut</c> are ported
    /// (<c>Compiere.Model.Documents</c>); <c>getM_InOut().isPosted()</c> → <c>GetParent().Posted == "Y"</c>.</description></item>
    /// <item><description><c>MCostDetail.getByDocLineMatchInv</c> → <c>MCostDetail.GetByDocLineMatchInv</c> (the compiled
    /// port takes the generated <c>X_C_InvoiceLine</c>/<c>X_M_InOutLine</c> bases, which the hand-ported lines extend).</description></item>
    /// <item><description><c>BigDecimal</c> → <see cref="decimal"/>/<c>decimal?</c>; <c>Env.ZERO</c> → <c>0m</c>;
    /// <c>Env.ONE</c> → <c>1m</c>; <c>RoundingMode.HALF_UP</c> → <see cref="MidpointRounding.AwayFromZero"/>;
    /// <c>Level.SEVERE</c> → <see cref="LogLevel.Severe"/>; <c>DB.close(rs, pstmt)</c> → <c>using</c>.</description></item>
    /// </list>
    /// <para>Base contract members relied on (written against the parallel <c>Compiere.Acct.Doc</c>/<c>DocLine</c>/
    /// <c>Fact</c>/<c>FactLine</c> ports):</para>
    /// <list type="bullet">
    /// <item><description><c>protected Doc(MAcctSchema[] ass, Type clazz, DbDataReader rs, string? defaultDocumentType, string? trxName)</c> and the subclass ctor <c>(MAcctSchema[] ass, DbDataReader rs, string? trxName)</c> that <c>DocFactory</c> resolves reflectively.</description></item>
    /// <item><description>field <c>p_Error</c> and <c>log</c> (aliases <c>P_Error</c>/<c>Log</c>); <c>GetPO()</c>, <c>GetCtx()</c>, <c>GetTrxName()</c>,
    /// <c>LoadDocumentDetails()</c>, <c>GetBalance()</c>, <c>CreateFacts(MAcctSchema)</c>,
    /// <c>GetAccount(int, MAcctSchema)</c>, <c>SetC_Currency_ID(int)</c>, <c>GetC_Currency_ID()</c>,
    /// <c>SetC_BPartner_ID(int)</c>, <c>GetC_BPartner_ID()</c>, <c>SetDateDoc(DateTime?)</c>, <c>SetQty(decimal?)</c>,
    /// <c>GetQty()</c>, <c>GetM_Product_ID()</c>, <c>GetAD_Org_ID()</c>, <c>SetIsMultiCurrency(bool)</c>; constants
    /// <c>DOCTYPE_MatMatchInv</c>, <c>NO_CURRENCY</c>, <c>ACCTTYPE_NotInvoicedReceipts</c>.</description></item>
    /// <item><description><c>Fact</c>: ctor, <c>POST_Actual</c>, <c>CreateLine(DocLine?, MAccount?, int, decimal?, decimal?)</c>,
    /// <c>Remove(FactLine)</c>, <c>GetSourceBalance()</c>.</description></item>
    /// <item><description><c>FactLine</c>: <c>SetM_Product_ID(int)</c>, <c>SetQty(decimal?)</c>, <c>GetAcctBalance()</c>,
    /// <c>GetSourceBalance()</c>, <c>UpdateReverseLine(int AD_Table_ID, int Record_ID, int Line_ID, decimal? quantity, decimal? multiplier)</c>,
    /// <c>GetAmtSourceDr()</c>, <c>GetAmtSourceCr()</c>, <c>GetC_Currency_ID()</c>, <c>GetAccount()</c>,
    /// <c>SetAmtAcctCr(decimal?)</c>, <c>SetAmtAcctDr(decimal?)</c>, <c>SetAmtSourceCr(decimal?)</c>,
    /// <c>SetAmtSourceDr(decimal?)</c>, and the dimension setters
    /// <c>SetC_Activity_ID</c>, <c>SetC_Campaign_ID</c>, <c>SetC_Project_ID</c>, <c>SetC_ProjectPhase_ID</c>,
    /// <c>SetC_ProjectTask_ID</c>, <c>SetC_UOM_ID</c>, <c>SetUser1_ID</c>..<c>SetUser4_ID</c>.</description></item>
    /// <item><description><c>Doc_Order.GetCommitmentRelease(MAcctSchema, Doc, decimal?, int, decimal?)</c> (Java
    /// <c>internal static</c> in the port - Java's package access, verified in <c>Doc_Order.cs</c>).</description></item>
    /// </list>
    /// </remarks>
    public class Doc_MatchInv : Doc
    {
        /// <summary>
        /// Constructor.
        /// </summary>
        /// <param name="ass">accounting schemata</param>
        /// <param name="rs">Reader positioned on the <c>M_MatchInv</c> row</param>
        /// <param name="trxName">trx</param>
        public Doc_MatchInv(MAcctSchema[] ass, DbDataReader rs, string? trxName)
            : base(ass, typeof(MMatchInv), rs, DOCTYPE_MatMatchInv, trxName)
        {
        }   //  Doc_MatchInv

        /** Invoice Line. */
        private MInvoiceLine? m_invoiceLine;
        /** Material Receipt. */
        private MInOutLine? m_receiptLine;
        /** Product Cost (Java's m_pc). */
        private ProductCost? m_pc;

        /// <summary>
        /// Load Specific Document Details.
        /// </summary>
        /// <returns>error message or null</returns>
        protected override string? LoadDocumentDetails()
        {
            SetC_Currency_ID(Doc.NO_CURRENCY);
            var matchInv = (MMatchInv)GetPO()!;
            SetDateDoc(matchInv.DateTrx);
            SetQty(matchInv.Qty);
            //	Invoice Info
            var cInvoiceLineId = matchInv.C_InvoiceLine_ID;
            var invoiceLine = new MInvoiceLine(GetCtx(), cInvoiceLineId, GetTrxName());
            m_invoiceLine = invoiceLine;
            //		BP for NotInvoicedReceipts
            var cBPartnerId = invoiceLine.getParent().C_BPartner_ID;
            SetC_BPartner_ID(cBPartnerId);
            //
            var mInOutLineId = matchInv.M_InOutLine_ID;
            m_receiptLine = new MInOutLine(GetCtx(), mInOutLineId, GetTrxName());
            //
            var productCost = new ProductCost(GetCtx(),
                GetM_Product_ID(), matchInv.M_AttributeSetInstance_ID, GetTrxName());
            m_pc = productCost;
            productCost.SetQty(GetQty());
            return null;
        }   //  loadDocumentDetails

        /// <summary>
        /// Get Source Currency Balance - subtracts line and tax amounts from total - no rounding.
        /// </summary>
        /// <returns>Zero (always balanced)</returns>
        public override decimal GetBalance()
        {
            return 0m;
        }   //  getBalance

        /// <summary>
        /// Create Facts (the accounting logic) for MXI. (single line)
        /// <code>
        ///      NotInvoicedReceipts     DR			(Receipt Org)
        ///      InventoryClearing               CR
        ///      InvoicePV               DR      CR  (difference)
        ///  Commitment
        /// 		Expense							CR
        /// 		Offset					DR
        /// </code>
        /// </summary>
        /// <param name="as_">accounting schema</param>
        /// <returns>Fact</returns>
        public override List<Fact>? CreateFacts(MAcctSchema as_)
        {
            var facts = new List<Fact>();
            var invoiceLine = m_invoiceLine!;
            var receiptLine = m_receiptLine!;
            //  Nothing to do
            if (GetM_Product_ID() == 0								//	no Product
                || (GetQty() ?? 0m) == 0m
                || (receiptLine.GetMovementQty() ?? 0m) == 0m)	//	Qty = 0
            {
                Log.Fine("No Product/Qty - M_Product_ID=" + GetM_Product_ID()
                         + ",Qty=" + GetQty() + ",InOutQty=" + receiptLine.GetMovementQty());
                return facts;
            }

            var ct = MCostType.Get(as_, GetM_Product_ID(), GetAD_Org_ID());

            //  create Fact Header
            var fact = new Fact(this, as_, Fact.POST_Actual);
            SetC_Currency_ID(as_.C_Currency_ID);
            var isInterOrg = IsInterOrg(as_);

            /**	Needs to be handeled in PO Matching as no Receipt info
            if (m_pc.isService())
            {
                log.fine("Service - skipped");
                return fact;
            }
            **/
            var receiptProduct = receiptLine.GetProduct();
            if (receiptProduct is null || !receiptProduct.IsStockedProduct())
                return facts;

            //  NotInvoicedReceipt      DR
            //  From Receipt
            var multiplier = Math.Round((GetQty() ?? 0m)
                / (receiptLine.GetMovementQty() ?? 0m), 12, MidpointRounding.AwayFromZero);
            multiplier = Math.Abs(multiplier);
            var dr = fact.CreateLine(null,
                GetAccount(Doc.ACCTTYPE_NotInvoicedReceipts, as_),
                as_.C_Currency_ID, 1m, null);			// updated below
            if (dr is null)
            {
                p_Error = "No Product Costs";
                return null;
            }
            dr.SetM_Product_ID(receiptLine.M_Product_ID);
            var documentBaseTypeReceipt = DB.GetSQLValueStringEx(receiptLine.Get_TrxName(),
                "SELECT DocBaseType FROM C_DocType WHERE C_DocType_ID=?", receiptLine.GetParent().C_DocType_ID);
            var quantityReceipt = MDocType.DOCBASETYPE_MaterialReceipt.Equals(documentBaseTypeReceipt)
                ? GetQty() ?? 0m
                : -(GetQty() ?? 0m);
            dr.SetQty(quantityReceipt);
            var temp = dr.GetAcctBalance();
            //	Set AmtAcctCr/Dr from Receipt (sets also Project)
            if (!dr.UpdateReverseLine(X_M_InOut.Table_ID, 		//	Amt updated
                receiptLine.M_InOut_ID, receiptLine.GetM_InOutLine_ID(), quantityReceipt, multiplier))
            {
                if (receiptLine.GetParent().Posted == "Y")
                {
                    dr.SetAmtAcctCr(0m);
                    dr.SetAmtAcctDr(0m);
                    dr.SetAmtSourceCr(0m);
                    dr.SetAmtSourceDr(0m);
                    dr.SetQty(quantityReceipt);
                }
                else
                {
                    p_Error = "Mat.Receipt not posted yet";
                    return null;
                }
            }
            Log.Fine("CR - Amt(" + temp + "->" + dr.GetAcctBalance()
                     + ") - " + dr.ToString());

            //  InventoryClearing               CR
            //  From Invoice
            var expense = m_pc!.GetAccount(ProductCost.ACCTTYPE_P_InventoryClearing, as_);
            if (m_pc!.IsService())
                expense = m_pc!.GetAccount(ProductCost.ACCTTYPE_P_Expense, as_);
            var lineNetAmt = invoiceLine.LineNetAmt ?? 0m;
            multiplier = Math.Abs(Math.Round((GetQty() ?? 0m)
                / (invoiceLine.QtyInvoiced ?? 0m), 12, MidpointRounding.AwayFromZero));
            if (multiplier.CompareTo(1m) != 0)
                lineNetAmt *= multiplier;
            if (m_pc!.IsService())
                lineNetAmt = dr.GetAcctBalance();	//	book out exact receipt amt
            FactLine? cr;
            if (as_.IsAccrual == "Y")
            {
                cr = fact.CreateLine(null, expense,
                    as_.C_Currency_ID, null, lineNetAmt);		//	updated below
                if (cr is null)
                {
                    Log.Fine("Line Net Amt=0 - M_Product_ID=" + GetM_Product_ID()
                             + ",Qty=" + GetQty() + ",InOutQty=" + receiptLine.GetMovementQty());

                    //  Invoice Price Variance
                    var ipv = -(dr.GetSourceBalance());
                    if (ipv != 0m)
                    {
                        var costs = MCostDetail.GetByDocLineMatchInv(invoiceLine,
                            receiptLine, as_.C_AcctSchema_ID, as_.M_CostType_ID) ?? 0m;

                        int acctTypeP;
                        if (MCostType.COSTINGMETHOD_StandardCosting.Equals(ct.CostingMethod)
                            || MCostType.COSTINGMETHOD_AverageInvoice.Equals(ct.CostingMethod))
                            acctTypeP = ProductCost.ACCTTYPE_P_IPV;
                        else
                            acctTypeP = ProductCost.ACCTTYPE_P_Asset;
                        var diff = ipv - costs;
                        var invoice = invoiceLine.getParent();
                        var cCurrencyId = invoice.C_Currency_ID;
                        var pv = fact.CreateLine(null,
                            m_pc!.GetAccount(acctTypeP, as_),
                            cCurrencyId, ipv);
                        var pvLine = pv!;
                        pvLine.SetC_Activity_ID(invoiceLine.C_Activity_ID);
                        pvLine.SetC_Campaign_ID(invoiceLine.C_Campaign_ID);
                        pvLine.SetC_Project_ID(invoiceLine.C_Project_ID);
                        pvLine.SetC_ProjectPhase_ID(invoiceLine.C_ProjectPhase_ID);
                        pvLine.SetC_ProjectTask_ID(invoiceLine.C_ProjectTask_ID);
                        pvLine.SetC_UOM_ID(invoiceLine.C_UOM_ID);
                        pvLine.SetUser1_ID(invoiceLine.User1_ID);
                        pvLine.SetUser2_ID(invoiceLine.User2_ID);
                        pvLine.SetUser3_ID(invoiceLine.User3_ID);
                        pvLine.SetUser4_ID(invoiceLine.User4_ID);
                        if (diff.CompareTo(decimal.Zero) != 0
                            && MCostType.COSTINGMETHOD_AverageInvoice.Equals(ct.CostingMethod))
                        {
                            var diffline = fact.CreateLine(null,
                                m_pc!.GetAccount(ProductCost.ACCTTYPE_P_CostAdjustment, as_),
                                cCurrencyId, -diff);
                            var difflineLine = diffline!;
                            difflineLine.SetC_Activity_ID(invoiceLine.C_Activity_ID);
                            difflineLine.SetC_Project_ID(invoiceLine.C_Project_ID);
                            difflineLine.SetC_ProjectPhase_ID(invoiceLine.C_ProjectPhase_ID);
                            difflineLine.SetC_ProjectTask_ID(invoiceLine.C_ProjectTask_ID);
                            difflineLine.SetC_UOM_ID(invoiceLine.C_UOM_ID);
                            difflineLine.SetUser1_ID(invoiceLine.User1_ID);
                            difflineLine.SetUser2_ID(invoiceLine.User2_ID);
                            difflineLine.SetUser3_ID(invoiceLine.User3_ID);
                            difflineLine.SetUser4_ID(invoiceLine.User4_ID);
                            difflineLine.SetQty(0m);
                        }
                    }
                    Log.Fine("IPV=" + ipv + "; Balance=" + fact.GetSourceBalance());
                    facts.Add(fact);
                    return facts;
                }
                cr.SetM_Product_ID(invoiceLine.M_Product_ID);
                temp = cr.GetAcctBalance();
                var documentBaseTypeInvoice = DB.GetSQLValueStringEx(invoiceLine.Get_TrxName(),
                    "SELECT DocBaseType FROM C_DocType WHERE C_DocType_ID=?", invoiceLine.getParent().C_DocType_ID);
                var quantityInvoice = MDocType.DOCBASETYPE_APInvoice.Equals(documentBaseTypeInvoice)
                    ? -(GetQty() ?? 0m)
                    : GetQty() ?? 0m;
                cr.SetQty(quantityInvoice);
                //	Set AmtAcctCr/Dr from Invoice (sets also Project)
                if (as_.IsAccrual == "Y" && !cr.UpdateReverseLine(X_C_Invoice.Table_ID, 		//	Amt updated
                    invoiceLine.C_Invoice_ID, invoiceLine.C_InvoiceLine_ID, quantityInvoice, multiplier))
                {
                    p_Error = "Invoice not posted yet";
                    return null;
                }
                Log.Fine("DR - Amt(" + temp + "->" + cr.GetAcctBalance()
                         + ") - " + cr.ToString());
            }
            else	//	Cash Acct
            {
                var invoice = invoiceLine.getParent();
                if (as_.C_Currency_ID != invoice.C_Currency_ID)
                    lineNetAmt = MConversionRate.Convert(GetCtx(), lineNetAmt,
                        invoice.C_Currency_ID, as_.C_Currency_ID,
                        invoice.DateAcct, invoice.C_ConversionType_ID,
                        invoice.AD_Client_ID, invoice.AD_Org_ID) ?? 0m;
                cr = fact.CreateLine(null, expense,
                    as_.C_Currency_ID, null, lineNetAmt);
                cr!.SetQty(-((GetQty() ?? 0m) * multiplier));
            }
            var crLine = cr!;
            crLine.SetC_Activity_ID(invoiceLine.C_Activity_ID);
            crLine.SetC_Campaign_ID(invoiceLine.C_Campaign_ID);
            crLine.SetC_Project_ID(invoiceLine.C_Project_ID);
            crLine.SetC_ProjectPhase_ID(invoiceLine.C_ProjectPhase_ID);
            crLine.SetC_ProjectTask_ID(invoiceLine.C_ProjectTask_ID);
            crLine.SetC_UOM_ID(invoiceLine.C_UOM_ID);
            crLine.SetUser1_ID(invoiceLine.User1_ID);
            crLine.SetUser2_ID(invoiceLine.User2_ID);
            crLine.SetUser3_ID(invoiceLine.User3_ID);
            crLine.SetUser4_ID(invoiceLine.User4_ID);

            //AZ Goodwill
            //Desc: Source Not Balanced problem because Currency is Difference - PO=CNY but AP=USD
            //see also Fact.java: checking for isMultiCurrency()
            if (dr.GetC_Currency_ID() != crLine.GetC_Currency_ID())
                SetIsMultiCurrency(true);
            //end AZ

            // Avoid usage of clearing accounts
            // If both accounts Not Invoiced Receipts and Inventory Clearing are equal
            // then remove the posting

            var acctDb = dr.GetAccount(); // not_invoiced_receipts
            var acctCr = crLine.GetAccount(); // inventory_clearing

            if (!(as_.IsPostIfClearingEqual == "Y") && acctDb!.Equals(acctCr) && !isInterOrg)
            {
                var debit = dr.GetAmtSourceDr() ?? 0m;
                var credit = crLine.GetAmtSourceCr() ?? 0m;

                if (debit.CompareTo(credit) == 0)
                {
                    fact.Remove(dr);
                    fact.Remove(crLine);
                }
            }
            // End Avoid usage of clearing accounts

            //  Invoice Price Variance 	difference
            var ipvBalance = -((crLine.GetAcctBalance()) + (dr.GetAcctBalance()));
            if (ipvBalance.CompareTo(decimal.Zero) == 0)
            {
                facts.Add(fact);
                return facts;
            }
            if (!MCostType.COSTINGMETHOD_AverageInvoice.Equals(ct.CostingMethod))
            {
                int acctTypeP;
                if (MCostType.COSTINGMETHOD_StandardCosting.Equals(ct.CostingMethod)
                    || MCostType.COSTINGMETHOD_AverageInvoice.Equals(ct.CostingMethod))
                    acctTypeP = ProductCost.ACCTTYPE_P_IPV;
                else
                    acctTypeP = ProductCost.ACCTTYPE_P_Asset;

                var pv = fact.CreateLine(null,
                    m_pc!.GetAccount(acctTypeP, as_),
                    as_.C_Currency_ID, ipvBalance);
                var pvLine = pv!;
                pvLine.SetC_Activity_ID(invoiceLine.C_Activity_ID);
                pvLine.SetC_Campaign_ID(invoiceLine.C_Campaign_ID);
                pvLine.SetC_Project_ID(invoiceLine.C_Project_ID);
                pvLine.SetC_ProjectPhase_ID(invoiceLine.C_ProjectPhase_ID);
                pvLine.SetC_ProjectTask_ID(invoiceLine.C_ProjectTask_ID);
                pvLine.SetC_UOM_ID(invoiceLine.C_UOM_ID);
                pvLine.SetUser1_ID(invoiceLine.User1_ID);
                pvLine.SetUser2_ID(invoiceLine.User2_ID);
                pvLine.SetUser3_ID(invoiceLine.User3_ID);
                pvLine.SetUser4_ID(invoiceLine.User4_ID);

                //
            }
            else
            {
                var costs = MCostDetail.GetByDocLineMatchInv(invoiceLine,
                    receiptLine, as_.C_AcctSchema_ID, as_.M_CostType_ID) ?? 0m;

                var pv = fact.CreateLine(null,
                    m_pc!.GetAccount(ProductCost.ACCTTYPE_P_Asset, as_),
                    as_.C_Currency_ID, costs);
                if (pv is not null)
                {
                    pv.SetC_Activity_ID(invoiceLine.C_Activity_ID);
                    pv.SetC_Campaign_ID(invoiceLine.C_Campaign_ID);
                    pv.SetC_Project_ID(invoiceLine.C_Project_ID);
                    pv.SetC_ProjectPhase_ID(invoiceLine.C_ProjectPhase_ID);
                    pv.SetC_ProjectTask_ID(invoiceLine.C_ProjectTask_ID);
                    pv.SetC_UOM_ID(invoiceLine.C_UOM_ID);
                    pv.SetUser1_ID(invoiceLine.User1_ID);
                    pv.SetUser2_ID(invoiceLine.User2_ID);
                    pv.SetUser3_ID(invoiceLine.User3_ID);
                    pv.SetUser4_ID(invoiceLine.User4_ID);
                    pv.SetQty(0m);
                }

                var diff = ipvBalance - costs;
                if (diff.CompareTo(decimal.Zero) != 0)
                {
                    var diffline = fact.CreateLine(null,
                        m_pc!.GetAccount(ProductCost.ACCTTYPE_P_CostAdjustment, as_),
                        as_.C_Currency_ID, diff);
                    if (diffline is not null)
                    {
                        diffline.SetC_Activity_ID(invoiceLine.C_Activity_ID);
                        diffline.SetC_Project_ID(invoiceLine.C_Project_ID);
                        diffline.SetC_ProjectPhase_ID(invoiceLine.C_ProjectPhase_ID);
                        diffline.SetC_ProjectTask_ID(invoiceLine.C_ProjectTask_ID);
                        diffline.SetC_UOM_ID(invoiceLine.C_UOM_ID);
                        diffline.SetUser1_ID(invoiceLine.User1_ID);
                        diffline.SetUser2_ID(invoiceLine.User2_ID);
                        diffline.SetUser3_ID(invoiceLine.User3_ID);
                        diffline.SetUser4_ID(invoiceLine.User4_ID);
                        diffline.SetQty(0m);
                    }
                }
            }
            Log.Fine("IPV=" + ipvBalance + "; Balance=" + fact.GetSourceBalance());
            facts.Add(fact);

            /** Commitment release										****/
            if (as_.IsAccrual == "Y" && as_.IsCreatePOCommitment())
            {
                var commitmentFact = Doc_Order.GetCommitmentRelease(as_, this,
                    GetQty(), invoiceLine.C_InvoiceLine_ID, 1m);
                if (commitmentFact is null)
                    return null;
                facts.Add(commitmentFact);
            }	//	Commitment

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

            // verify if org of receipt line is different from org of invoice line
            if (m_receiptLine is not null && m_invoiceLine is not null
                && m_receiptLine.AD_Org_ID != m_invoiceLine.AD_Org_ID)
                return true;

            return false;
        }

    }   //  Doc_MatchInv
}
