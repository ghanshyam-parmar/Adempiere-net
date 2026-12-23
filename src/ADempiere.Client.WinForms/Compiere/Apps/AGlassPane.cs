using Adempiere.Plaf;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps;

/// <summary>
/// Busy overlay: a transparent pane that covers a window, paints a "Processing" message with the busy image and, when the
/// operation takes longer than two seconds, a small progress indicator. It also swallows every mouse event while it is
/// visible, so the window underneath cannot be used while work is running. Port of
/// <c>org.compiere.apps.AGlassPane</c>.
/// </summary>
/// <remarks>
/// <para>Java is a <c>JPanel</c> installed as the <c>JRootPane</c>'s glass pane: Swing paints the root pane's glass pane over
/// the whole content pane, and the panel's transparent (non-opaque) painting lets the window show through. WinForms has no
/// root pane and no glass-pane slot, so the port keeps the class as a <b>transparent overlay panel helper</b> that the owner
/// adds to its own control tree (or draws itself), and documents the behaviour it cannot reproduce:</para>
/// <list type="bullet">
/// <item><b>Overlay, not a glass pane.</b> The caller must add the pane to the window (docked to fill, last in the z-order so
/// it covers the other controls) and show/hide it through <see cref="Control.Visible"/>. Java's
/// <c>rootPane.setGlassPane(this)</c> has no counterpart, so no root pane is involved here.</item>
/// <item><b>Transparency.</b> The pane starts with <see cref="Color.Transparent"/> (Java's <c>setOpaque(false)</c>) and paints
/// the translucent white veil (<c>new Color(1f, 1f, 1f, 0.4f)</c>) itself with an alpha brush. WinForms transparency shows the
/// parent background, not composited sibling controls, so the veil is what makes the covered content read as "dimmed"; the
/// Java rendering composited the panel over the live content. The 0.4 alpha is kept as <c>102/255</c>.</item>
/// <item><c>paintComponent(Graphics)</c> → <see cref="OnPaint"/>: the image, the message and the progress bar keep the Java
/// geometry (image, then message, then progress bar, vertically centred, each horizontally centred) and the Java colours
/// (<see cref="AdempierePLAF.GetTextColor_OK"/> for the message, <see cref="AdempierePLAF.GetPrimary3"/> for the progress fill,
/// <see cref="AdempierePLAF.GetPrimary2"/> for its outline).</item>
/// <item><c>FontMetrics.getAscent()/getDescent()</c> → computed from the font's family metrics
/// (<see cref="FontFamily.GetCellAscent"/>/<see cref="FontFamily.GetLineSpacing"/>), because GDI+ positions a string by the
/// top of its line box while Java's <c>drawString</c> took the baseline; the baseline arithmetic of the Java method is kept
/// and converted once.</item>
/// <item><c>Graphics.fill3DRect</c>/<c>draw3DRect</c> → <see cref="Graphics.FillRectangle(Brush, int, int, int, int)"/> plus
/// <see cref="ControlPaint.DrawBorder3D(Graphics, int, int, int, int, Border3DStyle)"/> (raised), and a
/// <see cref="Pen"/>-drawn rectangle in the Java outline colour, which is the closest WinForms rendering of the Swing 3D
/// rectangle.</item>
/// <item><c>javax.swing.Timer(1000, this)</c> + <c>ActionListener</c> → a <see cref="System.Windows.Forms.Timer"/> whose
/// <see cref="System.Windows.Forms.Timer.Tick"/> calls <see cref="ActionPerformed"/>; the timer is created lazily exactly as
/// in Java.</item>
/// <item><c>setVisible(boolean)</c> override (which stops the timer when hiding) → <see cref="SetVisibleCore"/>, the virtual
/// hook behind <see cref="Control.Visible"/>; WinForms' <c>Visible</c> property is not virtual.</item>
/// <item><c>MouseListener</c> (Java <c>implements MouseListener</c>, every callback consuming the event while visible) → the
/// overridden <c>OnMouse*</c> methods. WinForms mouse event arguments have no "handled" flag, so the consumption is
/// structural: the pane sits on top of the window and therefore receives the pointer events itself, which is exactly what
/// Java's <c>e.consume()</c> prevented (the controls below stay untouched).</item>
/// <item><c>Env.getImage("C10030.gif")</c> has no ported counterpart (the port ships no GIF set and <c>Env.GetImage</c> is not
/// ported): <see cref="s_image"/> is the Font Awesome refresh glyph, the client's "busy" icon, rendered at 32 px.</item>
/// <item><c>new Font("Dialog", 3, 14)</c> (style 3 = bold + italic) → <see cref="Font"/> with
/// <see cref="FontStyle.Bold"/> | <see cref="FontStyle.Italic"/> at 14 points, family "Dialog".</item>
/// <item><c>CLogger.log(Level.SEVERE, …)</c> → <see cref="CLogger.Severe"/>; the two "panel too small" diagnostics are kept
/// verbatim.</item>
/// </list>
/// </remarks>
public class AGlassPane : CPanel
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 618724937492933184L;

    /// <summary>The busy image (Java <c>s_image</c>; the Java GIF becomes the port's refresh glyph, see the type remarks).</summary>
    public static readonly Image? s_image = AIcon.GetIcon(AIcon.Refresh, 32);

    /// <summary>The message font (Java <c>s_font</c>, "Dialog" 14 bold italic).</summary>
    public static readonly Font s_font = global::Adempiere.Plaf.AdempierePLAF.GetFont_Label();	//	Java used Dialog 14 bold+italic; the port uses the theme default

    /// <summary>The message colour (Java <c>s_color</c>).</summary>
    public static readonly Color s_color = AdempierePLAF.GetTextColor_OK();

    /// <summary>Gap between the painted components (Java <c>GAP</c>).</summary>
    private const int GAP = 4;

    /// <summary>Alpha of the white veil (Java <c>new Color(1f, 1f, 1f, 0.4f)</c>).</summary>
    private const int VEIL_ALPHA = 102;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(AGlassPane));

    /// <summary>The displayed message (Java <c>m_message</c>).</summary>
    private string m_message = Msg.GetMsg(Env.GetCtx(), "Processing");

    /// <summary>The ticking timer (Java <c>m_timer</c>), created on first use.</summary>
    private System.Windows.Forms.Timer? m_timer;

    /// <summary>The current timer value (Java <c>m_timervalue</c>).</summary>
    private int m_timervalue;

    /// <summary>The timer maximum, 0 when no progress is shown (Java <c>m_timermax</c>).</summary>
    private int m_timermax;

    /// <summary>Constructor: transparent overlay that captures mouse input (Java <c>AGlassPane()</c>).</summary>
    public AGlassPane()
    {
        //	Java: setOpaque(false) — the ported panel starts transparent (see CPanel).
        Visible = false;
        //	Java: addMouseListener(this) — the port overrides the OnMouse* methods instead.
    }

    /// <summary>
    /// Sets the message (Java <c>setMessage(String)</c>): <see langword="null"/> resets to the default "Processing" text, an
    /// empty string displays nothing and anything else is translated as an <c>AD_Message</c>.
    /// </summary>
    /// <param name="adMessage">the message key, <see langword="null"/> or empty.</param>
    public void SetMessage(string? adMessage)
    {
        if (adMessage is null)
        {
            m_message = Msg.GetMsg(Env.GetCtx(), "Processing");
        }
        else if (adMessage.Length == 0)
        {
            m_message = adMessage;	//	nothing
        }
        else
        {
            m_message = Msg.GetMsg(Env.GetCtx(), adMessage);
        }

        if (Visible)
        {
            Invalidate();
        }
    }

    /// <summary>Gets the displayed message (Java <c>getMessage</c>).</summary>
    /// <returns>the message.</returns>
    public string GetMessage() => m_message;

    /// <summary>
    /// Sets and starts the busy counter when the operation is expected to take at least two seconds (Java
    /// <c>setBusyTimer(int)</c>).
    /// </summary>
    /// <param name="time">the expected time in seconds.</param>
    public void SetBusyTimer(int time)
    {
        log.Config("Time=" + time);
        //	Should we display a progress bar?
        if (time < 2)
        {
            m_timermax = 0;
            if (Visible)
            {
                Invalidate();
            }

            return;
        }

        m_timermax = time;
        m_timervalue = 0;

        //	Start Timer. Java: new Timer(1000, this) — the constructor registers the action listener.
        if (m_timer is null)
        {
            m_timer = new System.Windows.Forms.Timer { Interval = 1000 };	//	every second
            m_timer.Tick += (_, e) => ActionPerformed(e);
        }

        m_timer.Start();

        if (!Visible)
        {
            Visible = true;
        }

        Invalidate();
    }

    /// <summary>
    /// Stops the timer when the pane is hidden (Java <c>setVisible(boolean)</c> override; the WinForms hook behind
    /// <see cref="Control.Visible"/>).
    /// </summary>
    /// <param name="value">whether the pane becomes visible.</param>
    protected override void SetVisibleCore(bool value)
    {
        if (!value && m_timer is not null)
        {
            m_timer.Stop();
        }

        base.SetVisibleCore(value);
    }

    /// <summary>
    /// Timer tick / action listener: advances the progress indicator and repaints (Java
    /// <c>actionPerformed(ActionEvent)</c>).
    /// </summary>
    /// <param name="e">the event (unused, as in Java).</param>
    public void ActionPerformed(EventArgs e)
    {
        _ = e;
        if (m_timermax > 0)
        {
            m_timervalue++;
            if (m_timervalue > m_timermax)
            {
                m_timervalue = 0;
            }

            Invalidate();
        }
    }

    /// <summary>
    /// Paints the veil, the busy image, the message and the progress bar (Java <c>paintComponent(Graphics)</c>).
    /// </summary>
    /// <param name="e">the paint event arguments.</param>
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        var panelSize = ClientSize;

        //	Java: g.setColor(new Color(1f,1f,1f, 0.4f)); g.fillRect(0,0,width,height);
        using (var veil = new SolidBrush(Color.FromArgb(VEIL_ALPHA, 255, 255, 255)))
        {
            g.FillRectangle(veil, 0, 0, panelSize.Width, panelSize.Height);
        }

        //
        var image = s_image;
        var ascent = GetAscent(g, s_font);
        var descent = GetDescent(g, s_font);
        var messageSize = MeasureMessage(g, m_message, s_font);
        var imageSize = image is null ? Size.Empty : new Size(image.Width, image.Height);
        var progressSize = new Size(150, 15);

        //	Horizontal layout.
        var height = imageSize.Height + GAP + messageSize.Height + GAP + progressSize.Height;
        if (height > panelSize.Height)
        {
            log.Severe("Panel too small - height=" + panelSize.Height);
            return;
        }

        var yImage = (panelSize.Height / 2) - (height / 2);
        var yMessageBaseline = yImage + imageSize.Height + GAP + ascent;
        var yProgress = yMessageBaseline + descent + GAP;

        //	Vertical layout.
        if (imageSize.Width > panelSize.Width || messageSize.Width > panelSize.Width)
        {
            log.Severe("Panel too small - width=" + panelSize.Width);
            return;
        }

        var xImage = (panelSize.Width / 2) - (imageSize.Width / 2);
        var xMessage = (panelSize.Width / 2) - (messageSize.Width / 2);
        var xProgress = (panelSize.Width / 2) - (progressSize.Width / 2);

        if (image is not null)
        {
            g.DrawImage(image, xImage, yImage);
        }

        //	Java: drawString put the message on the baseline; GDI+ positions from the top of the line box.
        using (var textBrush = new SolidBrush(s_color))
        {
            g.DrawString(m_message, s_font, textBrush, xMessage, yMessageBaseline - ascent);
        }

        if (m_timermax > 0)
        {
            var pWidth = progressSize.Width / m_timermax * m_timervalue;
            using (var fill = new SolidBrush(AdempierePLAF.GetPrimary3()))
            {
                g.FillRectangle(fill, xProgress, yProgress, pWidth, progressSize.Height);
            }

            //	Java: g.fill3DRect(..., true) — the filled rectangle gets the raised border.
            ControlPaint.DrawBorder3D(g, xProgress, yProgress, progressSize.Width, progressSize.Height,
                Border3DStyle.Raised, Border3DSide.All);

            //	Java: g.setColor(getPrimary2()); g.draw3DRect(..., true).
            using var outline = new Pen(AdempierePLAF.GetPrimary2());
            g.DrawRectangle(outline, xProgress, yProgress, progressSize.Width - 1, progressSize.Height - 1);
        }
    }

    /// <summary>
    /// Receives a click while the pane is visible (Java <c>mouseClicked</c>). WinForms mouse event arguments carry no
    /// "handled" flag, so nothing is consumed explicitly: the pane covers the window, therefore the pointer events are
    /// delivered to it and do not reach the controls below — the effect the Java <c>e.consume()</c> call guaranteed.
    /// </summary>
    /// <param name="e">the mouse event.</param>
    protected override void OnMouseClick(MouseEventArgs e) => base.OnMouseClick(e);

    /// <summary>Receives a press while the pane is visible (Java <c>mousePressed</c>); see <see cref="OnMouseClick"/>.</summary>
    /// <param name="e">the mouse event.</param>
    protected override void OnMouseDown(MouseEventArgs e) => base.OnMouseDown(e);

    /// <summary>Receives a release while the pane is visible (Java <c>mouseReleased</c>); see <see cref="OnMouseClick"/>.</summary>
    /// <param name="e">the mouse event.</param>
    protected override void OnMouseUp(MouseEventArgs e) => base.OnMouseUp(e);

    /// <summary>
    /// Receives the mouse entering the pane while it is visible (Java <c>mouseEntered</c>); see <see cref="OnMouseClick"/>
    /// for the documented gap.
    /// </summary>
    /// <param name="e">the event.</param>
    protected override void OnMouseEnter(EventArgs e) => base.OnMouseEnter(e);

    /// <summary>
    /// Receives the mouse leaving the pane while it is visible (Java <c>mouseExited</c>); see <see cref="OnMouseClick"/> for
    /// the documented gap.
    /// </summary>
    /// <param name="e">the event.</param>
    protected override void OnMouseLeave(EventArgs e) => base.OnMouseLeave(e);

    /// <summary>Measures the message the way Java's <c>FontMetrics.stringWidth/getAscent+getDescent</c> did.</summary>
    /// <param name="g">the graphics.</param>
    /// <param name="message">the message.</param>
    /// <param name="font">the font.</param>
    /// <returns>the message box size.</returns>
    private static Size MeasureMessage(Graphics g, string message, Font font)
    {
        var size = g.MeasureString(message, font);
        return new Size((int)size.Width, GetAscent(g, font) + GetDescent(g, font));
    }

    /// <summary>The font ascent for the current graphics (Java <c>FontMetrics.getAscent()</c>).</summary>
    /// <param name="g">the graphics.</param>
    /// <param name="font">the font.</param>
    /// <returns>the ascent in pixels.</returns>
    private static int GetAscent(Graphics g, Font font)
    {
        var height = font.GetHeight(g);
        var lineSpacing = font.FontFamily.GetLineSpacing(font.Style);
        var cellAscent = font.FontFamily.GetCellAscent(font.Style);
        return lineSpacing == 0 ? (int)height : (int)Math.Round(height * cellAscent / lineSpacing);
    }

    /// <summary>The font descent for the current graphics (Java <c>FontMetrics.getDescent()</c>).</summary>
    /// <param name="g">the graphics.</param>
    /// <param name="font">the font.</param>
    /// <returns>the descent in pixels.</returns>
    private static int GetDescent(Graphics g, Font font) => Math.Max(0, (int)font.GetHeight(g) - GetAscent(g, font));
}
