using System.Drawing.Drawing2D;
using Compiere.Swing;

namespace Adempiere.Plaf;

/// <summary>
/// Adempiere task-pane UI: the pane border that paints the group's title band with a gradient (or a flat grey for a special
/// group), keeps the rounded corners and paints the expanded/collapsed controls. Port of
/// <c>org.adempiere.plaf.AdempiereTaskPaneUI</c>.
/// </summary>
/// <remarks>
/// <para>Java extends the SwingX <c>BasicTaskPaneUI</c> and overrides <c>createPaneBorder()</c> (to return the Adempiere
/// border), <c>update(Graphics, JComponent)</c> (to paint the pane background but keep the rounded corners) and, in the
/// nested <c>AdempierePaneBorder</c>, the title background, the expanded-controls painting and
/// <c>isMouseOverBorder()</c>. SwingX's <c>JXTaskPane</c> and <c>BasicTaskPaneUI</c> are <b>not</b> ported and WinForms has no
/// UI-delegate layer (see <c>Compiere.Plaf.CompiereLookAndFeel</c>), so the port keeps the class as the task pane's
/// <b>rendering helper</b>: the same colours, the same geometry and the same order of painting, run by the caller (for
/// example from a <see cref="Control.Paint"/> handler with <c>ui.Update(e.Graphics, group)</c>).</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>BasicTaskPaneUI</c>/<c>ComponentUI</c> → no counterpart (no fake base type); the class derives from nothing.
/// <c>createUI(JComponent)</c> returns a new instance, as in Java.</item>
/// <item><c>JXTaskPane</c> → <see cref="Control"/>: the port's task-pane group is the control the helper paints. The
/// SwingX-only state the Java code reads is carried as follows: <c>group.getWidth()</c> → <see cref="Control.Width"/>;
/// <c>group.isSpecial()</c> → <see cref="IsSpecial"/> (the SwingX flag stored in <see cref="ClientProperties"/> under
/// <see cref="SPECIAL_KEY"/>, because a WinForms control has no such property; set it with <see cref="SetSpecial"/>);
/// <c>getTitleHeight(group)</c>/<c>getRoundHeight()</c> → the protected helpers below (SwingX's own implementations belong to
/// the unported base class — the port reproduces their role: the title band is the font height plus padding, the corner
/// radius is SwingX's default of 5).</item>
/// <item><c>Graphics2D</c> → <see cref="Graphics"/>; <c>GradientPaint</c> → <see cref="LinearGradientBrush"/>;
/// <c>ColorUIResource</c> → <see cref="Color"/>; <c>RenderingHints</c> (colour rendering, interpolation, rendering quality,
/// anti-aliasing) → <see cref="Graphics.SmoothingMode"/>, <see cref="Graphics.InterpolationMode"/> and
/// <see cref="Graphics.PixelOffsetMode"/> on the port's <see cref="Graphics"/> (the same quality switches).</item>
/// <item><c>Border</c>/<c>Border.paintBorder</c> → the ported <see cref="Border"/> and
/// <see cref="Border.PaintBorder"/>; the SwingX <c>PaneBorder</c> base is reproduced locally (see
/// <see cref="PaneBorder"/>).</item>
/// <item><c>update</c>: Java's <c>paint(g, c)</c> at the end is the base-class painting (the pane's contents and the border);
/// in the port the content is painted by the WinForms control and the border by <see cref="AdempierePaneBorder"/>, so
/// <see cref="Paint"/> documents that half.</item>
/// <item>Java's <c>paintOvalAroundControls</c>/<c>paintChevronControls</c>/<c>getPaintColor</c> are inherited from SwingX and
/// are reproduced by <see cref="PaneBorder"/> with the same roles and coordinates (a translucent oval behind the controls
/// and the chevron arrow); the exact SwingX vector geometry is not in the Java source of this class, so the port's shapes
/// are the standard WinForms primitives at the same positions.</item>
/// </list>
/// </remarks>
public class AdempiereTaskPaneUI
{
    /// <summary>
    /// Client-property key under which the SwingX <c>JXTaskPane.isSpecial()</c> flag is carried (port-only; SwingX has no
    /// WinForms counterpart). Read it with <see cref="IsSpecial"/>, set it with <see cref="SetSpecial"/>.
    /// </summary>
    public const string SPECIAL_KEY = "TaskPaneSpecial";

    /// <summary>The background colour of the pane (Java <c>new ColorUIResource(251, 248, 241)</c>).</summary>
    private static readonly Color PaneBackground = Color.FromArgb(251, 248, 241);

    /// <summary>Creates the task-pane UI (Java <c>createUI(JComponent)</c>): a new instance, as in Java.</summary>
    /// <param name="c">the component (unused, as in Java).</param>
    /// <returns>a new UI.</returns>
    public static AdempiereTaskPaneUI CreateUI(Control c) => new();

    /// <summary>
    /// Creates the pane border (Java <c>createPaneBorder()</c>): the Adempiere border.
    /// </summary>
    /// <returns>the border.</returns>
    protected virtual Border CreatePaneBorder() => new AdempierePaneBorder();

    /// <summary>
    /// Paints the pane (Java <c>update(Graphics, JComponent)</c>): when the component is opaque the pane background is filled
    /// twice — the full height, then again from the round height down, so the rounded upper corners keep their
    /// transparency — and the pane is then painted.
    /// </summary>
    /// <param name="g">the graphics context, translated to the control origin (a paint event provides this).</param>
    /// <param name="c">the task-pane group being painted.</param>
    public void Update(Graphics g, Control c)
    {
        ArgumentNullException.ThrowIfNull(g);
        ArgumentNullException.ThrowIfNull(c);

        if (IsOpaque(c))
        {
            using var brush = new SolidBrush(PaneBackground);
            g.FillRectangle(brush, 0, 0, c.Width, c.Height);
            //	Java fills the same colour again from getRoundHeight() down; the effect is the rounded upper corners.
            var roundHeight = GetRoundHeight();
            g.FillRectangle(brush, 0, roundHeight, c.Width, c.Height - roundHeight);
        }

        //	Java: paint(g, c) — BasicTaskPaneUI.paint paints the pane; a WinForms control paints its own content, and the
        //	border is painted by the pane border (see Paint).
        Paint(g, c);
    }

    /// <summary>
    /// Paints the base pane (Java's <c>paint(g, c)</c> call at the end of <c>update</c>): the unported SwingX base paints the
    /// pane's contents and asks the border to paint itself. In the port the content belongs to the WinForms control and the
    /// border to <see cref="AdempierePaneBorder"/>, so this method is the documented seam: it does not double-paint the
    /// control, and a caller that owns the border paints it through <see cref="Border.PaintBorder"/>.
    /// </summary>
    /// <param name="g">the graphics context.</param>
    /// <param name="c">the task-pane group being painted.</param>
    public void Paint(Graphics g, Control c)
    {
        ArgumentNullException.ThrowIfNull(g);
        ArgumentNullException.ThrowIfNull(c);

        //	Java: BasicTaskPaneUI.paint(g, c) — the base class paints the group's content and its border. The content is
        //	the WinForms control's own rendering and the border is the PaneBorder (see CreatePaneBorder), so nothing is
        //	repainted here.
    }

    /// <summary>
    /// Whether the task pane is a special group (the SwingX <c>JXTaskPane.isSpecial()</c>, carried in
    /// <see cref="ClientProperties"/> under <see cref="SPECIAL_KEY"/>).
    /// </summary>
    /// <param name="group">the task-pane group.</param>
    /// <returns>the flag.</returns>
    public static bool IsSpecial(Control group)
    {
        ArgumentNullException.ThrowIfNull(group);
        return ClientProperties.Get(group, SPECIAL_KEY) is true;
    }

    /// <summary>Sets the special-group flag (port-only setter for the SwingX <c>JXTaskPane.setSpecial(boolean)</c>).</summary>
    /// <param name="group">the task-pane group.</param>
    /// <param name="special">the flag.</param>
    public static void SetSpecial(Control group, bool special)
    {
        ArgumentNullException.ThrowIfNull(group);
        if (special)
        {
            ClientProperties.Put(group, SPECIAL_KEY, true);
        }
        else
        {
            ClientProperties.Remove(group, SPECIAL_KEY);
        }
    }

    /// <summary>
    /// The title band height of a group (SwingX <c>getTitleHeight(Component)</c>): the font height plus the port's vertical
    /// title padding.
    /// </summary>
    /// <param name="group">the group.</param>
    /// <returns>the height in pixels.</returns>
    protected int GetTitleHeight(Control group)
    {
        ArgumentNullException.ThrowIfNull(group);
        return group.Font.Height + 8;
    }

    /// <summary>The corner radius of the pane (SwingX <c>getRoundHeight()</c>, whose default is 5).</summary>
    /// <returns>the radius in pixels.</returns>
    protected int GetRoundHeight() => 5;

    /// <summary>
    /// Whether the control paints its own background (Java <c>JComponent.isOpaque()</c>): the port represents Swing's opaque
    /// flag as a non-transparent <see cref="Control.BackColor"/>.
    /// </summary>
    /// <param name="c">the control.</param>
    /// <returns><see langword="true"/> when the background is not transparent.</returns>
    private static bool IsOpaque(Control c) => c.BackColor != Color.Transparent;

    /// <summary>
    /// The Adempiere pane border: paints the title band and the expanded/collapsed controls of a task-pane group. Port of the
    /// Java inner class <c>AdempiereTaskPaneUI.AdempierePaneBorder</c>; its base (SwingX
    /// <c>BasicTaskPaneUI.PaneBorder</c>) is reproduced locally by <see cref="PaneBorder"/> because SwingX is not ported.
    /// </summary>
    public class AdempierePaneBorder : PaneBorder
    {
        /// <summary>
        /// Paints the title background (Java <c>paintTitleBackground(JXTaskPane, Graphics)</c>): a flat grey for a special
        /// group, a vertical gradient from (241, 239, 222) to (251, 248, 241) otherwise, with the rounded upper corners
        /// kept; then the title band's outline and its bottom line are drawn inside a clip of the title band.
        /// </summary>
        /// <param name="group">the task-pane group.</param>
        /// <param name="g">the graphics.</param>
        protected override void PaintTitleBackground(Control group, Graphics g)
        {
            ArgumentNullException.ThrowIfNull(group);
            ArgumentNullException.ThrowIfNull(g);

            var roundHeight = GetRoundHeight();
            var titleHeight = GetTitleHeight(group);

            if (IsSpecial(group))
            {
                using var brush = new SolidBrush(PaneBackground);
                FillRoundRect(g, brush, group.Width, roundHeight * 2, roundHeight);
                g.FillRectangle(brush, 0, roundHeight, group.Width, titleHeight - roundHeight);
            }
            else
            {
                //	Java: GradientPaint(0,0) (241,239,222) → (0, getTitleHeight) (251,248,241), rendered with the quality
                //	hints the class sets (colour rendering, bilinear interpolation, rendering quality).
                var oldSmoothingMode = g.SmoothingMode;
                var oldInterpolationMode = g.InterpolationMode;
                var oldPixelOffsetMode = g.PixelOffsetMode;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                try
                {
                    using var gradient = new LinearGradientBrush(
                        new Point(0, 0),
                        new Point(0, Math.Max(1, titleHeight)),
                        Color.FromArgb(241, 239, 222),
                        PaneBackground);
                    FillRoundRect(g, gradient, group.Width, roundHeight * 2, roundHeight);
                    g.FillRectangle(gradient, 0, roundHeight, group.Width, titleHeight - roundHeight);
                }
                finally
                {
                    g.SmoothingMode = oldSmoothingMode;
                    g.InterpolationMode = oldInterpolationMode;
                    g.PixelOffsetMode = oldPixelOffsetMode;
                }
            }

            //	Java: clip to the title band, draw the round outline and the bottom line, restore the clip.
            var oldClip = g.Clip;
            g.SetClip(new Rectangle(0, 0, group.Width, titleHeight));
            try
            {
                using var borderPen = new Pen(BorderColor);
                DrawRoundRect(g, borderPen, group.Width - 1, titleHeight + roundHeight, roundHeight);
                g.DrawLine(borderPen, 0, titleHeight - 1, group.Width, titleHeight - 1);
            }
            finally
            {
                g.Clip = oldClip;
            }
        }

        /// <summary>
        /// Paints the expanded/collapsed controls (Java <c>paintExpandedControls(JXTaskPane, Graphics, x, y, width,
        /// height)</c>): anti-aliased, first the oval around the controls, then the chevron in the paint colour.
        /// </summary>
        /// <param name="group">the task-pane group.</param>
        /// <param name="g">the graphics.</param>
        /// <param name="x">the x position of the controls.</param>
        /// <param name="y">the y position of the controls.</param>
        /// <param name="width">the width of the controls.</param>
        /// <param name="height">the height of the controls.</param>
        protected override void PaintExpandedControls(Control group, Graphics g, int x, int y, int width, int height)
        {
            ArgumentNullException.ThrowIfNull(group);
            ArgumentNullException.ThrowIfNull(g);

            var oldSmoothingMode = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            try
            {
                PaintOvalAroundControls(group, g, x, y, width, height);
                using var paint = new SolidBrush(GetPaintColor(group));
                PaintChevronControls(group, g, x, y, width, height, paint);
            }
            finally
            {
                g.SmoothingMode = oldSmoothingMode;
            }
        }

        /// <summary>
        /// Whether the border reacts to the mouse (Java <c>isMouseOverBorder()</c>): the Adempiere border overrides it to
        /// <see langword="true"/>, so the controls are painted with the hover feedback.
        /// </summary>
        /// <returns><see langword="true"/>.</returns>
        protected override bool IsMouseOverBorder() => true;

        /// <summary>Fills a rounded rectangle whose bottom half square the given height (the Java two-step fill).</summary>
        /// <param name="g">the graphics.</param>
        /// <param name="brush">the brush.</param>
        /// <param name="width">the width.</param>
        /// <param name="height">the height.</param>
        /// <param name="round">the corner radius.</param>
        private static void FillRoundRect(Graphics g, Brush brush, int width, int height, int round)
        {
            using var path = RoundRectPath(0, 0, width, height, round);
            g.FillPath(brush, path);
        }

        /// <summary>Draws a rounded rectangle outline (Java <c>drawRoundRect</c>).</summary>
        /// <param name="g">the graphics.</param>
        /// <param name="pen">the pen.</param>
        /// <param name="width">the width.</param>
        /// <param name="height">the height.</param>
        /// <param name="round">the corner radius.</param>
        private static void DrawRoundRect(Graphics g, Pen pen, int width, int height, int round)
        {
            using var path = RoundRectPath(0, 0, width, height, round);
            g.DrawPath(pen, path);
        }

        /// <summary>Builds a rounded-rectangle path (Java <c>RoundRectangle2D</c>); the caller disposes it.</summary>
        /// <param name="x">the x position.</param>
        /// <param name="y">the y position.</param>
        /// <param name="width">the width.</param>
        /// <param name="height">the height.</param>
        /// <param name="round">the corner radius.</param>
        /// <returns>the path.</returns>
        private static GraphicsPath RoundRectPath(int x, int y, int width, int height, int round)
        {
            var path = new GraphicsPath();
            var diameter = Math.Max(1, round * 2);
            if (width <= 0 || height <= 0)
            {
                return path;
            }

            path.AddArc(x, y, diameter, diameter, 180, 90);
            path.AddArc(x + width - diameter, y, diameter, diameter, 270, 90);
            path.AddArc(x + width - diameter, y + height - diameter, diameter, diameter, 0, 90);
            path.AddArc(x, y + height - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    /// <summary>
    /// The base pane border the SwingX <c>BasicTaskPaneUI.PaneBorder</c> provides: the border colour, the title height, the
    /// corner radius, the oval and chevron drawing of the expanded controls and the default paint colour. Reproduced locally
    /// because SwingX is not ported; the members are <c>protected</c> in SwingX and are <c>protected</c> here so that
    /// <see cref="AdempierePaneBorder"/> overrides the same surface.
    /// </summary>
    /// <remarks>
    /// <para>The SwingX base class is a <c>Border</c> that paints the group's title band and controls; this class implements
    /// the ported <see cref="Border"/> contract for that role. The default colours are SwingX's (a translucent black border
    /// line, black title text).</para>
    /// </remarks>
    public class PaneBorder : Border
    {
        /// <summary>The border line colour (SwingX <c>borderColor</c>: black with alpha 20).</summary>
        protected Color BorderColor = Color.FromArgb(20, 0, 0, 0);

        /// <summary>The title text colour (SwingX <c>titleForeground</c>).</summary>
        protected Color TitleForeground = Color.Black;

        /// <summary>
        /// The title height of a group (SwingX <c>getTitleHeight(Component)</c>): delegated to the outer UI's helper, which is
        /// the port's stand-in for the SwingX formula.
        /// </summary>
        /// <param name="group">the group.</param>
        /// <returns>the height in pixels.</returns>
        protected int GetTitleHeight(Control group)
        {
            ArgumentNullException.ThrowIfNull(group);
            return group.Font.Height + 8;
        }

        /// <summary>The corner radius (SwingX <c>getRoundHeight()</c>, default 5).</summary>
        /// <returns>the radius in pixels.</returns>
        protected int GetRoundHeight() => 5;

        /// <summary>
        /// Whether the border reacts to the mouse (SwingX <c>isMouseOverBorder()</c>, <see langword="false"/> in the base
        /// class and overridden by <see cref="AdempierePaneBorder"/>).
        /// </summary>
        /// <returns>the flag.</returns>
        protected virtual bool IsMouseOverBorder() => false;

        /// <summary>
        /// The paint colour of the expanded/collapsed chevron (SwingX <c>getPaintColor(JXTaskPane)</c>): the title foreground.
        /// </summary>
        /// <param name="group">the group.</param>
        /// <returns>the colour.</returns>
        protected Color GetPaintColor(Control group)
        {
            ArgumentNullException.ThrowIfNull(group);
            return TitleForeground;
        }

        /// <summary>
        /// Paints the oval behind the expanded/collapsed controls (SwingX <c>paintOvalAroundControls</c>): a translucent black
        /// oval inside the control rectangle; it is only drawn while the border reacts to the mouse.
        /// </summary>
        /// <param name="group">the group.</param>
        /// <param name="g">the graphics.</param>
        /// <param name="x">the x position.</param>
        /// <param name="y">the y position.</param>
        /// <param name="width">the width.</param>
        /// <param name="height">the height.</param>
        protected virtual void PaintOvalAroundControls(Control group, Graphics g, int x, int y, int width, int height)
        {
            ArgumentNullException.ThrowIfNull(group);
            ArgumentNullException.ThrowIfNull(g);

            if (!IsMouseOverBorder() || width <= 0 || height <= 0)
            {
                return;
            }

            using var brush = new SolidBrush(Color.FromArgb(30, 0, 0, 0));
            g.FillEllipse(brush, x, y, width, height);
        }

        /// <summary>
        /// Paints the chevron of the expanded/collapsed control (SwingX <c>paintChevronControls</c>): the arrow is drawn inside
        /// the control rectangle with the given brush.
        /// </summary>
        /// <param name="group">the group.</param>
        /// <param name="g">the graphics.</param>
        /// <param name="x">the x position.</param>
        /// <param name="y">the y position.</param>
        /// <param name="width">the width.</param>
        /// <param name="height">the height.</param>
        /// <param name="brush">the brush for the arrow.</param>
        protected virtual void PaintChevronControls(Control group, Graphics g, int x, int y, int width, int height,
            Brush brush)
        {
            ArgumentNullException.ThrowIfNull(group);
            ArgumentNullException.ThrowIfNull(g);
            ArgumentNullException.ThrowIfNull(brush);

            if (width <= 0 || height <= 0)
            {
                return;
            }

            //	The chevron points down (expanded); the collapsed state points right.
            var expanded = ClientProperties.Get(group, EXPANDED_KEY) is not false;
            using var pen = new Pen(brush is SolidBrush solid ? solid.Color : TitleForeground, 2f);
            var midX = x + width / 2f;
            var midY = y + height / 2f;
            var half = Math.Max(2f, Math.Min(width, height) / 4f);
            if (expanded)
            {
                g.DrawLine(pen, midX - half, midY - half / 2f, midX, midY + half / 2f);
                g.DrawLine(pen, midX, midY + half / 2f, midX + half, midY - half / 2f);
            }
            else
            {
                g.DrawLine(pen, midX - half / 2f, midY - half, midX + half / 2f, midY);
                g.DrawLine(pen, midX + half / 2f, midY, midX - half / 2f, midY + half);
            }
        }

        /// <summary>
        /// Client-property key of the group's expanded state (port-only; SwingX reads it from the <c>JXTaskPane</c> control).
        /// </summary>
        public const string EXPANDED_KEY = "TaskPaneExpanded";

        /// <summary>
        /// Paints the border (Java <c>PaintBorder</c>): the title background, then — unless the group is special — the
        /// expanded controls.
        /// </summary>
        /// <param name="c">the control being painted.</param>
        /// <param name="g">the graphics.</param>
        /// <param name="x">the x position.</param>
        /// <param name="y">the y position.</param>
        /// <param name="width">the width.</param>
        /// <param name="height">the height.</param>
        public void PaintBorder(Control c, Graphics g, int x, int y, int width, int height)
        {
            ArgumentNullException.ThrowIfNull(c);
            ArgumentNullException.ThrowIfNull(g);

            PaintTitleBackground(c, g);

            if (IsSpecial(c))
            {
                return;
            }

            //	SwingX paints the controls inside the title band at the trailing edge.
            var roundHeight = GetRoundHeight();
            var controlHeight = Math.Max(0, GetTitleHeight(c) - roundHeight);
            var controlWidth = controlHeight;
            var controlX = width - controlWidth - roundHeight;
            var controlY = roundHeight / 2;
            PaintExpandedControls(c, g, controlX, controlY, controlWidth, controlHeight);
        }

        /// <summary>
        /// Paints the title background (SwingX <c>paintTitleBackground</c>, empty in the base class; overridden by
        /// <see cref="AdempierePaneBorder"/>).
        /// </summary>
        /// <param name="group">the group.</param>
        /// <param name="g">the graphics.</param>
        protected virtual void PaintTitleBackground(Control group, Graphics g)
        {
            ArgumentNullException.ThrowIfNull(group);
            ArgumentNullException.ThrowIfNull(g);
        }

        /// <summary>
        /// Paints the expanded/collapsed controls (SwingX <c>paintExpandedControls</c>, empty in the base class; overridden by
        /// <see cref="AdempierePaneBorder"/>).
        /// </summary>
        /// <param name="group">the group.</param>
        /// <param name="g">the graphics.</param>
        /// <param name="x">the x position.</param>
        /// <param name="y">the y position.</param>
        /// <param name="width">the width.</param>
        /// <param name="height">the height.</param>
        protected virtual void PaintExpandedControls(Control group, Graphics g, int x, int y, int width, int height)
        {
            ArgumentNullException.ThrowIfNull(group);
            ArgumentNullException.ThrowIfNull(g);
        }

        /// <summary>The border insets (SwingX <c>getBorderInsets</c>): the title height on top.</summary>
        /// <param name="c">the control, or <see langword="null"/>.</param>
        /// <returns>the insets.</returns>
        public Padding GetBorderInsets(Control? c) => c is null ? Padding.Empty : new Padding(0, GetTitleHeight(c), 0, 0);

        /// <summary>The border insets, reusing the caller's values (SwingX <c>getBorderInsets(Component, Insets)</c>).</summary>
        /// <param name="c">the control, or <see langword="null"/>.</param>
        /// <param name="insets">the values to reuse.</param>
        /// <returns>the insets.</returns>
        public Padding GetBorderInsets(Control? c, Padding insets) => GetBorderInsets(c);

        /// <summary>Whether the border fills its area (SwingX <c>isBorderOpaque</c>).</summary>
        /// <returns><see langword="false"/>.</returns>
        public bool IsBorderOpaque() => false;
    }
}
