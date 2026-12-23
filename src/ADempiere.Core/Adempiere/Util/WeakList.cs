using System.Collections;

namespace Adempiere.Util;

/// <summary>
/// A list whose elements can be held weakly.
/// Port of <c>org.adempiere.util.WeakList</c>.
/// </summary>
/// <remarks>
/// Deviation from Java: <c>ReferenceQueue</c> does not exist in .NET, so instead of draining a queue the stale
/// entries are expunged on every access (<see cref="ExpungeStaleEntries"/>). Behaviour that matters to callers is
/// the same: collected elements disappear from the list, iteration is a snapshot of the live elements, and
/// structural mutation methods other than <see cref="Add(T)"/>/<see cref="RemoveAt(int)"/> are not supported.
/// </remarks>
public class WeakList<T> : IList<T>
    where T : class
{
    private readonly List<ListEntry> list = [];
    private readonly object sync = new();

    /// <summary>Adds <paramref name="item"/>, either weakly or strongly.</summary>
    public bool Add(T item, bool weak)
    {
        ArgumentNullException.ThrowIfNull(item);

        ExpungeStaleEntries();
        list.Add(new ListEntry(item, weak));
        return true;
    }

    /// <summary>Adds <paramref name="item"/> as a weak reference.</summary>
    public bool Add(T item) => Add(item, weak: true);

    void ICollection<T>.Add(T item) => Add(item, weak: true);

    /// <inheritdoc />
    public T this[int index]
    {
        get
        {
            ExpungeStaleEntries();
            // A weakly held element may be collected right after the purge; Java returns null in that race, too.
            return list[index].Get()!;
        }

        set => throw new NotSupportedException("WeakList does not support replacing elements.");
    }

    /// <inheritdoc />
    public int Count
    {
        get
        {
            ExpungeStaleEntries();
            return list.Count;
        }
    }

    /// <inheritdoc />
    public bool IsReadOnly => false;

    /// <summary>Removes the element at <paramref name="index"/> and returns it.</summary>
    /// <returns>The removed element, or <see langword="null"/> when its weak reference was already cleared.</returns>
    public T? RemoveAt(int index)
    {
        ExpungeStaleEntries();
        var entry = list[index];
        list.RemoveAt(index);
        return entry.Get();
    }

    void IList<T>.RemoveAt(int index) => RemoveAt(index);

    /// <summary>Returns a snapshot of the live (non-collected) elements as a strongly referenced list.</summary>
    public List<T> HardList()
    {
        ExpungeStaleEntries();

        var result = new List<T>(list.Count);
        lock (sync)
        {
            foreach (var entry in list)
            {
                if (entry.Get() is { } item)
                {
                    result.Add(item);
                }
            }
        }

        return result;
    }

    /// <inheritdoc />
    public int IndexOf(T item)
    {
        ExpungeStaleEntries();

        var comparer = EqualityComparer<T>.Default;
        for (var i = 0; i < list.Count; i++)
        {
            if (comparer.Equals(list[i].Get(), item))
            {
                return i;
            }
        }

        return -1;
    }

    /// <inheritdoc />
    public bool Contains(T item) => IndexOf(item) >= 0;

    /// <inheritdoc />
    public void CopyTo(T[] array, int arrayIndex)
    {
        ArgumentNullException.ThrowIfNull(array);
        HardList().CopyTo(array, arrayIndex);
    }

    /// <inheritdoc />
    public void Clear()
    {
        lock (sync)
        {
            list.Clear();
        }
    }

    /// <inheritdoc />
    public bool Remove(T item)
    {
        var index = IndexOf(item);
        if (index < 0)
        {
            return false;
        }

        RemoveAt(index);
        return true;
    }

    /// <summary>Not supported: the list is append-only.</summary>
    /// <exception cref="NotSupportedException">Always thrown.</exception>
    public void Insert(int index, T item)
        => throw new NotSupportedException("WeakList does not support insertion at an index.");

    /// <inheritdoc />
    public IEnumerator<T> GetEnumerator() => HardList().GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>Drops entries whose weak reference has been collected.</summary>
    private void ExpungeStaleEntries()
    {
        lock (sync)
        {
            list.RemoveAll(static entry => !entry.IsAvailable);
        }
    }

    private sealed class ListEntry
    {
        private readonly T? value;
        private readonly WeakReference<T>? weakValue;

        public ListEntry(T item, bool isWeak)
        {
            if (isWeak)
            {
                value = null;
                weakValue = new WeakReference<T>(item);
            }
            else
            {
                value = item;
                weakValue = null;
            }
        }

        public bool IsAvailable => weakValue is null || weakValue.TryGetTarget(out _);

        public T? Get() => weakValue is null
            ? value
            : weakValue.TryGetTarget(out var target) ? target : null;
    }
}
