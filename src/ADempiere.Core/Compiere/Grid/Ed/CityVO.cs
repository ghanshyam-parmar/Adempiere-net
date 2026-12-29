using System.Text;

namespace Compiere.Grid.Ed;

/// <summary>
/// City value object: the id, name and region of a <c>C_City</c> row. Port of
/// <c>org.compiere.grid.ed.CityVO</c>.
/// </summary>
/// <remarks>
/// <para>The Java class is a tiny immutable value object with four <c>public final</c> fields, a hand-written
/// <c>equals</c>/<c>hashCode</c> pair and a display <c>toString</c>. The port keeps the values, the equality contract and
/// the display text; it is the value type <c>CityAutoCompleter</c> (not ported yet) lists in its auto-completion box.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>public final</c> fields → get-only properties with the same names, assigned in the constructor: the same
/// immutability, and the same public surface the Java callers read (<c>item.C_City_ID</c>, <c>item.CityName</c>, …).</item>
/// <item><c>String</c> → <see cref="string"/>; the Java fields are not annotated, so the port declares
/// <see cref="CityName"/>/<see cref="RegionName"/> nullable and keeps the Java null handling in <c>equals</c>,
/// <c>hashCode</c> and <c>toString</c> (a null name contributes 0 to the hash and is skipped in the display text).</item>
/// <item><c>String.hashCode()</c> → <see cref="string.GetHashCode()"/>: Java's exact hash numbers are JVM-specific, so only
/// Java's combination rule (prime 31, seed 1, city id, region id, city name, region name) is reproduced — equal objects
/// still hash equally, which is the contract <c>hashCode</c> promises.</item>
/// <item><c>getClass() != obj.getClass()</c> → the <see cref="object.GetType"/> comparison below, so — exactly as in Java —
/// an instance of a derived type is never equal to a <see cref="CityVO"/>.</item>
/// <item><c>StringBuffer</c> → <see cref="StringBuilder"/>; <c>String.equals</c> → <see cref="string.Equals(string,string)"/>
/// with <see cref="StringComparison.Ordinal"/> (Java's <c>String.equals</c> is an ordinal comparison).</item>
/// </list>
/// </remarks>
public class CityVO
{
    /// <summary>Creates the value object (Java <c>CityVO(int, String, int, String)</c>).</summary>
    /// <param name="city_ID">the <c>C_City_ID</c>.</param>
    /// <param name="cityName">the city name.</param>
    /// <param name="region_ID">the <c>C_Region_ID</c>.</param>
    /// <param name="regionName">the region name (may be <see langword="null"/> when the city has no region).</param>
    public CityVO(int city_ID, string? cityName, int region_ID, string? regionName)
    {
        C_City_ID = city_ID;
        CityName = cityName;
        C_Region_ID = region_ID;
        RegionName = regionName;
    }

    /// <summary>The <c>C_City_ID</c> (Java <c>public final int C_City_ID</c>).</summary>
    public int C_City_ID { get; }

    /// <summary>The city name (Java <c>public final String CityName</c>).</summary>
    public string? CityName { get; }

    /// <summary>The <c>C_Region_ID</c> (Java <c>public final int C_Region_ID</c>).</summary>
    public int C_Region_ID { get; }

    /// <summary>The region name (Java <c>public final String RegionName</c>).</summary>
    public string? RegionName { get; }

    /// <summary>
    /// Value hash: the two ids and the two names combined with Java's prime-31 rule (Java <c>hashCode</c>).
    /// </summary>
    /// <returns>the hash code.</returns>
    public override int GetHashCode()
    {
        const int prime = 31;
        var result = 1;
        result = (prime * result) + C_City_ID;
        result = (prime * result) + C_Region_ID;
        result = (prime * result) + (CityName?.GetHashCode() ?? 0);
        result = (prime * result) + (RegionName?.GetHashCode() ?? 0);
        return result;
    }

    /// <summary>
    /// Value equality over the two ids and the two names (Java <c>equals</c>).
    /// </summary>
    /// <param name="obj">the object to compare with.</param>
    /// <returns><see langword="true"/> when the other object is a <see cref="CityVO"/> with the same four values.</returns>
    public override bool Equals(object? obj)
    {
        if (ReferenceEquals(this, obj))
        {
            return true;
        }

        if (obj is null)
        {
            return false;
        }

        //	Java: getClass() != obj.getClass().
        if (GetType() != obj.GetType())
        {
            return false;
        }

        var other = (CityVO)obj;
        if (C_City_ID != other.C_City_ID)
        {
            return false;
        }

        if (C_Region_ID != other.C_Region_ID)
        {
            return false;
        }

        if (CityName is null)
        {
            if (other.CityName is not null)
            {
                return false;
            }
        }
        else if (!CityName.Equals(other.CityName, StringComparison.Ordinal))
        {
            return false;
        }

        if (RegionName is null)
        {
            if (other.RegionName is not null)
            {
                return false;
            }
        }
        else if (!RegionName.Equals(other.RegionName, StringComparison.Ordinal))
        {
            return false;
        }

        return true;
    }

    /// <summary>
    /// Display text: the city name, followed by the region in parentheses when one is known (Java <c>toString</c>).
    /// </summary>
    /// <returns>the display text.</returns>
    public override string ToString()
    {
        var sb = new StringBuilder();
        if (CityName is not null)
        {
            _ = sb.Append(CityName);
        }

        if (RegionName is not null)
        {
            _ = sb.Append(" (").Append(RegionName).Append(')');
        }

        return sb.ToString();
    }
}
