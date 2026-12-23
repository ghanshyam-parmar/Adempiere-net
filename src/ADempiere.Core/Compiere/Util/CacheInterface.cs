namespace Compiere.Util;

/// <summary>
/// Contract of an ADempiere cache, used by <see cref="CacheMgt"/> to reset all caches.
/// Port of <c>org.compiere.util.CacheInterface</c>.
/// </summary>
public interface CacheInterface
{
    /// <summary>Resets the cache.</summary>
    /// <returns>The number of items that were cleared.</returns>
    int Reset();

    /// <summary>Returns the number of items currently held.</summary>
    int Size();
}
