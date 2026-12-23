using Compiere.Util;

namespace Adempiere.Engine;

/// <summary>
/// Quantity/price/percentage component of a cost calculation.
/// Port of <c>org.adempiere.engine.CostComponent</c>.
/// </summary>
public class CostComponent
{
    /// <summary>The quantity.</summary>
    public decimal qty;

    /// <summary>The actual price.</summary>
    public decimal priceActual;

    private int scale = 4;
    private decimal percent;

    /// <summary>Creates a cost component.</summary>
    public CostComponent(decimal qty, decimal priceActual)
    {
        this.qty = qty;
        this.priceActual = priceActual;
    }

    /// <summary>The amount (qty × price, optionally scaled by the percentage).</summary>
    public decimal GetAmount()
    {
        var amt = qty * priceActual;
        if (percent != 0m)
        {
            amt *= percent;
            amt = Math.Round(amt / 100m, scale, MidpointRounding.AwayFromZero);
        }

        if (DecimalScale(amt) > scale)
        {
            amt = Math.Round(amt, scale, MidpointRounding.AwayFromZero);
        }

        return amt;
    }

    /// <summary>The quantity.</summary>
    public decimal GetQty() => qty;

    /// <summary>The decimal scale.</summary>
    public int GetScale() => scale;

    /// <summary>Sets the decimal scale.</summary>
    public void SetScale(int scale) => this.scale = scale;

    /// <summary>The percentage.</summary>
    public decimal GetPercent() => percent;

    /// <summary>Sets the percentage.</summary>
    public void SetPercent(decimal percent) => this.percent = percent;

    /// <inheritdoc />
    public override string ToString() => "qty=" + qty + ", price=" + priceActual + ", percentage=" + percent;

    /// <summary>The same component with a negated quantity.</summary>
    public CostComponent ReverseQty()
    {
        var cc = new CostComponent(-qty, priceActual);
        cc.SetPercent(GetPercent());
        cc.SetScale(GetScale());
        return cc;
    }

    private static int DecimalScale(decimal value) => (decimal.GetBits(value)[3] >> 16) & 0xFF;
}
