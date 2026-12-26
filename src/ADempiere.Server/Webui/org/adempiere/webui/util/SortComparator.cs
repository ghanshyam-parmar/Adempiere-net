using System.Globalization;
using Compiere.Util;

namespace org.adempiere.webui.util;

/// <summary>
/// Port of <c>org.adempiere.webui.util.SortComparator</c> (146 J): compares two grid values for a column, honouring the login
/// language's collation (Java <c>Collator.getInstance(language.getLocale())</c> -> <see cref="CompareInfo"/> of the culture).
/// </summary>
public sealed class SortComparator : IComparer<object?>
{
    private readonly int columnIndex;
    private int m_multiplier = 1;

    /// <summary>The comparer of the login language (the Java Collator).</summary>
    private readonly CompareInfo m_collator;

    /// <summary>Creates the comparator for a column (Java <c>SortComparator(int, boolean, Language)</c>).</summary>
    public SortComparator(int columnIndex, bool ascending, Language language)
    {
        var adLanguage = language.GetAD_Language() ?? "en_US";
        var culture = CultureInfo.GetCultureInfo(adLanguage.Replace('_', '-'));
        m_collator = culture.CompareInfo;
        setSortAsc(ascending);
        this.columnIndex = columnIndex;
    }

    /// <summary>Ascending (1) or descending (-1) (Java <c>setSortAsc</c>).</summary>
    public void setSortAsc(bool ascending) => m_multiplier = ascending ? 1 : -1;

    /// <summary>The column index (Java <c>getColumnIndex</c>).</summary>
    public int getColumnIndex() => columnIndex;

    /// <summary>Compares two values (Java <c>compare</c>).</summary>
    public int Compare(object? o1, object? o2)
    {
        var cmp1 = o1;
        if (cmp1 is NamePair pair1)
        {
            cmp1 = pair1.Name;
        }

        var cmp2 = o2;
        if (cmp2 is NamePair pair2)
        {
            cmp2 = pair2.Name;
        }

        //	Comparing Null values
        if (cmp1 is null)
        {
            if (cmp2 is null)
            {
                return 0;
            }

            return -1 * m_multiplier;
        }

        if (cmp2 is null)
        {
            return 1 * m_multiplier;
        }

        //	String
        if (cmp1 is string s1 && cmp2 is string s2)
        {
            return m_collator.Compare(s1, s2) * m_multiplier;
        }

        //	Date
        if (cmp1 is DateTime t1 && cmp2 is DateTime t2)
        {
            return t1.CompareTo(t2) * m_multiplier;
        }

        //	BigDecimal
        if (cmp1 is decimal d1 && cmp2 is decimal d2)
        {
            return d1.CompareTo(d2) * m_multiplier;
        }

        //	Integer
        if (cmp1 is int i1 && cmp2 is int i2)
        {
            return i1.CompareTo(i2) * m_multiplier;
        }

        //	Double
        if (cmp1 is double f1 && cmp2 is double f2)
        {
            return f1.CompareTo(f2) * m_multiplier;
        }

        //	Convert to string value
        return m_collator.Compare(cmp1.ToString(), cmp2.ToString()) * m_multiplier;
    }

    /// <summary>Java <c>compare(Object o1, Object o2)</c> (the C# IComparer entry point is Compare).</summary>
    public int compare(object? o1, object? o2) => Compare(o1, o2);
}
