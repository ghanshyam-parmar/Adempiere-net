using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Distribution run detail line (temporary allocation row).
/// Port of <c>org.compiere.model.MDistributionRunDetail</c>.
/// </summary>
public class MDistributionRunDetail : X_T_DistributionRunDetail
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MDistributionRunDetail));

    private int m_precision;

    /// <summary>Loads a distribution run detail by ID.</summary>
    public MDistributionRunDetail(IDictionary<string, object?> ctx, int tDistributionRunDetailId, string? trxName = null)
        : base(ctx, tDistributionRunDetailId, trxName)
    {
    }

    /// <summary>Creates a detail line from the current reader row.</summary>
    public MDistributionRunDetail(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Returns the detail lines of a distribution run.</summary>
    public static MDistributionRunDetail[] Get(IDictionary<string, object?> ctx, int mDistributionRunId,
        bool orderBp, string? trxName)
    {
        var sql = "SELECT * FROM T_DistributionRunDetail WHERE M_DistributionRun_ID=? ";
        sql += orderBp
            ? "ORDER BY C_BPartner_ID, C_BPartner_Location_ID"
            : "ORDER BY M_DistributionRunLine_ID";

        var list = new List<MDistributionRunDetail>();
        try
        {
            using var statement = DB.PrepareStatement(sql, new object?[] { mDistributionRunId }, trxName);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new MDistributionRunDetail(ctx, reader, trxName));
            }
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, sql, ex);
        }

        return [.. list];
    }

    /// <summary>Rounds the quantities to the given precision and saves when changed.</summary>
    public void Round(int precision)
    {
        var dirty = false;
        m_precision = precision;

        var min = MinQty ?? 0m;
        if (DecimalScale(min) > m_precision)
        {
            MinQty = Math.Round(min, m_precision, MidpointRounding.AwayFromZero);
            dirty = true;
        }

        var qty = Qty ?? 0m;
        if (DecimalScale(qty) > m_precision)
        {
            Qty = Math.Round(qty, m_precision, MidpointRounding.AwayFromZero);
            dirty = true;
        }

        if (dirty)
        {
            Save();
        }
    }

    /// <summary>Whether the quantity can be adjusted (above the minimum).</summary>
    public bool IsCanAdjust() => (Qty ?? 0m) > (MinQty ?? 0m);

    /// <summary>The actual allocation (the greater of quantity and minimum).</summary>
    public decimal GetActualAllocation()
    {
        var qty = Qty ?? 0m;
        return qty > (MinQty ?? 0m) ? qty : MinQty ?? 0m;
    }

    /// <summary>Adjusts the quantity by the difference, returning the unallocated remainder.</summary>
    public decimal AdjustQty(decimal difference)
    {
        var diff = Math.Round(difference, m_precision, MidpointRounding.AwayFromZero);
        var qty = Qty ?? 0m;
        var max = (MinQty ?? 0m) - qty;
        var remaining = 0m;

        if (max > diff) // diff+max are negative
        {
            remaining = diff - max;
            Qty = qty + max;
        }
        else
        {
            Qty = qty + diff;
        }

        Log.Fine("Qty=" + qty + ", Min=" + MinQty + ", Max=" + max + ", Diff=" + diff
                 + ", newQty=" + Qty + ", Remaining=" + remaining);
        return remaining;
    }

    /// <inheritdoc />
    public override string ToString()
        => "MDistributionRunDetail[" + GetID()
           + ";M_DistributionListLine_ID=" + Get_ValueAsInt(GetColumnIndex("M_DistributionListLine_ID"))
           + ";Qty=" + Qty
           + ";Ratio=" + Ratio
           + ";MinQty=" + MinQty
           + "]";

    /// <summary>The number of decimal places of a decimal value.</summary>
    private static int DecimalScale(decimal value) => (decimal.GetBits(value)[3] >> 16) & 0x7F;
}
