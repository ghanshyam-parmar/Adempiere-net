using Compiere.Model.Wf;
using Compiere.Swing;

namespace Compiere.Apps.Wf;

/// <summary>
/// Workflow line between two nodes: the arrow (and its description) that a <see cref="WFContentPanel"/> paints.
/// Port of <c>org.compiere.apps.wf.WFLine</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>java.awt.Component</c>, but the line is never added to a container: <c>WFContentPanel.add</c> keeps
/// it in its own line list and returns it, and the panel's <c>paintComponent</c> calls <see cref="Paint"/> for every line —
/// which is exactly why the lines appear behind the node controls. The port keeps that shape: a plain (non-control) object
/// whose <see cref="Paint"/> the canvas calls, so nothing about the line interacts with the WinForms layout or Z-order. The
/// class therefore keeps Java's complete public surface (<see cref="GetFrom"/>, <see cref="GetTo"/>,
/// <see cref="SetFromTo"/>, <see cref="GetAD_WF_Node_ID"/>, <see cref="GetAD_WF_Next_ID"/>, <see cref="SetVisited"/>,
/// <see cref="Paint"/>, <see cref="ToString"/>) with Java's method names.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>java.awt.Component</c> has no base in the port: a line is geometry plus painting, so it is a plain class (this
/// is also why <see cref="WFContentPanel"/> has a separate <c>Add(WFLine)</c> overload where Java overloaded the runtime
/// type inside one <c>add(Component, boolean)</c>). <c>setFocusable(false)</c> has no counterpart on a non-control and is
/// dropped.</item>
/// <item><c>Polygon</c> + <c>addPoint</c> → a <see cref="List{T}"/> of <see cref="Point"/> filled by <see cref="AddPoint"/>
/// and passed to <see cref="Graphics.FillPolygon(Brush,Point[])"/>/<see cref="Graphics.DrawPolygon(Pen,Point[])"/>.</item>
/// <item><c>TextLayout</c>/<c>getAscent</c>/<c>getAdvance</c> → <see cref="Graphics.MeasureString(string,Font)"/> and
/// <see cref="Graphics.DrawString(string,Font,Brush,float,float)"/>; the ascent is approximated with 80 % of the measured
/// height (GDI+ exposes no ascent on a measured string) and the advance with the measured width — the same approximation
/// <c>WFNode</c> documents.</item>
/// <item><c>SwingConstants.TOP/RIGHT/LEFT/BOTTOM</c> → the ported <see cref="SwingConstants"/>, which repeats the Swing
/// values.</item>
/// <item><c>Color</c> constants and <c>fillOval</c> → <see cref="SolidBrush"/> and
/// <see cref="Graphics.FillEllipse(Brush,float,float,float,float)"/>.</item>
/// <item><c>StringBuffer</c> → <see cref="System.Text.StringBuilder"/>; <c>Rectangle</c>/<c>Point</c> → the WinForms
/// structs, which are value types, so the Java fields <c>m_from</c>/<c>m_to</c> (assigned <c>null</c> until the layout
/// runs) are <see cref="Nullable{T}"/> here.</item>
/// <item><c>new Font("Dialog", Font.PLAIN, 9)</c> is created per paint in Java (and leaked); the port caches one static font
/// derived from <see cref="Control.DefaultFont"/>, because GDI+ fonts are finalizable resources.</item>
/// </list>
/// </remarks>
public class WFLine
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 7599996355185021897L;

    /// <summary>The font of a line description (Java's <c>new Font("Dialog", Font.PLAIN, 9)</c>).</summary>
    private static readonly Font s_lineFont = global::Adempiere.Plaf.AdempierePLAF.GetFont_Label();

    /// <summary>The transition model (Java <c>m_next</c>).</summary>
    private readonly MWFNodeNext m_next;

    /// <summary>Bounds of the source node, or <see langword="null"/> (Java <c>m_from</c>).</summary>
    private Rectangle? m_from;

    /// <summary>Bounds of the target node, or <see langword="null"/> (Java <c>m_to</c>).</summary>
    private Rectangle? m_to;

    /// <summary>Description of the line, or <see langword="null"/> (Java <c>m_description</c>).</summary>
    private readonly string? m_description;

    /// <summary>Visited value (Java <c>m_visited</c>).</summary>
    private bool m_visited;

    /// <summary>
    /// Creates the line for a transition model (Java <c>WFLine(MWFNodeNext)</c>). The description becomes
    /// <c>{seqNo: description}</c> when the transition has one.
    /// </summary>
    /// <param name="next">the transition model.</param>
    public WFLine(MWFNodeNext next)
    {
        ArgumentNullException.ThrowIfNull(next);

        m_next = next;
        //
        var description = next.Description;
        m_description = string.IsNullOrEmpty(description)
            ? null
            : "{" + next.SeqNo + ": " + description + "}";
    }

    /// <summary>The bounds of the source node, or <see langword="null"/> (Java <c>getFrom</c>).</summary>
    /// <returns>the bounds.</returns>
    public Rectangle? GetFrom() => m_from;

    /// <summary>The bounds of the target node, or <see langword="null"/> (Java <c>getTo</c>).</summary>
    /// <returns>the bounds.</returns>
    public Rectangle? GetTo() => m_to;

    /// <summary>
    /// Sets the two node bounds; called from <see cref="WFLayoutManager.LayoutContainer"/> (Java <c>setFromTo</c>).
    /// </summary>
    /// <param name="from">the source bounds, or <see langword="null"/>.</param>
    /// <param name="to">the target bounds, or <see langword="null"/>.</param>
    public void SetFromTo(Rectangle? from, Rectangle? to)
    {
        m_from = from;
        m_to = to;
    }

    /// <summary>The source node id (Java <c>getAD_WF_Node_ID</c>).</summary>
    /// <returns>the node id.</returns>
    public int GetAD_WF_Node_ID() => m_next.AD_WF_Node_ID;	//	Node →

    /// <summary>The target node id (Java <c>getAD_WF_Next_ID</c>).</summary>
    /// <returns>the node id.</returns>
    public int GetAD_WF_Next_ID() => m_next.AD_WF_Next_ID;	//	→ Next

    /// <summary>Sets the visited state (Java <c>setVisited</c>).</summary>
    /// <param name="visited">the state.</param>
    public void SetVisited(bool visited) => m_visited = visited;

    /// <summary>The visited state (port accessor for the Java field <c>m_visited</c>).</summary>
    /// <returns>the state.</returns>
    public bool IsVisited() => m_visited;

    /// <summary>From: right - to: top, i.e. left \ down (Java <c>isRightTop</c>).</summary>
    /// <returns>the flag.</returns>
    private bool IsRightTop()
        => m_from is { } from && m_to is { } to
           && from.X + from.Width <= to.X		//	right.bottom - left.top
           && from.Y + from.Height <= to.Y;

    /// <summary>From: bottom - to: top, i.e. top | down (Java <c>isBottomTop</c>).</summary>
    /// <returns>the flag.</returns>
    private bool IsBottomTop()
        => m_from is { } from && m_to is { } to && from.Y + from.Height <= to.Y;

    /// <summary>From: top - to: bottom, i.e. bottom / up (Java <c>isTopBottom</c>).</summary>
    /// <returns>the flag.</returns>
    private bool IsTopBottom()
        => m_from is { } from && m_to is { } to && to.Y + to.Height <= from.Y;

    /// <summary>From: left - to: right, i.e. right o &lt;- o left (Java <c>isLeftRight</c>).</summary>
    /// <returns>the flag.</returns>
    private bool IsLeftRight()
        => m_from is { } from && m_to is { } to && to.X + to.Width <= from.X;

    /// <summary>
    /// Paints the arrow (filled when the transition is conditional), its AND dots and its description
    /// (Java <c>paint</c>). Coordinates are based on the <see cref="WFContentPanel"/>.
    /// </summary>
    /// <param name="g">the graphics of the content panel.</param>
    public void Paint(Graphics g)
    {
        ArgumentNullException.ThrowIfNull(g);
        if (m_from is not { } fromRect || m_to is not { } toRect)
        {
            return;
        }

        var arrow = new List<Point>();
        Point from;
        Point to;

        //
        if (IsRightTop())
        {
            from = AddPoint(arrow, fromRect, SwingConstants.RIGHT, true);
            to = AddPoint(arrow, toRect, SwingConstants.TOP, false);
        }
        else if (IsBottomTop())
        {
            from = AddPoint(arrow, fromRect, SwingConstants.BOTTOM, true);
            to = AddPoint(arrow, toRect, SwingConstants.TOP, false);
        }

        //
        else if (IsTopBottom())
        {
            from = AddPoint(arrow, fromRect, SwingConstants.TOP, true);
            to = AddPoint(arrow, toRect, SwingConstants.BOTTOM, false);
        }
        else if (IsLeftRight())
        {
            from = AddPoint(arrow, fromRect, SwingConstants.LEFT, true);
            to = AddPoint(arrow, toRect, SwingConstants.RIGHT, false);
        }
        else	//	if (isRightLeft())
        {
            from = AddPoint(arrow, fromRect, SwingConstants.RIGHT, true);
            to = AddPoint(arrow, toRect, SwingConstants.LEFT, false);
        }

        /*
         *	Paint arrow:
         *	Unconditional: no fill - black text
         *	Conditional: red fill - red text
         *	Visited: green line
         *	NotVisited: black line
         *	Split/Join: AND: magenta dot -- XOR: -
         */
        var points = arrow.ToArray();
        if (!m_next.IsUnconditional())
        {
            using var fill = new SolidBrush(Color.Red);
            g.FillPolygon(fill, points);	//	fill
        }

        using (var pen = new Pen(m_visited ? Color.Green : Color.Black))
        {
            g.DrawPolygon(pen, points);	//	line
        }

        //	Paint dot for AND from.
        if (m_next.IsFromSplitAnd())
        {
            using var brush = new SolidBrush(Color.Magenta);
            g.FillEllipse(brush, from.X - 3, from.Y - 3, 6, 6);
        }

        //	Paint dot for AND to.
        if (m_next.IsToJoinAnd())
        {
            using var brush = new SolidBrush(Color.Magenta);
            g.FillEllipse(brush, to.X - 3, to.Y - 3, 6, 6);
        }

        //	Paint description in red.
        if (m_description is not null)
        {
            var size = g.MeasureString(m_description, s_lineFont);
            using var brush = new SolidBrush(m_next.IsUnconditional() ? Color.Black : Color.Red);

            //	Mid point.
            var x = from.X < to.X
                ? from.X + ((to.X - from.X) / 2)
                : to.X + ((from.X - to.X) / 2);
            var y = from.Y < to.Y
                ? from.Y + ((to.Y - from.Y) / 2)
                : to.Y + ((from.Y - to.Y) / 2);

            //	Adjust |
            y -= (int)(size.Height * 0.8F) - 3;	//	above center (Java: layout.getAscent() - 3)

            //	Adjust -
            x -= (int)(size.Width / 2F);	//	center (Java: layout.getAdvance() / 2)
            if (x < 2)
            {
                x = 2;
            }

            g.DrawString(m_description, s_lineFont, brush, x, y);
        }
    }

    /// <summary>
    /// Adds the arrow point of a rectangle side and returns the docking position two points away
    /// (Java <c>addPoint</c>).
    /// </summary>
    /// <param name="arrow">the polygon points collected so far.</param>
    /// <param name="rect">the node bounds.</param>
    /// <param name="pos">one of the <see cref="SwingConstants"/> side values.</param>
    /// <param name="from">whether the point is the base (from) or the tip (to) of the arrow.</param>
    /// <returns>the docking position.</returns>
    private static Point AddPoint(List<Point> arrow, Rectangle rect, int pos, bool from)
    {
        var x = rect.X;
        var y = rect.Y;
        Point point;

        if (pos == SwingConstants.TOP)
        {
            x += rect.Width / 2;
            if (from)
            {
                arrow.Add(new Point(x - 2, y));
                arrow.Add(new Point(x + 2, y));
            }
            else
            {
                arrow.Add(new Point(x, y));
            }

            point = new Point(x, y - 2);
        }
        else if (pos == SwingConstants.RIGHT)
        {
            x += rect.Width;
            y += rect.Height / 2;
            if (from)
            {
                arrow.Add(new Point(x, y - 2));
                arrow.Add(new Point(x, y + 2));
            }
            else
            {
                arrow.Add(new Point(x, y));
            }

            point = new Point(x + 2, y);
        }
        else if (pos == SwingConstants.LEFT)
        {
            y += rect.Height / 2;
            if (from)
            {
                arrow.Add(new Point(x, y - 2));
                arrow.Add(new Point(x, y + 2));
            }
            else
            {
                arrow.Add(new Point(x, y));
            }

            point = new Point(x - 2, y);
        }
        else	//	if (pos == SwingConstants.BOTTOM)
        {
            x += rect.Width / 2;
            y += rect.Height;
            if (from)
            {
                arrow.Add(new Point(x - 2, y));
                arrow.Add(new Point(x + 2, y));
            }
            else
            {
                arrow.Add(new Point(x, y));
            }

            point = new Point(x, y + 2);
        }

        return point;
    }

    /// <summary>The string representation (Java <c>toString</c>).</summary>
    /// <returns>the text.</returns>
    public override string ToString()
    {
        var sb = new System.Text.StringBuilder("WFLine[");
        _ = sb.Append(GetAD_WF_Node_ID()).Append("->").Append(GetAD_WF_Next_ID());
        _ = sb.Append(']');
        return sb.ToString();
    }
}
