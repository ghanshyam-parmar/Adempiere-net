using Compiere.Print.Layout;

namespace Adempiere.Pdf;

/// <summary>
/// Generic PDF generator over a rendered print page set (iText 5 / AWT) and facade over the iText 7 merger; the non-static
/// replacement for the deprecated <see cref="Document"/>.
/// Port of <c>org.adempiere.pdf.ITextDocument</c> (176 Java lines).
/// </summary>
/// <remarks>
/// <para><b>No PDF layer in the port (precise gap).</b> The Java class implements the konik harness
/// <c>FileExtractor</c>/<c>FileAppender</c> (ZUGFeRD invoice extract/append, delegated to
/// <c>io.konik.carriage.itext.ITextInvoiceExtractor</c>/<c>ITextInvoiceAppender</c>) and its private
/// <c>writePDF(Pageable, OutputStream)</c> writes an iText 5 document: page format of the first page, a
/// <c>com.itextpdf.text.Document</c> sized from it, <c>PdfWriter.getInstance(document, output)</c> with PDF version 1.7,
/// <c>document.open()</c>, then for every page (<c>document.newPage()</c> for page &gt; 0) a
/// <c>cb.createTemplate(width, height)</c> with <c>width</c>/<c>height</c> taken from the page format, a
/// <c>new PdfGraphics2D(contentByte, width, height)</c> onto which <c>pageable.getPrintable(page).print(g2d, pf, page)</c>
/// draws, <c>temp.setWidth/setHeight</c>, <c>g2d.dispose()</c>, <c>contentByte.addTemplate(temp, 0, 0)</c>, and finally
/// <c>document.close()</c>. This port has no iText (or other PDF) library and no AWT <c>Graphics2D</c>/<c>PageFormat</c>;
/// no PDF writer is invented here. The members that would write a PDF keep their Java signatures and report the gap with
/// <see cref="NotSupportedException"/> instead of silently writing nothing.</para>
/// <para><b>The ported counterpart pieces</b> (why <c>writePDF</c> is documented, not faked): <see cref="LayoutEngine"/> is
/// the port's <c>Pageable</c>/<c>Printable</c> substitute (<see cref="LayoutEngine.GetPageable(bool)"/> returns it,
/// <see cref="LayoutEngine.GetPaper"/> exposes the page size that <c>PageFormat</c> carried,
/// <see cref="LayoutEngine.GetNumberOfPages"/> the page count and <see cref="LayoutEngine.Print(PrintSurface, int)"/> the
/// <c>Printable.print(Graphics, PageFormat, int)</c> call), while <see cref="PrintSurface"/> is the no-op
/// <c>Graphics2D</c> substitute which records nothing by design. Running the loop against that surface would honour the
/// control flow but emit no bytes, so the pipeline is documented instead of faked.</para>
/// <para><b>What the port keeps from the Java body:</b></para>
/// <list type="bullet">
/// <item><see cref="Merge"/> keeps the Java delegation to the iText 7 wrapper
/// (<c>itext7.merge(result, origin, title)</c> → <see cref="IText7Document.Merge"/>, which reports the same gap).</item>
/// <item><see cref="IsValid(LayoutEngine)"/> and <see cref="IsLicensed()"/> return <see langword="true"/> exactly as Java
/// does (both ignore their input, as in Java).</item>
/// </list>
/// <para><b>Omitted members:</b></para>
/// <list type="bullet">
/// <item><c>writePDF(Pageable, OutputStream)</c>: the PDF pipeline above (its output is what
/// <see cref="GetPDFAsFile"/> and <see cref="GetPDFAsArray"/> would have produced).</item>
/// <item><c>extract(InputStream)</c>, <c>extractToStream(InputStream)</c>, <c>append(AppendParameter)</c> and
/// <c>getPriority()</c>: pure delegations to the konik harness objects
/// (<c>ITextInvoiceExtractor</c>/<c>ITextInvoiceAppender</c>), which are third-party interfaces of the invoice-appender
/// library and not part of the Adempiere port. <c>append</c> only logs the <c>zugferdVersion</c>/<c>zugferdConformanceLevel</c>
/// and delegates; <c>getPriority</c> only returns <c>invoiceAppender.getPriority()</c>.</item>
/// <item>The static <c>CLogger log</c>: its only Java readers are the two logging calls inside the omitted
/// <c>writePDF</c>/<c>append</c>.</item>
/// <item>The commented-out <c>getViewer()</c> (<c>PDFViewerBean</c>): not ported and commented out in Java too.</item>
/// </list>
/// <para><b>Documented deviation:</b> Java's <see cref="GetPDFAsFile"/> and <see cref="GetPDFAsArray"/> catch every
/// exception, print the stack trace and return the file object / <see langword="null"/>. The port throws
/// <see cref="NotSupportedException"/> instead, so callers cannot mistake a missing render layer for an empty document.</para>
/// </remarks>
public class ITextDocument
{
    /// <summary>The gap message of the PDF-producing members.</summary>
    private const string NoPdfWriter =
        "org.adempiere.pdf.ITextDocument needs iText/AWT (PdfWriter/PdfTemplate/PdfGraphics2D + java.awt.print.PageFormat), "
        + "which this port does not have; no PDF is produced.";

    /// <summary>The iText 7 delegate (Java static <c>itext7</c>).</summary>
    private static readonly IText7Document itext7 = new();

    /// <summary>
    /// Merges an existing PDF stream into a new PDF/A-3B document (Java <c>merge(OutputStream, InputStream, String)</c>:
    /// <c>itext7.merge(result, origin, title)</c>).
    /// </summary>
    /// <param name="result">Target stream.</param>
    /// <param name="origin">Source PDF stream.</param>
    /// <param name="title">Document title, or <see langword="null"/> for the default title.</param>
    /// <exception cref="NotSupportedException">Always: the delegate reports the missing PDF layer.</exception>
    public void Merge(Stream result, Stream origin, string? title) => itext7.Merge(result, origin, title);

    /// <summary>
    /// Writes the print pages into a PDF file (Java <c>getPDFAsFile(String, Pageable)</c>).
    /// </summary>
    /// <param name="filename">Target file name.</param>
    /// <param name="pageable">Rendered pages; the port's <see cref="LayoutEngine"/> is its <c>Pageable</c> substitute.
    /// </param>
    /// <returns>Never returns: the PDF layer is absent.</returns>
    /// <remarks>
    /// Java: <c>new File(filename)</c>, <c>writePDF(pageable, new FileOutputStream(result))</c>, print the stack trace on
    /// any exception and return the file object regardless. The port produces no file at all, so it throws before creating
    /// one.
    /// </remarks>
    /// <exception cref="NotSupportedException">Always: the port has no PDF writer.</exception>
    public FileInfo? GetPDFAsFile(string filename, LayoutEngine pageable)
        => Document.GetPDFAsFile(filename, pageable);

    /// <summary>
    /// Renders the print pages into PDF bytes (Java <c>getPDFAsArray(Pageable)</c>).
    /// </summary>
    /// <param name="pageable">Rendered pages; the port's <see cref="LayoutEngine"/> is its <c>Pageable</c> substitute.
    /// </param>
    /// <returns>Never returns: the PDF layer is absent.</returns>
    /// <remarks>
    /// Java: <c>new ByteArrayOutputStream(10240)</c>, <c>writePDF(pageable, output)</c>, return the bytes, or print the
    /// stack trace and return <see langword="null"/> on failure.
    /// </remarks>
    /// <exception cref="NotSupportedException">Always: the port has no PDF writer.</exception>
    public byte[]? GetPDFAsArray(LayoutEngine pageable)
        => Document.GetPDFAsArray(pageable);

    /// <summary>
    /// Determines whether the layout is valid (Java <c>isValid(Pageable)</c>).
    /// </summary>
    /// <param name="layout">Layout; unused in Java as well (the Java body returns <c>true</c> without reading it).</param>
    /// <returns><see langword="true"/>.</returns>
    public bool IsValid(LayoutEngine layout) => true;

    /// <summary>
    /// Determines whether the document generator is licensed (Java <c>isLicensed()</c>).
    /// </summary>
    /// <returns><see langword="true"/>, the Java value.</returns>
    public bool IsLicensed() => true;
}
