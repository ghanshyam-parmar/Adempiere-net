using Adempiere.Core.Domains.Models;
using Compiere.Model.Product;

namespace Compiere.Model;

/// <summary>
/// Distribution-run line with the allocation quantities computed by <c>MDistributionRun</c>.
/// Port of <c>org.compiere.model.MDistributionRunLine</c>.
/// </summary>
public class MDistributionRunLine : X_M_DistributionRunLine
{
    private MProduct? m_product;
    private decimal? m_actualQty;
    private decimal? m_actualMin;
    private decimal? m_actualAllocation;
    private decimal? m_lastDifference;
    private decimal? m_maxAllocation;

    /// <summary>Loads a distribution-run line by ID.</summary>
    public MDistributionRunLine(IDictionary<string, object?> ctx, int mDistributionRunLineId,
        string? trxName = null)
        : base(ctx, mDistributionRunLineId, trxName)
    {
    }

    /// <summary>Creates a distribution-run line from the current reader row.</summary>
    public MDistributionRunLine(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader,
        string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>The actual quantity.</summary>
    public decimal? GetActualQty() => m_actualQty;

    /// <summary>Adds to the actual quantity.</summary>
    public void AddActualQty(decimal? add) => m_actualQty = (m_actualQty ?? 0m) + (add ?? 0m);

    /// <summary>The actual minimum.</summary>
    public decimal? GetActualMin() => m_actualMin;

    /// <summary>Adds to the actual minimum.</summary>
    public void AddActualMin(decimal? add) => m_actualMin = (m_actualMin ?? 0m) + (add ?? 0m);

    /// <summary>Whether the actual minimum exceeds the total quantity.</summary>
    public bool IsActualMinGtTotal() => (m_actualMin ?? 0m) > (TotalQty ?? 0m);

    /// <summary>The actual allocation.</summary>
    public decimal? GetActualAllocation() => m_actualAllocation;

    /// <summary>Adds to the actual allocation.</summary>
    public void AddActualAllocation(decimal? add) => m_actualAllocation = (m_actualAllocation ?? 0m) + (add ?? 0m);

    /// <summary>Whether the actual allocation equals the total quantity.</summary>
    public bool IsActualAllocationEqTotal() => (m_actualAllocation ?? 0m) == (TotalQty ?? 0m);

    /// <summary>The difference between the total quantity and the actual allocation.</summary>
    public decimal? GetActualAllocationDiff() => (TotalQty ?? 0m) - (m_actualAllocation ?? 0m);

    /// <summary>The last difference.</summary>
    public decimal? GetLastDifference() => m_lastDifference;

    /// <summary>Sets the last difference.</summary>
    public void SetLastDifference(decimal? difference) => m_lastDifference = difference;

    /// <summary>The maximum allocation.</summary>
    public decimal? GetMaxAllocation() => m_maxAllocation;

    /// <summary>Sets the maximum allocation when larger (or when forced).</summary>
    public void SetMaxAllocation(decimal? max, bool set)
    {
        if (set || (max ?? 0m) > (m_maxAllocation ?? 0m))
        {
            m_maxAllocation = max;
        }
    }

    /// <summary>Resets the computed quantities.</summary>
    public void ResetCalculations()
    {
        m_actualQty = 0m;
        m_actualMin = 0m;
        m_actualAllocation = 0m;
        // m_lastDifference = 0m;
        m_maxAllocation = 0m;
    }

    /// <summary>The product of the line, or <see langword="null"/>.</summary>
    public MProduct? GetProduct()
    {
        m_product ??= MProduct.Get(GetCtx(), Get_ValueAsInt(GetColumnIndex("M_Product_ID")));
        return m_product;
    }

    /// <summary>The UOM precision of the product.</summary>
    public int GetUOMPrecision() => GetProduct()?.GetUOMPrecision() ?? 0;

    /// <inheritdoc />
    public override string ToString() => "MDistributionRunLine[" + GetID() + "-" + GetInfo() + "]";

    /// <summary>The line's computed values as text.</summary>
    public string GetInfo()
        => "Line=" + Get_ValueAsInt(GetColumnIndex("Line"))
           + ",TotalQty=" + TotalQty
           + ",SumMin=" + GetActualMin()
           + ",SumQty=" + GetActualQty()
           + ",SumAllocation=" + GetActualAllocation()
           + ",MaxAllocation=" + GetMaxAllocation()
           + ",LastDiff=" + GetLastDifference();
}
