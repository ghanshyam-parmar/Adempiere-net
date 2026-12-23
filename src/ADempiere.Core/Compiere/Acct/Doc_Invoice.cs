using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Acct.Core;
using Compiere.Model.Cost;
using Compiere.Model.Documents;
using Compiere.Model.Product;
using Compiere.Util;

namespace Compiere.Acct;

/// <summary>
/// Post Invoice Documents.
/// <para>Table: C_Invoice (318); Document Types: ARI, ARC, ARF, API, APC.</para>
/// Port of <c>org.compiere.acct.Doc_Invoice</c> (<c>Doc_Invoice.java</c>, 1,011 lines).
/// </summary>
/// <remarks>
/// <para>Staged by the accounting-posting batch: <c>ADempiere.Core.csproj</c> excludes
/// <c>Compiere/Acct/Post/**</c> from compilation until the batch is integrated; the file is written against the
/// peers and is not built yet.</para>
/// <para>Java -&gt; C# substitutions:</para>
/// <list type="bullet">
/// <item><description><c>java.util.Properties</c> -&gt; <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>java.sql.ResultSet</c> -&gt; <see cref="DbDataReader"/>;
/// <c>PreparedStatement</c> -&gt; <c>DB.PrepareStatement(sql[, parameters], trxName)</c>;
/// <c>DB.close(rs, pstmt)</c> -&gt; <c>using</c>; <c>java.math.BigDecimal</c> -&gt; <see cref="decimal"/>?;
/// <c>java.sql.Timestamp</c> -&gt; <see cref="DateTime"/>?; <c>Env.ZERO</c> -&gt; <c>0m</c>;
/// <c>BigDecimal.signum()</c> comparisons -&gt; comparisons with <c>0m</c>.</description></item>
/// <item><description><c>java.util.ArrayList&lt;Fact&gt;</c>/<c>&lt;DocLine&gt;</c>/<c>&lt;DocTax&gt;</c> -&gt;
/// <see cref="List{T}"/> (arrays filled with collection expressions); on an unknown document type the Java code sets the
/// fact to <c>null</c> and still adds it (<c>fact = null!</c> + <c>facts.Add(fact)</c>; the posting engine maps a null
/// Fact to STATUS_Error).</description></item>
/// <item><description>Flag columns are <c>"Y"</c>/<c>"N"</c> strings: <c>MInvoice.isTaxIncluded()</c> -&gt;
/// <c>IsTaxIncluded == "Y"</c>, <c>MAcctSchema.isAccrual()/isTradeDiscountPosted()/isPostServices()/
/// isExplicitCostAdjustment()</c> -&gt; the generated properties compared with <c>"Y"</c> (the Java boolean getters are
/// generated from those columns).</description></item>
/// <item><description><c>MInvoiceLine.isDescription()</c> is <c>private</c> in the ported
/// <see cref="MInvoiceLine"/>, so the same column is read as <c>line.IsDescription == "Y"</c>;
/// <c>MInvoice.getGrandTotal()</c> (no-arg generated getter) -&gt; <c>invoice.GrandTotal</c>.</description></item>
/// <item><description><c>ProductCost</c> is not ported. The account types it defines are declared here as documented
/// local constants with the Java values (<c>P_Revenue = 1</c>, <c>P_Expense = 2</c>, <c>P_Asset = 3</c>,
/// <c>P_TDiscountRec = 7</c>, <c>P_TDiscountGrant = 8</c>, <c>P_CostAdjustment = 9</c>,
/// <c>P_InventoryClearing = 10</c>) and passed to <c>DocLine.GetAccount(int, MAcctSchema)</c> - the exact contract
/// Java's <c>DocLine.getAccount</c> delegates to <c>ProductCost</c>. The two account lookups Java performs through a
/// <c>new ProductCost(...)</c> in <see cref="LandedCost"/> are reproduced by
/// <see cref="GetProductAccount"/>/<see cref="GetProductAccountDefault"/> with ProductCost's own SQL
/// (<c>M_Product_Acct</c>, falling back to <c>M_Product_Category_Acct</c> when the product is 0) and
/// <c>MAccount.GetValidCombination(...)</c> - generic dictionary reads, no invented class.</description></item>
/// <item><description><c>MLandedCostAllocation</c> is not ported: <see cref="GetLandedCostAllocations"/> queries
/// <c>C_LandedCostAllocation</c> with the same SQL as <c>MLandedCostAllocation.getOfInvoiceLine</c> and materializes the
/// generated <see cref="X_C_LandedCostAllocation"/>; <see cref="GetLandedCostPriceActual"/> reproduces
/// <c>MLandedCostAllocation.getPriceActual()</c> (convertBase of <c>Amt</c>, divide by <c>Qty</c> at the invoice price
/// list's price precision, negated for AP credit memos) and <c>getC_Currency_ID()/getDateAcct()/
/// getC_ConversionType_ID()</c> are read from the invoice line's parent invoice, as that class does.</description></item>
/// <item><description><c>MClientInfo.get(ctx, clientId, trxName)</c> -&gt; <c>MClientInfo.Get(ctx, clientId,
/// trxName)</c>; <c>getC_AcctSchema1_ID()</c> is read through <c>Get_ValueAsInt(GetColumnIndex("C_AcctSchema1_ID"))</c>
/// because the ported <see cref="MClientInfo"/> exposes the primary schema only via
/// <c>GetMAcctSchema1()</c>, which is a different lookup path (same in Doc_Order).</description></item>
/// <item><description><c>Arrays.stream(...).reduce(BigDecimal.ZERO, BigDecimal::add)</c> and the following
/// <c>forEach</c> are written as one loop in the same order of effects; <c>BigDecimal.divide(divisor,
/// RoundingMode.HALF_UP)</c> (scale = divisor-free variant uses <c>this.scale()</c>) becomes
/// <see cref="DecimalScale"/> + <see cref="MidpointRounding.AwayFromZero"/> (the CLR nearest to HALF_UP).
/// <c>java.util.Optional.ofNullable(...).orElseGet(() -&gt; ZERO)</c> -&gt; <c>?? 0m</c>.</description></item>
/// <item><description><c>DocTax</c> (the tax-line peer) is staged in <c>Compiere.Model</c>, not in
/// <c>Compiere.Acct</c>; <c>DocLine</c>/<c>Fact</c>/<c>FactLine</c> live in <c>Compiere.Acct</c> (same namespace as this
/// class).</description></item>
/// <item><description>Java's commented-out <c>MCostDetail.createInvoice</c> blocks are dead code and are not carried
/// over; the surrounding live logic is unchanged.</description></item>
/// </list>
/// <para>Base members relied on (<c>Compiere.Acct.Doc</c>; verified against the <c>Doc.cs</c>/<c>Doc.PartB.cs</c> on disk):</para>
/// <list type="bullet">
/// <item><description><c>protected Doc(MAcctSchema[] ass, Type clazz, DbDataReader rs, string? defaultDocumentType,
/// string? trxName)</c>.</description></item>
/// <item><description><c>protected abstract string? LoadDocumentDetails()</c>;
/// <c>public abstract decimal GetBalance()</c>;
/// <c>public abstract List&lt;Fact&gt;? CreateFacts(MAcctSchema acctSchema)</c>.</description></item>
/// <item><description><c>GetPO()</c>, <c>GetCtx()</c>, <c>GetTrxName()</c>, <c>Get_ID()</c>, <c>GetAD_Client_ID()</c>,
/// <c>GetDocumentType()</c>, <c>GetC_Currency_ID()</c>, <c>GetC_BPartner_Location_ID()</c>,
/// <c>GetAmount(int)</c>, <c>SetAmount(int, decimal?)</c>, <c>SetDateDoc(DateTime?)</c>,
/// <c>GetAccount(int, MAcctSchema)</c>, <c>GetValidCombinationId(int, MAcctSchema)</c>, <c>IsTaxIncluded()</c>,
/// <c>SetIsTaxIncluded(bool)</c>, <c>SetIsMultiCurrency(bool)</c>, <c>ToString()</c>.</description></item>
/// <item><description><c>protected DocLine[]? p_lines</c>; <c>protected string? p_Error</c>;
/// <c>protected CLogger log</c>.</description></item>
/// <item><description>Constants <c>AMTTYPE_Gross</c>, <c>AMTTYPE_Net</c>, <c>AMTTYPE_Charge</c>,
/// <c>DOCTYPE_ARInvoice</c>, <c>DOCTYPE_ARProForma</c>, <c>DOCTYPE_ARCredit</c>, <c>DOCTYPE_APInvoice</c>,
/// <c>DOCTYPE_APCredit</c>, <c>ACCTTYPE_Charge</c>, <c>ACCTTYPE_C_Receivable</c>,
/// <c>ACCTTYPE_C_Receivable_Services</c>, <c>ACCTTYPE_V_Liability</c>, <c>ACCTTYPE_V_Liability_Services</c>
/// (Java names kept, and referenced as <c>Doc.&lt;NAME&gt;</c> exactly as the Java subclass does).</description></item>
/// </list>
/// <para>Peer members relied on:</para>
/// <list type="bullet">
/// <item><description><c>DocLine(PO po, Doc doc)</c>; <c>GetC_Tax_ID()</c>, <c>Get_ID()</c>, <c>GetAmtSource()</c>,
/// <c>GetDiscount()</c>, <c>GetAccount(int, MAcctSchema)</c>, <c>GetDescription()</c>, <c>IsItem()</c>,
/// <c>SetQty(decimal?, bool)</c>, <c>SetAmount(decimal?)</c>, <c>SetAmount(decimal?, decimal?, decimal?)</c>,
/// <c>SetLineNetAmtDifference(decimal?)</c>, <c>ToString()</c>.</description></item>
/// <item><description><c>DocTax(int cTaxId, string? name, decimal? rate, decimal? taxBaseAmt, decimal? amount,
/// bool salesTax)</c>; <c>GetC_Tax_ID()</c>, <c>GetAmount()</c>, <c>GetRate()</c>, <c>GetAPTaxType()</c>,
/// <c>GetAccount(int, MAcctSchema)</c>, <c>AddIncludedTax(decimal)</c>, <c>IsIncludedTaxDifference()</c>,
/// <c>GetIncludedTaxDifference()</c>, <c>ToString()</c>; constants <c>ACCTTYPE_TaxDue</c>,
/// <c>ACCTTYPE_TaxCredit</c>, <c>ACCTTYPE_TaxExpense</c>.</description></item>
/// <item><description><c>Fact(Doc doc, MAcctSchema acctSchema, string postingType)</c>; <c>POST_Actual</c>;
/// <c>FactLine? CreateLine(DocLine? docLine, MAccount? account, int cCurrencyId, decimal? debitAmt,
/// decimal? creditAmt)</c>; <c>FactLine[] GetLines()</c>.</description></item>
/// <item><description><c>FactLine</c>: <c>GetAD_Org_ID()</c>, <c>SetC_Tax_ID(int)</c>, <c>SetM_Product_ID(int)</c>,
/// <c>SetDescription(string?)</c>, <c>GetAcctBalance()</c>, <c>SetLocationFromOrg(int, bool)</c>,
/// <c>SetLocationFromBPartner(int, bool)</c> (Java's inherited generated setters; the ported <c>FactLine</c> exposes them as methods because the generated C# properties are getter-only).</description></item>
/// </list>
/// </remarks>
public class Doc_Invoice : Doc
{
    /// <summary>Local mirror of <c>ProductCost.ACCTTYPE_P_Revenue</c> (ProductCost is not ported).</summary>
    private const int ACCTTYPE_P_Revenue = 1;

    /// <summary>Local mirror of <c>ProductCost.ACCTTYPE_P_Expense</c> (ProductCost is not ported).</summary>
    private const int ACCTTYPE_P_Expense = 2;

    /// <summary>Local mirror of <c>ProductCost.ACCTTYPE_P_Asset</c> (ProductCost is not ported).</summary>
    private const int ACCTTYPE_P_Asset = 3;

    /// <summary>Local mirror of <c>ProductCost.ACCTTYPE_P_TDiscountRec</c> (ProductCost is not ported).</summary>
    private const int ACCTTYPE_P_TDiscountRec = 7;

    /// <summary>Local mirror of <c>ProductCost.ACCTTYPE_P_TDiscountGrant</c> (ProductCost is not ported).</summary>
    private const int ACCTTYPE_P_TDiscountGrant = 8;

    /// <summary>Local mirror of <c>ProductCost.ACCTTYPE_P_CostAdjustment</c> (ProductCost is not ported).</summary>
    private const int ACCTTYPE_P_CostAdjustment = 9;

    /// <summary>Local mirror of <c>ProductCost.ACCTTYPE_P_InventoryClearing</c> (ProductCost is not ported).</summary>
    private const int ACCTTYPE_P_InventoryClearing = 10;

    /// <summary>Creates the posting document for a C_Invoice record.</summary>
    /// <param name="ass">Accounting schemata.</param>
    /// <param name="rs">Reader positioned on the C_Invoice row.</param>
    /// <param name="trxName">Transaction.</param>
    public Doc_Invoice(MAcctSchema[] ass, DbDataReader rs, string? trxName)
        : base(ass, typeof(MInvoice), rs, null, trxName)
    {
    } //	Doc_Invoice

    /// <summary>Contained Optional Tax Lines.</summary>
    private DocTax[]? m_taxes;

    /// <summary>Currency Precision.</summary>
    private int m_precision = -1;

    /// <summary>All lines are Service.</summary>
    private bool m_allLinesService = true;

    /// <summary>All lines are product item.</summary>
    private bool m_allLinesItem = true;

    /// <summary>
    /// Load Specific Document Details.
    /// </summary>
    /// <returns>Error message or null.</returns>
    protected override string? LoadDocumentDetails()
    {
        var invoice = (MInvoice)GetPO();
        SetDateDoc(invoice.DateInvoiced);
        SetIsTaxIncluded(invoice.IsTaxIncluded == "Y");
        //	Amounts
        SetAmount(Doc.AMTTYPE_Gross, invoice.GrandTotal);
        SetAmount(Doc.AMTTYPE_Net, invoice.TotalLines);
        SetAmount(Doc.AMTTYPE_Charge, invoice.ChargeAmt);

        //	Contained Objects
        m_taxes = LoadTaxes();
        p_lines = LoadLines(invoice);
        log.Fine("Lines=" + p_lines!.Length + ", Taxes=" + m_taxes!.Length);
        return null;
    } //  loadDocumentDetails

    /// <summary>
    /// Load Invoice Taxes.
    /// </summary>
    /// <returns>DocTax Array.</returns>
    private DocTax[]? LoadTaxes()
    {
        var list = new List<DocTax>();
        const string sql = "SELECT it.C_Tax_ID, t.Name, t.Rate, it.TaxBaseAmt, it.TaxAmt, t.IsSalesTax "
                           + "FROM C_Tax t, C_InvoiceTax it "
                           + "WHERE t.C_Tax_ID=it.C_Tax_ID AND it.C_Invoice_ID=?";
        try
        {
            using var statement = DB.PrepareStatement(sql, [Get_ID()], GetTrxName());
            using var reader = statement.ExecuteReader();
            //
            while (reader.Read())
            {
                var cTaxId = reader.GetInt32(0);
                var name = reader.GetString(1);
                var rate = reader.IsDBNull(2) ? (decimal?)null : reader.GetDecimal(2);
                var taxBaseAmt = reader.IsDBNull(3) ? (decimal?)null : reader.GetDecimal(3);
                var amount = reader.IsDBNull(4) ? (decimal?)null : reader.GetDecimal(4);
                var salesTax = "Y".Equals(reader.IsDBNull(5) ? null : reader.GetString(5));
                //
                var taxLine = new DocTax(cTaxId, name, rate,
                    taxBaseAmt, amount, salesTax);
                log.Fine(taxLine.ToString());
                list.Add(taxLine);
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
            return null;
        }

        //	Return Array
        return [.. list];
    } //	loadTaxes

    /// <summary>
    /// Load Invoice Line.
    /// </summary>
    /// <param name="invoice">Invoice.</param>
    /// <returns>DocLine Array.</returns>
    private DocLine[] LoadLines(MInvoice invoice)
    {
        var list = new List<DocLine>();
        //
        var lines = invoice.getLines(false);
        foreach (var line in lines)
        {
            if (line.IsDescription == "Y") //	line.isDescription()
            {
                continue;
            }

            var docLine = new DocLine(line, this);
            //	Qty
            var qty = line.QtyInvoiced;
            var cm = Doc.DOCTYPE_ARCredit.Equals(GetDocumentType())
                     || Doc.DOCTYPE_APCredit.Equals(GetDocumentType());
            docLine.SetQty(cm ? -(qty ?? 0m) : qty, invoice.isSOTrx());
            //
            var lineNetAmt = line.LineNetAmt;
            var priceList = line.PriceList;
            var cTaxId = docLine.GetC_Tax_ID();
            //	Correct included Tax
            if (IsTaxIncluded() && cTaxId != 0)
            {
                var tax = MTax.Get(GetCtx(), cTaxId);
                if (!tax.IsZeroTax())
                {
                    var lineNetAmtTax = tax.CalculateTax(lineNetAmt, true, GetStdPrecision());
                    log.Fine("LineNetAmt=" + lineNetAmt + " - Tax=" + lineNetAmtTax);
                    lineNetAmt = (lineNetAmt ?? 0m) - lineNetAmtTax;
                    var taxes = m_taxes!;
                    for (var t = 0; t < taxes.Length; t++)
                    {
                        if (taxes[t].GetC_Tax_ID() == cTaxId)
                        {
                            taxes[t].AddIncludedTax(lineNetAmtTax);
                            break;
                        }
                    }

                    var priceListTax = tax.CalculateTax(priceList, true, GetStdPrecision());
                    priceList = (priceList ?? 0m) - priceListTax;
                }
            } //	correct included Tax

            docLine.SetAmount(lineNetAmt, priceList, qty); //	qty for discount calc
            if (docLine.IsItem())
            {
                m_allLinesService = false;
            }
            else
            {
                m_allLinesItem = false;
            }

            //
            log.Fine(docLine.ToString());
            list.Add(docLine);
        }

        //	Convert to Array
        var dls = list.ToArray();

        //	Included Tax - make sure that no difference
        if (IsTaxIncluded())
        {
            var taxes = m_taxes!;
            for (var i = 0; i < taxes.Length; i++)
            {
                if (taxes[i].IsIncludedTaxDifference())
                {
                    var diff = taxes[i].GetIncludedTaxDifference();
                    for (var j = 0; j < dls.Length; j++)
                    {
                        if (dls[j].GetC_Tax_ID() == taxes[i].GetC_Tax_ID())
                        {
                            dls[j].SetLineNetAmtDifference(diff);
                            break;
                        }
                    } //	for all lines
                } //	tax difference
            } //	for all taxes
        } //	Included Tax difference

        //	Return Array
        return dls;
    } //	loadLines

    /// <summary>
    /// Get Currency Precision.
    /// </summary>
    /// <returns>Precision.</returns>
    private int GetStdPrecision()
    {
        if (m_precision == -1)
        {
            m_precision = MCurrency.GetStdPrecision(GetCtx(), GetC_Currency_ID());
        }

        return m_precision;
    } //	getPrecision

    /// <summary>
    /// Get Source Currency Balance - subtracts line and tax amounts from total - no rounding.
    /// </summary>
    /// <returns>Positive amount, if total invoice is bigger than lines.</returns>
    public override decimal GetBalance()
    {
        var retValue = 0m; //	Env.ZERO
        var sb = new StringBuilder(" [");
        //  Total
        retValue += GetAmount(Doc.AMTTYPE_Gross) ?? 0m;
        sb.Append(GetAmount(Doc.AMTTYPE_Gross));
        //  - Header Charge
        retValue -= GetAmount(Doc.AMTTYPE_Charge) ?? 0m;
        sb.Append("-").Append(GetAmount(Doc.AMTTYPE_Charge));
        //  - Tax
        foreach (var tax in m_taxes!)
        {
            retValue -= tax.GetAmount() ?? 0m;
            sb.Append("-").Append(tax.GetAmount());
        }

        //  - Lines
        foreach (var line in p_lines!)
        {
            retValue -= line.GetAmtSource();
            sb.Append("-").Append(line.GetAmtSource());
        }

        sb.Append("]");
        //
        log.Fine(ToString() + " Balance=" + retValue + sb);
        return retValue;
    } //  getBalance

    /// <summary>
    /// Create Facts (the accounting logic) for ARI, ARC, ARF, API, APC.
    /// <code>
    ///  ARI, ARF
    ///      Receivables     DR
    ///      Charge                  CR
    ///      TaxDue                  CR
    ///      Revenue                 CR
    ///
    ///  ARC
    ///      Receivables             CR
    ///      Charge          DR
    ///      TaxDue          DR
    ///      Revenue         RR
    ///
    ///  API
    ///      Payables                CR
    ///      Charge          DR
    ///      TaxCredit       DR
    ///      Expense         DR
    ///
    ///  APC
    ///      Payables        DR
    ///      Charge                  CR
    ///      TaxCredit               CR
    ///      Expense                 CR
    /// </code>
    /// </summary>
    /// <param name="acctSchema">Accounting schema.</param>
    /// <returns>Fact.</returns>
    public override List<Fact>? CreateFacts(MAcctSchema acctSchema)
    {
        //
        var facts = new List<Fact>();
        //  create Fact Header
        Fact fact = new Fact(this, acctSchema, Fact.POST_Actual);

        //  Cash based accounting
        if (acctSchema.IsAccrual != "Y")
        {
            return facts;
        }

        //  ** ARI, ARF
        if (Doc.DOCTYPE_ARInvoice.Equals(GetDocumentType())
            || Doc.DOCTYPE_ARProForma.Equals(GetDocumentType()))
        {
            var grossAmt = GetAmount(Doc.AMTTYPE_Gross) ?? 0m;
            var serviceAmt = 0m;

            //  Header Charge           CR
            var amt = GetAmount(Doc.AMTTYPE_Charge);
            if (amt != null && amt != 0m)
            {
                fact.CreateLine(null, GetAccount(Doc.ACCTTYPE_Charge, acctSchema),
                    GetC_Currency_ID(), null, amt);
            }

            //  TaxDue                  CR
            var taxes = m_taxes!;
            for (var i = 0; i < taxes.Length; i++)
            {
                amt = taxes[i].GetAmount();
                if (amt != null)
                {
                    var tl = fact.CreateLine(null, taxes[i].GetAccount(DocTax.ACCTTYPE_TaxDue, acctSchema),
                        GetC_Currency_ID(), null, amt);
                    if (tl != null)
                    {
                        tl.SetC_Tax_ID(taxes[i].GetC_Tax_ID());
                    }
                }
            }

            //  Revenue                 CR
            var lines = p_lines!;
            for (var i = 0; i < lines.Length; i++)
            {
                amt = lines[i].GetAmtSource();
                decimal? dAmt = null;
                if (acctSchema.IsTradeDiscountPosted == "Y")
                {
                    var discount = lines[i].GetDiscount();
                    if (discount != 0m)
                    {
                        amt += discount;
                        dAmt = discount;
                        fact.CreateLine(lines[i],
                            lines[i].GetAccount(ACCTTYPE_P_TDiscountGrant, acctSchema),
                            GetC_Currency_ID(), dAmt, null);
                    }
                }

                fact.CreateLine(lines[i],
                    lines[i].GetAccount(ACCTTYPE_P_Revenue, acctSchema),
                    GetC_Currency_ID(), null, amt);
                if (!lines[i].IsItem())
                {
                    grossAmt -= amt ?? 0m;
                    serviceAmt += amt ?? 0m;
                }
            }

            //  Set Locations
            var fLines = fact.GetLines();
            for (var i = 0; i < fLines.Length; i++)
            {
                if (fLines[i] != null)
                {
                    fLines[i].SetLocationFromOrg(fLines[i].GetAD_Org_ID(), true); //  from Loc
                    fLines[i].SetLocationFromBPartner(GetC_BPartner_Location_ID(), false); //  to Loc
                }
            }

            //  Receivables     DR
            var receivablesId = GetValidCombinationId(Doc.ACCTTYPE_C_Receivable, acctSchema);
            var receivablesServicesId = GetValidCombinationId(Doc.ACCTTYPE_C_Receivable_Services, acctSchema);
            if (m_allLinesItem || acctSchema.IsPostServices != "Y"
                || receivablesId == receivablesServicesId)
            {
                grossAmt = GetAmount(Doc.AMTTYPE_Gross) ?? 0m;
                serviceAmt = 0m;
            }
            else if (m_allLinesService)
            {
                serviceAmt = GetAmount(Doc.AMTTYPE_Gross) ?? 0m;
                grossAmt = 0m;
            }

            if (grossAmt != 0m)
            {
                fact.CreateLine(null, MAccount.GetValidCombination(GetCtx(), receivablesId, GetTrxName()),
                    GetC_Currency_ID(), grossAmt, null);
            }

            if (serviceAmt != 0m)
            {
                fact.CreateLine(null, MAccount.GetValidCombination(GetCtx(), receivablesServicesId, GetTrxName()),
                    GetC_Currency_ID(), serviceAmt, null);
            }
        }
        //  ARC
        else if (Doc.DOCTYPE_ARCredit.Equals(GetDocumentType()))
        {
            var grossAmt = GetAmount(Doc.AMTTYPE_Gross) ?? 0m;
            var serviceAmt = 0m;

            //  Header Charge   DR
            var amt = GetAmount(Doc.AMTTYPE_Charge);
            if (amt != null && amt != 0m)
            {
                fact.CreateLine(null, GetAccount(Doc.ACCTTYPE_Charge, acctSchema),
                    GetC_Currency_ID(), amt, null);
            }

            //  TaxDue          DR
            var taxes = m_taxes!;
            for (var i = 0; i < taxes.Length; i++)
            {
                amt = taxes[i].GetAmount();
                if (amt != null)
                {
                    var tl = fact.CreateLine(null, taxes[i].GetAccount(DocTax.ACCTTYPE_TaxDue, acctSchema),
                        GetC_Currency_ID(), amt, null);
                    if (tl != null)
                    {
                        tl.SetC_Tax_ID(taxes[i].GetC_Tax_ID());
                    }
                }
            }

            //  Revenue         CR
            var lines = p_lines!;
            for (var i = 0; i < lines.Length; i++)
            {
                amt = lines[i].GetAmtSource();
                decimal? dAmt = null;
                if (acctSchema.IsTradeDiscountPosted == "Y")
                {
                    var discount = lines[i].GetDiscount();
                    if (discount != 0m)
                    {
                        amt += discount;
                        dAmt = discount;
                        fact.CreateLine(lines[i],
                            lines[i].GetAccount(ACCTTYPE_P_TDiscountGrant, acctSchema),
                            GetC_Currency_ID(), null, dAmt);
                    }
                }

                fact.CreateLine(lines[i],
                    lines[i].GetAccount(ACCTTYPE_P_Revenue, acctSchema),
                    GetC_Currency_ID(), amt, null);
                if (!lines[i].IsItem())
                {
                    grossAmt -= amt ?? 0m;
                    serviceAmt += amt ?? 0m;
                }
            }

            //  Set Locations
            var fLines = fact.GetLines();
            for (var i = 0; i < fLines.Length; i++)
            {
                if (fLines[i] != null)
                {
                    fLines[i].SetLocationFromOrg(fLines[i].GetAD_Org_ID(), true); //  from Loc
                    fLines[i].SetLocationFromBPartner(GetC_BPartner_Location_ID(), false); //  to Loc
                }
            }

            //  Receivables             CR
            var receivablesId = GetValidCombinationId(Doc.ACCTTYPE_C_Receivable, acctSchema);
            var receivablesServicesId = GetValidCombinationId(Doc.ACCTTYPE_C_Receivable_Services, acctSchema);
            if (m_allLinesItem || acctSchema.IsPostServices != "Y"
                || receivablesId == receivablesServicesId)
            {
                grossAmt = GetAmount(Doc.AMTTYPE_Gross) ?? 0m;
                serviceAmt = 0m;
            }
            else if (m_allLinesService)
            {
                serviceAmt = GetAmount(Doc.AMTTYPE_Gross) ?? 0m;
                grossAmt = 0m;
            }

            if (grossAmt != 0m)
            {
                fact.CreateLine(null, MAccount.GetValidCombination(GetCtx(), receivablesId, GetTrxName()),
                    GetC_Currency_ID(), null, grossAmt);
            }

            if (serviceAmt != 0m)
            {
                fact.CreateLine(null, MAccount.GetValidCombination(GetCtx(), receivablesServicesId, GetTrxName()),
                    GetC_Currency_ID(), null, serviceAmt);
            }
        }

        //  ** API
        else if (Doc.DOCTYPE_APInvoice.Equals(GetDocumentType()))
        {
            var grossAmt = GetAmount(Doc.AMTTYPE_Gross) ?? 0m;
            var serviceAmt = 0m;

            //  Charge          DR
            fact.CreateLine(null, GetAccount(Doc.ACCTTYPE_Charge, acctSchema),
                GetC_Currency_ID(), GetAmount(Doc.AMTTYPE_Charge), null);
            //  TaxCredit       DR
            var taxes = m_taxes!;
            for (var i = 0; i < taxes.Length; i++)
            {
                FactLine? tl;
                if ((taxes[i].GetRate() ?? 0m) >= 0m)
                {
                    tl = fact.CreateLine(null, taxes[i].GetAccount(taxes[i].GetAPTaxType(), acctSchema),
                        GetC_Currency_ID(), taxes[i].GetAmount(), null);
                }
                else
                {
                    tl = fact.CreateLine(null, taxes[i].GetAccount(taxes[i].GetAPTaxType(), acctSchema),
                        GetC_Currency_ID(), null, -(taxes[i].GetAmount() ?? 0m));
                }

                if (tl != null)
                {
                    tl.SetC_Tax_ID(taxes[i].GetC_Tax_ID());
                }
            }

            //  Expense         DR
            var lines = p_lines!;
            for (var i = 0; i < lines.Length; i++)
            {
                var line = lines[i];
                var landedCost = LandedCost(acctSchema, fact, line, true);
                if (landedCost && acctSchema.IsExplicitCostAdjustment == "Y")
                {
                    fact.CreateLine(line, line.GetAccount(ACCTTYPE_P_Expense, acctSchema),
                        GetC_Currency_ID(), line.GetAmtSource(), null);
                    //
                    var fl = fact.CreateLine(line, line.GetAccount(ACCTTYPE_P_Expense, acctSchema),
                        GetC_Currency_ID(), null, line.GetAmtSource());
                    var desc = line.GetDescription();
                    if (desc == null)
                    {
                        desc = "100%";
                    }
                    else
                    {
                        desc += " 100%";
                    }

                    fl!.SetDescription(desc);
                }

                if (!landedCost)
                {
                    var expense = line.GetAccount(ACCTTYPE_P_Expense, acctSchema);
                    if (line.IsItem())
                    {
                        expense = line.GetAccount(ACCTTYPE_P_InventoryClearing, acctSchema);
                    }

                    var amt = line.GetAmtSource();
                    decimal? dAmt = null;
                    if (acctSchema.IsTradeDiscountPosted == "Y" && !line.IsItem())
                    {
                        var discount = line.GetDiscount();
                        if (discount != 0m)
                        {
                            amt += discount;
                            dAmt = discount;
                            var tradeDiscountReceived = line.GetAccount(ACCTTYPE_P_TDiscountRec, acctSchema);
                            fact.CreateLine(line, tradeDiscountReceived,
                                GetC_Currency_ID(), null, dAmt);
                        }
                    }

                    fact.CreateLine(line, expense,
                        GetC_Currency_ID(), amt, null);
                    if (!line.IsItem())
                    {
                        grossAmt -= amt;
                        serviceAmt += amt;
                    }
                }
            }

            //  Set Locations
            var fLines = fact.GetLines();
            for (var i = 0; i < fLines.Length; i++)
            {
                if (fLines[i] != null)
                {
                    fLines[i].SetLocationFromBPartner(GetC_BPartner_Location_ID(), true); //  from Loc
                    fLines[i].SetLocationFromOrg(fLines[i].GetAD_Org_ID(), false); //  to Loc
                }
            }

            //  Liability               CR
            var payablesId = GetValidCombinationId(Doc.ACCTTYPE_V_Liability, acctSchema);
            var payablesServicesId = GetValidCombinationId(Doc.ACCTTYPE_V_Liability_Services, acctSchema);
            if (m_allLinesItem || acctSchema.IsPostServices != "Y"
                || payablesId == payablesServicesId)
            {
                grossAmt = GetAmount(Doc.AMTTYPE_Gross) ?? 0m;
                serviceAmt = 0m;
            }
            else if (m_allLinesService)
            {
                serviceAmt = GetAmount(Doc.AMTTYPE_Gross) ?? 0m;
                grossAmt = 0m;
            }

            if (grossAmt != 0m)
            {
                fact.CreateLine(null, MAccount.GetValidCombination(GetCtx(), payablesId, GetTrxName()),
                    GetC_Currency_ID(), null, grossAmt);
            }

            if (serviceAmt != 0m)
            {
                fact.CreateLine(null, MAccount.GetValidCombination(GetCtx(), payablesServicesId, GetTrxName()),
                    GetC_Currency_ID(), null, serviceAmt);
            }

            //
            UpdateProductPO(acctSchema); //	Only API
            UpdateProductInfo(acctSchema.C_AcctSchema_ID); //  only API
        }
        //  APC
        else if (Doc.DOCTYPE_APCredit.Equals(GetDocumentType()))
        {
            var grossAmt = GetAmount(Doc.AMTTYPE_Gross) ?? 0m;
            var serviceAmt = 0m;
            //  Charge                  CR
            fact.CreateLine(null, GetAccount(Doc.ACCTTYPE_Charge, acctSchema),
                GetC_Currency_ID(), null, GetAmount(Doc.AMTTYPE_Charge));
            //  TaxCredit               CR
            var taxes = m_taxes!;
            for (var i = 0; i < taxes.Length; i++)
            {
                FactLine? tl;
                if ((taxes[i].GetRate() ?? 0m) >= 0m)
                {
                    tl = fact.CreateLine(null, taxes[i].GetAccount(taxes[i].GetAPTaxType(), acctSchema),
                        GetC_Currency_ID(), null, taxes[i].GetAmount());
                }
                else
                {
                    tl = fact.CreateLine(null, taxes[i].GetAccount(taxes[i].GetAPTaxType(), acctSchema),
                        GetC_Currency_ID(), -(taxes[i].GetAmount() ?? 0m), null);
                }

                if (tl != null)
                {
                    tl.SetC_Tax_ID(taxes[i].GetC_Tax_ID());
                }
            }

            //  Expense                 CR
            var lines = p_lines!;
            for (var i = 0; i < lines.Length; i++)
            {
                var line = lines[i];
                var landedCost = LandedCost(acctSchema, fact, line, false);
                if (landedCost && acctSchema.IsExplicitCostAdjustment == "Y")
                {
                    fact.CreateLine(line, line.GetAccount(ACCTTYPE_P_Expense, acctSchema),
                        GetC_Currency_ID(), null, line.GetAmtSource());
                    //
                    var fl = fact.CreateLine(line, line.GetAccount(ACCTTYPE_P_Expense, acctSchema),
                        GetC_Currency_ID(), line.GetAmtSource(), null);
                    var desc = line.GetDescription();
                    if (desc == null)
                    {
                        desc = "100%";
                    }
                    else
                    {
                        desc += " 100%";
                    }

                    fl!.SetDescription(desc);
                }

                if (!landedCost)
                {
                    var expense = line.GetAccount(ACCTTYPE_P_Expense, acctSchema);
                    if (line.IsItem())
                    {
                        expense = line.GetAccount(ACCTTYPE_P_InventoryClearing, acctSchema);
                    }

                    var amt = line.GetAmtSource();
                    decimal? dAmt = null;
                    if (acctSchema.IsTradeDiscountPosted == "Y" && !line.IsItem())
                    {
                        var discount = line.GetDiscount();
                        if (discount != 0m)
                        {
                            amt += discount;
                            dAmt = discount;
                            var tradeDiscountReceived = line.GetAccount(ACCTTYPE_P_TDiscountRec, acctSchema);
                            fact.CreateLine(line, tradeDiscountReceived,
                                GetC_Currency_ID(), dAmt, null);
                        }
                    }

                    fact.CreateLine(line, expense,
                        GetC_Currency_ID(), null, amt);
                    if (!line.IsItem())
                    {
                        grossAmt -= amt;
                        serviceAmt += amt;
                    }
                }
            }

            //  Set Locations
            var fLines = fact.GetLines();
            for (var i = 0; i < fLines.Length; i++)
            {
                if (fLines[i] != null)
                {
                    fLines[i].SetLocationFromBPartner(GetC_BPartner_Location_ID(), true); //  from Loc
                    fLines[i].SetLocationFromOrg(fLines[i].GetAD_Org_ID(), false); //  to Loc
                }
            }

            //  Liability       DR
            var payablesId = GetValidCombinationId(Doc.ACCTTYPE_V_Liability, acctSchema);
            var payablesServicesId = GetValidCombinationId(Doc.ACCTTYPE_V_Liability_Services, acctSchema);
            if (m_allLinesItem || acctSchema.IsPostServices != "Y"
                || payablesId == payablesServicesId)
            {
                grossAmt = GetAmount(Doc.AMTTYPE_Gross) ?? 0m;
                serviceAmt = 0m;
            }
            else if (m_allLinesService)
            {
                serviceAmt = GetAmount(Doc.AMTTYPE_Gross) ?? 0m;
                grossAmt = 0m;
            }

            if (grossAmt != 0m)
            {
                fact.CreateLine(null, MAccount.GetValidCombination(GetCtx(), payablesId, GetTrxName()),
                    GetC_Currency_ID(), grossAmt, null);
            }

            if (serviceAmt != 0m)
            {
                fact.CreateLine(null, MAccount.GetValidCombination(GetCtx(), payablesServicesId, GetTrxName()),
                    GetC_Currency_ID(), serviceAmt, null);
            }
        }
        else
        {
            p_Error = "DocumentType unknown: " + GetDocumentType();
            log.Log(LogLevel.Severe, p_Error!);
            fact = null!; //	Java sets the fact to null; the caller treats a null Fact as STATUS_Error
        }

        //
        facts.Add(fact);
        return facts;
    } //  createFact

    /// <summary>
    /// Create Fact Cash Based (i.e. only revenue/expense).
    /// </summary>
    /// <param name="as_">Accounting schema.</param>
    /// <param name="fact">Fact to add lines to.</param>
    /// <param name="multiplier">Source amount multiplier.</param>
    /// <returns>Accounted amount.</returns>
    public decimal CreateFactCash(MAcctSchema as_, Fact fact, decimal? multiplier)
    {
        var creditMemo = Doc.DOCTYPE_ARCredit.Equals(GetDocumentType())
                         || Doc.DOCTYPE_APCredit.Equals(GetDocumentType());
        var payables = Doc.DOCTYPE_APInvoice.Equals(GetDocumentType())
                       || Doc.DOCTYPE_APCredit.Equals(GetDocumentType());
        var acctAmt = 0m;
        //	Revenue/Cost
        var lines = p_lines!;
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            var landedCost = false;
            if (payables)
            {
                landedCost = LandedCost(as_, fact, line, false);
            }

            if (landedCost && as_.IsExplicitCostAdjustment == "Y")
            {
                fact.CreateLine(line, line.GetAccount(ACCTTYPE_P_Expense, as_),
                    GetC_Currency_ID(), null, line.GetAmtSource());
                //
                var fl = fact.CreateLine(line, line.GetAccount(ACCTTYPE_P_Expense, as_),
                    GetC_Currency_ID(), line.GetAmtSource(), null);
                var desc = line.GetDescription();
                if (desc == null)
                {
                    desc = "100%";
                }
                else
                {
                    desc += " 100%";
                }

                fl!.SetDescription(desc);
            }

            if (!landedCost)
            {
                var acct = line.GetAccount(
                    payables ? ACCTTYPE_P_Expense : ACCTTYPE_P_Revenue, as_);
                if (payables)
                {
                    //	if Fixed Asset
                    if (line.IsItem())
                    {
                        acct = line.GetAccount(ACCTTYPE_P_InventoryClearing, as_);
                    }
                }

                decimal? amt = line.GetAmtSource() * (multiplier ?? 0m);
                decimal? amt2 = null;
                if (creditMemo)
                {
                    amt2 = amt;
                    amt = null;
                }

                FactLine? fl;
                if (payables) //	Vendor = DR
                {
                    fl = fact.CreateLine(line, acct,
                        GetC_Currency_ID(), amt, amt2);
                }
                else //	Customer = CR
                {
                    fl = fact.CreateLine(line, acct,
                        GetC_Currency_ID(), amt2, amt);
                }

                if (fl != null)
                {
                    acctAmt += fl.GetAcctBalance();
                }
            }
        }

        //  Tax
        var taxes = m_taxes!;
        for (var i = 0; i < taxes.Length; i++)
        {
            var amt = taxes[i].GetAmount();
            decimal? amt2 = null;
            if (creditMemo)
            {
                amt2 = amt;
                amt = null;
            }

            FactLine? tl;
            if (payables)
            {
                tl = fact.CreateLine(null, taxes[i].GetAccount(taxes[i].GetAPTaxType(), as_),
                    GetC_Currency_ID(), amt, amt2);
            }
            else
            {
                tl = fact.CreateLine(null, taxes[i].GetAccount(DocTax.ACCTTYPE_TaxDue, as_),
                    GetC_Currency_ID(), amt2, amt);
            }

            if (tl != null)
            {
                tl.SetC_Tax_ID(taxes[i].GetC_Tax_ID());
            }
        }

        //  Set Locations
        var fLines = fact.GetLines();
        for (var i = 0; i < fLines.Length; i++)
        {
            if (fLines[i] != null)
            {
                if (payables)
                {
                    fLines[i].SetLocationFromBPartner(GetC_BPartner_Location_ID(), true); //  from Loc
                    fLines[i].SetLocationFromOrg(fLines[i].GetAD_Org_ID(), false); //  to Loc
                }
                else
                {
                    fLines[i].SetLocationFromOrg(fLines[i].GetAD_Org_ID(), true); //  from Loc
                    fLines[i].SetLocationFromBPartner(GetC_BPartner_Location_ID(), false); //  to Loc
                }
            }
        }

        return acctAmt;
    } //	createFactCash

    /// <summary>
    /// Create Landed Cost accounting &amp; Cost lines.
    /// </summary>
    /// <param name="as_">Accounting schema.</param>
    /// <param name="fact">Fact.</param>
    /// <param name="line">Document line.</param>
    /// <param name="isDebit">DR entry (normal api).</param>
    /// <returns>True if landed costs were created.</returns>
    private bool LandedCost(MAcctSchema as_, Fact fact, DocLine line, bool isDebit)
    {
        var invoiceLineId = line.Get_ID();
        var landedCostAllocations = GetLandedCostAllocations(invoiceLineId);
        if (landedCostAllocations.Length == 0)
        {
            return false;
        }

        var totalBase = 0m;
        foreach (var allocation in landedCostAllocations)
        {
            totalBase += allocation.Base ?? 0m;
        }

        //	Create New
        var invoiceLine = new MInvoiceLine(GetCtx(), invoiceLineId, GetTrxName());
        foreach (var allocation in landedCostAllocations)
        {
            var baseAmount = allocation.Base ?? 0m;
            if (baseAmount == 0m) // only cost allocation with base > 0
            {
                continue;
            }

            var percent = Math.Round(baseAmount / totalBase,
                DecimalScale(baseAmount), MidpointRounding.AwayFromZero);
            var desc = invoiceLine.Description;
            if (desc == null)
            {
                desc = percent + "%";
            }
            else
            {
                desc += " - " + percent + "%";
            }

            if (line.GetDescription() != null)
            {
                desc += " - " + line.GetDescription();
            }

            //	Accounting
            var debitAmount = 0m;
            var creditAmount = 0m;
            FactLine? factLine = null;
            var costType = MCostType.Get(as_, allocation.M_Product_ID, allocation.AD_Org_ID);
            if (MCostType.COSTINGMETHOD_AverageInvoice.Equals(costType.CostingMethod))
            {
                //Cost to inventory asset
                var assetAmount = MCostDetail.GetByDocLineLandedCost(
                    allocation,
                    as_.C_AcctSchema_ID,
                    costType.GetID()) ?? 0m;
                if (assetAmount != 0m)
                {
                    if (isDebit)
                    {
                        debitAmount = assetAmount;
                    }
                    else
                    {
                        creditAmount = -assetAmount;
                    }

                    factLine = fact.CreateLine(line, GetProductAccount(allocation.M_Product_ID, ACCTTYPE_P_Asset, as_),
                        as_.C_Currency_ID, debitAmount, creditAmount);
                    var assetLine = factLine!;
                    assetLine.SetDescription(desc + " " + MCostElement.Get(GetCtx(), allocation.M_CostElement_ID).Name);
                    assetLine.SetM_Product_ID(allocation.M_Product_ID);
                }

                //cost to Cost Adjustment
                var costAllocation = GetLandedCostPriceActual(allocation, invoiceLine.getParent())
                                     * (allocation.Qty ?? 0m);
                var costAdjustment = costAllocation - assetAmount;
                SetIsMultiCurrency(invoiceLine.getParent().C_Currency_ID != as_.C_Currency_ID);
                if (costAdjustment != 0m)
                {
                    if (isDebit)
                    {
                        debitAmount = costAdjustment ?? 0m;
                    }
                    else
                    {
                        creditAmount = costAdjustment ?? 0m;
                    }

                    factLine = fact.CreateLine(line,
                        GetProductAccount(allocation.M_Product_ID, ACCTTYPE_P_CostAdjustment, as_),
                        GetC_Currency_ID(), debitAmount, creditAmount);
                }
            }
            else
            {
                factLine = fact.CreateLine(line,
                    GetProductAccount(allocation.M_Product_ID, ACCTTYPE_P_CostAdjustment, as_),
                    GetC_Currency_ID(), debitAmount, creditAmount);
            }

            //	Java NPEs when no line was created (asset amount and cost adjustment both 0);
            //	the null-forgiving operator keeps that behaviour.
            var createdLine = factLine!;
            createdLine.SetDescription(desc + " " + MCostElement.Get(GetCtx(), allocation.M_CostElement_ID).Name);
            createdLine.SetM_Product_ID(allocation.M_Product_ID);
        }

        log.Config("Created #" + landedCostAllocations.Length);
        return true;
    } //	landedCosts

    /// <summary>
    /// Reads <c>MLandedCostAllocation.getOfInvoiceLine</c> through the generated persistent object.
    /// </summary>
    /// <param name="invoiceLineId">Invoice line.</param>
    /// <returns>Landed cost allocations.</returns>
    private X_C_LandedCostAllocation[] GetLandedCostAllocations(int invoiceLineId)
    {
        const string whereClause = "C_InvoiceLine_ID=?";
        return [.. new Query(GetCtx(), X_C_LandedCostAllocation.Table_Name, whereClause, GetTrxName())
            .SetParameters(invoiceLineId)
            .List<X_C_LandedCostAllocation>()];
    }

    /// <summary>
    /// Reproduces <c>MLandedCostAllocation.getPriceActual()</c> (the class is not ported).
    /// </summary>
    /// <param name="allocation">Landed cost allocation.</param>
    /// <param name="invoice">Parent invoice of the allocation's invoice line.</param>
    /// <returns>Price actual.</returns>
    private decimal? GetLandedCostPriceActual(X_C_LandedCostAllocation allocation, MInvoice invoice)
    {
        var amount = MConversionRate.ConvertBase(GetCtx()
            , allocation.Amt
            , invoice.C_Currency_ID
            , invoice.DateAcct
            , invoice.C_ConversionType_ID
            , adClientId: GetAD_Client_ID()
            , adOrgId: allocation.AD_Org_ID);
        var precision = MPriceList.GetPricePrecision(GetCtx(), invoice.M_PriceList_ID);
        var priceActual = Math.Round((amount ?? 0m) / (allocation.Qty ?? 0m), precision,
            MidpointRounding.AwayFromZero);
        if (MDocType.DOCBASETYPE_APCreditMemo.Equals(MDocType.Get(GetCtx(), invoice.C_DocType_ID).DocBaseType))
        {
            return -priceActual;
        }

        return priceActual;
    }

    /// <summary>
    /// <c>ProductCost.getAccount(acctType, acctSchema)</c> (ProductCost is not ported).
    /// </summary>
    /// <param name="mProductId">Product.</param>
    /// <param name="acctType">Account type (1..23).</param>
    /// <param name="acctSchema">Accounting schema.</param>
    /// <returns>Requested product account.</returns>
    private MAccount? GetProductAccount(int mProductId, int acctType, MAcctSchema acctSchema)
    {
        if (acctType is < 1 or > 23)
        {
            return null;
        }

        //  No Product - get Default from Product Category
        if (mProductId == 0)
        {
            return GetProductAccountDefault(acctType, acctSchema);
        }

        const string sql = "SELECT P_Revenue_Acct, P_Expense_Acct, P_Asset_Acct, P_Cogs_Acct, "
                           + "P_PurchasePriceVariance_Acct, P_InvoicePriceVariance_Acct, "
                           + "P_TradeDiscountRec_Acct, P_TradeDiscountGrant_Acct,"
                           + "P_CostAdjustment_Acct, P_InventoryClearing_Acct,"
                           + "P_WIP_Acct,P_MethodChangeVariance_Acct,P_UsageVariance_Acct,"
                           + "P_RateVariance_Acct,P_MixVariance_Acct,P_FloorStock_Acct,"
                           + "P_CostOfProduction_Acct,P_Labor_Acct,P_Burden_Acct,P_OutsideProcessing_Acct,"
                           + "P_Overhead_Acct,P_Scrap_Acct,P_AverageCostVariance_Acct "
                           + "FROM M_Product_Acct "
                           + "WHERE M_Product_ID=? AND C_AcctSchema_ID=?";
        //
        var validCombinationId = 0;
        try
        {
            using var statement = DB.PrepareStatement(sql,
                [mProductId, acctSchema.C_AcctSchema_ID], GetTrxName());
            using var reader = statement.ExecuteReader();
            if (reader.Read())
            {
                validCombinationId = reader.GetInt32(acctType - 1); //	JDBC ordinals are 1-based
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }

        if (validCombinationId == 0)
        {
            return null;
        }

        return MAccount.GetValidCombination(GetCtx(), validCombinationId, GetTrxName());
    } //  getAccount

    /// <summary>
    /// <c>ProductCost.getAccountDefault(acctType, acctSchema)</c> (ProductCost is not ported).
    /// </summary>
    /// <param name="acctType">Account type (1..23).</param>
    /// <param name="acctSchema">Accounting schema.</param>
    /// <returns>Requested product category account.</returns>
    private MAccount? GetProductAccountDefault(int acctType, MAcctSchema acctSchema)
    {
        if (acctType is < 1 or > 23)
        {
            return null;
        }

        const string sql = "SELECT P_Revenue_Acct, P_Expense_Acct, P_Asset_Acct, P_Cogs_Acct, "
                           + "P_PurchasePriceVariance_Acct, P_InvoicePriceVariance_Acct, "
                           + "P_TradeDiscountRec_Acct, P_TradeDiscountGrant_Acct, "
                           + "P_CostAdjustment_Acct, P_InventoryClearing_Acct, "
                           + "P_WIP_Acct,P_MethodChangeVariance_Acct,P_UsageVariance_Acct,"
                           + "P_RateVariance_Acct,P_MixVariance_Acct,P_FloorStock_Acct,"
                           + "P_CostOfProduction_Acct,P_Labor_Acct,P_Burden_Acct,P_OutsideProcessing_Acct,"
                           + "P_Overhead_Acct,P_Scrap_Acct,P_AverageCostVariance_Acct "
                           + "FROM M_Product_Category pc, M_Product_Category_Acct pca "
                           + "WHERE pc.M_Product_Category_ID=pca.M_Product_Category_ID"
                           + " AND pca.C_AcctSchema_ID=? "
                           + "ORDER BY pc.IsDefault DESC, pc.Created";
        //
        var validCombinationId = 0;
        try
        {
            using var statement = DB.PrepareStatement(sql,
                [acctSchema.C_AcctSchema_ID], GetTrxName());
            using var reader = statement.ExecuteReader();
            if (reader.Read())
            {
                validCombinationId = reader.GetInt32(acctType - 1); //	JDBC ordinals are 1-based
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }

        if (validCombinationId == 0)
        {
            return null;
        }

        return MAccount.GetValidCombination(GetCtx(), validCombinationId, GetTrxName());
    } //  getAccountDefault

    /// <summary>
    /// CLR scale of a <see cref="decimal"/>, the equivalent of <c>BigDecimal.scale()</c>.
    /// </summary>
    /// <param name="value">Value.</param>
    /// <returns>Scale.</returns>
    private static int DecimalScale(decimal value) => (decimal.GetBits(value)[3] >> 16) & 0xFF;

    /// <summary>
    /// Update ProductPO PriceLastInv.
    /// </summary>
    /// <param name="as_">Accounting schema.</param>
    private void UpdateProductPO(MAcctSchema as_)
    {
        var ci = MClientInfo.Get(GetCtx(), as_.AD_Client_ID, GetTrxName());
        if (ci.Get_ValueAsInt(ci.GetColumnIndex("C_AcctSchema1_ID")) != as_.C_AcctSchema_ID)
        {
            return;
        }

        var sql = new StringBuilder(
            "UPDATE M_Product_PO po "
            + "SET PriceLastInv = "
            //	select
            + "(SELECT currencyConvert(il.PriceActual,i.C_Currency_ID,po.C_Currency_ID,i.DateInvoiced,i.C_ConversionType_ID,i.AD_Client_ID,i.AD_Org_ID) "
            + "FROM C_Invoice i, C_InvoiceLine il "
            + "WHERE i.C_Invoice_ID=il.C_Invoice_ID"
            + " AND po.M_Product_ID=il.M_Product_ID AND po.C_BPartner_ID=i.C_BPartner_ID");
        //jz + " AND ROWNUM=1 AND i.C_Invoice_ID=").append(get_ID()).append(") ")
        if (DB.IsOracle()) //jz
        {
            sql.Append(" AND ROWNUM=1 ");
        }
        else
        {
            sql.Append(" AND il.C_InvoiceLine_ID = (SELECT MIN(il1.C_InvoiceLine_ID) "
                       + "FROM C_Invoice i1, C_InvoiceLine il1 "
                       + "WHERE i1.C_Invoice_ID=il1.C_Invoice_ID"
                       + " AND po.M_Product_ID=il1.M_Product_ID AND po.C_BPartner_ID=i1.C_BPartner_ID")
                .Append("  AND i1.C_Invoice_ID=").Append(Get_ID()).Append(") ");
        }

        sql.Append("  AND i.C_Invoice_ID=").Append(Get_ID()).Append(") ")
            //	update
            .Append("WHERE EXISTS (SELECT * "
                    + "FROM C_Invoice i, C_InvoiceLine il "
                    + "WHERE i.C_Invoice_ID=il.C_Invoice_ID"
                    + " AND po.M_Product_ID=il.M_Product_ID AND po.C_BPartner_ID=i.C_BPartner_ID"
                    + " AND i.C_Invoice_ID=").Append(Get_ID()).Append(")");
        var no = DB.ExecuteUpdate(sql.ToString(), parameters: null, GetTrxName());
        log.Fine("Updated=" + no);
    } //	updateProductPO

    /// <summary>
    /// Update Product Info (old).
    /// - Costing (PriceLastInv)
    /// - PO (PriceLastInv)
    /// </summary>
    /// <param name="cAcctSchemaId">Accounting schema.</param>
    private void UpdateProductInfo(int cAcctSchemaId)
    {
        log.Fine("C_Invoice_ID=" + Get_ID());

        /** @todo Last.. would need to compare document/last updated date
         *  would need to maintain LastPriceUpdateDate on _PO and _Costing */

        //  update Product Costing
        //  requires existence of currency conversion !!
        //  if there are multiple lines of the same product last price uses first
        //	-> TotalInvAmt is sometimes NULL !! -> error
        // the next command is equivalent and works in postgresql and oracle
        var sql = new StringBuilder(
            "UPDATE M_Product_Costing pc "
            + "SET (PriceLastInv, TotalInvAmt,TotalInvQty) = "
            //	select
            + "(SELECT currencyConvert(il.PriceActual,i.C_Currency_ID,a.C_Currency_ID,i.DateInvoiced,i.C_ConversionType_ID,i.AD_Client_ID,i.AD_Org_ID),"
            + " currencyConvert(il.LineNetAmt,i.C_Currency_ID,a.C_Currency_ID,i.DateInvoiced,i.C_ConversionType_ID,i.AD_Client_ID,i.AD_Org_ID),il.QtyInvoiced "
            + "FROM C_Invoice i, C_InvoiceLine il, C_AcctSchema a "
            + "WHERE i.C_Invoice_ID=il.C_Invoice_ID"
            + " AND il.c_invoiceline_id = (SELECT MIN(C_InvoiceLine_ID) FROM C_InvoiceLine il2"
            + " WHERE  il2.M_PRODUCT_ID=il.M_PRODUCT_ID AND C_Invoice_ID=");
        sql.Append(Get_ID()).Append(")")
            .Append(" AND pc.M_Product_ID=il.M_Product_ID AND pc.C_AcctSchema_ID=a.C_AcctSchema_ID")
            .Append(" AND pc.C_AcctSchema_ID=").Append(cAcctSchemaId)
            .Append(" AND i.C_Invoice_ID=")
            .Append(Get_ID()).Append(") ")
            //	update
            .Append("WHERE EXISTS (SELECT * "
                    + "FROM C_Invoice i, C_InvoiceLine il, C_AcctSchema a "
                    + "WHERE i.C_Invoice_ID=il.C_Invoice_ID"
                    + " AND pc.M_Product_ID=il.M_Product_ID AND pc.C_AcctSchema_ID=a.C_AcctSchema_ID"
                    + " AND pc.C_AcctSchema_ID=").Append(cAcctSchemaId)
            .Append(" AND i.C_Invoice_ID=")
            .Append(Get_ID()).Append(")");
        var no = DB.ExecuteUpdate(sql.ToString(), parameters: null, GetTrxName());
        log.Fine("M_Product_Costing - Updated=" + no);
    } //  updateProductInfo
} //  Doc_Invoice
