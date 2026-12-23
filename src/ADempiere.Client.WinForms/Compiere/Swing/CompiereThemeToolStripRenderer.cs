using System.Drawing;
using System.Windows.Forms;

namespace Compiere.Swing;

/// <summary>
/// Tool/menu/status-strip renderer that paints the WinForms chrome with the <b>active theme's</b> colours.
/// </summary>
/// <remarks>
/// <para>
/// Swing's Metal/Compiere look-and-feel paints menu bars, tool bars and popup menus with the theme's control colours and
/// the selection colours. WinForms ToolStrips use a system colour table that ignores the theme, so the port needs a
/// renderer; every colour here is read from <see cref="UIManager"/> (the same table Java's L&amp;F fills), so the
/// strip follows whatever theme the look-and-feel installs - nothing is hard-coded per control.
/// </para>
/// <para>
/// Applied by <see cref="UIManager.ApplyControlDefaults"/> to every <see cref="ToolStrip"/>.
/// </para>
/// </remarks>
public sealed class CompiereThemeToolStripRenderer : ToolStripProfessionalRenderer
{
    /// <summary>Creates the renderer with a colour table backed by the UIManager theme defaults.</summary>
    public CompiereThemeToolStripRenderer()
        : base(new ThemeColorTable())
    {
        RoundedEdges = false;
    }

    /// <summary>
    /// Paints the background of a menu bar through the ported <see cref="Compiere.Plaf.CompiereMenuBarUI"/> (Java's
    /// <c>JMenuBar</c> UI paints the Compiere background); toolbars and status strips keep the theme colour table.
    /// </summary>
    /// <param name="e">the render arguments.</param>
    protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        if (e.ToolStrip is MenuStrip menuBar)
        {
            Compiere.Plaf.CompiereMenuBarUI.CreateUI(menuBar).Update(e.Graphics, menuBar);
            return;
        }

        base.OnRenderToolStripBackground(e);
    }

    /// <summary>Colour table whose entries resolve the theme's UIManager defaults.</summary>
    private sealed class ThemeColorTable : ProfessionalColorTable
    {
        private static Color Theme(string key, Color fallback) => UIManager.GetColor(key) ?? fallback;

        private static Color Control => Theme("control", SystemColors.Control);

        private static Color ControlHighlight => Theme("controlHighlight", SystemColors.ControlLight);

        private static Color Highlight => Theme("textHighlight", SystemColors.Highlight);

        private static Color ControlShadow => Theme("controlShadow", SystemColors.ControlDark);

        private static Color ControlDarkShadow => Theme("controlDarkShadow", SystemColors.ControlDarkDark);


        /// <inheritdoc />
        public override Color ToolStripGradientBegin => Control;

        /// <inheritdoc />
        public override Color ToolStripGradientMiddle => Control;

        /// <inheritdoc />
        public override Color ToolStripGradientEnd => Control;

        /// <inheritdoc />
        public override Color MenuStripGradientBegin => ControlHighlight;

        /// <inheritdoc />
        public override Color MenuStripGradientEnd => Control;

        /// <inheritdoc />
        public override Color StatusStripGradientBegin => Control;

        /// <inheritdoc />
        public override Color StatusStripGradientEnd => Control;

        /// <inheritdoc />
        public override Color ToolStripDropDownBackground => Control;

        /// <inheritdoc />
        public override Color ImageMarginGradientBegin => Control;

        /// <inheritdoc />
        public override Color ImageMarginGradientMiddle => Control;

        /// <inheritdoc />
        public override Color ImageMarginGradientEnd => Control;

        /// <inheritdoc />
        public override Color MenuItemSelected => Highlight;

        /// <inheritdoc />
        public override Color MenuItemSelectedGradientBegin => Highlight;

        /// <inheritdoc />
        public override Color MenuItemSelectedGradientEnd => Highlight;

        /// <inheritdoc />
        public override Color MenuItemPressedGradientBegin => Highlight;

        /// <inheritdoc />
        public override Color MenuItemPressedGradientEnd => Highlight;

        /// <inheritdoc />
        public override Color ButtonSelectedHighlight => Highlight;

        /// <inheritdoc />
        public override Color ButtonSelectedGradientBegin => Highlight;

        /// <inheritdoc />
        public override Color ButtonSelectedGradientEnd => Highlight;

        /// <inheritdoc />
        public override Color ButtonPressedGradientBegin => Highlight;

        /// <inheritdoc />
        public override Color ButtonPressedGradientEnd => Highlight;

        /// <inheritdoc />
        public override Color MenuBorder => ControlDarkShadow;

        /// <inheritdoc />
        public override Color MenuItemBorder => ControlDarkShadow;

        /// <inheritdoc />
        public override Color SeparatorDark => ControlShadow;

        /// <inheritdoc />
        public override Color SeparatorLight => ControlHighlight;

        /// <inheritdoc />
        public override Color ToolStripBorder => ControlShadow;

        /// <inheritdoc />
        public override Color GripDark => ControlDarkShadow;

        /// <inheritdoc />
        public override Color GripLight => ControlHighlight;

        /// <inheritdoc />
        public override Color CheckBackground => Control;

        /// <inheritdoc />
        public override Color CheckSelectedBackground => Highlight;

        /// <inheritdoc />
        public override Color CheckPressedBackground => Highlight;

    }
}
