using System.Globalization;
using Compiere.Plaf;

namespace Compiere.Util;

/// <summary>
/// Splash screen shown while the client starts: the product logo, an animation and the "Loading..." message.
/// Port of <c>org.compiere.util.Splash</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <see cref="System.Windows.Forms.Form"/>'s AWT counterpart (<c>java.awt.Frame</c>) with an undecorated
/// window and two custom <c>Component</c> subclasses that paint class-path images. The port keeps the same shape:</para>
/// <list type="bullet">
/// <item><c>java.awt.Frame</c> â†’ <see cref="Form"/> with <see cref="FormBorderStyle.None"/>,
/// <see cref="Form.StartPosition"/> centred on the working area (Java computes the same rectangle in <c>display()</c>).</item>
/// <item><c>java.awt.Label</c> (the 20 pt italic-bold message and the product label) â†’ painted in
/// <see cref="OnPaint"/> instead of controls, because the Java layout adds them to a <c>GridBagLayout</c> panel whose
/// <c>add(...)</c> calls are commented out â€” Java therefore only ever paints the two images, and the port reproduces exactly
/// that (the message still drives the window title and is exposed through <see cref="GetText"/>).</item>
/// <item><c>java.awt.Image</c>/<c>MediaTracker</c> â†’ <see cref="Image"/> loaded with
/// <see cref="Image.FromFile(string)"/>; <c>Adempiere.getImageLogo()</c> returns the logo <b>bytes</b> in the port (the Core
/// layer has no <c>System.Drawing</c>), so the client converts them here. <c>MediaTracker.waitForID</c> has no counterpart â€”
/// a WinForms image is decoded eagerly by <c>Image.FromStream</c>, which is the same "image is ready" guarantee.</item>
/// <item><c>org.compiere.Adempiere.class.getResource("images/Java_anim.gif")</c>/<c>images/Java_logo.gif</c> â†’ the same files
/// read from disk below the application directory; the port ships neither, so â€” exactly like Java's
/// <c>getResource() == null</c> branch â€” the animation component has no image and paints nothing.</item>
/// <item><c>Locale.getDefault().getLanguage().equals("es")</c> â†’ <see cref="CultureInfo.CurrentUICulture"/>'s two-letter
/// language, with the same Spanish/English message choice.</item>
/// <item><c>setUndecorated(true)</c>/<c>pack()</c>/<c>setBounds(...)</c> â†’ <see cref="FormBorderStyle.None"/> plus
/// <see cref="Form.AutoSize"/> and the centred <see cref="Form.StartPosition"/>.</item>
/// <item><c>SystemColor.activeCaption</c> â†’ <see cref="SystemColors.ActiveCaption"/>.</item>
/// </list>
/// </remarks>
public class Splash : Form
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 7671371032359729541L;

    /// <summary>The single splash instance (Java <c>s_splash</c>).</summary>
    private static Splash? s_splash;

    /// <summary>Product logo (Java <c>CImage.m_image</c>).</summary>
    private readonly Image? m_imageLogo;

    /// <summary>Animation image (Java <c>AImage.m_image</c>).</summary>
    private readonly Image? m_imageAnim;

    /// <summary>The message label (Java <c>message</c>).</summary>
    private readonly Label m_message = new();

    /// <summary>The product label (Java <c>productLabel</c>).</summary>
    private readonly Label m_productLabel = new();

    /// <summary>Gets the splash screen, with the default "Loading..." message (Java <c>getSplash()</c>).</summary>
    /// <returns>the splash instance.</returns>
    public static Splash GetSplash()
    {
        var language = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        var msg = string.Equals(language, "es", StringComparison.OrdinalIgnoreCase)	//	espaÃ±ol - globalqss
            ? "Cargando..."
            : "Loading...";
        return GetSplash(msg);
    }

    /// <summary>Gets the splash screen, reusing the instance and updating its text (Java <c>getSplash(String)</c>).</summary>
    /// <param name="text">the splash text.</param>
    /// <returns>the splash instance.</returns>
    public static Splash GetSplash(string text)
    {
        if (s_splash is null)
        {
            s_splash = new Splash(text);
        }
        else
        {
            s_splash.SetText(text);
        }

        return s_splash;
    }

    /// <summary>Creates and shows the splash (Java <c>Splash(String)</c>).</summary>
    /// <param name="text">the clear text.</param>
    public Splash(string text)
    {
        Text = "Adempiere";
        Icon = Compiere.Apps.EnvImages.WindowIcon();	//	the application logo.ico, like every other window
        m_message.Text = text;
        //	The port ships logo.png (embedded + next to the exe); the Java Images/AD10030.png is not part of the repository.
        m_imageLogo = Compiere.Apps.EnvImages.LogoImage() ?? LoadEmbeddedImage("Images/AD10030.png");
        m_imageAnim = LoadEmbeddedImage("Images/Java_anim.gif") ?? LoadEmbeddedImage("Images/Java_logo_icon.png");

        //	Java: jbInit().
        BackColor = global::Adempiere.Plaf.AdempierePLAF.GetFormBackground();
        Name = "splash";
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        ShowInTaskbar = false;
        AutoSize = false;

        //	Java: message.setFont(new Font("Serif", 3, 20)) â€” italic bold 20 pt.
        m_message.Font = global::Adempiere.Plaf.AdempierePLAF.GetFont_Label();	//	Java used Serif 20 bold+italic; the port uses the theme default
        m_message.ForeColor = global::Adempiere.Plaf.AdempierePLAF.GetTextColor_Label();
        m_message.TextAlign = ContentAlignment.MiddleCenter;

        //	Java: productLabel.setFont(new Font("Serif", 2, 10)) â€” italic 10 pt, blue.
        m_productLabel.Font = global::Adempiere.Plaf.AdempierePLAF.GetFont_Label();	//	Java used Serif 10 italic; the port uses the theme default
        m_productLabel.ForeColor = global::Adempiere.Plaf.AdempierePLAF.GetTextColor_Label();
        m_productLabel.TextAlign = ContentAlignment.MiddleCenter;

        //	Java: setIconImage/display().
        Display();
    }

    /// <summary>Sets the message and redraws (Java <c>setText(String)</c>).</summary>
    /// <param name="text">the translated text to display.</param>
    public void SetText(string text)
    {
        m_message.Text = text;
        Display();
    }

    /// <summary>Gets the current message (Java reads the <c>message</c> label).</summary>
    /// <returns>the message text.</returns>
    public string GetText() => m_message.Text;

    /// <summary>
    /// Shows or hides the splash and brings it to the front when shown (Java <c>setVisible(boolean)</c>).
    /// </summary>
    /// <param name="visible">whether it should be visible.</param>
    public void SetVisible(bool visible)
    {
        base.Visible = visible;
        if (visible)
        {
            _ = Focus();
            BringToFront();
        }
    }

    /// <summary>Calculates the size and shows the window (Java <c>display()</c>).</summary>
    private void Display()
    {
        //	Java: pack() then centre on the screen. The port measures the painted content instead of packing controls.
        var size = CalculatePreferredSize();
        ClientSize = size;
        var screen = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1024, 768);
        Location = new Point((screen.Width - size.Width) / 2, (screen.Height - size.Height) / 2);
        SetVisible(true);
        Invalidate();
    }

    /// <summary>Measures the splash content (Java's <c>pack()</c> over the two image components).</summary>
    /// <returns>the client size.</returns>
    private Size CalculatePreferredSize()
    {
        var messageSize = TextRenderer.MeasureText(m_message.Text, m_message.Font);
        var width = Math.Max(600, messageSize.Width + 40);
        var height = Math.Max(120, messageSize.Height + 80);
        return new Size(width, height);
    }

    /// <summary>Paints the logo, the animation and the message (Java's two <c>Component.paint</c> methods).</summary>
    /// <param name="e">the paint arguments.</param>
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);

        var y = 10;
        if (m_imageLogo is not null)
        {
            e.Graphics.DrawImage(m_imageLogo, 10, y, m_imageLogo.Width, m_imageLogo.Height);
            y += m_imageLogo.Height + 10;
        }

        if (m_imageAnim is not null)
        {
            //	Java's AImage paints at (10,10) with a 15 px margin in its preferred size.
            e.Graphics.DrawImage(m_imageAnim, 10, y + 10, m_imageAnim.Width, m_imageAnim.Height);
            y += m_imageAnim.Height + 15;
        }

        var textBounds = new Rectangle(10, y, ClientSize.Width - 20, m_message.PreferredHeight);
        TextRenderer.DrawText(e.Graphics, m_message.Text, m_message.Font, textBounds,
            m_message.ForeColor, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }

    /// <summary>Disposes the splash and clears the singleton (Java <c>dispose()</c>).</summary>
    /// <param name="disposing">whether managed resources are being released.</param>
    protected override void Dispose(bool disposing)
    {
        //	Trace (Config level) who disposes the splash: a splash disposed twice breaks the next AMenu construction.
        CLogger.GetCLogger(typeof(Splash)).Config("Splash.Dispose: " + Environment.StackTrace);
        base.Dispose(disposing);
        if (disposing && ReferenceEquals(s_splash, this))
        {
            s_splash = null;
        }
    }

    /// <summary>
    /// Loads an image the Java code reads from the class path (Java <c>getResource(...)</c>).
    /// </summary>
    /// <param name="relativePath">the image path.</param>
    /// <returns>the image, or <see langword="null"/> when the file is absent (Java's <c>url == null</c> branch).</returns>
    private static Image? LoadEmbeddedImage(string relativePath)
    {
        var candidates = new[]
        {
            Path.Combine(AppContext.BaseDirectory, relativePath),
            Path.Combine(Environment.CurrentDirectory, relativePath),
            Path.Combine(global::Compiere.Adempiere.GetAdempiereHome(), relativePath),
        };

        foreach (var candidate in candidates)
        {
            try
            {
                if (File.Exists(candidate))
                {
                    return Image.FromFile(candidate);
                }
            }
            catch (OutOfMemoryException)
            {
                //	GDI+ reports an unreadable image as OutOfMemoryException: treat it as absent, like a missing resource.
            }
            catch (IOException)
            {
                //	Unreadable: treat it as absent.
            }
        }

        return null;
    }
}