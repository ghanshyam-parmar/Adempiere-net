using System.Drawing.Imaging;
using Compiere.Util;

namespace Compiere.Apps;

/// <summary>
/// Screen-shot utility: captures a window to a JPEG file. Port of <c>org.compiere.apps.ScreenShot</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>java.awt.Window</c>/<c>Component</c> → <see cref="Form"/>/<see cref="Control"/>.</item>
/// <item><c>javax.imageio.ImageIO</c>/<c>ImageWriter</c>/<c>ImageOutputStream</c> → <see cref="Bitmap.Save(string, ImageCodecInfo?, EncoderParameters?)"/>
/// with the JPEG encoder found in <see cref="ImageCodecInfo.GetImageEncoders"/> (Java looked the writer up by format
/// name <c>jpg</c> and logged <c>"no ImageWriter"</c> when none existed — the same branch is kept).</item>
/// <item><c>java.awt.Robot.createScreenCapture(window.getBounds())</c> plus <c>window.paintAll(...)</c> →
/// <see cref="Graphics.CopyFromScreen(Point, Point, Size)"/> for the screen pixels followed by
/// <see cref="Control.DrawToBitmap"/> for the window content, which is the same two-step capture.</item>
/// <item><c>BufferedImage</c> → <see cref="Bitmap"/>; <c>javax.swing.JFileChooser</c> → <see cref="SaveFileDialog"/>
/// with the ported <see cref="ExtensionFileFilter"/> describing the <c>jpg</c> filter.</item>
/// <item><c>java.io.IOException</c> → <see cref="IOException"/>; the AWT capture/robot failures (Java
/// <c>AWTException</c>) are caught as <see cref="Exception"/> and logged at severe level.</item>
/// <item>Upstream quirks preserved: <c>createJPEG</c> constructs (but never throws) an <c>IllegalArgumentException</c>
/// for a null window/file name — the port allocates the same <see cref="ArgumentException"/> and discards it; and the
/// extension test compares the <b>whole absolute path</b> against <c>.JPG</c>/<c>.JPEG</c>, so <c>.jpg</c> is always
/// appended. The Java <c>File.delete()</c> result is ignored; .NET's throwing <see cref="FileInfo.Delete"/> is wrapped
/// so a failed delete still lets the capture proceed.</item>
/// </list>
/// </remarks>
public class ScreenShot
{
    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(ScreenShot));

    /// <summary>
    /// Creates a JPEG file from a window (Java <c>createJPEG(Window, String)</c>).
    /// </summary>
    /// <param name="window">the window.</param>
    /// <param name="fileName">optional file name (unused by the Java body, which always asks through the file chooser).</param>
    /// <returns><see langword="true"/> when the file was created.</returns>
    public static bool CreateJPEG(Form? window, string? fileName)
    {
        Bitmap? image = null;

        if (window is null || fileName is null)
        {
            //	Upstream quirk preserved: Java constructed an IllegalArgumentException here but never threw it. A null window
            //	is still a programming error, so it is caught by the file chooser branch below.
            _ = new ArgumentException("ScreenShot.createJPEG Window os NULL");
        }

        //	Get File.
        var file = GetJPGFile(window);
        if (file is null)
        {
            return false;
        }

        Log.Config("File=" + file.FullName);
        if (file.Exists)
        {
            try
            {
                file.Delete();
            }
            catch (IOException exception)
            {
                //	Java's File.delete() silently returns false; the capture continues.
                Log.Log(LogLevel.Severe, "delete", exception);
            }
        }

        //	Get Writer.
        var writer = FindJpegEncoder();
        if (writer is null)
        {
            Log.Log(LogLevel.Severe, "no ImageWriter");
            return false;
        }

        //	Get Image.
        try
        {
            Thread.Sleep(1000);
            if (window is not null)
            {
                image = GetImage(window);
            }
        }
        catch (ThreadInterruptedException exception)
        {
            Log.Log(LogLevel.Severe, "ex", exception);
        }

        //	Write Image.
        try
        {
            if (image is null)
            {
                //	Java passed a null image to ImageWriter.write and the failure surfaced as an IOException; the port
                //	reports the same failed result.
                Log.Log(LogLevel.Severe, "no image");
                return false;
            }

            image.Save(file.FullName, writer, null);
        }
        catch (IOException exception)
        {
            Log.Log(LogLevel.Severe, "ex", exception);
            return false;
        }
        catch (Exception exception)
        {
            //	GDI+ failure (Java's IOException equivalent for an image that cannot be encoded).
            Log.Log(LogLevel.Severe, "ex", exception);
            return false;
        }

        return true;
    }

    /// <summary>
    /// Gets the JPEG file through the save dialog (Java <c>getJPGFile(Component)</c>).
    /// </summary>
    /// <param name="parent">the parent control, or <see langword="null"/>.</param>
    /// <returns>the file, or <see langword="null"/> when the dialog was cancelled.</returns>
    protected static FileInfo? GetJPGFile(Control? parent)
    {
        var filter = new ExtensionFileFilter("jpg", Msg.GetMsg(Env.GetCtx(), "FileJPEG"));
        using var chooser = new SaveFileDialog();
        var description = filter.GetDescription();
        chooser.Filter = (string.IsNullOrEmpty(description) ? "JPEG" : description) + "|*." + filter.GetExtension();
        chooser.AddExtension = false;

        var result = parent is null ? chooser.ShowDialog() : chooser.ShowDialog(parent);
        if (result != DialogResult.OK)
        {
            return null;
        }

        if (string.IsNullOrEmpty(chooser.FileName))
        {
            return null;
        }

        //	Java quirk preserved verbatim: the test compares the whole path with the extension, so ".jpg" is always added.
        var fileName = chooser.FileName;
        if (!(fileName.ToUpperInvariant().Equals(".JPG", StringComparison.Ordinal)
              || fileName.ToUpperInvariant().Equals(".JPEG", StringComparison.Ordinal)))
        {
            fileName += ".jpg";
        }

        return new FileInfo(fileName);
    }

    /// <summary>
    /// Gets the image of a window (Java <c>getImage(Window)</c>).
    /// </summary>
    /// <param name="window">the window.</param>
    /// <returns>the captured image, or <see langword="null"/> when the capture failed.</returns>
    protected static Bitmap? GetImage(Form window)
    {
        ArgumentNullException.ThrowIfNull(window);

        Bitmap? image = null;
        try
        {
            var bounds = window.Bounds;
            var width = Math.Max(1, bounds.Width);
            var height = Math.Max(1, bounds.Height);
            image = new Bitmap(width, height);
            using (var graphics = Graphics.FromImage(image))
            {
                graphics.CopyFromScreen(bounds.Location, Point.Empty, new Size(width, height));
            }

            window.DrawToBitmap(image, new Rectangle(0, 0, width, height));
        }
        catch (Exception exception)
        {
            //	Java caught AWTException (the screen-capture failure); Win32/GDI+ raise other types here.
            Log.Log(LogLevel.Severe, "ex", exception);
        }

        return image;
    }

    /// <summary>
    /// Finds the JPEG image encoder, which replaces Java's <c>ImageIO.getImageWritersByFormatName("jpg")</c>.
    /// </summary>
    /// <returns>the encoder, or <see langword="null"/> when the platform has none.</returns>
    private static ImageCodecInfo? FindJpegEncoder()
    {
        foreach (var encoder in ImageCodecInfo.GetImageEncoders())
        {
            if (encoder.FormatID == ImageFormat.Jpeg.Guid)
            {
                return encoder;
            }
        }

        return null;
    }
}
