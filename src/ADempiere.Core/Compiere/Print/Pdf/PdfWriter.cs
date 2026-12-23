using System.Globalization;
using System.IO.Compression;
using System.Text;
using Compiere.Util;

namespace Compiere.Print.Pdf;

/// <summary>
/// In-house PDF 1.7 writer: serialises a set of recorded print pages into a valid PDF byte stream
/// (catalog, page tree, content streams, resources, cross-reference table and trailer).
/// </summary>
/// <remarks>
/// <para><b>Why this exists</b>: the Java tree renders through iText (<c>PdfWriter</c>/<c>PdfGraphics2D</c>) and AWT
/// printing. The port has neither, so the missing piece was a <i>byte serialiser</i> — the page layout itself is already
/// produced by <see cref="Layout.LayoutEngine"/> and drawn onto the ported
/// <see cref="Layout.PrintSurface"/> abstraction. <see cref="PdfPrintSurface"/> records those drawing calls and this class
/// turns them into PDF operators.</para>
/// <para><b>Documented scope</b>:</para>
/// <list type="bullet">
/// <item>PDF 1.7, one content stream per page, uncompressed cross-reference table (classic <c>xref</c>).</item>
/// <item>Text uses the PDF <b>standard-14</b> fonts (Helvetica, Times, Courier with bold/italic variants) with
/// <c>WinAnsiEncoding</c>. Custom/TrueType embedding and CJK are documented gaps (non-Latin-1 characters are written as
/// <c>?</c>, which is what WinAnsi cannot represent).</item>
/// <item>Images: JPEG is embedded directly as a <c>DCTDecode</c> XObject (no re-encoding); PNG is decoded in-house
/// (IHDR/IDAT, 8-bit, non-interlaced, RGB/RGBA/grey) and embedded as a Flate <c>DeviceRGB</c> image; GIF and other
/// formats are skipped with a logged note.</item>
/// <item>Colour model RGB, stroke width and dash patterns, filled/stroked rectangles, lines, ovals and round rectangles
/// (Bézier approximation), text, images, and the translate/scale transforms. Clip regions are honoured as a rectangular
/// clip when set.</item>
/// </list>
/// </remarks>
public static class PdfWriter
{
    /// <summary>PDF version written into the header.</summary>
    public const string Version = "1.7";

    /// <summary>
    /// Writes the recorded pages of <paramref name="pages"/> into <paramref name="output"/>.
    /// </summary>
    /// <param name="output">target stream (not disposed).</param>
    /// <param name="pages">the pages, in order.</param>
    public static void WriteTo(Stream output, IReadOnlyList<PdfPage> pages)
    {
        var writer = new PdfFileBuilder(output);
        writer.Build(pages);
    }

    /// <summary>
    /// Renders <paramref name="pages"/> to PDF bytes.
    /// </summary>
    /// <param name="pages">the pages, in order.</param>
    /// <returns>the PDF bytes.</returns>
    public static byte[] ToArray(IReadOnlyList<PdfPage> pages)
    {
        using var buffer = new MemoryStream();
        WriteTo(buffer, pages);
        return buffer.ToArray();
    }

    /// <summary>PDF object number allocator and byte emitter.</summary>
    private sealed class PdfFileBuilder(Stream output)
    {
        private readonly List<long> offsets = [];

        /// <summary>Writes the whole document.</summary>
        public void Build(IReadOnlyList<PdfPage> pages)
        {
            //	Header (the second line is the conventional binary marker)
            WriteRaw("%PDF-" + Version + "\n");
            WriteRaw("%\u00E2\u00E3\u00CF\u00D3\n");

            var objectCount = 1;   //	object 1 = catalog, 2 = page tree
            objectCount += 2;
            var fontObjectBase = 3;
            var fontNames = CollectFonts(pages);
            objectCount += fontNames.Count;
            var imageKeys = CollectImages(pages);
            var imageObjectBase = fontObjectBase + fontNames.Count;
            objectCount += imageKeys.Count;
            var pageObjectBase = imageObjectBase + imageKeys.Count;
            objectCount += pages.Count * 2;   //	page + content stream

            //	Reserve object slots (1-based; index 0 unused)
            var bodies = new string[objectCount + 1];

            //	Catalog
            bodies[1] = "<< /Type /Catalog /Pages 2 0 R >>";
            //	Page tree
            var kids = new StringBuilder();
            for (var i = 0; i < pages.Count; i++)
            {
                if (i > 0)
                {
                    kids.Append(' ');
                }

                kids.Append(pageObjectBase + i * 2).Append(" 0 R");
            }

            bodies[2] = "<< /Type /Pages /Kids [" + kids + "] /Count " + pages.Count + " >>";

            //	Fonts
            var fontNumbers = new Dictionary<string, int>(StringComparer.Ordinal);
            var fontIndex = 0;
            var fontResources = new StringBuilder();
            foreach (var fontName in fontNames)
            {
                var number = fontObjectBase + fontIndex;
                fontNumbers[fontName] = number;
                bodies[number] = FontObject(fontName);
                fontResources.Append(" /F").Append(number).Append(' ').Append(number).Append(" 0 R");
                fontIndex++;
            }

            //	Images
            var imageNumbers = new Dictionary<string, int>(StringComparer.Ordinal);
            var imageResources = new StringBuilder();
            var imageIndex = 0;
            foreach (var imageKey in imageKeys)
            {
                var number = imageObjectBase + imageIndex;
                imageNumbers[imageKey.Key] = number;
                bodies[number] = imageKey.Value;
                imageResources.Append(" /I").Append(number).Append(' ').Append(number).Append(" 0 R");
                imageIndex++;
            }

            //	Pages and their content streams
            for (var i = 0; i < pages.Count; i++)
            {
                var page = pages[i];
                var pageObject = pageObjectBase + i * 2;
                var contentObject = pageObject + 1;
                bodies[pageObject] = PageObject(page, contentObject, fontResources.ToString(), imageResources.ToString());
                bodies[contentObject] = ContentObject(page.Content, fontNumbers, imageNumbers);
            }

            //	Emit objects, remembering offsets
            for (var number = 1; number <= objectCount; number++)
            {
                offsets.Add(output.Position);
                WriteRaw(number + " 0 obj\n" + bodies[number] + "\nendobj\n");
            }

            //	Cross-reference table
            var xrefOffset = output.Position;
            var xref = new StringBuilder();
            xref.Append("xref\n0 ").Append(objectCount + 1).Append('\n');
            xref.Append("0000000000 65535 f \n");
            foreach (var offset in offsets)
            {
                xref.Append(offset.ToString("D10", CultureInfo.InvariantCulture)).Append(" 00000 n \n");
            }

            WriteRaw(xref.ToString());

            //	Trailer
            WriteRaw("trailer\n<< /Size " + (objectCount + 1) + " /Root 1 0 R >>\nstartxref\n"
                     + xrefOffset.ToString(CultureInfo.InvariantCulture) + "\n%%EOF\n");
        }

        /// <summary>Writes ASCII text to the output.</summary>
        private void WriteRaw(string text)
        {
            var bytes = Encoding.Latin1.GetBytes(text);
            output.Write(bytes, 0, bytes.Length);
        }

        /// <summary>The page object dictionary.</summary>
        private static string PageObject(PdfPage page, int contentObject, string fontResources, string imageResources)
        {
            var mediaBox = "0 0 " + Format(page.Width) + " " + Format(page.Height);
            var resources = "<< /Font <<" + fontResources + " >> /XObject <<" + imageResources
                            + " >> /ProcSet [/PDF /Text /ImageC /ImageB] >>";
            return "<< /Type /Page /Parent 2 0 R /MediaBox [" + mediaBox + "] /Resources " + resources
                   + " /Contents " + contentObject + " 0 R >>";
        }

        /// <summary>The content stream object (Flate-compressed).</summary>
        private static string ContentObject(StringBuilder content, IDictionary<string, int> fontNumbers,
            IDictionary<string, int> imageNumbers)
        {
            var bytes = Encoding.Latin1.GetBytes(content.ToString());
            using var compressed = new MemoryStream();
            using (var deflate = new ZLibStream(compressed, CompressionLevel.Optimal, leaveOpen: true))
            {
                deflate.Write(bytes, 0, bytes.Length);
            }

            var stream = compressed.ToArray();
            var result = new StringBuilder();
            result.Append("<< /Length ").Append(stream.Length).Append(" /Filter /FlateDecode >>\nstream\n");
            var header = Encoding.Latin1.GetBytes(result.ToString());
            var tail = Encoding.Latin1.GetBytes("\nendstream");
            var combined = new byte[header.Length + stream.Length + tail.Length];
            header.CopyTo(combined, 0);
            stream.CopyTo(combined, header.Length);
            tail.CopyTo(combined, header.Length + stream.Length);
            //	The builder writes strings; binary streams are returned through a base-58-safe wrapper below.
            return Latin1Safe(combined);
        }

        /// <summary>
        /// Encodes raw bytes so they can travel through the UTF-16 object table without corruption: every byte is kept
        /// as-is because the table is written back with Latin-1 (see <see cref="WriteRaw"/>).
        /// </summary>
        private static string Latin1Safe(byte[] bytes) => Encoding.Latin1.GetString(bytes);

        /// <summary>The standard-14 font dictionary for a resource name.</summary>
        private static string FontObject(string fontName)
        {
            var baseFont = fontName;
            return "<< /Type /Font /Subtype /Type1 /BaseFont /" + baseFont
                   + " /Encoding /WinAnsiEncoding >>";
        }

        /// <summary>Collects the fonts used by the pages, in first-use order.</summary>
        private static List<string> CollectFonts(IReadOnlyList<PdfPage> pages)
        {
            var fonts = new List<string>();
            foreach (var page in pages)
            {
                foreach (var font in page.Fonts)
                {
                    if (!fonts.Contains(font))
                    {
                        fonts.Add(font);
                    }
                }
            }

            if (fonts.Count == 0)
            {
                fonts.Add("Helvetica");
            }

            return fonts;
        }

        /// <summary>Collects the images used by the pages, in first-use order.</summary>
        private static List<KeyValuePair<string, string>> CollectImages(IReadOnlyList<PdfPage> pages)
        {
            var images = new List<KeyValuePair<string, string>>();
            foreach (var page in pages)
            {
                foreach (var image in page.Images)
                {
                    if (images.Exists(entry => entry.Key == image.Key))
                    {
                        continue;
                    }

                    images.Add(image);
                }
            }

            return images;
        }
    }

    /// <summary>Formats a coordinate for a PDF operator.</summary>
    /// <param name="value">the value.</param>
    /// <returns>invariant text with three decimals, trailing zeros trimmed.</returns>
    internal static string Format(float value)
    {
        var rounded = MathF.Round(value, 3);
        var text = rounded.ToString("0.###", CultureInfo.InvariantCulture);
        return text.Length == 0 || text == "-0" ? "0" : text;
    }
}
