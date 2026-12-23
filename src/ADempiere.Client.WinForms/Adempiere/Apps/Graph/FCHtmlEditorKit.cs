using Compiere.Util;

namespace Adempiere.Apps.Graph;

/// <summary>
/// HTML editor kit of the performance-analysis pages: in Java it extends <c>HTMLEditorKit</c> and installs a view factory
/// so that <c>&lt;img src="res:…"&gt;</c> references are resolved through the class loader instead of the HTML document
/// base. Port of <c>org.adempiere.apps.graph.FCHtmlEditorKit</c> (98 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Absent dependency — <c>javax.swing.text.html</c>.</b> Java's <c>FCHtmlEditorKit</c> is a subclass of
/// <c>HTMLEditorKit</c> whose only behaviour is <c>getViewFactory()</c>: it wraps Swing's default factory in a
/// <c>FCHtmlFactory</c> which, for an <c>ImageView</c> element whose <c>src</c> starts with <c>"res:"</c>, returns a
/// <c>NewImageView</c> that loads the image with
/// <c>getClass().getClassLoader().getResource(src.substring(4))</c>. The port has no Swing text hierarchy
/// (<c>Element</c>, <c>View</c>, <c>ViewFactory</c>, <c>ImageView</c>, <c>HTML.Attribute</c>, <c>Document</c>) and — as
/// declared on the ported <c>CTextPane</c> — <b>no HTML renderer at all</b>: the Windows client's text pane is a
/// <see cref="RichTextBox"/> that displays the raw text of the HTML. There is therefore no view factory to install and no
/// <c>ImageView</c> to replace.</para>
/// <para><b>What is ported.</b> Only the portable half is kept: the <c>"res:"</c> test and the
/// resource-name → <see cref="Image"/> lookup, i.e. the <c>NewImageView.getImage()</c> behaviour that gave the kit its
/// purpose. <see cref="IsResourceSource(string?)"/> is Java's <c>"res:".equals(src.substring(0, 4))</c> guard and
/// <see cref="GetImage(string?)"/> is the class-loader image load (embedded assembly resource first, then a file below the
/// application directory, which is the closest counterpart of the Java class path).</para>
/// <para><b>Omitted members (each needs a type that does not exist in .NET):</b></para>
/// <list type="bullet">
/// <item><description><c>getViewFactory()</c> and the static <c>defaultFactory</c> field (Java lines 21-26, 97) — the
/// return type is <c>javax.swing.text.ViewFactory</c>.</description></item>
/// <item><description>the nested <c>FCHtmlFactory</c> with its <c>oldFactory</c> and <c>create(Element)</c> (Java lines
/// 28-43, 95) — it implements <c>ViewFactory</c> and builds <c>View</c>s.</description></item>
/// <item><description>the nested <c>NewImageView</c> (Java lines 44-93) — it extends <c>ImageView</c>, holds an
/// <c>Element</c> and the static <c>smileImage</c>, and overrides <c>getImage()</c>/<c>getImageURL()</c>. Its image lookup
/// is what <see cref="GetImage(string?)"/> reproduces; the view/measurement/painting half has no counterpart.</description></item>
/// </list>
/// <para><b>Documented substitutions:</b> <c>ImageIcon</c>/<c>java.awt.Image</c> → <see cref="Image"/> (exactly one
/// <see cref="Image"/> type exists in .NET, so Java's forced synchronous load through <c>new ImageIcon().setImage(…)</c> is
/// unnecessary); <c>Toolkit.getDefaultToolkit().getImage(url)</c> → <c>Image.FromStream</c> over the resource stream;
/// <c>src.substring(4)</c> → the <see cref="RES_PREFIX"/> length slice; a class-loader URL → an assembly manifest resource
/// name (path separators become dots), or a file below <see cref="AppContext.BaseDirectory"/>.
/// <c>serialVersionUID</c> → <see cref="SerialVersionUid"/>.</para>
/// <para><b>Stream lifetime.</b> <see cref="Image.FromStream(Stream)"/> requires the source stream to stay open for the
/// lifetime of the image; the class-loader counterpart has no such rule, so <see cref="GetImage(string?)"/> copies the
/// decoded image into a new <see cref="Bitmap"/> and closes the stream — the same pixels with no dangling dependency.</para>
/// <para><b>Assets gap.</b> The Java client ships the page images under <c>org/compiere/images</c> (for example
/// <c>logo_ad.png</c>, referenced by <c>HtmlDashboard</c>). This port ships no such image files — the Windows client is
/// icon-font based (see <c>AIcon</c>) and carries only the application logo as an embedded <c>logo.ico</c> — so
/// <see cref="GetImage(string?)"/> resolves nothing for those names and returns <see langword="null"/>. The behaviour is
/// reported, not invented.</para>
/// <para><b>No Java member of the portable half is omitted.</b> <c>serialVersionUID</c> is the only constant in the Java
/// source.</para>
/// </remarks>
public class FCHtmlEditorKit
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = -3371176452691681668L;

    /// <summary>Prefix that marks a source as a class-path resource (Java's <c>"res:"</c> literal).</summary>
    public const string RES_PREFIX = "res:";

    /// <summary>Logger used to report image loads that resolve to nothing (added by the port).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(FCHtmlEditorKit));

    /// <summary>Creates the kit (Java's implicit constructor).</summary>
    /// <remarks>The ported client never registers a kit — the ported <c>CTextPane</c> has no HTML renderer (see the type
    /// remarks) — so this constructor exists for surface parity only.</remarks>
    public FCHtmlEditorKit()
    {
    }

    /// <summary>
    /// Whether an image source is a class-path resource, i.e. starts with <see cref="RES_PREFIX"/>
    /// (Java <c>"res:".equals(src.substring(0, 4))</c>).
    /// </summary>
    /// <param name="src">The image source, for example <c>res:org/compiere/images/logo_ad.png</c>.</param>
    /// <returns><see langword="true"/> when the source starts with the prefix.</returns>
    /// <remarks>Java's <c>substring(0, 4)</c> throws for a source shorter than four characters; the port's guard returns
    /// <see langword="false"/> instead, which is the only observable deviation and only for a malformed source.</remarks>
    public bool IsResourceSource(string? src)
        => src is not null
           && src.Length >= RES_PREFIX.Length
           && src.StartsWith(RES_PREFIX, StringComparison.Ordinal);

    /// <summary>
    /// Loads the image of a <c>"res:"</c> source (the portable half of Java's nested
    /// <c>NewImageView.getImage()</c>).
    /// </summary>
    /// <param name="src">The image source, for example <c>res:org/compiere/images/logo_ad.png</c>.</param>
    /// <returns>The image, or <see langword="null"/> when the source is not a resource or the resource does not exist
    /// (Java returns <see langword="null"/> only for the latter; see the type remarks for the asset gap).</returns>
    public Image? GetImage(string? src)
    {
        if (!IsResourceSource(src))
        {
            return null;
        }

        //	Java: URL url = getClass().getClassLoader().getResource(src.substring(4)); if (url == null) return null;
        var resource = src![RES_PREFIX.Length..];
        if (resource.Length == 0)
        {
            return null;
        }

        //	Class-loader resource: an embedded assembly resource whose name is derived from the '/' separated path.
        var assembly = typeof(FCHtmlEditorKit).Assembly;
        var stream = assembly.GetManifestResourceStream(resource.Replace('/', '.'))
                     ?? assembly.GetManifestResourceStream(resource);
        if (stream is not null)
        {
            using (stream)
            {
                var image = TryDecode(stream);
                if (image is not null)
                {
                    return image;
                }
            }
        }

        //	Fallback that corresponds to a class-path directory: a file below the application directory.
        var file = Path.Combine(AppContext.BaseDirectory, resource.Replace('/', Path.DirectorySeparatorChar));
        if (File.Exists(file))
        {
            using var fileStream = File.OpenRead(file);
            var image = TryDecode(fileStream);
            if (image is not null)
            {
                return image;
            }
        }

        Log.Fine("Resource not found: " + resource);
        return null;
    }

    /// <summary>Decodes an image and detaches it from its stream (see the stream-lifetime remark).</summary>
    /// <param name="stream">The stream with the image bytes.</param>
    /// <returns>The decoded copy, or <see langword="null"/> when the bytes are not a supported image.</returns>
    private Image? TryDecode(Stream stream)
    {
        try
        {
            using var image = Image.FromStream(stream);
            return new Bitmap(image);
        }
        catch (ArgumentException exception)
        {
            Log.Warning("Resource is not a supported image: " + exception.Message);
            return null;
        }
    }
}
