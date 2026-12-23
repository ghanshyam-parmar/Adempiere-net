using System.Drawing;

namespace Compiere.Plaf;

/// <summary>
/// The shared look-and-feel palette: the Compiere blue-metal theme's colours, available to every UI back end.
/// </summary>
/// <remarks>
/// <para>
/// Java's <c>org.compiere.plaf.CompiereTheme</c> (and the Adempiere theme that extends it) owns both the colour constants and the
/// font accessors. The fonts cannot be shared yet (<c>System.Drawing.Font</c> is WinForms-only, see
/// <see cref="Compiere.Drawing.CFont"/>), but the colours are plain values, so they live here and both the WinForms theme
/// classes and the Avalonia client read the same numbers.
/// </para>
/// <para>
/// <b>Values</b> are the Java <c>CompiereTheme</c>/<c>AdempiereTheme</c> constants: <c>primary0</c> (51,51,102), <c>primary1</c>
/// (102,102,153), <c>primary2</c> (153,153,204), <c>primary3</c> (204,204,255), <c>secondary1</c> (102,102,102),
/// <c>secondary2</c> (153,153,153), <c>secondary3</c> (205,215,231 — the blue-grey window body the Java screenshots show),
/// <c>mandatory</c> (224,224,255), <c>error</c> (255,204,204), <c>inactive</c> (234,234,234), <c>info</c> (253,237,207),
/// <c>txt_ok</c> (51,51,102) and <c>txt_error</c> (204,0,0).
/// </para>
/// </remarks>
public static class CompierePalette
{
    /// <summary>Blue 51,51,102 (Java <c>primary0</c>).</summary>
    public static readonly Color Primary0 = Color.FromArgb(51, 51, 102);

    /// <summary>Blue 102,102,153 (Java <c>primary1</c>).</summary>
    public static readonly Color Primary1 = Color.FromArgb(102, 102, 153);

    /// <summary>Blue 153,153,204 (Java <c>primary2</c>).</summary>
    public static readonly Color Primary2 = Color.FromArgb(153, 153, 204);

    /// <summary>Blue 204,204,255 (Java <c>primary3</c>).</summary>
    public static readonly Color Primary3 = Color.FromArgb(204, 204, 255);

    /// <summary>Black (Java <c>secondary0</c>).</summary>
    public static readonly Color Secondary0 = Color.FromArgb(0, 0, 0);

    /// <summary>Grey 102,102,102 (Java <c>secondary1</c>).</summary>
    public static readonly Color Secondary1 = Color.FromArgb(102, 102, 102);

    /// <summary>Grey 153,153,153 (Java <c>secondary2</c>).</summary>
    public static readonly Color Secondary2 = Color.FromArgb(153, 153, 153);

    /// <summary>Blue-grey window body 205,215,231 (Java <c>secondary3</c>).</summary>
    public static readonly Color Secondary3 = Color.FromArgb(205, 215, 231);

    /// <summary>White 255,255,255 (Java <c>secondary4</c>).</summary>
    public static readonly Color Secondary4 = Color.FromArgb(255, 255, 255);

    /// <summary>Black (Java <c>black</c>).</summary>
    public static readonly Color Black = Color.FromArgb(0, 0, 0);

    /// <summary>White (Java <c>white</c>).</summary>
    public static readonly Color White = Color.FromArgb(255, 255, 255);

    /// <summary>Background of mandatory fields 224,224,255 (Java <c>mandatory</c>).</summary>
    public static readonly Color Mandatory = Color.FromArgb(224, 224, 255);

    /// <summary>Background of fields in error 255,204,204 (Java <c>error</c>).</summary>
    public static readonly Color Error = Color.FromArgb(255, 204, 204);

    /// <summary>Background of inactive fields 234,234,234 (Java <c>inactive</c>).</summary>
    public static readonly Color Inactive = Color.FromArgb(234, 234, 234);

    /// <summary>Background of info fields 253,237,207 (Java <c>info</c>).</summary>
    public static readonly Color Info = Color.FromArgb(253, 237, 207);

    /// <summary>Foreground of OK text 51,51,102 (Java <c>txt_ok</c>).</summary>
    public static readonly Color TextOk = Color.FromArgb(51, 51, 102);

    /// <summary>Foreground of error text 204,0,0 (Java <c>txt_error</c>).</summary>
    public static readonly Color TextError = Color.FromArgb(204, 0, 0);
}
