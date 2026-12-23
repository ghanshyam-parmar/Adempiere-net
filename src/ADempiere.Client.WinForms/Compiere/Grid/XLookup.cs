using Compiere.Model.Lookup;
using Compiere.Util;

namespace Compiere.Grid;

/// <summary>
/// Manual lookup: the (model) data is filled in by the <c>put</c> methods instead of a query. Port of
/// <c>org.compiere.grid.XLookup</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>Lookup</c> and overrides its search/display contract over the inherited data list
/// (<c>p_data</c>). The port reproduces every method with the same linear search; the list stays the protected
/// <see cref="Lookup.p_data"/> field of the ported base class.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>ArrayList&lt;Object&gt;</c> → <see cref="List{T}"/> of <see cref="object"/>?;
/// <c>Collections.sort(list, pair)</c> → the stable LINQ ordering with the same <see cref="NamePair"/> comparer, because
/// the ported <see cref="NamePair"/> implements <see cref="IComparer{T}"/> and Java's sort was stable.</item>
/// <item><c>Lookup.refresh()</c> is not virtual in the ported <see cref="Lookup"/> (it returns 0 in the base class), so
/// the override is declared with <c>new</c>: a direct <see cref="Refresh"/> call returns the data count, while a call
/// through a <see cref="Lookup"/> reference sees the base implementation — a documented language deviation.</item>
/// <item><c>pp.getID().equals(key)</c>: Java's <c>String.equals(Object)</c> only matches a <see cref="string"/> key, so a
/// non-string key never matches; the port keeps that test with <see cref="string.Equals(string?,string?)"/> and an
/// <c>is string</c> check instead of coercing the key.</item>
/// <item><c>super(DisplayType.TableDir, 0)</c> → the ported <see cref="Lookup"/> constructor, and the
/// <c>serialVersionUID</c> is kept as a constant.</item>
/// </list>
/// </remarks>
public class XLookup : Lookup
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 1388987648081532657L;

    /// <summary>Key column as identifier (Java <c>m_keyColumn</c>).</summary>
    private readonly string m_keyColumn;

    /// <summary>
    /// Creates the manual lookup (Java <c>XLookup(String keyColumn)</c>).
    /// </summary>
    /// <param name="keyColumn">the key column.</param>
    public XLookup(string keyColumn)
        : base(DisplayType.TableDir, 0)
        => m_keyColumn = keyColumn;

    /// <summary>
    /// Returns the display string of a key value (Java <c>getDisplay(Object key)</c>).
    /// </summary>
    /// <param name="key">the key.</param>
    /// <returns>the display name, or <c>&lt;key&gt;</c> when it is not in the data.</returns>
    public override string GetDisplay(object? key)
    {
        //	linear search in m_data
        for (var i = 0; i < p_data.Count; i++)
        {
            if (p_data[i] is NamePair pp && IsKey(pp, key))
            {
                return pp.Name;
            }
        }

        return "<" + key + ">";
    }

    /// <summary>
    /// Whether the lookup contains a key (Java <c>containsKey(Object key)</c>).
    /// </summary>
    /// <param name="key">the key.</param>
    /// <returns>the flag.</returns>
    public override bool ContainsKey(object? key)
    {
        //	linear search in p_data
        for (var i = 0; i < p_data.Count; i++)
        {
            if (p_data[i] is NamePair pp && IsKey(pp, key))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Returns the key/name pair of a key (Java <c>get(Object key)</c>).
    /// </summary>
    /// <param name="key">the key.</param>
    /// <returns>the pair, or <see langword="null"/>.</returns>
    public override NamePair? Get(object? key)
    {
        //	linear search in m_data
        for (var i = 0; i < p_data.Count; i++)
        {
            if (p_data[i] is NamePair pp && IsKey(pp, key))
            {
                return pp;
            }
        }

        return null;
    }

    /// <summary>
    /// Returns the data as a sorted list, with the empty entry first when the lookup is not mandatory (Java
    /// <c>getData(boolean, boolean, boolean, boolean)</c>).
    /// </summary>
    /// <param name="mandatory">whether the lookup is mandatory.</param>
    /// <param name="onlyValidated">whether only validated entries are wanted (not used, as in Java).</param>
    /// <param name="onlyActive">whether only active entries are wanted (not used, as in Java).</param>
    /// <param name="temporary">whether the data is for a temporary display (not used, as in Java).</param>
    /// <returns>the sorted data.</returns>
    public override List<object?> GetData(bool mandatory, bool onlyValidated, bool onlyActive, bool temporary)
    {
        _ = onlyValidated;
        _ = onlyActive;
        _ = temporary;

        var list = new List<object?>(p_data);

        //	Sort Data
        if (m_keyColumn.EndsWith("_ID", StringComparison.Ordinal))
        {
            var p = new KeyNamePair(-1, "");
            if (!mandatory)
            {
                list.Add(p);
            }

            return list.OrderBy(item => item, Comparer<object?>.Create(p.Compare)).ToList();
        }
        else
        {
            var p = new ValueNamePair(null, "");
            if (!mandatory)
            {
                list.Add(p);
            }

            return list.OrderBy(item => item, Comparer<object?>.Create(p.Compare)).ToList();
        }
    }

    /// <summary>
    /// Refreshes the values — a no-op that returns the number of cached entries (Java <c>refresh()</c>).
    /// </summary>
    /// <returns>the number of entries.</returns>
    /// <remarks>See the class remarks: the ported base method is not virtual, hence <c>new</c>.</remarks>
    public new int Refresh() => p_data.Count;

    /// <summary>
    /// Returns the underlying fully qualified table.column name (Java <c>getColumnName()</c>).
    /// </summary>
    /// <returns>the key column.</returns>
    public override string GetColumnName() => m_keyColumn;

    /// <summary>
    /// Whether a pair's id equals the searched key (Java <c>pp.getID().equals(key)</c>).
    /// </summary>
    /// <param name="pair">the pair.</param>
    /// <param name="key">the key.</param>
    /// <returns>the flag.</returns>
    private static bool IsKey(NamePair pair, object? key)
        => key is string text && string.Equals(pair.GetID(), text, StringComparison.Ordinal);
}
