using System.Globalization;
using System.IO.Compression;
using System.Text;

namespace Compiere.Print.Export;

/// <summary>One cell of an <see cref="XlsxSheet"/>.</summary>
/// <remarks>
/// A cell is a string (inline string), a number, a date (stored as an Excel serial with a date number format) or a boolean.
/// Bold/italic select from the small font table the writer generates, so header rows and function rows look like the Java
/// POI output.
/// </remarks>
public sealed record XlsxCell
{
    private XlsxCell()
    {
    }

    /// <summary>Cell text (inline string).</summary>
    public string? Text { get; private init; }

    /// <summary>Numeric value.</summary>
    public double Number { get; private init; }

    /// <summary>Whether the numeric value is a date serial.</summary>
    public bool IsDate { get; private init; }

    /// <summary>Whether the value is a boolean.</summary>
    public bool IsBoolean { get; private init; }

    /// <summary>Boolean value.</summary>
    public bool Boolean { get; private init; }

    /// <summary>Whether the cell is bold.</summary>
    public bool Bold { get; private init; }

    /// <summary>Whether the cell is italic.</summary>
    public bool Italic { get; private init; }

    /// <summary>Number format code (for example <c>#,##0.00</c>), or <see langword="null"/> for General.</summary>
    public string? NumberFormat { get; private init; }

    /// <summary>Creates a text cell.</summary>
    /// <param name="value">the text.</param>
    /// <param name="bold">bold font.</param>
    /// <param name="italic">italic font.</param>
    /// <returns>the cell.</returns>
    public static XlsxCell ForText(string? value, bool bold = false, bool italic = false)
        => new() { Text = value ?? string.Empty, Bold = bold, Italic = italic };

    /// <summary>Creates a numeric cell.</summary>
    /// <param name="value">the number.</param>
    /// <param name="numberFormat">optional number format code.</param>
    /// <param name="bold">bold font.</param>
    /// <param name="italic">italic font.</param>
    /// <returns>the cell.</returns>
    public static XlsxCell ForNumber(decimal value, string? numberFormat = null, bool bold = false,
        bool italic = false)
        => new()
        {
            Number = (double)value,
            NumberFormat = numberFormat,
            Bold = bold,
            Italic = italic,
        };

    /// <summary>Creates a date cell.</summary>
    /// <param name="value">the date.</param>
    /// <param name="numberFormat">date format code (defaults to <c>dd/MM/yyyy</c>).</param>
    /// <param name="bold">bold font.</param>
    /// <param name="italic">italic font.</param>
    /// <returns>the cell.</returns>
    public static XlsxCell ForDate(DateTime value, string? numberFormat = null, bool bold = false,
        bool italic = false)
        => new()
        {
            //	Excel serial date: days since 1899-12-30 (the Office 1900 date system, including its leap-year quirk)
            Number = (value - new DateTime(1899, 12, 30)).TotalDays,
            IsDate = true,
            NumberFormat = numberFormat ?? "dd/MM/yyyy",
            Bold = bold,
            Italic = italic,
        };

    /// <summary>Creates a boolean cell.</summary>
    /// <param name="value">the value.</param>
    /// <param name="bold">bold font.</param>
    /// <param name="italic">italic font.</param>
    /// <returns>the cell.</returns>
    public static XlsxCell ForBoolean(bool value, bool bold = false, bool italic = false)
        => new() { IsBoolean = true, Boolean = value, Bold = bold, Italic = italic };
}

/// <summary>One row of an <see cref="XlsxSheet"/>.</summary>
/// <param name="Cells">the cells, in column order.</param>
public sealed record XlsxRow(IReadOnlyList<XlsxCell> Cells);

/// <summary>One worksheet of an <see cref="XlsxWorkbook"/>.</summary>
/// <param name="Name">the sheet name.</param>
/// <param name="Rows">the rows.</param>
public sealed class XlsxSheet(string name, IReadOnlyList<XlsxRow> rows)
{
    /// <summary>The sheet name.</summary>
    public string Name { get; } = name;

    /// <summary>The rows.</summary>
    public IReadOnlyList<XlsxRow> Rows { get; } = rows;
}

/// <summary>A workbook: the sheets, in order.</summary>
/// <param name="Sheets">the sheets.</param>
public sealed class XlsxWorkbook(IReadOnlyList<XlsxSheet> sheets)
{
    /// <summary>The sheets.</summary>
    public IReadOnlyList<XlsxSheet> Sheets { get; } = sheets;
}

/// <summary>
/// In-house Office Open XML (.xlsx) writer: builds a valid Excel workbook from the same rows and columns the Java POI
/// exporter wrote.
/// </summary>
/// <remarks>
/// <para><b>Why this exists</b>: the Java Excel exporters used Apache POI (<c>SXSSFWorkbook</c>). The port has no POI, and
/// the earlier substitution emitted CSV/TSV/HTML. This writer produces the real binary workbook with the base class
/// library alone — XLSX is a ZIP container of SpreadsheetML parts, so
/// <see cref="ZipArchive"/> plus <see cref="System.Xml"/> is enough.</para>
/// <para><b>What is produced</b>: <c>[Content_Types].xml</c>, the package and workbook relationships,
/// <c>xl/workbook.xml</c>, <c>xl/styles.xml</c> (fonts, a borderless fill, number formats and the cell-style table) and one
/// <c>xl/worksheets/sheetN.xml</c> per sheet, with inline strings (no shared-string table), numeric and date cells, a
/// frozen header row, and per-column widths derived from the content.</para>
/// <para><b>Documented scope</b>: no formulas, no merged cells, no charts/pivot tables, no cell comments and no print
/// setup (page format/header/footer) — the Java exporter's print setup and auto-fit flags are POI details; the column
/// widths here are computed from the longest text in each column.</para>
/// </remarks>
public static class XlsxWriter
{
    /// <summary>Writes a workbook to a stream.</summary>
    /// <param name="output">target stream (not disposed).</param>
    /// <param name="workbook">the workbook.</param>
    public static void Write(Stream output, XlsxWorkbook workbook)
    {
        using var archive = new ZipArchive(output, ZipArchiveMode.Create, leaveOpen: true);
        var sheets = workbook.Sheets.Count > 0 ? workbook.Sheets : [new XlsxSheet("Sheet1", [])];
        WriteEntry(archive, "[Content_Types].xml", ContentTypes(sheets.Count));
        WriteEntry(archive, "_rels/.rels", PackageRelationships());
        WriteEntry(archive, "xl/workbook.xml", WorkbookXml(sheets));
        WriteEntry(archive, "xl/_rels/workbook.xml.rels", WorkbookRelationships(sheets.Count));
        WriteEntry(archive, "xl/styles.xml", StylesXml(workbook));
        for (var index = 0; index < sheets.Count; index++)
        {
            WriteEntry(archive, "xl/worksheets/sheet" + (index + 1) + ".xml",
                SheetXml(sheets[index], StyleIds(workbook)));
        }
    }

    /// <summary>Writes a workbook to a file.</summary>
    /// <param name="file">target file.</param>
    /// <param name="workbook">the workbook.</param>
    public static void Write(FileInfo file, XlsxWorkbook workbook)
    {
        using var stream = new FileStream(file.FullName, FileMode.Create, FileAccess.Write, FileShare.None);
        Write(stream, workbook);
    }

    /// <summary>Writes a workbook and returns its bytes.</summary>
    /// <param name="workbook">the workbook.</param>
    /// <returns>the .xlsx bytes.</returns>
    public static byte[] ToArray(XlsxWorkbook workbook)
    {
        using var buffer = new MemoryStream();
        Write(buffer, workbook);
        return buffer.ToArray();
    }

    /// <summary>Writes one ZIP entry as UTF-8 XML.</summary>
    private static void WriteEntry(ZipArchive archive, string name, string content)
    {
        var entry = archive.CreateEntry(name, CompressionLevel.Optimal);
        using var stream = entry.Open();
        var bytes = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false).GetBytes(content);
        stream.Write(bytes, 0, bytes.Length);
    }

    /// <summary>The package content types.</summary>
    private static string ContentTypes(int sheetCount)
    {
        var builder = new StringBuilder();
        builder.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
        builder.Append(
            "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">");
        builder.Append("<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>");
        builder.Append("<Default Extension=\"xml\" ContentType=\"application/xml\"/>");
        builder.Append("<Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/>");
        builder.Append("<Override PartName=\"/xl/styles.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml\"/>");
        for (var index = 1; index <= sheetCount; index++)
        {
            builder.Append("<Override PartName=\"/xl/worksheets/sheet").Append(index)
                .Append(".xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>");
        }

        builder.Append("</Types>");
        return builder.ToString();
    }

    /// <summary>The package relationships.</summary>
    private static string PackageRelationships()
        => "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>"
           + "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">"
           + "<Relationship Id=\"rId1\" "
           + "Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" "
           + "Target=\"xl/workbook.xml\"/></Relationships>";

    /// <summary>The workbook part.</summary>
    private static string WorkbookXml(IReadOnlyList<XlsxSheet> sheets)
    {
        var builder = new StringBuilder();
        builder.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
        builder.Append("<workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" ")
            .Append("xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\"><sheets>");
        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (var index = 0; index < sheets.Count; index++)
        {
            var name = SanitiseSheetName(sheets[index].Name, index, used);
            builder.Append("<sheet name=\"").Append(Escape(name)).Append("\" sheetId=\"").Append(index + 1)
                .Append("\" r:id=\"rId").Append(index + 1).Append("\"/>");
        }

        builder.Append("</sheets></workbook>");
        return builder.ToString();
    }

    /// <summary>The workbook relationships.</summary>
    private static string WorkbookRelationships(int sheetCount)
    {
        var builder = new StringBuilder();
        builder.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
        builder.Append("<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">");
        for (var index = 1; index <= sheetCount; index++)
        {
            builder.Append("<Relationship Id=\"rId").Append(index)
                .Append("\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" ")
                .Append("Target=\"worksheets/sheet").Append(index).Append(".xml\"/>");
        }

        builder.Append("<Relationship Id=\"rId").Append(sheetCount + 1)
            .Append("\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles\" ")
            .Append("Target=\"styles.xml\"/>");
        builder.Append("</Relationships>");
        return builder.ToString();
    }

    /// <summary>Collects the distinct cell styles used by the workbook (font, number format).</summary>
    private static List<(bool Bold, bool Italic, string? NumberFormat)> CollectStyles(XlsxWorkbook workbook)
    {
        var styles = new List<(bool Bold, bool Italic, string? NumberFormat)>
        {
            (false, false, null),   //	cellXfs index 0: default
        };
        foreach (var sheet in workbook.Sheets)
        {
            foreach (var row in sheet.Rows)
            {
                foreach (var cell in row.Cells)
                {
                    var key = (cell.Bold, cell.Italic, cell.NumberFormat);
                    if (!styles.Contains(key))
                    {
                        styles.Add(key);
                    }
                }
            }
        }

        return styles;
    }

    /// <summary>Maps a style tuple to its <c>cellXfs</c> index.</summary>
    private static Dictionary<(bool Bold, bool Italic, string? NumberFormat), int> StyleIds(XlsxWorkbook workbook)
    {
        var ids = new Dictionary<(bool, bool, string?), int>();
        var styles = CollectStyles(workbook);
        for (var index = 0; index < styles.Count; index++)
        {
            ids[styles[index]] = index;
        }

        return ids;
    }

    /// <summary>The styles part.</summary>
    private static string StylesXml(XlsxWorkbook workbook)
    {
        var styles = CollectStyles(workbook);
        var numberFormats = new List<string>();
        foreach (var style in styles)
        {
            if (style.NumberFormat is not null && !numberFormats.Contains(style.NumberFormat))
            {
                numberFormats.Add(style.NumberFormat);
            }
        }

        var builder = new StringBuilder();
        builder.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
        builder.Append("<styleSheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\">");
        //	Number formats start at 164 (the custom range)
        builder.Append("<numFmts count=\"").Append(numberFormats.Count).Append("\">");
        for (var index = 0; index < numberFormats.Count; index++)
        {
            builder.Append("<numFmt numFmtId=\"").Append(164 + index).Append("\" formatCode=\"")
                .Append(Escape(numberFormats[index])).Append("\"/>");
        }

        builder.Append("</numFmts>");
        builder.Append("<fonts count=\"3\">")
            .Append("<font><sz val=\"10\"/><name val=\"Arial\"/></font>")
            .Append("<font><b/><sz val=\"10\"/><name val=\"Arial\"/></font>")
            .Append("<font><b/><i/><sz val=\"10\"/><name val=\"Arial\"/></font>")
            .Append("</fonts>");
        builder.Append("<fills count=\"2\"><fill><patternFill patternType=\"none\"/></fill>")
            .Append("<fill><patternFill patternType=\"gray125\"/></fill></fills>");
        builder.Append("<borders count=\"1\"><border><left/><right/><top/><bottom/><diagonal/></border></borders>");
        builder.Append("<cellStyleXfs count=\"1\"><xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\"/></cellStyleXfs>");
        builder.Append("<cellXfs count=\"").Append(styles.Count).Append("\">");
        foreach (var style in styles)
        {
            var fontId = style.Bold ? style.Italic ? 2 : 1 : 0;
            var numFmtId = style.NumberFormat is null ? 0 : 164 + numberFormats.IndexOf(style.NumberFormat);
            builder.Append("<xf numFmtId=\"").Append(numFmtId).Append("\" fontId=\"").Append(fontId)
                .Append("\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyFont=\"1\"");
            if (numFmtId != 0)
            {
                builder.Append(" applyNumberFormat=\"1\"");
            }

            builder.Append("/>");
        }

        builder.Append("</cellXfs>");
        builder.Append("<cellStyles count=\"1\"><cellStyle name=\"Normal\" xfId=\"0\" builtinId=\"0\"/></cellStyles>");
        builder.Append("</styleSheet>");
        return builder.ToString();
    }

    /// <summary>The worksheet part.</summary>
    private static string SheetXml(XlsxSheet sheet, IReadOnlyDictionary<(bool, bool, string?), int> styleIds)
    {
        var builder = new StringBuilder();
        builder.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
        builder.Append("<worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\">");
        //	Freeze the header row (Java: setFreezePane)
        builder.Append("<sheetViews><sheetView workbookViewId=\"0\">")
            .Append("<pane ySplit=\"1\" topLeftCell=\"A2\" activePane=\"bottomLeft\" state=\"frozen\"/>")
            .Append("</sheetView></sheetViews>");
        AppendColumnWidths(builder, sheet);
        builder.Append("<sheetData>");
        for (var rowIndex = 0; rowIndex < sheet.Rows.Count; rowIndex++)
        {
            builder.Append("<row r=\"").Append(rowIndex + 1).Append("\">");
            var cells = sheet.Rows[rowIndex].Cells;
            for (var columnIndex = 0; columnIndex < cells.Count; columnIndex++)
            {
                AppendCell(builder, cells[columnIndex], rowIndex + 1, columnIndex + 1, styleIds);
            }

            builder.Append("</row>");
        }

        builder.Append("</sheetData></worksheet>");
        return builder.ToString();
    }

    /// <summary>Writes the <c>&lt;cols&gt;</c> element with content-derived widths.</summary>
    private static void AppendColumnWidths(StringBuilder builder, XlsxSheet sheet)
    {
        var columnCount = sheet.Rows.Count == 0 ? 0 : sheet.Rows.Max(row => row.Cells.Count);
        if (columnCount == 0)
        {
            return;
        }

        var widths = new int[columnCount];
        foreach (var row in sheet.Rows)
        {
            for (var column = 0; column < row.Cells.Count; column++)
            {
                var cell = row.Cells[column];
                var length = cell.Text?.Length ?? (cell.IsDate ? 10 : 8);
                if (length > widths[column])
                {
                    widths[column] = length;
                }
            }
        }

        builder.Append("<cols>");
        for (var column = 0; column < columnCount; column++)
        {
            var width = Math.Clamp(widths[column] + 2, 8, 60);
            builder.Append("<col min=\"").Append(column + 1).Append("\" max=\"").Append(column + 1)
                .Append("\" width=\"").Append(width).Append("\" customWidth=\"1\"/>");
        }

        builder.Append("</cols>");
    }

    /// <summary>Writes one cell.</summary>
    private static void AppendCell(StringBuilder builder, XlsxCell cell, int row, int column,
        IReadOnlyDictionary<(bool, bool, string?), int> styleIds)
    {
        var reference = ColumnName(column) + row.ToString(CultureInfo.InvariantCulture);
        var style = styleIds.TryGetValue((cell.Bold, cell.Italic, cell.NumberFormat), out var id) ? id : 0;
        if (cell.IsBoolean)
        {
            builder.Append("<c r=\"").Append(reference).Append("\" s=\"").Append(style).Append("\" t=\"b\"><v>")
                .Append(cell.Boolean ? '1' : '0').Append("</v></c>");
            return;
        }

        if (cell.Text is not null)
        {
            builder.Append("<c r=\"").Append(reference).Append("\" s=\"").Append(style)
                .Append("\" t=\"inlineStr\"><is><t xml:space=\"preserve\">").Append(Escape(cell.Text))
                .Append("</t></is></c>");
            return;
        }

        builder.Append("<c r=\"").Append(reference).Append("\" s=\"").Append(style).Append("\"><v>")
            .Append(cell.Number.ToString("0.############", CultureInfo.InvariantCulture)).Append("</v></c>");
    }

    /// <summary>Excel column name for a 1-based column index.</summary>
    private static string ColumnName(int column)
    {
        var name = string.Empty;
        while (column > 0)
        {
            var remainder = (column - 1) % 26;
            name = (char)('A' + remainder) + name;
            column = (column - 1) / 26;
        }

        return name;
    }

    /// <summary>Sanitises a worksheet name (Excel: 31 characters, no <c>[]:*?/\</c>, unique per workbook).</summary>
    private static string SanitiseSheetName(string? name, int index, ISet<string> used)
    {
        var candidate = string.IsNullOrWhiteSpace(name) ? "Sheet" + (index + 1) : name!;
        foreach (var character in "[]:*?/\\")
        {
            candidate = candidate.Replace(character, '_');
        }

        if (candidate.Length > 31)
        {
            candidate = candidate[..31];
        }

        var unique = candidate;
        var suffix = 2;
        while (!used.Add(unique))
        {
            var tail = "_" + suffix++;
            unique = candidate.Length + tail.Length > 31
                ? candidate[..(31 - tail.Length)] + tail
                : candidate + tail;
        }

        return unique;
    }

    /// <summary>Escapes text for XML content and attribute values.</summary>
    private static string Escape(string value)
        => value.Replace("&", "&amp;")
            .Replace("<", "&lt;")
            .Replace(">", "&gt;")
            .Replace("\"", "&quot;")
            .Replace("'", "&apos;");
}
