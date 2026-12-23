using System.Globalization;

namespace Compiere.Util;

/// <summary>
/// Comparator wrapper used to sort table rows by a column.
/// Port of <c>org.compiere.util.MSort</c>.
/// </summary>
/// <remarks>
/// Java implements raw <c>Comparator</c>; the port implements <see cref="IComparer{T}"/> over
/// <see cref="object"/>. String comparison uses a locale-sensitive collator created from the login language, as in
/// Java, so results differ from ordinal comparison. <c>equals</c> compares <c>data</c> by reference and ignores
/// <c>index</c>, exactly as in Java.
/// </remarks>
public sealed class MSort : IComparer<object?>
{
    private int multiplier = 1; // Ascending by default.
    private readonly StringComparer collator;

    /// <summary>Creates a sort entry.</summary>
    public MSort(int newIndex, object? newData)
    {
        index = newIndex;
        data = newData;

        // Create a string collator for the login language.
        collator = StringComparer.Create(Language.GetLoginLanguage().GetLocale(), ignoreCase: false);
    }

    /// <summary>Direct access index.</summary>
    public readonly int index;

    /// <summary>The data.</summary>
    public readonly object? data;

    /// <summary>Sorts ascending when <paramref name="ascending"/> is true, descending otherwise.</summary>
    public void SetSortAsc(bool ascending) => multiplier = ascending ? 1 : -1;

    /// <inheritdoc />
    public int Compare(object? o1, object? o2)
    {
        // Get objects to compare.
        var cmp1 = o1 is MSort ms1 ? ms1.data : o1;
        if (cmp1 is NamePair namePair1)
        {
            cmp1 = namePair1.Name;
        }

        var cmp2 = o2 is MSort ms2 ? ms2.data : o2;
        if (cmp2 is NamePair namePair2)
        {
            cmp2 = namePair2.Name;
        }

        // Comparing null values.
        if (cmp1 is null)
        {
            return cmp2 is null ? 0 : -1 * multiplier;
        }

        if (cmp2 is null)
        {
            return 1 * multiplier;
        }

        // Compare different data types.
        if (cmp1 is string && cmp2 is string)
        {
            return collator.Compare((string)cmp1, (string)cmp2) * multiplier;
        }

        if (cmp1 is DateTime timestamp1 && cmp2 is DateTime timestamp2)
        {
            return timestamp1.CompareTo(timestamp2) * multiplier;
        }

        if (cmp1 is decimal bigDecimal1 && cmp2 is decimal bigDecimal2)
        {
            return bigDecimal1.CompareTo(bigDecimal2) * multiplier;
        }

        if (cmp1 is int integer1 && cmp2 is int integer2)
        {
            return integer1.CompareTo(integer2) * multiplier;
        }

        if (cmp1 is double double1 && cmp2 is double double2)
        {
            return double1.CompareTo(double2) * multiplier;
        }

        // Convert to string value.
        return collator.Compare(
            Convert.ToString(cmp1, CultureInfo.InvariantCulture) ?? "",
            Convert.ToString(cmp2, CultureInfo.InvariantCulture) ?? "") * multiplier;
    }

    /// <inheritdoc />
    public override bool Equals(object? obj)
        => obj is MSort ms && ReferenceEquals(data, ms.data);

    /// <inheritdoc />
    public override int GetHashCode() => data?.GetHashCode() ?? 0;

    /// <inheritdoc />
    public override string ToString() => $"MSort[Index={index},Data={data}]";
}
