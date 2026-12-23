using Adempiere.Impexp;
using Compiere.Util;

namespace Adempiere.Print.Export;

/// <summary>
/// Excel exporter from an <c>ArrayList</c> of rows.
/// Port of <c>org.adempiere.impexp.ArrayExcelExporter</c> (128 Java lines); Java package
/// <c>org.adempiere.impexp</c> → C# namespace <c>Adempiere.Print.Export</c> per the staging batch that groups the
/// exporter family here (its natural home is the ported <c>Adempiere.Impexp</c> namespace that already contains
/// <see cref="AbstractExcelExporter"/>; see the rebase note).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Process\Staging</c> (staging folders are excluded from compilation);
/// the lead relocates it by its declared namespace after integration.</para>
/// <para><b>Ported members</b> (Java line ranges): <c>context</c>/<c>data</c> (30-31), the constructor (39-44),
/// <c>getCtx</c> (46-49, see the gap below), <c>getColumnCount</c> (51-54), <c>getDisplayType</c> (56-81),
/// <c>getHeaderName</c> (83-91), <c>getFormatPattern</c> (93-96), <c>getRowCount</c> (98-101),
/// <c>getValueAt</c> (103-108), <c>isColumnPrinted</c> (110-113), <c>isFunctionRow</c> (115-118),
/// <c>isPageBreak</c> (120-123) and <c>setCurrentRow</c> (125-127). All cell-model members are ported unchanged; only
/// the POI workbook writer behind them is text (see the base class remarks).</para>
/// <para><b>Documented gap — <c>getCtx()</c> override.</b> Java overrides <c>AbstractExcelExporter.getCtx()</c> to return
/// the <c>context</c> passed to the constructor; every Java consumer of that context (the reporting language chosen by
/// <c>getLanguage()</c> for date/number formats and message translation) then follows it. In the port
/// <see cref="AbstractExcelExporter.GetCtx"/> is not virtual (its internal <c>GetLanguage()</c> calls it directly), so a
/// subclass override cannot be expressed and the <c>context</c> argument cannot reach the base. The constructor keeps
/// the Java argument for call-site fidelity, but it is not stored: a caller that needs a specific reporting language
/// must pass it to <see cref="AbstractExcelExporter.Export(System.IO.FileInfo?, Language?, TextExportFormat)"/> instead
/// (that argument sets the base's language and is used by <see cref="GetHeaderName"/> through
/// <see cref="AbstractExcelExporter.GetLanguage"/>). Re-targeting this class after <c>GetCtx</c> becomes virtual is the
/// only edit needed; the override then returns the stored context exactly as in Java.</para>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><c>java.util.ArrayList&lt;ArrayList&lt;Object&gt;&gt;</c> → <see cref="List{T}"/> of
/// <see cref="List{T}"/> of <see cref="object"/>?; <c>super.dataIncludeHeader</c> (Java <c>Boolean</c>, auto-unboxed by
/// the assignment) → the base field <c>dataIncludeHeader</c> (a <see cref="bool"/>).</item>
/// <item><c>java.sql.Timestamp</c> → <see cref="DateTime"/>; <c>value instanceof Number</c> → the CLR numeric types
/// (<see cref="sbyte"/>, <see cref="byte"/>, <see cref="short"/>, <see cref="ushort"/>, <see cref="int"/>,
/// <see cref="uint"/>, <see cref="long"/>, <see cref="ulong"/>, <see cref="float"/>, <see cref="double"/>,
/// <see cref="decimal"/>); <c>value instanceof Integer</c> → <see cref="int"/>; <c>value instanceof Boolean</c> →
/// <see cref="bool"/>; <c>DisplayType.String</c> → <see cref="DisplayType.StringType"/> (the port renames that constant
/// because <c>String</c> is a language keyword).</item>
/// <item>Java's <c>if (value == null) ;</c> empty branch is spelled as the explicit <c>value is null</c> return of
/// <c>-1</c> (the value Java's fall-through produces); the house rule forbids the empty <c>if/else</c> form.</item>
/// <item><c>Msg.translate(getLanguage(), name)</c> → <see cref="Msg.Translate(Language, string?)"/>; <c>Util.isEmpty</c>
/// → <see cref="global::Compiere.Util.Util.IsEmpty(string?)"/>. Java's <c>o != null ? o.toString() : null</c> → the
/// null-conditional <see cref="object.ToString"/> of <see cref="List{T}"/> element access.</item>
/// <item><c>getColumnCount()</c>/<c>getValueAt()</c> index the outer list unchecked; a missing row/column raises the
/// same kind of out-of-range failure as Java's <c>ArrayList.get</c> (the port's exception type is
/// <see cref="ArgumentOutOfRangeException"/>).</item>
/// </list>
/// <para><b>Rebase note</b>: the natural home is <c>Adempiere\Impexp\ArrayExcelExporter.cs</c> (namespace
/// <c>Adempiere.Impexp</c>), next to <see cref="AbstractExcelExporter"/> and <c>GridTabExcelExporter</c>; the only
/// follow-up is the <c>GetCtx</c> virtualisation documented above.</para>
/// </remarks>
public class ArrayExcelExporter : AbstractExcelExporter
{
    /// <summary>The rows exported (Java <c>data</c>).</summary>
    private readonly List<List<object?>> data;

    /// <summary>
    /// Creates an exporter for prepared rows.
    /// </summary>
    /// <param name="context">Context (see the <c>getCtx()</c> gap in the type remarks: it cannot reach the ported base,
    /// so it is not stored).</param>
    /// <param name="data">Rows of cell values; row 0 holds the headers when <paramref name="dataIncludeHeader"/> is
    /// <see langword="false"/>, or is itself the first data row when it is <see langword="true"/>.</param>
    /// <param name="dataIncludeHeader">Whether <paramref name="data"/> already includes the header row (Java's
    /// <c>Boolean</c> parameter, auto-unboxed by the base assignment).</param>
    public ArrayExcelExporter(IDictionary<string, object?> context, List<List<object?>> data, bool dataIncludeHeader)
    {
        //	Java: super(); — the ported base has no constructor body (see AbstractExcelExporter remarks).
        this.data = data;
        this.dataIncludeHeader = dataIncludeHeader;
    }

    /// <inheritdoc />
    public override int GetColumnCount()
    {
        return data[0].Count;
    }

    /// <inheritdoc />
    public override int GetDisplayType(int row, int col)
    {
        var value = data[row][col];
        if (value is null)
        {
            return -1;
        }

        if (value is DateTime)
        {
            return DisplayType.Date;
            //	TODO: handle DateTime
        }

        if (value is int)
        {
            return DisplayType.Integer;
        }

        if (value is sbyte or byte or short or ushort or uint or long or ulong or float or double or decimal)
        {
            return DisplayType.Number;
        }

        if (value is bool)
        {
            return DisplayType.YesNo;
        }

        return DisplayType.StringType;
    }

    /// <inheritdoc />
    public override string? GetHeaderName(int col)
    {
        var name = data[0][col]?.ToString();
        //	Declared nullable: Java returns the untranslated (possibly null) name when nothing was translated.
        string? nameTrl = Msg.Translate(GetLanguage(), name);
        if (global::Compiere.Util.Util.IsEmpty(nameTrl))
        {
            nameTrl = name;
        }

        return nameTrl;
    }

    /// <inheritdoc />
    public override string? GetFormatPattern(int col)
    {
        return null;
    }

    /// <inheritdoc />
    public override int GetRowCount()
    {
        return data.Count;
    }

    /// <inheritdoc />
    public override object? GetValueAt(int row, int col)
    {
        return data[row][col];
    }

    /// <inheritdoc />
    public override bool IsColumnPrinted(int col)
    {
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
        //	Java body: empty.
    }
}
