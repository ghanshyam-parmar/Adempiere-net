using System.Drawing.Drawing2D;
using System.Text;
using Compiere.Apps;
using Compiere.Model;
using Compiere.Swing;
using Compiere.Util;

namespace Adempiere.Apps.Graph;

/// <summary>
/// Performance indicator: the speedometer-type dial of one goal, with its title, value, tooltip, context menu and the
/// double-click action that drills down into the goal. Port of <c>org.adempiere.apps.graph.PerformanceIndicator</c>
/// (366 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Absent dependency — JFreeChart.</b> Java builds a <c>JFreeChart</c> with a <c>MeterPlot</c> (dial, needle,
/// coloured intervals, tick marks), wraps it in a <c>ChartPanel</c> with property/save/print/zoom disabled and tooltips
/// enabled, and lets JFreeChart paint and hit-test the gauge. The port has no charting library, so the gauge is painted by
/// this panel's own <see cref="Control.OnPaint"/> with GDI+: the coloured interval arcs, the needle, the values, the title,
/// the units text and the bevel border are drawn with <see cref="Graphics.DrawArc(Pen, Rectangle, float, float)"/>,
/// <see cref="Graphics.DrawLine(Pen, Point, Point)"/> and
/// <see cref="Graphics.DrawString(string?, Font, Brush, RectangleF, StringFormat)"/>.</para>
/// <para><b>MeterPlot behaviours NOT reproduced (explicit list):</b> (1) the CHORD dial shape — the port approximates the
/// dial with a 270° arc; (2) dial background paint and the plot insets <c>RectangleInsets(1,2,3,4)</c>; (3) tick marks and
/// tick labels (<c>setTickSize(2000)</c>, tick-label font Verdana 16 and colour <c>0x333333</c>) — the port draws no tick
/// scale; (4) needle paint <c>0x333333</c> with JFreeChart's needle geometry; (5) the interval outlines and the per-interval
/// paints beyond the flat colour the port fills; (6) tooltips — the Java <c>ChartPanel</c> shows JFreeChart tooltips; the
/// port sets the same text through a WinForms <see cref="ToolTip"/>; (7) chart zoom/save/print (all disabled in Java
/// anyway) and the chart title font (Verdana 20, reduced to a size that fits the 170×120 indicator); (8) the JFreeChart
/// chart-mouse listener: its two behaviours (left double click → action, right click → context menu) are handled by the
/// panel's own mouse events. <b>Legends are not a gap</b>: Java never asks for one.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JPanel</c> → <see cref="CPanel"/>; <c>BorderFactory.createBevelBorder(BevelBorder.RAISED)</c> →
/// <see cref="BorderFactory.CreateBevelBorder(int)"/> with <see cref="BevelBorder.RAISED"/>; <c>setOpaque(true)</c> →
/// <see cref="CPanel.SetBackgroundColor(CompiereColor?)"/> with <see langword="null"/> (the opaque form background).</item>
/// <item><c>Dimension</c> → <see cref="Size"/>; <c>Insets</c> → <see cref="Padding"/>;
/// <c>setMinimumSize/setMaximumSize</c> → <see cref="Control.MinimumSize"/>/<see cref="Control.MaximumSize"/>;
/// <c>invalidate()</c> → <see cref="Control.Invalidate()"/>; <c>repaint()</c> → <see cref="Control.Refresh()"/>.</item>
/// <item><c>java.text.DecimalFormat</c> → the ported <see cref="DecimalFormat"/> from
/// <see cref="DisplayType.GetNumberFormat(int)"/>; <c>java.awt.Color</c> → <see cref="Color"/> (the model's
/// <c>MColorSchema.GetColor</c> returns the port's <see cref="Rgb"/>, converted here).</item>
/// <item><c>JPopupMenu</c> → <see cref="ContextMenuStrip"/>; <c>CMenuItem</c> → the ported
/// <see cref="CMenuItem"/> (a <see cref="ToolStripMenuItem"/>); <c>popupMenu.add(mRefresh)</c> →
/// <see cref="ToolStrip.Items"/>; <c>popupMenu.show(Component, int, int)</c> → <see cref="ContextMenuStrip.Show(Control?, int, int)"/>.</item>
/// <item><c>EventListenerList</c>/<c>ActionListener</c> → the class declares
/// <see cref="ActionListenerHandler"/> and keeps the same three-member listener contract
/// (<see cref="AddActionListener"/>/<see cref="RemoveActionListener"/>/<see cref="GetActionListeners"/>); the Java
/// <c>ActionEvent</c> with command <c>"pi"</c> becomes the first handler argument, the same action-command idiom the ported
/// <c>ConfirmPanel</c>/<c>AppsAction</c> use.</item>
/// <item><c>MouseListener</c> → the mouse events of the panel (wired in <see cref="Init"/>); the five Java methods are all
/// kept, four of them empty as in Java.</item>
/// <item><c>Env.getImageIcon("Refresh16.gif")</c> → <see cref="AIcon.GetIcon(char, int, Color?)"/> with
/// <see cref="AIcon.Refresh"/> (the port ships no GIF assets; see the client's <c>AIcon</c> remarks).</item>
/// <item><c>MGoal.getColorSchema()</c> returns <c>MColorSchema</c> in Java; the ported <c>MGoal.GetColorSchema()</c> returns
/// the generated <c>X_PA_ColorSchema</c> row, so the port uses the ported <see cref="MColorSchema.Get"/> (same cache,
/// same defaults) which is the type that also provides <c>GetColor(int)</c>.</item>
/// </list>
/// <para><b>Omitted members and dead Java state (no-unused-members rule):</b></para>
/// <list type="bullet">
/// <item><description><c>s_height</c> (Java line 99) and <c>s_widthMax</c> (Java line 103) are declared and never read:
/// omitted.</description></item>
/// <item><description><c>colorOK</c>/<c>colorNotOK</c> (Java lines 111-112, the "Insert Pie Graph Kinamo" leftovers) are
/// declared and never read: omitted.</description></item>
/// <item><description><c>chartPanel</c> (Java line 115): its type is <c>org.jfree.chart.ChartPanel</c>, which does not
/// exist; the gauge is painted by this panel instead (see above), so no field is declared.</description></item>
/// <item><description><c>serialVersionUID</c> → <see cref="SerialVersionUid"/>.</description></item>
/// </list>
/// <para><b>Kept and now visible:</b> Java computes <c>m_line</c> from <c>s_width100</c> (the performance line position in
/// pixels) but the JFreeChart meter plot never used it. The port keeps the same computation and draws it as the 100 %
/// performance marker of the dial, which is the role the Java code intended for the value.</para>
/// </remarks>
public class PerformanceIndicator : CPanel
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 2267850468607341211L;

    /// <summary>
    /// Action-listener contract of the indicator: the port of Java's <c>ActionListener</c> registration, with the Java
    /// <c>ActionEvent</c> command as the first argument.
    /// </summary>
    /// <param name="actionCommand">The action command (Java builds <c>"pi"</c>).</param>
    /// <param name="source">The indicator that fired the action.</param>
    public delegate void ActionListenerHandler(string actionCommand, PerformanceIndicator source);

    /// <summary>The goal (Java <c>m_goal</c>).</summary>
    private readonly MGoal m_goal;

    /// <summary>The performance name shown as title (Java <c>m_text</c>).</summary>
    private string? m_text;

    /// <summary>Performance line position in pixels (Java <c>m_line</c>; see the type remarks).</summary>
    private double m_line;

    /// <summary>
    /// 100 % width (Java <c>s_width100</c>). Kept because <see cref="m_line"/> is expressed in the same pixel scale; the
    /// Java constant is a <c>static double</c>, so it is a static field here as well.
    /// </summary>
    private static readonly double s_width100 = 150;

    /// <summary>Integer number format (Java <c>s_format</c>).</summary>
    private static readonly DecimalFormat s_format = DisplayType.GetNumberFormat(DisplayType.Integer);

    /// <summary>Preferred gauge size (Java <c>indicatordimension</c>).</summary>
    private static readonly Size IndicatorDimension = new(170, 120);

    /// <summary>Panel size used for the minimum and maximum size (Java <c>paneldimension</c>).</summary>
    private static readonly Size PanelDimension = new(180, 150);

    /// <summary>Context menu (Java <c>popupMenu</c>).</summary>
    private readonly ContextMenuStrip m_popupMenu = new();

    /// <summary>Refresh menu item (Java <c>mRefresh</c>).</summary>
    private readonly CMenuItem m_refresh;

    /// <summary>Registered action listeners (the port of Java's <c>listenerList</c>).</summary>
    private readonly List<ActionListenerHandler> m_actionListeners = [];

    /// <summary>The coloured dial intervals, low/high percent and colour (the JFreeChart <c>MeterInterval</c> list).</summary>
    private readonly List<(int Low, int High, Color Color)> m_intervals = [];

    /// <summary>Tooltip of the indicator (Java <c>setToolTipText</c>).</summary>
    private readonly ToolTip m_toolTip = new();

    /// <summary>The dial maximum, i.e. Java's <c>plot.setRange(new Range(0, rangeLo))</c> upper bound.</summary>
    private int m_range;

    /// <summary>Creates the indicator of a goal (Java <c>PerformanceIndicator(MGoal)</c>).</summary>
    /// <param name="goal">The goal model.</param>
    public PerformanceIndicator(MGoal goal)
        : base()
    {
        m_goal = goal;
        Name = m_goal.Name ?? string.Empty;
        //	getPreferredSize();	//	calculate size (commented out in Java as well)
        Init();
        //
        SetBorder(BorderFactory.CreateBevelBorder(BevelBorder.RAISED));
        //	Java: setOpaque(true) - the opaque form background.
        SetBackgroundColor(null);
        //	updateDisplay();	//	commented out in Java as well
        //
        m_refresh = CreateRefreshItem();
        m_refresh.Click += (_, _) => ActionPerformed(EventArgs.Empty);
        m_popupMenu.Items.Add(m_refresh);
        //
        //	Java: addMouseListener(this). The port wires the same click handling on the panel (and on the gauge, which is
        //	part of the panel).
        MouseUp += (_, e) => MouseClicked(e);
    }   //	PerformanceIndicator

    /// <summary>
    /// Gets the goal (Java <c>getGoal</c>).
    /// </summary>
    /// <returns>The goal.</returns>
    public MGoal GetGoal()
    {
        return m_goal;
    }   //	getGoal

    /// <summary>
    /// Computes the gauge data — title text, tooltip, foreground, performance line and dial intervals — the data half of
    /// Java's <c>createChart</c>.
    /// </summary>
    /// <remarks>Java's <c>createChart</c> returns a <c>JFreeChart</c>; the port keeps the whole computation and stores its
    /// results for the GDI+ painter (see the type remarks for the MeterPlot features that are not reproduced).</remarks>
    private void CreateChart()
    {
        //	Set Text
        var text = new StringBuilder(m_goal.Name);
        if (m_goal.IsTarget())
        {
            text.Append(": ").Append(m_goal.GetPercent()).Append('%');
        }
        else
        {
            text.Append(": ").Append(s_format.Format(m_goal.MeasureActual ?? 0m));
        }

        m_text = text.ToString();

        //	ToolTip
        text = new StringBuilder();
        if (m_goal.Description is not null)
        {
            text.Append(m_goal.Description).Append(": ");
        }

        text.Append(s_format.Format(m_goal.MeasureActual ?? 0m));
        if (m_goal.IsTarget())
        {
            text.Append(' ').Append(Msg.GetMsg(Env.GetCtx(), "of")).Append(' ')
                .Append(s_format.Format(m_goal.MeasureTarget ?? 0m));
        }

        m_toolTip.SetToolTip(this, text.ToString());
        //
        //	setBackground(m_goal.getColor());	//	commented out in Java as well
        ForeColor = GraphUtil.GetForeground(BackColor);
        //	Performance Line
        var percent = m_goal.GetPercent();
        if (percent > 100)          //	draw 100% line
        {
            m_line = s_width100;
        }
        else                        //	draw Performance Line
        {
            m_line = s_width100 * m_goal.GetGoalPerformanceDouble();
        }

        //	Dial intervals: Java's MeterPlot with the goal's colour schema and 9999 = "open" mark.
        m_intervals.Clear();
        var colorSchema = MColorSchema.Get(Env.GetCtx(), m_goal.PA_ColorSchema_ID);
        var rangeLo = 0;
        for (var i = 1; i <= 4; i++)
        {
            var rangeHi = i switch
            {
                1 => colorSchema.Mark1Percent,
                2 => colorSchema.Mark2Percent,
                3 => colorSchema.Mark3Percent,
                _ => colorSchema.Mark4Percent,
            };
            if (rangeHi == 9999)
            {
                rangeHi = (int)Math.Floor(rangeLo * 1.5);
            }

            if (rangeLo < rangeHi)
            {
                m_intervals.Add((rangeLo, rangeHi, ToColor(colorSchema.GetColor(rangeHi))));
                rangeLo = rangeHi;
            }
        }

        //	Java: plot.setRange(new Range(0, rangeLo)).
        m_range = rangeLo;
    }

    /// <summary>
    /// Initialises the gauge display (the data half of Java's <c>init()</c>).
    /// </summary>
    /// <remarks>Java also created the <c>ChartPanel</c> around the chart, sized it to
    /// <c>indicatordimension</c> and added it in the north; the port paints the gauge itself and keeps the Java sizes as
    /// the panel's minimum/maximum size.</remarks>
    private void Init()
    {
        CreateChart();
        //	Java: chartPanel.setPreferredSize(indicatordimension); add(chartPanel, BorderLayout.NORTH).
        MinimumSize = PanelDimension;
        MaximumSize = PanelDimension;
        //	setMinimumSize(paneldimension); setMaximumSize(paneldimension);
        Invalidate();
    }

    /// <summary>
    /// Updates the displayed data (Java <c>updateDisplay</c>).
    /// </summary>
    protected void UpdateDisplay()
    {
        //	Java: chartPanel.setChart(createChart()); invalidate();
        CreateChart();
        Invalidate();
    }   //	updateData

    /// <summary>
    /// Adds an action listener (Java <c>addActionListener</c>).
    /// </summary>
    /// <param name="listener">The listener to add.</param>
    public void AddActionListener(ActionListenerHandler listener)
    {
        if (listener is not null)
        {
            m_actionListeners.Add(listener);
        }
    }   //	addActionListener

    /// <summary>
    /// Removes an action listener (Java <c>removeActionListener</c>).
    /// </summary>
    /// <param name="listener">The listener to remove.</param>
    public void RemoveActionListener(ActionListenerHandler listener)
    {
        if (listener is not null)
        {
            m_actionListeners.Remove(listener);
        }
    }   //	removeActionListener

    /// <summary>
    /// Returns the registered action listeners (Java <c>getActionListeners</c>).
    /// </summary>
    /// <returns>The listeners, or an empty array when there are none.</returns>
    public ActionListenerHandler[] GetActionListeners()
    {
        return [.. m_actionListeners];
    }   //	getActionListeners

    /// <summary>
    /// Notifies every registered listener that the indicator was activated (Java <c>fireActionPerformed</c>).
    /// </summary>
    /// <param name="e">The mouse event that triggered the action (Java used it for the event timestamp/modifiers).</param>
    protected void FireActionPerformed(MouseEventArgs e)
    {
        //	Java builds one ActionEvent(this, ACTION_PERFORMED, "pi", event.getWhen(), event.getModifiers()) and passes it
        //	to every listener; the port passes the command and the source, the idiom of the ported ConfirmPanel/AppsAction.
        var listeners = GetActionListeners();
        foreach (var listener in listeners)
        {
            listener("pi", this);
        }

        _ = e;
    }   //	fireActionPerformed

    /// <summary>
    /// Handles a mouse click: a left double click fires the action, a right click opens the context menu
    /// (Java <c>mouseClicked</c>).
    /// </summary>
    /// <param name="e">The mouse event.</param>
    public void MouseClicked(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left && e.Clicks > 1)
        {
            FireActionPerformed(e);
        }

        if (e.Button == MouseButtons.Right)
        {
            m_popupMenu.Show(this, e.X, e.Y);
        }
    }   //	mouseClicked

    /// <summary>Empty mouse listener, as in Java (Java <c>mousePressed</c>).</summary>
    /// <param name="e">The mouse event.</param>
    public void MousePressed(MouseEventArgs e) => _ = e;

    /// <summary>Empty mouse listener, as in Java (Java <c>mouseReleased</c>).</summary>
    /// <param name="e">The mouse event.</param>
    public void MouseReleased(MouseEventArgs e) => _ = e;

    /// <summary>Empty mouse listener, as in Java (Java <c>mouseEntered</c>).</summary>
    /// <param name="e">The mouse event.</param>
    public void MouseEntered(MouseEventArgs e) => _ = e;

    /// <summary>Empty mouse listener, as in Java (Java <c>mouseExited</c>).</summary>
    /// <param name="e">The mouse event.</param>
    public void MouseExited(MouseEventArgs e) => _ = e;

    /// <summary>
    /// Action listener: reloads the goal and redraws the indicator (Java <c>actionPerformed</c>).
    /// </summary>
    /// <param name="e">The event (Java compared its source with the refresh menu item; the port calls this from that item
    /// only, so the comparison is implicit).</param>
    public void ActionPerformed(EventArgs e)
    {
        _ = e;
        m_goal.UpdateGoal(true);
        UpdateDisplay();
        //
        var parent = Parent;
        parent?.Invalidate();
        Invalidate();
        if (parent is not null)
        {
            parent.Refresh();
        }
        else
        {
            Refresh();
        }
    }   //	actionPerformed

    /// <summary>Paints the gauge (the GDI+ replacement of JFreeChart's MeterPlot).</summary>
    /// <param name="e">The paint event.</param>
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var area = ClientRectangle;
        if (area.Width <= 0 || area.Height <= 0)
        {
            return;
        }

        var graphics = e.Graphics;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;

        //	Java: chart.setBackgroundPaint(new Color(0xF7F7F7)) and plot.setDialBackgroundPaint(the same colour).
        using (var background = new SolidBrush(Color.FromArgb(0xF7, 0xF7, 0xF7)))
        {
            graphics.FillRectangle(background, area);
        }

        //	The dial: a 270° arc from 135° (bottom left) clockwise to 45° (bottom right).
        const float startAngle = 135F;
        const float sweepAngle = 270F;
        //	Java sized the ChartPanel to indicatordimension; the port clamps the dial to that preferred size.
        var size = Math.Min(Math.Min(area.Width, IndicatorDimension.Width),
            Math.Min(area.Height, IndicatorDimension.Height));
        var radius = (int)(size * 0.34F);
        var center = new Point(area.Left + (area.Width / 2), area.Top + (int)(area.Height * 0.62F));
        var dial = new Rectangle(center.X - radius, center.Y - radius, radius * 2, radius * 2);
        var range = m_range > 0 ? m_range : 100;
        foreach (var (low, high, color) in m_intervals)
        {
            var from = startAngle + (sweepAngle * low / range);
            var sweep = sweepAngle * (high - low) / range;
            if (sweep <= 0)
            {
                continue;
            }

            using var pen = new Pen(color, 7F);
            graphics.DrawArc(pen, dial, from, sweep);
        }

        //	Needle: JFreeChart puts the data value (the percentage) on the dial.
        var percent = Math.Clamp(m_goal.GetPercent(), 0, range);
        var needleAngle = (startAngle + (sweepAngle * percent / range)) * Math.PI / 180.0;
        var needleEnd = new Point(
            center.X + (int)(Math.Cos(needleAngle) * radius * 0.92),
            center.Y + (int)(Math.Sin(needleAngle) * radius * 0.92));
        using (var needle = new Pen(Color.FromArgb(0x33, 0x33, 0x33), 2F))
        {
            graphics.DrawLine(needle, center, needleEnd);
        }

        using (var hub = new SolidBrush(Color.FromArgb(0x33, 0x33, 0x33)))
        {
            graphics.FillEllipse(hub, center.X - 3, center.Y - 3, 6, 6);
        }

        //	Performance line: the Java-computed pixel position of the 100 % line, expressed as a dial marker.
        var performanceAngle = (startAngle + (sweepAngle * Math.Clamp(m_line / s_width100, 0, 1))) * Math.PI / 180.0;
        var markerInner = new Point(
            center.X + (int)(Math.Cos(performanceAngle) * radius * 0.98),
            center.Y + (int)(Math.Sin(performanceAngle) * radius * 0.98));
        var markerOuter = new Point(
            center.X + (int)(Math.Cos(performanceAngle) * radius * 1.18),
            center.Y + (int)(Math.Sin(performanceAngle) * radius * 1.18));
        using (var marker = new Pen(Color.FromArgb(0xF2, 0x46, 0x4E), 1.5F))
        {
            graphics.DrawLine(marker, markerInner, markerOuter);
        }

        DrawTexts(graphics, area, center);
    }

    /// <summary>Paints the title, the value and the units text of the gauge.</summary>
    /// <param name="graphics">The graphics.</param>
    /// <param name="area">The control bounds.</param>
    /// <param name="center">The dial centre.</param>
    private void DrawTexts(Graphics graphics, Rectangle area, Point center)
    {
        var titleFont = global::Adempiere.Plaf.AdempierePLAF.GetFont_Label();
        using var textBrush = new SolidBrush(ForeColor);
        using var centered = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.EllipsisCharacter,
            FormatFlags = StringFormatFlags.NoWrap,
        };
        if (m_text is { Length: > 0 } title)
        {
            graphics.DrawString(title, titleFont, textBrush,
                new RectangleF(0, 2, area.Width, 20), centered);
        }

        var valueFont = global::Adempiere.Plaf.AdempierePLAF.GetFont_Label();
        graphics.DrawString(m_goal.GetPercent() + "%", valueFont, textBrush,
            new RectangleF(0, center.Y - 14, area.Width, 20), centered);

        //	Java: plot.setUnits(m_goal.getName()).
        var unitsFont = global::Adempiere.Plaf.AdempierePLAF.GetFont_Label();
        graphics.DrawString(m_goal.Name ?? string.Empty, unitsFont, textBrush,
            new RectangleF(0, area.Height - 18, area.Width, 14), centered);
    }

    /// <summary>Creates the refresh menu item (Java's field initialiser).</summary>
    /// <returns>The menu item.</returns>
    private static CMenuItem CreateRefreshItem()
    {
        var text = Msg.GetMsg(Env.GetCtx(), "Refresh");
        var icon = AIcon.GetIcon(AIcon.Refresh);
        //	Java: new CMenuItem(Msg.getMsg(...), Env.getImageIcon("Refresh16.gif")); the port ships no GIF icons.
        return icon is null ? new CMenuItem(text) : new CMenuItem(text, icon);
    }

    /// <summary>Converts the model colour type to a GDI+ colour.</summary>
    /// <param name="rgb">The colour.</param>
    /// <returns>The GDI+ colour.</returns>
    private static Color ToColor(Rgb rgb) => Color.FromArgb(rgb.Red, rgb.Green, rgb.Blue);
}
