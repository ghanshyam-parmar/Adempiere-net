using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Cost;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Landed Cost Allocation Model.
/// Line-for-line port of <c>org.compiere.model.MLandedCostAllocation</c> (320 Java lines).
/// </summary>
/// <remarks>
/// <para>Type substitutions (house rules): <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> → <see cref="DbDataReader"/>; <c>java.sql.PreparedStatement</c> →
/// <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?)"/> with
/// <see cref="SqlStatement.ExecuteReader"/>; <c>java.util.ArrayList</c> → <see cref="List{T}"/>;
/// <c>StringBuilder</c>/<c>StringBuffer</c> → <see cref="StringBuilder"/>; <c>java.util.logging.Level</c> →
/// <see cref="LogLevel"/>; <c>BigDecimal</c> → <see cref="decimal"/>; <c>java.sql.Timestamp</c> →
/// <see cref="DateTime"/>?; <c>Env.ZERO</c> → <c>0m</c>; <c>RoundingMode.HALF_UP</c> →
/// <see cref="MidpointRounding.AwayFromZero"/> (the convention used by the sibling cost/document ports).</para>
/// <para>Interface mapping: the Java <c>@Override public int getC_Currency_ID()</c>-style members become the
/// <see cref="IDocumentLine"/> properties <see cref="C_Currency_ID"/> and <see cref="C_ConversionType_ID"/> (with the
/// same-named <c>GetC_...</c> methods kept, exactly as <c>MInOutLine</c>/<c>MMatchInv</c> do), and
/// <c>getM_Locator_ID()/getM_LocatorTo_ID()/getM_AttributeSetInstanceTo_ID()/getC_DocType_ID()/getDescription()/
/// getMovementQty()/getPriceActual()/getPriceActualCurrency()/getDateAcct()/getReversalLine_ID()/
/// getReversalDocumentLine()/isSOTrx()/isReversalParent()</c> become the corresponding PascalCase interface members.</para>
/// <para>Generated-base surrogates: <c>getC_InvoiceLine()</c> (a Java generated reference getter the C# generator does
/// not emit) is replaced by the private <see cref="GetC_InvoiceLine"/> load, the substitution already documented by
/// <c>MMatchInv</c>. <c>setC_InvoiceLine_ID(...)</c> (also generated in Java, getter-only here) writes through the public
/// <see cref="PO.Set_ValueOfColumn"/>. <c>invoice.getM_PriceList().getPricePrecision()</c> has no instance getter in the
/// port, so <see cref="GetPricePrecision"/> loads the row through the ported <c>MPriceList.Get</c>;
/// <c>invoice.getC_DocType().getDocBaseType()</c> becomes <c>MDocType.Get(...).DocBaseType</c>,
/// <c>invoiceLine.getParent()</c> is already ported. The generated <c>M_AttributeSetInstance_ID</c> is getter-only, so it is
/// hidden with a settable property to satisfy <see cref="IDocumentLine"/>, as in <c>MMatchInv</c>.</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization); the commented-out
/// <c>setM_CostElement_ID(0)</c> is kept as a comment; <c>setAmt(BigDecimal)</c>/<c>setQty(BigDecimal)</c> generated
/// setters map to the <see cref="Amt"/>/<see cref="Qty"/> properties. Java's unchecked
/// <c>(MInvoiceLine) getC_InvoiceLine()</c> cast is reproduced with <c>!</c> so a missing line fails exactly where Java
/// throws <see cref="NullReferenceException"/> (Java: <c>NullPointerException</c>). The explicit
/// <c>pstmt.close()</c> blocks of <c>getOfInvoiceLine</c> are replaced by <c>using</c> (same observable behaviour).
/// Where Java would throw on a null <c>Amt</c>/<c>Qty</c> the arithmetic coerces them to <c>0m</c>, following the
/// already-ported <c>Doc_Invoice.GetLandedCostPriceActual</c> reproduction of the same Java method.</para>
/// <para>Callers that can now be rebased: <c>Doc_Invoice.GetLandedCostAllocations/GetLandedCostPriceActual</c>,
/// <c>MCostDetail</c>/<c>StandardCostingMethod</c>/<c>AverageInvoiceCostingMethod</c>/<c>AveragePOCostingMethod</c>
/// (which currently reproduce the allocation through <see cref="X_C_LandedCostAllocation"/> rows), and
/// <c>MInvoice.generateCostDetail</c>/<c>MInvoiceLine.allocateLandedCosts</c>, which list
/// <c>MLandedCostAllocation</c> as their remaining gap.</para>
/// </remarks>
public class MLandedCostAllocation : X_C_LandedCostAllocation, IDocumentLine
{
    private MInvoiceLine? invoiceLine = null;
    private MInvoice? invoice = null;

    /// <summary>
    /// Get Cost Allocations for invoice Line.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="C_InvoiceLine_ID">invoice line.</param>
    /// <param name="trxName">trx.</param>
    /// <returns>landed cost alloc.</returns>
    public static MLandedCostAllocation[] getOfInvoiceLine(IDictionary<string, object?> ctx,
        int C_InvoiceLine_ID, string? trxName)
    {
        var list = new List<MLandedCostAllocation>();
        const string Sql = "SELECT * FROM C_LandedCostAllocation WHERE C_InvoiceLine_ID=?";
        try
        {
            using var pstmt = DB.PrepareStatement(Sql, [C_InvoiceLine_ID], trxName);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                list.Add(new MLandedCostAllocation(ctx, rs, trxName));
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, Sql, e);
        }

        return [.. list];
    }

    /// <summary>
    /// Get Landed Cost Allocation.
    /// </summary>
    /// <param name="ioLine">InOutLine.</param>
    /// <param name="costElementId">cost element.</param>
    /// <returns>List MLandedCostAllocation.</returns>
    public static List<MLandedCostAllocation> getOfInOutline(MInOutLine ioLine, int costElementId)
    {
        var whereClause = new StringBuilder();
        whereClause.Append(I_C_LandedCostAllocation.COLUMNNAME_M_InOutLine_ID).Append("=? AND ");
        whereClause.Append(I_C_LandedCostAllocation.COLUMNNAME_M_CostElement_ID).Append("=? ");
        return new Query(ioLine.GetCtx(), Table_Name, whereClause.ToString(), ioLine.Get_TrxName())
            .SetClient_ID()
            .SetParameters(ioLine.M_InOutLine_ID, costElementId)
            .List<MLandedCostAllocation>();
    }

    /// <summary>Logger.</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MLandedCostAllocation));

    /// <summary>
    /// Standard Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="C_LandedCostAllocation_ID">id.</param>
    /// <param name="trxName">trx.</param>
    public MLandedCostAllocation(IDictionary<string, object?> ctx, int C_LandedCostAllocation_ID, string? trxName)
        : base(ctx, C_LandedCostAllocation_ID, trxName)
    {
        if (C_LandedCostAllocation_ID == 0)
        {
            //	setM_CostElement_ID(0);
            Amt = 0m;
            Qty = 0m;
            Base = 0m;
        }
    }

    /// <summary>
    /// Load Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result name.</param>
    /// <param name="trxName">trx.</param>
    public MLandedCostAllocation(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>
    /// Parent Constructor.
    /// </summary>
    /// <param name="parent">parent.</param>
    /// <param name="M_CostElement_ID">cost element.</param>
    public MLandedCostAllocation(MInvoiceLine parent, int M_CostElement_ID)
        : this(parent.GetCtx(), 0, parent.Get_TrxName())
    {
        SetClientOrg(parent);
        Set_ValueOfColumn(COLUMNNAME_C_InvoiceLine_ID, parent.C_InvoiceLine_ID);
        this.M_CostElement_ID = M_CostElement_ID;
    }

    /// <summary>
    /// Set Amt.
    /// </summary>
    /// <param name="Amt">amount.</param>
    /// <param name="precision">precision.</param>
    public void setAmt(double Amt, int precision)
    {
        var bd = (decimal)Amt;
        if (GetScale(bd) > precision)
        {
            bd = Math.Round(bd, precision, MidpointRounding.AwayFromZero);
        }

        this.Amt = bd;
    }

    /// <summary>
    /// Set Allocation Qty (e.g. free products).
    /// </summary>
    /// <param name="Qty">quantity.</param>
    public void setQty(decimal? Qty) => this.Qty = Qty;

    /// <summary>Decimal scale of the value (Java <c>BigDecimal.scale()</c>).</summary>
    /// <param name="value">Value.</param>
    /// <returns>Number of digits after the decimal point.</returns>
    private static int GetScale(decimal value) => (decimal.GetBits(value)[3] >> 16) & 0x7F;

    /// <inheritdoc />
    public string? GetDescription() => null;

    /// <inheritdoc />
    public int M_Locator_ID
    {
        get => 0;
        set
        {
            //	Java: TODO Auto-generated method stub - nothing to do.
        }
    }

    /// <inheritdoc />
    public decimal? GetMovementQty() => Qty;

    /// <inheritdoc />
    public decimal? GetPriceActual()
    {
        var invoiceLine = GetC_InvoiceLine()!;
        var amount = MConversionRate.ConvertBase(GetCtx()
                , Amt
                , GetC_Currency_ID()
                , GetDateAcct()
                , GetC_ConversionType_ID()
                , GetAD_Client_ID()
                , GetAD_Org_ID())
            ?? 0m;
        amount = Math.Round(amount / (Qty ?? 0m),
            GetPricePrecision(invoiceLine.getParent()), MidpointRounding.AwayFromZero);
        if (MDocType.DOCBASETYPE_APCreditMemo.Equals(
                MDocType.Get(GetCtx(), invoiceLine.getParent().C_DocType_ID).DocBaseType))
        {
            return -amount;
        }

        return amount;
    }

    /// <inheritdoc />
    public int GetReversalLine_ID() => 0;

    /// <inheritdoc />
    public bool IsSOTrx() => false;

    /// <summary>Get Accounting Date (from the invoice).</summary>
    /// <returns>Account date.</returns>
    public DateTime? GetDateAcct() => getInvoice().DateAcct;

    /// <summary>Reversal document line (allocations have none).</summary>
    /// <returns>Always <see langword="null"/>.</returns>
    public IDocumentLine? GetReversalDocumentLine() => null;

    /// <inheritdoc />
    public int M_AttributeSetInstanceTo_ID => -1;

    /// <inheritdoc />
    public int M_LocatorTo_ID => -1;

    /// <inheritdoc />
    public int C_DocType_ID => -1;

    /// <summary>Get Document Type (Java <c>getC_DocType_ID</c>).</summary>
    /// <returns>Always -1.</returns>
    public int GetC_DocType_ID() => C_DocType_ID;

    /// <summary>Get Price Actual in the document currency.</summary>
    /// <returns>Price actual currency.</returns>
    public decimal? GetPriceActualCurrency()
    {
        var invoiceLine = getInvoiceLine()!;
        var amount = (Amt ?? 0m) / (Qty ?? 0m);
        amount = Math.Round(amount, GetPricePrecision(invoiceLine.getParent()),
            MidpointRounding.AwayFromZero);
        if (MDocType.DOCBASETYPE_APCreditMemo.Equals(
                MDocType.Get(GetCtx(), invoiceLine.getParent().C_DocType_ID).DocBaseType))
        {
            amount = -amount;
        }

        return amount;
    }

    /// <summary>Get C_Currency_ID (from the invoice).</summary>
    /// <returns>Currency id, or 0.</returns>
    public int GetC_Currency_ID()
    {
        if (getInvoice() is not null)
        {
            return getInvoice().C_Currency_ID;
        }
        else
        {
            return 0;
        }
    }

    /// <inheritdoc />
    public int C_Currency_ID => GetC_Currency_ID();

    /// <summary>Get C_ConversionType_ID (from the invoice).</summary>
    /// <returns>Conversion type id, or 0.</returns>
    public int GetC_ConversionType_ID()
    {
        if (getInvoice() is not null)
        {
            return getInvoice().C_ConversionType_ID;
        }
        else
        {
            return 0;
        }
    }

    /// <inheritdoc />
    public int C_ConversionType_ID => GetC_ConversionType_ID();

    /// <inheritdoc />
    public bool IsReversalParent() => false;

    /// <summary>Set Invoice Line.</summary>
    /// <param name="invoiceLine">invoice line.</param>
    public void setInvoiceLine(MInvoiceLine invoiceLine) => this.invoiceLine = invoiceLine;

    /// <summary>Set Invoice.</summary>
    /// <param name="invoice">invoice.</param>
    public void setInvoice(MInvoice invoice) => this.invoice = invoice;

    /// <summary>Get Invoice Line.</summary>
    /// <returns>Invoice line.</returns>
    public MInvoiceLine? getInvoiceLine()
    {
        setInvoiceLine((invoiceLine ?? GetC_InvoiceLine())!);
        return invoiceLine;
    }

    /// <summary>Get Invoice.</summary>
    /// <returns>Invoice.</returns>
    public MInvoice getInvoice()
    {
        setInvoice(invoice ?? getInvoiceLine()!.getParent());
        return invoice!;
    }

    /// <summary>Java PO navigation <c>getC_InvoiceLine()</c>.</summary>
    /// <returns>The invoice line, or <see langword="null"/> for id 0.</returns>
    private MInvoiceLine? GetC_InvoiceLine()
        => C_InvoiceLine_ID == 0 ? null : new MInvoiceLine(GetCtx(), C_InvoiceLine_ID, Get_TrxName());

    /// <summary>Java <c>invoice.getM_PriceList().getPricePrecision()</c> (no instance getter in the port).</summary>
    /// <param name="invoice">Invoice.</param>
    /// <returns>Price precision.</returns>
    private static int GetPricePrecision(MInvoice invoice)
        => MPriceList.Get(invoice.GetCtx(), invoice.M_PriceList_ID, invoice.Get_TrxName()).PricePrecision;

    /// <inheritdoc />
    public new int M_AttributeSetInstance_ID
    {
        get => Get_ValueAsInt(GetColumnIndex(COLUMNNAME_M_AttributeSetInstance_ID));
        set => Set_ValueOfColumn(COLUMNNAME_M_AttributeSetInstance_ID, value);
    }
}
