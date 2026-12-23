namespace Adempiere.Util;

/// <summary>
/// Reads a value out of an arbitrary object.
/// Port of <c>org.adempiere.util.TypedAccessor</c>.
/// </summary>
/// <typeparam name="T">Type of the value that is read.</typeparam>
public interface TypedAccessor<out T>
{
    /// <summary>Returns the value of <paramref name="o"/>.</summary>
    T GetValue(object? o);
}
