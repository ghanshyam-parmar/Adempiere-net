using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Column callout — suggests the <c>IsSelectionColumn</c> flag from the column name.
/// Line-for-line port of <c>org.compiere.model.Callout_AD_Column</c> (35 Java lines), Java package
/// <c>org.compiere.model</c> → C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Base class</b>: derives from <see cref="CalloutEngine"/> (Java <c>extends CalloutEngine</c>); the inherited
/// <see cref="CalloutEngine.Start"/> is the entry point used by <c>GridTab.ProcessCallout</c>, so the
/// <c>columnName</c> method named by the <c>AD_Column.Callout</c> string dispatches to <see cref="ColumnName"/>.</para>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><description><b>Bean wrapper</b>: Java writes
/// <c>I_AD_Column column = GridTabWrapper.create(mTab, I_AD_Column.class)</c> and then reads
/// <c>column.getColumnName()</c>/writes <c>column.setIsSelectionColumn(true)</c>. The ported
/// <see cref="Adempiere.Model.GridTabWrapper"/> is a dispatch proxy whose invocation handler still resolves the Java
/// accessor names (<c>getColumnName</c>/<c>setColumnName</c>), while the generated interfaces expose C# properties
/// (<c>get_ColumnName</c>/<c>set_ColumnName</c>), so wrapping the tab would not reach the columns. The two accesses the
/// Java bean performs are therefore written directly through <see cref="GridTab.GetValue(string?)"/>/
/// <see cref="GridTab.SetValue(string?, object?)"/> on the same column names (the generated
/// <see cref="I_AD_Column"/> constants), which is exactly what the wrapper delegates to.</description></item>
/// <item><description><c>column.setIsSelectionColumn(true)</c> → <c>mTab.SetValue(…, "Y")</c>: the house rule keeps
/// dictionary Y/N flags as <c>"Y"</c>/<c>"N"</c>.</description></item>
/// <item><description><c>MColumn.isSuggestSelectionColumn(columnName, caseSensitive)</c> is not a member of the ported
/// <see cref="MColumn"/> (the ported <c>TableCreateColumns</c> documents the same gap and reproduces it privately), so
/// <see cref="IsSuggestSelectionColumn"/> reproduces the Java static method unchanged; only
/// <c>String.equalsIgnoreCase</c>/<c>toUpperCase().indexOf(...)</c> become
/// <see cref="StringComparison.OrdinalIgnoreCase"/> comparisons.</description></item>
/// <item><description><c>Util.isEmpty(columnName, true)</c> →
/// <c>global::Compiere.Util.Util.IsEmpty(columnName, true)</c>.</description></item>
/// </list>
/// <para><b>Location</b>: written into the staging folder <c>Compiere/Model/Stage20</c> and then flattened by the
/// workspace's stage integration into <c>Compiere/Model</c>, so this file is part of the compiled project.</para>
/// </remarks>
public class Callout_AD_Column : CalloutEngine
{
    /// <summary>
    /// Column Name — sets <c>IsSelectionColumn</c> when the column name is one of the suggested selection columns
    /// (Java <c>columnName</c>).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="mTab">Model tab.</param>
    /// <param name="mField">Model field.</param>
    /// <param name="value">The new value.</param>
    /// <returns>Error message or <c>""</c>.</returns>
    public string ColumnName(IDictionary<string, object?> ctx, int windowNo, GridTab mTab, GridField mField,
        object? value)
    {
        var columnName = mTab.GetValue(I_AD_Column.COLUMNNAME_ColumnName) as string;
        if (IsSuggestSelectionColumn(columnName, true))
        {
            mTab.SetValue(I_AD_Column.COLUMNNAME_IsSelectionColumn, "Y");
        }

        //
        return "";
    }

    /// <summary>
    /// Verifies whether a column name is suggested for a selection column
    /// (port of <c>MColumn.isSuggestSelectionColumn(String, boolean)</c>).
    /// </summary>
    /// <param name="columnName">Column name.</param>
    /// <param name="caseSensitive">Whether the comparison is case sensitive.</param>
    /// <returns><see langword="true"/> when the column is a suggested selection column.</returns>
    private static bool IsSuggestSelectionColumn(string? columnName, bool caseSensitive)
    {
        if (global::Compiere.Util.Util.IsEmpty(columnName, true))
        {
            return false;
        }

        //
        if (EqualsName(columnName!, "Value", caseSensitive)
            || EqualsName(columnName!, "Name", caseSensitive)
            || EqualsName(columnName!, "DocumentNo", caseSensitive)
            || EqualsName(columnName!, "Description", caseSensitive))
        {
            return true;
        }

        return columnName!.Contains("Name",
            caseSensitive ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Java's <c>columnName.equals(x) || (!caseSensitive &amp;&amp; columnName.equalsIgnoreCase(x))</c>.
    /// </summary>
    /// <param name="columnName">Column name.</param>
    /// <param name="candidate">Candidate name.</param>
    /// <param name="caseSensitive">Whether the comparison is case sensitive.</param>
    /// <returns><see langword="true"/> when the names match.</returns>
    private static bool EqualsName(string columnName, string candidate, bool caseSensitive)
        => string.Equals(columnName, candidate,
            caseSensitive ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase);
}
