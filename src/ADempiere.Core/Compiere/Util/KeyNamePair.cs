using System.Globalization;

namespace Compiere.Util;

/// <summary>
/// Numeric key / display name pair.
/// Port of <c>org.compiere.util.KeyNamePair</c>.
/// </summary>
public sealed class KeyNamePair : NamePair
{
    /// <summary>The empty pair (key <c>-1</c>).</summary>
    public static readonly KeyNamePair EMPTY = new(-1, "");

    private readonly int key;

    /// <summary>Creates the pair.</summary>
    /// <param name="key">Numeric key; <c>-1</c> is treated as "no value".</param>
    /// <param name="name">Display name.</param>
    public KeyNamePair(int key, string? name)
        : base(name)
        => this.key = key;

    /// <summary>The numeric key (Java's <c>getKey()</c>).</summary>
    public int Key => key;

    /// <inheritdoc />
    /// <returns>The key as a string, or <see langword="null"/> when the key is <c>-1</c>.</returns>
    public override string? GetID() => key == -1 ? null : key.ToString(CultureInfo.InvariantCulture);

    /// <inheritdoc />
    public override bool Equals(object? obj)
        => obj is KeyNamePair other
           && other.key == key
           && other.Name == Name;

    /// <inheritdoc />
    public override int GetHashCode() => key;
}
