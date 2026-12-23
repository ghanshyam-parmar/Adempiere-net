using System.Data.Common;

namespace Compiere.Util;

/// <summary>
/// Adapts a <see cref="DbDataReader"/> into an enumerable, applying a mapping function per row.
/// Port of <c>org.compiere.util.ResultSetIterable</c>.
/// </summary>
/// <remarks>
/// Java returns Vavr <c>Stream</c>/<c>List</c> values (<c>asJavaStream</c>, <c>stream</c>, <c>toList</c>,
/// <c>asJavaList</c>). The port returns <see cref="IEnumerable{T}"/> and <see cref="List{T}"/>, because Vavr has no
/// .NET counterpart; the sequence semantics — lazy iteration over the open reader, advancing before the next map —
/// are identical.
/// <para>
/// The reader must stay open while enumerating, exactly as in Java.
/// </para>
/// </remarks>
public class ResultSetIterable<T> : IEnumerable<T>
{
    private readonly DbDataReader resultSet;
    private readonly Func<DbDataReader, T> onNext;

    /// <summary>Creates the adapter.</summary>
    /// <param name="resultSet">Open reader.</param>
    /// <param name="onNext">Maps the current row to a value.</param>
    public ResultSetIterable(DbDataReader resultSet, Func<DbDataReader, T> onNext)
    {
        this.resultSet = resultSet;
        this.onNext = onNext;
    }

    /// <summary>Returns the iterator over the remaining rows.</summary>
    public IEnumerator<T> GetEnumerator()
    {
        // The iterator advances the reader before the first map, as in Java.
        var hasNext = ResultSetHasNext();

        while (hasNext)
        {
            T result;
            try
            {
                result = onNext(resultSet);
            }
            catch (Exception e)
            {
                throw new InvalidOperationException("Result set mapping failed.", e);
            }

            // After each read, refresh whether another row exists.
            hasNext = ResultSetHasNext();
            yield return result;
        }
    }

    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>Returns the remaining rows as a list.</summary>
    public List<T> ToList() => [.. this];

    /// <summary>Returns the remaining rows as a list (Java's <c>asJavaList</c>).</summary>
    public IList<T> AsList() => ToList();

    private bool ResultSetHasNext()
    {
        try
        {
            return resultSet.Read();
        }
        catch (Exception e)
        {
            throw new InvalidOperationException("Result set could not advance.", e);
        }
    }
}
