using System.Text;
using Compiere.Model;
using Compiere.Model.Acct.Core;
using Compiere.Model.Cost;
using Compiere.Model.Product;
using Compiere.Util;
using ProductCost = Compiere.Model.Cost.ProductCost;

namespace Compiere.Acct;

/// <summary>
/// Standard Document Line.
/// Port of <c>org.compiere.acct.DocLine</c> (1,298 lines; the two commented-out <c>getProductCosts</c> methods are
/// not members in Java either and are not ported).
/// </summary>
/// <remarks>
/// <para>General Java -&gt; C# substitutions: <c>java.math.BigDecimal</c> -&gt; <see cref="decimal"/>?;
/// <c>java.sql.Timestamp</c> -&gt; <see cref="DateTime"/>?; <c>java.util.Properties</c> -&gt;
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?; <c>Env.ZERO</c> -&gt;
/// <see cref="decimal.Zero"/> (<c>0m</c>); <c>StringBuffer</c> -&gt; <see cref="StringBuilder"/>;
/// <c>java.util.List</c> -&gt; <see cref="List{T}"/>; <c>IllegalArgumentException</c> -&gt;
/// <see cref="ArgumentException"/>; <c>Env.getCtx()</c> -&gt; <see cref="Env.GetCtx"/>.</para>
/// <para>Public surface (Java names, PascalCase first letter, underscores kept - the same convention the ported
/// <see cref="PO"/> uses):</para>
/// <list type="bullet">
/// <item><description>Life cycle/identity: <c>DocLine(PO po, Doc doc)</c>, <c>Get_ID()</c> (Java's <c>get_ID</c>; the
/// ported <see cref="PO"/> spelling <c>GetID()</c> is offered too because the parallel batch uses both), <c>GetAD_Org_ID()</c>,
/// <c>GetOrder_Org_ID()</c>, <c>GetAD_Client_ID()</c>, <c>IsSOTrx()</c>, <c>GetCtx()</c>, <c>Get_TrxName()</c>,
/// <c>GetTableName()</c>, <c>GetSourceEntity()</c>, <c>SetSourceEntity(PO)</c>, <c>GetParentDocument()</c>,
/// <c>ToString()</c>; protected <c>p_po</c>/<c>log</c> as in Java.</description></item>
/// <item><description>Amounts: <c>SetAmount(decimal?)</c>, <c>SetAmount(decimal?, decimal?)</c>,
/// <c>SetAmount(decimal?, decimal?, decimal?)</c>, <c>SetConvertedAmt(int, decimal?, decimal?)</c>,
/// <c>GetAmtSource()</c>, <c>GetAmtSourceDr()</c>, <c>GetAmtSourceCr()</c>, <c>GetAmtAcctDr()</c>,
/// <c>GetAmtAcctCr()</c>, <c>GetChargeAmt()</c>, <c>GetDiscount()</c>, <c>GetListAmount()</c>,
/// <c>SetLineNetAmtDifference(decimal?)</c>, <c>GetC_AcctSchema_ID()</c>.</description></item>
/// <item><description>Accounts: <c>SetAccount(MAccount?)</c>, <c>GetAccount()</c>,
/// <c>GetAccount(int, MAcctSchema)</c>, <c>GetChargeAccount(MAcctSchema, decimal?)</c>,
/// <c>GetProductCost()</c>, <c>GetProduct()</c>.</description></item>
/// <item><description>Dates: <c>SetDateAcct(DateTime?)</c>, <c>GetDateAcct()</c>, <c>SetDateDoc(DateTime?)</c>,
/// <c>GetDateDoc()</c>.</description></item>
/// <item><description>Column getters (0/<see langword="null"/> when the line table has no such column):
/// <c>GetC_Currency_ID()</c>, <c>GetC_ConversionType_ID()</c>, <c>SetC_ConversionType_ID(int)</c>,
/// <c>GetC_Period_ID()</c>, <c>SetC_Period_ID(int)</c>, <c>GetC_Charge_ID()</c>, <c>GetM_Product_ID()</c>,
/// <c>GetM_AttributeSetInstance_ID()</c>, <c>GetM_Locator_ID()</c>, <c>GetM_LocatorTo_ID()</c>,
/// <c>GetM_ProductionPlan_ID()</c>, <c>GetC_OrderLine_ID()</c>, <c>GetC_Tax_ID()</c>, <c>GetLine()</c>,
/// <c>GetDescription()</c>, <c>GetC_BPartner_ID()</c>, <c>SetC_BPartner_ID(int)</c>,
/// <c>GetC_BPartner_Location_ID()</c>, <c>GetAD_OrgTrx_ID()</c>, <c>GetC_SalesRegion_ID()</c>,
/// <c>GetC_LocFrom_ID()</c>, <c>SetC_LocFrom_ID(int)</c>, <c>GetC_LocTo_ID()</c>,
/// <c>SetC_LocTo_ID(int)</c>, <c>GetC_Project_ID()</c>, <c>GetC_ProjectPhase_ID()</c>,
/// <c>GetC_ProjectTask_ID()</c>, <c>GetC_Campaign_ID()</c>, <c>GetC_Activity_ID()</c>,
/// <c>GetUser1_ID()</c>..<c>GetUser4_ID()</c>, <c>GetUserElement1_ID()</c>,
/// <c>GetUserElement2_ID()</c>, <c>GetValue(string)</c>, <c>GetC_UOM_ID()</c>,
/// <c>GetC_RevenueRecognition_ID()</c>, <c>IsItem()</c>.</description></item>
/// <item><description>Quantity/cost: <c>SetQty(decimal?, bool)</c>, <c>GetQty()</c>, <c>SetProductionBOM(bool)</c>,
/// <c>IsProductionBOM()</c>, <c>GetPP_Cost_Collector_ID()</c>, <c>SetPP_Cost_Collector_ID(int)</c>,
/// <c>GetCostDetail(MAcctSchema, bool)</c>.</description></item>
/// <item><description>Reversal: <c>SetReversalLine_ID(int)</c>, <c>GetReversalLine_ID()</c>.</description></item>
/// </list>
/// <para>Assumptions about classes ported in parallel (this file is staged in
/// <c>Compiere/Acct/Post</c>, which <c>ADempiere.Core.csproj</c> excludes from compilation until the posting batch is
/// integrated):</para>
/// <list type="bullet">
/// <item><description><c>Doc</c> is written in parallel into the same <c>Compiere.Acct</c> namespace. This line calls
/// <c>GetAD_Org_ID()</c>, <c>GetAD_Client_ID()</c>, <c>GetC_Currency_ID()</c>,
/// <c>GetC_ConversionType_ID()</c>, <c>GetDateAcct()</c>, <c>GetDateDoc()</c>, <c>GetC_BPartner_ID()</c>,
/// <c>GetC_BPartner_Location_ID()</c> and <c>IsSOTrx()</c> on it, all Java-faithful names.</description></item>
/// <item><description><c>ProductCost</c> is <b>not ported</b> (the compiled <see cref="MCostDetail"/> remarks state
/// the same). It is referenced through the single alias at the top of this file, assuming it lands in
/// <c>Compiere.Model.Cost</c> next to <see cref="MCostDetail"/>/<c>MCost</c>; the members used are the Java
/// four-argument constructor, <c>GetAccount(int, MAcctSchema, int)</c>, <c>GetProduct()</c> and <c>SetQty(decimal?)</c>.
/// If it lands elsewhere only that alias line changes.</description></item>
/// <item><description>Java's <c>getCostDetail</c> passes <c>this</c> to <c>MCostDetail.getByDocLine</c>. The ported
/// <see cref="MCostDetail.GetByDocLine"/> takes <see cref="IDocumentLine"/> instead (it was written before this class
/// existed) and reads only <c>Get_TableName</c>, <c>GetCtx</c>, <c>Get_TrxName</c>, <c>AD_Client_ID</c>,
/// <c>M_Product_ID</c> and <c>GetID</c>. <see cref="GetCostDetail"/> keeps the Java signature and bridges through the
/// private adapter <c>DocumentLineAdapter</c>; <see cref="DocLine"/> deliberately does <b>not</b> implement
/// <see cref="IDocumentLine"/> (Java's <c>DocLine</c> does not either), so a <see cref="DocLine"/> must not be passed
/// where an <see cref="IDocumentLine"/> is expected.</description></item>
/// <item><description>The generated <c>X_*</c> row classes derive from <see cref="PO"/>, so the Java constructor
/// accepts them unchanged (no table-id switch: every getter is column-index driven, as in Java).</description></item>
/// <item><description>Java writes <c>po.setAD_Org_ID(...)</c> on the line in the constructor. The generated C#
/// properties are getter-only and <see cref="PO.Set_ValueNoCheck(string, object?)"/> is protected, so the public
/// <see cref="PO.Set_ValueOfColumn(string?, object?)"/> is used - the same write Java's generated setter performs.
/// No protected member is touched on another instance.</description></item>
/// <item><description><c>Env.ZERO</c> does not exist in this port; fields initialised with it start at <c>0m</c>.
/// Java's <c>m_LineNetAmt</c> starts as <c>null</c> and is only dereferenced by <c>setLineNetAmtDifference</c>
/// (a Java NPE path), so it is a non-nullable <see cref="decimal"/> defaulting to zero here.
/// <c>m_qty</c>, <c>m_AmtAcctDr</c> and <c>m_AmtAcctCr</c> stay nullable because Java's getters can return
/// <c>null</c>.</description></item>
/// <item><description><c>String.valueOf</c> style concatenation of a nullable amount produces <c>null</c> text in both
/// languages, so no special casing is needed. <c>getClass().getName()</c> -&gt; <see cref="Type.FullName"/>.</description></item>
/// <item><description><c>serialVersionUID</c> has no counterpart and is omitted; no member is unused.</description></item>
/// </list>
/// </remarks>
public class DocLine
{
    /// <summary>
    /// Create Document Line.
    /// </summary>
    /// <param name="po">Line persistent object.</param>
    /// <param name="doc">Header.</param>
    public DocLine(PO po, Doc doc)
    {
        if (po is null)
        {
            throw new ArgumentException("PO is null"); //	Java IllegalArgumentException
        }

        p_po = po;
        m_doc = doc;
        //	Java initialises the logger from getClass(); an instance field initializer cannot call GetType(),
        //	so the same value is assigned here (the runtime type of the line).
        log = CLogger.GetCLogger(GetType());
        //
        //  Document Consistency
        if (p_po.GetAD_Org_ID() == 0)
        {
            p_po.Set_ValueOfColumn("AD_Org_ID", m_doc.GetAD_Org_ID()); //	Java po.setAD_Org_ID
        }
    } //	DocLine

    //	Persistent Object
    /// <summary>Persistent object (Java's protected <c>p_po</c>).</summary>
    protected PO p_po;

    //	Parent
    private Doc m_doc;

    //	Log
    /// <summary>Logger (Java's protected <c>log</c>; assigned in the constructor from the runtime type).</summary>
    protected CLogger log;

    //	Qty
    private decimal? m_qty = null;

    //  -- GL Amounts
    //	Debit Journal Amt
    private decimal m_AmtSourceDr = 0m; //	Env.ZERO
    //	Credit Journal Amt
    private decimal m_AmtSourceCr = 0m; //	Env.ZERO
    //	Net Line Amt
    private decimal m_LineNetAmt; //	Java: null
    //	List Amount
    private decimal m_ListAmt = 0m; //	Env.ZERO
    //	Discount Amount
    private decimal m_DiscountAmt = 0m; //	Env.ZERO

    //	Converted Amounts
    private decimal? m_AmtAcctDr = null;
    private decimal? m_AmtAcctCr = null;
    //	Acct Schema
    private int m_C_AcctSchema_ID = 0;

    //	Product Costs
    private ProductCost? m_productCost = null;
    //	Production indicator
    private bool m_productionBOM = false;
    //	Outside Processing
    private int m_PP_Cost_Collector_ID = 0;
    //	Account used only for GL Journal
    private MAccount? m_account = null;

    //	Accounting Date
    private DateTime? m_DateAcct = null;
    //	Document Date
    private DateTime? m_DateDoc = null;
    //	Sales Region
    private int m_C_SalesRegion_ID = -1;
    //	Sales Region (Java's <c>m_C_BPartner_ID</c>)
    private int m_C_BPartner_ID = -1;
    //	Location From
    private int m_C_LocFrom_ID = 0;
    //	Location To
    private int m_C_LocTo_ID = 0;
    //	Item
    private bool? m_isItem = null;
    //	Currency
    private int m_C_Currency_ID = -1;
    //	Conversion Type
    private int m_C_ConversionType_ID = -1;
    //	Period
    private int m_C_Period_ID = -1;

    /// <summary>
    /// Get Currency.
    /// </summary>
    /// <returns>C_Currency_ID.</returns>
    public int GetC_Currency_ID()
    {
        if (m_C_Currency_ID == -1)
        {
            var index = p_po.GetColumnIndex("C_Currency_ID");
            if (index != -1)
            {
                m_C_Currency_ID = p_po.Get_ValueAsInt(index);
            }

            if (m_C_Currency_ID <= 0)
            {
                m_C_Currency_ID = m_doc.GetC_Currency_ID();
            }
        }

        return m_C_Currency_ID;
    } //  getC_Currency_ID

    /// <summary>
    /// Get Conversion Type.
    /// </summary>
    /// <returns>C_ConversionType_ID.</returns>
    public int GetC_ConversionType_ID()
    {
        if (m_C_ConversionType_ID == -1)
        {
            var index = p_po.GetColumnIndex("C_ConversionType_ID");
            if (index != -1)
            {
                m_C_ConversionType_ID = p_po.Get_ValueAsInt(index);
            }

            if (m_C_ConversionType_ID <= 0)
            {
                m_C_ConversionType_ID = m_doc.GetC_ConversionType_ID();
            }
        }

        return m_C_ConversionType_ID;
    } //  getC_ConversionType_ID

    /// <summary>
    /// Set C_ConversionType_ID.
    /// </summary>
    /// <param name="cConversionTypeId">Id.</param>
    public void SetC_ConversionType_ID(int cConversionTypeId)
    {
        m_C_ConversionType_ID = cConversionTypeId;
    } //	setC_ConversionType_ID

    /// <summary>
    /// Set Amount (DR).
    /// </summary>
    /// <param name="sourceAmt">Source amt.</param>
    public void SetAmount(decimal? sourceAmt)
    {
        m_AmtSourceDr = sourceAmt ?? 0m; //	Env.ZERO
        m_AmtSourceCr = 0m; //	Env.ZERO
    } //  setAmounts

    /// <summary>
    /// Set Amounts.
    /// </summary>
    /// <param name="amtSourceDr">Source amount dr.</param>
    /// <param name="amtSourceCr">Source amount cr.</param>
    public void SetAmount(decimal? amtSourceDr, decimal? amtSourceCr)
    {
        m_AmtSourceDr = amtSourceDr ?? 0m; //	Env.ZERO
        m_AmtSourceCr = amtSourceCr ?? 0m; //	Env.ZERO
    } //  setAmounts

    /// <summary>
    /// Set Converted Amounts.
    /// </summary>
    /// <param name="cAcctSchemaId">Acct schema.</param>
    /// <param name="amtAcctDr">Acct amount dr.</param>
    /// <param name="amtAcctCr">Acct amount cr.</param>
    public void SetConvertedAmt(int cAcctSchemaId, decimal? amtAcctDr, decimal? amtAcctCr)
    {
        m_C_AcctSchema_ID = cAcctSchemaId;
        m_AmtAcctDr = amtAcctDr;
        m_AmtAcctCr = amtAcctCr;
    } //  setConvertedAmt

    /// <summary>
    /// Line Net Amount or Dr-Cr.
    /// </summary>
    /// <returns>Balance.</returns>
    public decimal GetAmtSource()
    {
        return m_AmtSourceDr - m_AmtSourceCr;
    } //  getAmount

    /// <summary>
    /// Get (Journal) Line Source Dr Amount.
    /// </summary>
    /// <returns>DR source amount.</returns>
    public decimal GetAmtSourceDr()
    {
        return m_AmtSourceDr;
    } //  getAmtSourceDr

    /// <summary>
    /// Get (Journal) Line Source Cr Amount.
    /// </summary>
    /// <returns>CR source amount.</returns>
    public decimal GetAmtSourceCr()
    {
        return m_AmtSourceCr;
    } //  getAmtSourceCr

    /// <summary>
    /// Line Journal Accounted Dr Amount.
    /// </summary>
    /// <returns>DR accounted amount.</returns>
    public decimal? GetAmtAcctDr()
    {
        return m_AmtAcctDr;
    } //  getAmtAcctDr

    /// <summary>
    /// Line Journal Accounted Cr Amount.
    /// </summary>
    /// <returns>CR accounted amount.</returns>
    public decimal? GetAmtAcctCr()
    {
        return m_AmtAcctCr;
    } //  getAmtAccrCr

    /// <summary>
    /// Charge Amount.
    /// </summary>
    /// <returns>Charge amount.</returns>
    public decimal GetChargeAmt()
    {
        var index = p_po.GetColumnIndex("ChargeAmt");
        if (index != -1)
        {
            var bd = p_po.Get_ValueAsDecimal(index);
            if (bd is decimal amount)
            {
                return amount;
            }
        }

        return 0m; //	Env.ZERO
    } //  getChargeAmt

    /// <summary>
    /// Set Product Amounts.
    /// </summary>
    /// <param name="lineNetAmt">Line Net Amt.</param>
    /// <param name="priceList">Price List.</param>
    /// <param name="qty">Qty for discount calc.</param>
    public void SetAmount(decimal? lineNetAmt, decimal? priceList, decimal? qty)
    {
        m_LineNetAmt = lineNetAmt ?? 0m; //	Env.ZERO
        var precision = MCurrency.GetStdPrecision(p_po.GetCtx(), GetC_Currency_ID());
        if (priceList is decimal listPrice && qty is decimal quantity)
        {
            //	Java BigDecimal.setScale(precision, RoundingMode.HALF_UP)
            m_ListAmt = decimal.Round(listPrice * quantity, precision, MidpointRounding.AwayFromZero);
        }

        if (m_ListAmt == 0m)
        {
            m_ListAmt = m_LineNetAmt;
        }

        m_DiscountAmt = m_ListAmt - m_LineNetAmt;
        //
        SetAmount(m_ListAmt, m_DiscountAmt);
    } //  setAmounts

    /// <summary>
    /// Line Discount.
    /// </summary>
    /// <returns>Discount amount.</returns>
    public decimal GetDiscount()
    {
        return m_DiscountAmt;
    } //  getDiscount

    /// <summary>
    /// Line List Amount.
    /// </summary>
    /// <returns>List amount.</returns>
    public decimal GetListAmount()
    {
        return m_ListAmt;
    } //  getListAmount

    /// <summary>
    /// Set Line Net Amt Difference.
    /// </summary>
    /// <param name="diff">Difference (to be subtracted).</param>
    public void SetLineNetAmtDifference(decimal? diff)
    {
        //	Java dereferences the difference (an NPE on null); the port subtracts zero instead of crashing.
        var difference = diff ?? 0m;
        var msg = "Diff=" + diff + " - LineNetAmt=" + m_LineNetAmt;
        m_LineNetAmt -= difference;
        m_DiscountAmt = m_ListAmt - m_LineNetAmt;
        SetAmount(m_ListAmt, m_DiscountAmt);
        msg += " -> " + m_LineNetAmt;
        log.Fine(msg);
    } //	setLineNetAmtDifference

    /// <summary>
    /// Set Accounting Date.
    /// </summary>
    /// <param name="dateAcct">Acct date.</param>
    public void SetDateAcct(DateTime? dateAcct)
    {
        m_DateAcct = dateAcct;
    } //  setDateAcct

    /// <summary>
    /// Get Accounting Date.
    /// </summary>
    /// <returns>Accounting date.</returns>
    public DateTime? GetDateAcct()
    {
        if (m_DateAcct is DateTime cached)
        {
            return cached;
        }

        var index = p_po.GetColumnIndex("DateAcct");
        if (index != -1)
        {
            m_DateAcct = p_po.Get_ValueAsDateTime(index);
            if (m_DateAcct is DateTime lineDate)
            {
                return lineDate;
            }
        }

        m_DateAcct = m_doc.GetDateAcct();
        return m_DateAcct;
    } //  getDateAcct

    /// <summary>
    /// Set Document Date.
    /// </summary>
    /// <param name="dateDoc">Doc date.</param>
    public void SetDateDoc(DateTime? dateDoc)
    {
        m_DateDoc = dateDoc;
    } //  setDateDoc

    /// <summary>
    /// Get Document Date.
    /// </summary>
    /// <returns>Document date.</returns>
    public DateTime? GetDateDoc()
    {
        if (m_DateDoc is DateTime cached)
        {
            return cached;
        }

        var index = p_po.GetColumnIndex("DateDoc");
        if (index != -1)
        {
            m_DateDoc = p_po.Get_ValueAsDateTime(index);
            if (m_DateDoc is DateTime lineDate)
            {
                return lineDate;
            }
        }

        m_DateDoc = m_doc.GetDateDoc();
        return m_DateDoc;
    } //  getDateDoc

    /// <summary>
    /// Set GL Journal Account.
    /// </summary>
    /// <param name="acct">Account.</param>
    public void SetAccount(MAccount? acct)
    {
        m_account = acct;
    } //  setAccount

    /// <summary>
    /// Get GL Journal Account.
    /// </summary>
    /// <returns>Account.</returns>
    public MAccount? GetAccount()
    {
        return m_account;
    } //  getAccount

    /// <summary>
    /// Line Account from Product (or Charge).
    /// </summary>
    /// <param name="acctType">See ProductCost.ACCTTYPE_* (0..3).</param>
    /// <param name="acctSchema">Accounting schema.</param>
    /// <returns>Requested Product Account.</returns>
    public MAccount? GetAccount(int acctType, MAcctSchema acctSchema)
    {
        //	Charge Account
        if (GetM_Product_ID() == 0 && GetC_Charge_ID() != 0)
        {
            var amt = -1m; //	Revenue (-)	Java: new BigDecimal(-1)
            if (!m_doc.IsSOTrx())
            {
                amt = +1m; //	Expense (+)	Java: new BigDecimal(+1)
            }

            var acct = GetChargeAccount(acctSchema, amt);
            if (acct is not null)
            {
                return acct;
            }
        }

        //	Product Account
        return GetProductCost().GetAccount(acctType, acctSchema, GetAD_Org_ID());
    } //  getAccount

    /// <summary>
    /// Get Charge.
    /// </summary>
    /// <returns>C_Charge_ID.</returns>
    /// <remarks>Virtual because Java's <c>DocLine_Allocation</c> overrides it; keeping the dispatch makes
    /// <see cref="GetAccount(int, MAcctSchema)"/> see the allocation's value exactly as in Java.</remarks>
    public virtual int GetC_Charge_ID()
    {
        var index = p_po.GetColumnIndex("C_Charge_ID");
        if (index != -1)
        {
            return p_po.Get_ValueAsInt(index);
        }

        return 0;
    } //	getC_Charge_ID

    /// <summary>
    /// Get Charge Account.
    /// </summary>
    /// <param name="acctSchema">Account schema.</param>
    /// <param name="amount">Amount for expense(+)/revenue(-).</param>
    /// <returns>Charge Account or <see langword="null"/>.</returns>
    public MAccount? GetChargeAccount(MAcctSchema acctSchema, decimal? amount)
    {
        var cChargeId = GetC_Charge_ID();
        if (cChargeId == 0)
        {
            return null;
        }

        return MCharge.GetAccount(cChargeId, acctSchema, amount);
    } //  getChargeAccount

    /// <summary>
    /// Get Period.
    /// </summary>
    /// <returns>C_Period_ID.</returns>
    public int GetC_Period_ID()
    {
        if (m_C_Period_ID == -1)
        {
            var index = p_po.GetColumnIndex("C_Period_ID");
            if (index != -1)
            {
                m_C_Period_ID = p_po.Get_ValueAsInt(index);
            }

            if (m_C_Period_ID == -1)
            {
                m_C_Period_ID = 0;
            }
        }

        return m_C_Period_ID;
    } //	getC_Period_ID

    /// <summary>
    /// Set C_Period_ID.
    /// </summary>
    /// <param name="cPeriodId">Id.</param>
    public void SetC_Period_ID(int cPeriodId)
    {
        m_C_Period_ID = cPeriodId;
    } //	setC_Period_ID

    /// <summary>
    /// Get (Journal) AcctSchema.
    /// </summary>
    /// <returns>C_AcctSchema_ID.</returns>
    public int GetC_AcctSchema_ID()
    {
        return m_C_AcctSchema_ID;
    } //  getC_AcctSchema_ID

    /// <summary>
    /// Get Line ID.
    /// </summary>
    /// <returns>Id.</returns>
    /// <remarks>Java's <c>get_ID</c>. The parallel posting batch uses both the Java spelling (<c>Get_ID</c>, called by
    /// <c>Fact</c> and <c>Doc_Cash</c>) and the spelling of the already-ported <see cref="PO"/> (<c>GetID</c>); both
    /// return the same value.</remarks>
    public int Get_ID()
    {
        return p_po.GetID();
    } //	get_ID

    /// <summary>
    /// Get Line ID (see <see cref="Get_ID"/>).
    /// </summary>
    /// <returns>Id.</returns>
    public int GetID()
    {
        return p_po.GetID();
    } //	get_ID

    /// <summary>
    /// Get AD_Org_ID.
    /// </summary>
    /// <returns>Org.</returns>
    public int GetAD_Org_ID()
    {
        return p_po.GetAD_Org_ID();
    } //	getAD_Org_ID

    /// <summary>
    /// Get Order AD_Org_ID.
    /// </summary>
    /// <returns>Order org if defined.</returns>
    public int GetOrder_Org_ID()
    {
        var cOrderLineId = GetC_OrderLine_ID();
        if (cOrderLineId != 0)
        {
            const string sql = "SELECT AD_Org_ID FROM C_OrderLine WHERE C_OrderLine_ID=?";
            var adOrgId = DB.GetSQLValue(null, sql, cOrderLineId);
            if (adOrgId > 0)
            {
                return adOrgId;
            }
        }

        return GetAD_Org_ID();
    } //	getOrder_Org_ID

    /// <summary>
    /// Product.
    /// </summary>
    /// <returns>M_Product_ID.</returns>
    public int GetM_Product_ID()
    {
        var index = p_po.GetColumnIndex("M_Product_ID");
        if (index != -1)
        {
            return p_po.Get_ValueAsInt(index);
        }

        return 0;
    } //  getM_Product_ID

    /// <summary>
    /// Is this an Item Product (vs. not a Service, a charge).
    /// </summary>
    /// <returns><see langword="true"/> if product.</returns>
    public bool IsItem()
    {
        if (m_isItem is bool cachedItem)
        {
            return cachedItem;
        }

        var isItem = false;
        if (GetM_Product_ID() != 0)
        {
            var product = MProduct.Get(Env.GetCtx(), GetM_Product_ID());
            //	Java would NPE on a missing product (product.get_ID()); the port keeps the same result for the
            //	only reachable case by testing for null first.
            if (product is not null && product.GetID() == GetM_Product_ID() && product.IsItem())
            {
                isItem = true;
            }
        }

        m_isItem = isItem;
        return isItem;
    } //	isItem

    /// <summary>
    /// ASI.
    /// </summary>
    /// <returns>M_AttributeSetInstance_ID.</returns>
    public int GetM_AttributeSetInstance_ID()
    {
        var index = p_po.GetColumnIndex("M_AttributeSetInstance_ID");
        if (index != -1)
        {
            return p_po.Get_ValueAsInt(index);
        }

        return 0;
    } //  getM_AttributeSetInstance_ID

    /// <summary>
    /// Get Warehouse Locator (from).
    /// </summary>
    /// <returns>M_Locator_ID.</returns>
    public int GetM_Locator_ID()
    {
        var index = p_po.GetColumnIndex("M_Locator_ID");
        if (index != -1)
        {
            return p_po.Get_ValueAsInt(index);
        }

        return 0;
    } //  getM_Locator_ID

    /// <summary>
    /// Get Warehouse Locator To.
    /// </summary>
    /// <returns>M_Locator_ID.</returns>
    public int GetM_LocatorTo_ID()
    {
        var index = p_po.GetColumnIndex("M_LocatorTo_ID");
        if (index != -1)
        {
            return p_po.Get_ValueAsInt(index);
        }

        return 0;
    } //  getM_LocatorTo_ID

    /// <summary>
    /// Set Production BOM flag.
    /// </summary>
    /// <param name="productionBOM">Flag.</param>
    public void SetProductionBOM(bool productionBOM)
    {
        m_productionBOM = productionBOM;
    } //	setProductionBOM

    /// <summary>
    /// Is this the BOM to be produced.
    /// </summary>
    /// <returns><see langword="true"/> if BOM.</returns>
    public bool IsProductionBOM()
    {
        return m_productionBOM;
    } //	isProductionBOM

    /// <summary>
    /// Get Production Plan.
    /// </summary>
    /// <returns>M_ProductionPlan_ID.</returns>
    public int GetM_ProductionPlan_ID()
    {
        var index = p_po.GetColumnIndex("M_ProductionPlan_ID");
        if (index != -1)
        {
            return p_po.Get_ValueAsInt(index);
        }

        return 0;
    } //  getM_ProductionPlan_ID

    /// <summary>
    /// Get Order Line Reference.
    /// </summary>
    /// <returns>C_OrderLine_ID.</returns>
    public int GetC_OrderLine_ID()
    {
        var index = p_po.GetColumnIndex("C_OrderLine_ID");
        if (index != -1)
        {
            return p_po.Get_ValueAsInt(index);
        }

        return 0;
    } //  getC_OrderLine_ID

    /// <summary>
    /// Get C_LocFrom_ID.
    /// </summary>
    /// <returns>Loc from.</returns>
    public int GetC_LocFrom_ID()
    {
        return m_C_LocFrom_ID;
    } //	getC_LocFrom_ID

    /// <summary>
    /// Set C_LocFrom_ID.
    /// </summary>
    /// <param name="cLocFromId">Loc from.</param>
    public void SetC_LocFrom_ID(int cLocFromId)
    {
        m_C_LocFrom_ID = cLocFromId;
    } //	setC_LocFrom_ID

    /// <summary>
    /// Get PP_Cost_Collector_ID.
    /// </summary>
    /// <returns>Cost Collector ID.</returns>
    public int GetPP_Cost_Collector_ID()
    {
        return m_PP_Cost_Collector_ID;
    } //	getPP_Cost_Collector_ID

    /// <summary>
    /// Get PP_Cost_Collector_ID.
    /// </summary>
    /// <param name="ppCostCollectorId">Cost Collector ID.</param>
    /// <returns>Cost Collector ID.</returns>
    /// <remarks>Upstream bug preserved: Java returns the current value and never assigns the parameter.</remarks>
    public int SetPP_Cost_Collector_ID(int ppCostCollectorId)
    {
        return m_PP_Cost_Collector_ID;
    } //	getPP_Cost_Collector_ID

    /// <summary>
    /// Get C_LocTo_ID.
    /// </summary>
    /// <returns>Loc to.</returns>
    public int GetC_LocTo_ID()
    {
        return m_C_LocTo_ID;
    } //	getC_LocTo_ID

    /// <summary>
    /// Set C_LocTo_ID.
    /// </summary>
    /// <param name="cLocToId">Loc to.</param>
    public void SetC_LocTo_ID(int cLocToId)
    {
        m_C_LocTo_ID = cLocToId;
    } //	setC_LocTo_ID

    /// <summary>
    /// Get Product Cost Info.
    /// </summary>
    /// <returns>Product cost.</returns>
    public ProductCost GetProductCost()
    {
        if (m_productCost is null)
        {
            m_productCost = new ProductCost(Env.GetCtx(),
                GetM_Product_ID(), GetM_AttributeSetInstance_ID(), p_po.Get_TrxName());
        }

        return m_productCost;
    } //	getProductCost

    /// <summary>
    /// Get Product.
    /// </summary>
    /// <returns>Product or <see langword="null"/> if no product.</returns>
    public MProduct? GetProduct()
    {
        if (m_productCost is null)
        {
            m_productCost = new ProductCost(Env.GetCtx(),
                GetM_Product_ID(), GetM_AttributeSetInstance_ID(), p_po.Get_TrxName());
        }

        if (m_productCost is not null)
        {
            return m_productCost.GetProduct();
        }

        return null;
    } //	getProduct

    /// <summary>
    /// Get Revenue Recognition.
    /// </summary>
    /// <returns>C_RevenueRecognition_ID or 0.</returns>
    public int GetC_RevenueRecognition_ID()
    {
        var product = GetProduct();
        if (product is not null)
        {
            return product.C_RevenueRecognition_ID;
        }

        return 0;
    } //  getC_RevenueRecognition_ID

    /// <summary>
    /// Quantity UOM.
    /// </summary>
    /// <returns>Transaction or Storage M_UOM_ID.</returns>
    public int GetC_UOM_ID()
    {
        //	Trx UOM
        var index = p_po.GetColumnIndex("C_UOM_ID");
        if (index != -1)
        {
            return p_po.Get_ValueAsInt(index);
        }

        //  Storage UOM
        var product = GetProduct();
        if (product is not null)
        {
            return product.C_UOM_ID;
        }

        //
        return 0;
    } //  getC_UOM

    /// <summary>
    /// Quantity.
    /// </summary>
    /// <param name="qty">Transaction Qty.</param>
    /// <param name="isSOTrx">SL order trx (i.e. negative qty).</param>
    public void SetQty(decimal? qty, bool isSOTrx)
    {
        if (qty is null)
        {
            m_qty = 0m; //	Env.ZERO
        }
        else if (isSOTrx)
        {
            m_qty = -qty; //	Java qty.negate()
        }
        else
        {
            m_qty = qty;
        }

        GetProductCost().SetQty(qty);
    } //  setQty

    /// <summary>
    /// Quantity.
    /// </summary>
    /// <returns>Transaction Qty.</returns>
    public decimal? GetQty()
    {
        return m_qty;
    } //  getQty

    /// <summary>
    /// Description.
    /// </summary>
    /// <returns>Doc line description.</returns>
    public string? GetDescription()
    {
        var index = p_po.GetColumnIndex("Description");
        if (index != -1)
        {
            return p_po.Get_ValueAsString(index);
        }

        return null;
    } //	getDescription

    /// <summary>
    /// Line Tax.
    /// </summary>
    /// <returns>C_Tax_ID.</returns>
    public int GetC_Tax_ID()
    {
        var index = p_po.GetColumnIndex("C_Tax_ID");
        if (index != -1)
        {
            return p_po.Get_ValueAsInt(index);
        }

        return 0;
    } //	getC_Tax_ID

    /// <summary>
    /// Get Line Number.
    /// </summary>
    /// <returns>Line no.</returns>
    public int GetLine()
    {
        var index = p_po.GetColumnIndex("Line");
        if (index != -1)
        {
            return p_po.Get_ValueAsInt(index);
        }

        return 0;
    } //  getLine

    /// <summary>
    /// Get BPartner.
    /// </summary>
    /// <returns>C_BPartner_ID.</returns>
    public int GetC_BPartner_ID()
    {
        if (m_C_BPartner_ID == -1)
        {
            var index = p_po.GetColumnIndex("C_BPartner_ID");
            if (index != -1)
            {
                m_C_BPartner_ID = p_po.Get_ValueAsInt(index);
            }

            if (m_C_BPartner_ID <= 0)
            {
                m_C_BPartner_ID = m_doc.GetC_BPartner_ID();
            }
        }

        return m_C_BPartner_ID;
    } //  getC_BPartner_ID

    /// <summary>
    /// Set C_BPartner_ID.
    /// </summary>
    /// <param name="cBPartnerId">Id.</param>
    public void SetC_BPartner_ID(int cBPartnerId)
    {
        m_C_BPartner_ID = cBPartnerId;
    } //	setC_BPartner_ID

    /// <summary>
    /// Get C_BPartner_Location_ID.
    /// </summary>
    /// <returns>BPartner Location.</returns>
    public int GetC_BPartner_Location_ID()
    {
        var index = p_po.GetColumnIndex("C_BPartner_Location_ID");
        if (index != -1)
        {
            return p_po.Get_ValueAsInt(index);
        }

        return m_doc.GetC_BPartner_Location_ID();
    } //	getC_BPartner_Location_ID

    /// <summary>
    /// Get TrxOrg.
    /// </summary>
    /// <returns>AD_OrgTrx_ID.</returns>
    public int GetAD_OrgTrx_ID()
    {
        var index = p_po.GetColumnIndex("AD_OrgTrx_ID");
        if (index != -1)
        {
            return p_po.Get_ValueAsInt(index);
        }

        return 0;
    } //  getAD_OrgTrx_ID

    /// <summary>
    /// Get SalesRegion. - get Sales Region from BPartner.
    /// </summary>
    /// <returns>C_SalesRegion_ID.</returns>
    public int GetC_SalesRegion_ID()
    {
        if (m_C_SalesRegion_ID == -1) //	never tried
        {
            if (GetC_BPartner_Location_ID() != 0)
            {
                const string sql = "SELECT COALESCE(C_SalesRegion_ID,0) FROM C_BPartner_Location WHERE C_BPartner_Location_ID=?";
                m_C_SalesRegion_ID = DB.GetSQLValue(null,
                    sql, GetC_BPartner_Location_ID());
                log.Fine("C_SalesRegion_ID=" + m_C_SalesRegion_ID + " (from BPL)");
                if (m_C_SalesRegion_ID == 0)
                {
                    m_C_SalesRegion_ID = -2; //	don't try again
                }
            }
            else
            {
                m_C_SalesRegion_ID = -2; //	don't try again
            }
        }

        if (m_C_SalesRegion_ID < 0) //	invalid
        {
            return 0;
        }

        return m_C_SalesRegion_ID;
    } //  getC_SalesRegion_ID

    /// <summary>
    /// Get Project.
    /// </summary>
    /// <returns>C_Project_ID.</returns>
    public int GetC_Project_ID()
    {
        var index = p_po.GetColumnIndex("C_Project_ID");
        if (index != -1)
        {
            return p_po.Get_ValueAsInt(index);
        }

        return 0;
    } //  getC_Project_ID

    /// <summary>
    /// Get Project Phase.
    /// </summary>
    /// <returns>C_ProjectPhase_ID.</returns>
    public int GetC_ProjectPhase_ID()
    {
        var index = p_po.GetColumnIndex("C_ProjectPhase_ID");
        if (index != -1)
        {
            return p_po.Get_ValueAsInt(index);
        }

        return 0;
    } //  getC_ProjectPhase_ID

    /// <summary>
    /// Get Project Task.
    /// </summary>
    /// <returns>C_ProjectTask_ID.</returns>
    public int GetC_ProjectTask_ID()
    {
        var index = p_po.GetColumnIndex("C_ProjectTask_ID");
        if (index != -1)
        {
            return p_po.Get_ValueAsInt(index);
        }

        return 0;
    } //  getC_ProjectTask_ID

    /// <summary>
    /// Get Campaign.
    /// </summary>
    /// <returns>C_Campaign_ID.</returns>
    public int GetC_Campaign_ID()
    {
        var index = p_po.GetColumnIndex("C_Campaign_ID");
        if (index != -1)
        {
            return p_po.Get_ValueAsInt(index);
        }

        return 0;
    } //  getC_Campaign_ID

    /// <summary>
    /// Get Activity.
    /// </summary>
    /// <returns>C_Activity_ID.</returns>
    public int GetC_Activity_ID()
    {
        var index = p_po.GetColumnIndex("C_Activity_ID");
        if (index != -1)
        {
            return p_po.Get_ValueAsInt(index);
        }

        return 0;
    } //  getC_Activity_ID

    /// <summary>
    /// Get User 1.
    /// </summary>
    /// <returns>User defined 1.</returns>
    public int GetUser1_ID()
    {
        var index = p_po.GetColumnIndex("User1_ID");
        if (index != -1)
        {
            return p_po.Get_ValueAsInt(index);
        }

        return 0;
    } //  getUser1_ID

    /// <summary>
    /// Get User 2.
    /// </summary>
    /// <returns>User defined 2.</returns>
    public int GetUser2_ID()
    {
        var index = p_po.GetColumnIndex("User2_ID");
        if (index != -1)
        {
            return p_po.Get_ValueAsInt(index);
        }

        return 0;
    } //  getUser2_ID

    /// <summary>
    /// Get User 3.
    /// </summary>
    /// <returns>User defined 3.</returns>
    public int GetUser3_ID()
    {
        var index = p_po.GetColumnIndex("User3_ID");
        if (index != -1)
        {
            return p_po.Get_ValueAsInt(index);
        }

        return 0;
    } //  getUser3_ID

    /// <summary>
    /// Get User 4.
    /// </summary>
    /// <returns>User defined 4.</returns>
    public int GetUser4_ID()
    {
        var index = p_po.GetColumnIndex("User4_ID");
        if (index != -1)
        {
            return p_po.Get_ValueAsInt(index);
        }

        return 0;
    } //  getUser4_ID

    /// <summary>
    /// Get UserElement 1.
    /// </summary>
    /// <returns>User Element defined 1.</returns>
    public int GetUserElement1_ID()
    {
        var index = p_po.GetColumnIndex("UserElement1_ID");
        if (index != -1)
        {
            return p_po.Get_ValueAsInt(index);
        }

        return 0;
    } //  getUserElement1_ID

    /// <summary>
    /// Get UserElement 1.
    /// </summary>
    /// <returns>User Element defined 1.</returns>
    public int GetUserElement2_ID()
    {
        var index = p_po.GetColumnIndex("UserElement2_ID");
        if (index != -1)
        {
            return p_po.Get_ValueAsInt(index);
        }

        return 0;
    } //  getUserElement1_ID

    /// <summary>
    /// Get User Defined Column.
    /// </summary>
    /// <param name="columnName">Column name.</param>
    /// <returns>User defined column value.</returns>
    public int GetValue(string columnName)
    {
        var index = p_po.GetColumnIndex(columnName);
        if (index != -1)
        {
            return p_po.Get_ValueAsInt(index);
        }

        return 0;
    } //  getValue

    //AZ Goodwill
    private int m_ReversalLine_ID = 0;

    /// <summary>
    /// Set ReversalLine_ID; store original (voided/reversed) document line.
    /// </summary>
    /// <param name="reversalLineId">Reversal line id.</param>
    public void SetReversalLine_ID(int reversalLineId)
    {
        m_ReversalLine_ID = reversalLineId;
    } //  setReversalLine_ID

    /// <summary>
    /// Get ReversalLine_ID; get original (voided/reversed) document line.
    /// </summary>
    /// <returns>ReversalLine_ID.</returns>
    public int GetReversalLine_ID()
    {
        return m_ReversalLine_ID;
    } //  getReversalLine_ID
    //end AZ Goodwill

    /// <summary>
    /// String representation.
    /// </summary>
    /// <returns>String.</returns>
    public override string ToString()
    {
        var sb = new StringBuilder().Append(GetType().FullName).Append("=["); //	Java getClass().getName()
        sb.Append(p_po.GetID());
        if (GetDescription() is not null)
        {
            sb.Append(',').Append(GetDescription());
        }

        if (GetM_Product_ID() != 0)
        {
            sb.Append(",M_Product_ID=").Append(GetM_Product_ID());
        }

        sb.Append(",Qty=").Append(m_qty)
            .Append(",Amt=").Append(GetAmtSource())
            .Append(']');
        return sb.ToString();
    } //	toString

    /// <summary>
    /// Get the cost details of this document line.
    /// </summary>
    /// <param name="acctSchema">Accounting schema.</param>
    /// <param name="isExcludeLandedCost">Exclude cost detail for landed cost.</param>
    /// <returns>Cost detail list for this document line or <see langword="null"/> if not found.</returns>
    /// <remarks>The ported <see cref="MCostDetail.GetByDocLine"/> takes <see cref="IDocumentLine"/>, not
    /// <see cref="DocLine"/>; the bridge below supplies exactly the members it reads. See the type remarks.</remarks>
    public List<MCostDetail> GetCostDetail(MAcctSchema acctSchema, bool isExcludeLandedCost)
    {
        var costType = MCostType.Get(acctSchema, GetM_Product_ID(), GetAD_Org_ID());
        return MCostDetail.GetByDocLine(new DocumentLineAdapter(this), acctSchema.C_AcctSchema_ID,
            costType.M_CostType_ID, isExcludeLandedCost);
    }

    /// <summary>
    /// Get AD_Client_ID.
    /// </summary>
    /// <returns>Client.</returns>
    public int GetAD_Client_ID()
    {
        return m_doc.GetAD_Client_ID();
    }

    /// <summary>
    /// Whether this is a sales transaction.
    /// </summary>
    /// <returns><see langword="true"/> for a sales transaction.</returns>
    public bool IsSOTrx()
    {
        return m_doc.IsSOTrx();
    }

    /// <summary>
    /// Get context.
    /// </summary>
    /// <returns>Context.</returns>
    public IDictionary<string, object?> GetCtx()
    {
        return p_po.GetCtx();
    }

    /// <summary>
    /// Get transaction name.
    /// </summary>
    /// <returns>Transaction name.</returns>
    public string? Get_TrxName()
    {
        return p_po.Get_TrxName();
    }

    /// <summary>
    /// Get table name.
    /// </summary>
    /// <returns>Table name.</returns>
    public string? GetTableName()
    {
        return p_po.Get_TableName();
    }

    /// <summary>
    /// Set source entity or document.
    /// </summary>
    /// <param name="entity">Entity.</param>
    public void SetSourceEntity(PO entity)
    {
        p_po = entity;
    }

    /// <summary>
    /// Get source entity or document.
    /// </summary>
    /// <returns>Source entity.</returns>
    public PO GetSourceEntity()
    {
        return p_po;
    }

    /// <summary>
    /// Get Parent Account doc.
    /// </summary>
    /// <returns>Parent document.</returns>
    public Doc GetParentDocument()
    {
        return m_doc;
    }

    /// <summary>
    /// Adapts a <see cref="DocLine"/> to <see cref="IDocumentLine"/> for the cost module.
    /// </summary>
    /// <remarks>Java's <c>DocLine</c> is not an <c>IDocumentLine</c>; the ported
    /// <see cref="MCostDetail.GetByDocLine"/> takes the interface because it was written before this class existed.
    /// That method reads only <c>Get_TableName</c>, <c>GetCtx</c>, <c>Get_TrxName</c>, <c>AD_Client_ID</c>,
    /// <c>M_Product_ID</c> and <c>GetID</c>; the remaining members forward what Java's document-line models compute
    /// from their own columns (or a neutral default when <see cref="DocLine"/> genuinely has no such value, e.g. the
    /// document type, which lives on the header). Never escapes this file.</remarks>
    private sealed class DocumentLineAdapter : IDocumentLine
    {
        private readonly DocLine m_line;

        internal DocumentLineAdapter(DocLine line)
        {
            m_line = line;
        }

        public IDictionary<string, object?> GetCtx() => m_line.GetCtx();

        public string? Get_TrxName() => m_line.Get_TrxName();

        public string? Get_TableName() => m_line.GetTableName();

        public int GetID() => m_line.GetID();

        public int AD_Client_ID => m_line.GetAD_Client_ID();

        public int AD_Org_ID => m_line.GetAD_Org_ID();

        public int M_Product_ID => m_line.GetM_Product_ID();

        /// <remarks>The document type is a header column and Java's <c>DocLine</c> has no such member; the cost
        /// module never reads it.</remarks>
        public int C_DocType_ID => 0;

        public string? GetDescription() => m_line.GetDescription();

        public int M_Locator_ID
        {
            get => m_line.GetM_Locator_ID();
            set => m_line.p_po.Set_ValueOfColumn("M_Locator_ID", value);
        }

        public int M_LocatorTo_ID => m_line.GetM_LocatorTo_ID();

        public int M_AttributeSetInstance_ID
        {
            get => m_line.GetM_AttributeSetInstance_ID();
            set => m_line.p_po.Set_ValueOfColumn("M_AttributeSetInstance_ID", value);
        }

        public int M_AttributeSetInstanceTo_ID => ColumnInt("M_AttributeSetInstanceTo_ID");

        public DateTime? GetDateAcct() => m_line.GetDateAcct();

        public decimal? GetMovementQty() => ColumnDecimal("MovementQty");

        public bool IsSOTrx() => m_line.IsSOTrx();

        public int GetReversalLine_ID() => m_line.GetReversalLine_ID();

        public int C_Currency_ID => m_line.GetC_Currency_ID();

        public int C_ConversionType_ID => m_line.GetC_ConversionType_ID();

        public decimal? GetPriceActual() => ColumnDecimal("PriceActual");

        /// <remarks>Computed by the Java document-line models only; a <see cref="DocLine"/> has no equivalent.</remarks>
        public decimal? GetPriceActualCurrency() => null;

        /// <remarks>Implemented by the Java document-line models only; a <see cref="DocLine"/> has no equivalent.</remarks>
        public IDocumentLine? GetReversalDocumentLine() => null;

        /// <remarks>Implemented by the Java document-line models only; a <see cref="DocLine"/> has no equivalent.</remarks>
        public bool IsReversalParent() => false;

        private int ColumnInt(string columnName)
        {
            var index = m_line.p_po.GetColumnIndex(columnName);
            return index < 0 ? 0 : m_line.p_po.Get_ValueAsInt(index);
        }

        private decimal? ColumnDecimal(string columnName)
        {
            var index = m_line.p_po.GetColumnIndex(columnName);
            return index < 0 ? null : m_line.p_po.Get_ValueAsDecimal(index);
        }
    }
} //	DocumentLine
