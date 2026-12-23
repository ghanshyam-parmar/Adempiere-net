using Adempiere.Impexp;

namespace Compiere.Report.Core;

/// <summary>
/// Excel exporter for a report model: it feeds the <see cref="RModel"/>'s columns, headers, display types, values and
/// group-row information to the abstract exporter. Port of <c>org.compiere.report.core.RModelExcelExporter</c>.
/// </summary>
/// <remarks>
/// <para>Java <c>extends AbstractExcelExporter</c>; the port derives from the ported
/// <see cref="AbstractExcelExporter"/> and implements the same abstract members with the same meanings. The Java
/// constructor's explicit <c>super()</c> call has no counterpart (the base constructor is implicit in C#).</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item>The ported <see cref="AbstractExcelExporter"/> writes CSV/TSV/HTML instead of a binary XLSX workbook (see its
/// class remarks for that documented substitution); nothing about it is specific to this subclass.</item>
/// <item><c>RModel.getRColumn(int)</c> is <see langword="internal"/> in the port (the Java access was
/// <c>protected</c> plus package access); this class is in the same assembly and reaches it unchanged.</item>
/// <item><c>getDisplayType(int row, int col)</c> ignores <c>row</c> exactly as Java did.</item>
/// </list>
/// </remarks>
public class RModelExcelExporter : AbstractExcelExporter
{
    /// <summary>The report model (Java <c>m_model</c>).</summary>
    private readonly RModel m_model;

    /// <summary>The row currently being exported (Java <c>m_currentRow</c>).</summary>
    private int m_currentRow;

    /// <summary>
    /// Creates the exporter for a report model (Java <c>RModelExcelExporter(RModel)</c>).
    /// </summary>
    /// <param name="model">the report model.</param>
    public RModelExcelExporter(RModel model)
    {
        m_model = model;
    }

    /// <summary>
    /// The column count of the report model (Java <c>getColumnCount</c>).
    /// </summary>
    /// <returns>the column count.</returns>
    public override int GetColumnCount() => m_model.GetColumnCount();

    /// <summary>
    /// The display type of a column (Java <c>getDisplayType(int, int)</c>); the row is ignored, as in Java.
    /// </summary>
    /// <param name="row">the row (ignored).</param>
    /// <param name="col">the column.</param>
    /// <returns>the display type.</returns>
    public override int GetDisplayType(int row, int col)
    {
        _ = row;
        return m_model.GetRColumn(col).GetDisplayType();
    }

    /// <summary>
    /// The header name of a column (Java <c>getHeaderName(int)</c>).
    /// </summary>
    /// <param name="col">the column.</param>
    /// <returns>the translated column header.</returns>
    public override string? GetHeaderName(int col) => m_model.GetRColumn(col).GetColHeader();

    /// <summary>
    /// The format pattern of a column (Java <c>getFormatPattern(int)</c>): always <see langword="null"/> in the Java
    /// class, i.e. the display type's default format.
    /// </summary>
    /// <param name="col">the column (unused).</param>
    /// <returns>always <see langword="null"/>.</returns>
    public override string? GetFormatPattern(int col)
    {
        _ = col;
        return null;
    }

    /// <summary>
    /// The row count of the report model (Java <c>getRowCount</c>).
    /// </summary>
    /// <returns>the row count.</returns>
    public override int GetRowCount() => m_model.GetRowCount();

    /// <summary>
    /// A cell value from the report model (Java <c>getValueAt(int, int)</c>).
    /// </summary>
    /// <param name="row">the row.</param>
    /// <param name="col">the column.</param>
    /// <returns>the value.</returns>
    public override object? GetValueAt(int row, int col) => m_model.GetValueAt(row, col);

    /// <summary>
    /// Whether a column is printed (Java <c>isColumnPrinted(int)</c>): every column of the report model is.
    /// </summary>
    /// <param name="col">the column (unused).</param>
    /// <returns>always <see langword="true"/>.</returns>
    public override bool IsColumnPrinted(int col)
    {
        _ = col;
        return true;
    }

    /// <summary>
    /// Whether the current row is a function (group/total) row (Java <c>isFunctionRow</c>).
    /// </summary>
    /// <returns><see langword="true"/> for a group row.</returns>
    public override bool IsFunctionRow() => m_model.IsGroupRow(m_currentRow);

    /// <summary>
    /// Whether a page break starts at the cell (Java <c>isPageBreak(int, int)</c>): the Java class never breaks pages.
    /// </summary>
    /// <param name="row">the row (unused).</param>
    /// <param name="col">the column (unused).</param>
    /// <returns>always <see langword="false"/>.</returns>
    public override bool IsPageBreak(int row, int col)
    {
        _ = row;
        _ = col;
        return false;
    }

    /// <summary>
    /// Records the row being exported (Java <c>setCurrentRow</c>, protected).
    /// </summary>
    /// <param name="row">the row.</param>
    protected override void SetCurrentRow(int row) => m_currentRow = row;
}   //  RModelExcelExporter
