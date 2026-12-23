using Adempiere.Core.Domains.Models;
using Adempiere.Engine;
using Compiere.Model.Cost;
using Compiere.Model.Product;
using Compiere.Util;

namespace Compiere.Model.Documents;

/// <summary>
/// Match PO Model.
/// = Created when processing Shipment or Order; updates Order (delivered, invoiced) and creates PPV acct.
/// Line-for-line port of <c>org.compiere.model.MMatchPO</c> (933 Java lines).
/// </summary>
/// <remarks>
/// <para>Type substitutions (house rules): <c>Properties</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>BigDecimal</c> → <see cref="decimal"/>?; <c>Timestamp</c> →
/// <see cref="DateTime"/>?; <c>PreparedStatement</c> → <see cref="SqlStatement"/> from
/// <c>DB.PrepareStatement(sql, parameters, trxName)</c>; <c>ResultSet</c> →
/// <see cref="System.Data.Common.DbDataReader"/>; <c>StringBuffer</c> → not needed; <c>Optional</c> →
/// a null check plus <c>?? 0m</c>; <c>ArrayList</c> → <see cref="List{T}"/>.</para>
/// <para>Java implements <c>IDocumentLine</c>; the port implements the same contract. The Java overrides of
/// generated getters/setters are expressed the same way as in the sibling document classes: the generated
/// <c>X_M_MatchPO</c> properties for <c>C_OrderLine_ID</c>, <c>C_InvoiceLine_ID</c>, <c>M_InOutLine_ID</c>,
/// <c>M_Product_ID</c>, <c>Qty</c>, <c>DateTrx</c>, <c>Posted</c> and <c>Processed</c> are getter-only, so Java's
/// generated setters are provided as the public <c>Set…</c> methods below (writing through
/// <c>PO.Set_ValueOfColumn</c>); <c>M_AttributeSetInstance_ID</c> gets a hiding property because it is required by
/// <see cref="IDocumentLine"/>. The remaining generated setters that already exist as writable properties
/// (<c>DateAcct</c>, <c>Description</c>, <c>DocumentNo</c>, <c>Processing</c>, <c>PriceMatchDifference</c>,
/// <c>IsApproved</c>, <c>Reversal_ID</c>) are used directly.</para>
/// <para>Absent classes / unported members and their substitutions:</para>
/// <list type="bullet">
/// <item><c>MDocType.DOCBASETYPE_MatchPO</c> is not emitted by the domain generator, so the Java value
/// <c>"MXP"</c> is declared here as a private constant (the same value <c>Adempiere.Engine.CostEngine</c> uses).</item>
/// <item><c>MBPGroup.getPriceMatchTolerance()</c> → the generated <c>C_BP_Group.PriceMatchTolerance</c> property.</item>
/// <item><c>MTransaction</c> is not ported. <c>MTransaction.getByInOutLine(MInOutLine)</c> is reproduced by
/// <see cref="GetByInOutLine"/> + <see cref="GetTransaction"/>, which use the generated
/// <see cref="X_M_Transaction"/> together with the ported <see cref="MInOutLineMA.Get"/>; the Java M_Transaction
/// queries themselves are kept verbatim.</item>
/// <item><c>Query.sum</c> is not ported; <c>getPOMatchedQuantity</c> executes the equivalent
/// <c>SELECT SUM(Qty) …</c> with the same client filter through <c>DB.GetSQLValueBDEx</c> (Java's
/// <c>Optional.ofNullable(...).orElse(ZERO)</c> becomes <c>?? 0m</c>).</item>
/// <item>Java's PO navigation property <c>getM_InOutLine()</c> becomes the private load
/// <see cref="GetM_InOutLine"/> (it returns <see langword="null"/> for a zero id, exactly like
/// <c>MTable.getPO(0)</c>); the <c>getC_InvoiceLine()</c> call in <c>reverseIt</c> reads the same row through
/// <see cref="GetInvoiceLine"/> (the hand-written cached accessor of this class).</item>
/// <item><c>MInvoice</c>/<c>MInvoiceLine</c> are used through their Java-faithful constructors
/// (<c>MInvoiceLine(ctx, id, trxName)</c>, <c>MInvoice(ctx, id, trxName)</c>) and their generated column
/// properties only (this file does not depend on their instance-method surface). The Java generated
/// <c>invoiceLine.setC_OrderLine_ID(int)</c> call in <c>beforeSave</c> is therefore written through
/// <c>PO.Set_ValueOfColumn</c>.</item>
/// <item><c>DB.executeUpdate(sql, id, trxName)</c> → <c>DB.ExecuteUpdate(sql, parameters, trxName)</c>;
/// <c>DB.close(rs, pstmt)</c> → the <c>using</c> statements; <c>DB.getSQLValueBD</c> →
/// <c>DB.GetSQLValueBDEx</c> (which returns <see langword="null"/> where Java returned zero/after logging).</item>
/// <item>Java arithmetic on nullable <c>BigDecimal</c> columns: the amount/quantity reads are coalesced with
/// <c>?? 0m</c> (the sibling ports do the same) where Java would have thrown a NullPointerException.</item>
/// <item><c>IllegalStateException</c> → <see cref="InvalidOperationException"/> (same message text).</item>
/// <item><c>Env.ONEHUNDRED</c> → <c>100m</c>; <c>BigDecimal.divide(…, HALF_UP)</c> →
/// <see cref="Math.Round(decimal, int, MidpointRounding)"/> with <see cref="MidpointRounding.AwayFromZero"/>.</item>
/// <item>Flags: Java <c>setPosted(false)</c>/<c>setProcessed(false)</c>/<c>setIsApproved(true)</c> become the
/// <c>"Y"</c>/<c>"N"</c> column values through <c>Set_ValueNoCheck</c> on this instance (the Java generated
/// setters do the same). Cross-instance writes in <c>reverseIt</c> use the public <c>Set_ValueOfColumn</c>.</item>
/// <item>Java's <c>consolidate</c> query concatenates <c>"… AD_Client_ID=?"</c> and <c>"ORDER BY …"</c> without a
/// separating space; that upstream quirk is preserved verbatim here.</item>
/// </list>
/// </remarks>
public class MMatchPO : X_M_MatchPO, IDocumentLine
{
    /// <summary>Document base type MatchPO (Java <c>MDocType.DOCBASETYPE_MatchPO</c>, not emitted by the generator).</summary>
    private const string DOCBASETYPE_MatchPO = "MXP";

    /// <summary>Static Logger.</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MMatchPO));

    /// <summary>InOut Changed.</summary>
    private bool isInOutLineChange;

    /// <summary>Order Line.</summary>
    private MOrderLine? orderLine;

    /// <summary>Invoice Line.</summary>
    private MInvoiceLine? invoiceLine;

    /// <summary>
    /// Get PO Match with order/invoice.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="orderLineId">Order line.</param>
    /// <param name="invoiceLineId">Invoice line.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>Array of matches.</returns>
    public static MMatchPO[] Get(IDictionary<string, object?> ctx,
        int orderLineId, int invoiceLineId, string? trxName)
    {
        if (orderLineId == 0 || invoiceLineId == 0)
        {
            return [];
        }

        const string Sql = "SELECT * FROM M_MatchPO WHERE C_OrderLine_ID=? AND C_InvoiceLine_ID=?";
        var list = new List<MMatchPO>();
        try
        {
            using var statement = DB.PrepareStatement(Sql, new object?[] { orderLineId, invoiceLineId }, trxName);
            using var rs = statement.ExecuteReader();
            while (rs.Read())
            {
                list.Add(new MMatchPO(ctx, rs, trxName));
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, Sql, e);
        }

        return [.. list];
    } //	Get

    /// <summary>
    /// Get Match PO entity.
    /// </summary>
    /// <param name="inOutLine">Shipment/receipt line.</param>
    /// <returns>Match PO entities of the line.</returns>
    public static List<MMatchPO> GetInOutLine(MInOutLine inOutLine)
    {
        return new Query(inOutLine.GetCtx(), Table_Name, COLUMNNAME_M_InOutLine_ID + "=?", inOutLine.Get_TrxName())
            .SetClient_ID()
            .SetParameters(inOutLine.M_InOutLine_ID)
            .List<MMatchPO>();
    }

    /// <summary>
    /// Get PO Matches of receipt.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="M_InOut_ID">Receipt.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>Array of matches.</returns>
    [Obsolete("Deprecated in Java.")]
    public static MMatchPO[] GetInOut(IDictionary<string, object?> ctx,
        int M_InOut_ID, string? trxName)
    {
        if (M_InOut_ID == 0)
        {
            return [];
        }

        const string Sql = "SELECT * FROM M_MatchPO m"
                           + " INNER JOIN M_InOutLine l ON (m.M_InOutLine_ID=l.M_InOutLine_ID) "
                           + "WHERE l.M_InOut_ID=?";
        var list = new List<MMatchPO>();
        try
        {
            using var statement = DB.PrepareStatement(Sql, new object?[] { M_InOut_ID }, trxName);
            using var rs = statement.ExecuteReader();
            while (rs.Read())
            {
                list.Add(new MMatchPO(ctx, rs, trxName));
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, Sql, e);
        }

        return [.. list];
    } //	GetInOut

    /// <summary>
    /// Get Match Orders not reverted based on InOut id.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="inOutId">Receipt.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>Matches.</returns>
    public static List<MMatchPO> GetByInOutId(IDictionary<string, object?> ctx, int inOutId, string? trxName)
    {
        var whereClause = new System.Text.StringBuilder();
        whereClause.Append(
            "Reversal_ID IS NULL AND EXISTS (SELECT 1 FROM M_InOutLine l WHERE M_MatchPO.M_InOutLine_ID=l.M_InOutLine_ID AND l.M_InOut_ID=?)");
        return new Query(ctx, Table_Name, whereClause.ToString(), trxName)
            .SetClient_ID()
            .SetParameters(inOutId)
            .List<MMatchPO>();
    }

    /// <summary>
    /// Get Match Orders not reversed based on invoice Id.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="invoiceId">Invoice.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>Matches.</returns>
    public static List<MMatchPO> GetByInvoiceId(IDictionary<string, object?> ctx, int invoiceId, string? trxName)
    {
        var whereClause = new System.Text.StringBuilder();
        whereClause.Append(
            "Reversal_ID IS NULL AND EXISTS (SELECT 1 FROM C_InvoiceLine il WHERE M_MatchPO.C_InvoiceLine_ID=il.C_InvoiceLine_ID AND il.C_Invoice_ID=?)");
        return new Query(ctx, Table_Name, whereClause.ToString(), trxName)
            .SetClient_ID()
            .SetParameters(invoiceId)
            .List<MMatchPO>();
    }

    /// <summary>
    /// Get PO Matches of Invoice.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="C_Invoice_ID">Invoice.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>Array of matches.</returns>
    [Obsolete("Deprecated in Java.")]
    public static MMatchPO[] GetInvoice(IDictionary<string, object?> ctx,
        int C_Invoice_ID, string? trxName)
    {
        if (C_Invoice_ID == 0)
        {
            return [];
        }

        const string Sql = "SELECT * FROM M_MatchPO mi"
                           + " INNER JOIN C_InvoiceLine il ON (mi.C_InvoiceLine_ID=il.C_InvoiceLine_ID) "
                           + "WHERE il.C_Invoice_ID=?";
        var list = new List<MMatchPO>();
        try
        {
            using var statement = DB.PrepareStatement(Sql, new object?[] { C_Invoice_ID }, trxName);
            using var rs = statement.ExecuteReader();
            while (rs.Read())
            {
                list.Add(new MMatchPO(ctx, rs, trxName));
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, Sql, e);
        }

        return [.. list];
    } //	GetInvoice

    // MZ Goodwill
    /// <summary>
    /// Get PO Matches for OrderLine.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="C_OrderLine_ID">Order line.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>Array of matches.</returns>
    public static MMatchPO[] GetOrderLine(IDictionary<string, object?> ctx, int C_OrderLine_ID, string? trxName)
    {
        if (C_OrderLine_ID == 0)
        {
            return [];
        }

        const string Sql = "SELECT * FROM M_MatchPO WHERE C_OrderLine_ID=?";
        var list = new List<MMatchPO>();
        try
        {
            using var statement = DB.PrepareStatement(Sql, new object?[] { C_OrderLine_ID }, trxName);
            using var rs = statement.ExecuteReader();
            while (rs.Read())
            {
                list.Add(new MMatchPO(ctx, rs, trxName));
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, Sql, e);
        }

        return [.. list];
    } //	GetOrderLine
      // end MZ

    /// <summary>
    /// PO matched qty.
    /// </summary>
    /// <param name="orderLine">Order line.</param>
    /// <returns>Matched quantity, never <see langword="null"/>.</returns>
    /// <remarks>Java's <c>Query.sum</c> is not ported; the equivalent aggregate SQL is executed here with the same
    /// client filter and Java's <c>Optional.ofNullable(...).orElse(BigDecimal.ZERO)</c> becomes <c>?? 0m</c>. Java
    /// binds <c>true</c> for the <c>Processed</c> flag; the port binds the column's <c>"Y"</c> text (the column is
    /// CHAR(1) in every supported database).</remarks>
    public static decimal GetPOMatchedQuantity(MOrderLine orderLine)
    {
        var sum = DB.GetSQLValueBDEx(orderLine.Get_TrxName(),
            "SELECT SUM(" + COLUMNNAME_Qty + ") FROM M_MatchPO WHERE " + COLUMNNAME_C_OrderLine_ID
            + "=? AND " + COLUMNNAME_M_InOutLine_ID
            + " IS NOT NULL AND " + COLUMNNAME_Processed + "=? AND AD_Client_ID IN (0, ?)",
            orderLine.C_OrderLine_ID, "Y", Env.GetAD_Client_ID(orderLine.GetCtx()));
        return sum ?? 0m;
    }

    /**************************************************************************
     * Standard Constructor.
     * @param ctx context
     * @param matchPOId id
     * @param trxName transaction
     **************************************************************************/
    public MMatchPO(IDictionary<string, object?> ctx, int matchPOId, string? trxName = null)
        : base(ctx, matchPOId, trxName)
    {
        if (matchPOId == 0)
        {
            //	setC_OrderLine_ID (0);
            //	setDateTrx (new Timestamp(System.currentTimeMillis()));
            //	setM_InOutLine_ID (0);
            //	setM_Product_ID (0);
            M_AttributeSetInstance_ID = 0;
            //	setQty (Env.ZERO);
            SetPosted(false);
            SetProcessed(false);
            Processing = "N";
        }
    } //	MMatchPO

    /// <summary>
    /// Load Constructor.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="rs">Result set.</param>
    /// <param name="trxName">Transaction.</param>
    public MMatchPO(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader rs, string? trxName = null)
        : base(ctx, rs, trxName)
    {
    } //	MMatchPO

    /// <summary>
    /// Shipment Line Constructor.
    /// </summary>
    /// <param name="inOutLine">Shipment line.</param>
    /// <param name="dateTrx">Optional date.</param>
    /// <param name="qty">Matched quantity.</param>
    public MMatchPO(MInOutLine inOutLine, DateTime? dateTrx, decimal? qty)
        : this(inOutLine.GetCtx(), 0, inOutLine.Get_TrxName())
    {
        SetClientOrg(inOutLine);
        SetM_InOutLine_ID(inOutLine.M_InOutLine_ID);
        SetC_OrderLine_ID(inOutLine.C_OrderLine_ID);
        if (dateTrx is not null)
        {
            SetDateTrx(dateTrx);
            DateAcct = dateTrx;
        }

        SetM_Product_ID(inOutLine.M_Product_ID);
        M_AttributeSetInstance_ID = inOutLine.M_AttributeSetInstance_ID;
        SetQty(qty);
        SetProcessed(true); //	auto
    } //	MMatchPO

    /// <summary>
    /// Invoice Line Constructor.
    /// </summary>
    /// <param name="invoiceLine">Invoice line.</param>
    /// <param name="dateTrx">Optional date.</param>
    /// <param name="qty">Matched quantity.</param>
    public MMatchPO(MInvoiceLine invoiceLine, DateTime? dateTrx, decimal? qty)
        : this(invoiceLine.GetCtx(), 0, invoiceLine.Get_TrxName())
    {
        SetClientOrg(invoiceLine);
        SetC_InvoiceLine_ID(invoiceLine);
        //if (invoiceLine.getC_OrderLine_ID() != 0)
        //	setC_OrderLine_ID (invoiceLine.getC_OrderLine_ID());
        if (dateTrx is not null)
        {
            SetDateTrx(dateTrx);
        }

        SetM_Product_ID(invoiceLine.M_Product_ID);
        M_AttributeSetInstance_ID = invoiceLine.M_AttributeSetInstance_ID;
        SetQty(qty);
        SetProcessed(true); //	auto
    } //	MMatchPO

    /// <summary>
    /// Set C_InvoiceLine_ID.
    /// </summary>
    /// <param name="invoiceLine">Invoice line.</param>
    public void SetC_InvoiceLine_ID(MInvoiceLine? invoiceLine)
    {
        this.invoiceLine = invoiceLine;
        if (invoiceLine is null)
        {
            SetC_InvoiceLine_ID(0);
        }
        else
        {
            SetC_InvoiceLine_ID(invoiceLine.C_InvoiceLine_ID);
        }
    } //	SetC_InvoiceLine_ID

    /// <summary>
    /// Set C_InvoiceLine_ID.
    /// </summary>
    /// <param name="invoiceLineId">Invoice line id.</param>
    public void SetC_InvoiceLine_ID(int invoiceLineId)
    {
        var old = C_InvoiceLine_ID;
        if (old != invoiceLineId)
        {
            Set_ValueOfColumn(COLUMNNAME_C_InvoiceLine_ID, invoiceLineId);
        }
    } //	SetC_InvoiceLine_ID

    /// <summary>
    /// Get Invoice Line.
    /// </summary>
    /// <returns>Invoice line or <see langword="null"/>.</returns>
    public MInvoiceLine? GetInvoiceLine()
    {
        if (invoiceLine is null && C_InvoiceLine_ID != 0)
        {
            invoiceLine = new MInvoiceLine(GetCtx(), C_InvoiceLine_ID, Get_TrxName());
        }

        return invoiceLine;
    } //	GetInvoiceLine

    /// <summary>
    /// Set M_InOutLine_ID.
    /// </summary>
    /// <param name="inOutLineId">Shipment line id.</param>
    public void SetM_InOutLine_ID(int inOutLineId)
    {
        var old = M_InOutLine_ID;
        if (old != inOutLineId)
        {
            Set_ValueOfColumn(COLUMNNAME_M_InOutLine_ID, inOutLineId);
            isInOutLineChange = true;
        }
    } //	SetM_InOutLine_ID

    /// <summary>
    /// Set C_OrderLine_ID.
    /// </summary>
    /// <param name="orderLine">Order line.</param>
    public void SetC_OrderLine_ID(MOrderLine? orderLine)
    {
        this.orderLine = orderLine;
        if (orderLine is null)
        {
            SetC_OrderLine_ID(0);
        }
        else
        {
            SetC_OrderLine_ID(orderLine.C_OrderLine_ID);
        }
    } //	SetC_OrderLine_ID

    /// <summary>
    /// Set C_OrderLine_ID (Java's generated setter).
    /// </summary>
    /// <param name="orderLineId">Order line id.</param>
    public void SetC_OrderLine_ID(int orderLineId)
        => Set_ValueOfColumn(COLUMNNAME_C_OrderLine_ID, orderLineId);

    /// <summary>
    /// Get Order Line.
    /// </summary>
    /// <returns>Order line or <see langword="null"/>.</returns>
    /// <remarks>Java's condition <c>getC_OrderLine_ID() != orderLine.getC_OrderLine_ID()</c> dereferences the field
    /// when it is <see langword="null"/>; the port keeps that behaviour.</remarks>
    public MOrderLine? GetOrderLine()
    {
        if ((orderLine is null && C_OrderLine_ID != 0)
            || C_OrderLine_ID != orderLine!.C_OrderLine_ID)
        {
            orderLine = new MOrderLine(GetCtx(), C_OrderLine_ID, Get_TrxName());
        }

        return orderLine;
    } //	GetOrderLine

    /// <summary>
    /// Get PriceActual from Invoice and convert it to Order Currency.
    /// </summary>
    /// <returns>Price Actual in Order Currency.</returns>
    public decimal? GetInvoicePriceActual()
    {
        var invoiceLine = GetInvoiceLine()!;
        var invoice = new MInvoice(GetCtx(), invoiceLine.C_Invoice_ID, Get_TrxName());
        var order = GetOrderLine()!.getParent();

        var priceActual = invoiceLine.PriceActual;
        var invoiceCurrency_ID = invoice.C_Currency_ID;
        var orderCurrency_ID = order.C_Currency_ID;
        if (invoiceCurrency_ID != orderCurrency_ID)
        {
            priceActual = MConversionRate.Convert(GetCtx(), priceActual, invoiceCurrency_ID, orderCurrency_ID,
                invoice.DateInvoiced, invoice.C_ConversionType_ID,
                GetAD_Client_ID(), GetAD_Org_ID());
        }

        return priceActual;
    }

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        //	Set Trx Date
        if (DateTrx is null)
        {
            SetDateTrx(DateTime.Now);
        }

        //	Set Acct Date
        if (DateAcct is null)
        {
            var newerDateAcct = GetNewerDateAcct();
            if (newerDateAcct is null)
            {
                newerDateAcct = DateTrx;
            }

            DateAcct = newerDateAcct;
        }

        //	Set ASI from Receipt
        if (M_AttributeSetInstance_ID == 0 && M_InOutLine_ID != 0)
        {
            var inOutLine = new MInOutLine(GetCtx(), M_InOutLine_ID, Get_TrxName());
            M_AttributeSetInstance_ID = inOutLine.M_AttributeSetInstance_ID;
        }

        //	Find OrderLine
        if (C_OrderLine_ID == 0)
        {
            MInvoiceLine? invoiceLine = null;
            if (C_InvoiceLine_ID != 0)
            {
                invoiceLine = GetInvoiceLine();
                if (invoiceLine!.C_OrderLine_ID != 0)
                {
                    SetC_OrderLine_ID(invoiceLine.C_OrderLine_ID);
                }
            } //	get from invoice

            if (C_OrderLine_ID == 0 && M_InOutLine_ID != 0)
            {
                var iol = new MInOutLine(GetCtx(), M_InOutLine_ID, Get_TrxName());
                if (iol.C_OrderLine_ID != 0)
                {
                    SetC_OrderLine_ID(iol.C_OrderLine_ID);
                    if (invoiceLine is not null)
                    {
                        //	Java: invoiceLine.setC_OrderLine_ID(iol.getC_OrderLine_ID())
                        invoiceLine.Set_ValueOfColumn(X_C_InvoiceLine.COLUMNNAME_C_OrderLine_ID, iol.C_OrderLine_ID);
                        invoiceLine.Save();
                    }
                }
            } //	get from shipment
        } //	find order line

        //	Price Match Approval
        if (C_OrderLine_ID != 0
            && C_InvoiceLine_ID != 0
            && (newRecord
                || Is_ValueChanged(COLUMNNAME_C_OrderLine_ID) || Is_ValueChanged(COLUMNNAME_C_InvoiceLine_ID)))
        {
            var purchaseOrderPrice = GetOrderLine()!.PriceActual ?? 0m;
            var invoicePrice = GetInvoicePriceActual() ?? 0m;
            var difference = purchaseOrderPrice - invoicePrice;
            if (difference != 0m)
            {
                difference *= Qty ?? 0m;
                PriceMatchDifference = difference;
                //	Approval
                var group = MBPGroup.GetOfBPartner(GetCtx(), GetOrderLine()!.C_BPartner_ID);
                var priceMatchTolerance = group!.PriceMatchTolerance;
                if (priceMatchTolerance is not null && priceMatchTolerance != 0m)
                {
                    var purchaseOrderAmount = purchaseOrderPrice * (Qty ?? 0m);
                    var maxTolerance = purchaseOrderAmount * (priceMatchTolerance ?? 0m);
                    maxTolerance = Math.Round(Math.Abs(maxTolerance) / 100m, 2, MidpointRounding.AwayFromZero);
                    difference = Math.Abs(difference);
                    var ok = difference <= maxTolerance;
                    s_log.Config("Difference=" + PriceMatchDifference
                               + ", Max=" + maxTolerance + " => " + ok);
                    IsApproved = ok ? "Y" : "N";
                }
            }
            else
            {
                PriceMatchDifference = difference;
                IsApproved = "Y";
            }
        }

        return true;
    } //	BeforeSave

    /// <summary>
    /// After Save. Set Order Qty Delivered/Invoiced.
    /// </summary>
    /// <param name="newRecord">New record.</param>
    /// <param name="success">Success.</param>
    /// <returns>Success.</returns>
    protected override bool AfterSave(bool newRecord, bool success)
    {
        //	Purchase Order Delivered/Invoiced
        //	(Reserved in VMatch and MInOut.completeIt)
        if (success)
        {
            var inOutLine = GetM_InOutLine()!;
            foreach (var trx in GetByInOutLine(inOutLine))
            {
                if (!MProduct.PRODUCTTYPE_Item.Equals(inOutLine.GetProduct()!.ProductType) || trx is null)
                {
                    continue;
                }

                CostEngineFactory.GetCostEngine(GetAD_Client_ID()).CreateCostDetail(trx, this);
            }

            var validateOrderedQty = MSysConfig.GetBooleanValue("VALIDATE_MATCHING_TO_ORDERED_QTY", true,
                Env.GetAD_Client_ID(Env.GetCtx()));
            if (validateOrderedQty)
            {
                if (C_OrderLine_ID > 0 && M_InOutLine_ID > 0 && C_InvoiceLine_ID <= 0)
                {
                    var deliveredQty = DB.GetSQLValueBDEx(Get_TrxName(),
                        "SELECT Coalesce(SUM(Qty),0) FROM M_MatchPO WHERE M_InOutLine_ID > 0 and C_OrderLine_ID=? AND Reversal_ID IS NULL",
                        C_OrderLine_ID);
                    if (deliveredQty is not null && deliveredQty > (GetOrderLine()!.QtyOrdered ?? 0m))
                    {
                        //TODO : Create message Dictionary
                        throw new InvalidOperationException(
                            "Total matched delivered qty > ordered qty. MatchedDeliveredQty=" + deliveredQty
                            + ", OrderedQty=" + GetOrderLine()!.QtyOrdered + ", Line=" + GetOrderLine());
                    }
                }

                if (C_OrderLine_ID > 0 && C_InvoiceLine_ID > 0)
                {
                    var validationOrderLine = new MOrderLine(GetCtx(), C_OrderLine_ID, Get_TrxName());
                    var invoicedQty = DB.GetSQLValueBDEx(Get_TrxName(),
                        "SELECT Coalesce(SUM(Qty),0) FROM M_MatchPO WHERE C_InvoiceLine_ID > 0 and C_OrderLine_ID=? AND Reversal_ID IS NULL",
                        C_OrderLine_ID);
                    if (invoicedQty is not null && invoicedQty > (validationOrderLine.QtyOrdered ?? 0m))
                    {
                        //TODO : Create message Dictionary
                        throw new InvalidOperationException(
                            "Total matched invoiced qty > ordered qty. MatchedInvoicedQty=" + invoicedQty
                            + ", OrderedQty=" + validationOrderLine.QtyOrdered + ", Line=" + validationOrderLine);
                    }
                }
            }
        }

        if (success && C_OrderLine_ID != 0)
        {
            var orderLine = GetOrderLine()!;
            if (isInOutLineChange && (newRecord || M_InOutLine_ID != Get_ValueOldAsInt("M_InOutLine_ID")))
            {
                var quantity = Qty ?? 0m;
                if (M_InOutLine_ID != 0)
                {
                    if (orderLine.getParent().isReturnOrder())
                    {
                        quantity = -quantity;
                    }

                    orderLine.setQtyDelivered((orderLine.QtyDelivered ?? 0m) + quantity);
                }
                else //	if (getM_InOutLine_ID() == 0)					//	reset to 0
                {
                    orderLine.setQtyDelivered((orderLine.QtyDelivered ?? 0m) - quantity);
                }

                orderLine.setDateDelivered(DateTrx); //	overwrite=last
            }

            if (C_InvoiceLine_ID > 0 && newRecord) //	first time
            {
                orderLine.setQtyInvoiced((orderLine.QtyInvoiced ?? 0m) + (Qty ?? 0m));
                orderLine.setDateInvoiced(DateTrx); //	overwrite=last
                orderLine.SaveEx();
            }

            //	Update Order ASI if full match
            if (orderLine.M_AttributeSetInstance_ID == 0
                && M_InOutLine_ID != 0)
            {
                var iol = new MInOutLine(GetCtx(), M_InOutLine_ID, Get_TrxName());
                if ((iol.MovementQty ?? 0m) == (orderLine.QtyOrdered ?? 0m))
                {
                    orderLine.setM_AttributeSetInstance_ID(iol.M_AttributeSetInstance_ID);
                }
            }

            return orderLine.Save();
        }

        //
        return success;
    } //	AfterSave

    /// <summary>
    /// Get the Date Acct from shipment.
    /// </summary>
    /// <returns>Date or <see langword="null"/>.</returns>
    public DateTime? GetNewerDateAcct()
    {
        const string Sql = "SELECT io.DateAcct "
                           + "FROM M_InOutLine iol"
                           + " INNER JOIN M_InOut io ON (io.M_InOut_ID=iol.M_InOut_ID) "
                           + "WHERE iol.M_InOutLine_ID=?";
        var shipDate = DB.GetSQLValueTS(null, Sql, new object?[] { M_InOutLine_ID });
        return shipDate;
    } //	GetNewerDateAcct

    /// <summary>
    /// Before Delete.
    /// </summary>
    /// <returns>True if acct was deleted.</returns>
    protected override bool BeforeDelete()
    {
        if (IsPosted())
        {
            MPeriod.TestPeriodOpen(GetCtx(), DateTrx, DOCBASETYPE_MatchPO, GetAD_Org_ID());
            SetPosted(false);
            MFactAcct.DeleteEx(Table_ID, GetID(), Get_TrxName());
        }

        return true;
    } //	BeforeDelete

    /// <summary>
    /// After Delete. Set Order Qty Delivered/Invoiced.
    /// </summary>
    /// <param name="success">Success.</param>
    /// <returns>Success.</returns>
    protected override bool AfterDelete(bool success)
    {
        //	Order Delivered/Invoiced
        //	(Reserved in VMatch and MInOut.completeIt)
        if (success && C_OrderLine_ID != 0)
        {
            // AZ Goodwill
            //deleteMatchPOCostDetail();
            // end AZ

            var orderLine = new MOrderLine(GetCtx(), C_OrderLine_ID, Get_TrxName());
            var quantity = Qty ?? 0m;
            if (M_InOutLine_ID != 0)
            {
                if (orderLine.getParent().isReturnOrder())
                {
                    quantity = -quantity;
                }

                orderLine.setQtyDelivered((orderLine.QtyDelivered ?? 0m) - quantity);
            }

            if (C_InvoiceLine_ID != 0)
            {
                orderLine.setQtyInvoiced((orderLine.QtyInvoiced ?? 0m) - quantity);
            }

            return orderLine.Save(Get_TrxName());
        }

        return success;
    } //	AfterDelete

    /// <summary>
    /// String Representation.
    /// </summary>
    /// <returns>Info.</returns>
    public override string ToString()
        => "MMatchPO[" + GetID()
           + ",Qty=" + Qty
           + ",C_OrderLine_ID=" + C_OrderLine_ID
           + ",M_InOutLine_ID=" + M_InOutLine_ID
           + ",C_InvoiceLine_ID=" + C_InvoiceLine_ID
           + "]";

    /// <summary>
    /// Consolidate MPO entries (data conversion issue).
    /// </summary>
    /// <param name="ctx">Context.</param>
    public static void Consolidate(IDictionary<string, object?> ctx)
    {
        const string Sql = "SELECT * FROM M_MatchPO po "
                           + "WHERE EXISTS (SELECT 1 FROM M_MatchPO x "
                           + "WHERE po.C_OrderLine_ID=x.C_OrderLine_ID AND po.Qty=x.Qty "
                           + "GROUP BY C_OrderLine_ID, Qty "
                           + "HAVING COUNT(*) = 2) "
                           + " AND AD_Client_ID=?"
                           + "ORDER BY C_OrderLine_ID, M_InOutLine_ID";
        var successCount = 0;
        var errors = 0;
        try
        {
            using var statement = DB.PrepareStatement(Sql, new object?[] { Env.GetAD_Client_ID(ctx) }, null);
            using var rs = statement.ExecuteReader();
            while (rs.Read())
            {
                var po1 = new MMatchPO(ctx, rs, null);
                if (rs.Read())
                {
                    var po2 = new MMatchPO(ctx, rs, null);
                    if (po1.M_InOutLine_ID != 0 && po1.C_InvoiceLine_ID == 0
                        && po2.M_InOutLine_ID == 0 && po2.C_InvoiceLine_ID != 0)
                    {
                        var s1 = "UPDATE M_MatchPO SET C_InvoiceLine_ID="
                                 + po2.C_InvoiceLine_ID
                                 + " WHERE M_MatchPO_ID=" + po1.M_MatchPO_ID;
                        var no1 = DB.ExecuteUpdate(s1, parameters: null, trxName: null);
                        if (no1 != 1)
                        {
                            errors++;
                            s_log.Warning("Not updated M_MatchPO_ID=" + po1.M_MatchPO_ID);
                            continue;
                        }

                        //
                        const string S2 = "DELETE FROM Fact_Acct WHERE AD_Table_ID=473 AND Record_ID=?";
                        var no2 = DB.ExecuteUpdate(S2, new object?[] { po2.M_MatchPO_ID }, null);
                        const string S3 = "DELETE FROM M_MatchPO WHERE M_MatchPO_ID=?";
                        var no3 = DB.ExecuteUpdate(S3, new object?[] { po2.M_MatchPO_ID }, null);
                        if (no2 == 0 && no3 == 1)
                        {
                            successCount++;
                        }
                        else
                        {
                            s_log.Warning("M_MatchPO_ID=" + po2.M_MatchPO_ID
                                          + " - Deleted=" + no2 + ", Acct=" + no3);
                            errors++;
                        }
                    }
                }
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, Sql, e);
        }

        if (errors != 0 || successCount != 0)
        {
            s_log.Info("Success #" + successCount + " - Error #" + errors);
        }
    } //	Consolidate

    /// <inheritdoc />
    public int M_Locator_ID
    {
        get => -1;
        set
        {
            //	Java setM_Locator_ID is a no-op.
        }
    }

    /// <inheritdoc />
    public decimal? GetMovementQty() => Qty;

    /// <inheritdoc />
    public string? GetDescription() => Description;

    /// <inheritdoc />
    public DateTime? GetDateAcct() => DateAcct;

    /// <inheritdoc />
    public decimal? GetPriceActual()
        => MConversionRate.ConvertBase(GetCtx(), GetOrderLine()!.PriceActual, C_Currency_ID,
            DateAcct, C_ConversionType_ID,
            GetAD_Client_ID(), GetAD_Org_ID());

    /// <inheritdoc />
    public decimal? GetPriceActualCurrency() => GetOrderLine()!.PriceActual;

    /// <inheritdoc />
    public int C_Currency_ID
        => DB.GetSQLValue(Get_TrxName(),
            "SELECT o.C_Currency_ID FROM C_OrderLine ol INNER JOIN C_Order o ON (ol.C_Order_ID=o.C_Order_ID) WHERE ol.C_OrderLine_ID = ? ",
            C_OrderLine_ID);

    /// <inheritdoc />
    public int C_ConversionType_ID
        => DB.GetSQLValue(Get_TrxName(),
            "SELECT o.C_ConversionType_ID FROM C_OrderLine ol INNER JOIN C_Order o ON (ol.C_Order_ID=o.C_Order_ID) WHERE ol.C_OrderLine_ID = ? ",
            C_OrderLine_ID);

    /// <inheritdoc />
    public int GetReversalLine_ID() => -1;

    /// <inheritdoc />
    public bool IsSOTrx() => false;

    /// <inheritdoc />
    public IDocumentLine? GetReversalDocumentLine() => null;

    /// <inheritdoc />
    public int M_AttributeSetInstanceTo_ID => -1;

    /// <inheritdoc />
    public int M_LocatorTo_ID => -1;

    /// <inheritdoc />
    public int C_DocType_ID => -1;

    /// <summary>
    /// Reverse Match PO.
    /// </summary>
    /// <param name="reversalDate">Reversal date.</param>
    /// <returns>The reversal record, or <see langword="null"/> when this record is not processed or already
    /// reversed.</returns>
    public MMatchPO? ReverseIt(DateTime? reversalDate)
    {
        if (IsProcessed() && Reversal_ID == 0)
        {
            var reversal = new MMatchPO(GetCtx(), 0, Get_TrxName());
            PO.CopyValues(this, reversal);
            reversal.SetC_OrderLine_ID(C_OrderLine_ID);
            if (C_InvoiceLine_ID > 0)
            {
                var reversalLineId = GetInvoiceLine()!.ReversalLine_ID;
                if (reversalLineId > 0)
                {
                    reversal.SetC_InvoiceLine_ID(reversalLineId);
                }
                else
                {
                    reversal.SetC_InvoiceLine_ID(C_InvoiceLine_ID);
                }
            }

            if (M_InOutLine_ID > 0)
            {
                var reversalLineId = GetM_InOutLine()!.GetReversalLine_ID();
                if (reversalLineId > 0)
                {
                    reversal.SetM_InOutLine_ID(reversalLineId);
                }
                else
                {
                    reversal.SetM_InOutLine_ID(M_InOutLine_ID);
                }
            }

            reversal.Set_ValueOfColumn(COLUMNNAME_AD_Org_ID, GetAD_Org_ID());
            reversal.Description = "(->" + DocumentNo + ")";
            reversal.SetQty(-(Qty ?? 0m));
            reversal.DateAcct = reversalDate;
            reversal.SetDateTrx(reversalDate);
            reversal.Set_ValueOfColumn(COLUMNNAME_DocumentNo, null);
            reversal.Set_ValueOfColumn(COLUMNNAME_Posted, "N");
            reversal.Reversal_ID = M_MatchPO_ID;
            reversal.SaveEx();
            Description = "(" + reversal.DocumentNo + "<-)";
            Reversal_ID = reversal.M_MatchPO_ID;
            SaveEx();
            return reversal;
        }

        return null;
    }

    /// <inheritdoc />
    public bool IsReversalParent() => false;

    // ---------------------------------------------------------------- generated-setter surrogates

    /// <summary>Sets the transaction date (Java generated setter; the property is getter-only).</summary>
    public void SetDateTrx(DateTime? dateTrx) => Set_ValueOfColumn(COLUMNNAME_DateTrx, dateTrx);

    /// <summary>Sets the quantity (Java generated setter; the property is getter-only).</summary>
    public void SetQty(decimal? qty) => Set_ValueOfColumn(COLUMNNAME_Qty, qty);

    /// <summary>Sets the product (Java generated setter; the property is getter-only).</summary>
    public void SetM_Product_ID(int productId) => Set_ValueOfColumn(COLUMNNAME_M_Product_ID, productId);

    /// <summary>Sets the attribute-set instance (Java generated setter; the property is getter-only).</summary>
    public new int M_AttributeSetInstance_ID
    {
        get => Get_ValueAsInt(GetColumnIndex(COLUMNNAME_M_AttributeSetInstance_ID));
        set => Set_ValueOfColumn(COLUMNNAME_M_AttributeSetInstance_ID, value);
    }

    private void SetPosted(bool posted) => Set_ValueNoCheck(COLUMNNAME_Posted, posted ? "Y" : "N");

    private void SetProcessed(bool processed) => Set_ValueNoCheck(COLUMNNAME_Processed, processed ? "Y" : "N");

    private bool IsPosted() => Get_ValueAsBoolean(COLUMNNAME_Posted);

    private bool IsProcessed() => Get_ValueAsBoolean(COLUMNNAME_Processed);

    // ---------------------------------------------------------------- helpers replacing absent classes

    /// <summary>Java PO navigation <c>getM_InOutLine()</c>: the shipment line, or <see langword="null"/> for id 0.</summary>
    private MInOutLine? GetM_InOutLine()
        => M_InOutLine_ID == 0 ? null : new MInOutLine(GetCtx(), M_InOutLine_ID, Get_TrxName());

    /// <summary>
    /// Reproduces <c>MTransaction.getByInOutLine(MInOutLine)</c> (<c>MTransaction</c> is not ported): one generated
    /// transaction per material allocation, else the line's own attribute-set instance.
    /// </summary>
    private static List<X_M_Transaction> GetByInOutLine(MInOutLine line)
    {
        var transactions = new List<X_M_Transaction>();

        var lines = MInOutLineMA.Get(line.GetCtx(), line.M_InOutLine_ID, line.Get_TrxName());
        if (lines is not null && lines.Count == 0)
        {
            var transaction = GetTransaction(line, line.M_AttributeSetInstance_ID);
            if (transaction is not null && transaction.GetID() > 0)
            {
                transactions.Add(transaction);
            }

            return transactions;
        }

        foreach (var ma in lines!)
        {
            var transaction = GetTransaction(line, ma.M_AttributeSetInstance_ID);
            if (transaction is not null && transaction.GetID() > 0)
            {
                transactions.Add(transaction);
            }
        }

        return transactions;
    }

    /// <summary>Reproduces <c>MTransaction.get(MInOutLine, int)</c> with the generated transaction record.</summary>
    private static X_M_Transaction? GetTransaction(MInOutLine line, int mAsiId)
    {
        var whereClause = X_M_InOutLine.COLUMNNAME_M_Product_ID + "=? AND "
                          + X_M_InOutLine.COLUMNNAME_M_InOutLine_ID + "=? AND "
                          + X_M_InOutLine.COLUMNNAME_M_AttributeSetInstance_ID + "=?";

        return new Query(line.GetCtx(), X_M_Transaction.Table_Name, whereClause, line.Get_TrxName())
            .SetClient_ID()
            .SetParameters(line.M_Product_ID, line.M_InOutLine_ID, mAsiId)
            .First<X_M_Transaction>();
    }
} //	MMatchPO
