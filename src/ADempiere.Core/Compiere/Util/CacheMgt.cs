namespace Compiere.Util;

/// <summary>
/// Registry of the live <see cref="CCache{K,V}"/> instances, used to reset the whole cache layer.
/// Partial port of <c>org.compiere.util.CacheMgt</c>: registration, reset and clear are ported; the background
/// housekeeping thread and the orphan/expiry statistics are not, because <see cref="CCache{K,V}"/> expires on
/// access.
/// </summary>
public sealed class CacheMgt
{
    private static readonly CacheMgt Instance = new();

    private readonly List<CacheInterface> caches = [];
    private readonly object sync = new();

    private CacheMgt()
    {
    }

    /// <summary>Returns the singleton instance.</summary>
    public static CacheMgt Get() => Instance;

    /// <summary>Registers a cache.</summary>
    public void Register(CacheInterface cache)
    {
        ArgumentNullException.ThrowIfNull(cache);

        lock (sync)
        {
            caches.Add(cache);
        }
    }

    /// <summary>Resets every registered cache.</summary>
    /// <returns>The total number of items cleared.</returns>
    public int Reset()
    {
        var total = 0;
        foreach (var cache in GetInstances())
        {
            total += cache.Reset();
        }

        return total;
    }

    /// <summary>Forgets every registered cache.</summary>
    public void Clear()
    {
        lock (sync)
        {
            caches.Clear();
        }
    }

    /// <summary>Returns a snapshot of the registered caches.</summary>
    public IReadOnlyList<CacheInterface> GetInstances()
    {
        lock (sync)
        {
            return [.. caches];
        }
    }
}
