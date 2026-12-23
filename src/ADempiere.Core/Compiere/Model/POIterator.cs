using System.Text;
using Adempiere.Model;

namespace Compiere.Model;

/// <summary>
/// Iterator implementation to fetch POs one at a time using a prefetched id list.
/// Line-for-line port of <c>org.compiere.model.POIterator</c> (123 Java lines); Java package
/// <c>org.compiere.model</c> -> C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Java -> C# substitutions</b> (house rules): <c>java.util.Iterator&lt;T&gt;</c> is kept as the plain member set
/// (<see cref="HasNext"/>/<see cref="Next"/>/<see cref="Remove"/>) rather than <c>IEnumerator&lt;T&gt;</c>, because
/// Java's <c>next()</c> returns <c>null</c> when exhausted and <c>hasNext()</c> is a separate call, which
/// <c>IEnumerator&lt;T&gt;</c> cannot express; <c>java.util.List&lt;Object[]&gt;</c> ->
/// <see cref="List{T}"/> of <see cref="object"/> arrays; <c>StringBuffer</c> -> <see cref="StringBuilder"/>.</para>
/// <para><b>Class token</b>: Java's two constructors differ only in the <c>Class&lt;T&gt; clazz</c> argument (the second
/// passes <c>null</c>); in C# the class token is the generic type parameter <typeparamref name="T"/>, so only the
/// three-argument constructor is needed. <c>o.getClass().isAssignableFrom(clazz)</c> is the CLR
/// <see cref="Type.IsAssignableFrom(Type)"/> test against <c>typeof(T)</c>, and <c>POWrapper.create(o, clazz)</c> is
/// <see cref="POWrapper.Create{T}(object)"/>.</para>
/// <para><b>Numbers</b>: <c>ids[0] instanceof Number</c> is the C# <see cref="IConvertible"/> test (excluding strings);
/// <c>((Number)ids[0]).intValue()</c> is <see cref="Convert.ToInt32(object, IFormatProvider)"/> with the invariant
/// culture.</para>
/// </remarks>
/// <typeparam name="T">the PO wrapper type produced by <see cref="POWrapper"/>.</typeparam>
public class POIterator<T> where T : class
{
    private readonly MTable table;
    private readonly List<object[]> idList;

    private int iteratorIndex = -1;
    private readonly string? trxName;

    private string? keyWhereClause;

    /// <summary>Creates an iterator.</summary>
    /// <param name="table">table.</param>
    /// <param name="idList">prefetched id rows.</param>
    /// <param name="trxName">transaction.</param>
    public POIterator(MTable table, List<object[]> idList, string? trxName)
    {
        this.table = table;
        this.idList = idList;
        this.trxName = trxName;
    }

    /// <summary>Java <c>Iterator.hasNext()</c>.</summary>
    /// <returns>true while records remain.</returns>
    public bool HasNext()
    {
        return iteratorIndex < (idList.Count - 1);
    }

    /// <summary>Java <c>Iterator.next()</c>.</summary>
    /// <returns>the next PO, or null when exhausted.</returns>
    public T? Next()
    {
        if (iteratorIndex < (idList.Count - 1))
        {
            iteratorIndex++;
            return Get(iteratorIndex);
        }
        else
        {
            return null;
        }
    }

    /// <summary>Not supported (Java <c>Iterator.remove()</c>).</summary>
    public void Remove()
    {
        throw new NotSupportedException("Remove operation not supported.");
    }

    /// <summary>Number of records.</summary>
    /// <returns>count.</returns>
    public int Size()
    {
        return idList.Count;
    }

    /// <summary>Get the PO at an index.</summary>
    /// <param name="index">index.</param>
    /// <returns>PO or null if the index is invalid.</returns>
    public T? Get(int index)
    {
        if (index <= (idList.Count - 1))
        {
            object[] ids = idList[index];
            PO? o;
            if (ids.Length == 1 && ids[0] is IConvertible && ids[0] is not string)
            {
                o = table.GetPO(Convert.ToInt32(ids[0], System.Globalization.CultureInfo.InvariantCulture), trxName);
            }
            else
            {
                if (keyWhereClause is null)
                {
                    string[] keys = table.GetKeyColumns();
                    var sqlBuffer = new StringBuilder();
                    for (int i = 0; i < keys.Length; i++)
                    {
                        if (i > 0)
                        {
                            sqlBuffer.Append(" AND ");
                        }
                        sqlBuffer.Append(keys[i]).Append(" = ? ");
                    }
                    keyWhereClause = sqlBuffer.ToString();
                }
                o = table.GetPO(keyWhereClause, ids, trxName);
            }

            if (o is null)
            {
                return null;
            }

            if (!o.GetType().IsAssignableFrom(typeof(T)))
            {
                return POWrapper.Create<T>(o);
            }
            else
            {
                return (T)(object)o;
            }
        }
        else
        {
            return null;
        }
    }
}
