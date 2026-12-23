using Adempiere.Core.Domains.Models;
using Adempiere.Eevolution.Grid;
using Compiere.Model;

namespace Adempiere.Spin.Grid;

/// <summary>
/// Browser callout that copies the current field value into every row of every axis column.
/// Port of <c>org.spin.grid.BrowseAxisColumnSelection</c> (54 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Spin\Staging</c> (staging folders are excluded from compilation);
/// Java package <c>org.spin.grid</c> -&gt; C# namespace <see cref="Adempiere.Spin.Grid"/> (the mapping used for
/// <c>org.eevolution.grid</c> is <see cref="Adempiere.Eevolution.Grid"/>).</para>
/// <para><b>Missing base class (documented gap)</b>: Java declares
/// <c>public class BrowseAxisColumnSelection extends org.eevolution.grid.BrowserCallOutEngine</c>.
/// <c>BrowserCallOutEngine</c> (146 Java lines, itself extending <c>org.compiere.model.CalloutEngine</c> and
/// implementing <c>BrowserCallOut</c>) is not ported, and its <c>start(Properties, String, int, BrowserRow,
/// GridField, Object, Object, int, int)</c> dispatcher is exactly what the ported
/// <see cref="BrowserRow.ProcessCallOut"/> locates by reflection (it looks for a <c>Start</c>/<c>start</c> method with
/// that argument list and reports <c>"Callout Invalid: "</c> otherwise). This staged class therefore declares no base
/// and repeats no base contract: Java's only member, <see cref="SelectAllRows"/>, keeps its Java name, argument list
/// and return value, and the class must be re-derived from <c>Adempiere.Eevolution.Grid.BrowserCallOutEngine</c> (same
/// substitution precedent as the ported <c>FunctionalDocsForSmartBrowse</c>, which dropped the unported
/// <c>AbstractDocumentationSource</c> base and documents the re-derivation). Nothing else is invented: the method
/// body behaves like Java's once the base supplies the dispatch.</para>
/// <para><b>Documented substitutions inside the body</b>:</para>
/// <list type="bullet">
/// <item><c>java.util.Properties ctx</c> -&gt; <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>; <c>java.lang.Object</c> -&gt; <see cref="object"/>, nullable because
/// Java's parameters are unconstrained; the remaining parameters keep their Java types (<see cref="BrowserRow"/>,
/// <see cref="GridField"/>, <see langword="int"/>). The Java method also ignores <c>ctx</c>, <c>WindowNo</c>,
/// <c>value</c>, <c>oldValue</c>, <c>currentRow</c> and <c>currentColumn</c>; they stay in the signature because the
/// callout dispatcher's reflection contract requires them.</item>
/// <item><b>MBrowseField gap</b>: Java iterates <c>row.getBrowserFields()</c> - a
/// <c>LinkedHashMap&lt;Integer, MBrowseField&gt;</c> - and reads <c>getAxis_Column_ID()</c> and
/// <c>getAD_View_Column().getColumnName()</c>. The ported <see cref="BrowserRow.GetBrowserFields"/> returns the
/// generated <see cref="X_AD_Browse_Field"/> rows instead (see the <c>MBrowseField</c> substitution in
/// <see cref="BrowserRow"/>); <see cref="X_AD_Browse_Field.Axis_Column_ID"/> is the same generated column Java
/// inherits, and the view-column name is resolved by loading the generated <see cref="X_AD_View_Column"/> through
/// <see cref="X_AD_Browse_Field.AD_View_Column_ID"/> exactly as <c>BrowserRow.getViewColumnName</c> does. The ported
/// <see cref="X_AD_View_Column.ColumnName"/> is nullable while Java's getter is not, so it is null-coalesced to
/// <see cref="string.Empty"/> (the same handling as the ported <c>BrowserRow.GetViewColumnName</c>).</item>
/// <item>The Java stream pipeline <c>entrySet().stream().filter(...).forEach(...)</c> becomes a
/// <see langword="foreach"/> whose <c>continue</c> reproduces the filter (the same mapping the ported
/// <c>CloseExpiredSessions</c> documents).</item>
/// <item><c>field.getValue()</c> -&gt; <see cref="GridField.GetValue"/>; <c>row.setValue(String, Object)</c> -&gt;
/// <see cref="BrowserRow.SetValue(string, object?)"/>, which addresses the current row exactly as Java's two-argument
/// overload did.</item>
/// </list>
/// </remarks>
public class BrowseAxisColumnSelection
{
    /// <summary>
    /// Sets the current field value in every axis column of the browser row (Java's <c>selectAllRows</c>).
    /// </summary>
    /// <param name="ctx">Context (unused by the Java body).</param>
    /// <param name="WindowNo">Window number (unused by the Java body).</param>
    /// <param name="row">Browser row whose axis columns are updated (Java's <c>BrowserRow</c>).</param>
    /// <param name="field">Field that holds the value to copy (Java's <c>GridField</c>).</param>
    /// <param name="value">New value (unused by the Java body).</param>
    /// <param name="oldValue">Old value (unused by the Java body).</param>
    /// <param name="currentRow">Current row (unused by the Java body).</param>
    /// <param name="currentColumn">Current column (unused by the Java body).</param>
    /// <returns>An empty string, i.e. "no error" for the callout dispatcher.</returns>
    public string SelectAllRows(IDictionary<string, object?> ctx, int WindowNo, BrowserRow row, GridField field,
        object? value, object? oldValue, int currentRow, int currentColumn)
    {
        //	Java: row.getBrowserFields().entrySet().stream()
        //		.filter(fieldToFind -> fieldToFind.getValue().getAxis_Column_ID() != 0)
        //		.forEach(fieldToSet -> row.setValue(...));
        foreach (var fieldToFind in row.GetBrowserFields())
        {
            if (fieldToFind.Value.Axis_Column_ID == 0)
            {
                continue;
            }

            var viewColumn = new X_AD_View_Column(fieldToFind.Value.GetCtx(), fieldToFind.Value.AD_View_Column_ID,
                fieldToFind.Value.Get_TrxName());
            row.SetValue(viewColumn.ColumnName ?? "", field.GetValue());
        }

        return "";
    }
}
