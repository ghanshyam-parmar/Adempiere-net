using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace Compiere.Apps;

/// <summary>
/// Icon glyphs of the client, rendered from the bundled Font Awesome 6 Free (Solid) font.
/// </summary>
/// <remarks>
/// <para>Java loaded GIF icons from <c>org/compiere/images</c> through <c>Env.getImage</c>; the port renders the same visual language
/// from Font Awesome (SIL OFL 1.1), which ships with the client as <c>Fonts/fa-solid-900.ttf</c> and is loaded through a
/// <see cref="PrivateFontCollection"/>, so nothing has to be installed on the machine.</para>
/// <para><b>Every constant below was validated against the bundled font file</b> (each code point was rendered and compared with the
/// font's <c>.notdef</c> glyph): the file carries the whole Free Solid set, so no glyph is missing and none renders as a box. This is
/// the chosen icon set for the client -- licence-wise the best option (OFL), it is the only asset that has to ship, and it covers the
/// business symbols an ERP client needs (invoice, truck, boxes, warehouse, money, chart, gears, copy, paperclip ...).</para>
/// </remarks>
internal static class AIcon
{
    //	Font Awesome 6 Free (solid) glyphs, as Unicode code points.
    /// <summary><c>fa-magnifying-glass</c> — query/find.</summary>
    public const char Query = '\uf002';

    /// <summary><c>fa-arrows-rotate</c> — refresh.</summary>
    public const char Refresh = '\uf021';

    /// <summary><c>fa-plus</c> — new record.</summary>
    public const char New = '\uf067';

    /// <summary><c>fa-floppy-disk</c> — save.</summary>
    public const char Save = '\uf0c7';

    /// <summary><c>fa-trash-can</c> — delete.</summary>
    public const char Delete = '\uf2ed';

    /// <summary><c>fa-chevron-left</c> — previous record.</summary>
    public const char Previous = '\uf053';

    /// <summary><c>fa-chevron-right</c> — next record.</summary>
    public const char Next = '\uf054';

    /// <summary><c>fa-angles-left</c> — first record.</summary>
    public const char First = '\uf100';

    /// <summary><c>fa-angles-right</c> — last record.</summary>
    public const char Last = '\uf101';

    /// <summary><c>fa-right-from-bracket</c> — logout.</summary>
    public const char Logout = '\uf2f5';

    /// <summary><c>fa-power-off</c> — exit.</summary>
    public const char Exit = '\uf011';

    /// <summary><c>fa-circle-question</c> — help.</summary>
    public const char Help = '\uf059';

    /// <summary><c>fa-check</c> — ok/confirm.</summary>
    public const char Ok = '\uf00c';

    /// <summary><c>fa-xmark</c> — cancel.</summary>
    public const char Cancel = '\uf00d';

    /// <summary><c>fa-folder-open</c> — tree open.</summary>
    public const char TreeOpen = '\uf07c';

    /// <summary><c>fa-folder</c> — tree closed.</summary>
    public const char TreeClosed = '\uf07b';

    /// <summary><c>fa-file</c> — tree leaf.</summary>
    public const char TreeLeaf = '\uf15b';

    /// <summary><c>fa-camera</c> — screen shot.</summary>
    public const char Camera = '\uf030';

    /// <summary><c>fa-house</c> — home.</summary>
    public const char Home = '\uf015';

    /// <summary><c>fa-calculator</c> — calculator.</summary>
    public const char Calculator = '\uf1ec';

    /// <summary><c>fa-calendar-days</c> — calendar / date editor.</summary>
    public const char Calendar = '\uf073';

    /// <summary><c>fa-pen-to-square</c> — editor.</summary>
    public const char Editor = '\uf044';

    /// <summary><c>fa-envelope</c> — mail.</summary>
    public const char Mail = '\uf0e0';

    /// <summary><c>fa-copy</c> — copy record.</summary>
    public const char Copy = '\uf0c5';

    /// <summary><c>fa-rotate-left</c> — undo.</summary>
    public const char Undo = '\uf2ea';

    /// <summary><c>fa-print</c> — print.</summary>
    public const char Print = '\uf02f';

    /// <summary><c>fa-file-export</c> — export.</summary>
    public const char Export = '\uf56e';

    /// <summary><c>fa-file-lines</c> — report.</summary>
    public const char Report = '\uf15c';

    /// <summary><c>fa-diagram-project</c> — workflow.</summary>
    public const char Workflow = '\uf542';

    /// <summary><c>fa-link</c> — zoom across.</summary>
    public const char ZoomAcross = '\uf337';

    /// <summary><c>fa-clock-rotate-left</c> — history.</summary>
    public const char History = '\uf1da';

    /// <summary><c>fa-arrow-up</c> — parent record.</summary>
    public const char Parent = '\uf062';

    /// <summary><c>fa-arrow-down</c> — detail records.</summary>
    public const char Detail = '\uf063';

    /// <summary><c>fa-bell</c> — request.</summary>
    public const char Request = '\uf0f3';

    /// <summary><c>fa-box-archive</c> — archive.</summary>
    public const char Archive = '\uf187';

    /// <summary><c>fa-paperclip</c> — attachment.</summary>
    public const char Attachment = '\uf0c6';

    /// <summary><c>fa-comments</c> — chat.</summary>
    public const char Chat = '\uf086';

    /// <summary><c>fa-window-maximize</c> — window size.</summary>
    public const char WindowSize = '\uf2d0';

    /// <summary><c>fa-lock</c> — lock.</summary>
    public const char Lock = '\uf023';

    /// <summary><c>fa-gear</c> — preference/setup.</summary>
    public const char Preference = '\uf013';

    /// <summary><c>fa-language</c> — translate.</summary>
    public const char Translate = '\uf1ab';

    /// <summary><c>fa-palette</c> — customize.</summary>
    public const char Customize = '\uf53f';

    /// <summary><c>fa-table-cells</c> — multi selection.</summary>
    public const char Multi = '\uf009';

    /// <summary><c>fa-list-check</c> — summary.</summary>
    public const char Summary = '\uf0ae';

    /// <summary><c>fa-note-sticky</c> — note.</summary>
    public const char Note = '\uf249';

    /// <summary><c>fa-ban</c> — ignore/cancel changes.</summary>
    public const char Ignore = '\uf05e';

    /// <summary><c>fa-circle-info</c> — information (and the fallback glyph).</summary>
    public const char Info = '\uf05a';

    /// <summary><c>fa-gears</c> — process/run.</summary>
    public const char Process = '\uf085';

    /// <summary><c>fa-eye</c> — print preview.</summary>
    public const char Preview = '\uf06e';

    /// <summary><c>fa-magnifying-glass-plus</c> — zoom in.</summary>
    public const char ZoomIn = '\uf00e';

    /// <summary><c>fa-angle-right</c> — next page.</summary>
    public const char PageNext = '\uf105';

    /// <summary><c>fa-angle-left</c> — previous page.</summary>
    public const char PagePrevious = '\uf104';

    /// <summary><c>fa-square-check</c> — select all.</summary>
    public const char SelectAll = '\uf14a';

    /// <summary><c>fa-money-bill</c> — payment rule.</summary>
    public const char Payment = '\uf0d6';

    /// <summary>Size of the "small" icons (the 16 px set).</summary>
    public const int SmallIconSize = 16;

    /// <summary>Size of the "large" icons (the toolbars).</summary>
    public const int LargeIconSize = 16;

    /// <summary>Cache of rendered glyphs (glyph, size, colour) — each bitmap owns a GDI handle.</summary>
    private static readonly Dictionary<(char Glyph, int Size, int Color), Image> s_images = new();

    /// <summary>The private font collection holding the bundled Font Awesome file.</summary>
    private static readonly PrivateFontCollection s_fonts = new();

    /// <summary>The Font Awesome family name, or <see langword="null"/> when the font file is missing.</summary>
    private static readonly string? s_family;

    static AIcon()
    {
        try
        {
            var file = Path.Combine(AppContext.BaseDirectory, "Fonts", "fa-solid-900.ttf");
            if (File.Exists(file))
            {
                s_fonts.AddFontFile(file);
                s_family = s_fonts.Families.Length > 0 ? s_fonts.Families[0].Name : null;
            }
        }
        catch (Exception)
        {
            //	Rendering icons is cosmetic: when the font is unavailable the actions still carry their tooltip text.
            s_family = null;
        }
    }

    /// <summary>Whether the bundled icon font could be loaded.</summary>
    public static bool IsAvailable => s_family is not null;

    /// <summary>Returns a font that renders the glyphs at the requested size.</summary>
    /// <param name="size">em size in points.</param>
    /// <returns>the font, or <see langword="null"/> when the font file is unavailable.</returns>
    public static Font? GetFont(float size = 10F)
        => s_family is null ? null : new Font(s_family, size, FontStyle.Regular, GraphicsUnit.Point);

    /// <summary>Returns a cached glyph image (the same size/colour pair is reused, so no GDI handle leaks).</summary>
    /// <param name="glyph">the glyph.</param>
    /// <param name="size">bitmap size in pixels.</param>
    /// <param name="color">the colour, or <see langword="null"/> for the control text colour.</param>
    /// <returns>the image, or <see langword="null"/> when the icon font is unavailable.</returns>
    public static Image? GetIcon(char glyph, int size = 16, Color? color = null)
    {
        var key = (glyph, size, (color ?? SystemColors.ControlText).ToArgb());
        lock (s_images)
        {
            if (s_images.TryGetValue(key, out var cached))
            {
                return cached;
            }
        }

        return ToImage(glyph, size, color);
    }

    /// <summary>
    /// Renders a glyph into a square bitmap, for the <see cref="ToolStripItem.Image"/> of a toolbar button.
    /// </summary>
    /// <param name="glyph">the glyph.</param>
    /// <param name="size">bitmap size in pixels.</param>
    /// <param name="color">glyph colour.</param>
    /// <returns>the image, or <see langword="null"/> when the icon font is unavailable.</returns>
    public static Image? ToImage(char glyph, int size = 16, Color? color = null)
    {
        var colorValue = (color ?? SystemColors.ControlText).ToArgb();
        var key = (glyph, size, colorValue);
        lock (s_images)
        {
            if (s_images.TryGetValue(key, out var cachedImage))
            {
                return cachedImage;
            }
        }

        using var font = GetFont(size * 0.75F);
        if (font is null)
        {
            return null;
        }

        var bitmap = new Bitmap(size, size);
        using (var graphics = Graphics.FromImage(bitmap))
        {
            graphics.Clear(Color.Transparent);
            graphics.TextRenderingHint = TextRenderingHint.AntiAlias;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var text = glyph.ToString();
            var measured = graphics.MeasureString(text, font);
            graphics.DrawString(text, font, new SolidBrush(color ?? SystemColors.ControlText),
                (size - measured.Width) / 2F, (size - measured.Height) / 2F);
        }

        lock (s_images)
        {
            s_images[key] = bitmap;
        }

        return bitmap;
    }

    /// <summary>
    /// Creates a toolbar button with a glyph and a tooltip.
    /// </summary>
    /// <param name="glyph">the glyph.</param>
    /// <param name="toolTip">the tooltip text, which is also the accessible name.</param>
    /// <param name="action">click action.</param>
    /// <returns>the button.</returns>
    public static ToolStripButton CreateButton(char glyph, string toolTip, Action action)
    {
        var button = new ToolStripButton
        {
            DisplayStyle = ToolStripItemDisplayStyle.Image,
            ToolTipText = toolTip,
            AccessibleName = toolTip,
            Image = ToImage(glyph),
            ImageScaling = ToolStripItemImageScaling.None,
            AutoSize = false,
            Size = new Size(AppsAction.BUTTON_SIZE.Width, AppsAction.BUTTON_SIZE.Height),
        };
        button.Click += (_, _) => action();
        return button;
    }
}
