namespace Adempiere.Pdf;

/// <summary>
/// PDF/A-3B wrapper used to merge existing PDFs and to attach (invoice) files to them with iText 7.
/// Port of <c>org.adempiere.pdf.IText7Document</c> (224 Java lines).
/// </summary>
/// <remarks>
/// <para><b>No PDF layer in the port (precise gap).</b> The Java class wraps iText 7: <c>PdfReader</c>/<c>PdfWriter</c>/
/// <c>PdfDocument</c>/<c>PdfADocument</c>/<c>PdfMerger</c>, an <c>PdfOutputIntent</c> built from the bundled
/// <c>images/sRGBColorSpaceProfile.icm</c> ICC profile, <c>PdfViewerPreferences</c>/<c>PdfDocumentInfo</c> metadata,
/// <c>PdfFileSpec.createEmbeddedFileSpec</c> plus <c>addAssociatedFile</c> for the attachment, and the konik harness
/// (<c>io.konik.harness.FileAppender</c>/<c>AppendParameter</c>) for the ZUGFeRD invoice case. None of that exists in this
/// port (no iText, no PDF writer, no konik), and no PDF writer is invented here. The members that would write a PDF keep
/// their Java signatures and report the gap with <see cref="NotSupportedException"/> instead of silently writing nothing.
/// </para>
/// <para><b>What the port keeps from the Java body:</b></para>
/// <list type="bullet">
/// <item><see cref="DefaultTitle"/>/<see cref="IccUrl"/> keep the Java constants (<c>DEFAULT_TITLE = "PDF/A-3 by
/// klst.com"</c> and the ICC class-resource path <c>images/sRGBColorSpaceProfile.icm</c>); the ICC stream itself came from
/// <c>org.compiere.Adempiere.class.getResource(...)</c>, which is not ported.</item>
/// <item><see cref="DebugMode"/> plus <see cref="SetDebugMode"/> port the Java <c>debugMode</c> field and setter (Java's
/// only reader, <c>WriterProperties.useDebugMode()</c>, is part of the gap; the port exposes the flag as a property so the
/// value stays observable).</item>
/// <item><see cref="GetPriority"/> returns <c>0</c>, the Java value (the <c>FileAppender</c> contract member).</item>
/// <item><see cref="Merge"/> keeps the Java title defaulting (<c>title == null ? DEFAULT_TITLE : title</c>) in its gap
/// report.</item>
/// <item><see cref="MergePdf"/> keeps the Java signature and the "merge every page of every file" contract description.</item>
/// </list>
/// <para><b>Omitted members (all of them are iText 7 / konik bodies; the portable data facts are recorded here):</b></para>
/// <list type="bullet">
/// <item><c>merge7(OutputStream, InputStream, String)</c>: <c>WriterProperties</c> (+debug mode), the
/// <c>PdfOutputIntent("Custom", "", "http://www.color.org", "sRGB IEC61966-2.1", ICC stream)</c>, the
/// <c>PdfADocument(writer, PdfAConformanceLevel.PDF_A_3B, intent)</c>, <c>setTagged()</c>, the catalogue language from
/// <c>Language.getLoginLanguage().getLocale()</c> (the login language locale - portable data, but only the PDF catalogue
/// consumes it), <c>PdfViewerPreferences().setDisplayDocTitle(true)</c>, the document-info title, and the
/// <c>PdfMerger.merge(origin, 1, origin.getNumberOfPages())</c> copy of every page.</item>
/// <item><c>appendInvoiceIntern(…)</c> (both overloads): read the attachment bytes, merge into the PDF/A-3B document and add
/// the <c>PdfFileSpec</c> associated file with the description, file name, MIME type, a <c>ModDate</c> parameter and the
/// <c>AFRelationship</c> key.</item>
/// <item><c>convertToByteArray(InputStream)</c>: a 65,536-byte-chunk copy into a <c>ByteArrayOutputStream</c> that closes
/// the input and raises <c>InvoiceAppendError("Was not possible to read Invoice Content stream")</c> on
/// <c>IOException</c>. It is portable in isolation but its only caller is the omitted <c>appendInvoiceIntern</c>, and no
/// caller remains to use a byte copy of an attachment.</item>
/// <item><c>appendXml(AppendParameter, String, String, PdfName, PdfName)</c>: the ZUGFeRD XML attachment. Note the Java body
/// ignores its own <c>mimeType</c>/<c>aFRelationship</c> arguments and hard-codes <c>PdfName.ApplicationXml</c>
/// ("application/xml") and <c>new PdfName("Data")</c>.</item>
/// <item><c>append(AppendParameter)</c>: the generic attachment; it uses <c>appendable.zugferdVersion()</c> as the file
/// <i>description</i> and <c>appendable.zugferdConformanceLevel()</c> as the <i>file name</i>, and passes no MIME type and no
/// AF relationship (the same quirk as Java). It also raises <c>InvoiceAppendError("PDF IO Error")</c> on
/// <c>IOException</c>.</item>
/// <item><c>FileAppender</c>/<c>FileExtractor</c>/<c>AppendParameter</c>/<c>InvoiceAppendError</c> (the konik harness types):
/// third-party interfaces of the invoice-appender library, not part of the Adempiere port.</item>
/// </list>
/// <para><b>Documented deviation:</b> Java's <see cref="Merge"/> wraps its body in <c>catch (Exception e) {
/// e.printStackTrace(); }</c>, so a failed merge is silent. The port lets <see cref="NotSupportedException"/> escape so that
/// the missing layer is visible to the caller instead of leaving a half-written or missing file unnoticed.</para>
/// </remarks>
public class IText7Document
{
    /// <summary>Class-resource path of the sRGB ICC profile (Java <c>ICC_URL</c>).</summary>
    public const string IccUrl = "images/sRGBColorSpaceProfile.icm";

    /// <summary>Title used when the caller passes none (Java <c>DEFAULT_TITLE</c>).</summary>
    public const string DefaultTitle = "PDF/A-3 by klst.com";

    /// <summary>The gap message of the PDF-producing members.</summary>
    private const string NoPdfWriter =
        "org.adempiere.pdf.IText7Document needs iText 7 (PdfReader/PdfADocument/PdfMerger/PdfFileSpec), which this port "
        + "does not have; no PDF is produced.";

    /// <summary>
    /// Whether the iText writer would run in debug mode (Java's <c>debugMode</c> field, set by
    /// <see cref="SetDebugMode"/>; its only Java reader is the absent <c>WriterProperties.useDebugMode()</c>).
    /// </summary>
    public bool DebugMode { get; private set; }

    /// <summary>
    /// Sets the writer-properties debug mode (Java <c>setDebugMode(boolean)</c>).
    /// </summary>
    /// <param name="debugMode">Debug mode.</param>
    public void SetDebugMode(bool debugMode) => DebugMode = debugMode;

    /// <summary>
    /// Merges a list of PDF files into one file (Java static <c>mergePdf(List&lt;File&gt;, File)</c>, used by the web
    /// application environment).
    /// </summary>
    /// <param name="pdfList">Source PDF files; Java merges every page (<c>fromPage = 1</c> to
    /// <c>pdforigin.getNumberOfPages()</c>) of each.</param>
    /// <param name="outFile">Target PDF file.</param>
    /// <remarks>
    /// Java: <c>new PdfWriter(outFile)</c> + <c>new PdfDocument(writer)</c> + <c>new PdfMerger(pdftarget)</c>, then for each
    /// file a <c>PdfReader</c>/<c>PdfDocument</c> and <c>merger.merge(pdforigin, 1, pdforigin.getNumberOfPages())</c>,
    /// finally <c>pdftarget.close()</c>; it declares (and rethrows) <c>IOException</c>/<c>FileNotFoundException</c>. The
    /// port has no PDF reader or merger, so the signature is kept and the gap reported.
    /// </remarks>
    /// <exception cref="NotSupportedException">Always: no PDF layer in the port.</exception>
    public static void MergePdf(IReadOnlyList<FileInfo> pdfList, FileInfo outFile)
        => throw new NotSupportedException(NoPdfWriter + " (mergePdf: " + pdfList.Count + " file(s) -> "
                                           + outFile.FullName + ")");

    /// <summary>
    /// Merges an existing PDF stream into a new PDF/A-3B document (Java <c>merge(OutputStream, InputStream, String)</c>).
    /// </summary>
    /// <param name="result">Target stream.</param>
    /// <param name="origin">Source PDF stream.</param>
    /// <param name="title">Document title; <see langword="null"/> selects <see cref="DefaultTitle"/>, as in Java.</param>
    /// <remarks>
    /// Java: <c>PdfADocument pdf = merge7(result, origin, title == null ? DEFAULT_TITLE : title); pdf.close();</c> inside a
    /// <c>try</c> whose <c>catch (Exception)</c> only prints the stack trace. <see cref="DefaultTitle"/> and the title
    /// defaulting are kept; the merge itself is the gap (see the class remarks).
    /// </remarks>
    /// <exception cref="NotSupportedException">Always: no PDF layer in the port.</exception>
    public void Merge(Stream result, Stream origin, string? title)
    {
        var documentTitle = title ?? DefaultTitle;
        throw new NotSupportedException(NoPdfWriter + " (merge: title '" + documentTitle + "')");
    }

    /// <summary>
    /// The priority of this appender (Java <c>getPriority()</c>, the <c>FileAppender</c> contract member).
    /// </summary>
    /// <returns><c>0</c>, the Java value.</returns>
    public int GetPriority() => 0;
}
