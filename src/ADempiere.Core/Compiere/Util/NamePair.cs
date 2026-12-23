namespace Compiere.Util;

/// <summary>
/// Base type of the display pairs (id + name) used by lookups and grids.
/// Port of <c>org.compiere.util.NamePair</c>.
/// </summary>
/// <remarks>
/// Java implements both <c>Comparator&lt;Object&gt;</c> and raw <c>Comparable</c>; the port implements
/// <see cref="IComparable"/> and <see cref="IComparer{T}"/>. Comparison is <c>String.compareTo</c> on
/// <see cref="ToString()"/>, i.e. ordinal.
/// </remarks>
public abstract class NamePair : IComparable, IComparer<object?>
{
    private readonly string name;

    /// <summary>Creates the pair.</summary>
    /// <param name="name">Display name; <see langword="null"/> is stored as the empty string.</param>
    protected NamePair(string? name) => this.name = name ?? "";

    /// <summary>The display name (Java's <c>getName()</c>).</summary>
    public string Name => name;

    /// <summary>Returns the key or value as a string; <see langword="null"/> when the pair has none.</summary>
    public abstract string? GetID();

    /// <inheritdoc />
    public int Compare(object? o1, object? o2)
        => string.CompareOrdinal(o1?.ToString() ?? "", o2?.ToString() ?? "");

    /// <inheritdoc />
    public int CompareTo(object? o) => Compare(this, o);

    /// <summary>Returns the display name.</summary>
    public override string ToString() => name;

    /// <summary>Returns the detail representation, <c>ID=Name</c>.</summary>
    public virtual string ToStringX() => GetID() + "=" + name;
}
