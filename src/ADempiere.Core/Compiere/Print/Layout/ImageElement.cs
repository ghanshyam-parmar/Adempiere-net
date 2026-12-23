using System.Globalization;
using Compiere.Model;
using Compiere.Model.Support;
using Compiere.Util;

namespace Compiere.Print.Layout;

/// <summary>
/// Image element: prints an image from a URL, a resource, an attachment or a database image column.
/// Port of <c>org.compiere.print.layout.ImageElement</c>.
/// </summary>
/// <remarks>
/// Substitutions:
/// <list type="bullet">
/// <item><c>java.awt.Image</c> → <see cref="PrintImage"/> (metric-based). <c>javax.imageio.ImageIO.read</c> →
/// <see cref="PrintImage.Decode"/>: the port has no image codec in the base framework, so only the dimensions are read
/// from the PNG/GIF/JPEG header (the layout uses nothing else); the encoded bytes are kept opaque on the handle.</item>
/// <item><c>java.awt.Toolkit.getImage(URL)</c> + <c>MediaTracker.waitForID(0)</c> → a synchronous HTTP GET or assembly
/// manifest resource read followed by <see cref="PrintImage.Decode"/>. There is no asynchronous image pipeline, so the
/// image is fully "loaded" when the constructor returns (see <see cref="PrintElement.WaitForLoad(PrintImage?)"/>).</item>
/// <item><c>java.net.URL</c> → <see cref="Uri"/>; the class-loader resource lookup (<c>getResource</c>) → a probe of the
/// assembly's manifest resources (<see cref="System.Reflection.Assembly.GetManifestResourceStream(string)"/>), exposed
/// as a relative <see cref="Uri"/> so the same loader path handles both cases. <c>MalformedURLException</c> →
/// <see cref="UriFormatException"/>.</item>
/// <item><c>java.awt.image.BufferedImage</c>/<c>Image.getScaledInstance</c>/<c>Graphics.drawImage</c> in
/// <c>resizeImage</c> → <see cref="PrintImage.GetScaledInstance(int, int, int)"/>: the Java code allocates a
/// <c>TYPE_INT_RGB</c> raster of exactly the scaled size and draws the scaled image into it, so the resulting metrics and
/// the target size are the scaled handle's. <c>com.itextpdf.io.IOException</c> is not declared (C# has no checked
/// exceptions).</item>
/// <item><c>java.awt.Graphics2D</c> → <see cref="PrintSurface"/>; <c>java.util.Properties ctx</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of string/object; <c>BigDecimal</c> → <see cref="decimal"/>.</item>
/// <item>The static cache is keyed by strings: Java uses the URL string, the <c>URL</c>, an <c>Integer</c> and a
/// <c>BigDecimal</c> as distinct <c>HashMap</c> keys, while this port's <see cref="CCache{K,V}"/> cannot hold a null key,
/// so each source type gets a prefixed string key (<c>url:</c>, <c>uri:</c>, <c>item:</c>, <c>data:</c>) and a null key
/// maps to the empty suffix (documented; all those keys denote an unusable source anyway).</item>
/// <item><c>Object key = (BigDecimal)data.getValue()</c>: Java throws <c>ClassCastException</c> for a non-numeric value;
/// the port treats a non-decimal value as a null id (<c>0</c>).</item>
/// </list>
/// </remarks>
public class ImageElement : PrintElement
{
    /// <summary>60 minute cache.</summary>
    private static readonly CCache<string, ImageElement> s_cache = new("ImageElement", 10, 60);

    /// <summary>The image.</summary>
    private PrintImage? m_image = null;

    /// <summary>Scale factor.</summary>
    private double m_scaleFactor = 1;

    /// <summary>Creates an element from an existing image.</summary>
    /// <param name="image">The image.</param>
    public ImageElement(PrintImage? image)
    {
        m_image = image;
        if (m_image != null)
        {
            log.Fine("Image=" + image);
        }
        else
        {
            log.Log(LogLevel.Warning, "Image is NULL");
        }
    }

    /// <summary>Creates an element from a URL string.</summary>
    /// <param name="imageURLstring">The image URL or resource name.</param>
    private ImageElement(string imageURLstring)
    {
        var imageURL = GetURL(imageURLstring);
        if (imageURL != null)
        {
            m_image = LoadURL(imageURL);
            if (m_image != null)
            {
                log.Fine("URL=" + imageURL);
            }
            else
            {
                log.Log(LogLevel.Warning, "Not loaded - URL=" + imageURL);
            }
        }
        else
        {
            log.Log(LogLevel.Warning, "Invalid URL=" + imageURLstring);
        }
    }

    /// <summary>Creates an element from a URL.</summary>
    /// <param name="imageURL">The image URL.</param>
    private ImageElement(Uri? imageURL)
    {
        if (imageURL != null)
        {
            m_image = LoadURL(imageURL);
            if (m_image != null)
            {
                log.Fine("URL=" + imageURL);
            }
            else
            {
                log.Log(LogLevel.Warning, "Not loaded - URL=" + imageURL);
            }
        }
        else
        {
            log.Severe("ImageURL is NULL");
        }
    }

    /// <summary>Creates an element from an attachment.</summary>
    /// <param name="AD_PrintFormatItem_ID">The record id.</param>
    private ImageElement(int AD_PrintFormatItem_ID)
    {
        LoadAttachment(AD_PrintFormatItem_ID);
    }

    /// <summary>Creates an element from an attachment or a database column.</summary>
    /// <param name="record_ID">The record id from the print format or the column.</param>
    /// <param name="isAttachment">Whether the record is an attachment (<see langword="true"/>) or a database image
    /// column (<see langword="false"/>).</param>
    public ImageElement(int record_ID, bool isAttachment)
    {
        if (isAttachment)
        {
            LoadAttachment(record_ID);
        }
        else
        {
            LoadFromDB(record_ID);
        }
    }

    /// <summary>Creates an image element from a URL string (cached).</summary>
    /// <param name="imageURLString">The image URL or resource name.</param>
    /// <returns>The image element.</returns>
    public static ImageElement Get(string? imageURLString)
    {
        var key = "url:" + (imageURLString ?? string.Empty);
        var image = s_cache.Get(key);
        if (image == null)
        {
            image = new ImageElement(imageURLString ?? string.Empty);
            s_cache.Put(key, image);
        }

        return new ImageElement(image.GetImage());
    }

    /// <summary>Creates an image element from a URL (cached).</summary>
    /// <param name="imageURL">The image URL.</param>
    /// <returns>The image element.</returns>
    public static ImageElement Get(Uri? imageURL)
    {
        var key = "uri:" + (imageURL?.ToString() ?? string.Empty);
        var image = s_cache.Get(key);
        if (image == null)
        {
            image = new ImageElement(imageURL);
            s_cache.Put(key, image);
        }

        return new ImageElement(image.GetImage());
    }

    /// <summary>Creates an image element from an attachment (cached).</summary>
    /// <param name="AD_PrintFormatItem_ID">The record id.</param>
    /// <returns>The image element.</returns>
    public static ImageElement Get(int AD_PrintFormatItem_ID)
    {
        var key = "item:" + AD_PrintFormatItem_ID.ToString(CultureInfo.InvariantCulture);
        var image = s_cache.Get(key);
        if (image == null)
        {
            image = new ImageElement(AD_PrintFormatItem_ID);
            s_cache.Put(key, image);
        }

        return new ImageElement(image.GetImage());
    }

    /// <summary>Creates an image element from a database column (cached).</summary>
    /// <param name="data">The print data element containing the reference.</param>
    /// <param name="imageURLString">The image URL; only the <c>AD_Image_ID</c> reference of <paramref name="data"/>
    /// is used, exactly as in Java (the parameter body is unused there too).</param>
    /// <returns>The image element.</returns>
    public static ImageElement Get(PrintDataElement data, string? imageURLString)
    {
        // The parameter is unused in the Java body as well (only the AD_Image_ID value of the data is read).
        _ = imageURLString;
        var imkeybd = data.GetValue() is decimal value ? value : (decimal?)null;
        var key = "data:" + (imkeybd is decimal keyDecimal
            ? keyDecimal.ToString(CultureInfo.InvariantCulture)
            : string.Empty);
        var image = s_cache.Get(key);
        if (image == null)
        {
            var imkeyint = 0;
            if (imkeybd is decimal imkeybdValue)
            {
                imkeyint = (int)imkeybdValue;
            }

            image = new ImageElement(imkeyint, false);
            s_cache.Put(key, image);
        }

        return new ImageElement(image.GetImage());
    }

    /// <summary>Gets the URL from a string.</summary>
    /// <param name="urlString">The URL or resource.</param>
    /// <returns>The URL, or <see langword="null"/>.</returns>
    private Uri? GetURL(string urlString)
    {
        Uri? url = null;
        // Not a URL - may be a resource.
        if (!urlString.Contains("://", StringComparison.Ordinal))
        {
            // Substitute: Java resolves a class-loader resource URL. .NET manifest resources have no URL, so an
            // existing resource is returned as a relative Uri and LoadURL reads it as a stream.
            var assembly = typeof(ImageElement).Assembly;
            if (assembly.GetManifestResourceStream(urlString) != null)
            {
                return new Uri(urlString, UriKind.Relative);
            }

            log.Log(LogLevel.Warning, "Not found - " + urlString);
            return null;
        }

        // Load URL.
        try
        {
            url = new Uri(urlString);
        }
        catch (UriFormatException ex)
        {
            log.Log(LogLevel.Warning, urlString, ex);
        }

        return url;
    }

    /// <summary>Loads an image from a URL or a manifest resource.</summary>
    /// <param name="imageURL">The URL.</param>
    /// <returns>The image, or <see langword="null"/> when it cannot be read or decoded.</returns>
    private PrintImage? LoadURL(Uri imageURL)
    {
        try
        {
            if (!imageURL.IsAbsoluteUri)
            {
                using var resource = typeof(ImageElement).Assembly.GetManifestResourceStream(imageURL.OriginalString);
                if (resource == null)
                {
                    return null;
                }

                using var buffer = new MemoryStream();
                resource.CopyTo(buffer);
                return PrintImage.Decode(buffer.ToArray());
            }

            using var client = new HttpClient();
            var imageData = client.GetByteArrayAsync(imageURL).GetAwaiter().GetResult();
            return PrintImage.Decode(imageData);
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Warning, "(byteArray)", e);
            return null;
        }
    }

    /// <summary>Loads the image from the database.</summary>
    /// <param name="record_ID">The record id.</param>
    private void LoadFromDB(int record_ID)
    {
        var mimage = MImage.Get(Env.GetCtx(), record_ID);
        if (mimage == null)
        {
            log.Log(LogLevel.Warning, "No Image - record_ID=" + record_ID);
            return;
        }

        var imageData = mimage.GetData();
        var imageSize = imageData == null ? 0 : imageData.Length;
        if (imageData != null)
        {
            try
            {
                // Substitute for ImageIO.read(new ByteArrayInputStream(imageData)).
                m_image = PrintImage.Decode(imageData);
            }
            catch (Exception e)
            {
                log.Log(LogLevel.Warning, "(byteArray)", e);
            }
        }

        if (m_image != null)
        {
            log.Fine(mimage.ToString()
                     + " - Size=" + imageSize.ToString(CultureInfo.InvariantCulture));
        }
        else
        {
            log.Log(LogLevel.Warning, mimage.ToString()
                                      + " - not loaded (must be gif or jpg) - record_ID=" + record_ID);
        }
    }

    /// <summary>Loads the image from the attachment of a print-format item.</summary>
    /// <param name="AD_PrintFormatItem_ID">The record id.</param>
    private void LoadAttachment(int AD_PrintFormatItem_ID)
    {
        var attachment = MAttachment.Get(Env.GetCtx(), MPrintFormatItem.Table_ID, AD_PrintFormatItem_ID);
        if (attachment == null)
        {
            log.Log(LogLevel.Warning, "No Attachment - AD_PrintFormatItem_ID=" + AD_PrintFormatItem_ID);
            return;
        }

        if (attachment.GetEntryCount() != 1)
        {
            log.Log(LogLevel.Warning, "Need just 1 Attachment Entry = " + attachment.GetEntryCount());
            return;
        }

        var imageData = attachment.GetEntryData(0);
        var imageSize = imageData == null ? 0 : imageData.Length;
        if (imageData != null)
        {
            try
            {
                // Substitute for ImageIO.read(new ByteArrayInputStream(imageData)).
                var bufferedImage = PrintImage.Decode(imageData);
                if (bufferedImage != null)
                {
                    m_image = bufferedImage;
                    // Java dereferences the item here (NullPointerException when it has vanished); the
                    // null-forgiving operator keeps that contract.
                    var printFormatItem = MPrintFormatItem.GetById(Env.GetCtx(), AD_PrintFormatItem_ID, null)!;
                    if (printFormatItem.MaxWidth > 0
                        && printFormatItem.MaxHeight > 0)
                    {
                        p_maxHeight = printFormatItem.MaxHeight;
                        p_maxWidth = printFormatItem.MaxWidth;
                        CalculateSize();
                        m_image = ResizeImage(bufferedImage, (int)p_width, (int)p_height);
                    }
                }
            }
            catch (Exception e)
            {
                log.Log(LogLevel.Warning, "(byteArray)", e);
            }
        }

        if (m_image != null)
        {
            log.Fine(attachment.GetEntryName(0)
                     + " - Size=" + imageSize.ToString(CultureInfo.InvariantCulture));
        }
        else
        {
            log.Log(LogLevel.Warning, attachment.GetEntryName(0)
                                      + " - not loaded (must be gif or jpg) - AD_PrintFormatItem_ID=" + AD_PrintFormatItem_ID);
        }
    }

    /// <summary>Resizes the image.</summary>
    /// <param name="originalImage">The original image.</param>
    /// <param name="targetWidth">The target width.</param>
    /// <param name="targetHeight">The target height.</param>
    /// <returns>The resized image.</returns>
    private PrintImage ResizeImage(PrintImage originalImage, int targetWidth, int targetHeight)
    {
        var resultingImage = originalImage.GetScaledInstance(targetWidth, targetHeight, PrintImage.SCALE_FAST);
        // Java copies the scaled image into a new TYPE_INT_RGB BufferedImage of exactly the target size; the port keeps
        // the scaled handle (same target metrics, shared encoded data).
        return resultingImage;
    }

    /// <summary>Calculates the image size, setting <see cref="PrintElement.p_width"/> and
    /// <see cref="PrintElement.p_height"/>.</summary>
    /// <returns><see langword="true"/> when calculated.</returns>
    protected override bool CalculateSize()
    {
        p_width = 0;
        p_height = 0;
        if (m_image == null)
        {
            return true;
        }

        // We have an image.
        // If the image was not loaded, consider that there is no image - teo_sarca [ 1674706 ].
        if (WaitForLoad(m_image) && m_image != null)
        {
            p_width = m_image.GetWidth(this);
            p_height = m_image.GetHeight(this);

            if (p_width * p_height == 0)
            {
                return true; // Don't bother scaling and prevent division by 0.
            }

            // 0 = unlimited so scale to fit restricted dimension.
            /* teo_sarca, [ 1673548 ] Image is not scaled in a report table cell
            if (p_maxWidth * p_maxHeight != 0)	// scale to maintain aspect ratio
            {
                if (p_width/p_height > p_maxWidth/p_maxHeight)
                    // image "fatter" than available area
                    m_scaleFactor = p_maxWidth/p_width;
                else
                    m_scaleFactor = p_maxHeight/p_height;
            }
            */
            m_scaleFactor = 1;
            if (p_maxWidth != 0 && p_width > p_maxWidth)
            {
                m_scaleFactor = p_maxWidth / p_width;
            }

            if (p_maxHeight != 0 && p_height > p_maxHeight && p_maxHeight / p_height < m_scaleFactor)
            {
                m_scaleFactor = p_maxHeight / p_height;
            }

            p_width = (float)m_scaleFactor * p_width;
            p_height = (float)m_scaleFactor * p_height;
        }
        // If the image is not loaded set it to null.
        // This prevents SecurityException when invoking getWidth() or getHeight(). - teo_sarca [ 1674706 ]
        else
        {
            m_image = null;
        }

        return true;
    }

    /// <summary>Gets the image.</summary>
    /// <returns>The image.</returns>
    public PrintImage? GetImage()
    {
        return m_image;
    }

    /// <summary>Gets the image scale factor.</summary>
    /// <remarks>Author teo_sarca - [ 1673548 ] Image is not scaled in a report table cell.</remarks>
    /// <returns>The scale factor.</returns>
    public double GetScaleFactor()
    {
        if (!p_sizeCalculated)
        {
            p_sizeCalculated = CalculateSize();
        }

        return m_scaleFactor;
    }

    /// <summary>Paints the image.</summary>
    /// <param name="g2D">The graphics surface.</param>
    /// <param name="pageNo">The page number for multi-page support (<c>0</c> = header/footer) - ignored.</param>
    /// <param name="pageStart">The top-left location of the page.</param>
    /// <param name="ctx">The print context.</param>
    /// <param name="isView">Whether this is the online view (ids are links).</param>
    public override void Paint(PrintSurface g2D, int pageNo, PointSpec pageStart,
        IDictionary<string, object?> ctx, bool isView)
    {
        if (m_image == null)
        {
            return;
        }

        // Position.
        var location = GetAbsoluteLocation(pageStart);
        var x = (int)location.X;
        if (MPrintFormatItem.FIELDALIGNMENTTYPE_TrailingRight == p_FieldAlignmentType)
        {
            // Java's int += float compound assignment truncates the float sum to int.
            x += (int)(p_maxWidth - p_width);
        }
        else if (MPrintFormatItem.FIELDALIGNMENTTYPE_Center == p_FieldAlignmentType)
        {
            x += (int)((p_maxWidth - p_width) / 2);
        }

        var y = (int)location.Y;

        // Map a scaled and shifted version of the image to device space:
        // Java builds an AffineTransform, translates by (x, y) and scales by m_scaleFactor, then draws the image with
        // that transform. The port folds the transform into the surface's origin+scale overload (same geometry).
        g2D.DrawImage(m_image, x, y, (float)m_scaleFactor);
    }
}
