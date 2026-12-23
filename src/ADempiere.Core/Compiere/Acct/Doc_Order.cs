using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Acct.Core;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Acct;

/// <summary>
/// Post Order Documents.
/// <para>Table: C_Order (259); Document Types: SOO, POO.</para>
/// Port of <c>org.compiere.acct.Doc_Order</c> (<c>Doc_Order.java</c>, 734 lines).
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
/// <c>java.math.BigDecimal</c> -&gt; <see cref="decimal"/>?; <c>java.sql.Timestamp</c> -&gt; <see cref="DateTime"/>?;
/// <c>Env.ZERO</c> -&gt; <c>0m</c>.</description></item>
/// <item><description><c>java.util.ArrayList&lt;DocLine&gt;</c> -&gt; <see cref="List{T}"/> (collection expressions fill
/// the arrays); <c>java.util.HashMap&lt;Integer,BigDecimal&gt;</c> -&gt;
/// <see cref="Dictionary{TKey,TValue}"/> of <see cref="int"/>/<see cref="decimal"/>?.
/// <c>BigDecimal.signum() == 0</c> is written <c>value == 0m</c> and <c>compareTo(...) != 0</c> as
/// <c>!=</c>.</description></item>
/// <item><description>Flag columns are <c>"Y"</c>/<c>"N"</c> strings, so Java's <c>isTaxIncluded()</c> becomes
/// <c>IsTaxIncluded == "Y"</c> on the generated properties, including the parent order read through
/// <c>MOrderLine.getParent()</c>; <c>MTax.isZeroTax()</c> -&gt; <see cref="MTax.IsZeroTax"/>.</description></item>
/// <item><description><c>ProductCost.ACCTTYPE_P_*</c>: <c>ProductCost</c> is not ported, so the two account-type
/// numbers used here are declared as documented local constants with the Java values
/// (<c>ACCTTYPE_P_Revenue = 1</c>, <c>ACCTTYPE_P_Expense = 2</c>) and passed to <c>DocLine.GetAccount(int,
/// MAcctSchema)</c>, exactly the contract Java's <c>DocLine.getAccount</c> delegates to <c>ProductCost</c>.</description></item>
/// <item><description><c>MRequisitionLine</c> is not ported: <see cref="LoadRequisitions"/> keeps the Java SQL and
/// materializes the generated <see cref="X_M_RequisitionLine"/> persistent object from the reader, then hands it to
/// <c>DocLine</c> (which reads the line columns generically) - no invented model class.</description></item>
/// <item><description><c>document.p_Error = ...</c> in the static commitment helpers writes through
/// <c>document.SetError(string)</c> because a <c>protected</c> field of the base <see cref="Doc"/> is not accessible
/// through a base-typed parameter in C# (Java has package access); the base port already exposes
/// <c>GetError()</c>/<c>SetError(string)</c>.</description></item>
/// <item><description><c>GetCommitmentRelease</c>/<c>GetCommitmentSalesRelease</c> are <c>internal static</c> (Java
/// <c>protected static</c>, callable from the same package): the sibling ports <c>Doc_AllocationHdr</c>,
/// <c>Doc_MatchInv</c> and <c>Doc_InOut</c> call them, which C# <c>protected</c> would not allow.</description></item>
/// <item><description><c>DocTax</c> is staged in <c>Compiere.Model</c> (not <c>Compiere.Acct</c>), which is why the file
/// imports <c>Compiere.Model</c>; the document classes are in <c>Compiere.Model.Documents</c>.</description></item>
/// <item><description><c>I_C_OrderLine.Table_Name</c> -&gt; the generated interface constant of the same name;
/// <c>Query.list()</c> -&gt; <c>Query.List&lt;T&gt;()</c>.</description></item>
/// </list>
/// <para>Base members relied on (<c>Compiere.Acct.Doc</c>; verified against the <c>Doc.cs</c>/<c>Doc.PartB.cs</c> on disk):</para>
/// <list type="bullet">
/// <item><description><c>protected Doc(MAcctSchema[] ass, Type clazz, DbDataReader rs, string? defaultDocumentType,
/// string? trxName)</c>.</description></item>
/// <item><description><c>protected abstract string? LoadDocumentDetails()</c>;
/// <c>public abstract decimal GetBalance()</c>;
/// <c>public abstract List&lt;Fact&gt;? CreateFacts(MAcctSchema as_)</c>.</description></item>
/// <item><description><c>GetPO()</c>, <c>GetCtx()</c>, <c>GetTrxName()</c>, <c>Get_ID()</c>,
/// <c>GetDocumentType()</c>, <c>GetC_Currency_ID()</c>, <c>SetC_Currency_ID(int)</c>, <c>GetAmount(int)</c>,
/// <c>SetAmount(int, decimal?)</c>, <c>SetDateDoc(DateTime?)</c>, <c>SetIsTaxIncluded(bool)</c>,
/// <c>IsTaxIncluded()</c>, <c>GetAccount(int, MAcctSchema)</c>, <c>GetError()</c>, <c>SetError(string?)</c>,
/// <c>ToString()</c>.</description></item>
/// <item><description><c>protected DocLine[]? p_lines</c>; <c>protected string? p_Error</c>;
/// <c>protected CLogger log</c>; <c>protected static CLogger s_log</c>.</description></item>
/// <item><description>Constants <c>AMTTYPE_Gross</c>, <c>AMTTYPE_Net</c>, <c>AMTTYPE_Charge</c>,
/// <c>DOCTYPE_POrder</c>, <c>DOCTYPE_SOrder</c>, <c>ACCTTYPE_CommitmentOffset</c>,
/// <c>ACCTTYPE_CommitmentOffsetSales</c> (Java names kept).</description></item>
/// </list>
/// <para>Peer members relied on:</para>
/// <list type="bullet">
/// <item><description><c>DocLine(PO po, Doc doc)</c>; <c>GetC_Tax_ID()</c>, <c>GetC_Currency_ID()</c>,
/// <c>GetAmtSource()</c>, <c>GetAccount(int, MAcctSchema)</c>, <c>SetQty(decimal?, bool)</c>,
/// <c>SetAmount(decimal?)</c>, <c>SetAmount(decimal?, decimal?, decimal?)</c>.</description></item>
/// <item><description><c>DocTax(int cTaxId, string? name, decimal? rate, decimal? taxBaseAmt, decimal? amount,
/// bool salesTax)</c>; <c>GetC_Tax_ID()</c>, <c>GetAmount()</c>, <c>AddIncludedTax(decimal)</c>.</description></item>
/// <item><description><c>Fact(Doc doc, MAcctSchema acctSchema, string postingType)</c>; <c>POST_Commitment</c>,
/// <c>POST_Reservation</c>; <c>FactLine? CreateLine(DocLine? docLine, MAccount? account, int cCurrencyId,
/// decimal? debitAmt, decimal? creditAmt)</c>.</description></item>
/// </list>
/// </remarks>
public class Doc_Order : Doc
{
    /// <summary>Local mirror of <c>ProductCost.ACCTTYPE_P_Revenue</c> (ProductCost is not ported).</summary>
    private const int ACCTTYPE_P_Revenue = 1;

    /// <summary>Local mirror of <c>ProductCost.ACCTTYPE_P_Expense</c> (ProductCost is not ported).</summary>
    private const int ACCTTYPE_P_Expense = 2;

    /// <summary>Creates the posting document for a C_Order record.</summary>
    /// <param name="ass">Accounting schemata.</param>
    /// <param name="rs">Reader positioned on the C_Order row.</param>
    /// <param name="trxName">Transaction.</param>
    public Doc_Order(MAcctSchema[] ass, DbDataReader rs, string? trxName)
        : base(ass, typeof(MOrder), rs, null, trxName)
    {
    }

    /// <summary>Contained Optional Tax Lines.</summary>
    private DocTax[]? m_taxes;

    /// <summary>Requisitions.</summary>
    private DocLine[]? m_requisitions;

    /// <summary>Order Currency Precision.</summary>
    private int m_precision = -1;

    /// <inheritdoc />
    protected override string? LoadDocumentDetails()
    {
        var order = (MOrder)GetPO();
        SetDateDoc(order.DateOrdered);
        SetIsTaxIncluded(order.IsTaxIncluded == "Y");
        //	Amounts
        SetAmount(AMTTYPE_Gross, order.GrandTotal);
        SetAmount(AMTTYPE_Net, order.TotalLines);
        SetAmount(AMTTYPE_Charge, order.ChargeAmt);

        //	Contained Objects
        m_taxes = LoadTaxes();
        p_lines = LoadLines(order);
        //	log.Fine( "Lines=" + p_lines.Length + ", Taxes=" + m_taxes.Length);
        return null;
    } //	loadDocumentDetails

    /// <summary>
    /// Load Invoice Line.
    /// </summary>
    /// <param name="order">Order.</param>
    /// <returns>DocLine Array.</returns>
    private DocLine[] LoadLines(MOrder order)
    {
        var list = new List<DocLine>();
        var lines = order.getLines();
        foreach (var line in lines)
        {
            var docLine = new DocLine(line, this);
            var qty = line.QtyOrdered;
            docLine.SetQty(qty, order.isSOTrx());
            //
            decimal? priceCost = null;
            if (Doc.DOCTYPE_POrder.Equals(GetDocumentType())) //	PO
            {
                priceCost = line.PriceCost;
            }

            decimal? lineNetAmt;
            if (priceCost is not null && priceCost != 0m)
            {
                lineNetAmt = (qty ?? 0m) * priceCost;
            }
            else
            {
                lineNetAmt = line.LineNetAmt;
            }

            docLine.SetAmount(lineNetAmt); //	DR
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

            docLine.SetAmount(lineNetAmt, priceList, qty);
            list.Add(docLine);
        }

        //	Return Array
        return [.. list];
    } //	loadLines

    /// <summary>
    /// Load Requisitions.
    /// </summary>
    /// <returns>Requisition lines of Order.</returns>
    private DocLine[] LoadRequisitions()
    {
        var order = (MOrder)GetPO();
        var oLines = order.getLines();
        var qtys = new Dictionary<int, decimal?>();
        foreach (var line in oLines)
        {
            qtys[line.C_OrderLine_ID] = line.QtyOrdered;
        }

        //
        var list = new List<DocLine>();
        const string sql = "SELECT * FROM M_RequisitionLine rl "
                           + "WHERE EXISTS (SELECT * FROM C_Order o "
                           + " INNER JOIN C_OrderLine ol ON (o.C_Order_ID=ol.C_Order_ID) "
                           + "WHERE ol.C_OrderLine_ID=rl.C_OrderLine_ID"
                           + " AND o.C_Order_ID=?) "
                           + "ORDER BY rl.C_OrderLine_ID";
        try
        {
            using var statement = DB.PrepareStatement(sql, [order.C_Order_ID], null);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                var line = new X_M_RequisitionLine(GetCtx(), reader, null);
                var docLine = new DocLine(line, this);
                //	Quantity - not more then OrderLine
                //	Issue: Split of Requisition to multiple POs & different price
                var key = line.C_OrderLine_ID;
                qtys.TryGetValue(key, out var maxQty);
                var qty = Math.Max(line.Qty ?? 0m, maxQty ?? 0m);
                if (qty == 0m) //	Qty.signum() == 0
                {
                    continue;
                }

                docLine.SetQty(qty, false);
                qtys[key] = (maxQty ?? 0m) - qty;
                //
                var priceActual = line.PriceActual;
                var lineNetAmt = line.LineNetAmt;
                if ((line.Qty ?? 0m) != qty) //	line.getQty().compareTo(Qty) != 0
                {
                    lineNetAmt = (priceActual ?? 0m) * qty;
                }

                docLine.SetAmount(lineNetAmt); // DR
                list.Add(docLine);
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }

        // Return Array
        return [.. list];
    } // loadRequisitions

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
    /// Load Invoice Taxes.
    /// </summary>
    /// <returns>DocTax Array.</returns>
    private DocTax[]? LoadTaxes()
    {
        var list = new List<DocTax>();
        const string sql = "SELECT it.C_Tax_ID, t.Name, t.Rate, it.TaxBaseAmt, it.TaxAmt, t.IsSalesTax "
                           + "FROM C_Tax t, C_OrderTax it "
                           + "WHERE t.C_Tax_ID=it.C_Tax_ID AND it.C_Order_ID=?";
        try
        {
            using var statement = DB.PrepareStatement(sql, [Get_ID()], GetTrxName());
            //
            using var reader = statement.ExecuteReader();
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
                list.Add(taxLine);
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }

        //	Return Array
        return [.. list];
    } //	loadTaxes

    /// <summary>
    /// Get Source Currency Balance - subtracts line and tax amounts from total - no rounding.
    /// </summary>
    /// <returns>Positive amount, if total invoice is bigger than lines.</returns>
    public override decimal GetBalance()
    {
        var retValue = 0m; //	Env.ZERO
        var sb = new StringBuilder(" [");
        //  Total
        retValue += GetAmount(AMTTYPE_Gross) ?? 0m;
        sb.Append(GetAmount(AMTTYPE_Gross));
        //  - Header Charge
        retValue -= GetAmount(AMTTYPE_Charge) ?? 0m;
        sb.Append("-").Append(GetAmount(AMTTYPE_Charge));
        //  - Tax
        if (m_taxes != null)
        {
            foreach (var tax in m_taxes)
            {
                retValue -= tax.GetAmount() ?? 0m;
                sb.Append("-").Append(tax.GetAmount());
            }
        }

        //  - Lines
        if (p_lines != null)
        {
            foreach (var line in p_lines)
            {
                retValue -= line.GetAmtSource();
                sb.Append("-").Append(line.GetAmtSource());
            }

            sb.Append("]");
        }

        //
        if (retValue != 0m //	Sum of Cost(vs. Price) in lines may not add up
            && Doc.DOCTYPE_POrder.Equals(GetDocumentType())) //	PO
        {
            log.Fine(ToString() + " Balance=" + retValue + sb + " (ignored)");
            retValue = 0m;
        }
        else
        {
            log.Fine(ToString() + " Balance=" + retValue + sb);
        }

        return retValue;
    } //  getBalance

    /// <summary>
    /// Create Facts (the accounting logic) for SOO, POO.
    /// <code>
    ///  Reservation (release)
    /// 		Expense			DR
    /// 		Offset					CR
    ///  Commitment
    ///  (to be released by Invoice Matching)
    /// 		Expense					CR
    /// 		Offset			DR
    /// </code>
    /// </summary>
    /// <param name="as_">Accounting schema.</param>
    /// <returns>Fact.</returns>
    public override List<Fact>? CreateFacts(MAcctSchema as_)
    {
        var facts = new List<Fact>();
        //  Purchase Order
        if (Doc.DOCTYPE_POrder.Equals(GetDocumentType()))
        {
            UpdateProductPO(as_);
            UpdateProductInfo(as_.C_AcctSchema_ID);
            //  Commitment
            if (as_.IsCreatePOCommitment())
            {
                var fact = new Fact(this, as_, Fact.POST_Commitment);
                var total = 0m;
                var lines = p_lines!;
                foreach (var line in lines)
                {
                    decimal? cost = line.GetAmtSource();
                    total += cost ?? 0m;

                    //	Account
                    var expense = line.GetAccount(ACCTTYPE_P_Expense, as_);
                    fact.CreateLine(line, expense, GetC_Currency_ID(), cost, null);
                }

                //	Offset
                var offset = GetAccount(ACCTTYPE_CommitmentOffset, as_);
                if (offset == null)
                {
                    p_Error = "@NotFound@ @CommitmentOffset_Acct@";
                    log.Log(LogLevel.Severe, p_Error!);
                    return null;
                }

                fact.CreateLine(null, offset, GetC_Currency_ID(), null, total);
                //
                facts.Add(fact);
            }

            //  Reverse Reservation
            if (as_.IsCreateReservation())
            {
                var fact = new Fact(this, as_, Fact.POST_Reservation);
                var total = 0m;
                if (m_requisitions == null)
                {
                    m_requisitions = LoadRequisitions();
                }

                var requisitions = m_requisitions!;
                foreach (var line in requisitions)
                {
                    decimal? cost = line.GetAmtSource();
                    total += cost ?? 0m;

                    //	Account
                    var expense = line.GetAccount(ACCTTYPE_P_Expense, as_);
                    fact.CreateLine(line, expense, GetC_Currency_ID(), null, cost);
                }

                //	Offset
                if (requisitions.Length > 0)
                {
                    var offset = GetAccount(ACCTTYPE_CommitmentOffset, as_);
                    if (offset == null)
                    {
                        p_Error = "@NotFound@ @CommitmentOffset_Acct@";
                        log.Log(LogLevel.Severe, p_Error!);
                        return null;
                    }

                    fact.CreateLine(null, offset,
                        GetC_Currency_ID(), total, null);
                }

                //
                facts.Add(fact);
            } //	reservations
        }
        //	SO
        else if (Doc.DOCTYPE_SOrder.Equals(GetDocumentType()))
        {
            //  Commitment
            if (as_.IsCreateSOCommitment())
            {
                var fact = new Fact(this, as_, Fact.POST_Commitment);
                var total = 0m;
                var lines = p_lines!;
                foreach (var line in lines)
                {
                    decimal? cost = line.GetAmtSource();
                    total += cost ?? 0m;

                    //	Account
                    var revenue = line.GetAccount(ACCTTYPE_P_Revenue, as_);
                    fact.CreateLine(line, revenue, GetC_Currency_ID(), null, cost);
                }

                //	Offset
                var offset = GetAccount(ACCTTYPE_CommitmentOffsetSales, as_);
                if (offset == null)
                {
                    p_Error = "@NotFound@ @CommitmentOffsetSales_Acct@";
                    log.Log(LogLevel.Severe, p_Error!);
                    return null;
                }

                fact.CreateLine(null, offset,
                    GetC_Currency_ID(), total, null);
                //
                facts.Add(fact);
            }
        }

        return facts;
    } //	createFact

    /// <summary>
    /// Update ProductPO PriceLastPO.
    /// </summary>
    /// <param name="as_">Accounting schema.</param>
    private void UpdateProductPO(MAcctSchema as_)
    {
        var ci = MClientInfo.Get(GetCtx(), as_.AD_Client_ID);
        if (ci.Get_ValueAsInt(ci.GetColumnIndex("C_AcctSchema1_ID")) != as_.C_AcctSchema_ID)
        {
            return;
        }

        var sql = new StringBuilder(
            "UPDATE M_Product_PO po "
            + "SET PriceLastPO = (SELECT currencyConvert(ol.PriceActual,ol.C_Currency_ID,po.C_Currency_ID,o.DateOrdered,o.C_ConversionType_ID,o.AD_Client_ID,o.AD_Org_ID) "
            + "FROM C_Order o, C_OrderLine ol "
            + "WHERE o.C_Order_ID=ol.C_Order_ID"
            + " AND po.M_Product_ID=ol.M_Product_ID AND po.C_BPartner_ID=o.C_BPartner_ID ");
        //jz + " AND ROWNUM=1 AND o.C_Order_ID=").append(get_ID()).append(") ")
        if (DB.IsOracle()) //jz
        {
            sql.Append(" AND ROWNUM=1 ");
        }
        else
        {
            sql.Append(" AND ol.C_OrderLine_ID = (SELECT MIN(ol1.C_OrderLine_ID) "
                       + "FROM C_Order o1, C_OrderLine ol1 "
                       + "WHERE o1.C_Order_ID=ol1.C_Order_ID"
                       + " AND po.M_Product_ID=ol1.M_Product_ID AND po.C_BPartner_ID=o1.C_BPartner_ID")
                .Append("  AND o1.C_Order_ID=").Append(Get_ID()).Append(") ");
        }

        sql.Append("  AND o.C_Order_ID=").Append(Get_ID()).Append(") ")
            .Append("WHERE EXISTS (SELECT * "
                    + "FROM C_Order o, C_OrderLine ol "
                    + "WHERE o.C_Order_ID=ol.C_Order_ID"
                    + " AND po.M_Product_ID=ol.M_Product_ID AND po.C_BPartner_ID=o.C_BPartner_ID"
                    + " AND o.C_Order_ID=").Append(Get_ID()).Append(")");
        var no = DB.ExecuteUpdate(sql.ToString(), parameters: null, GetTrxName());
        log.Fine("Updated=" + no);
    } //	updateProductPO

    /// <summary>
    /// Get Commitments.
    /// </summary>
    /// <param name="document">Document.</param>
    /// <param name="maxQuantity">Qty invoiced/matched.</param>
    /// <param name="invoiceLineId">Invoice line.</param>
    /// <returns>Commitments (order lines).</returns>
    protected static DocLine[] GetCommitments(Doc document, decimal? maxQuantity, int invoiceLineId)
    {
        var whereClause = "EXISTS(SELECT 1 FROM C_InvoiceLine il "
                          + "WHERE il.C_OrderLine_ID = C_OrderLine.C_OrderLine_ID"
                          + " AND il.C_InvoiceLine_ID=?)"
                          + " OR EXISTS(SELECT 1 FROM M_MatchPO po "
                          + "WHERE po.C_OrderLine_ID = C_OrderLine.C_OrderLine_ID"
                          + " AND po.C_InvoiceLine_ID=?)";
        var orderLineList = new Query(document.GetCtx(), I_C_OrderLine.Table_Name, whereClause, null)
            .SetParameters(invoiceLineId, invoiceLineId)
            .List<MOrderLine>();
        return GetCommitments(document, orderLineList, maxQuantity);
    }

    /// <summary>
    /// Get Commitment Release.
    /// Called from MatchInv for accrual and Allocation for Cash Based.
    /// </summary>
    /// <param name="as_">Accounting schema.</param>
    /// <param name="doc">Doc.</param>
    /// <param name="qty">Qty invoiced/matched.</param>
    /// <param name="cInvoiceLineId">Line.</param>
    /// <param name="multiplier">1 for accrual.</param>
    /// <returns>Fact.</returns>
    internal static Fact? GetCommitmentRelease(MAcctSchema as_, Doc doc,
        decimal? qty, int cInvoiceLineId, decimal? multiplier)
    {
        var fact = new Fact(doc, as_, Fact.POST_Commitment);
        var commitments = Doc_Order.GetCommitments(doc, qty,
            cInvoiceLineId);

        var total = 0m;
        var cCurrencyId = -1;
        foreach (var line in commitments)
        {
            if (cCurrencyId == -1)
            {
                cCurrencyId = line.GetC_Currency_ID();
            }
            else if (cCurrencyId != line.GetC_Currency_ID())
            {
                doc.SetError("Different Currencies of Order Lines");
                s_log.Log(LogLevel.Severe, doc.GetError()!);
                return null;
            }

            decimal? cost = line.GetAmtSource() * (multiplier ?? 0m);
            total += cost ?? 0m;

            //	Account
            var expense = line.GetAccount(ACCTTYPE_P_Expense, as_);
            fact.CreateLine(line, expense, cCurrencyId, null, cost);
        }

        //	Offset
        var offset = doc.GetAccount(ACCTTYPE_CommitmentOffset, as_);
        if (offset == null)
        {
            doc.SetError("@NotFound@ @CommitmentOffset_Acct@");
            s_log.Log(LogLevel.Severe, doc.GetError()!);
            return null;
        }

        fact.CreateLine(null, offset,
            cCurrencyId, total, null);
        return fact;
    } //	getCommitmentRelease

    /// <summary>
    /// Get Commitment from list.
    /// </summary>
    /// <param name="document">Document.</param>
    /// <param name="orderLineList">Order lines.</param>
    /// <param name="maxQuantity">Max quantity.</param>
    /// <returns>Commitments.</returns>
    private static DocLine[] GetCommitments(Doc document, List<MOrderLine> orderLineList, decimal? maxQuantity)
    {
        var precision = -1;
        var list = new List<DocLine>();
        //
        foreach (var orderLine in orderLineList)
        {
            if ((maxQuantity ?? 0m) == 0m) //	maxQuantity.signum() == 0
            {
                continue;
            }

            var documentLine = new DocLine(orderLine, document);
            //	Currency
            if (precision == -1)
            {
                document.SetC_Currency_ID(documentLine.GetC_Currency_ID());
                precision = MCurrency.GetStdPrecision(document.GetCtx(), documentLine.GetC_Currency_ID());
            }

            //	Quantity
            var quantity = orderLine.QtyOrdered;
            if (maxQuantity != quantity) //	maxQuantity.compareTo(quantity) != 0
            {
                quantity = maxQuantity;
            }

            documentLine.SetQty(quantity, false);
            //
            var priceActual = orderLine.PriceActual;
            var priceCost = orderLine.PriceCost;
            decimal? lineNetAmt;
            if (priceCost is not null && priceCost != 0m)
            {
                lineNetAmt = (quantity ?? 0m) * priceCost;
            }
            else if (orderLine.QtyOrdered == maxQuantity) //	orderLine.getQtyOrdered().equals(maxQuantity)
            {
                lineNetAmt = orderLine.LineNetAmt;
            }
            else
            {
                lineNetAmt = (quantity ?? 0m) * (priceActual ?? 0m);
            }

            maxQuantity = (maxQuantity ?? 0m) - (quantity ?? 0m);

            documentLine.SetAmount(lineNetAmt); //	DR
            var priceList = orderLine.PriceList;
            var taxId = documentLine.GetC_Tax_ID();
            //	Correct included Tax
            if (taxId != 0 && orderLine.getParent().IsTaxIncluded == "Y")
            {
                var tax = MTax.Get(document.GetCtx(), taxId);
                if (!tax.IsZeroTax())
                {
                    var lineNetAmtTax = tax.CalculateTax(lineNetAmt, true, precision);
                    s_log.Fine("LineNetAmt=" + lineNetAmt + " - Tax=" + lineNetAmtTax);
                    lineNetAmt = (lineNetAmt ?? 0m) - lineNetAmtTax;
                    var priceListTax = tax.CalculateTax(priceList, true, precision);
                    priceList = (priceList ?? 0m) - priceListTax;
                }
            } //	correct included Tax

            documentLine.SetAmount(lineNetAmt, priceList, quantity);
            list.Add(documentLine);
        }

        //	Return Array
        return [.. list];
    }

    /// <summary>
    /// Get Commitments Sales.
    /// </summary>
    /// <param name="document">Document.</param>
    /// <param name="maxQuantity">Qty invoiced/matched.</param>
    /// <param name="inOutLineId">Invoice line.</param>
    /// <returns>Commitments (order lines).</returns>
    protected static DocLine[] GetCommitmentsSales(Doc document, decimal? maxQuantity, int inOutLineId)
    {
        //
        var whereClause = "EXISTS (SELECT 1 FROM M_InOutLine il "
                          + "	WHERE il.C_OrderLine_ID = C_OrderLine.C_OrderLine_ID"
                          + " AND il.M_InOutLine_ID = ?)";
        var orderLineList = new Query(document.GetCtx(), I_C_OrderLine.Table_Name, whereClause, null)
            .SetParameters(inOutLineId)
            .List<MOrderLine>();
        return GetCommitments(document, orderLineList, maxQuantity);
    } //	getCommitmentsSales

    /// <summary>
    /// Get Commitment Sales Release.
    /// Called from InOut.
    /// </summary>
    /// <param name="as_">Accounting schema.</param>
    /// <param name="doc">Doc.</param>
    /// <param name="qty">Qty invoiced/matched.</param>
    /// <param name="mInOutLineId">Line.</param>
    /// <param name="multiplier">1 for accrual.</param>
    /// <returns>Fact.</returns>
    internal static Fact? GetCommitmentSalesRelease(MAcctSchema as_, Doc doc,
        decimal? qty, int mInOutLineId, decimal? multiplier)
    {
        var fact = new Fact(doc, as_, Fact.POST_Commitment);
        var commitments = Doc_Order.GetCommitmentsSales(doc, qty,
            mInOutLineId);

        var total = 0m;
        var cCurrencyId = -1;
        foreach (var line in commitments)
        {
            if (cCurrencyId == -1)
            {
                cCurrencyId = line.GetC_Currency_ID();
            }
            else if (cCurrencyId != line.GetC_Currency_ID())
            {
                doc.SetError("Different Currencies of Order Lines");
                s_log.Log(LogLevel.Severe, doc.GetError()!);
                return null;
            }

            decimal? cost = line.GetAmtSource() * (multiplier ?? 0m);
            total += cost ?? 0m;

            //	Account
            var revenue = line.GetAccount(ACCTTYPE_P_Revenue, as_);
            fact.CreateLine(line, revenue, cCurrencyId, cost, null);
        }

        //	Offset
        var offset = doc.GetAccount(ACCTTYPE_CommitmentOffsetSales, as_);
        if (offset == null)
        {
            doc.SetError("@NotFound@ @CommitmentOffsetSales_Acct@");
            s_log.Log(LogLevel.Severe, doc.GetError()!);
            return null;
        }

        fact.CreateLine(null, offset,
            cCurrencyId, null, total);
        return fact;
    } //	getCommitmentSalesRelease

    /// <summary>
    /// Update Product Info (old).
    /// - Costing (PriceLastPO)
    /// - PO (PriceLastPO)
    /// </summary>
    /// <param name="cAcctSchemaId">Accounting schema.</param>
    private void UpdateProductInfo(int cAcctSchemaId)
    {
        log.Fine("C_Order_ID=" + Get_ID());

        /** @todo Last.. would need to compare document/last updated date
         *  would need to maintain LastPriceUpdateDate on _PO and _Costing */

        //  update Product Costing
        //  requires existence of currency conversion !!
        //  if there are multiple lines of the same product last price uses first
        var sql = new StringBuilder(
            "UPDATE M_Product_Costing pc "
            + "SET PriceLastPO = "
            + "(SELECT currencyConvert(ol.PriceActual,ol.C_Currency_ID,a.C_Currency_ID,o.DateOrdered,o.C_ConversionType_ID,o.AD_Client_ID,o.AD_Org_ID) "
            + "FROM C_Order o, C_OrderLine ol, C_AcctSchema a "
            + "WHERE o.C_Order_ID=ol.C_Order_ID"
            + " AND pc.M_Product_ID=ol.M_Product_ID AND pc.C_AcctSchema_ID=a.C_AcctSchema_ID ");
        if (DB.IsOracle()) //jz
        {
            sql.Append(" AND ROWNUM=1 ");
        }
        else
        {
            sql.Append(" AND ol.C_OrderLine_ID = (SELECT MIN(ol1.C_OrderLine_ID) "
                       + "FROM C_Order o1, C_OrderLine ol1 "
                       + "WHERE o1.C_Order_ID=ol1.C_Order_ID"
                       + " AND pc.M_Product_ID=ol1.M_Product_ID ")
                .Append("  AND o1.C_Order_ID=").Append(Get_ID()).Append(") ");
        }

        sql.Append(" AND pc.C_AcctSchema_ID=").Append(cAcctSchemaId).Append(" AND o.C_Order_ID=")
            .Append(Get_ID()).Append(") ")
            .Append("WHERE EXISTS (SELECT * "
                    + "FROM C_Order o, C_OrderLine ol, C_AcctSchema a "
                    + "WHERE o.C_Order_ID=ol.C_Order_ID"
                    + " AND pc.M_Product_ID=ol.M_Product_ID AND pc.C_AcctSchema_ID=a.C_AcctSchema_ID"
                    + " AND pc.C_AcctSchema_ID=").Append(cAcctSchemaId).Append(" AND o.C_Order_ID=")
            .Append(Get_ID()).Append(")");
        var no = DB.ExecuteUpdate(sql.ToString(), parameters: null, GetTrxName());
        log.Fine("M_Product_Costing - Updated=" + no);
    } //  updateProductInfo
} //	Doc_Order
