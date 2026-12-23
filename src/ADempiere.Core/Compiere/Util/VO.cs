namespace Compiere.Util;

/// <summary>
/// A small ordered key/value store used for VO (value object) data.
/// Port of <c>org.compiere.util.VO</c>.
/// </summary>
/// <remarks>
/// Java's <c>put</c> appends the <b>key</b> to the values list before appending the value
/// (<c>m_values.add(stringKey); m_values.add(stringValue);</c>) instead of adding the key to the keys list. That is a
/// defect in the original, but it is what callers observe, so it is preserved verbatim and documented here rather than
/// silently fixed.
/// </remarks>
public class VO
{
    private readonly List<string> m_keys = [];
    private readonly List<string> m_values = [];

    /// <summary>The number of keys.</summary>
    public int Size() => m_keys.Count;

    /// <summary>Whether there are no keys.</summary>
    public bool IsEmpty() => m_keys.Count == 0;

    /// <summary>Whether the key occurs.</summary>
    public bool ContainsKey(object? key) => key is not null && m_keys.Contains(key.ToString()!);

    /// <summary>Whether the value occurs.</summary>
    public bool ContainsValue(object? value) => value is not null && m_values.Contains(value.ToString()!);

    /// <summary>The value of a key, or <see langword="null"/>.</summary>
    public string? Get(object? key)
    {
        if (key is null)
        {
            return null;
        }

        var index = m_keys.IndexOf(key.ToString()!);
        return index != -1 ? m_values[index] : null;
    }

    /// <summary>Adds or replaces a value (see the class remarks about the original's key/value list defect).</summary>
    public string? Put(object? key, object? value)
    {
        if (key is null)
        {
            return null;
        }

        if (value is null)
        {
            return Remove(key);
        }

        var stringKey = key.ToString()!;
        var stringValue = value.ToString()!;
        var index = m_keys.IndexOf(stringKey);
        if (index != -1)
        {
            var previous = m_values[index];
            m_values[index] = stringValue;
            return previous;
        }

        // Java behaviour: the key goes into the values list as well.
        m_values.Add(stringKey);
        m_values.Add(stringValue);
        return null;
    }

    /// <summary>Removes a key and its value, returning the old value.</summary>
    public string? Remove(object? key)
    {
        if (key is null)
        {
            return null;
        }

        var index = m_keys.IndexOf(key.ToString()!);
        string? old = null;
        if (index != -1)
        {
            old = m_values[index];
            m_keys.RemoveAt(index);
            m_values.RemoveAt(index);
        }

        return old;
    }

    /// <summary>Copies all entries of another map-like object.</summary>
    public void PutAll(IEnumerable<KeyValuePair<string, string?>> other)
    {
        foreach (var (key, value) in other)
        {
            Put(key, value);
        }
    }

    /// <summary>Clears all entries.</summary>
    public void Clear()
    {
        m_keys.Clear();
        m_values.Clear();
    }

    /// <summary>The distinct keys.</summary>
    public HashSet<string> KeySet() => [.. m_keys];

    /// <summary>The values in insertion order.</summary>
    public ICollection<string> Values() => m_values;

    /// <summary>The distinct values (Java returns them as the entry set).</summary>
    public HashSet<string> EntrySet() => [.. m_values];
}
