using System.Globalization;
using System.Text;
using Adempiere.Impexp;
using Adempiere.Util;
using Compiere.Model;
using Compiere.Util;

namespace Adempiere.Pdf;

/// <summary>
/// Horizontal alignment of a paragraph or table cell (Java's <c>Paragraph.ALIGN_LEFT/ALIGN_CENTER/ALIGN_RIGHT</c>).
/// </summary>
public enum SmjPdfAlignment
{
    /// <summary>Left aligned (Java <c>Paragraph.ALIGN_LEFT</c>).</summary>
    Left,

    /// <summary>Centered (Java <c>Paragraph.ALIGN_CENTER</c>).</summary>
    Center,

    /// <summary>Right aligned (Java <c>Paragraph.ALIGN_RIGHT</c>).</summary>
    Right,
}

/// <summary>
/// A font description (Java's <c>com.itextpdf.text.Font</c>, reduced to the properties a text document can express).
/// </summary>
/// <param name="Family">Font family name (Java's <c>FontFactory.getFont(family, ...)</c> first argument).</param>
/// <param name="Size">Font size in points.</param>
/// <param name="Bold">Whether the font is bold (Java <c>Font.BOLD</c>).</param>
/// <param name="Italic">Whether the font is italic (Java <c>Font.ITALIC</c>).</param>
public readonly record struct SmjPdfFont(string Family, int Size, bool Bold, bool Italic)
{
    /// <summary>
    /// The CSS declarations of the font for HTML output.
    /// </summary>
    /// <returns>The CSS style text.</returns>
    public string ToCss()
    {
        var css = new StringBuilder("font-family:'")
            .Append(Family)
            .Append("';font-size:")
            .Append(Size.ToString(CultureInfo.InvariantCulture))
            .Append("pt");
        if (Bold)
        {
            css.Append(";font-weight:bold");
        }

        if (Italic)
        {
            css.Append(";font-style:italic");
        }

        return css.ToString();
    }
}

/// <summary>
/// An element of a <see cref="SmjPdfDocument"/> (Java's <c>com.itextpdf.text.Element</c> interface, reduced to the three
/// element kinds this report uses).
/// </summary>
public abstract class SmjPdfElement
{
}

/// <summary>
/// A paragraph of a <see cref="SmjPdfDocument"/> (Java's <c>com.itextpdf.text.Paragraph</c>).
/// </summary>
/// <remarks>
/// Java's <c>Paragraph.add(Element)</c> is only used by <c>addEmptyLine</c>, which adds <c>new Paragraph(" ")</c>; the
/// port keeps that nesting as <see cref="Children"/>.
/// </remarks>
public sealed class SmjPdfParagraph : SmjPdfElement
{
    /// <summary>Nested paragraphs (Java <c>Paragraph.add</c>).</summary>
    private readonly List<SmjPdfParagraph> children = [];

    /// <summary>
    /// Creates a paragraph without a font (Java <c>new Paragraph(String)</c>).
    /// </summary>
    /// <param name="text">Paragraph text.</param>
    public SmjPdfParagraph(string? text)
        : this(text, null, SmjPdfAlignment.Left)
    {
    }

    /// <summary>
    /// Creates a paragraph with a font (Java <c>new Paragraph(String, Font)</c>).
    /// </summary>
    /// <param name="text">Paragraph text.</param>
    /// <param name="font">Paragraph font, or <see langword="null"/> for the document default.</param>
    /// <param name="alignment">Paragraph alignment (Java <c>setAlignment</c>).</param>
    public SmjPdfParagraph(string? text, SmjPdfFont? font, SmjPdfAlignment alignment = SmjPdfAlignment.Left)
    {
        Text = text;
        Font = font;
        Alignment = alignment;
    }

    /// <summary>The paragraph text.</summary>
    public string? Text { get; }

    /// <summary>The paragraph font.</summary>
    public SmjPdfFont? Font { get; }

    /// <summary>The paragraph alignment.</summary>
    public SmjPdfAlignment Alignment { get; }

    /// <summary>The nested paragraphs, in insertion order.</summary>
    public IReadOnlyList<SmjPdfParagraph> Children => children;

    /// <summary>
    /// Adds a nested paragraph (Java <c>Paragraph.add(Element)</c>).
    /// </summary>
    /// <param name="child">Nested paragraph.</param>
    public void Add(SmjPdfParagraph child) => children.Add(child);
}

/// <summary>
/// A table cell of a <see cref="SmjPdfTable"/> (Java's <c>com.itextpdf.text.pdf.PdfPCell</c>).
/// </summary>
/// <remarks>
/// The border fields mirror the iText calls the Java report makes: <see cref="Border"/> is Java's <c>setBorder(0)</c>
/// (all sides off), the four <c>BorderWidth*</c> values are the per-side widths (iText's default is 0.5pt),
/// <see cref="BorderColor"/> is the side border colour and <see cref="BorderColorBottom"/> the bottom colour Java
/// changes for the underline cells. A text document has no colours or widths, so the HTML output expresses them as CSS;
/// delimited output has no styling at all (documented in <see cref="SmjPdfDocument"/>).
/// </remarks>
public sealed class SmjPdfCell
{
    /// <summary>
    /// Creates a cell without a font (Java <c>new PdfPCell(new Phrase(""))</c>).
    /// </summary>
    /// <param name="text">Cell text.</param>
    public SmjPdfCell(string? text)
        : this(text, null)
    {
    }

    /// <summary>
    /// Creates a cell (Java <c>new PdfPCell(new Phrase(text, font))</c> or <c>new PdfPCell(new Paragraph(...))</c>).
    /// </summary>
    /// <param name="text">Cell text.</param>
    /// <param name="font">Cell font, or <see langword="null"/> for the document default.</param>
    public SmjPdfCell(string? text, SmjPdfFont? font)
    {
        Text = text;
        Font = font;
    }

    /// <summary>The cell text.</summary>
    public string? Text { get; set; }

    /// <summary>The cell font.</summary>
    public SmjPdfFont? Font { get; set; }

    /// <summary>Number of columns the cell covers (Java <c>setColspan</c>).</summary>
    public int Colspan { get; set; } = 1;

    /// <summary>Horizontal alignment (Java <c>setHorizontalAlignment</c>).</summary>
    public SmjPdfAlignment HorizontalAlignment { get; set; } = SmjPdfAlignment.Left;

    /// <summary>Whether the cell is bordered on all sides (Java's default; <c>setBorder(0)</c> clears it).</summary>
    public bool Border { get; set; } = true;

    /// <summary>Left border width in points (Java <c>setBorderWidthLeft</c>).</summary>
    public float BorderWidthLeft { get; set; } = 0.5f;

    /// <summary>Right border width in points (Java <c>setBorderWidthRight</c>).</summary>
    public float BorderWidthRight { get; set; } = 0.5f;

    /// <summary>Top border width in points (Java <c>setBorderWidthTop</c>).</summary>
    public float BorderWidthTop { get; set; } = 0.5f;

    /// <summary>Bottom border width in points (Java <c>setBorderWidthBottom</c>).</summary>
    public float BorderWidthBottom { get; set; } = 0.5f;

    /// <summary>Border colour of the left/right/top sides (iText default black; HTML colour text).</summary>
    public string BorderColor { get; set; } = "#000000";

    /// <summary>Bottom border colour (Java <c>setBorderColorBottom(BaseColor.BLACK)</c>).</summary>
    public string? BorderColorBottom { get; set; }

    /// <summary>Cell background colour (Java <c>setBackgroundColor(BaseColor.LIGHT_GRAY)</c>; HTML colour text).</summary>
    public string? BackgroundColor { get; set; }
}

/// <summary>
/// A table of a <see cref="SmjPdfDocument"/> (Java's <c>com.itextpdf.text.pdf.PdfPTable</c>).
/// </summary>
/// <remarks>
/// Java creates the table from relative column widths and then appends cells; iText groups the cells into rows from
/// their colspans and pads a short row with empty cells. The port reproduces the grouping in <see cref="AddCell"/> and
/// the padding in <see cref="SmjPdfDocument.Write"/>. Column widths are relative weights in Java and become percentages
/// in HTML.
/// </remarks>
public sealed class SmjPdfTable : SmjPdfElement
{
    /// <summary>Rows built from the appended cells.</summary>
    private readonly List<List<SmjPdfCell>> rows = [];

    /// <summary>Columns already covered in the current row.</summary>
    private int currentRowSpan;

    /// <summary>
    /// Creates a table with the given relative column widths (Java <c>new PdfPTable(float[])</c>).
    /// </summary>
    /// <param name="columnWidths">Relative width of every column.</param>
    public SmjPdfTable(float[] columnWidths)
    {
        ColumnWidths = columnWidths;
        ColumnCount = columnWidths.Length;
    }

    /// <summary>The relative column widths.</summary>
    public float[] ColumnWidths { get; }

    /// <summary>The number of columns.</summary>
    public int ColumnCount { get; }

    /// <summary>The rows, in insertion order (a short last row is padded when written).</summary>
    public List<List<SmjPdfCell>> Rows => rows;

    /// <summary>
    /// Appends a cell (Java <c>PdfPTable.addCell</c>); starts a new row when the current one is complete.
    /// </summary>
    /// <param name="cell">Cell to add.</param>
    public void AddCell(SmjPdfCell cell)
    {
        var colspan = Math.Max(1, cell.Colspan);
        if (rows.Count == 0
            || currentRowSpan >= ColumnCount
            || (currentRowSpan > 0 && currentRowSpan + colspan > ColumnCount))
        {
            rows.Add([]);
            currentRowSpan = 0;
        }

        rows[^1].Add(cell);
        currentRowSpan += colspan;
    }
}

/// <summary>
/// An image of a <see cref="SmjPdfDocument"/> (Java's <c>com.itextpdf.text.Image</c>).
/// </summary>
/// <remarks>
/// The HTML output embeds the bytes as a base64 data URI (the text counterpart of embedding the picture in the PDF); the
/// delimited formats cannot carry an image, so <see cref="SmjPdfDocument.Write"/> skips it there.
/// </remarks>
public sealed class SmjPdfImage : SmjPdfElement
{
    /// <summary>
    /// Creates an image with a fixed size (Java <c>Image.scaleToFit(100, 30)</c>).
    /// </summary>
    /// <param name="data">Image bytes, or <see langword="null"/> when the image has no stored data.</param>
    /// <param name="width">Target width in points.</param>
    /// <param name="height">Target height in points.</param>
    public SmjPdfImage(byte[]? data, int width, int height)
    {
        Data = data;
        Width = width;
        Height = height;
    }

    /// <summary>The image bytes.</summary>
    public byte[]? Data { get; }

    /// <summary>Target width in points.</summary>
    public int Width { get; }

    /// <summary>Target height in points.</summary>
    public int Height { get; }

    /// <summary>
    /// Detects the image MIME type needed by the HTML data URI from the file signature.
    /// </summary>
    /// <returns>The MIME type ("image/png" when the signature is unknown).</returns>
    public string GetMimeType()
    {
        var data = Data;
        if (data is null)
        {
            return "image/png";
        }

        if (data.Length >= 8
            && data[0] == 0x89 && data[1] == 0x50 && data[2] == 0x4E && data[3] == 0x47
            && data[4] == 0x0D && data[5] == 0x0A && data[6] == 0x1A && data[7] == 0x0A)
        {
            return "image/png";
        }

        if (data.Length >= 3 && data[0] == 0xFF && data[1] == 0xD8 && data[2] == 0xFF)
        {
            return "image/jpeg";
        }

        if (data.Length >= 4 && data[0] == (byte)'G' && data[1] == (byte)'I' && data[2] == (byte)'F'
            && data[3] == (byte)'8')
        {
            return "image/gif";
        }

        return "image/png";
    }
}

/// <summary>
/// A text/HTML document: the replacement for Java's iText <c>com.itextpdf.text.Document</c>.
/// </summary>
/// <remarks>
/// The Java report writes a real binary PDF through iText. No iText (or other PDF) dependency exists in this port and no
/// PDF writer is invented here; the document keeps only what a text format can represent - metadata, paragraphs, the
/// report table (text, colspans, alignment, borders, background colour, relative column widths) and the footer lines -
/// and serialises to <see cref="TextExportFormat.Html"/> or to delimited text (<see cref="TextExportFormat.Csv"/>,
/// <see cref="TextExportFormat.Tsv"/>), the precedent of the ported <c>Compiere.Impexp.AbstractExcelExporter</c> and
/// <c>org.adempiere.excel.SmjXlsReport</c>.
/// <para><b>HTML:</b> honouring the metadata (<c>document.addTitle/addAuthor/addCreator</c>) as document title/meta tags,
/// the paragraphs as styled <c>&lt;p&gt;</c> (font family, size, bold/italic, alignment), the table as a
/// <c>&lt;table&gt;</c> with a <c>&lt;colgroup&gt;</c> carrying the relative widths as percentages, cells with
/// <c>colspan</c> and CSS borders/background colours, the logo as a base64 data URI and the page footers as footer
/// <c>&lt;div&gt;</c> lines with the total page count appended (see <see cref="SetTotalPages"/>).</para>
/// <para><b>Delimited:</b> every paragraph is one single-field line, the table is written with one line per row (a
/// spanning cell occupies its first column and leaves its remaining columns empty, a short row is padded), and the
/// footer lines follow the table. Styling (fonts, borders, colours, alignment, colspans, widths) has no delimited
/// counterpart and is dropped; an image is not written at all.</para>
/// </remarks>
public sealed class SmjPdfDocument
{
    /// <summary>Elements of the document, in insertion order.</summary>
    private readonly List<SmjPdfElement> elements = [];

    /// <summary>Footer lines added by the page events.</summary>
    private readonly List<(string Text, SmjPdfFont? Font)> footerLines = [];

    /// <summary>Total page count (Java's total-page <c>PdfTemplate</c>); the text document has one logical page.</summary>
    private int totalPages = 1;

    /// <summary>The document title (Java <c>document.addTitle</c>).</summary>
    public string? Title { get; private set; }

    /// <summary>The document author (Java <c>document.addAuthor</c>).</summary>
    public string? Author { get; private set; }

    /// <summary>The document creator (Java <c>document.addCreator</c>).</summary>
    public string? Creator { get; private set; }

    /// <summary>
    /// Opens the document (Java <c>Document.open()</c>); a text document is open from construction, so this is a no-op
    /// kept for the call sequence.
    /// </summary>
    public void Open()
    {
        //	iText opens the PDF writer here; the text document needs no open.
    }

    /// <summary>
    /// Closes the document (Java <c>Document.close()</c>); the caller owns the text writer, so this is a no-op kept for
    /// the call sequence.
    /// </summary>
    public void Close()
    {
        //	iText flushes and closes the PDF here; the text writer is closed by the caller of Write.
    }

    /// <summary>
    /// Adds an element (Java <c>Document.add(Element)</c>).
    /// </summary>
    /// <param name="element">Element to add.</param>
    public void Add(SmjPdfElement element) => elements.Add(element);

    /// <summary>Sets the document title (Java <c>Document.addTitle</c>).</summary>
    /// <param name="title">Title.</param>
    public void AddTitle(string? title) => Title = title;

    /// <summary>Sets the document author (Java <c>Document.addAuthor</c>).</summary>
    /// <param name="author">Author.</param>
    public void AddAuthor(string? author) => Author = author;

    /// <summary>Sets the document creator (Java <c>Document.addCreator</c>).</summary>
    /// <param name="creator">Creator.</param>
    public void AddCreator(string? creator) => Creator = creator;

    /// <summary>
    /// Adds a footer line (the text counterpart of the page-event drawing; see <see cref="SmjPdfReport.OnEndPage"/>).
    /// The total page count is appended when the document is written.
    /// </summary>
    /// <param name="text">Footer text (Java's text up to the total-page template).</param>
    /// <param name="font">Footer font, or <see langword="null"/>.</param>
    public void AddFooterLine(string? text, SmjPdfFont? font = null) => footerLines.Add((text ?? "", font));

    /// <summary>
    /// Sets the total page count drawn into the footer template (Java <c>PdfTemplate.showText(...)</c> inside
    /// <see cref="SmjPdfReport.OnCloseDocument"/>).
    /// </summary>
    /// <param name="pages">Total page count.</param>
    public void SetTotalPages(int pages) => totalPages = pages;

    /// <summary>
    /// Serialises the document as text (Java's iText <c>Document.close()</c>/byte stream).
    /// </summary>
    /// <param name="writer">Destination writer (the caller owns it).</param>
    /// <param name="format">Text format to write.</param>
    public void Write(TextWriter writer, TextExportFormat format)
    {
        if (format == TextExportFormat.Html)
        {
            WriteHtmlStart(writer);
        }

        foreach (var element in elements)
        {
            switch (element)
            {
                case SmjPdfParagraph paragraph:
                    WriteParagraph(writer, paragraph, format);
                    break;
                case SmjPdfTable table:
                    WriteTable(writer, table, format);
                    break;
                case SmjPdfImage image:
                    WriteImage(writer, image, format);
                    break;
            }
        }

        if (format == TextExportFormat.Html)
        {
            WriteHtmlFooters(writer);
            writer.Write("</body>\n</html>\n");
        }
        else
        {
            WriteDelimitedFooters(writer, format);
        }
    }

    /// <summary>
    /// Writes the HTML document head: Java's document metadata as title and meta elements.
    /// </summary>
    /// <param name="writer">Destination writer.</param>
    private void WriteHtmlStart(TextWriter writer)
    {
        writer.Write("<!DOCTYPE html>\n<html>\n<head>\n<meta charset=\"utf-8\"/>\n<title>");
        writer.Write(HtmlEncode(Title ?? ""));
        writer.Write("</title>\n");
        if (Author is not null)
        {
            writer.Write("<meta name=\"author\" content=\"");
            writer.Write(HtmlEncode(Author));
            writer.Write("\"/>\n");
        }

        if (Creator is not null)
        {
            writer.Write("<meta name=\"generator\" content=\"");
            writer.Write(HtmlEncode(Creator));
            writer.Write("\"/>\n");
        }

        writer.Write("</head>\n<body>\n");
    }

    /// <summary>
    /// Writes one paragraph and its nested paragraphs.
    /// </summary>
    /// <param name="writer">Destination writer.</param>
    /// <param name="paragraph">Paragraph to write.</param>
    /// <param name="format">Text format.</param>
    private static void WriteParagraph(TextWriter writer, SmjPdfParagraph paragraph, TextExportFormat format)
    {
        if (format == TextExportFormat.Html)
        {
            writer.Write("<p");
            var style = BuildStyle(paragraph.Font, paragraph.Alignment);
            if (style.Length > 0)
            {
                writer.Write(" style=\"");
                writer.Write(style);
                writer.Write('"');
            }

            writer.Write('>');
            writer.Write(HtmlEncode(paragraph.Text ?? ""));
            writer.Write("</p>\n");
        }
        else
        {
            writer.Write(paragraph.Text ?? "");
            writer.Write("\r\n");
        }

        foreach (var child in paragraph.Children)
        {
            WriteParagraph(writer, child, format);
        }
    }

    /// <summary>
    /// Writes the report table.
    /// </summary>
    /// <param name="writer">Destination writer.</param>
    /// <param name="table">Table to write.</param>
    /// <param name="format">Text format.</param>
    private static void WriteTable(TextWriter writer, SmjPdfTable table, TextExportFormat format)
    {
        if (format == TextExportFormat.Html)
        {
            WriteHtmlTable(writer, table);
        }
        else
        {
            WriteDelimitedTable(writer, table, format == TextExportFormat.Tsv ? '\t' : ',');
        }
    }

    /// <summary>
    /// Writes the table as HTML, honouring colspans, borders, background colours, alignment and relative widths.
    /// </summary>
    /// <param name="writer">Destination writer.</param>
    /// <param name="table">Table to write.</param>
    private static void WriteHtmlTable(TextWriter writer, SmjPdfTable table)
    {
        writer.Write("<table>\n");
        writer.Write("<colgroup>");
        var totalWidth = 0f;
        foreach (var width in table.ColumnWidths)
        {
            totalWidth += width;
        }

        foreach (var width in table.ColumnWidths)
        {
            writer.Write("<col style=\"width:");
            writer.Write(totalWidth > 0f
                ? (width / totalWidth * 100f).ToString("0.###", CultureInfo.InvariantCulture)
                : "0");
            writer.Write("%\"/>");
        }

        writer.Write("</colgroup>\n");
        foreach (var row in table.Rows)
        {
            writer.Write("<tr>");
            var rowSpan = 0;
            foreach (var cell in row)
            {
                writer.Write("<td");
                WriteHtmlCellAttributes(writer, cell);
                writer.Write('>');
                writer.Write(HtmlEncode(cell.Text ?? ""));
                writer.Write("</td>");
                rowSpan += Math.Max(1, cell.Colspan);
            }

            for (; rowSpan < table.ColumnCount; rowSpan++)
            {
                writer.Write("<td></td>");
            }

            writer.Write("</tr>\n");
        }

        writer.Write("</table>\n");
    }

    /// <summary>
    /// Writes the <c>colspan</c> and <c>style</c> attributes of a cell.
    /// </summary>
    /// <param name="writer">Destination writer.</param>
    /// <param name="cell">Cell.</param>
    private static void WriteHtmlCellAttributes(TextWriter writer, SmjPdfCell cell)
    {
        if (cell.Colspan > 1)
        {
            writer.Write(" colspan=\"");
            writer.Write(cell.Colspan.ToString(CultureInfo.InvariantCulture));
            writer.Write('"');
        }

        var style = BuildCellStyle(cell);
        if (style.Length > 0)
        {
            writer.Write(" style=\"");
            writer.Write(style);
            writer.Write('"');
        }
    }

    /// <summary>
    /// Writes the table as delimited text, one line per row.
    /// </summary>
    /// <param name="writer">Destination writer.</param>
    /// <param name="table">Table to write.</param>
    /// <param name="delimiter">Field delimiter.</param>
    private static void WriteDelimitedTable(TextWriter writer, SmjPdfTable table, char delimiter)
    {
        foreach (var row in table.Rows)
        {
            var fields = new List<string>();
            foreach (var cell in row)
            {
                fields.Add(QuoteDelimited(cell.Text, delimiter));
                for (var i = 1; i < Math.Max(1, cell.Colspan); i++)
                {
                    fields.Add("");
                }
            }

            while (fields.Count < table.ColumnCount)
            {
                fields.Add("");
            }

            writer.Write(string.Join(delimiter, fields));
            writer.Write("\r\n");
        }
    }

    /// <summary>
    /// Writes an image as an HTML base64 data URI; delimited formats cannot carry an image and skip it.
    /// </summary>
    /// <param name="writer">Destination writer.</param>
    /// <param name="image">Image to write.</param>
    /// <param name="format">Text format.</param>
    private static void WriteImage(TextWriter writer, SmjPdfImage image, TextExportFormat format)
    {
        if (format != TextExportFormat.Html || image.Data is null)
        {
            return;
        }

        writer.Write("<img src=\"data:");
        writer.Write(image.GetMimeType());
        writer.Write(";base64,");
        writer.Write(Convert.ToBase64String(image.Data));
        writer.Write("\" width=\"");
        writer.Write(image.Width.ToString(CultureInfo.InvariantCulture));
        writer.Write("\" height=\"");
        writer.Write(image.Height.ToString(CultureInfo.InvariantCulture));
        writer.Write("\" alt=\"logo\"/>\n");
    }

    /// <summary>
    /// Writes the footer lines as HTML, appending the total page count.
    /// </summary>
    /// <param name="writer">Destination writer.</param>
    private void WriteHtmlFooters(TextWriter writer)
    {
        foreach (var (text, font) in footerLines)
        {
            writer.Write("<div class=\"footer\"");
            if (font is SmjPdfFont footerFont)
            {
                writer.Write(" style=\"");
                writer.Write(footerFont.ToCss());
                writer.Write('"');
            }

            writer.Write('>');
            writer.Write(HtmlEncode(FooterText(text)));
            writer.Write("</div>\n");
        }
    }

    /// <summary>
    /// Writes the footer lines as delimited single-field lines, appending the total page count.
    /// </summary>
    /// <param name="writer">Destination writer.</param>
    /// <param name="format">Text format.</param>
    private void WriteDelimitedFooters(TextWriter writer, TextExportFormat format)
    {
        var delimiter = format == TextExportFormat.Tsv ? '\t' : ',';
        foreach (var (text, _) in footerLines)
        {
            writer.Write(QuoteDelimited(FooterText(text), delimiter));
            writer.Write("\r\n");
        }
    }

    /// <summary>
    /// Appends the total page count to a footer line (iText draws it from the page template right after the text).
    /// </summary>
    /// <param name="text">Footer text.</param>
    /// <returns>The complete footer line.</returns>
    private string FooterText(string text) => text + totalPages.ToString(CultureInfo.InvariantCulture);

    /// <summary>
    /// Builds CSS declarations for a paragraph font and alignment.
    /// </summary>
    /// <param name="font">Font, or <see langword="null"/>.</param>
    /// <param name="alignment">Alignment.</param>
    /// <returns>The CSS declarations (empty for the default left alignment without a font).</returns>
    private static string BuildStyle(SmjPdfFont? font, SmjPdfAlignment alignment)
    {
        var css = new StringBuilder();
        AppendAlignment(css, alignment);
        if (font is SmjPdfFont paragraphFont)
        {
            if (css.Length > 0)
            {
                css.Append(';');
            }

            css.Append(paragraphFont.ToCss());
        }

        return css.ToString();
    }

    /// <summary>
    /// Builds CSS declarations for a cell: alignment, border, background and font.
    /// </summary>
    /// <param name="cell">Cell.</param>
    /// <returns>The CSS declarations.</returns>
    private static string BuildCellStyle(SmjPdfCell cell)
    {
        var css = new StringBuilder();
        if (!cell.Border)
        {
            css.Append("border:none");
        }
        else
        {
            AppendSideBorder(css, "border-left", cell.BorderWidthLeft, cell.BorderColor);
            AppendSideBorder(css, "border-right", cell.BorderWidthRight, cell.BorderColor);
            AppendSideBorder(css, "border-top", cell.BorderWidthTop, cell.BorderColor);
            AppendSideBorder(css, "border-bottom", cell.BorderWidthBottom,
                cell.BorderColorBottom ?? cell.BorderColor);
        }

        if (cell.BackgroundColor is { } background)
        {
            css.Append(";background-color:").Append(background);
        }

        AppendAlignment(css, cell.HorizontalAlignment);
        if (cell.Font is SmjPdfFont cellFont)
        {
            css.Append(';').Append(cellFont.ToCss());
        }

        return css.ToString().TrimStart(';');
    }

    /// <summary>
    /// Appends the CSS declaration of one cell border side.
    /// </summary>
    /// <param name="css">CSS builder.</param>
    /// <param name="property">CSS property name.</param>
    /// <param name="width">Border width in points.</param>
    /// <param name="color">Border colour.</param>
    private static void AppendSideBorder(StringBuilder css, string property, float width, string color)
    {
        if (width <= 0f)
        {
            css.Append(';').Append(property).Append(":none");
            return;
        }

        css.Append(';')
            .Append(property)
            .Append(':')
            .Append(width.ToString(CultureInfo.InvariantCulture))
            .Append("pt solid ")
            .Append(color);
    }

    /// <summary>
    /// Appends the CSS declaration of an alignment.
    /// </summary>
    /// <param name="css">CSS builder.</param>
    /// <param name="alignment">Alignment.</param>
    private static void AppendAlignment(StringBuilder css, SmjPdfAlignment alignment)
    {
        if (alignment == SmjPdfAlignment.Left)
        {
            return;
        }

        css.Append("text-align:").Append(alignment == SmjPdfAlignment.Center ? "center" : "right");
    }

    /// <summary>
    /// Quotes a delimited field when needed (RFC 4180 style).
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
/// Creates the PDF report of the <c>T_Report</c> table honouring the custom report settings.
/// Port of <c>org.adempiere.pdf.SmjPdfReport</c> (581 Java lines).
/// </summary>
/// <remarks>
/// The class builds the report layout (logo, centred title block, report-column header, data rows with their line styles
/// and hierarchy indentation) and serialises it through <see cref="SmjPdfDocument"/>.
/// <para><b>Binary PDF gap (deliberate, no iText):</b> the Java class is an iText 5 <c>PdfPageEventHelper</c> that
/// produces a real PDF byte stream: page size LETTER with 20/20/20/40pt margins, <c>BaseFont</c>/<c>FontFactory</c>
/// fonts, a <c>PdfPTable</c> with relative column widths, <c>PdfPCell</c> borders and <c>BaseColor</c>s, an embedded
/// logo through AWT <c>Toolkit</c>/<c>Image.getInstance</c> scaled to 100x30, document metadata and a two-line page
/// footer positioned with <c>PdfContentByte</c> text matrices. None of that can be produced as text and no binary PDF
/// writer is invented here. The port therefore renders the same document into <see cref="TextExportFormat.Html"/> (the
/// close text equivalent: head metadata, styled paragraphs, table with colspans/borders/widths, base64 logo and footer
/// lines) or into <see cref="TextExportFormat.Csv"/>/<see cref="TextExportFormat.Tsv"/>, the precedent of the ported
/// <c>Compiere.Impexp.AbstractExcelExporter</c> and <c>org.adempiere.excel.SmjXlsReport</c>. Only text is ever written:
/// <see cref="ToFile(SmjPdfDocument, string?[])"/> writes <c>.html</c>/<c>.csv</c>/<c>.tsv</c> instead of the Java
/// <c>.pdf</c>.</para>
/// <para><b>No LayoutEngine:</b> Java's <c>SmjPdfReport</c> composes its pages directly with iText; it does not use the
/// print-format layout engine. The ported <c>Compiere.Print.LayoutEngine</c> is the <c>MPrintFormat</c> renderer and has
/// no part in this report, so there is nothing to reuse here.</para>
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item><c>LinkedList&lt;ReportTO&gt;</c> and the Java <c>Iterator</c> loop are kept (the loop becomes a
/// <c>foreach</c>); <c>BigDecimal</c> → <see cref="decimal"/>?; <c>String</c> → <see cref="string"/>?;
/// <c>Integer logoId</c> → <see cref="int"/>?.</item>
/// <item><c>com.itextpdf.text.Document</c> → <see cref="SmjPdfDocument"/>; <c>Paragraph</c> →
/// <see cref="SmjPdfParagraph"/>; <c>PdfPTable</c> → <see cref="SmjPdfTable"/>; <c>PdfPCell</c> →
/// <see cref="SmjPdfCell"/>; <c>Image</c> → <see cref="SmjPdfImage"/>; <c>Font</c> → <see cref="SmjPdfFont"/>;
/// <c>BaseColor.LIGHT_GRAY</c> (0xC0C0C0) → the CSS colour <c>#C0C0C0</c> and <c>BaseColor.BLACK</c> → <c>#000000</c>.</item>
/// <item><c>PdfWriter</c>, <c>PdfContentByte</c>, <c>PdfTemplate</c>, <c>BaseFont</c>, <c>PageSize</c>,
/// <c>rectangle</c> coordinates, <c>beginText/setTextMatrix/showText/addTemplate</c>, <c>getWidthPoint</c>,
/// <c>saveState/restoreState</c> and the <c>ByteArrayOutputStream</c> are iText-only and omitted; see the binary PDF
/// gap above. <c>onOpenDocument</c> therefore only keeps the footer font descriptor, <c>onEndPage</c> appends the same
/// footer line(s) Java draws (with the date rendered through the invariant culture instead of <c>Date.toString()</c>),
/// and <c>onCloseDocument</c> records the total page count (<c>writer.getPageNumber()</c>) in the document. iText
/// increments the page number on page breaks; the text document has one logical page, kept in a field documented at
/// <c>pageNumber</c>. <c>generate</c> calls <c>onEndPage</c> twice (before and after the content), exactly as Java; iText
/// draws the identical footer line at the same coordinates twice (an overprint), whereas the text document can only
/// append the line twice, so the HTML/CSV output carries it twice.</item>
/// <item><c>java.awt.Toolkit.createImage</c> + <c>Image.getInstance</c> + <c>scaleToFit(100,30)</c> → the bytes from
/// <see cref="MImage.GetData"/> wrapped in <see cref="SmjPdfImage"/> with the same 100x30 target size (rendered as an
/// HTML data URI; the delimited formats skip it).</item>
/// <item><c>Font.FontFamily.HELVETICA</c>/<c>FontFactory.getFont(family, size, style)</c> → <see cref="SmjPdfFont"/>
/// (family name and size kept; <c>BOLD</c>/<c>BOLDITALIC</c>/<c>NORMAL</c> become the bold/italic flags). The font code
/// is still split with <c>String.split("-")</c> → <see cref="string.Split(char[])"/> and its third part parsed with
/// <see cref="int.Parse(string, IFormatProvider)"/>; a malformed code throws exactly where Java throws.</item>
/// <item><c>Msg.translate(Env.getCtx(), "name")</c> → <see cref="Msg.Translate(IDictionary{string, object?}, string?)"/>;
/// <c>String.toUpperCase()</c> → <see cref="string.ToUpperInvariant"/> (the port's locale-free convention).</item>
/// <item><c>BigDecimal.setScale(2, RoundingMode.HALF_UP)</c> + <c>new DecimalFormat("###,###,###,##0.00")</c> →
/// <see cref="Math.Round(decimal, int, MidpointRounding)"/> with <see cref="MidpointRounding.AwayFromZero"/> (Java's
/// <c>HALF_UP</c>) and the equivalent .NET pattern <c>"#,##0.00"</c> with <see cref="CultureInfo.InvariantCulture"/>
/// (the Java pattern only repeats the thousand separators, which .NET's grouping already applies).</item>
/// <item><c>System.getProperty("java.io.tmpdir")</c> → <see cref="Path.GetTempPath"/>;
/// <c>System.getProperty("file.separator")</c> → <see cref="Path.DirectorySeparatorChar"/>;
/// <c>FileOutputStream</c>/<c>FileNotFound(IOException)</c> → a UTF-8 (no BOM) <see cref="StreamWriter"/> over a
/// <see cref="FileStream"/>, with the same <see cref="FileNotFoundException"/>/<see cref="IOException"/> catch branches.</item>
/// <item><c>log.isLoggable(Level.FINE)</c> has no C# counterpart on <see cref="CLogger"/>, so it becomes
/// <see cref="CLogMgt.IsEnabled(LogLevel)"/> (the ported <c>AbstractExcelExporter</c> precedent);
/// <c>System.out/System.err.println</c> + <c>printStackTrace</c> → <see cref="Console"/> writes.</item>
/// <item><c>logoId &gt; 0</c> autounboxes the Java <c>Integer</c> (a <c>NullPointerException</c> for null); the port
/// treats a missing id as "no logo" (<c>is int</c> pattern) because the nullable-value-type rules forbid
/// <c>.Value</c> - the same substitution as the ported <c>SmjXlsReport</c>.</item>
/// <item>The <c>nameTrx</c> parameter is unused in the Java method as well and is kept for signature fidelity.</item>
/// </list>
/// <para>Omitted members: <c>baosPDF</c> (the byte stream is replaced by the returned <see cref="SmjPdfDocument"/>),
/// <c>writer</c> and <c>helv</c> (the <c>BaseFont</c> is reduced to <see cref="footerFont"/>), <c>total</c> (the
/// total-page template becomes <see cref="SmjPdfDocument.SetTotalPages"/>), the iText imports and the
/// <c>PdfPageEventHelper</c> base class (no iText). Java reads the field <c>document</c> after assigning it; the port
/// keeps the field so <c>onOpenDocument/onEndPage/onCloseDocument</c> can be driven from <c>generate</c>.</para>
/// </remarks>
public class SmjPdfReport
{
    /// <summary>Logger (Java's public <c>log</c> field).</summary>
    public CLogger log = CLogger.GetCLogger(typeof(SmjPdfReport));

    /// <summary>Title font (Java <c>titleFont</c>, Helvetica 15 bold-italic by default).</summary>
    private SmjPdfFont titleFont = new("Helvetica", 15, Bold: true, Italic: true);

    /// <summary>Table title font (Java <c>titleTableFont</c>, Helvetica 12 bold-italic by default).</summary>
    private SmjPdfFont titleTableFont = new("Helvetica", 12, Bold: true, Italic: true);

    /// <summary>Category (header) font (Java <c>catFont</c>, Helvetica 12 bold by default).</summary>
    private SmjPdfFont catFont = new("Helvetica", 12, Bold: true, Italic: false);

    /// <summary>Sub (data) font (Java <c>subFont</c>, Helvetica 10 normal by default).</summary>
    private SmjPdfFont subFont = new("Helvetica", 10, Bold: false, Italic: false);

    /// <summary>Number of report columns (Java <c>cols = m_columns.length + 2</c>).</summary>
    private int cols = 0;

    /// <summary>The report rows (Java <c>data</c>).</summary>
    private LinkedList<ReportTO>? data = null;

    /// <summary>The document being generated (Java <c>document</c>).</summary>
    private SmjPdfDocument? document = null;

    /// <summary>The report table (Java <c>table</c>).</summary>
    private SmjPdfTable? table = null;

    /// <summary>The footer font (Java's <c>helv</c> <c>BaseFont</c>, reduced to a descriptor; Helvetica 8).</summary>
    private SmjPdfFont footerFont = new("Helvetica", 8, Bold: false, Italic: false);

    /// <summary>
    /// The current page number (Java's <c>writer.getPageNumber()</c>). iText increments it on page breaks; the text
    /// document has one logical page, so it stays 1 and <see cref="OnCloseDocument"/> records it as the total.
    /// </summary>
    private int pageNumber = 1;

    /// <summary>
    /// Generates the PDF report into a byte stream.
    /// Generate PDF Report into ByteArrayOutputStream.
    /// </summary>
    /// <param name="dataReport">Report rows (<c>T_Report</c>).</param>
    /// <param name="nameTrx">Unused in Java as well; kept for signature fidelity.</param>
    /// <param name="generalTitle">General title lines (index 0 title, 1/2 period prefixes).</param>
    /// <param name="clientName">Client name.</param>
    /// <param name="clientNIT">Client tax id.</param>
    /// <param name="periodName">Period name.</param>
    /// <param name="currencyName">Currency name.</param>
    /// <param name="m_columns">Report columns.</param>
    /// <param name="codeFont">Font code (<c>family-style-size</c>, for example <c>Helvetica-Bold-10</c>).</param>
    /// <param name="city">City.</param>
    /// <param name="logoId">AD_Image_ID of the company logo, or <see langword="null"/>.</param>
    /// <returns>The generated text document (the Java <c>ByteArrayOutputStream</c>), or <see langword="null"/> when the
    /// document could not even be created.</returns>
    /// <remarks>Java returns its byte stream even after an exception (the catch only prints); the port returns the
    /// partially built document in that case, which is the same "best effort" result.</remarks>
    public SmjPdfDocument? Generate(LinkedList<ReportTO> dataReport, string? nameTrx, string?[] generalTitle,
        string? clientName, string? clientNIT, string? periodName, string? currencyName,
        MReportColumn[] m_columns, string? codeFont, string? city, int? logoId)
    {
        data = dataReport;
        //	Java dereferences codeFont with split(); a null value is a NullPointerException there as well.
        var fontPar = codeFont!.Split('-');
        var lFont = int.Parse(fontPar[2], CultureInfo.InvariantCulture);
        titleFont = new SmjPdfFont(fontPar[0], lFont + 5, Bold: true, Italic: true);
        titleTableFont = new SmjPdfFont(fontPar[0], lFont + 2, Bold: true, Italic: true);
        catFont = new SmjPdfFont(fontPar[0], lFont + 2, Bold: true, Italic: false);
        subFont = new SmjPdfFont(fontPar[0], lFont, Bold: false, Italic: false);
        try
        {
            //	Java: new Document(PageSize.LETTER, 20, 20, 20, 40); PdfWriter.getInstance(document, baosPDF).
            //	Page geometry and the PDF writer are iText-only; the text document carries the content instead.
            var pdfDocument = new SmjPdfDocument();
            document = pdfDocument;
            pdfDocument.Open();
            // metadata del documento - document metadata
            pdfDocument.AddTitle(generalTitle[0]);
            pdfDocument.AddAuthor("SmartJSP S.A.S.");
            pdfDocument.AddCreator("SmartJSP S.A.S.");
            OnOpenDocument(pdfDocument);
            OnEndPage(pdfDocument);

            // //////////////////////////////////////////////////////////////////////////////////////
            // agrega el logo - add logo
            if (logoId is int logoImageId && logoImageId > 0)
            {
                var mimage = MImage.Get(Env.GetCtx(), logoImageId);
                var imageData = mimage.GetData();
                pdfDocument.Add(new SmjPdfImage(imageData, 100, 30));
            }

            // Titulo General - general Title
            var genTitle = new SmjPdfParagraph(DataNull(generalTitle[0]).ToUpperInvariant(), titleFont,
                SmjPdfAlignment.Center);
            pdfDocument.Add(genTitle);
            // empresa - Company
            var clitName = new SmjPdfParagraph(DataNull(clientName).ToUpperInvariant(), titleFont,
                SmjPdfAlignment.Center);
            pdfDocument.Add(clitName);
            // Ciudad - City
            var cliCity = new SmjPdfParagraph(DataNull(city).ToUpperInvariant(), titleFont, SmjPdfAlignment.Center);
            pdfDocument.Add(cliCity);
            // NIT
            var cliNIT = new SmjPdfParagraph(DataNull(clientNIT).ToUpperInvariant(), titleFont,
                SmjPdfAlignment.Center);
            pdfDocument.Add(cliNIT);
            // periodo - Period
            var pn = "";
            if (generalTitle[1] is { Length: > 0 })
            {
                pn = generalTitle[1] + " " + periodName;
            }
            else
            {
                pn = periodName ?? "";
            }

            if (generalTitle[2] is { Length: > 0 })
            {
                pn = pn + " " + generalTitle[2];
            }

            var perName = new SmjPdfParagraph(DataNull(pn).ToUpperInvariant(), titleTableFont,
                SmjPdfAlignment.Center);
            pdfDocument.Add(perName);
            // tipo moneda - currency
            var currency = new SmjPdfParagraph(DataNull(currencyName), titleTableFont, SmjPdfAlignment.Center);
            AddEmptyLine(currency, 2);
            pdfDocument.Add(currency);
            cols = m_columns.Length + 2;
            var columnWidths = new float[cols];
            columnWidths[0] = 1f;
            columnWidths[1] = 3f;
            for (var i = 2; i < cols; i++)
            {
                columnWidths[i] = 1f;
            }

            var headerTable = new SmjPdfTable(columnWidths);
            table = headerTable;

            // //Titulos de la tabla - Table titles
            // Nombre - name
            var cellTitle = new SmjPdfCell(Msg.Translate(Env.GetCtx(), "name").ToUpperInvariant(), catFont)
            {
                HorizontalAlignment = SmjPdfAlignment.Right,
                BackgroundColor = "#C0C0C0",
            };
            headerTable.AddCell(cellTitle);
            // Desripcion - description
            cellTitle = new SmjPdfCell(Msg.Translate(Env.GetCtx(), "description").ToUpperInvariant(), catFont)
            {
                HorizontalAlignment = SmjPdfAlignment.Left,
                BackgroundColor = "#C0C0C0",
            };
            headerTable.AddCell(cellTitle);
            // columnas de valores - Value Columns
            foreach (var mcol in m_columns)
            {
                var colName = mcol.Name;
                //	Java calls toUpperCase() on the column name without a null check.
                cellTitle = new SmjPdfCell(colName!.ToUpperInvariant(), catFont)
                {
                    HorizontalAlignment = SmjPdfAlignment.Right,
                    BackgroundColor = "#C0C0C0",
                };
                headerTable.AddCell(cellTitle);
            }//for columnas

            // TABLA DEL REPORTE - REPORT TABLE
            ReportTable();
            pdfDocument.Add(headerTable);

            // funciones que ponen el pie del porte - put footer
            OnEndPage(pdfDocument);
            OnCloseDocument(pdfDocument);
            pdfDocument.Close();
        }
        catch (Exception e)
        {
            Console.WriteLine("SMpdfReport(generar)ERROR:: al crear el documento PDF");
            Console.WriteLine(e.Message);
            Console.Error.WriteLine(e.ToString());
        }

        return document;
    }// generar

    /// <summary>
    /// coloca la tabla en el reporte - Put table in report.
    /// </summary>
    public void ReportTable()
    {
        //	Java dereferences the fields directly (a NullPointerException when ReportTable is called outside Generate).
        var reportTable = table!;
        foreach (var rpt in data!)
        {
            var lineStyle = rpt.GetReportlinestyle();
            if (lineStyle is not null && string.Equals(lineStyle, "T", StringComparison.Ordinal))
            {
                // Coloca titulo - put title
                var title = new SmjPdfCell(DataNull(rpt.GetDescription()), titleTableFont)
                {
                    Colspan = cols,
                    HorizontalAlignment = SmjPdfAlignment.Center,
                    Border = false,
                };
                reportTable.AddCell(title);
            }
            else if (lineStyle is not null && string.Equals(lineStyle, "L", StringComparison.Ordinal))
            {
                // coloca linea en el reporte - Put under line in the report
                var line = new SmjPdfCell("", subFont)
                {
                    Colspan = cols,
                };
                line.BorderWidthLeft = 0;
                line.BorderWidthRight = 0;
                line.BorderWidthTop = 0;
                line.BorderColorBottom = "#000000";
                reportTable.AddCell(line);
            }
            else if (lineStyle is not null && string.Equals(lineStyle, "X", StringComparison.Ordinal))
            {
                // coloca linea de total - Put total line
                SimpleLine();
            }
            else if (lineStyle is not null && string.Equals(lineStyle, "Z", StringComparison.Ordinal))
            {
                // coloca linea doble de total - Put total line doble
                for (var j = 0; j < 2; j++)
                {
                    SimpleLine();
                }
            }
            else if (lineStyle is not null && string.Equals(lineStyle, "D", StringComparison.Ordinal))
            {
                // coloca liena de descripcion - put description line
                var tableCell = new SmjPdfCell("")
                {
                    Border = false,
                };
                reportTable.AddCell(tableCell);
                tableCell = new SmjPdfCell("")
                {
                    BorderWidthLeft = 0,
                    BorderWidthRight = 0,
                    BorderWidthTop = 0,
                    BorderColorBottom = "#000000",
                };
                reportTable.AddCell(tableCell);
                for (var i = 0; i < (cols - 2); i++)
                {
                    tableCell = new SmjPdfCell("")
                    {
                        Border = false,
                    };
                    reportTable.AddCell(tableCell);
                }// for
            }
            else if (lineStyle is not null && string.Equals(lineStyle, "S", StringComparison.Ordinal))
            {
                // coloca linea en blanco - put empty line
                var line = new SmjPdfCell("         ")
                {
                    Colspan = cols,
                    Border = false,
                };
                reportTable.AddCell(line);
            }
            else if (rpt.GetTablevel() is int tablevel && tablevel > 0)
            {
                // coloca espacios a la izquierda para simular jeraquia - put left spaces to simulate hierarchy
                var jerarchy = new StringBuilder();
                for (var i = 1; i <= tablevel; i++)
                {
                    jerarchy.Append("   ");
                }

                var line = new SmjPdfCell(jerarchy.ToString() + DataNull(rpt.GetDescription()), catFont)
                {
                    Colspan = cols,
                    HorizontalAlignment = SmjPdfAlignment.Left,
                    Border = false,
                };
                reportTable.AddCell(line);
            }
            else
            {
                if (rpt.GetDescription() is not null)
                {
                    // nombre - name
                    var tableCell = new SmjPdfCell(DataNull(rpt.GetName()), subFont)
                    {
                        Border = false,
                        HorizontalAlignment = SmjPdfAlignment.Left,
                    };
                    reportTable.AddCell(tableCell);
                    // descripcion - description
                    tableCell = new SmjPdfCell(DataNull(rpt.GetDescription()), subFont)
                    {
                        Border = false,
                    };
                    reportTable.AddCell(tableCell);
                    // columnas 0 a 20 - cols 0 to 20
                    if (cols >= 3)
                    {
                        tableCell = new SmjPdfCell(FormatValue(rpt.GetCol_0()), subFont)
                        {
                            Border = false,
                            HorizontalAlignment = SmjPdfAlignment.Right,
                        };
                        reportTable.AddCell(tableCell);
                    }

                    if (cols >= 4)
                    {
                        tableCell = new SmjPdfCell(FormatValue(rpt.GetCol_1()), subFont)
                        {
                            Border = false,
                            HorizontalAlignment = SmjPdfAlignment.Right,
                        };
                        reportTable.AddCell(tableCell);
                    }

                    if (cols >= 5)
                    {
                        tableCell = new SmjPdfCell(FormatValue(rpt.GetCol_2()), subFont)
                        {
                            Border = false,
                            HorizontalAlignment = SmjPdfAlignment.Right,
                        };
                        reportTable.AddCell(tableCell);
                    }

                    if (cols >= 6)
                    {
                        tableCell = new SmjPdfCell(FormatValue(rpt.GetCol_3()), subFont)
                        {
                            Border = false,
                            HorizontalAlignment = SmjPdfAlignment.Right,
                        };
                        reportTable.AddCell(tableCell);
                    }

                    if (cols >= 7)
                    {
                        tableCell = new SmjPdfCell(FormatValue(rpt.GetCol_4()), subFont)
                        {
                            Border = false,
                            HorizontalAlignment = SmjPdfAlignment.Right,
                        };
                        reportTable.AddCell(tableCell);
                    }

                    if (cols >= 8)
                    {
                        tableCell = new SmjPdfCell(FormatValue(rpt.GetCol_5()), subFont)
                        {
                            Border = false,
                            HorizontalAlignment = SmjPdfAlignment.Right,
                        };
                        reportTable.AddCell(tableCell);
                    }

                    if (cols >= 9)
                    {
                        tableCell = new SmjPdfCell(FormatValue(rpt.GetCol_6()), subFont)
                        {
                            Border = false,
                            HorizontalAlignment = SmjPdfAlignment.Right,
                        };
                        reportTable.AddCell(tableCell);
                    }

                    if (cols >= 10)
                    {
                        tableCell = new SmjPdfCell(FormatValue(rpt.GetCol_7()), subFont)
                        {
                            Border = false,
                            HorizontalAlignment = SmjPdfAlignment.Right,
                        };
                        reportTable.AddCell(tableCell);
                    }

                    if (cols >= 11)
                    {
                        tableCell = new SmjPdfCell(FormatValue(rpt.GetCol_8()), subFont)
                        {
                            Border = false,
                            HorizontalAlignment = SmjPdfAlignment.Right,
                        };
                        reportTable.AddCell(tableCell);
                    }

                    if (cols >= 12)
                    {
                        tableCell = new SmjPdfCell(FormatValue(rpt.GetCol_9()), subFont)
                        {
                            Border = false,
                            HorizontalAlignment = SmjPdfAlignment.Right,
                        };
                        reportTable.AddCell(tableCell);
                    }

                    if (cols >= 13)
                    {
                        tableCell = new SmjPdfCell(FormatValue(rpt.GetCol_10()), subFont)
                        {
                            Border = false,
                            HorizontalAlignment = SmjPdfAlignment.Right,
                        };
                        reportTable.AddCell(tableCell);
                    }

                    if (cols >= 14)
                    {
                        tableCell = new SmjPdfCell(FormatValue(rpt.GetCol_11()), subFont)
                        {
                            Border = false,
                            HorizontalAlignment = SmjPdfAlignment.Right,
                        };
                        reportTable.AddCell(tableCell);
                    }

                    if (cols >= 15)
                    {
                        tableCell = new SmjPdfCell(FormatValue(rpt.GetCol_12()), subFont)
                        {
                            Border = false,
                            HorizontalAlignment = SmjPdfAlignment.Right,
                        };
                        reportTable.AddCell(tableCell);
                    }

                    if (cols >= 16)
                    {
                        tableCell = new SmjPdfCell(FormatValue(rpt.GetCol_13()), subFont)
                        {
                            Border = false,
                            HorizontalAlignment = SmjPdfAlignment.Right,
                        };
                        reportTable.AddCell(tableCell);
                    }

                    if (cols >= 17)
                    {
                        tableCell = new SmjPdfCell(FormatValue(rpt.GetCol_14()), subFont)
                        {
                            Border = false,
                            HorizontalAlignment = SmjPdfAlignment.Right,
                        };
                        reportTable.AddCell(tableCell);
                    }

                    if (cols >= 18)
                    {
                        tableCell = new SmjPdfCell(FormatValue(rpt.GetCol_15()), subFont)
                        {
                            Border = false,
                            HorizontalAlignment = SmjPdfAlignment.Right,
                        };
                        reportTable.AddCell(tableCell);
                    }

                    if (cols >= 19)
                    {
                        tableCell = new SmjPdfCell(FormatValue(rpt.GetCol_16()), subFont)
                        {
                            Border = false,
                            HorizontalAlignment = SmjPdfAlignment.Right,
                        };
                        reportTable.AddCell(tableCell);
                    }

                    if (cols >= 20)
                    {
                        tableCell = new SmjPdfCell(FormatValue(rpt.GetCol_17()), subFont)
                        {
                            Border = false,
                            HorizontalAlignment = SmjPdfAlignment.Right,
                        };
                        reportTable.AddCell(tableCell);
                    }

                    if (cols >= 21)
                    {
                        tableCell = new SmjPdfCell(FormatValue(rpt.GetCol_18()), subFont)
                        {
                            Border = false,
                            HorizontalAlignment = SmjPdfAlignment.Right,
                        };
                        reportTable.AddCell(tableCell);
                    }

                    if (cols >= 22)
                    {
                        tableCell = new SmjPdfCell(FormatValue(rpt.GetCol_19()), subFont)
                        {
                            Border = false,
                            HorizontalAlignment = SmjPdfAlignment.Right,
                        };
                        reportTable.AddCell(tableCell);
                    }

                    if (cols >= 23)
                    {
                        tableCell = new SmjPdfCell(FormatValue(rpt.GetCol_20()), subFont)
                        {
                            Border = false,
                            HorizontalAlignment = SmjPdfAlignment.Right,
                        };
                        reportTable.AddCell(tableCell);
                    }
                }// if description NO null
            }// final else
        }// while
    }// bodyReport

    /// <summary>
    /// coloca linea de total - Put total line.
    /// </summary>
    private void SimpleLine()
    {
        var reportTable = table!;
        var tableCell = new SmjPdfCell("")
        {
            Border = false,
        };
        reportTable.AddCell(tableCell);
        tableCell = new SmjPdfCell("")
        {
            Border = false,
        };
        reportTable.AddCell(tableCell);
        for (var i = 0; i < (cols - 2); i++)
        {
            tableCell = new SmjPdfCell("")
            {
                BorderWidthLeft = 0,
                BorderWidthRight = 0,
                BorderWidthTop = 0,
                BorderColorBottom = "#000000",
            };
            reportTable.AddCell(tableCell);
        }// for
    }//simpleLine

    /// <summary>
    /// predefine los valores del pie de pagina - predefined values footer.
    /// </summary>
    /// <param name="document">Document (Java receives the <c>PdfWriter</c> as well; it is iText-only).</param>
    public void OnOpenDocument(SmjPdfDocument document)
    {
        //	Java: total = writer.getDirectContent().createTemplate(100, 100); total.setBoundingBox(...) and
        //	helv = BaseFont.createFont(...) - the template and the BaseFont are iText primitives and are omitted; the
        //	footer font descriptor keeps the Helvetica 8 that BaseFont.HELVETICA/WINANSI represented.
        footerFont = new SmjPdfFont("Helvetica", 8, Bold: false, Italic: false);
    }// onOpenDocument

    /// <summary>
    /// define el pie de pagina a colocar en las paginas - define footer to put in all pages.
    /// </summary>
    /// <param name="document">Document (Java receives the <c>PdfWriter</c> as well; it is iText-only).</param>
    public void OnEndPage(SmjPdfDocument document)
    {
        //	Java: PdfContentByte cb = writer.getDirectContent(); cb.saveState(); ... the content byte and the text
        //	matrices are iText-only; the same footer text is appended to the text document instead.
        var date = DateTime.Now;
        var dateText = date.ToString(CultureInfo.InvariantCulture);
        var textLeft = "Page " + pageNumber + " of ";
        var textRight = dateText + "            " + "Page " + pageNumber + " of ";
        //	Java: float textBase = document.bottom() - 20; float textSizeLeft = helv.getWidthPoint(textLeft, 8);
        //	float textSizeRigth = helv.getWidthPoint(textRight, 8); - page geometry and font metrics, omitted.
        //	cb.beginText(); cb.setFontAndSize(helv, 8);
        if ((pageNumber % 2) == 1)
        {
            //	cb.setTextMatrix(document.left(), textBase); cb.showText(textLeft + "            " + date);
            document.AddFooterLine(textLeft + "            " + dateText, footerFont);
        }
        else
        {
            //	float adjust = helv.getWidthPoint("", 8);
            //	cb.setTextMatrix(document.right() - textSizeRigth - adjust, textBase); cb.showText(textRight);
            document.AddFooterLine(textRight, footerFont);
        }

        //	cb.endText(); cb.addTemplate(total, ...); cb.restoreState(); - iText-only.
    }

    /// <summary>
    /// coloca la pagina total en el pie de pagina - put total number page in footer.
    /// </summary>
    /// <param name="document">Document (Java receives the <c>PdfWriter</c> as well; it is iText-only).</param>
    public void OnCloseDocument(SmjPdfDocument document)
    {
        //	Java: total.beginText(); total.setFontAndSize(helv, 8); total.setTextMatrix(0, 0);
        //	total.showText(String.valueOf(writer.getPageNumber())); total.endText();
        document.SetTotalPages(pageNumber);
    }// onCloseDocument

    /// <summary>
    /// Crea el archivo PDF a partir de un Byte[] - Create PDF File from a Byte[] (the port writes the text form).
    /// </summary>
    /// <param name="pdfDocument">Document (the Java parameter is the PDF byte array).</param>
    /// <param name="generalTitle">General title lines.</param>
    /// <returns>The generated file, or <see langword="null"/> when the existing file could not be deleted.</returns>
    public FileInfo? ToFile(SmjPdfDocument pdfDocument, string?[] generalTitle)
        => ToFile(pdfDocument, generalTitle, TextExportFormat.Html);

    /// <summary>
    /// Creates the report file in the requested text format.
    /// </summary>
    /// <param name="pdfDocument">Document.</param>
    /// <param name="generalTitle">General title lines.</param>
    /// <param name="format">Text format to write.</param>
    /// <returns>The generated file, or <see langword="null"/> when the existing file could not be deleted.</returns>
    public FileInfo? ToFile(SmjPdfDocument pdfDocument, string?[] generalTitle, TextExportFormat format)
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

        //	Java: new File(path + prefix + ".pdf").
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
            using var stream = new FileStream(file.FullName, FileMode.Create, FileAccess.Write);
            using var writer = new StreamWriter(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            pdfDocument.Write(writer, format);
            writer.Flush();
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
    /// Crea un salto de linea - Create a line break.
    /// </summary>
    /// <param name="paragraph">Paragraph.</param>
    /// <param name="number">Number of empty lines.</param>
    private static void AddEmptyLine(SmjPdfParagraph paragraph, int number)
    {
        for (var i = 0; i < number; i++)
        {
            paragraph.Add(new SmjPdfParagraph(" "));
        }
    }// addEmptyLine

    /// <summary>
    /// Regresa un string libre de datos nulos - returns a string without null.
    /// </summary>
    /// <param name="data">Value.</param>
    /// <returns>The value, or the empty string.</returns>
    private static string DataNull(string? data) => data ?? "";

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

        //	Goodwill BF: rounding is necessary (Java's setScale(2, RoundingMode.HALF_UP)).
        var rounded = Math.Round(value, 2, MidpointRounding.AwayFromZero);
        return rounded.ToString("#,##0.00", CultureInfo.InvariantCulture);
    }// formatValue

    /// <summary>
    /// The file extension of a text export format (Java always writes <c>.pdf</c>).
    /// </summary>
    /// <param name="format">Text format.</param>
    /// <returns>The extension, including the dot.</returns>
    private static string ExtensionFor(TextExportFormat format)
        => format switch
        {
            TextExportFormat.Tsv => ".tsv",
            TextExportFormat.Csv => ".csv",
            _ => ".html",
        };
}
