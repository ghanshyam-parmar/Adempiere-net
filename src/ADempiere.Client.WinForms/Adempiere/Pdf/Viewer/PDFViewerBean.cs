using Compiere.Swing;
using Compiere.Util;

namespace Adempiere.Pdf.Viewer;

/// <summary>
/// PDF viewer panel. Port of <c>org.adempiere.pdf.viewer.PDFViewerBean</c>, which is a thin wrapper around the icepdf
/// rendering bean.
/// </summary>
/// <remarks>
/// <para><b>Absent library — documented gap, not a fake viewer.</b> The Java class embeds the third-party icepdf viewer
/// (<c>org.icepdf.ri.common.SwingController</c>, <c>SwingViewBuilder</c>, <c>org.icepdf.ri.util.PropertiesManager</c>). No
/// .NET equivalent ships with this port and none is bundled, so the panel has no rendering surface. Per the port's
/// absent-library policy (the one applied to Groovy/BeanShell, JFreeChart and POI) the whole public API is ported and the
/// gap is recorded here instead of being simulated:</para>
/// <list type="bullet">
/// <item>The constructor keeps the Java structure of a viewer panel inside a scroll pane, but the panel stays empty: there
/// is no document view to build. The first construction logs the gap once through <see cref="CLogger"/>.</item>
/// <item><see cref="LoadPDF"/> consumes the stream and retains the bytes (see <see cref="GetDocumentData"/>) instead of
/// handing them to <c>SwingController.openDocument</c>, which does not exist here. Nothing is rendered.</item>
/// <item><see cref="ClearDocument"/> drops the retained bytes where Java called <c>SwingController.closeDocument</c>.</item>
/// <item><c>finalize()</c> → the finalizer below, which calls <see cref="ClearDocument"/> as Java did.</item>
/// </list>
/// <para><b>Other documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>javax.swing.JPanel</c> → the ported <see cref="CPanel"/>; <c>javax.swing.JScrollPane</c> →
/// <see cref="CScrollPane"/>.</item>
/// <item><c>java.io.InputStream</c> → <see cref="Stream"/>; the bytes are copied with
/// <see cref="Stream.CopyTo(Stream)"/> into a <see cref="MemoryStream"/> (Java let icepdf read the stream directly).</item>
/// <item><c>java.util.Properties</c>/<c>ResourceBundle</c>/<c>PropertiesManager</c> and its
/// <c>PROPERTY_SHOW_TOOLBAR_FIT</c>/<c>PROPERTY_SHOW_TOOLBAR_ANNOTATION</c> switches are part of the icepdf configuration and
/// have no counterpart; they are omitted together with the library.</item>
/// <item><c>@Deprecated</c> → <see cref="ObsoleteAttribute"/> on <see cref="SetScale"/>; its empty Java body is preserved
/// (the parameter is accepted and ignored, because the zoom belongs to the absent viewer).</item>
/// <item><see cref="GetDocumentData"/> and <see cref="IsDocumentOpen"/> are port-only accessors: Java kept that state inside
/// icepdf's controller, and without the controller the port has to expose the small amount of state the API still owns.</item>
/// </list>
/// </remarks>
public class PDFViewerBean : CPanel
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = -365936659584244L;

    /// <summary>Logger (Java has a commented-out <c>CLogger</c> here).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(PDFViewerBean));

    /// <summary>Whether the absent-viewer gap was already reported.</summary>
    private static bool s_gapReported;

    /// <summary>The viewer component panel (Java <c>viewerComponentPanel</c>); empty because no viewer ships.</summary>
    private readonly CPanel viewerComponentPanel;

    /// <summary>The scroll pane around the viewer panel (Java <c>pdfPane</c>).</summary>
    private readonly CScrollPane pdfPane;

    /// <summary>The bytes of the last loaded document (Java kept them inside the icepdf controller).</summary>
    private byte[]? m_documentData;

    /// <summary>Whether a document was loaded (Java <c>SwingController.getDocument() != null</c>).</summary>
    private bool m_documentOpen;

    /// <summary>
    /// Creates the viewer panel (Java <c>PDFViewerBean()</c>): the Java code disables the icepdf fit/annotation toolbar, marks
    /// the component as embedded and adds the built viewer panel inside a scroll pane. The port keeps the panel/scroll-pane
    /// structure, reports the missing rendering library and leaves the panel empty.
    /// </summary>
    public PDFViewerBean()
    {
        viewerComponentPanel = new CPanel();
        pdfPane = new CScrollPane(viewerComponentPanel);
        pdfPane.Dock = DockStyle.Fill;
        Controls.Add(pdfPane);

        if (!s_gapReported)
        {
            s_gapReported = true;
            log.Warning("PDFViewerBean: no PDF rendering library is available in this port (icepdf is not shipped); "
                        + "the viewer panel exposes its API without rendering the document.");
        }
    }

    /// <summary>Finaliser: releases the document, as Java's <c>finalize()</c> did (Java <c>finalize</c>).</summary>
    ~PDFViewerBean()
    {
        ClearDocument();
    }

    /// <summary>Clears the current document (Java <c>clearDocument</c>).</summary>
    public void ClearDocument()
    {
        m_documentData = null;
        m_documentOpen = false;
    }

    /// <summary>
    /// Accepted for compatibility and ignored (Java <c>setScale</c>, deprecated with an empty body).
    /// </summary>
    /// <param name="percent">the zoom percentage (unused, exactly as in Java).</param>
    [Obsolete("Kept for compatibility with the Java API; the zoom belongs to the absent PDF viewer.")]
    public void SetScale(int percent)
    {
    }

    /// <summary>
    /// Loads a PDF document from a stream (Java <c>loadPDF</c>). The stream is fully read and retained; nothing is rendered
    /// because the port ships no PDF viewer.
    /// </summary>
    /// <param name="inputStream">the stream containing a valid PDF document.</param>
    /// <remarks>
    /// Java called <c>controller.openDocument(inputStream, "", null)</c> with an empty description and no path/URL (the
    /// third argument only feeds the "save a copy" default file name, which the port has no dialog for).
    /// </remarks>
    public void LoadPDF(Stream inputStream)
    {
        ArgumentNullException.ThrowIfNull(inputStream);
        using var buffer = new MemoryStream();
        inputStream.CopyTo(buffer);
        m_documentData = buffer.ToArray();
        m_documentOpen = true;
    }

    /// <summary>The bytes of the last loaded document, or <see langword="null"/> (port-only accessor).</summary>
    /// <returns>the retained PDF bytes.</returns>
    public byte[]? GetDocumentData() => m_documentData;

    /// <summary>Whether a document is currently loaded (port-only accessor).</summary>
    /// <returns>the flag.</returns>
    public bool IsDocumentOpen() => m_documentOpen;
}
