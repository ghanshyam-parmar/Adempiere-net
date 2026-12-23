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
    /// Post MatchPO Documents.
    /// <code>
    /// Table:              C_MatchPO (473)
    /// Document Types:     MXP
    /// </code>
    /// </summary>
    /// <remarks>
    /// <para>Line-for-line port of <c>org.compiere.acct.Doc_MatchPO</c> (331 Java lines), including the
    /// <c>Serialize</c>-free PPV flow and the "avoid usage of clearing accounts" block.</para>
    /// <para>Substitutions and documented gaps:</para>
    /// <list type="bullet">
    /// <item><description><c>ProductCost</c> is ported (<c>Compiere.Model.Cost.ProductCost</c>) and used exactly as in
    /// Java: <c>m_pc</c> is constructed in <c>LoadDocumentDetails</c> from the product and
    /// <c>M_AttributeSetInstance_ID</c>, <c>setQty(getQty())</c> is applied, and <c>createFacts</c> calls
    /// <c>m_pc.getAccount(ProductCost.ACCTTYPE_P_PPV, as)</c>.</description></item>
    /// <item><description><c>MTransaction</c>/<c>MCostDetail</c>/<c>MCostElement</c>/<c>MCostType</c> are ported:
    /// <c>MTransaction.getByInOutLine</c> → <c>MTransaction.GetByInOutLine</c>;
    /// <c>MCostElement.getByMaterialCostElementType</c> → <c>MCostElement.GetByMaterialCostElementType</c>;
    /// <c>MCostDetail.getByTransaction</c>/<c>getTotalCost</c> → <c>MCostDetail.GetByTransaction</c>/<c>GetTotalCost</c>.</description></item>
    /// <item><description><c>X_M_InOut.MOVEMENTTYPE_VendorReturns</c> → <c>MInOut.MOVEMENTTYPE_VendorReturns</c> (the
    /// hand-ported <c>MInOut</c> declares the same constant and value "V-"; the generated C# <c>X_M_InOut</c> does not emit
    /// reference-list constants).</description></item>
    /// <item><description><c>BigDecimal</c> → <see cref="decimal"/>/<c>decimal?</c>; <c>Env.ZERO</c> → <c>0m</c>;
    /// <c>RoundingMode.HALF_UP</c> → <see cref="MidpointRounding.AwayFromZero"/>; <c>Level.SEVERE</c>/<c>Level.FINE</c> →
    /// <see cref="LogLevel.Severe"/>/<see cref="LogLevel.Fine"/>.</description></item>
    /// <item><description>Omitted members (dead code in Java, reported for reconciliation): the deprecated private
    /// <c>updateProductInfo(int)</c> is never called in Java; the field <c>m_C_InvoiceLine_ID</c> is assigned in Java's
    /// <c>loadDocumentDetails</c> but never read anywhere in the class, so it is omitted (it would be a dead C# field,
    /// CS0414 under warnings-as-errors). <c>m_M_AttributeSetInstance_ID</c> is kept: it feeds the <c>ProductCost</c>
    /// constructor.</description></item>
    /// </list>
    /// <para>Base contract members relied on (written against the parallel <c>Compiere.Acct.Doc</c>/<c>DocLine</c>/
    /// <c>Fact</c>/<c>FactLine</c> ports):</para>
    /// <list type="bullet">
    /// <item><description><c>protected Doc(MAcctSchema[] ass, Type clazz, DbDataReader rs, string? defaultDocumentType, string? trxName)</c> and the subclass ctor <c>(MAcctSchema[] ass, DbDataReader rs, string? trxName)</c> that <c>DocFactory</c> resolves reflectively.</description></item>
    /// <item><description>field <c>p_Error</c> and <c>log</c> (aliases <c>P_Error</c>/<c>Log</c>); <c>GetPO()</c>, <c>GetCtx()</c>, <c>GetTrxName()</c>,
    /// <c>LoadDocumentDetails()</c>, <c>GetBalance()</c>, <c>CreateFacts(MAcctSchema)</c>,
    /// <c>GetAccount(int, MAcctSchema)</c>, <c>SetC_Currency_ID(int)</c>, <c>SetDateDoc(DateTime?)</c>,
    /// <c>SetQty(decimal?)</c>, <c>GetQty()</c>, <c>GetM_Product_ID()</c>, <c>GetAD_Org_ID()</c>;
    /// constants <c>DOCTYPE_MatMatchPO</c>, <c>NO_CURRENCY</c>, <c>ACCTTYPE_PPVOffset</c>.</description></item>
    /// <item><description><c>Fact</c>: ctor, <c>POST_Actual</c>, <c>CreateLine(DocLine?, MAccount?, int, decimal?)</c>,
    /// <c>Remove(FactLine)</c>.</description></item>
    /// <item><description><c>FactLine</c>: <c>SetQty(decimal?)</c>, <c>SetC_BPartner_ID(int)</c>, <c>SetC_Activity_ID(int)</c>,
    /// <c>SetC_Campaign_ID(int)</c>, <c>SetC_Project_ID(int)</c>, <c>SetC_ProjectPhase_ID(int)</c>,
    /// <c>SetC_ProjectTask_ID(int)</c>, <c>SetC_UOM_ID(int)</c>, <c>SetUser1_ID(int)</c>..<c>SetUser4_ID(int)</c>,
    /// <c>GetAccount()</c>, <c>GetAmtSourceDr()</c>, <c>GetAmtSourceCr()</c>.</description></item>
    /// </list>
    /// </remarks>
    public class Doc_MatchPO : Doc
    {
        /// <summary>
        /// Constructor.
        /// </summary>
        /// <param name="ass">accounting schemata</param>
        /// <param name="rs">Reader positioned on the <c>C_MatchPO</c> row</param>
        /// <param name="trxName">trx</param>
        public Doc_MatchPO(MAcctSchema[] ass, DbDataReader rs, string? trxName)
            : base(ass, typeof(MMatchPO), rs, DOCTYPE_MatMatchPO, trxName)
        {
        }   //  Doc_MatchPO

        private int m_C_OrderLine_ID = 0;
        private MOrderLine? m_oLine;
        //
        private int m_M_InOutLine_ID = 0;
        private MInOutLine? m_ioLine;

        private ProductCost? m_pc;
        private int m_M_AttributeSetInstance_ID = 0;

        /// <summary>
        /// Load Specific Document Details.
        /// </summary>
        /// <returns>error message or null</returns>
        protected override string? LoadDocumentDetails()
        {
            SetC_Currency_ID(Doc.NO_CURRENCY);
            var matchPO = (MMatchPO)GetPO()!;
            SetDateDoc(matchPO.DateTrx);
            //
            SetQty(matchPO.Qty);
            //
            m_M_AttributeSetInstance_ID = matchPO.M_AttributeSetInstance_ID;
            //
            m_C_OrderLine_ID = matchPO.C_OrderLine_ID;
            m_oLine = new MOrderLine(GetCtx(), m_C_OrderLine_ID, GetTrxName());
            //
            m_M_InOutLine_ID = matchPO.M_InOutLine_ID;
            m_ioLine = new MInOutLine(GetCtx(), m_M_InOutLine_ID, GetTrxName());

            //
            var productCost = new ProductCost(GetCtx(),
                GetM_Product_ID(), m_M_AttributeSetInstance_ID, GetTrxName());
            m_pc = productCost;
            productCost.SetQty(GetQty());
            return null;
        }   //  loadDocumentDetails

        /// <summary>
        /// Get Source Currency Balance - subtracts line and tax amounts from total - no rounding.
        /// </summary>
        /// <returns>Zero - always balanced</returns>
        public override decimal GetBalance()
        {
            return 0m;
        }   //  getBalance

        /// <summary>
        /// Create Facts (the accounting logic) for MXP.
        /// <code>
        ///      Product PPV     &lt;difference&gt;
        ///      PPV_Offset                  &lt;difference&gt;
        /// </code>
        /// </summary>
        /// <param name="as_">accounting schema</param>
        /// <returns>Fact</returns>
        public override List<Fact>? CreateFacts(MAcctSchema as_)
        {
            var facts = new List<Fact>();
            //
            if (GetM_Product_ID() == 0		//  Nothing to do if no Product
                || (GetQty() ?? 0m) == 0m
                || m_M_InOutLine_ID == 0)	//  No posting if not matched to Shipment
            {
                Log.Fine("No Product/Qty - M_Product_ID=" + GetM_Product_ID()
                         + ",Qty=" + GetQty());
                return facts;
            }

            //  create Fact Header
            var fact = new Fact(this, as_, Fact.POST_Actual);
            SetC_Currency_ID(as_.C_Currency_ID);
            var isInterOrg = IsInterOrg(as_);

            //	Purchase Order Line
            var orderLine = m_oLine!;
            var poCostOption = orderLine.PriceCost;
            if (poCostOption is null || poCostOption == 0m)
                poCostOption = orderLine.PriceActual;
            var poCost = poCostOption ?? 0m;

            var receiptLine = new MInOutLine(GetCtx(), m_M_InOutLine_ID, GetTrxName());
            var inOut = receiptLine.GetParent();
            var isReturnTrx = MInOut.MOVEMENTTYPE_VendorReturns.Equals(inOut.MovementType);

            // calculate po cost
            poCost *= GetQty() ?? 0m;			//	Delivered so far

            //	Different currency
            if (orderLine.C_Currency_ID != as_.C_Currency_ID)
            {
                var order = orderLine.getParent();
                var dateAcct = order.DateAcct;
                var rate = MConversionRate.GetRate(
                    order.C_Currency_ID, as_.C_Currency_ID,
                    dateAcct, order.C_ConversionType_ID,
                    orderLine.AD_Client_ID, orderLine.AD_Org_ID);
                if (rate is null)
                {
                    p_Error = "Purchase Order not convertible - " + as_.Name;
                    return null;
                }
                poCost *= rate ?? 0m;
                poCost = Math.Round(poCost, as_.GetCostingPrecision(), MidpointRounding.AwayFromZero);
            }

            //	Calculate PPV for standard costing

            //get standard cost and also make sure cost for other costing method is updated
            var product = MProduct.Get(GetCtx(), GetM_Product_ID());
            var ct = MCostType.Get(as_, GetM_Product_ID(), GetAD_Org_ID());
            var costingMethod = ct.CostingMethod;
            var ioLine = new MInOutLine(GetCtx(), m_M_InOutLine_ID, GetTrxName());
            decimal costs = 0m;
            foreach (var transaction in MTransaction.GetByInOutLine(ioLine))
            {
                var element = MCostElement.GetByMaterialCostElementType(transaction);
                var cd = MCostDetail.GetByTransaction(ioLine, transaction, as_.C_AcctSchema_ID,
                    ct.M_CostType_ID, element!.M_CostElement_ID);
                if (cd is not null)
                    costs += MCostDetail.GetTotalCost(cd, as_) ?? 0m;
            }

            if (MCostType.COSTINGMETHOD_StandardCosting.Equals(costingMethod))
            {
                //	No Costs yet - no PPV
                if (costs == 0m)
                {
                    // TODO make these a translatable message
                    var noCostMessage = "No Standard Cost information was found for " + product!.Name +
                                        ".  Please add a standard cost for material and repost this document.";
                    p_Error = noCostMessage;
                    Log.Log(LogLevel.Severe, noCostMessage);
                    return null;
                }

                //	Difference
                var difference = poCost - Math.Round(costs, as_.GetCostingPrecision(), MidpointRounding.AwayFromZero);
                //	Nothing to post
                if (difference == 0m)
                {
                    Log.Log(LogLevel.Fine, "No Cost Difference for M_Product_ID=" + GetM_Product_ID());
                    return facts;
                }

                //  Product PPV
                var cr = fact.CreateLine(null,
                    m_pc!.GetAccount(ProductCost.ACCTTYPE_P_PPV, as_),
                    as_.C_Currency_ID, isReturnTrx ? -difference : difference);
                if (cr is not null)
                {
                    cr.SetQty(isReturnTrx ? -(GetQty() ?? 0m) : GetQty() ?? 0m);
                    cr.SetC_BPartner_ID(orderLine.C_BPartner_ID);
                    cr.SetC_Activity_ID(orderLine.C_Activity_ID);
                    cr.SetC_Campaign_ID(orderLine.C_Campaign_ID);
                    cr.SetC_Project_ID(orderLine.C_Project_ID);
                    cr.SetC_ProjectPhase_ID(orderLine.C_ProjectPhase_ID);
                    cr.SetC_ProjectTask_ID(orderLine.C_ProjectTask_ID);
                    cr.SetC_UOM_ID(orderLine.C_UOM_ID);
                    cr.SetUser1_ID(orderLine.User1_ID);
                    cr.SetUser2_ID(orderLine.User2_ID);
                    cr.SetUser3_ID(orderLine.User3_ID);
                    cr.SetUser4_ID(orderLine.User4_ID);
                }

                //  PPV Offset
                var dr = fact.CreateLine(null,
                    GetAccount(Doc.ACCTTYPE_PPVOffset, as_),
                    as_.C_Currency_ID, isReturnTrx ? difference : -difference);
                if (dr is not null)
                {
                    dr.SetQty(isReturnTrx ? GetQty() ?? 0m : -(GetQty() ?? 0m));
                    dr.SetC_BPartner_ID(orderLine.C_BPartner_ID);
                    dr.SetC_Activity_ID(orderLine.C_Activity_ID);
                    dr.SetC_Campaign_ID(orderLine.C_Campaign_ID);
                    dr.SetC_Project_ID(orderLine.C_Project_ID);
                    dr.SetC_ProjectPhase_ID(orderLine.C_ProjectPhase_ID);
                    dr.SetC_ProjectTask_ID(orderLine.C_ProjectTask_ID);
                    dr.SetC_UOM_ID(orderLine.C_UOM_ID);
                    dr.SetUser1_ID(orderLine.User1_ID);
                    dr.SetUser2_ID(orderLine.User2_ID);
                    dr.SetUser3_ID(orderLine.User3_ID);
                    dr.SetUser4_ID(orderLine.User4_ID);
                }

                // Avoid usage of clearing accounts
                // If both accounts Purchase Price Variance and Purchase Price Variance Offset are equal
                // then remove the posting

                var drLine = dr!;
                var crLine = cr!;
                var acctDb = drLine.GetAccount(); // PPV
                var acctCr = crLine.GetAccount(); // PPV Offset

                if (!(as_.IsPostIfClearingEqual == "Y") && acctDb!.Equals(acctCr) && !isInterOrg)
                {
                    var debit = drLine.GetAmtSourceDr() ?? 0m;
                    var credit = crLine.GetAmtSourceCr() ?? 0m;

                    if (debit.CompareTo(credit) == 0)
                    {
                        fact.Remove(drLine);
                        fact.Remove(crLine);
                    }
                }
                // End Avoid usage of clearing accounts

                //
                facts.Add(fact);
                return facts;
            }
            else
            {
                return facts;
            }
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

            // verify if org of receipt line is different from org of order line
            // ignoring invoice line org as not used in posting
            if (m_ioLine is not null && m_oLine is not null
                && m_ioLine.AD_Org_ID != m_oLine.AD_Org_ID)
                return true;

            return false;
        }

    }   //  Doc_MatchPO
}
