namespace Compiere.Util;

/// <summary>
/// Helper for building a hash code, modelled on Apache Commons' builder.
/// Port of <c>org.compiere.util.HashcodeBuilder</c>.
/// </summary>
/// <remarks>
/// Java appends <c>value.hashCode()</c>; the port uses <see cref="object.GetHashCode"/>, so values are only
/// comparable within one runtime (as with any .NET hash code).
/// </remarks>
public class HashcodeBuilder
{
    private const int Prime = 31;

    private int hashcode;

    /// <summary>Appends <paramref name="value"/> to the hash.</summary>
    public HashcodeBuilder Append(object? value)
    {
        hashcode = (Prime * hashcode) + (value is null ? 0 : value.GetHashCode());
        return this;
    }

    /// <summary>Appends a map, optionally treating an empty map as null.</summary>
    public HashcodeBuilder Append(System.Collections.IDictionary? map, bool handleEmptyAsNull)
    {
        if (handleEmptyAsNull && (map is null || map.Count == 0))
        {
            return Append((object?)null);
        }

        return Append(map);
    }

    /// <summary>Returns the hash built so far.</summary>
    public int ToHashcode() => hashcode;
}
