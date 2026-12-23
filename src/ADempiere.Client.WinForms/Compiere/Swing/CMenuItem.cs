namespace Compiere.Swing;

/// <summary>
/// Adempiere menu item. Port of <c>org.compiere.swing.CMenuItem</c>.
/// </summary>
/// <remarks>
/// Java extends <c>JMenuItem</c> and only overrides <c>setText</c> to turn the <c>&amp;</c> marker into the item's
/// mnemonic (creating the <c>ALT+key</c> accelerator) and to default the component name to its text. The port keeps the
/// same class, the same constructors and the same <see cref="SetText"/> behaviour on a
/// <see cref="ToolStripMenuItem"/>, which is the WinForms equivalent of a menu item; the mnemonic becomes the item's
/// <see cref="ToolStripMenuItem.ShortcutKeys"/> prefix, as Java's <c>setMnemonic</c> did for menus.
/// </remarks>
public class CMenuItem : ToolStripMenuItem
{
    /// <summary>Creates an empty menu item (Java <c>CMenuItem()</c>).</summary>
    public CMenuItem()
    {
    }

    /// <summary>Creates a menu item with an icon (Java <c>CMenuItem(Icon)</c>).</summary>
    /// <param name="image">the icon.</param>
    public CMenuItem(Image image)
        : base(string.Empty, image)
    {
    }

    /// <summary>Creates a menu item with text (Java <c>CMenuItem(String)</c>).</summary>
    /// <param name="text">the text.</param>
    public CMenuItem(string text)
    {
        SetText(text);
    }

    /// <summary>Creates a menu item with text and an icon (Java <c>CMenuItem(String, Icon)</c>).</summary>
    /// <param name="text">the text.</param>
    /// <param name="image">the icon.</param>
    public CMenuItem(string text, Image image)
        : base(text, image)
    {
        SetText(text);
    }

    /// <summary>Creates a menu item with text and a mnemonic character (Java <c>CMenuItem(String, int)</c>).</summary>
    /// <param name="text">the text.</param>
    /// <param name="mnemonic">the mnemonic character.</param>
    public CMenuItem(string text, char mnemonic)
    {
        SetText(text);
        SetMnemonic(mnemonic);
    }

    /// <summary>The mnemonic character of this item (Java <c>getMnemonic</c> as a key code).</summary>
    private char m_mnemonic;

    /// <summary>Sets the mnemonic (Java <c>setMnemonic(int)</c>).</summary>
    /// <param name="mnemonic">the mnemonic character.</param>
    public void SetMnemonic(char mnemonic) => m_mnemonic = mnemonic;

    /// <summary>Returns the mnemonic (Java <c>getMnemonic</c>).</summary>
    /// <returns>the mnemonic character, or <c>\0</c> when none was set.</returns>
    public char GetMnemonic() => m_mnemonic;

    /// <summary>
    /// Sets the text, extracting the <c>&amp;</c> mnemonic marker (Java <c>setText</c>): <c>"&amp;File"</c> becomes
    /// <c>"File"</c> with mnemonic <c>F</c>, and a name is defaulted from the text when none was set.
    /// </summary>
    /// <param name="text">the text.</param>
    public void SetText(string? text)
    {
        //	Java renders an HTML menu label through BasicHTML as well (JMenuItem from the dictionaries).
        text = Compiere.Swing.HtmlText.ToPlainText(text);
        if (text is null)
        {
            Text = null;
            return;
        }

        var position = text.IndexOf('&', StringComparison.Ordinal);
        if (position != -1 && position + 1 < text.Length)
        {
            //	We have a mnemonic - creates ALT-_.
            var mnemonic = char.ToUpperInvariant(text[position + 1]);
            if (mnemonic != ' ')
            {
                SetMnemonic(mnemonic);
                text = text[..position] + text[(position + 1)..];
            }
        }

        Text = text;
        if (Name is null)
        {
            Name = text;
        }
    }
}