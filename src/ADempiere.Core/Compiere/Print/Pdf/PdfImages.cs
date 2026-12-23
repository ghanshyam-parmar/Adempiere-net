using System.Globalization;
using System.IO.Compression;
using System.Text;
using Compiere.Print.Layout;

namespace Compiere.Print.Pdf;

/// <summary>
/// Image embedding for the in-house PDF writer: JPEG is passed through untouched (<c>DCTDecode</c>) and PNG is decoded
/// in-house and embedded as a Flate-compressed <c>DeviceRGB</c> image.
/// </summary>
/// <remarks>
/// <para><b>Documented scope</b>: JPEG (any colour transform, as the decoder handles it) and 8-bit non-interlaced PNG with
/// colour type 0 (grey), 2 (RGB) and 6 (RGBA, alpha composited over white). Interlaced PNG, 16-bit PNG, palette PNG and
/// GIF are skipped — the drawing call is dropped and the gap is recorded here and in
/// <see cref="PdfPrintSurface"/>'s remarks, rather than writing a corrupt image.</para>
/// <para>The PNG reader is deliberately small: IHDR/IDAT parsing, the five row filters, zlib inflate through
/// <see cref="ZLibStream"/> (in-box), and RGB expansion. No third-party codec is used.</para>
/// </remarks>
internal static class PdfImages
{
    /// <summary>Embeds an image if its format is supported.</summary>
    /// <param name="image">the image.</param>
    /// <returns>resource key and XObject body, or <see langword="null"/> when the format is unsupported.</returns>
    internal static (string Key, string Body)? Embed(PrintImage image)
    {
        var format = (image.Format ?? string.Empty).ToLowerInvariant();
        var data = image.EncodedData;
        if (data is null || data.Length == 0)
        {
            return null;
        }

        if (format is "jpeg" or "jpg")
        {
            return ("Jpeg" + data.Length + "_" + image.Width + "x" + image.Height, JpegBody(image, data));
        }

        if (format is "png")
        {
            var decoded = DecodePng(data);
            if (decoded is null)
            {
                return null;
            }

            var (width, height, rgb) = decoded.Value;
            return ("Png" + data.Length + "_" + width + "x" + height, PngBody(width, height, rgb));
        }

        return null;   //	GIF and other formats: documented gap
    }

    /// <summary>Builds the JPEG XObject body (DCTDecode, no re-encoding).</summary>
    private static string JpegBody(PrintImage image, byte[] data)
    {
        //	No compression for JPEG: the bytes are already DCT-compressed, so they are copied verbatim.
        var header = "<< /Type /XObject /Subtype /Image /Width " + image.Width + " /Height " + image.Height
                     + " /ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /DCTDecode /Length " + data.Length
                     + " >>\nstream\n";
        var tail = "\nendstream";
        var combined = new byte[Encoding.Latin1.GetByteCount(header) + data.Length + Encoding.Latin1.GetByteCount(tail)];
        var offset = 0;
        foreach (var value in new[] { header })
        {
            var bytes = Encoding.Latin1.GetBytes(value);
            bytes.CopyTo(combined, offset);
            offset += bytes.Length;
        }

        data.CopyTo(combined, offset);
        offset += data.Length;
        Encoding.Latin1.GetBytes(tail).CopyTo(combined, offset);
        return Encoding.Latin1.GetString(combined);
    }

    /// <summary>Builds the PNG XObject body (FlateDecode, DeviceRGB).</summary>
    private static string PngBody(int width, int height, byte[] rgb)
    {
        using var compressed = new MemoryStream();
        using (var deflate = new ZLibStream(compressed, CompressionLevel.Optimal, leaveOpen: true))
        {
            deflate.Write(rgb, 0, rgb.Length);
        }

        var bytes = compressed.ToArray();
        var header = "<< /Type /XObject /Subtype /Image /Width " + width + " /Height " + height
                     + " /ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /FlateDecode /Length " + bytes.Length
                     + " >>\nstream\n";
        var tail = "\nendstream";
        var combined = new byte[Encoding.Latin1.GetByteCount(header) + bytes.Length + Encoding.Latin1.GetByteCount(tail)];
        var offset = 0;
        var headerBytes = Encoding.Latin1.GetBytes(header);
        headerBytes.CopyTo(combined, offset);
        offset += headerBytes.Length;
        bytes.CopyTo(combined, offset);
        offset += bytes.Length;
        Encoding.Latin1.GetBytes(tail).CopyTo(combined, offset);
        return Encoding.Latin1.GetString(combined);
    }

    /// <summary>Decodes an 8-bit non-interlaced PNG into RGB bytes.</summary>
    /// <param name="png">the PNG bytes.</param>
    /// <returns>width, height and RGB bytes, or <see langword="null"/> when unsupported.</returns>
    private static (int Width, int Height, byte[] Rgb)? DecodePng(byte[] png)
    {
        if (png.Length < 8 || png[0] != 0x89 || png[1] != 'P')
        {
            return null;
        }

        var width = 0;
        var height = 0;
        var bitDepth = 0;
        var colorType = 0;
        var interlace = 0;
        using var idat = new MemoryStream();
        var offset = 8;
        while (offset + 8 <= png.Length)
        {
            var length = (png[offset] << 24) | (png[offset + 1] << 16) | (png[offset + 2] << 8) | png[offset + 3];
            var type = Encoding.ASCII.GetString(png, offset + 4, 4);
            var dataStart = offset + 8;
            if (length < 0 || dataStart + length > png.Length)
            {
                return null;
            }

            switch (type)
            {
                case "IHDR":
                    width = (png[dataStart] << 24) | (png[dataStart + 1] << 16) | (png[dataStart + 2] << 8)
                            | png[dataStart + 3];
                    height = (png[dataStart + 4] << 24) | (png[dataStart + 5] << 16) | (png[dataStart + 6] << 8)
                             | png[dataStart + 7];
                    bitDepth = png[dataStart + 8];
                    colorType = png[dataStart + 9];
                    interlace = png[dataStart + 12];
                    break;
                case "IDAT":
                    idat.Write(png, dataStart, length);
                    break;
            }

            offset = dataStart + length + 4;   //	skip CRC
        }

        if (width <= 0 || height <= 0 || bitDepth != 8 || interlace != 0
            || colorType is not (0 or 2 or 6))
        {
            return null;
        }

        idat.Position = 0;
        byte[] raw;
        try
        {
            using var deflate = new ZLibStream(idat, CompressionMode.Decompress, leaveOpen: true);
            using var plain = new MemoryStream();
            deflate.CopyTo(plain);
            raw = plain.ToArray();
        }
        catch (Exception)
        {
            return null;
        }

        var channels = colorType switch { 0 => 1, 2 => 3, _ => 4 };
        var stride = width * channels;
        if (raw.Length < height * (stride + 1))
        {
            return null;
        }

        var pixels = new byte[height * stride];
        var source = 0;
        for (var row = 0; row < height; row++)
        {
            var filter = raw[source++];
            for (var column = 0; column < stride; column++)
            {
                var value = raw[source + column];
                var left = column >= channels ? pixels[row * stride + column - channels] : (byte)0;
                var up = row > 0 ? pixels[(row - 1) * stride + column] : (byte)0;
                var upLeft = row > 0 && column >= channels ? pixels[(row - 1) * stride + column - channels] : (byte)0;
                pixels[row * stride + column] = filter switch
                {
                    0 => value,
                    1 => (byte)(value + left),
                    2 => (byte)(value + up),
                    3 => (byte)(value + ((left + up) >> 1)),
                    4 => (byte)(value + Paeth(left, up, upLeft)),
                    _ => value,
                };
            }

            source += stride;
        }

        var rgb = new byte[width * height * 3];
        for (var index = 0; index < width * height; index++)
        {
            byte red;
            byte green;
            byte blue;
            switch (channels)
            {
                case 1:
                    red = green = blue = pixels[index];
                    break;
                case 3:
                    red = pixels[index * 3];
                    green = pixels[index * 3 + 1];
                    blue = pixels[index * 3 + 2];
                    break;
                default:
                    //	RGBA: composite over white (the page background)
                    var alpha = pixels[index * 4 + 3];
                    red = Composite(pixels[index * 4], alpha);
                    green = Composite(pixels[index * 4 + 1], alpha);
                    blue = Composite(pixels[index * 4 + 2], alpha);
                    break;
            }

            rgb[index * 3] = red;
            rgb[index * 3 + 1] = green;
            rgb[index * 3 + 2] = blue;
        }

        return (width, height, rgb);
    }

    /// <summary>Composites one channel over white.</summary>
    private static byte Composite(byte value, byte alpha)
        => (byte)((value * alpha + 255 * (255 - alpha)) / 255);

    /// <summary>The PNG Paeth predictor.</summary>
    private static int Paeth(int left, int up, int upLeft)
    {
        var estimate = left + up - upLeft;
        var distanceLeft = Math.Abs(estimate - left);
        var distanceUp = Math.Abs(estimate - up);
        var distanceUpLeft = Math.Abs(estimate - upLeft);
        return distanceLeft <= distanceUp && distanceLeft <= distanceUpLeft ? left
            : distanceUp <= distanceUpLeft ? up
            : upLeft;
    }

    /// <summary>Formats a number for a PDF dictionary.</summary>
    internal static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);
}
