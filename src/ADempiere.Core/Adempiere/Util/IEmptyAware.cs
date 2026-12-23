namespace Adempiere.Util;

/// <summary>
/// Implemented by any class which exposes an "is empty" property.
/// Port of <c>org.adempiere.util.IEmptyAware</c>.
/// </summary>
public interface IEmptyAware
{
    /// <summary>Returns <see langword="true"/> when the object holds no content.</summary>
    bool IsEmpty();
}
