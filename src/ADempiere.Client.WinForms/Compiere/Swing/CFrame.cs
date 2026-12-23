using System.Diagnostics.CodeAnalysis;

namespace Compiere.Swing;

/// <summary>
/// Adempiere frame: a window that disposes itself on close and removes title mnemonics. Port of
/// <c>org.compiere.swing.CFrame</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JFrame</c> â†’ <see cref="Form"/>; the content pane of a Swing frame <i>is</i> the WinForms form, so Java's
/// <c>getContentPane()</c> block becomes the form's own key handling.</item>
/// <item><c>GraphicsConfiguration</c> has no counterpart; the constructors keep an <see cref="object"/> parameter for
/// signature parity and the screen follows the start position/monitor.</item>
/// <item><c>setDefaultCloseOperation(DISPOSE_ON_CLOSE)</c> is WinForms' behaviour when a form is shown modally; the Java
/// <c>Alt+Pause</c> dispose shortcut is installed with <see cref="Control.KeyDown"/> using
/// <see cref="CDialog.DialogAction"/>, exactly as <see cref="CDialog"/> does.</item>
/// <item><c>setTitle</c> strips the <c>&amp;</c> mnemonic â†’ the <see cref="Control.Text"/> override.</item>
/// </list>
/// </remarks>
public class CFrame : Form
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 6282268921005682543L;

    /// <summary>The window ID (Java <c>p_AD_Window_ID</c>).</summary>
    private int m_AD_Window_ID;

    /// <summary>The form ID (Java <c>p_AD_Form_ID</c>).</summary>
    private int m_AD_Form_ID;

    /// <summary>Creates a frame (Java <c>CFrame()</c>).</summary>
    public CFrame()
    {
        FrameInit();
    }

    /// <summary>Creates a frame with a graphics configuration (Java <c>CFrame(GraphicsConfiguration)</c>; unused).</summary>
    /// <param name="graphicsConfiguration">unused.</param>
    public CFrame(object? graphicsConfiguration)
        : this()
    {
        _ = graphicsConfiguration;
    }

    /// <summary>Creates a frame with a title (Java <c>CFrame(String)</c>).</summary>
    /// <param name="title">the title.</param>
    public CFrame(string? title)
        : this()
    {
        Text = title ?? string.Empty;
    }

    /// <summary>Creates a frame with a title and graphics configuration (Java <c>CFrame(String, GraphicsConfiguration)</c>).</summary>
    /// <param name="title">the title.</param>
    /// <param name="graphicsConfiguration">unused.</param>
    public CFrame(string? title, object? graphicsConfiguration)
        : this(title)
    {
        _ = graphicsConfiguration;
    }

    /// <summary>Frame initialisation: the Alt+Pause dispose shortcut (Java <c>frameInit</c>).</summary>
    protected void FrameInit()
    {
        //	Adempiere theme background ("control" = secondary3), like every Swing frame (Java's LAF supplied it).
        BackColor = global::Adempiere.Plaf.AdempierePLAF.GetFormBackground();
        //	Java: every Swing component takes its font from the look-and-feel's UIManager defaults, which the theme derives
        //	from the screen resolution (AdempiereTheme.FONT_SIZE). WinForms has no UIManager, so the root frame carries the
        //	theme's control font and WinForms' ambient font inheritance hands the same size to every child control.
        Font = global::Adempiere.Plaf.AdempierePLAF.GetFont_Field();
        //	Every frame shows the application window icon (Java's CFrame took the icon image from Adempiere), so a frame never falls
        //	back to the generic WinForms icon.
        try
        {
            Icon ??= Compiere.Apps.EnvImages.WindowIcon();
        }
        catch (Exception)
        {
            //	No logo/icon resource: WinForms keeps the default application icon.
        }

        KeyPreview = true;
        KeyDown += (_, e) =>
        {
            if (e.KeyCode == CDialog.DisposeKey && (!CDialog.DisposeRequiresAlt || e.Alt))
            {
                Dispose();
            }
        };
    }

    /// <summary>The title without mnemonic (Java <c>setTitle</c>).</summary>
    [AllowNull]
    public override string Text
    {
        get => base.Text;
        set => base.Text = Cleanup(value) ?? string.Empty;
    }

    /// <summary>Removes the <c>&amp;</c> mnemonic from a title (Java <c>cleanup</c>).</summary>
    /// <param name="title">the title.</param>
    /// <returns>the title without the mnemonic marker.</returns>
    private static string? Cleanup(string? title)
    {
        if (title is not null)
        {
            var pos = title.IndexOf('&');
            if (pos != -1 && title.Length > pos + 1)
            {
                var mnemonic = char.ToUpperInvariant(title[pos + 1]);
                if (mnemonic != ' ')
                {
                    title = title.Remove(pos, 1);
                }
            }
        }

        return title;
    }

    /// <summary>The AD_Window_ID (Java <c>getAD_Window_ID</c>).</summary>
    /// <returns>the window ID.</returns>
    public int GetAD_Window_ID() => m_AD_Window_ID;

    /// <summary>Sets the AD_Window_ID (Java <c>setAD_Window_ID</c>).</summary>
    /// <param name="windowId">the window ID.</param>
    public void SetAD_Window_ID(int windowId) => m_AD_Window_ID = windowId;

    /// <summary>The AD_Form_ID (Java <c>getAD_Form_ID</c>).</summary>
    /// <returns>the form ID.</returns>
    public int GetAD_Form_ID() => m_AD_Form_ID;

    /// <summary>Sets the AD_Form_ID (Java <c>setAD_Form_ID</c>).</summary>
    /// <param name="formId">the form ID.</param>
    public void SetAD_Form_ID(int formId) => m_AD_Form_ID = formId;
}