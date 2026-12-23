namespace Compiere.Swing;

/// <summary>
/// Factory for the standard borders. Port of <c>javax.swing.BorderFactory</c>.
/// </summary>
/// <remarks>
/// The factory methods and the border model are kept; a Swing <c>Insets</c> is a <see cref="Padding"/>. Borders are applied
/// to the ported controls with <c>SetBorder</c> (see <see cref="BorderSupport"/>).
/// </remarks>
public static class BorderFactory
{
    /// <summary>Creates an empty border (Java <c>createEmptyBorder()</c>).</summary>
    /// <returns>the border.</returns>
    public static Border CreateEmptyBorder() => new EmptyBorder(Padding.Empty);

    /// <summary>Creates an empty border with one inset (Java <c>createEmptyBorder(int)</c>).</summary>
    /// <param name="border">the inset.</param>
    /// <returns>the border.</returns>
    public static Border CreateEmptyBorder(int border) => new EmptyBorder(border);

    /// <summary>Creates an empty border (Java <c>createEmptyBorder(int, int, int, int)</c>).</summary>
    /// <param name="top">top inset.</param>
    /// <param name="left">left inset.</param>
    /// <param name="bottom">bottom inset.</param>
    /// <param name="right">right inset.</param>
    /// <returns>the border.</returns>
    public static Border CreateEmptyBorder(int top, int left, int bottom, int right)
        => new EmptyBorder(top, left, bottom, right);

    /// <summary>Creates an empty border from padding (Java <c>createEmptyBorder(Insets)</c>).</summary>
    /// <param name="insets">the insets.</param>
    /// <returns>the border.</returns>
    public static Border CreateEmptyBorder(Padding insets) => new EmptyBorder(insets);

    /// <summary>Creates a line border (Java <c>createLineBorder(Color)</c>).</summary>
    /// <param name="color">the colour.</param>
    /// <returns>the border.</returns>
    public static Border CreateLineBorder(Color color) => new LineBorder(color);

    /// <summary>Creates a line border with a thickness (Java <c>createLineBorder(Color, int)</c>).</summary>
    /// <param name="color">the colour.</param>
    /// <param name="thickness">the thickness.</param>
    /// <returns>the border.</returns>
    public static Border CreateLineBorder(Color color, int thickness) => new LineBorder(color, thickness);

    /// <summary>Creates a rounded line border (Java <c>createLineBorder(Color, int, boolean)</c>).</summary>
    /// <param name="color">the colour.</param>
    /// <param name="thickness">the thickness.</param>
    /// <param name="rounded">whether corners are rounded.</param>
    /// <returns>the border.</returns>
    public static Border CreateLineBorder(Color color, int thickness, bool rounded)
        => new LineBorder(color, thickness, rounded);

    /// <summary>Creates a raised bevel border (Java <c>createRaisedBevelBorder()</c>).</summary>
    /// <returns>the border.</returns>
    public static Border CreateRaisedBevelBorder() => new BevelBorder(BevelBorder.RAISED);

    /// <summary>Creates a lowered bevel border (Java <c>createLoweredBevelBorder()</c>).</summary>
    /// <returns>the border.</returns>
    public static Border CreateLoweredBevelBorder() => new BevelBorder(BevelBorder.LOWERED);

    /// <summary>Creates a bevel border (Java <c>createBevelBorder(int)</c>).</summary>
    /// <param name="type">the bevel type.</param>
    /// <returns>the border.</returns>
    public static Border CreateBevelBorder(int type) => new BevelBorder(type);

    /// <summary>Creates a bevel border with colours (Java <c>createBevelBorder(int, Color, Color)</c>).</summary>
    /// <param name="type">the bevel type.</param>
    /// <param name="highlight">the highlight colour.</param>
    /// <param name="shadow">the shadow colour.</param>
    /// <returns>the border.</returns>
    public static Border CreateBevelBorder(int type, Color highlight, Color shadow)
        => new BevelBorder(type, highlight, shadow);

    /// <summary>Creates a compound border (Java <c>createCompoundBorder()</c>).</summary>
    /// <returns>the border.</returns>
    public static Border CreateCompoundBorder() => new CompoundBorder();

    /// <summary>Creates a compound border (Java <c>createCompoundBorder(Border, Border)</c>).</summary>
    /// <param name="outsideBorder">the outer border.</param>
    /// <param name="insideBorder">the inner border.</param>
    /// <returns>the border.</returns>
    public static Border CreateCompoundBorder(Border? outsideBorder, Border? insideBorder)
        => new CompoundBorder(outsideBorder, insideBorder);

    /// <summary>Creates an empty titled border (Java <c>createTitledBorder(String)</c>).</summary>
    /// <param name="title">the title.</param>
    /// <returns>the border.</returns>
    public static TitledBorder CreateTitledBorder(string? title) => new(title);

    /// <summary>Creates a titled border around another border (Java <c>createTitledBorder(Border, String)</c>).</summary>
    /// <param name="border">the wrapped border.</param>
    /// <param name="title">the title.</param>
    /// <returns>the border.</returns>
    public static TitledBorder CreateTitledBorder(Border? border, string? title) => new(border, title);

    /// <summary>Creates a fully specified titled border (Java <c>createTitledBorder(Border, String, int, int)</c>).</summary>
    /// <param name="border">the wrapped border.</param>
    /// <param name="title">the title.</param>
    /// <param name="titleJustification">the justification.</param>
    /// <param name="titlePosition">the position.</param>
    /// <returns>the border.</returns>
    public static TitledBorder CreateTitledBorder(Border? border, string? title, int titleJustification,
        int titlePosition)
        => new(border, title, titleJustification, titlePosition, null, null);

    /// <summary>Creates a matte border (Java <c>createMatteBorder(int, int, int, int, Color)</c>).</summary>
    /// <param name="top">top inset.</param>
    /// <param name="left">left inset.</param>
    /// <param name="bottom">bottom inset.</param>
    /// <param name="right">right inset.</param>
    /// <param name="color">the colour.</param>
    /// <returns>the border.</returns>
    public static Border CreateMatteBorder(int top, int left, int bottom, int right, Color color)
        => new MatteBorder(top, left, bottom, right, color);

    /// <summary>Creates an image matte border (Java <c>createMatteBorder(int, int, int, int, Icon)</c>).</summary>
    /// <param name="top">top inset.</param>
    /// <param name="left">left inset.</param>
    /// <param name="bottom">bottom inset.</param>
    /// <param name="right">right inset.</param>
    /// <param name="tileIcon">the tile image.</param>
    /// <returns>the border.</returns>
    public static Border CreateMatteBorder(int top, int left, int bottom, int right, Image tileIcon)
        => new MatteBorder(top, left, bottom, right, tileIcon);

    /// <summary>Creates an etched border (Java <c>createEtchedBorder()</c>).</summary>
    /// <returns>the border.</returns>
    public static Border CreateEtchedBorder() => new BevelBorder(BevelBorder.LOWERED);

    /// <summary>Creates an etched border with colours (Java <c>createEtchedBorder(Color, Color)</c>).</summary>
    /// <param name="highlight">the highlight colour.</param>
    /// <param name="shadow">the shadow colour.</param>
    /// <returns>the border.</returns>
    public static Border CreateEtchedBorder(Color highlight, Color shadow)
        => new BevelBorder(BevelBorder.LOWERED, highlight, shadow);
}
