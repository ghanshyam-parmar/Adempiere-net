using Compiere.Drawing;

namespace Compiere.Swing;

/// <summary>
/// WinForms back end of <see cref="CImage"/>: wraps a <see cref="Bitmap"/> (or an <see cref="Icon"/>).
/// </summary>
/// <remarks>
/// <para>
/// Keeps the decoded WinForms image so <see cref="WinFormsPainter.DrawImage"/> can blit it, and exposes the pixel size the
/// shared client needs for layout. Decoding lives here (not in the shared client) so the shared assemblies stay free of
/// <c>System.Drawing.Common</c>.
/// </para>
/// <para>
/// The wrapper does not own images the caller created unless <see cref="FromBitmap"/> copied them; <see cref="Dispose"/>
/// releases the bitmap it created or was told it owns, following the same rule the ported <c>AIcon</c> uses for its cached
/// glyphs.
/// </para>
/// </remarks>
public sealed class WinFormsImage : CImage
{
    private Bitmap? m_bitmap;
    private readonly bool m_ownsBitmap;

    /// <summary>Creates the wrapper around an existing bitmap.</summary>
    /// <param name="bitmap">the bitmap.</param>
    /// <param name="ownsBitmap">whether <see cref="Dispose"/> releases it.</param>
    public WinFormsImage(Bitmap bitmap, bool ownsBitmap)
    {
        ArgumentNullException.ThrowIfNull(bitmap);
        m_bitmap = bitmap;
        m_ownsBitmap = ownsBitmap;
    }

    /// <summary>Loads an image from a stream into a wrapper that owns the decoded bitmap.</summary>
    /// <param name="stream">the image stream.</param>
    /// <returns>the image.</returns>
    public static WinFormsImage FromStream(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        //	Copy so the bitmap outlives the stream (Image.FromStream keeps the stream alive).
        using var loaded = Image.FromStream(stream);
        return new WinFormsImage(new Bitmap(loaded), true);
    }

    /// <summary>Wraps a WinForms image that the caller keeps owning.</summary>
    /// <param name="image">the image.</param>
    /// <returns>the wrapper.</returns>
    public static WinFormsImage FromImage(Image image)
    {
        ArgumentNullException.ThrowIfNull(image);
        return image is Bitmap bitmap
            ? new WinFormsImage(bitmap, false)
            : new WinFormsImage(new Bitmap(image), true);
    }

    /// <summary>The wrapped bitmap, or <see langword="null"/> after disposal.</summary>
    public Bitmap? BitmapOrDefault => m_bitmap;

    /// <inheritdoc />
    public override int Width => m_bitmap?.Width ?? 0;

    /// <inheritdoc />
    public override int Height => m_bitmap?.Height ?? 0;

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing && m_bitmap is not null && m_ownsBitmap)
        {
            m_bitmap.Dispose();
        }

        m_bitmap = null;
        base.Dispose(disposing);
    }
}
