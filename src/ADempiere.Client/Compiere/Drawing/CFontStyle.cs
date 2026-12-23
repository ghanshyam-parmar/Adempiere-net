namespace Compiere.Drawing;

/// <summary>
/// Font style flags of a <see cref="CFont"/> (the portable counterpart of <c>java.awt.Font</c>'s style flags).
/// </summary>
/// <remarks>
/// <para>
/// UI platform independence: the ported painters must not depend on <c>System.Drawing.Font</c> (WinForms only) nor on
/// Avalonia's <c>Typeface</c>, so fonts travel through this enum plus <see cref="CFont"/> and each back end maps them to its
/// own font type (WinForms' <c>Font</c>, Avalonia's <c>Typeface</c> + size).
/// </para>
/// <para>
/// The values mirror <c>java.awt.Font.PLAIN/BOLD/ITALIC</c> so Java's bit arithmetic (<c>style &amp; Font.BOLD</c>) keeps
/// working on the ported code.
/// </para>
/// </remarks>
[Flags]
public enum CFontStyle
{
    /// <summary>Plain text (Java <c>Font.PLAIN</c>).</summary>
    Regular = 0,

    /// <summary>Bold text (Java <c>Font.BOLD</c>).</summary>
    Bold = 1,

    /// <summary>Italic text (Java <c>Font.ITALIC</c>).</summary>
    Italic = 2,

    /// <summary>Underlined text (no Java <c>Font</c> flag; carried for completeness).</summary>
    Underline = 4,

    /// <summary>Struck-through text (no Java <c>Font</c> flag; carried for completeness).</summary>
    Strikeout = 8,
}
