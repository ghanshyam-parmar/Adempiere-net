namespace Compiere.Util;

/// <summary>
/// String value / display name pair.
/// Port of <c>org.compiere.util.ValueNamePair</c>.
/// </summary>
public sealed class ValueNamePair : NamePair
{
    /// <summary>The empty pair.</summary>
    public static readonly ValueNamePair EMPTY = new("", "");

    private readonly string value;

    /// <summary>Creates the pair.</summary>
    /// <param name="value">Value; <see langword="null"/> is stored as the empty string.</param>
    /// <param name="name">Display name.</param>
    public ValueNamePair(string? value, string? name)
        : base(name)
        => this.value = value ?? "";

    /// <summary>The value (Java's <c>getValue()</c>).</summary>
    public string Value => value;

    /// <inheritdoc />
    public override string? GetID() => value;

    /// <inheritdoc />
    public override bool Equals(object? obj)
        => obj is ValueNamePair other
           && other.Name == Name
           && other.value == value;

    /// <inheritdoc />
    public override int GetHashCode() => value.GetHashCode(StringComparison.Ordinal);
}
