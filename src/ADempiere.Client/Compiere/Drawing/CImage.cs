using System.Drawing;

namespace Compiere.Drawing;

/// <summary>
/// A platform-independent image handle: the portable counterpart of <c>java.awt.Image</c>/<c>ImageIcon</c>.
/// </summary>
/// <remarks>
/// <para>
/// The ported client code loads icons (Java GIF/PNG resources, the client's Font Awesome glyphs) and draws them at a size.
/// The concrete bitmap type differs per UI back end (WinForms <c>Bitmap</c>/<c>Icon</c>, Avalonia
/// <c>Avalonia.Media.Imaging.Bitmap</c>), so the shared client only sees this handle; <see cref="IPainter.DrawImage"/>
/// accepts it and the back end casts it to its own type.
/// </para>
/// <para>
/// <b>Decoding:</b> each back end provides its own loader (WinForms:
/// <c>WinFormsImage.FromStream</c>); the shared client never decodes pixels itself, which keeps it free of
/// <c>System.Drawing.Common</c>.
/// </para>
/// </remarks>
public abstract class CImage : IDisposable
{
    /// <summary>The image width in pixels.</summary>
    public abstract int Width { get; }

    /// <summary>The image height in pixels.</summary>
    public abstract int Height { get; }

    /// <summary>The image size.</summary>
    public Size Size => new(Width, Height);

    /// <summary>Releases the native image.</summary>
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Releases the native image.</summary>
    /// <param name="disposing">whether managed resources are being released.</param>
    protected virtual void Dispose(bool disposing)
    {
        _ = disposing;
    }
}
