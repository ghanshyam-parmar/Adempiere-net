using System.Diagnostics.CodeAnalysis;

namespace Compiere.Swing;

/// <summary>
/// Adempiere check-box menu item. Port of <c>org.compiere.swing.CCheckBoxMenuItem</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>JCheckBoxMenuItem</c> and only overrides <c>setText</c> to extract the <c>&amp;</c> mnemonic and
/// default the component name. The port keeps the same class, constructors and <see cref="SetText"/> behaviour on a
/// <see cref="ToolStripMenuItem"/> with <see cref="ToolStripMenuItem.CheckOnClick"/>, the WinForms equivalent of a
/// check-box menu item.</para>
/// <para><b>Documented substitutions:</b> <c>isSelected</c>/<c>setSelected</c> → <see cref="ToolStripMenuItem.Checked"/>;
/// <c>setMnemonic</c> → the stored character (WinForms shows it through the <c>&amp;</c> prefix in
/// <see cref="ToolStripItem.Text"/>); the Java <c>Action</c> constructor has no counterpart and is not carried over (the
/// <see cref="AppsAction"/> menu factory in this port creates the item and wires its click).</para>
/// </remarks>
public class CCheckBoxMenuItem : ToolStripMenuItem
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 6701152155152356260L;

    private char m_mnemonic;

    /// <summary>Creates an empty check-box menu item (Java <c>CCheckBoxMenuItem()</c>).</summary>
    public CCheckBoxMenuItem()
    {
        CheckOnClick = true;
    }

    /// <summary>Creates a check-box menu item with an icon (Java <c>CCheckBoxMenuItem(Icon)</c>).</summary>
    /// <param name="icon">the icon.</param>
    public CCheckBoxMenuItem(Image? icon)
        : base(string.Empty, icon)
    {
        CheckOnClick = true;
    }

    /// <summary>Creates a check-box menu item with text (Java <c>CCheckBoxMenuItem(String)</c>).</summary>
    /// <param name="text">the text.</param>
    public CCheckBoxMenuItem(string? text)
    {
        CheckOnClick = true;
        SetText(text);
    }

    /// <summary>Creates a check-box menu item with text and an icon (Java <c>CCheckBoxMenuItem(String, Icon)</c>).</summary>
    /// <param name="text">the text.</param>
    /// <param name="icon">the icon.</param>
    public CCheckBoxMenuItem(string? text, Image? icon)
        : base(text, icon)
    {
        CheckOnClick = true;
        SetText(text);
    }

    /// <summary>Creates a check-box menu item with text and selection state (Java <c>CCheckBoxMenuItem(String, boolean)</c>).</summary>
    /// <param name="text">the text.</param>
    /// <param name="selected">the initial state.</param>
    public CCheckBoxMenuItem(string? text, bool selected)
        : this(text)
    {
        Checked = selected;
    }

    /// <summary>Creates a check-box menu item with text, icon and selection state (Java
    /// <c>CCheckBoxMenuItem(String, Icon, boolean)</c>).</summary>
    /// <param name="text">the text.</param>
    /// <param name="icon">the icon.</param>
    /// <param name="selected">the initial state.</param>
    public CCheckBoxMenuItem(string? text, Image? icon, bool selected)
        : this(text, icon)
    {
        Checked = selected;
    }

    /// <summary>Sets the mnemonic character (Java <c>setMnemonic</c>).</summary>
    /// <param name="mnemonic">the character.</param>
    public void SetMnemonic(char mnemonic) => m_mnemonic = mnemonic;

    /// <summary>The mnemonic character, or <c>\0</c> (Java <c>getMnemonic</c> as a key code).</summary>
    /// <returns>the character.</returns>
    public char GetMnemonic() => m_mnemonic;

    /// <summary>
    /// Sets the text, extracting the <c>&amp;</c> mnemonic marker (Java <c>setText</c>).
    /// </summary>
    /// <param name="text">the text.</param>
    public void SetText(string? text)
    {
        if (text is null)
        {
            Text = string.Empty;
            return;
        }

        var position = text.IndexOf('&', StringComparison.Ordinal);
        if (position != -1 && text.Length > position + 1)
        {
            //	We have a mnemonic - creates ALT-_.
            var mnemonic = char.ToUpperInvariant(text[position + 1]);
            if (mnemonic != ' ')
            {
                SetMnemonic(mnemonic);
                text = text.Remove(position, 1);
            }
        }

        Text = text;
        if (Name is null || Name.Length == 0)
        {
            Name = text;
        }
    }
}
