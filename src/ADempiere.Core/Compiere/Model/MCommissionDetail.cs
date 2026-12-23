using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model.Cost;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Commission run amount detail.
/// Port of <c>org.compiere.model.MCommissionDetail</c> (327 lines).
/// </summary>
/// <remarks>
/// <para>Java -&gt; C# substitutions: <c>java.util.Properties</c> -&gt;
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> -&gt; <see cref="DbDataReader"/>; <c>java.sql.PreparedStatement</c> -&gt;
/// <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?)"/>; <c>java.math.BigDecimal</c> -&gt;
/// <see cref="decimal"/>?; <c>java.sql.Timestamp</c> -&gt; <see cref="DateTime"/>?; <c>Env.ZERO</c>/<c>Env.ONE</c>/
/// <c>Env.ONEHUNDRED</c> -&gt; <c>0m</c>/<c>1m</c>/<c>100m</c>; <c>java.math.MathContext.DECIMAL128</c> -&gt; plain
/// <see cref="decimal"/> division; <c>RoundingMode.HALF_UP</c> -&gt;
/// <see cref="MidpointRounding.AwayFromZero"/>; <c>saveEx</c>/<c>deleteEx</c> -&gt; <see cref="PO.SaveEx()"/>.</para>
/// <para><c>MCurrency.getStdPrecision(..., MClient.get(ctx).getC_Currency_ID())</c>: the ported
/// <see cref="MClient"/> slice has no <c>GetC_Currency_ID</c> (Java delegates to <c>MClientInfo</c>), so
/// <see cref="MClientInfo.GetC_Currency_ID"/> is called directly.</para>
/// <para>Java computes <c>actualQty</c> in <c>calculateCommission</c> but never stores it (same in Java); it is kept
/// line for line.</para>
/// <para><c>correctForRMA</c> is <c>protected</c> in Java and called from <c>MCommissionRun</c> only because both live
/// in the same package; C# has no package access, so it is public here.</para>
/// <para><c>C_CommissionAmt_ID</c>/<c>C_OrderLine_ID</c>/<c>C_InvoiceLine_ID</c> are read-only on the generated
/// class, so the Java setters become <c>PO.set_Value</c> calls on the same instance (or on the copy, same class).</para>
/// </remarks>
public class MCommissionDetail : X_C_CommissionDetail
{
    /// <summary>Static logger.</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MCommissionDetail));

    /// <summary>Parent commission amount.</summary>
    private MCommissionAmt? parent;

    /// <summary>Default constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="cCommissionDetailId">Commission detail id or 0.</param>
    /// <param name="trxName">Transaction.</param>
    public MCommissionDetail(IDictionary<string, object?> ctx, int cCommissionDetailId, string? trxName = null)
        : base(ctx, cCommissionDetailId, trxName)
    {
        //
        if (cCommissionDetailId == -1)
        {
            cCommissionDetailId = 0;
        }

        if (cCommissionDetailId == 0)
        {
            ActualAmt = 0m;
            ActualQty = 0m;
            ConvertedAmt = 0m;
        }

        s_log.Fine(ToString());
    }	//	MCommissionDetail

    /// <summary>Parent constructor.</summary>
    /// <param name="amt">Commission amount.</param>
    /// <param name="cCurrencyId">Currency.</param>
    /// <param name="amtValue">Amount.</param>
    /// <param name="qty">Quantity.</param>
    public MCommissionDetail(MCommissionAmt amt, int cCurrencyId, decimal? amtValue, decimal? qty)
        : base(amt.GetCtx(), 0, amt.Get_TrxName())
    {
        SetClientOrg(amt);
        Set_Value(COLUMNNAME_C_CommissionAmt_ID, amt.C_CommissionAmt_ID);
        C_Currency_ID = cCurrencyId;
        ActualAmt = amtValue;
        ActualQty = qty;
        ConvertedAmt = 0m;
        parent = amt;
    }	//	MCommissionDetail

    /// <summary>Load constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="reader">Current row.</param>
    /// <param name="trxName">Transaction.</param>
    public MCommissionDetail(IDictionary<string, object?> ctx, DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }	//	MCommissionDetail

    /// <summary>Set the line ids.</summary>
    /// <param name="cOrderLineId">Order line, or 0.</param>
    /// <param name="cInvoiceLineId">Invoice line, or 0.</param>
    public void SetLineIDs(int cOrderLineId, int cInvoiceLineId)
    {
        if (cOrderLineId != 0)
        {
            Set_Value(COLUMNNAME_C_OrderLine_ID, cOrderLineId);
        }

        if (cInvoiceLineId != 0)
        {
            Set_Value(COLUMNNAME_C_InvoiceLine_ID, cInvoiceLineId);
        }
    }	//	setLineIDs

    /// <summary>Set the converted amount using the rate of <paramref name="date"/>.</summary>
    /// <param name="date">Date for conversion.</param>
    public void SetConvertedAmt(DateTime? date)
    {
        var amt = MConversionRate.ConvertBase(GetCtx(),
            ActualAmt, C_Currency_ID, date, 0, //	type
            GetAD_Client_ID(), GetAD_Org_ID());
        if (amt is not null)
        {
            ConvertedAmt = amt;
        }
    }	//	setConvertedAmt

    /// <summary>Calculate the commission for the line.</summary>
    public void CalculateCommission()
    {
        var parentAmt = GetParent();
        if (parentAmt.C_CommissionAmt_ID <= 0
            || parentAmt.C_CommissionLine_ID <= 0)
        {
            return;
        }

        //	Scale
        var stdPrecision = MCurrency.GetStdPrecision(GetCtx(), MClientInfo.Get(GetCtx()).GetC_Currency_ID());
        //	Calculate
        var commissionLine = new MCommissionLine(GetCtx(), parentAmt.C_CommissionLine_ID, Get_TrxName());
        //	Java's "if (convertedAmt == null) convertedAmt = Env.ZERO" is folded into the null-coalescing below.
        var convertedAmt = ConvertedAmt ?? 0m;
        var commissionAmt = ConvertedAmt ?? 0m;
        var actualQty = ActualQty ?? 0m;
        //	Qty
        actualQty -= commissionLine.QtySubtract ?? 0m;
        if (commissionLine.IsPositiveOnly == "Y" && actualQty < 0)
        {
            actualQty = 0m;
        }

        actualQty *= commissionLine.QtyMultiplier ?? 0m;
        //	Commission Amount
        commissionAmt -= commissionLine.AmtSubtract ?? 0m;
        if (commissionLine.IsPositiveOnly == "Y" && commissionAmt < 0)
        {
            commissionAmt = 0m;
        }

        //	Validate Max Percentage
        var maxPercentage = parentAmt.MaxPercentage;
        var percentage = parentAmt.Percentage;
        if (maxPercentage is { } maxPct
            && maxPct != 0m
            && percentage is { } pct
            && pct > maxPct)
        {
            //	Go to Forecast
            commissionAmt = commissionAmt * (1m / pct) * 100m;
            commissionAmt = commissionAmt * (maxPct / 100m);
        }

        commissionAmt *= commissionLine.GetAmtMultiplier() ?? 0m;
        //	Scale: Java only re-scales when BigDecimal.scale() exceeds the currency precision; decimal has no scale,
        //	and Math.Round with more digits than the value carries is a no-op, so rounding unconditionally is equivalent.
        commissionAmt = Math.Round(commissionAmt, stdPrecision, MidpointRounding.AwayFromZero);
        //	Set Commission
        CommissionAmt = commissionAmt;
    }

    /// <summary>Get the parent, instantiating it when needed.</summary>
    /// <returns>The parent commission amount.</returns>
    private MCommissionAmt GetParent()
    {
        var amt = parent;
        if (amt is null)
        {
            amt = new MCommissionAmt(GetCtx(), C_CommissionAmt_ID, Get_TrxName());
            parent = amt;
        }

        //	Default return
        return amt;
    }

    /// <inheritdoc />
    protected override bool AfterSave(bool newRecord, bool success)
    {
        if (!newRecord)
        {
            UpdateAmtHeader();
        }

        return success;
    }	//	afterSave

    /// <inheritdoc />
    protected override bool AfterDelete(bool success)
    {
        if (success)
        {
            UpdateAmtHeader();
        }

        return success;
    }	//	afterDelete

    /// <summary>Update the amount header.</summary>
    private void UpdateAmtHeader()
    {
        var amt = new MCommissionAmt(GetCtx(), C_CommissionAmt_ID, Get_TrxName());
        amt.UpdateCommissionAmount();
        amt.SaveEx();
    }	//	updateAmtHeader

    /// <summary>Find the commission detail objects already created for an invoice line.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="clientId">Client.</param>
    /// <param name="cInvoiceLineId">Invoice line.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>Quantity of items returned.</returns>
    public static List<MCommissionDetail> GetAlreadyProcessedCommissionDetails(IDictionary<string, object?> ctx,
        int clientId, int cInvoiceLineId, string? trxName)
    {
        var commissionDetails = new List<MCommissionDetail>();
        var sql = new StringBuilder();

        sql.Append("SELECT cd.C_CommissionDetail_ID "
                   + " FROM C_CommissionDetail cd "
                   + " INNER JOIN C_CommissionAmt ca on(cd.c_commissionamt_id=ca.c_commissionamt_id) "
                   + " INNER JOIN C_CommissionRun cr on(ca.c_commissionrun_id=cr.c_commissionrun_id) "
                   + " WHERE cd.C_InvoiceLine_ID=" + cInvoiceLineId
                   + " AND cr.DocStatus IN ('CL','CO')"
                   + " AND cr.AD_Client_ID = ? "
                   + " ORDER BY cd.C_CommissionDetail_ID ");

        try
        {
            using var statement = DB.PrepareStatement(sql.ToString(), new object?[] { clientId }, trxName);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                var cd = new MCommissionDetail(ctx, reader.GetInt32(0), trxName);
                commissionDetails.Add(cd);
            }
        }
        catch (Exception e)
        {
            throw new AdempiereException("System Error: " + e.Message, e);
        }

        return commissionDetails;
    }  // commissionsAlreadyCalculated

    /*--------------------------------------------------------------------------
     * Copy existing Definition of Commission Detail
     * @param ctx Properties
     * @param fromCommissionDetail old Commission Detail
     * @param trxName
     * @return Coped instance of original Commission Detail
     --------------------------------------------------------------------------*/

    /// <summary>Copy an existing commission detail definition.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="fromCommissionDetail">Old commission detail.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>Copied instance of the original commission detail.</returns>
    public static MCommissionDetail Copy(IDictionary<string, object?> ctx, MCommissionDetail fromCommissionDetail,
        string? trxName)
    {
        var toCommissionDetail = new MCommissionDetail(ctx, 0, trxName);

        toCommissionDetail.SetClientOrg(fromCommissionDetail.GetAD_Client_ID(), fromCommissionDetail.GetAD_Org_ID());
        toCommissionDetail.Set_Value(COLUMNNAME_C_CommissionAmt_ID, fromCommissionDetail.C_CommissionAmt_ID);
        toCommissionDetail.C_Currency_ID = fromCommissionDetail.C_Currency_ID;
        toCommissionDetail.ActualAmt = fromCommissionDetail.ActualAmt;
        toCommissionDetail.ActualQty = fromCommissionDetail.ActualQty;
        toCommissionDetail.ConvertedAmt = fromCommissionDetail.ConvertedAmt;
        toCommissionDetail.Info = fromCommissionDetail.Info;
        toCommissionDetail.Reference = fromCommissionDetail.Reference;
        toCommissionDetail.Set_Value(COLUMNNAME_C_OrderLine_ID, fromCommissionDetail.C_OrderLine_ID);
        toCommissionDetail.Set_Value(COLUMNNAME_C_InvoiceLine_ID, fromCommissionDetail.C_InvoiceLine_ID);
        toCommissionDetail.IsActive = fromCommissionDetail.IsActive == "Y" ? "Y" : "N";
        return toCommissionDetail;
    } // copy

    /// <summary>Correct the commission detail for an RMA corresponding to the invoice line.</summary>
    /// <param name="qtyReturned">Quantity returned in former RMAs.</param>
    /// <remarks>Java declares this <c>protected</c>; it is public here because the caller
    /// (<c>MCommissionRun</c>) is a different class in C# (see the type remarks).</remarks>
    public void CorrectForRMA(decimal? qtyReturned)
    {
        // Get commissions paid in the past for this Invoice Line
        var oldCommissionDetails = GetAlreadyProcessedCommissionDetails(GetCtx(), GetAD_Client_ID(),
            C_InvoiceLine_ID, Get_TrxName());

        // Add commissions paid in the past for this Invoice Line
        foreach (var oldCommissionDetail in oldCommissionDetails)
        {
            ActualAmt = (ActualAmt ?? 0m) + (oldCommissionDetail.ActualAmt ?? 0m);
            ActualQty = (ActualQty ?? 0m) + (oldCommissionDetail.ActualQty ?? 0m);
            ConvertedAmt = (ConvertedAmt ?? 0m) + (oldCommissionDetail.ConvertedAmt ?? 0m);
            Info = Info
                   + Msg.Translate(Env.GetAD_Language(GetCtx()), "Commission")
                   + ": " + oldCommissionDetail.Info + ", ";
        }

        // Proportional overall commission reduction: there is no distinction among the different commissions paid
        // (too complex)
        var percentage = 1m;
        var actualQty = ActualQty ?? 0m;
        if (qtyReturned is { } qty && actualQty > qty)
        {
            percentage = Math.Round(qty / actualQty, 4, MidpointRounding.AwayFromZero);
        }

        // all negated
        ActualAmt = -Math.Round((ActualAmt ?? 0m) * percentage, 2, MidpointRounding.AwayFromZero);
        ActualQty = -Math.Round((ActualQty ?? 0m) * percentage, 2, MidpointRounding.AwayFromZero);
        ConvertedAmt = -Math.Round((ConvertedAmt ?? 0m) * percentage, 2, MidpointRounding.AwayFromZero);
    }  // correctForRMA
}	//	MCommissionDetail
