using Compiere.Swing;

namespace Compiere.Plaf;

/// <summary>
/// A higher-contrast theme: black lines, white background, no grey. Port of <c>org.compiere.plaf.ContrastTheme</c>.
/// </summary>
/// <remarks>
/// <para>Java extends the JDK <c>DefaultMetalTheme</c>; the port derives from <see cref="CompiereTheme"/> (the port's theme
/// type) and overrides the same accessors. <c>ColorUIResource</c> is <see cref="Color"/>.</para>
/// <para><b>Border substitution:</b> <c>LineBorder</c>/<c>BorderUIResource</c>/<c>CompoundBorder</c> have no WinForms
/// counterpart, so the table stores the line as a <see cref="Pen"/>; the consumer translates it to a control border and
/// padding. The keys and their values are otherwise exactly Java's.</para>
/// </remarks>
public class ContrastTheme : CompiereTheme
{
    private readonly Color m_primary1 = Color.FromArgb(0, 0, 0);
    private readonly Color m_primary2 = Color.FromArgb(204, 204, 204);
    private readonly Color m_primary3 = Color.FromArgb(255, 255, 255);
    private readonly Color m_primaryHighlight = Color.FromArgb(102, 102, 102);
    private readonly Color m_secondary2 = Color.FromArgb(204, 204, 204);
    private readonly Color m_secondary3 = Color.FromArgb(255, 255, 255);

    /// <summary>The theme name (Java <c>getName</c>).</summary>
    /// <returns>"Contrast".</returns>
    public override string GetName() => "Contrast";

    /// <summary>Primary 1 (Java <c>getPrimary1</c>).</summary>
    /// <returns>the colour.</returns>
    public override Color GetPrimary1() => m_primary1;

    /// <summary>Primary 2 (Java <c>getPrimary2</c>).</summary>
    /// <returns>the colour.</returns>
    public override Color GetPrimary2() => m_primary2;

    /// <summary>Primary 3 (Java <c>getPrimary3</c>).</summary>
    /// <returns>the colour.</returns>
    public override Color GetPrimary3() => m_primary3;

    /// <summary>Primary control highlight (Java <c>getPrimaryControlHighlight</c>).</summary>
    /// <returns>the colour.</returns>
    public override Color GetPrimaryControlHighlight() => m_primaryHighlight;

    /// <summary>Secondary 2 (Java <c>getSecondary2</c>).</summary>
    /// <returns>the colour.</returns>
    public override Color GetSecondary2() => m_secondary2;

    /// <summary>Secondary 3 (Java <c>getSecondary3</c>).</summary>
    /// <returns>the colour.</returns>
    public override Color GetSecondary3() => m_secondary3;

    /// <summary>Control highlight; Java returns <c>super.getSecondary3()</c>.</summary>
    /// <returns>the colour.</returns>
    public override Color GetControlHighlight() => base.GetSecondary3();

    /// <summary>Focus colour; Java returns black.</summary>
    /// <returns>the colour.</returns>
    public override Color GetFocusColor() => GetBlack();

    /// <summary>Text highlight colour; Java returns black.</summary>
    /// <returns>the colour.</returns>
    public override Color GetTextHighlightColor() => GetBlack();

    /// <summary>Highlighted text colour; Java returns white.</summary>
    /// <returns>the colour.</returns>
    public override Color GetHighlightedTextColor() => GetWhite();

    /// <summary>Menu selected background; Java returns black.</summary>
    /// <returns>the colour.</returns>
    public override Color GetMenuSelectedBackground() => GetBlack();

    /// <summary>Menu selected foreground; Java returns white.</summary>
    /// <returns>the colour.</returns>
    public override Color GetMenuSelectedForeground() => GetWhite();

    /// <summary>Accelerator foreground; Java returns black.</summary>
    /// <returns>the colour.</returns>
    public Color GetAcceleratorForeground() => GetBlack();

    /// <summary>Selected accelerator foreground; Java returns white.</summary>
    /// <returns>the colour.</returns>
    public Color GetAcceleratorSelectedForeground() => GetWhite();

    /// <summary>
    /// Publishes the contrast borders and option-pane colours (Java <c>addCustomEntriesToTable</c>).
    /// </summary>
    /// <param name="table">the table.</param>
    public override void AddCustomEntriesToTable(UIDefaults table)
    {
        ArgumentNullException.ThrowIfNull(table);
        base.AddCustomEntriesToTable(table);

        var blackLineBorder = new Pen(GetBlack());
        var whiteLineBorder = new Pen(GetWhite());
        //
        var textBorder = blackLineBorder;

        //	Java: table.putDefaults(Object[]).
        table.PutDefaults(
            "ToolTip.border", blackLineBorder,
            "TitledBorder.border", blackLineBorder,
            "TextField.border", textBorder,
            "PasswordField.border", textBorder,
            "TextArea.border", textBorder,
            "TextPane.border", textBorder,
            "EditorPane.border", textBorder,
            //
            "ComboBox.background", GetWindowBackground(),
            "ComboBox.foreground", GetTextOk(),
            "ComboBox.selectionBackground", GetTextHighlightColor(),
            "ComboBox.selectionForeground", GetHighlightedTextColor(),
            "ProgressBar.foreground", GetTextOk(),
            "ProgressBar.background", GetWindowBackground(),
            "ProgressBar.selectionForeground", GetWindowBackground(),
            "ProgressBar.selectionBackground", GetTextOk(),
            "OptionPane.errorDialog.border.background", GetPrimary1(),
            "OptionPane.errorDialog.titlePane.foreground", GetPrimary3(),
            "OptionPane.errorDialog.titlePane.background", GetPrimary1(),
            "OptionPane.errorDialog.titlePane.shadow", GetPrimary2(),
            "OptionPane.questionDialog.border.background", GetPrimary1(),
            "OptionPane.questionDialog.titlePane.foreground", GetPrimary3(),
            "OptionPane.questionDialog.titlePane.background", GetPrimary1(),
            "OptionPane.questionDialog.titlePane.shadow", GetPrimary2(),
            "OptionPane.warningDialog.border.background", GetPrimary1(),
            "OptionPane.warningDialog.titlePane.foreground", GetPrimary3(),
            "OptionPane.warningDialog.titlePane.background", GetPrimary1(),
            "OptionPane.warningDialog.titlePane.shadow", GetPrimary2());
        _ = whiteLineBorder;
    }

    /// <summary>The window background: Java's <c>DefaultMetalTheme.getWindowBackground()</c> is secondary 3.</summary>
    /// <returns>the colour.</returns>
    public override Color GetWindowBackground() => GetSecondary3();}
