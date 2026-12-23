using System.Globalization;
using System.Text;
using Compiere.Util;

namespace Adempiere.Impexp;

/// <summary>
/// The text output formats produced by <see cref="AbstractExcelExporter"/>.
/// </summary>
/// <remarks>
/// Java's <c>AbstractExcelExporter</c> always writes a binary XLSX workbook through Apache POI, so it has no format
/// enum. The port has no POI dependency and produces delimited text (CSV/TSV) or HTML instead; this enum selects which
/// one, see the <see cref="AbstractExcelExporter"/> remarks for the exact gap.
/// </remarks>
public enum TextExportFormat
{
    /// <summary>Comma separated values.</summary>
    Csv,

    /// <summary>Tab separated values.</summary>
    Tsv,

    /// <summary>An HTML table document.</summary>
    Html,

    /// <summary>A real Office Open XML workbook (the in-house <see cref="Compiere.Print.Export.XlsxWriter"/>).</summary>
    Xlsx,
}

/// <summary>
/// Abstract MS Excel format (xls/xlsx) exporter, re-targeted to text output.
/// Port of <c>org.adempiere.impexp.AbstractExcelExporter</c> (696 Java lines).
/// </summary>
/// <remarks>
/// The Java class is a concrete column/row model plus an Apache POI <c>SXSSFWorkbook</c> writer. Every abstract member
/// that subclasses implement is kept unchanged; only the output layer is substituted.
/// <para><b>Binary XLSX/XLS gap (deliberate, no POI):</b> the Java implementation writes a real Office Open XML
/// workbook: <c>SXSSFWorkbook</c> sheets, <c>CellStyle</c>s with thin borders, bold/italic fonts, Excel number/date
/// data formats, frozen panes, column widths, auto-fit and print setup (A4, fit-to-page, header/footer, page breaks as
/// extra worksheets). None of that can be produced as text and no binary writer is invented here. The port therefore
/// renders the same rows and columns into <see cref="TextExportFormat.Csv"/>, <see cref="TextExportFormat.Tsv"/> or
/// <see cref="TextExportFormat.Html"/>:</para>
/// <list type="bullet">
/// <item>Cell values keep the Java formatting semantics: date columns are formatted with
/// <c>DisplayType.getDateFormat</c>, numeric columns with <c>DisplayType.getNumberFormat</c> (using the Java
/// <c>getFormatPattern</c> when present), Yes/No columns with <c>Msg.getMsg</c>, everything else with
/// <c>Util.stripDiacritics</c>. Java leaves the visual formatting to Excel's cell styles; text output has no styles, so
/// the same formats are applied while writing.</item>
/// <item>CSV/TSV quote a field only when it contains the delimiter, a double quote, CR or LF (RFC 4180 style) and use
/// CRLF row terminators. HTML emits a <c>&lt;table&gt;</c> with <c>&lt;th&gt;</c> header cells, escapes the five XML
/// special characters, and applies Java's function-row font (bold + italic) as an inline row style.</item>
/// <item>Page breaks, which Java implements as a new worksheet (named from the page-break cell text when that cell is
/// a string), become a repeated header row plus a new HTML table for HTML. The sheet name itself has no text
/// equivalent: Java passes it to <c>workbook.setSheetName</c> only after the sheet is complete, so an HTML
/// <c>&lt;caption&gt;</c> cannot be emitted retroactively; the name assignment is therefore omitted.</item>
/// <item>Workbook memory management (<c>SXSSF</c> window, <c>flushRows</c>), sheet-name assignment, frozen panes,
/// column widths/auto-size and the print setup (page format, header/footer on the sheet) are omitted: they are POI
/// concepts with no text counterpart. The HTML document carries the parts of the sheet footer that exist in the port
/// (<c>Adempiere.ADEMPIERE_R</c> and the date/time); the Java footer center (<c>Env.getHeader</c>) and the sheet header
/// ("Page &amp;P of &amp;N") are omitted because <c>Env.getHeader</c> and paged output are not available.</item>
/// <item><c>createHeaderFooter</c>, <c>formatPage</c>, <c>fixColumnWidth</c>, <c>getFont</c>, <c>getStyle</c>,
/// <c>getHeaderStyle</c>, <c>getFormatString</c>, <c>initWorkbook</c>, <c>setFreezePane</c>,
/// <c>setAutoSizeColumns</c>, <c>isXLSX</c>, <c>autoSizeColumns</c>, <c>columnSplit</c>/<c>rowSplit</c>, the style
/// cache and the workbook fields are omitted as POI-only. <c>AUTO_FIT_COLUMNS_ON_EXCEL_EXPORT</c>
/// (<c>MSysConfig</c>) is not read for the same reason.</item>
/// <item><c>Env.startBrowser</c> is not ported, so the <c>autoOpen</c> argument cannot open the file; it is honoured
/// only to the extent of a FINE log message when <c>Ini.isClient()</c> is true. Java would launch the desktop
/// browser.</item>
/// <item><c>File.createTempFile("Report_", ".xlsx")</c> → a unique <c>Report_*.csv/.tsv/.html</c> file in the system
/// temp directory; text files are written as UTF-8 without BOM (Java's workbook is binary and encoding-free).</item>
/// </list>
/// </remarks>
public abstract class AbstractExcelExporter
{
    /// <summary>Logger (Java's <c>log</c>, created for the subclass by <c>CLogger.getCLogger(getClass())</c>).</summary>
    protected static readonly CLogger Log = CLogger.GetCLogger(typeof(AbstractExcelExporter));

    /// <summary>Reporting language (Java's <c>language</c>).</summary>
    private Language? language;

    /// <summary>Whether the data already includes the header row (Java's <c>dataIncludeHeader</c>).</summary>
    protected bool dataIncludeHeader = false;

    /// <summary>Number of sheets/pages written (Java's <c>sheetCount</c>).</summary>
    private int sheetCount;

    /// <summary>
    /// Is the current Row a Function Row.
    /// </summary>
    /// <returns><see langword="true"/> if function row.</returns>
    public abstract bool IsFunctionRow();

    /// <summary>
    /// Get Columns Count.
    /// </summary>
    /// <returns>Number of columns.</returns>
    public abstract int GetColumnCount();

    /// <summary>
    /// Get Rows Count.
    /// </summary>
    /// <returns>Number of rows.</returns>
    public abstract int GetRowCount();

    /// <summary>
    /// Set current row.
    /// </summary>
    /// <param name="row">Row index.</param>
    protected abstract void SetCurrentRow(int row);

    /// <summary>
    /// Check if column is printed (displayed).
    /// </summary>
    /// <param name="col">Column index.</param>
    /// <returns><see langword="true"/> if visible.</returns>
    public abstract bool IsColumnPrinted(int col);

    /// <summary>
    /// Get column header name.
    /// </summary>
    /// <param name="col">Column index.</param>
    /// <returns>Header name.</returns>
    public abstract string? GetHeaderName(int col);

    /// <summary>
    /// Get column pattern from Print Format Item.
    /// </summary>
    /// <param name="col">Column index.</param>
    /// <returns>Format pattern, or <see langword="null"/>.</returns>
    public abstract string? GetFormatPattern(int col);

    /// <summary>
    /// Get cell display type (see <see cref="DisplayType"/>).
    /// </summary>
    /// <param name="row">Row index.</param>
    /// <param name="col">Column index.</param>
    /// <returns>Display type.</returns>
    public abstract int GetDisplayType(int row, int col);

    /// <summary>
    /// Get cell value.
    /// </summary>
    /// <param name="row">Row index.</param>
    /// <param name="col">Column index.</param>
    /// <returns>Cell value.</returns>
    public abstract object? GetValueAt(int row, int col);

    /// <summary>
    /// Check if there is a page break on given cell.
    /// </summary>
    /// <param name="row">Row index.</param>
    /// <param name="col">Column index.</param>
    /// <returns><see langword="true"/> if there is a page break.</returns>
    public abstract bool IsPageBreak(int row, int col);

    /// <summary>
    /// Returns the context (Java <c>getCtx</c>).
    /// </summary>
    /// <returns>The ADempiere context.</returns>
    protected IDictionary<string, object?> GetCtx() => Env.GetCtx();

    /// <summary>
    /// Returns the reporting language, initialising it from the context on first use (Java <c>getLanguage</c>).
    /// </summary>
    /// <returns>Reporting language.</returns>
    protected Language GetLanguage()
    {
        var result = language ?? Env.GetLanguage(GetCtx());
        language = result;
        return result;
    }

    /// <summary>
    /// Strips diacritics for the output (Java <c>fixString</c>: "ms excel doesn't support UTF8 charset"). The ported
    /// <see cref="Compiere.Util.Util.StripDiacritics"/> is an identity function (Java 5 behaviour), so the text output
    /// keeps the original characters.
    /// </summary>
    /// <param name="str">String.</param>
    /// <returns>The string.</returns>
    private static string? FixString(string? str) => global::Compiere.Util.Util.StripDiacritics(str);

    /// <summary>
    /// Export to given writer (Java's private <c>export(OutputStream)</c>, re-targeted to text).
    /// </summary>
    /// <param name="writer">Destination writer; the caller owns and closes it (Java's method closes the stream).</param>
    /// <param name="format">Text format to write.</param>
    private void Export(TextWriter writer, TextExportFormat format)
    {
        StartDocument(writer, format);

        var totalRows = GetRowCount();
        var totalColumns = GetColumnCount();

        // Pre-calculate column visibility for performance (this is consistent across all rows)
        var columnPrinted = new bool[totalColumns];
        var colnumMax = 0;

        // Pre-calculate which columns are printed/visible
        for (var col = 0; col < totalColumns; col++)
        {
            columnPrinted[col] = IsColumnPrinted(col);
            if (columnPrinted[col])
            {
                colnumMax++;
            }
        }

        sheetCount = 0;
        CreateTableSheet(writer, format, columnPrinted, colnumMax);

        for (var rownum = 0; rownum < totalRows; rownum++)
        {
            SetCurrentRow(rownum);

            var isPageBreak = false;
            var values = new string?[colnumMax];

            //	for all columns
            var colnum = 0;
            for (var col = 0; col < totalColumns; col++)
            {
                // Use cached column visibility
                if (!columnPrinted[col])
                {
                    continue;
                }

                var cellValue = GetValueAt(rownum, col);
                var displayType = GetDisplayType(rownum, col);
                values[colnum] = FormatCell(cellValue, displayType, col);

                // Page break check (Java also stores the string cell here as the sheet name; see the class remarks).
                if (IsPageBreak(rownum, col))
                {
                    isPageBreak = true;
                }

                colnum++;
            }	//	for all columns

            WriteRow(writer, format, values, isFunction: IsFunctionRow(), isHeader: false);

            // Page Break
            if (isPageBreak)
            {
                CloseTableSheet(writer, format);
                CreateTableSheet(writer, format, columnPrinted, colnumMax);
            }
        }	//	for all rows

        CloseTableSheet(writer, format);
        EndDocument(writer, format);

        // Workbook Info
        if (CLogMgt.IsEnabled(LogLevel.Fine))
        {
            Log.Fine("Export completed - Sheets: " + sheetCount);
        }
    }

    /// <summary>
    /// Export to file.
    /// </summary>
    /// <param name="file">Target file, or <see langword="null"/> for a temporary one (Java allows a null File and
    /// silently writes to a temp file; the port keeps that behaviour).</param>
    /// <param name="exportLanguage">Reporting language.</param>
    public void Export(FileInfo? file, Language? exportLanguage)
        => Export(file, exportLanguage, autoOpen: true);

    /// <summary>
    /// Export to file.
    /// </summary>
    /// <param name="file">Target file, or <see langword="null"/> for a temporary one.</param>
    /// <param name="exportLanguage">Reporting language.</param>
    /// <param name="autoOpen">Ignored except for a FINE log message: Java calls <c>Env.startBrowser</c>, which the port
    /// does not provide.</param>
    public void Export(FileInfo? file, Language? exportLanguage, bool autoOpen)
        => Export(file, exportLanguage, DetectFormat(file), autoOpen);

    /// <summary>
    /// Export to file.
    /// </summary>
    /// <param name="file">Target file, or <see langword="null"/> for a temporary one.</param>
    /// <param name="exportLanguage">Reporting language.</param>
    /// <param name="format">Text format to write.</param>
    public void Export(FileInfo? file, Language? exportLanguage, TextExportFormat format)
        => Export(file, exportLanguage, format, autoOpen: true);

    /// <summary>
    /// Export to file.
    /// </summary>
    /// <param name="file">Target file, or <see langword="null"/> for a temporary one.</param>
    /// <param name="exportLanguage">Reporting language.</param>
    /// <param name="format">Text format to write.</param>
    /// <param name="autoOpen">Ignored except for a FINE log message; see the class remarks.</param>
    public void Export(FileInfo? file, Language? exportLanguage, TextExportFormat format, bool autoOpen)
    {
        language = exportLanguage;
        var target = file ?? CreateTempFile(format);
        if (format == TextExportFormat.Xlsx)
        {
            ExportToXlsx(target);
        }
        else
        {
            using var writer = CreateWriter(target);
            Export(writer, format);
        }

        if (autoOpen && Ini.IsClient())
        {
            //	Java: Env.startBrowser(file.toURI().toString()); Env.startBrowser is not ported.
            Log.Fine("Auto-open is not supported: Env.startBrowser is not ported (" + target.FullName + ")");
        }
    }

    /// <summary>
    /// Export to a temporary CSV file (Java writes a temporary XLSX file).
    /// </summary>
    /// <returns>The generated file.</returns>
    public FileInfo Export() => Export(TextExportFormat.Csv);

    /// <summary>
    /// Export to a temporary file.
    /// </summary>
    /// <param name="format">Text format to write.</param>
    /// <returns>The generated file.</returns>
    public FileInfo Export(TextExportFormat format)
    {
        language = Env.GetLanguage(GetCtx());
        var file = CreateTempFile(format);
        using (var writer = CreateWriter(file))
        {
            Export(writer, format);
        }

        return file;
    }

    /// <summary>
    /// Starts a sheet: opens the HTML table and writes the header row unless the data already contains it
    /// (Java <c>createTableSheet</c> + <c>createTableHeader</c>).
    /// </summary>
    /// <param name="writer">Destination writer.</param>
    /// <param name="format">Text format.</param>
    /// <param name="columnPrinted">Pre-calculated column visibility.</param>
    /// <param name="colnumMax">Number of printed columns.</param>
    private void CreateTableSheet(
        TextWriter writer,
        TextExportFormat format,
        bool[] columnPrinted,
        int colnumMax)
    {
        if (format == TextExportFormat.Html)
        {
            writer.Write("<table>\n");
        }

        if (!dataIncludeHeader)
        {
            WriteHeaderRow(writer, format, columnPrinted, colnumMax);
        }

        sheetCount++;
    }

    /// <summary>
    /// Closes a sheet (Java <c>closeTableSheet</c>; only the HTML representation has a terminator).
    /// </summary>
    /// <param name="writer">Destination writer.</param>
    /// <param name="format">Text format.</param>
    private static void CloseTableSheet(TextWriter writer, TextExportFormat format)
    {
        if (format == TextExportFormat.Html)
        {
            writer.Write("</table>\n");
        }
    }

    /// <summary>
    /// Writes the column header row (Java <c>createTableHeader</c>).
    /// </summary>
    /// <param name="writer">Destination writer.</param>
    /// <param name="format">Text format.</param>
    /// <param name="columnPrinted">Pre-calculated column visibility.</param>
    /// <param name="colnumMax">Number of printed columns.</param>
    private void WriteHeaderRow(TextWriter writer, TextExportFormat format, bool[] columnPrinted, int colnumMax)
    {
        var names = new string?[colnumMax];
        var colnum = 0;
        for (var col = 0; col < columnPrinted.Length; col++)
        {
            if (!columnPrinted[col])
            {
                continue;
            }

            names[colnum] = FixString(GetHeaderName(col));
            colnum++;
        }

        WriteRow(writer, format, names, isFunction: false, isHeader: true);
    }

    /// <summary>
    /// Writes one row in the requested text format.
    /// </summary>
    /// <param name="writer">Destination writer.</param>
    /// <param name="format">Text format.</param>
    /// <param name="values">Formatted cell values (<see langword="null"/> for an empty cell).</param>
    /// <param name="isFunction">Whether this is a function row (Java's bold+italic font for such rows).</param>
    /// <param name="isHeader">Whether this is the header row.</param>
    private static void WriteRow(
        TextWriter writer,
        TextExportFormat format,
        string?[] values,
        bool isFunction,
        bool isHeader)
    {
        switch (format)
        {
            case TextExportFormat.Tsv:
                WriteDelimitedRow(writer, values, '\t');
                break;
            case TextExportFormat.Html:
                WriteHtmlRow(writer, values, isFunction, isHeader);
                break;
            default:
                WriteDelimitedRow(writer, values, ',');
                break;
        }
    }

    /// <summary>
    /// Writes a CSV/TSV row.
    /// </summary>
    /// <param name="writer">Destination writer.</param>
    /// <param name="values">Formatted cell values.</param>
    /// <param name="delimiter">Field delimiter.</param>
    private static void WriteDelimitedRow(TextWriter writer, string?[] values, char delimiter)
    {
        var line = new StringBuilder();
        for (var i = 0; i < values.Length; i++)
        {
            if (i > 0)
            {
                line.Append(delimiter);
            }

            line.Append(QuoteDelimited(values[i] ?? "", delimiter));
        }

        writer.Write(line.ToString());
        writer.Write("\r\n");
    }

    /// <summary>
    /// Writes an HTML table row.
    /// </summary>
    /// <param name="writer">Destination writer.</param>
    /// <param name="values">Formatted cell values.</param>
    /// <param name="isFunction">Whether this is a function row.</param>
    /// <param name="isHeader">Whether this is the header row.</param>
    private static void WriteHtmlRow(TextWriter writer, string?[] values, bool isFunction, bool isHeader)
    {
        if (isFunction && !isHeader)
        {
            writer.Write("<tr style=\"font-weight:bold;font-style:italic\">");
        }
        else
        {
            writer.Write("<tr>");
        }

        var tag = isHeader ? "th" : "td";
        foreach (var value in values)
        {
            writer.Write("<" + tag + ">");
            writer.Write(HtmlEncode(value));
            writer.Write("</" + tag + ">");
        }

        writer.Write("</tr>\n");
    }

    /// <summary>
    /// Writes the HTML document prologue (Java's sheet header/footer setup has no document-level equivalent).
    /// </summary>
    /// <param name="writer">Destination writer.</param>
    /// <param name="format">Text format.</param>
    private static void StartDocument(TextWriter writer, TextExportFormat format)
    {
        if (format != TextExportFormat.Html)
        {
            return;
        }

        writer.Write("<!DOCTYPE html>\n<html>\n<head>\n<meta charset=\"utf-8\"/>\n<title>");
        writer.Write(HtmlEncode(global::Compiere.Adempiere.Name));
        writer.Write("</title>\n</head>\n<body>\n");
    }

    /// <summary>
    /// Writes the HTML document epilogue: the parts of Java's sheet footer that exist in the port.
    /// </summary>
    /// <param name="writer">Destination writer.</param>
    /// <param name="format">Text format.</param>
    private void EndDocument(TextWriter writer, TextExportFormat format)
    {
        if (format != TextExportFormat.Html)
        {
            return;
        }

        //	Java: footer.setRight(new Timestamp(System.currentTimeMillis()) formatted with the DateTime format).
        var now = DateTime.Now;
        writer.Write("<div class=\"footer\">");
        writer.Write(HtmlEncode(global::Compiere.Adempiere.Name));
        writer.Write("</div>\n");
        writer.Write("<div class=\"footer-right\">");
        writer.Write(HtmlEncode(DisplayType.GetDateFormat(DisplayType.DateTime, GetLanguage()).Format(now)));
        writer.Write("</div>\n");
        writer.Write("</body>\n</html>\n");
    }

    /// <summary>
    /// Formats one cell like Java's export loop did, applying the format that Excel's cell style would have applied.
    /// </summary>
    /// <param name="cellValue">Raw cell value.</param>
    /// <param name="displayType">Cell display type.</param>
    /// <param name="col">Column index.</param>
    /// <returns>The formatted text, or <see langword="null"/> for an empty cell.</returns>
    private string? FormatCell(object? cellValue, int displayType, int col)
    {
        if (cellValue is null)
        {
            // Leave cell empty
            return null;
        }

        if (DisplayType.IsDate(displayType))
        {
            if (cellValue is DateTime timestamp)
            {
                return FormatDate(timestamp, col);
            }

            // Fallback for unexpected data type
            return FixString(cellValue.ToString());
        }

        if (DisplayType.IsNumeric(displayType))
        {
            if (cellValue is int or long or short or byte or float or double or decimal)
            {
                try
                {
                    return FormatNumber(
                        Convert.ToDecimal(cellValue, CultureInfo.InvariantCulture), displayType, col);
                }
                catch (OverflowException)
                {
                    // Java writes double.NaN/Infinity; a decimal text writer cannot, so fall back to text.
                    return cellValue.ToString();
                }
            }

            // Fallback for non-numeric in numeric column
            try
            {
                var parsed = decimal.Parse(
                    cellValue.ToString()!, NumberStyles.Float, CultureInfo.InvariantCulture);
                return FormatNumber(parsed, displayType, col);
            }
            catch (FormatException)
            {
                return cellValue.ToString();
            }
            catch (OverflowException)
            {
                return cellValue.ToString();
            }
        }

        if (displayType == DisplayType.YesNo)
        {
            var value = false;
            if (cellValue is bool boolean)
            {
                value = boolean;
            }
            else
            {
                value = "Y".Equals(cellValue);
            }

            return Msg.GetMsg(GetLanguage(), value ? "Y" : "N");
        }

        // String or other types
        return FixString(cellValue.ToString());	//	formatted
    }

    /// <summary>
    /// Formats a date cell (Java's date cell style: the column pattern, else the <see cref="DisplayType.Date"/> format
    /// of the reporting language).
    /// </summary>
    /// <param name="timestamp">Value.</param>
    /// <param name="col">Column index.</param>
    /// <returns>Formatted date.</returns>
    private string FormatDate(DateTime timestamp, int col)
    {
        var formatPattern = GetFormatPattern(col);
        if (formatPattern is not null)
        {
            return new SimpleDateFormat(formatPattern).Format(timestamp);
        }

        return DisplayType.GetDateFormat(DisplayType.Date, GetLanguage()).Format(timestamp);
    }

    /// <summary>
    /// Formats a numeric cell (Java's numeric cell style: the column pattern, else the display type's number format).
    /// </summary>
    /// <param name="value">Value.</param>
    /// <param name="displayType">Display type.</param>
    /// <param name="col">Column index.</param>
    /// <returns>Formatted number.</returns>
    private string FormatNumber(decimal value, int displayType, int col)
    {
        var formatPattern = GetFormatPattern(col);
        return DisplayType.GetNumberFormat(displayType, GetLanguage(), formatPattern).Format(value);
    }

    /// <summary>
    /// Quotes a CSV/TSV field when needed (RFC 4180 style).
    /// </summary>
    /// <param name="value">Field value.</param>
    /// <param name="delimiter">Field delimiter.</param>
    /// <returns>The field, quoted and escaped when necessary.</returns>
    private static string QuoteDelimited(string value, char delimiter)
    {
        if (value.IndexOf(delimiter) < 0
            && value.IndexOf('"') < 0
            && value.IndexOf('\r') < 0
            && value.IndexOf('\n') < 0)
        {
            return value;
        }

        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }

    /// <summary>
    /// Escapes the five XML special characters for HTML output.
    /// </summary>
    /// <param name="value">Raw value.</param>
    /// <returns>Escaped value (empty string for <see langword="null"/>).</returns>
    private static string HtmlEncode(string? value)
    {
        if (value is null)
        {
            return "";
        }

        return value
            .Replace("&", "&amp;")
            .Replace("<", "&lt;")
            .Replace(">", "&gt;")
            .Replace("\"", "&quot;")
            .Replace("'", "&#39;");
    }

    /// <summary>
    /// Determines the text format from the file extension; unknown extensions fall back to CSV, which is also what a
    /// <see langword="null"/> file (temporary file) yields.
    /// </summary>
    /// <param name="file">Target file.</param>
    /// <returns>Text format.</returns>
    private static TextExportFormat DetectFormat(FileInfo? file)
    {
        var extension = file?.Extension;
        if (string.Equals(extension, ".tsv", StringComparison.OrdinalIgnoreCase))
        {
            return TextExportFormat.Tsv;
        }

        if (string.Equals(extension, ".html", StringComparison.OrdinalIgnoreCase)
            || string.Equals(extension, ".htm", StringComparison.OrdinalIgnoreCase))
        {
            return TextExportFormat.Html;
        }

        if (string.Equals(extension, ".xlsx", StringComparison.OrdinalIgnoreCase)
            || string.Equals(extension, ".xls", StringComparison.OrdinalIgnoreCase))
        {
            return TextExportFormat.Xlsx;
        }

        return TextExportFormat.Csv;
    }

    /// <summary>
    /// Creates a unique temporary file with the extension of <paramref name="format"/>.
    /// </summary>
    /// <param name="format">Text format.</param>
    /// <returns>The temp file (not created on disk yet).</returns>
    private static FileInfo CreateTempFile(TextExportFormat format)
    {
        var extension = format switch
        {
            TextExportFormat.Tsv => ".tsv",
            TextExportFormat.Html => ".html",
            TextExportFormat.Xlsx => ".xlsx",
            _ => ".csv",
        };

        return new FileInfo(
            Path.Combine(Path.GetTempPath(), "Report_" + Guid.NewGuid().ToString("N") + extension));
    }

    /// <summary>
    /// Creates the UTF-8 writer used for every text format.
    /// </summary>
    /// <param name="file">Target file.</param>
    /// <returns>The writer (the caller disposes it).</returns>

    /// <summary>
    /// Writes a real Office Open XML workbook through the in-house
    /// <see cref="Compiere.Print.Export.XlsxWriter"/>: the same rows, columns, page breaks and header handling as the
    /// text formats, but as typed cells (dates as serials with a date format, numbers as numbers, everything else as
    /// inline strings). This replaces the POI <c>SXSSFWorkbook</c> writer of the Java class.
    /// </summary>
    /// <param name="file">target file.</param>
    private void ExportToXlsx(FileInfo file)
    {
        var totalRows = GetRowCount();
        var totalColumns = GetColumnCount();
        var columnPrinted = new bool[totalColumns];
        var colnumMax = 0;
        for (var col = 0; col < totalColumns; col++)
        {
            columnPrinted[col] = IsColumnPrinted(col);
            if (columnPrinted[col])
            {
                colnumMax++;
            }
        }

        var sheets = new List<Compiere.Print.Export.XlsxSheet>();
        var rows = new List<Compiere.Print.Export.XlsxRow>();
        var sheetIndex = 1;

        //	Header row (Java: createTableHeader)
        if (!dataIncludeHeader)
        {
            var headerCells = new List<Compiere.Print.Export.XlsxCell>(colnumMax);
            for (var col = 0; col < totalColumns; col++)
            {
                if (columnPrinted[col])
                {
                    headerCells.Add(Compiere.Print.Export.XlsxCell.ForText(GetHeaderName(col), bold: true));
                }
            }

            rows.Add(new Compiere.Print.Export.XlsxRow(headerCells));
        }

        for (var rownum = 0; rownum < totalRows; rownum++)
        {
            SetCurrentRow(rownum);
            var isPageBreak = false;
            var cells = new List<Compiere.Print.Export.XlsxCell>(colnumMax);
            for (var col = 0; col < totalColumns; col++)
            {
                if (!columnPrinted[col])
                {
                    continue;
                }

                var cellValue = GetValueAt(rownum, col);
                var displayType = GetDisplayType(rownum, col);
                cells.Add(ToXlsxCell(cellValue, displayType, col, IsFunctionRow()));
                if (IsPageBreak(rownum, col))
                {
                    isPageBreak = true;
                }
            }

            rows.Add(new Compiere.Print.Export.XlsxRow(cells));
            if (isPageBreak)
            {
                sheets.Add(new Compiere.Print.Export.XlsxSheet("Sheet" + sheetIndex++, rows));
                rows = [];
            }
        }

        sheets.Add(new Compiere.Print.Export.XlsxSheet("Sheet" + sheetIndex, rows));
        Compiere.Print.Export.XlsxWriter.Write(file, new Compiere.Print.Export.XlsxWorkbook(sheets));
    }

    /// <summary>Converts one exporter cell into a typed workbook cell.</summary>
    /// <param name="cellValue">raw value.</param>
    /// <param name="displayType">display type.</param>
    /// <param name="col">column index.</param>
    /// <param name="isFunctionRow">whether the row is a function row (bold+italic, as in Java).</param>
    /// <returns>the cell.</returns>
    private Compiere.Print.Export.XlsxCell ToXlsxCell(object? cellValue, int displayType, int col, bool isFunctionRow)
    {
        if (cellValue is null)
        {
            return Compiere.Print.Export.XlsxCell.ForText(string.Empty, isFunctionRow, isFunctionRow);
        }

        if (DisplayType.IsDate(displayType) && cellValue is DateTime timestamp)
        {
            var pattern = GetFormatPattern(col);
            return Compiere.Print.Export.XlsxCell.ForDate(timestamp, ToExcelDateFormat(pattern), isFunctionRow,
                isFunctionRow);
        }

        if (DisplayType.IsNumeric(displayType) && cellValue is not string)
        {
            try
            {
                var number = Convert.ToDecimal(cellValue, CultureInfo.InvariantCulture);
                return Compiere.Print.Export.XlsxCell.ForNumber(number, GetFormatPattern(col), isFunctionRow,
                    isFunctionRow);
            }
            catch (OverflowException)
            {
                //	fall through to the text form
            }
        }

        return Compiere.Print.Export.XlsxCell.ForText(FormatCell(cellValue, displayType, col), isFunctionRow,
            isFunctionRow);
    }

    /// <summary>Converts a Java date pattern into an Excel number format (they are close but not identical).</summary>
    /// <param name="javaPattern">Java <c>SimpleDateFormat</c> pattern, or <see langword="null"/>.</param>
    /// <returns>an Excel date format code.</returns>
    private static string ToExcelDateFormat(string? javaPattern)
    {
        if (string.IsNullOrEmpty(javaPattern))
        {
            return "dd/MM/yyyy";
        }

        //	Excel understands y/m/d/h/s tokens; Java's extra letters (G, E, D, F) are dropped instead of mistranslated.
        var builder = new System.Text.StringBuilder();
        foreach (var character in javaPattern)
        {
            if (char.IsLetter(character))
            {
                builder.Append(character is 'M' or 'd' or 'y' or 'H' or 'h' or 'm' or 's' or 'S'
                    ? character
                    : ' ');
            }
            else
            {
                builder.Append(character);
            }
        }

        var code = builder.ToString().Trim();
        return code.Length == 0 ? "dd/MM/yyyy" : code;
    }
    private static StreamWriter CreateWriter(FileInfo file)
        => new(file.FullName, append: false, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
}
