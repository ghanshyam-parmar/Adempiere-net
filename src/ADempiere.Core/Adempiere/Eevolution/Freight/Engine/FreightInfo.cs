namespace Adempiere.Eevolution.Freight.Engine;

/// <summary>
/// Freight information from the freight engine: the freight reference, the rate applied and the amount calculated.
/// Port of <c>org.eevolution.freight.engine.FreightInfo</c> (95 Java lines).
/// </summary>
public class FreightInfo
{
    /// <summary>Freight reference (Java <c>freightId</c>).</summary>
    private int freightId;

    /// <summary>Freight rate applied (Java <c>freightRate</c>).</summary>
    private decimal freightRate;

    /// <summary>Freight amount calculated (Java <c>freightAmount</c>).</summary>
    private decimal freightAmount;

    /// <summary>Default constructor with a zero instance for values (Java <c>FreightInfo()</c>).</summary>
    public FreightInfo()
    {
        freightRate = 0m;
        freightAmount = 0m;
    }

    /// <summary>The freight reference.</summary>
    /// <returns>the freight id.</returns>
    public int GetFreightId() => freightId;

    /// <summary>Sets the freight reference.</summary>
    /// <param name="freightId">the freight id.</param>
    /// <returns>this instance.</returns>
    public FreightInfo WithFreightId(int freightId)
    {
        this.freightId = freightId;
        return this;
    }

    /// <summary>The freight rate.</summary>
    /// <returns>the rate.</returns>
    public decimal GetFreightRate() => freightRate;

    /// <summary>Sets the freight rate.</summary>
    /// <param name="freightRate">the rate.</param>
    /// <returns>this instance.</returns>
    public FreightInfo WithFreightRate(decimal freightRate)
    {
        this.freightRate = freightRate;
        return this;
    }

    /// <summary>The freight amount.</summary>
    /// <returns>the amount.</returns>
    public decimal GetFreightAmount() => freightAmount;

    /// <summary>Sets the freight amount.</summary>
    /// <param name="freightAmount">the amount.</param>
    /// <returns>this instance.</returns>
    public FreightInfo WithFreightAmount(decimal freightAmount)
    {
        this.freightAmount = freightAmount;
        return this;
    }

    /// <inheritdoc />
    public override string ToString()
        => "FreightInfo [freightId=" + freightId + ", freightRate=" + freightRate + ", freightAmount=" + freightAmount + "]";
}
