using System.Globalization;
using System.Text;
using Adempiere.Impexp;
using Adempiere.Util;
using Compiere.Model;
using Compiere.Util;

namespace Adempiere.Excel;

/// <summary>
/// A merged cell range of a <see cref="SmjXlsSheet"/> (Java's POI <c>CellRangeAddress</c>).
/// </summary>
/// <param name="FirstRow">First row of the range.</param>
/// <param name="FirstColumn">First column of the range.</param>
/// <param name="LastRow">Last row of the range.</param>
/// <param name="LastColumn">Last column of the range.</param>
public readonly record struct SmjXlsMergedRegion(int FirstRow, int FirstColumn, int LastRow, int LastColumn)
{
    /// <summary>
    /// Whether the range covers the given cell.
    /// </summary>
    /// <param name="row">Row index.</param>
    /// <param name="column">Column index.</param>
    /// <returns><see langword="true"/> when the cell belongs to the range.</returns>
    public bool Contains(int row, int column)
        => row >= FirstRow && row <= LastRow && column >= FirstColumn && column <= LastColumn;

    /// <summary>
    /// Whether the given cell is the top-left anchor of the range (the cell that carries the text in HTML output).
    /// </summary>
    /// <param name="row">Row index.</param>
    /// <param name="column">Column index.</param>
    /// <returns><see langword="true"/> for the anchor cell.</returns>
    public bool IsAnchor(int row, int column) => row == FirstRow && column == FirstColumn;
}

/// <summary>
/// A row of a <see cref="SmjXlsSheet"/> (Java's POI <c>HSSFRow</c>, reduced to the cell text).
/// </summary>
/// <remarks>
/// Java creates cells with <c>row.createCell(short)</c> and then calls <c>setCellStyle</c>/<c>setCellType</c>/
/// <c>setCellValue</c>; the port keeps only the value, so the three calls collapse into
/// <see cref="SetCellValue(int, string?)"/>. Gaps between created columns stay empty cells, like POI's blank cells.
/// </remarks>
public sealed class SmjXlsRow
{
    /// <summary>Cell values, indexed by column.</summary>
    private readonly List<string?> cells = [];

    /// <summary>Number of cells created in this row.</summary>
    public int CellCount => cells.Count;

    /// <summary>
    /// Returns the text of a cell.
    /// </summary>
    /// <param name="column">Column index.</param>
    /// <returns>The cell text, or <see langword="null"/> when the cell does not exist.</returns>
    public string? GetCell(int column) => column < cells.Count ? cells[column] : null;

    /// <summary>
    /// Sets the text of a cell, creating the preceding cells when the column is not the next append position.
    /// </summary>
    /// <param name="column">Column index.</param>
    /// <param name="value">Cell text.</param>
    public void SetCellValue(int column, string? value)
    {
        while (cells.Count <= column)
        {
            cells.Add(null);
        }

        cells[column] = value;
    }
}

/// <summary>
/// A worksheet of a <see cref="SmjXlsWorkbook"/> (Java's POI <c>HSSFSheet</c>, reduced to rows and merged ranges).
/// </summary>
public sealed class SmjXlsSheet
{
    /// <summary>Rows of the sheet, in creation order.</summary>
    private readonly List<SmjXlsRow> rows = [];

    /// <summary>Merged ranges of the sheet.</summary>
    private readonly List<SmjXlsMergedRegion> mergedRegions = [];

    /// <summary>
    /// Creates a sheet.
    /// </summary>
    /// <param name="name">Sheet name (Java also uses it for the physical worksheet name; the text output uses it as
    /// document title).</param>
    public SmjXlsSheet(string name) => Name = name;

    /// <summary>The sheet name.</summary>
    public string Name { get; }

    /// <summary>Number of rows.</summary>
    public int RowCount => rows.Count;

    /// <summary>
    /// Creates the next row (Java's <c>sheet.createRow(rowIndex)</c>; rows are created sequentially, so the next index is
    /// the current row count).
    /// </summary>
    /// <returns>The new row.</returns>
    public SmjXlsRow CreateRow()
    {
        var row = new SmjXlsRow();
        rows.Add(row);
        return row;
    }

    /// <summary>
    /// Returns a row.
    /// </summary>
    /// <param name="rowIndex">Row index.</param>
    /// <returns>The row.</returns>
    public SmjXlsRow GetRow(int rowIndex) => rows[rowIndex];

    /// <summary>
    /// Merges a range of cells (Java's <c>sheet.addMergedRegion(CellRangeAddress)</c>).
    /// </summary>
    /// <param name="region">Range to merge.</param>
    public void AddMergedRegion(SmjXlsMergedRegion region) => mergedRegions.Add(region);

    /// <summary>
    /// The number of cells of the widest row, used to keep delimited output rectangular.
    /// </summary>
    /// <returns>The maximum cell count over all rows.</returns>
    public int GetMaxColumnCount()
    {
        var count = 0;
        foreach (var row in rows)
        {
            if (row.CellCount > count)
            {
                count = row.CellCount;
            }
        }

        return count;
    }

    /// <summary>
    /// Finds the merged range that covers a cell.
    /// </summary>
    /// <param name="rowIndex">Row index.</param>
    /// <param name="column">Column index.</param>
    /// <returns>The covering range, or <see langword="null"/>.</returns>
    public SmjXlsMergedRegion? FindMergedRegion(int rowIndex, int column)
    {
        foreach (var region in mergedRegions)
        {
            if (region.Contains(rowIndex, column))
            {
                return region;
            }
        }

        return null;
    }
}

/// <summary>
/// A text workbook: the replacement for Java's POI <c>HSSFWorkbook</c>.
/// </summary>
/// <remarks>
/// Java's <see cref="SmjXlsReport"/> returns a real binary Excel workbook and writes it with
/// <c>HSSFWorkbook.write(OutputStream)</c>. No Apache POI dependency exists in this port, so the workbook keeps only what
/// the text formats can represent - sheets, rows, cell text and merged ranges - and serialises to
/// <see cref="TextExportFormat.Csv"/>, <see cref="TextExportFormat.Tsv"/> or <see cref="TextExportFormat.Html"/>.
/// <para>
/// Delimited output writes the cells of every row and pads short rows with empty fields up to the widest row, so the
/// table stays rectangular (Java's merged header cells occupy their full width in Excel). HTML output honours the merged
/// ranges with <c>colspan</c>/<c>rowspan</c> on the anchor cell. Styles, fonts, borders, drawing anchors, pictures, column
/// widths, cell types and sheet-level page setup are POI concepts with no text counterpart and are omitted (the same gap
/// the ported <c>Compiere.Impexp.AbstractExcelExporter</c> documents).
/// </para>
/// </remarks>
public sealed class SmjXlsWorkbook
{
    /// <summary>Sheets of the workbook, in creation order.</summary>
    private readonly List<SmjXlsSheet> sheets = [];

    /// <summary>
    /// Creates a sheet (Java's <c>book.createSheet(name)</c>).
    /// </summary>
    /// <param name="name">Sheet name.</param>
    /// <returns>The new sheet.</returns>
    public SmjXlsSheet CreateSheet(string name)
    {
        var sheet = new SmjXlsSheet(name);
        sheets.Add(sheet);
        return sheet;
    }

    /// <summary>
    /// Serialises the workbook as text (Java's <c>HSSFWorkbook.write(OutputStream)</c>).
    /// </summary>
    /// <param name="writer">Destination writer (the caller owns it).</param>
    /// <param name="format">Text format to write.</param>
    public void Write(TextWriter writer, TextExportFormat format)
    {
        if (format == TextExportFormat.Html)
        {
            StartDocument(writer);
        }

        foreach (var sheet in sheets)
        {
            WriteSheet(writer, sheet, format);
        }

        if (format == TextExportFormat.Html)
        {
            EndDocument(writer);
        }
    }

    /// <summary>
    /// Writes one sheet.
    /// </summary>
    /// <param name="writer">Destination writer.</param>
    /// <param name="sheet">Sheet to write.</param>
    /// <param name="format">Text format.</param>
    private static void WriteSheet(TextWriter writer, SmjXlsSheet sheet, TextExportFormat format)
    {
        if (format == TextExportFormat.Html)
        {
            writer.Write("<table>\n");
        }

        var columnCount = sheet.GetMaxColumnCount();
        for (var rowIndex = 0; rowIndex < sheet.RowCount; rowIndex++)
        {
            var row = sheet.GetRow(rowIndex);
            if (format == TextExportFormat.Html)
            {
                WriteHtmlRow(writer, sheet, rowIndex, row);
            }
            else
            {
                WriteDelimitedRow(writer, row, columnCount,
                    format == TextExportFormat.Tsv ? '\t' : ',');
            }
        }

        if (format == TextExportFormat.Html)
        {
            writer.Write("</table>\n");
        }
    }

    /// <summary>
    /// Writes a CSV/TSV row, padded to the sheet width.
    /// </summary>
    /// <param name="writer">Destination writer.</param>
    /// <param name="row">Row to write.</param>
    /// <param name="columnCount">Number of columns of the sheet.</param>
    /// <param name="delimiter">Field delimiter.</param>
    private static void WriteDelimitedRow(TextWriter writer, SmjXlsRow row, int columnCount, char delimiter)
    {
        var line = new StringBuilder();
        for (var column = 0; column < columnCount; column++)
        {
            if (column > 0)
            {
                line.Append(delimiter);
            }

            line.Append(QuoteDelimited(row.GetCell(column), delimiter));
        }

        writer.Write(line.ToString());
        writer.Write("\r\n");
    }

    /// <summary>
    /// Writes an HTML table row, emitting the merged ranges as span attributes.
    /// </summary>
    /// <param name="writer">Destination writer.</param>
    /// <param name="sheet">Sheet being written (supplies the merged ranges).</param>
    /// <param name="rowIndex">Index of the row.</param>
    /// <param name="row">Row to write.</param>
    private static void WriteHtmlRow(TextWriter writer, SmjXlsSheet sheet, int rowIndex, SmjXlsRow row)
    {
        writer.Write("<tr>");
        for (var column = 0; column < row.CellCount; column++)
        {
            var region = sheet.FindMergedRegion(rowIndex, column);
            if (region is SmjXlsMergedRegion merged)
            {
                //	A merged range is rendered once, by its anchor cell; the covered cells are not written.
                if (!merged.IsAnchor(rowIndex, column))
                {
                    continue;
                }

                writer.Write("<td");
                WriteSpanAttribute(writer, "colspan", merged.LastColumn - merged.FirstColumn + 1);
                WriteSpanAttribute(writer, "rowspan", merged.LastRow - merged.FirstRow + 1);
                writer.Write('>');
                writer.Write(HtmlEncode(row.GetCell(column)));
                writer.Write("</td>");
            }
            else
            {
                writer.Write("<td>");
                writer.Write(HtmlEncode(row.GetCell(column)));
                writer.Write("</td>");
            }
        }

        writer.Write("</tr>\n");
    }

    /// <summary>
    /// Writes a span attribute when the span is larger than one cell.
    /// </summary>
    /// <param name="writer">Destination writer.</param>
    /// <param name="name">Attribute name.</param>
    /// <param name="value">Span size.</param>
    private static void WriteSpanAttribute(TextWriter writer, string name, int value)
    {
        if (value > 1)
        {
            writer.Write(' ');
            writer.Write(name);
            writer.Write("=\"");
            writer.Write(value.ToString(CultureInfo.InvariantCulture));
            writer.Write('"');
        }
    }

    /// <summary>
    /// Writes the HTML document prologue (Java's workbook carries no document prologue; the sheet name becomes the
    /// document title, which is the only text equivalent of the worksheet name).
    /// </summary>
    /// <param name="writer">Destination writer.</param>
    private void StartDocument(TextWriter writer)
    {
        var title = sheets.Count > 0 ? sheets[0].Name : "";
        writer.Write("<!DOCTYPE html>\n<html>\n<head>\n<meta charset=\"utf-8\"/>\n<title>");
        writer.Write(HtmlEncode(title));
        writer.Write("</title>\n</head>\n<body>\n");
    }

    /// <summary>
    /// Writes the HTML document epilogue.
    /// </summary>
    /// <param name="writer">Destination writer.</param>
    private static void EndDocument(TextWriter writer) => writer.Write("</body>\n</html>\n");

    /// <summary>
    /// Quotes a CSV/TSV field when needed (RFC 4180 style).
    /// </summary>
    /// <param name="value">Field value.</param>
    /// <param name="delimiter">Field delimiter.</param>
    /// <returns>The field, quoted and escaped when necessary.</returns>
    private static string QuoteDelimited(string? value, char delimiter)
    {
        var text = value ?? "";
        if (text.IndexOf(delimiter) < 0
            && text.IndexOf('"') < 0
            && text.IndexOf('\r') < 0
            && text.IndexOf('\n') < 0)
        {
            return text;
        }

        return "\"" + text.Replace("\"", "\"\"") + "\"";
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
}

/// <summary>
/// Creates the XLS report of the <c>T_Report</c> table honouring the custom report column settings.
/// Port of <c>org.adempiere.excel.SmjXlsReport</c> (585 Java lines).
/// </summary>
/// <remarks>
/// Text output of the ported treasury-report export. The class builds the report layout (title block, report-column
/// header, data rows with their line styles and hierarchy indentation) and serialises it through
/// <see cref="SmjXlsWorkbook"/>.
/// <para><b>Binary XLS gap (deliberate, no Apache POI):</b> the Java class produces an <c>HSSFWorkbook</c> with
/// <c>HSSFCellStyle</c>s (wrap text, centre/justify/right alignment, top alignment), <c>HSSFFont</c>s (Arial 13 bold for
/// the titles, Arial 12 bold for report titles, Arial 10 for the data), medium/double top borders with the bottom-border
/// colour 8, a merged title block, an embedded company logo (<c>HSSFPatriarch</c>/<c>HSSFClientAnchor</c>/
/// <c>HSSFWorkbook.PICTURE_TYPE_PNG</c>) and fixed column widths (13/60/15 characters). None of that can be represented
/// as text and no binary writer is invented here. The port therefore renders the same rows, cells, merges and hierarchy
/// into <see cref="TextExportFormat.Csv"/>, <see cref="TextExportFormat.Tsv"/> or <see cref="TextExportFormat.Html"/>
/// (the precedent of the ported <c>Compiere.Impexp.AbstractExcelExporter</c>).</para>
/// <list type="bullet">
/// <item>Omitted as POI-only: every <c>HSSFFont</c>/<c>HSSFCellStyle</c> (alignment, wrap, bold, border, colour),
/// <c>sheet.setColumnWidth</c>, the drawing patriarch/anchor and <c>book.addPicture</c>, and <c>HSSFRichTextString</c>
/// (the port stores the plain <see cref="string"/>). The Java code only reads the style variables for appearance, so the
/// line-style branches that created a row/cell still do so, and the branches that only changed a style
/// (<c>"L"</c>/<c>"D"</c>, the <c>"X"</c> total-line style) produce no extra row in text output.</item>
/// <item>The logo block keeps its five leading empty rows and reads the image through <see cref="MImage.Get"/> so the
/// parameter is still exercised, but the bytes cannot be embedded: a single INFO log line records the omitted image (the
/// Java code adds it as a PNG picture).</item>
/// <item><c>generate</c> returns <see cref="SmjXlsWorkbook"/> instead of <c>HSSFWorkbook</c>;
/// <c>tofile</c> writes the text file (<c>.csv</c>, <c>.tsv</c> or <c>.html</c> instead of <c>.xls</c>) to the system temp
/// directory under the same <c>StringUtils.makePrefix(generalTitle[0])</c> name. <c>wb.write(FileOutputStream)</c> →
/// <see cref="SmjXlsWorkbook.Write(TextWriter, TextExportFormat)"/> over a UTF-8 (no BOM) writer.</item>
/// <item><c>log.isLoggable(Level.FINE)</c> has no C# counterpart on <see cref="CLogger"/>, so it becomes
/// <see cref="CLogMgt.IsEnabled(LogLevel)"/> (the ported <c>AbstractExcelExporter</c> precedent);
/// <c>System.getProperty("java.io.tmpdir")</c> → <see cref="Path.GetTempPath"/>;
/// <c>System.getProperty("file.separator")</c> → <see cref="Path.DirectorySeparatorChar"/>.</item>
/// <item><c>BigDecimal.setScale(2, ROUND_HALF_UP)</c> + <c>new DecimalFormat("###,###,###,##0.00")</c> →
/// <see cref="Math.Round(decimal, int, MidpointRounding)"/> with <see cref="MidpointRounding.AwayFromZero"/> (Java's
/// <c>HALF_UP</c>) and the equivalent .NET pattern <c>"#,##0.00"</c> with <see cref="CultureInfo.InvariantCulture"/>
/// (the Java pattern only repeats the thousand separators, which .NET's grouping already applies).</item>
/// <item><c>LinkedList&lt;ReportTO&gt;</c> is kept; the Java <c>Iterator</c> loop becomes a <c>foreach</c>.
/// <c>Integer logoId</c> is <see cref="int"/>?: Java's <c>if (logoId &gt; 0)</c> autounboxes and would throw a
/// <c>NullPointerException</c> for a null value, the port treats a missing id as "no logo" (<c>is int</c> pattern) because
/// the nullable-value-type rules forbid <c>.Value</c>.</item>
/// <item>Java's <c>HSSFRichTextString(null)</c> throws <c>IllegalArgumentException</c> (for example in the <c>"Z"</c>
/// double-total branch, whose <c>new ReportTO()</c> has no name/description/amounts). The port writes an empty cell
/// instead, which keeps the row/column shape the Java code intends.</item>
/// <item>The local row cursor <c>fila</c> is replaced by the sheet's row count: rows are only ever created sequentially, so
/// <c>fila</c> always equals <c>sheet.getLastRowNum()+1</c> and the merged-range arithmetic
/// (<c>new CellRangeAddress(fila-1, 0, fila-1, endRegion)</c>) becomes <c>sheet.RowCount - 1</c>.</item>
/// </list>
/// </remarks>
public class SmjXlsReport
{
    /// <summary>Logger (Java's public <c>log</c> field).</summary>
    public CLogger log = CLogger.GetCLogger(typeof(SmjXlsReport));

    /// <summary>Number of report columns (Java <c>cols = m_columns.length + 2</c>).</summary>
    private int cols = 0;

    /// <summary>Last column of the merged title block (Java <c>endRegion</c>).</summary>
    private short endRegion = 2;

    /// <summary>
    /// Creates the report workbook.
    /// </summary>
    /// <param name="data">Report rows (<c>T_Report</c>).</param>
    /// <param name="generalTitle">General title lines (index 0 title, 1/2 period prefixes).</param>
    /// <param name="clientName">Client name.</param>
    /// <param name="clientNIT">Client tax id.</param>
    /// <param name="periodName">Period name.</param>
    /// <param name="currencyName">Currency name.</param>
    /// <param name="m_columns">Report columns.</param>
    /// <param name="city">City.</param>
    /// <param name="logoId">AD_Image_ID of the company logo, or <see langword="null"/>.</param>
    /// <returns>The generated workbook, or <see langword="null"/> when the export failed (Java returns <c>null</c> from
    /// its <c>catch</c>).</returns>
    public SmjXlsWorkbook? Generate(LinkedList<ReportTO> data, string?[] generalTitle, string? clientName,
        string? clientNIT, string? periodName, string? currencyName, MReportColumn[] m_columns, string? city,
        int? logoId)
    {
        cols = m_columns.Length + 2;
        endRegion = (short)(cols - 1);
        try
        {
            // create workbook
            var book = new SmjXlsWorkbook();
            // crea hoja - create sheet
            var sheet = book.CreateSheet(StringUtils.MakePrefix(generalTitle[0]!));	// Goodwill BF: Invalid sheet name
            // agrega el logo - add logo
            if (logoId is int logoImageId && logoImageId > 0)
            {
                var mimage = MImage.Get(Env.GetCtx(), logoImageId);
                var imageData = mimage.GetData();
                //	GAP: POI embeds the bytes as a PNG picture here; a text workbook cannot carry an image.
                log.Log(LogLevel.Info, "Logo AD_Image_ID=" + logoImageId + " (" + (imageData?.Length ?? 0)
                    + " bytes) not embedded: binary XLS (POI) output is not ported");
                for (var i = 0; i < 5; i++)
                {
                    sheet.CreateRow();
                }
            }//if Logo report

            // Titulo General - general Title
            var row = sheet.CreateRow();
            row.SetCellValue(0, generalTitle[0]);
            sheet.AddMergedRegion(new SmjXlsMergedRegion(sheet.RowCount - 1, 0, sheet.RowCount - 1, endRegion));

            // empresa - Company
            row = sheet.CreateRow();
            row.SetCellValue(0, clientName);
            sheet.AddMergedRegion(new SmjXlsMergedRegion(sheet.RowCount - 1, 0, sheet.RowCount - 1, endRegion));

            // Ciudad - City
            row = sheet.CreateRow();
            row.SetCellValue(0, city);
            sheet.AddMergedRegion(new SmjXlsMergedRegion(sheet.RowCount - 1, 0, sheet.RowCount - 1, endRegion));

            // NIT
            row = sheet.CreateRow();
            row.SetCellValue(0, clientNIT);
            sheet.AddMergedRegion(new SmjXlsMergedRegion(sheet.RowCount - 1, 0, sheet.RowCount - 1, endRegion));

            // periodo - Period
            string? pn = "";
            if (generalTitle[1] is { Length: > 0 })
            {
                pn = generalTitle[1] + " " + periodName;
            }
            else
            {
                pn = periodName;
            }

            if (generalTitle[2] is { Length: > 0 })
            {
                pn = pn + " " + generalTitle[2];
            }

            row = sheet.CreateRow();
            row.SetCellValue(0, pn);
            sheet.AddMergedRegion(new SmjXlsMergedRegion(sheet.RowCount - 1, 0, sheet.RowCount - 1, endRegion));

            // tipo moneda - currency
            row = sheet.CreateRow();
            row.SetCellValue(0, currencyName);
            sheet.AddMergedRegion(new SmjXlsMergedRegion(sheet.RowCount - 1, 0, sheet.RowCount - 1, endRegion));
            sheet.CreateRow();
            TitleTable(sheet, m_columns);

            // llena datos del reporte - fill data report
            ReportTable(data, sheet);
            return book;
        }
        catch (Exception e)
        {
            Console.Error.WriteLine(e.ToString());
            return null;
        }//try/catch
    }// generate

    /// <summary>
    /// Crea la fila de titulos - create title row.
    /// </summary>
    /// <param name="sheet">Sheet.</param>
    /// <param name="m_columns">Report columns.</param>
    private void TitleTable(SmjXlsSheet sheet, MReportColumn[] m_columns)
    {
        var col = 0;
        // Titulos de la tabla - Table titles
        var row = sheet.CreateRow();
        // Nombre - name
        row.SetCellValue(col++, Msg.Translate(Env.GetCtx(), "name").ToUpperInvariant());

        // Desripcion - description
        row.SetCellValue(col++, Msg.Translate(Env.GetCtx(), "description").ToUpperInvariant());

        // columnas de valores - Value Columns
        foreach (var mcol in m_columns)
        {
            var colName = mcol.Name;
            //	Java calls toUpperCase() on the column name without a null check.
            row.SetCellValue(col++, colName!.ToUpperInvariant());
        }//for columnas
    }// titleTable

    /// <summary>
    /// llena los datos del reporte - fill report data.
    /// </summary>
    /// <param name="data">Report rows.</param>
    /// <param name="sheet">Sheet.</param>
    public void ReportTable(LinkedList<ReportTO> data, SmjXlsSheet sheet)
    {
        //	Java keeps a per-line style state (cellStyle/cellStyleD/cellStyleN and the newRow flag) that only selects POI
        //	styles; see the type remarks for that omission.
        foreach (var rpt in data)
        {
            var lineStyle = rpt.GetReportlinestyle();
            if (lineStyle is not null && string.Equals(lineStyle, "T", StringComparison.Ordinal))
            {
                // Coloca titulo - put title
                var row = sheet.CreateRow();
                sheet.AddMergedRegion(new SmjXlsMergedRegion(sheet.RowCount - 1, 0, sheet.RowCount - 1, endRegion));
                row.SetCellValue(0, rpt.GetDescription());
            }
            else if (lineStyle is not null && string.Equals(lineStyle, "L", StringComparison.Ordinal))
            {
                // coloca linea en el reporte - Put under line in the report: the Java code only restyles the cell.
            }
            else if (lineStyle is not null && string.Equals(lineStyle, "X", StringComparison.Ordinal))
            {
                // coloca linea de total - Put total line: the Java code only restyles the cell.
            }
            else if (lineStyle is not null && string.Equals(lineStyle, "Z", StringComparison.Ordinal))
            {
                // coloca linea doble de total - Put total line doble
                var row = sheet.CreateRow();
                var rptD = new ReportTO();
                PutRow(row, rptD);
            }
            else if (lineStyle is not null && string.Equals(lineStyle, "D", StringComparison.Ordinal))
            {
                // coloca liena de descripcion - put description line: the Java code only restyles the cell.
            }
            else if (lineStyle is not null && string.Equals(lineStyle, "S", StringComparison.Ordinal))
            {
                // coloca linea en blanco - put empty line
                sheet.CreateRow();
            }
            else if (rpt.GetTablevel() is int tablevel && tablevel > 0)
            {
                // coloca espacios a la izquierda para simular jeraquia - put left spaces to simulate hierarchy
                var row = sheet.CreateRow();
                var jerarchy = new StringBuilder();
                for (var i = 1; i <= tablevel; i++)
                {
                    jerarchy.Append("   ");
                }//for

                sheet.AddMergedRegion(new SmjXlsMergedRegion(sheet.RowCount - 1, 0, sheet.RowCount - 1, endRegion));
                row.SetCellValue(0, jerarchy.ToString() + rpt.GetDescription());
            }
            else
            {
                var row = sheet.CreateRow();
                PutRow(row, rpt);
            }//else
        }// while itData
    }// reportTable

    /// <summary>
    /// pone la linea de informacion en el XLS - put information line into XLS.
    /// </summary>
    /// <param name="row">Row.</param>
    /// <param name="rpt">Report row.</param>
    private void PutRow(SmjXlsRow row, ReportTO rpt)
    {
        var col = 0;
        //Nombre - Name
        row.SetCellValue(col++, rpt.GetName());
        //Descripcion - Description
        row.SetCellValue(col++, rpt.GetDescription());
        if (cols >= 3)
        {
            //Col0
            row.SetCellValue(col++, FormatValue(rpt.GetCol_0()));
        }

        if (cols >= 4)
        {
            //Col1
            row.SetCellValue(col++, FormatValue(rpt.GetCol_1()));
        }

        if (cols >= 5)
        {
            //Col2
            row.SetCellValue(col++, FormatValue(rpt.GetCol_2()));
        }

        if (cols >= 6)
        {
            //Col3
            row.SetCellValue(col++, FormatValue(rpt.GetCol_3()));
        }

        if (cols >= 7)
        {
            //Col4
            row.SetCellValue(col++, FormatValue(rpt.GetCol_4()));
        }

        if (cols >= 8)
        {
            //Col5
            row.SetCellValue(col++, FormatValue(rpt.GetCol_5()));
        }

        if (cols >= 9)
        {
            //Col6
            row.SetCellValue(col++, FormatValue(rpt.GetCol_6()));
        }

        if (cols >= 10)
        {
            //Col7
            row.SetCellValue(col++, FormatValue(rpt.GetCol_7()));
        }

        if (cols >= 11)
        {
            //Col8
            row.SetCellValue(col++, FormatValue(rpt.GetCol_8()));
        }

        if (cols >= 12)
        {
            //Col9
            row.SetCellValue(col++, FormatValue(rpt.GetCol_9()));
        }

        if (cols >= 13)
        {
            //Col10
            row.SetCellValue(col++, FormatValue(rpt.GetCol_10()));
        }

        if (cols >= 14)
        {
            //Col11
            row.SetCellValue(col++, FormatValue(rpt.GetCol_11()));
        }

        if (cols >= 15)
        {
            //Col12
            row.SetCellValue(col++, FormatValue(rpt.GetCol_12()));
        }

        if (cols >= 16)
        {
            //Col13
            row.SetCellValue(col++, FormatValue(rpt.GetCol_13()));
        }

        if (cols >= 17)
        {
            //Col14
            row.SetCellValue(col++, FormatValue(rpt.GetCol_14()));
        }

        if (cols >= 18)
        {
            //Col15
            row.SetCellValue(col++, FormatValue(rpt.GetCol_15()));
        }

        if (cols >= 19)
        {
            //Col16
            row.SetCellValue(col++, FormatValue(rpt.GetCol_16()));
        }

        if (cols >= 20)
        {
            //Col17
            row.SetCellValue(col++, FormatValue(rpt.GetCol_17()));
        }

        if (cols >= 21)
        {
            //Col18
            row.SetCellValue(col++, FormatValue(rpt.GetCol_18()));
        }

        if (cols >= 22)
        {
            //Col19
            row.SetCellValue(col++, FormatValue(rpt.GetCol_19()));
        }

        if (cols >= 23)
        {
            //Col20
            row.SetCellValue(col++, FormatValue(rpt.GetCol_20()));
        }
    }//putRow

    /// <summary>
    /// Crea el archivo a partir de un Byte[] - creates the report file (Java writes a binary <c>.xls</c>; the port writes
    /// the CSV text form).
    /// </summary>
    /// <param name="wb">Workbook.</param>
    /// <param name="generalTitle">General title lines.</param>
    /// <returns>The generated file, or <see langword="null"/> when the existing file could not be deleted.</returns>
    public FileInfo? ToFile(SmjXlsWorkbook wb, string?[] generalTitle)
        => ToFile(wb, generalTitle, TextExportFormat.Csv);

    /// <summary>
    /// Creates the report file in the requested text format.
    /// </summary>
    /// <param name="wb">Workbook.</param>
    /// <param name="generalTitle">General title lines.</param>
    /// <param name="format">Text format to write.</param>
    /// <returns>The generated file, or <see langword="null"/> when the existing file could not be deleted.</returns>
    public FileInfo? ToFile(SmjXlsWorkbook wb, string?[] generalTitle, TextExportFormat format)
    {
        // Goodwill
        var path = Path.GetTempPath();
        if (!(path.EndsWith("/", StringComparison.Ordinal) || path.EndsWith("\\", StringComparison.Ordinal)))
        {
            path = path + Path.DirectorySeparatorChar;
        }

        var prefix = StringUtils.MakePrefix(generalTitle[0]!);
        if (CLogMgt.IsEnabled(LogLevel.Fine))
        {
            log.Log(LogLevel.Fine, "Path=" + path + " Prefix=" + prefix);
        }

        var file = new FileInfo(path + prefix + ExtensionFor(format));
        try
        {
            if (file.Exists)
            {
                file.Delete();
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, "file", e);
            return null;
        }

        //
        try
        {
            using (var stream = new FileStream(file.FullName, FileMode.Create, FileAccess.Write))
            using (var writer = new StreamWriter(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false)))
            {
                wb.Write(writer, format);
                writer.Flush();
            }
        }
        catch (FileNotFoundException e)
        {
            Console.Error.WriteLine(e.ToString());
        }
        catch (IOException e)
        {
            Console.Error.WriteLine(e.ToString());
        }

        return file;
    }// tofile

    /// <summary>
    /// regresa el valor formateado a dos caracteres - returns the value formatted with two decimals.
    /// </summary>
    /// <param name="data">Value.</param>
    /// <returns>Formatted value (empty for <see langword="null"/>).</returns>
    private static string FormatValue(decimal? data)
    {
        if (data is not decimal value)
        {
            return "";
        }

        //	Goodwill BF: rounding is necessary (Java's setScale(2, ROUND_HALF_UP)).
        var rounded = Math.Round(value, 2, MidpointRounding.AwayFromZero);
        return rounded.ToString("#,##0.00", CultureInfo.InvariantCulture);
    }// formatValue

    /// <summary>
    /// The file extension of a text export format (Java always writes <c>.xls</c>).
    /// </summary>
    /// <param name="format">Text format.</param>
    /// <returns>The extension, including the dot.</returns>
    private static string ExtensionFor(TextExportFormat format)
        => format switch
        {
            TextExportFormat.Tsv => ".tsv",
            TextExportFormat.Html => ".html",
            _ => ".csv",
        };
}// SmjXlsReport
