namespace Compiere.Util;

/// <summary>
/// A multi-valued map: each <c>put</c> appends an entry, and lookups return all matching values (or keys).
/// Port of <c>org.compiere.util.MultiMap</c>.
/// </summary>
/// <remarks>
/// Java implements <c>Map</c> but leaves <c>remove</c>, <c>putAll</c>, <c>entrySet</c> and <c>equals</c> throwing
/// <c>UnsupportedOperationException</c>. The port exposes the same shape as ordinary methods that throw
/// <see cref="NotSupportedException"/>, rather than pretending to be a full dictionary.
/// </remarks>
public sealed class MultiMap<K, V>
{
    private readonly List<K> m_keys;
    private readonly List<V> m_values;

    /// <summary>Creates a map with the default capacity.</summary>
    public MultiMap()
        : this(10)
    {
    }

    /// <summary>Creates a map with the given capacity.</summary>
    public MultiMap(int initialCapacity)
    {
        m_keys = new List<K>(initialCapacity);
        m_values = new List<V>(initialCapacity);
    }

    /// <summary>The number of entries.</summary>
    public int Size() => m_keys.Count;

    /// <summary>Whether the map is empty.</summary>
    public bool IsEmpty() => m_keys.Count == 0;

    /// <summary>Whether the key occurs.</summary>
    public bool ContainsKey(object? key) => m_keys.Contains((K)key!);

    /// <summary>Whether the value occurs.</summary>
    public bool ContainsValue(object? value) => m_values.Contains((V)value!);

    /// <summary>The values of a key (Java returns the value list itself).</summary>
    public List<V> Get(object? key) => GetValues(key);

    /// <summary>All distinct values of a key.</summary>
    public List<V> GetValues(object? key)
    {
        var list = new List<V>();

        // We don't have it.
        if (!m_keys.Contains((K)key!))
        {
            return list;
        }

        // Go through keys.
        for (var i = 0; i < m_keys.Count; i++)
        {
            if (Equals(m_keys[i], (K)key!) && !list.Contains(m_values[i]))
            {
                list.Add(m_values[i]);
            }
        }

        return list;
    }

    /// <summary>All distinct keys of a value.</summary>
    public List<K> GetKeys(object? value)
    {
        var list = new List<K>();

        // We don't have it.
        if (!m_values.Contains((V)value!))
        {
            return list;
        }

        // Go through keys.
        for (var i = 0; i < m_values.Count; i++)
        {
            if (Equals(m_values[i], (V)value!) && !list.Contains(m_keys[i]))
            {
                list.Add(m_keys[i]);
            }
        }

        return list;
    }

    /// <summary>Appends a key/value pair.</summary>
    public V? Put(K key, V value)
    {
        m_keys.Add(key);
        m_values.Add(value);
        return default;
    }

    /// <summary>Not implemented (Java throws).</summary>
    public V Remove(object? key) => throw new NotSupportedException("Method remove() not implemented.");

    /// <summary>Not implemented (Java throws).</summary>
    public void PutAll(object? map) => throw new NotSupportedException("Method putAll() not implemented.");

    /// <summary>Clears all entries.</summary>
    public void Clear()
    {
        m_keys.Clear();
        m_values.Clear();
    }

    /// <summary>The distinct keys.</summary>
    public HashSet<K> KeySet() => [.. m_keys];

    /// <summary>The values in insertion order.</summary>
    public ICollection<V> Values() => m_values;

    /// <summary>Not implemented (Java throws).</summary>
    public object? EntrySet() => throw new NotSupportedException("Method entrySet() not implemented.");

    /// <inheritdoc />
    public override bool Equals(object? obj) => throw new NotSupportedException("Method equals() not implemented.");

    /// <inheritdoc />
    public override int GetHashCode() => base.GetHashCode();

    /// <inheritdoc />
    public override string ToString() => "MultiMap #" + m_keys.Count;

    /// <summary>Logs all entries at fine/finest level.</summary>
    public void PrintToLog()
    {
        var log = CLogger.GetCLogger(GetType());
        log.Fine("MultiMap.printToLog");
        var size = m_keys.Count;
        for (var i = 0; i < size; i++)
        {
            object? k = m_keys[i];
            object? v = m_values[i];
            log.Finest(k is null ? "null" : k + "=" + (v is null ? "null" : v.ToString()));
        }
    }
}
