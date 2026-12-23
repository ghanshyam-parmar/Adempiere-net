using Adempiere.Impexp;
using Compiere.Model;
using Compiere.Model.Lookup;
using Compiere.Util;

namespace Adempiere.Print.Export;

/// <summary>
/// Excel Exporter adapter for a <see cref="GridTab"/>.
/// Port of <c>org.adempiere.impexp.GridTabExcelExporter</c> (158 Java lines); Java package
/// <c>org.adempiere.impexp</c> → C# namespace <c>Adempiere.Print.Export</c> per the staging batch that groups the
/// exporter family here (its natural home is the ported <c>Adempiere.Impexp</c> namespace that already contains
/// <see cref="AbstractExcelExporter"/>; see the rebase note).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Process\Staging</c> (staging folders are excluded from compilation);
/// the lead relocates it by its declared namespace after integration.</para>
/// <para><b>Ported members</b> (Java line ranges): <c>m_tab</c> (34), the first constructor (36-40),
/// <c>getColumnCount</c> (49-53), <c>getDisplayType</c> (55-59), <c>getHeaderName</c> (61-65),
/// <c>getFormatPattern</c> (67-70), <c>getRowCount</c> (72-76), <c>getValueAt</c> (78-99), <c>isColumnPrinted</c>
/// (101-115), <c>isFunctionRow</c> (117-121), <c>isPageBreak</c> (123-127), <c>setCurrentRow</c> (129-133),
/// <c>m_buttonLookups</c> (135) and <c>getButtonLookup</c> (137-157). Every Java member that is not POI-only is
/// ported; the only omissions are the POI/workbook pieces listed below. The Java <c>ctx</c> constructor argument is
/// not read there either (the base's <c>getCtx()</c> answers <c>Env.getCtx()</c>), so it is kept for call-site
/// fidelity only.</para>
/// <para><b>Binary XLS/XLSX gap (deliberate, no Apache POI)</b>: in Java this class extends
/// <c>AbstractExcelExporter</c>, whose export loop fills an Apache POI workbook (<c>SXSSFWorkbook</c> for XLSX,
/// <c>HSSFWorkbook</c> for XLS) and streams it as a binary file. The port has no POI dependency and invents none; the
/// already-ported <see cref="AbstractExcelExporter"/> re-targets the same rows/columns to delimited text
/// (<c>CSV</c>/<c>TSV</c>) or an HTML table and applies the Java cell formatting itself (dates through
/// <c>DisplayType.getDateFormat</c>/the column pattern, numbers through <c>DisplayType.getNumberFormat</c>, Yes/No
/// through <c>Msg.getMsg</c>). Every member this subclass implements — column/row counts, printed-column filter, header
/// names, format patterns, display types, cell values, page breaks, function rows and the current-row cursor — is
/// ported unchanged; only the workbook writer behind them is text.</para>
/// <para><b>Documented omissions (POI/Java-only)</b>:</para>
/// <list type="bullet">
/// <item>The second constructor <c>GridTabExcelExporter(Properties, GridTab, boolean isXLSX)</c> and the inherited
/// <c>isXLSX</c> field: in Java the flag only selects POI's streaming XLSX workbook instead of the XLS workbook. The
/// ported base has no binary workbook and no <c>isXLSX</c> field, so the flag has nothing to select (exactly the
/// documented omission of the sibling <c>PrintDataExcelExporter</c>). The text format is chosen by the caller through
/// <see cref="AbstractExcelExporter.Export(System.IO.FileInfo?, Language?, TextExportFormat)"/>.</item>
/// <item>The <c>setFreezePane(0, 1)</c> call in the constructor: a POI worksheet freeze pane has no text counterpart
/// (the ported base omits <c>setFreezePane</c> for the same reason).</item>
/// <item>The <c>ctx</c> argument and the base <c>getCtx()</c>: Java returns <c>Env.getCtx()</c> (the base default), so
/// the subclass adds nothing; the ported base is unchanged.</item>
/// </list>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><c>m_tab.getField(col)</c> → <see cref="GridTab.GetField(int)"/>, which is declared nullable in the port. Java
/// dereferences the result unchecked (a null field would raise a <c>NullPointerException</c>); the column index always
/// comes from the base loop over <see cref="GridTab.GetFieldCount"/> (the same table column count), so the
/// null-forgiving operator reproduces Java's unchecked dereference.</item>
/// <item><c>f.getLookup()</c> → <see cref="GridField.GetLookup"/> (<see cref="Lookup"/>?); <c>lookup.getDisplay(key)</c> →
/// <see cref="Lookup.GetDisplay(object?)"/>.</item>
/// <item><c>new HashMap&lt;String, MLookup&gt;()</c> → <see cref="Dictionary{TKey,TValue}"/> of string to
/// <see cref="MLookup"/>?. Java stores the (possibly null) button lookup in the map so a failed creation is cached too;
/// <see cref="Dictionary{TKey,TValue}.TryGetValue"/> reproduces that (a present key with a null value is returned as
/// <see langword="null"/> without retrying).</item>
/// <item><c>MLookupFactory.get(ctx, WindowNo, 0, AD_Column_ID, DisplayType.Search|List)</c> →
/// <see cref="MLookupFactory.Get(IDictionary{string,object?},int,int,int,int)"/> — the five-argument
/// <c>(ctx, windowNo, tabNo, columnId, adReferenceId)</c> overload, i.e. the Java one with <c>TabNo = 0</c>.</item>
/// <item><c>f.isDisplayed()/isDisplayedGrid()/isEncrypted()/getDisplayType()/getAD_Reference_Value_ID()</c> → the
/// ported <see cref="GridField"/> accessors of the same names; <c>getColumnName().endsWith("_ID")</c> →
/// <see cref="string.EndsWith(string, StringComparison)"/> with ordinal comparison and <c>equals("Record_ID")</c> →
/// ordinal equality.</item>
/// </list>
/// <para><b>Rebase note</b>: the natural home is <c>Adempiere\Impexp\GridTabExcelExporter.cs</c> (namespace
/// <c>Adempiere.Impexp</c>), next to <see cref="AbstractExcelExporter"/> and <c>ArrayExcelExporter</c>; nothing else is
/// required for the move. The class is otherwise self-contained.</para>
/// </remarks>
public class GridTabExcelExporter : AbstractExcelExporter
{
    /// <summary>The exported tab (Java <c>m_tab</c>).</summary>
    private readonly GridTab m_tab;

    /// <summary>Button lookups by column name (Java <c>m_buttonLookups</c>).</summary>
    private readonly Dictionary<string, MLookup?> m_buttonLookups = new(StringComparer.Ordinal);

    /// <summary>
    /// Creates the exporter for a tab.
    /// </summary>
    /// <param name="ctx">Context (not read by Java either; kept for the constructor shape — the base's
    /// <c>GetCtx</c> answers <c>Env.GetCtx()</c>).</param>
    /// <param name="tab">The tab to export.</param>
    public GridTabExcelExporter(IDictionary<string, object?> ctx, GridTab tab)
    {
        //	Java calls setFreezePane(0, 1); a POI freeze pane has no text counterpart (see the type remarks).
        m_tab = tab;
    }

    /// <inheritdoc />
    public override int GetColumnCount()
    {
        return m_tab.GetFieldCount();
    }

    /// <inheritdoc />
    public override int GetDisplayType(int row, int col)
    {
        return m_tab.GetField(col)!.GetDisplayType();
    }

    /// <inheritdoc />
    public override string? GetHeaderName(int col)
    {
        return m_tab.GetField(col)!.GetHeader();
    }

    /// <inheritdoc />
    public override string? GetFormatPattern(int col)
    {
        return null;
    }

    /// <inheritdoc />
    public override int GetRowCount()
    {
        return m_tab.GetRowCount();
    }

    /// <inheritdoc />
    public override object? GetValueAt(int row, int col)
    {
        var field = m_tab.GetField(col)!;
        var key = m_tab.GetValue(row, field.GetColumnName());
        object? value = key;
        var lookup = field.GetLookup();
        //	Java: if (lookup != null) { ; } else if (f.getDisplayType() == DisplayType.Button) lookup = getButtonLookup(f);
        if (lookup is null && field.GetDisplayType() == DisplayType.Button)
        {
            lookup = GetButtonLookup(field);
        }

        //
        if (lookup is not null)
        {
            value = lookup.GetDisplay(key);
        }

        return value;
    }

    /// <inheritdoc />
    public override bool IsColumnPrinted(int col)
    {
        var field = m_tab.GetField(col)!;
        //	Hide not displayed fields
        if (!(field.IsDisplayed() && field.IsDisplayedGrid()))
        {
            return false;
        }

        //	Hide encrypted fields
        if (field.IsEncrypted())
        {
            return false;
        }

        //	Hide simple button fields without a value
        if (field.GetDisplayType() == DisplayType.Button && field.GetAD_Reference_Value_ID() == 0)
        {
            return false;
        }

        return true;
    }

    /// <inheritdoc />
    public override bool IsFunctionRow()
    {
        return false;
    }

    /// <inheritdoc />
    public override bool IsPageBreak(int row, int col)
    {
        return false;
    }

    /// <inheritdoc />
    protected override void SetCurrentRow(int row)
    {
        //	Java body: "; // nothing".
    }

    /// <summary>
    /// Returns the lookup used to display a button field, creating and caching it on first use
    /// (Java <c>getButtonLookup</c>).
    /// </summary>
    /// <param name="field">Button field.</param>
    /// <returns>The lookup, or <see langword="null"/> when the field needs none.</returns>
    private MLookup? GetButtonLookup(GridField field)
    {
        var columnName = field.GetColumnName();
        if (m_buttonLookups.TryGetValue(columnName, out var lookup))
        {
            return lookup;
        }

        //	TODO: refactor with org.compiere.grid.ed.VButton.setField(GridField)
        if (columnName.EndsWith("_ID", StringComparison.Ordinal) && columnName != "Record_ID")
        {
            lookup = MLookupFactory.Get(Env.GetCtx(), field.GetWindowNo(), 0, field.GetAD_Column_ID(),
                DisplayType.Search);
        }
        else if (field.GetAD_Reference_Value_ID() != 0)
        {
            //	Assuming List
            lookup = MLookupFactory.Get(Env.GetCtx(), field.GetWindowNo(), 0, field.GetAD_Column_ID(),
                DisplayType.List);
        }

        //
        m_buttonLookups[columnName] = lookup;
        return lookup;
    }
}
