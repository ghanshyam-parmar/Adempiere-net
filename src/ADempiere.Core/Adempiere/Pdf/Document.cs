using Compiere.Model;
using Compiere.Print.Layout;
using Compiere.Print.Pdf;

namespace Adempiere.Pdf;

/// <summary>
/// Generates a PDF document from a rendered print page set, as a static helper container.
/// Port of the deprecated <c>org.adempiere.pdf.Document</c> (130 Java lines); Java points callers at
/// <see cref="ITextDocument"/>.
/// </summary>
/// <remarks>
/// <para><b>PDF layer</b>: Java wrote the pages with iText 5 (<c>PdfWriter</c>/<c>PdfTemplate</c>/<c>PdfGraphics2D</c>
/// inside a <c>writePDF(Pageable, OutputStream)</c>). The port does the same job with its own writer: the pages of the
/// <see cref="LayoutEngine"/> (the ported <c>Pageable</c>) are drawn onto the ported <see cref="PrintSurface"/>
/// abstraction and serialised by <see cref="PdfRender"/>/<see cref="PdfWriter"/>. Page size, page count and content come
/// from the layout exactly as in Java.</para>
/// <para><b>Documented deviations</b>:</para>
/// <list type="bullet">
/// <item><c>FontFactory.registerDirectories()</c> (the Java static initializer) has no counterpart: the writer uses the
/// PDF standard-14 fonts instead of an iText font registry, so the <c>PDF_FONT_DIR</c> value is validated by
/// <see cref="GetPDFFontDirectory"/> but no custom font is embedded (TrueType embedding is a documented gap).</item>
/// <item>Java catches every exception, prints the stack trace and returns the file object / <see langword="null"/>. The
/// port lets an I/O failure propagate, so a caller cannot mistake a broken write for a successful one.</item>
/// <item>The commented-out <c>getViewer()</c> (<c>PDFViewerBean</c>) stays omitted, as in Java.</item>
/// </list>
/// </remarks>
public static class Document
{
    /// <summary>System configuration key of the additional PDF font directory (Java <c>PDF_FONT_DIR</c>).</summary>
    private const string PDF_FONT_DIR = "PDF_FONT_DIR";

    /// <summary>
    /// Resolves the additional font directory configured in the <c>PDF_FONT_DIR</c> system configuration value.
    /// </summary>
    /// <remarks>
    /// Behaviour-verbatim port of the <c>PDF_FONT_DIR</c> block of the Java <c>writePDF</c>: a <see langword="null"/> or
    /// blank value is rejected, the value is trimmed, and it is only accepted when it names an existing directory (Java
    /// checks <c>exists()</c> and <c>isDirectory()</c>; <see cref="Directory.Exists(string?)"/> is true only for
    /// directories, so both checks collapse into it). The Java code then registered the directory with
    /// <c>DefaultFontMapper.insertDirectory</c>; the port's writer has no font registry, so the validated directory is
    /// returned for a caller that wants to embed fonts itself.
    /// </remarks>
    /// <returns>The trimmed, existing directory path, or <see langword="null"/> when nothing usable is configured.
    /// </returns>
    public static string? GetPDFFontDirectory()
    {
        var pdfFontDir = MSysConfig.GetValue(PDF_FONT_DIR, "");
        if (string.IsNullOrEmpty(pdfFontDir))
        {
            return null;
        }

        pdfFontDir = pdfFontDir.Trim();
        return Directory.Exists(pdfFontDir) ? pdfFontDir : null;
    }

    /// <summary>
    /// Writes the print pages into a PDF file (Java <c>getPDFAsFile(String, Pageable)</c>).
    /// </summary>
    /// <param name="filename">Target file name.</param>
    /// <param name="pageable">Rendered pages; the port's <see cref="LayoutEngine"/> is its <c>Pageable</c> substitute.
    /// </param>
    /// <returns>The written file.</returns>
    /// <remarks>Java created the file, wrote the PDF and returned the file object; the port writes the same bytes through
    /// <see cref="PdfRender.WriteTo"/>.</remarks>
    public static FileInfo? GetPDFAsFile(string filename, LayoutEngine pageable)
    {
        var result = new FileInfo(filename);
        using (var stream = new FileStream(result.FullName, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            PdfRender.WriteTo(pageable, stream);
        }

        return result;
    }

    /// <summary>
    /// Renders the print pages into PDF bytes (Java <c>getPDFAsArray(Pageable)</c>).
    /// </summary>
    /// <param name="pageable">Rendered pages; the port's <see cref="LayoutEngine"/> is its <c>Pageable</c> substitute.
    /// </param>
    /// <returns>The PDF bytes.</returns>
    /// <remarks>Java wrote into a <c>ByteArrayOutputStream(10240)</c>; the port renders the same pages through
    /// <see cref="PdfRender.ToArray"/>.</remarks>
    public static byte[]? GetPDFAsArray(LayoutEngine pageable) => PdfRender.ToArray(pageable);

    /// <summary>
    /// Determines whether the document is valid (Java <c>isValid(Pageable)</c>).
    /// </summary>
    /// <param name="layout">Layout; unused in Java as well (the Java body returns <c>true</c> without reading it).</param>
    /// <returns><see langword="true"/>.</returns>
    public static bool IsValid(LayoutEngine layout) => true;

    /// <summary>
    /// Determines whether the document generator is licensed (Java <c>isLicensed()</c>).
    /// </summary>
    /// <returns><see langword="true"/>, the Java value.</returns>
    public static bool IsLicensed() => true;
}
