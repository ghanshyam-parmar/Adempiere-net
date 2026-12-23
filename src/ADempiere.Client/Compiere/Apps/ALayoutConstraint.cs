namespace Compiere.Apps;

/// <summary>
/// Application layout constraint: the grid position (row/column) of a field in the layout manager, immutable and ordered by
/// row then column. Port of <c>org.compiere.apps.ALayoutConstraint</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>implements Comparable</c> → <see cref="IComparable{T}"/> of <see cref="ALayoutConstraint"/> plus the
/// non-generic <see cref="IComparable"/> (Java's raw <c>Comparable</c>). Java's <c>compareTo(Object)</c> is
/// <see cref="CompareTo(ALayoutConstraint)"/>; the non-generic interface implementation keeps the Java
/// <c>+111</c> result for a value that is not an <see cref="ALayoutConstraint"/> (including <see langword="null"/>).</item>
/// <item>Java overrides <c>equals(Object)</c> without <c>hashCode()</c>; C# requires <see cref="GetHashCode"/> to be
/// overridden together with <see cref="Equals(object)"/> (CS0659), so a hash consistent with the row/column equality is
/// supplied.</item>
/// <item><c>serialVersionUID</c> does not exist in the Java source, so no serial version constant is declared.</item>
/// </list>
/// <para>No Java member is omitted: the constructor, <c>createNext</c>, both accessors, <c>compareTo</c>,
/// <c>equals</c> and <c>toString</c> are all ported.</para>
/// </remarks>
public class ALayoutConstraint : IComparable<ALayoutConstraint>, IComparable
{
    /// <summary>The row (Java <c>m_row</c>).</summary>
    private readonly int m_row;

    /// <summary>The column (Java <c>m_col</c>).</summary>
    private readonly int m_col;

    /// <summary>Creates the constraint for a grid position (Java <c>ALayoutConstraint(int, int)</c>).</summary>
    /// <param name="row">row 0..x.</param>
    /// <param name="col">column 0..x.</param>
    public ALayoutConstraint(int row, int col)
    {
        m_row = row;
        m_col = col;
    }

    /// <summary>Creates the constraint for the next column of the same row (Java <c>createNext</c>).</summary>
    /// <returns>an <see cref="ALayoutConstraint"/> for the additional column in the same row.</returns>
    public ALayoutConstraint CreateNext() => new(m_row, m_col + 1);

    /// <summary>The row number (Java <c>getRow</c>).</summary>
    /// <returns>the row.</returns>
    public int GetRow() => m_row;

    /// <summary>The column number (Java <c>getCol</c>).</summary>
    /// <returns>the column.</returns>
    public int GetCol() => m_col;

    /// <summary>
    /// Compares this constraint with another: row first, then column (Java <c>compareTo</c>).
    /// </summary>
    /// <param name="other">the constraint to compare with, or <see langword="null"/>.</param>
    /// <returns>a negative integer when this constraint precedes the other, zero when they are equal, a positive integer
    /// when it follows; <c>+111</c> when <paramref name="other"/> is <see langword="null"/> (Java's non-comparable
    /// result).</returns>
    public int CompareTo(ALayoutConstraint? other)
    {
        if (other is null)
        {
            return +111;
        }

        //	Row compare.
        var rowCompare = m_row - other.GetRow();
        if (rowCompare != 0)
        {
            return rowCompare;
        }

        //	Column compare.
        return m_col - other.GetCol();
    }

    /// <summary>
    /// Compares this constraint with an arbitrary object (Java <c>compareTo(Object)</c>).
    /// </summary>
    /// <param name="obj">the object to compare with.</param>
    /// <returns>the comparison result, or <c>+111</c> when <paramref name="obj"/> is not an
    /// <see cref="ALayoutConstraint"/>.</returns>
    int IComparable.CompareTo(object? obj)
        => obj is ALayoutConstraint other ? CompareTo(other) : +111;

    /// <summary>Whether the object is an equal constraint (Java <c>equals</c>).</summary>
    /// <param name="obj">the object to test.</param>
    /// <returns><see langword="true"/> when it is an <see cref="ALayoutConstraint"/> with the same row and column.</returns>
    public override bool Equals(object? obj)
        => obj is ALayoutConstraint other && CompareTo(other) == 0;

    /// <summary>The hash code of the row/column pair (C# counterpart of Java's inherited <c>hashCode</c>).</summary>
    /// <returns>the hash code.</returns>
    public override int GetHashCode() => HashCode.Combine(m_row, m_col);

    /// <summary>The printable representation (Java <c>toString</c>).</summary>
    /// <returns>the text.</returns>
    public override string ToString() => "ALayoutConstraint [Row=" + m_row + ", Col=" + m_col + "]";
}
