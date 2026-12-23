namespace Compiere.Apps;

/// <summary>
/// Collection of components ordered by <see cref="ALayoutConstraint"/>: the field map used by the
/// <c>ALayout</c> grid layout, which appends a component to the end of the last row when the caller supplies no usable
/// constraint. Port of <c>org.compiere.apps.ALayoutCollection</c>.
/// </summary>
/// <remarks>
/// <para>Java extends the raw <c>HashMap&lt;Object,Object&gt;</c> and overrides only <c>put</c>; every other collection
/// behaviour is inherited. The port extends <see cref="Dictionary{TKey,TValue}"/> the same way, with these documented
/// differences:</para>
/// <list type="bullet">
/// <item><c>HashMap.get(key)</c> returns <see langword="null"/> for a missing key, while the .NET dictionary indexer throws
/// <see cref="KeyNotFoundException"/>. The port re-declares the indexer (with <c>new</c>) so a missing key reads as
/// <see langword="null"/>, which is the Java behaviour the layout code relies on.</item>
/// <item><c>put(Object, Object)</c> → <see cref="Put"/>: the name is kept distinct because C# spells the keyed write as an
/// indexer assignment. It returns the previous value, like <c>HashMap.put</c>.</item>
/// <item><c>component instanceof Component</c> → <c>component is <see cref="Control"/></c>: <see cref="Control"/> is the
/// port's <c>java.awt.Component</c>. A value that is not a control raises <see cref="ArgumentException"/> where Java threw
/// <c>IllegalArgumentException</c>.</item>
/// <item>The class is package-private in Java → <see langword="internal"/> here, which is the same visibility.</item>
/// <item><c>serialVersionUID</c> → <see cref="SerialVersionUid"/> (there is no Java serialization in .NET).</item>
/// <item>The Java <c>keySet()</c> iteration casts every key to <c>ALayoutConstraint</c> (a <c>ClassCastException</c> for any
/// other key); the port keeps the same cast, which raises <see cref="InvalidCastException"/>.</item>
/// </list>
/// </remarks>
internal class ALayoutCollection : Dictionary<object, object?>
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = -2906536401026546141L;

    /// <summary>Creates an empty collection (Java <c>ALayoutCollection()</c>).</summary>
    public ALayoutCollection()
        : base()
    {
    }

    /// <summary>
    /// Reads an entry; a missing key reads as <see langword="null"/> (Java <c>HashMap.get</c>).
    /// </summary>
    /// <param name="key">the constraint key.</param>
    /// <returns>the component, or <see langword="null"/>.</returns>
    public new object? this[object key]
    {
        get => TryGetValue(key, out var value) ? value : null;
        set => base[key] = value;
    }

    /// <summary>
    /// Adds a component. With a usable, not yet present constraint the component is stored under it; otherwise it is added
    /// to the end of the last row as an additional column (Java <c>put</c>).
    /// </summary>
    /// <param name="constraint">the constraint, or <see langword="null"/> to append.</param>
    /// <param name="component">the component; must be a <see cref="Control"/>.</param>
    /// <returns>the value previously stored under the same constraint, or <see langword="null"/>.</returns>
    /// <exception cref="ArgumentException">when <paramref name="component"/> is not a <see cref="Control"/>.</exception>
    public object? Put(object? constraint, object? component)
    {
        if (component is not Control)
        {
            throw new ArgumentException("ALayoutCollection can only add Component values", nameof(component));
        }

        if (constraint is not null
            && !ContainsKey(constraint)
            && constraint is ALayoutConstraint)
        {
            return PutEntry(constraint, component);
        }

        //	We need to create the constraint.
        if (Count == 0)
        {
            return PutEntry(new ALayoutConstraint(0, 0), component);
        }

        //	Add to end of list.
        var row = GetMaxRow();
        if (row == -1)
        {
            row = 0;
        }

        var col = GetMaxCol(row) + 1;
        var next = new ALayoutConstraint(row, col);
        return PutEntry(next, component);
    }

    /// <summary>Stores an entry and returns the value it replaced (the Java <c>HashMap.put</c> result).</summary>
    /// <param name="key">the constraint key.</param>
    /// <param name="component">the component.</param>
    /// <returns>the previous value, or <see langword="null"/>.</returns>
    private object? PutEntry(object key, object? component)
    {
        var previous = TryGetValue(key, out var existing) ? existing : null;
        base[key] = component;
        return previous;
    }

    /// <summary>Gets the maximum row number (Java <c>getMaxRow</c>).</summary>
    /// <returns>the greatest row, or <c>-1</c> when the collection has no row.</returns>
    public int GetMaxRow()
    {
        var maxRow = -1;
        foreach (var key in Keys)
        {
            var constraint = (ALayoutConstraint)key;
            maxRow = Math.Max(maxRow, constraint.GetRow());
        }

        return maxRow;
    }

    /// <summary>Gets the maximum column number over all rows (Java <c>getMaxCol</c>).</summary>
    /// <returns>the greatest column, or <c>-1</c> when the collection has no column.</returns>
    public int GetMaxCol()
    {
        var maxCol = -1;
        foreach (var key in Keys)
        {
            var constraint = (ALayoutConstraint)key;
            maxCol = Math.Max(maxCol, constraint.GetCol());
        }

        return maxCol;
    }

    /// <summary>Gets the maximum column number of one row (Java <c>getMaxCol(int)</c>).</summary>
    /// <param name="row">the row.</param>
    /// <returns>the greatest column of that row, or <c>-1</c> when the row has no column.</returns>
    public int GetMaxCol(int row)
    {
        var maxCol = -1;
        foreach (var key in Keys)
        {
            var constraint = (ALayoutConstraint)key;
            if (constraint.GetRow() == row)
            {
                maxCol = Math.Max(maxCol, constraint.GetCol());
            }
        }

        return maxCol;
    }
}
