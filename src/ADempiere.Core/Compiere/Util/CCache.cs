namespace Compiere.Util;

/// <summary>
/// Adempiere cache with optional time-based expiry and vetoable reset.
/// Port of <c>org.compiere.util.CCache</c>.
/// </summary>
/// <typeparam name="K">Key type.</typeparam>
/// <typeparam name="V">Value type.</typeparam>
/// <remarks>
/// Deviations from Java:
/// <list type="bullet">
/// <item>The Java class extends <c>HashMap</c>; the port exposes the same operations as methods
/// (<see cref="Get"/>, <see cref="Put"/>, <see cref="Remove"/>, <see cref="ContainsKey"/>) over an internal map,
/// guarded by a lock.</item>
/// <item>Expiry is checked on access (as in Java) rather than by a background thread; <c>CLogMgt</c>'s cache
/// housekeeping thread is not ported, so an idle cache expires on its next access instead of in the background.</item>
/// </list>
/// </remarks>
public class CCache<K, V> : CacheInterface
    where K : notnull
{
    private readonly Dictionary<K, V> map;
    private readonly object sync = new();
    private readonly List<IVetoableChangeListener> listeners = [];
    private int expireMinutes;
    private long timeExp;
    private bool justReset = true;

    /// <summary>Creates a cache that expires after two hours.</summary>
    public CCache(string name, int initialCapacity)
        : this(name, initialCapacity, 120)
    {
    }

    /// <summary>Creates a cache.</summary>
    /// <param name="name">Cache (table) name.</param>
    /// <param name="initialCapacity">Initial capacity; negative values are treated as zero.</param>
    /// <param name="expireMinutes">Expiry in minutes, <c>0</c> for no expiry.</param>
    public CCache(string name, int initialCapacity, int expireMinutes)
    {
        Name = name ?? throw new ArgumentNullException(nameof(name));
        map = new Dictionary<K, V>(Math.Max(initialCapacity, 0));
        SetExpireMinutes(expireMinutes);
        CacheMgt.Get().Register(this);
    }

    /// <summary>The cache (table) name.</summary>
    public string Name { get; }

    /// <summary>The expiry in minutes, <c>0</c> when the cache never expires.</summary>
    public int ExpireMinutes => expireMinutes;

    /// <summary>Returns whether the cache was reset (and not used since).</summary>
    public bool IsReset() => justReset;

    /// <summary>Marks the cache as used, clearing the reset flag.</summary>
    public void SetUsed() => justReset = false;

    /// <summary>Sets the expiry and restarts the expiry clock.</summary>
    public void SetExpireMinutes(int newExpireMinutes)
    {
        if (newExpireMinutes > 0)
        {
            expireMinutes = newExpireMinutes;
            timeExp = Environment.TickCount64 + (60_000L * expireMinutes);
        }
        else
        {
            expireMinutes = 0;
            timeExp = 0;
        }
    }

    /// <summary>Returns the value for <paramref name="key"/>, or <see langword="default"/> when absent.</summary>
    public V? Get(K key)
    {
        Expire();
        lock (sync)
        {
            return map.TryGetValue(key, out var value) ? value : default;
        }
    }

    /// <summary>Stores <paramref name="value"/> and returns the previous value, if any.</summary>
    public V? Put(K key, V value)
    {
        Expire();
        lock (sync)
        {
            map.TryGetValue(key, out var previous);
            map[key] = value;
            justReset = false;
            return previous;
        }
    }

    /// <summary>Removes <paramref name="key"/> and returns its value, if any.</summary>
    public V? Remove(K key)
    {
        Expire();
        lock (sync)
        {
            if (!map.TryGetValue(key, out var value))
            {
                return default;
            }

            map.Remove(key);
            return value;
        }
    }

    /// <summary>Returns whether <paramref name="key"/> is present.</summary>
    public bool ContainsKey(K key)
    {
        Expire();
        lock (sync)
        {
            return map.ContainsKey(key);
        }
    }

    /// <summary>Returns a snapshot of the values.</summary>
    public ICollection<V> Values()
    {
        Expire();
        lock (sync)
        {
            return map.Values.ToList();
        }
    }

    /// <summary>Returns a snapshot of the keys (Java's <c>keySet()</c>).</summary>
    public ICollection<K> Keys()
    {
        Expire();
        lock (sync)
        {
            return map.Keys.ToList();
        }
    }

    /// <summary>Returns the number of items, after applying expiry.</summary>
    public int Size()
    {
        Expire();
        return SizeNoExpire();
    }

    /// <summary>Returns the number of items without applying expiry.</summary>
    public int SizeNoExpire()
    {
        lock (sync)
        {
            return map.Count;
        }
    }

    /// <summary>Clears the cache, unless a vetoable listener rejects the reset.</summary>
    /// <returns>The number of items before the reset.</returns>
    public int Reset()
    {
        var count = SizeNoExpire();
        Clear();
        return count;
    }

    /// <summary>Clears the cache and restarts the expiry clock.</summary>
    public void Clear()
    {
        var eventArgs = new PropertyChangeEvent(this, "cache", SizeNoExpire(), 0);
        foreach (var listener in SnapshotListeners())
        {
            try
            {
                listener.VetoableChange(eventArgs);
            }
            catch (PropertyVetoException e)
            {
                System.Diagnostics.Trace.WriteLine("CCache.Clear - " + e.Message, "Compiere.Util.CCache");
                return;
            }
        }

        lock (sync)
        {
            map.Clear();
        }

        if (expireMinutes != 0)
        {
            timeExp = Environment.TickCount64 + (60_000L * expireMinutes);
        }

        justReset = true;
    }

    /// <summary>Adds a listener that can veto a cache reset.</summary>
    public void AddVetoableChangeListener(IVetoableChangeListener? listener)
    {
        if (listener is null)
        {
            return;
        }

        lock (sync)
        {
            listeners.Add(listener);
        }
    }

    /// <summary>Removes a previously added veto listener.</summary>
    public void RemoveVetoableChangeListener(IVetoableChangeListener? listener)
    {
        if (listener is null)
        {
            return;
        }

        lock (sync)
        {
            listeners.Remove(listener);
        }
    }

    /// <inheritdoc />
    public override string ToString()
        => $"CCache[{Name},Exp={ExpireMinutes}, #{SizeNoExpire()}]";

    private IVetoableChangeListener[] SnapshotListeners()
    {
        lock (sync)
        {
            return [.. listeners];
        }
    }

    private void Expire()
    {
        if (expireMinutes != 0 && timeExp < Environment.TickCount64)
        {
            Reset();
        }
    }
}
