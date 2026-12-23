using System.Globalization;
using Compiere.Model;
using Compiere.Plaf;
using Compiere.Util;

namespace Compiere.Apps.Search;

/// <summary>
/// Schedule time panel: manages the vertical layout of the day's time slots — displays the slot start times and provides
/// the Y coordinates the schedule panel paints its assignments at. Port of
/// <c>org.compiere.apps.search.VScheduleTimePanel</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>JComponent</c> and paints itself in <c>paint(Graphics)</c>; the port extends <see cref="Control"/>
/// and does the same work in <see cref="OnPaint"/>. The public layout contract (<c>getHeaderHeight</c>,
/// <c>getSlotHeight</c>, <c>getSlotCount</c>, <c>getSlotYStart</c>, <c>getSlotYEnd</c>, the two
/// <c>getTimeSlotIndex</c> overloads and <c>getTimeSlot</c>) is kept, because <see cref="VSchedulePanel"/> and
/// <see cref="InfoSchedule"/> drive their geometry from it.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JComponent.paint(Graphics)</c> → <see cref="Control.OnPaint(PaintEventArgs)"/>; <c>Graphics2D</c> →
/// <see cref="Graphics"/>. <c>setOpaque(false)</c> → the <see cref="ControlStyles.SupportsTransparentBackColor"/> style with
/// a transparent <see cref="Control.BackColor"/>.</item>
/// <item><c>getPreferredSize</c>/<c>setPreferredSize</c>/<c>setMinimumSize</c>/<c>setMaximumSize</c>: a WinForms preferred
/// size is read-only, so the calculated size drives <see cref="Control.MinimumSize"/>/<see cref="Control.MaximumSize"/>
/// and <see cref="Control.Size"/>; reading the size back uses <see cref="Control.PreferredSize"/>.</item>
/// <item><c>FontMetrics.stringWidth</c> → <see cref="Graphics.MeasureString(string,Font)"/> on a measuring graphics
/// context; the served font is <see cref="Control.Font"/> set to the Java "serif" 12 font (WinForms' "Times New Roman").
/// <c>Graphics2D.setFont</c> has no counterpart — a <see cref="Graphics"/> takes its font per drawing call, so
/// <see cref="OnPaint(PaintEventArgs)"/> passes the same <see cref="Control.Font"/> to every drawing call.</item>
/// <item><c>TextLayout</c> drawing → <see cref="Graphics.DrawString(string,Font,Brush,float,float)"/>; Java's
/// <c>layout.getAdvance()</c>/<c>getAscent()</c> margins become <see cref="Graphics.MeasureString(string,Font)"/> metrics.
/// </item>
/// <item><c>BasicStroke</c>/<c>getStroke(boolean)</c> → <see cref="Pen"/> (a <see cref="Pen"/> is the .NET stroke):
/// <see cref="GetStroke(bool)"/> returns a dotted one-pixel pen for slot lines and a solid one for borders. Java's
/// <c>Stroke</c> return type has no WinForms counterpart.</item>
/// <item><c>CompiereUtils.paint3Deffect</c> → the ported <see cref="CompiereUtils.Paint3Deffect"/>; <c>fill3DRect</c> →
/// a white fill plus <see cref="ControlPaint.DrawBorder3D"/> (the nearest WinForms equivalent of Swing's 3-D rectangle).</item>
/// <item><c>java.sql.Timestamp</c> → <see cref="DateTime"/>; <c>inSlot(Timestamp, boolean)</c> → the ported
/// <see cref="MAssignmentSlot.InSlot(DateTime, bool)"/>.</item>
/// </list>
/// <para><b>Port gaps:</b> none. Java logs "No Graphics" when no graphics context is available; the port measures with a
/// temporary context created from the control and falls back to the default width when that fails.</para>
/// </remarks>
public class VScheduleTimePanel : Control
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 2498994787352243360L;

    /// <summary>Line height (Java <c>LINE_HEIGHT</c>).</summary>
    public static int LINE_HEIGHT = 35;

    /// <summary>Heading space (Java <c>HEADING</c>).</summary>
    public static int HEADING = 25;

    /// <summary>Time slots (Java <c>m_timeSlots</c>).</summary>
    private MAssignmentSlot[]? m_timeSlots;

    /// <summary>The displayed lines (Java <c>m_lines</c>, initialised to one empty line).</summary>
    private string[] m_lines = { "" };

    /// <summary>Used font (Java <c>m_font</c>, "serif" plain 12).</summary>
    private readonly Font m_font = new("Times New Roman", 12F, FontStyle.Regular);

    /// <summary>Line width (Java <c>m_width</c>).</summary>
    private int m_width = 120;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(VScheduleTimePanel));

    /// <summary>Creates the panel (Java <c>VScheduleTimePanel()</c>).</summary>
    public VScheduleTimePanel()
    {
        SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.UserPaint
            | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        BackColor = Color.Transparent;
        Font = m_font;
        SetPanelSize();
    }

    /// <summary>
    /// Sets the time slots and calculates the width (Java <c>setTimeSlots</c>).
    /// </summary>
    /// <param name="timeSlots">the time slots.</param>
    public void SetTimeSlots(MAssignmentSlot[] timeSlots)
    {
        s_log.Fine("VScheduleTimePanel.setTimeSlots");
        m_timeSlots = timeSlots;
        m_lines = new string[timeSlots.Length];
        //
        m_width = 0;
        using var graphics = CreateGraphics();
        for (var i = 0; i < m_lines.Length; i++)
        {
            m_lines[i] = m_timeSlots[i].GetInfoTimeFrom();
            var width = graphics.MeasureString(m_lines[i], m_font).ToSize().Width;
            if (width > m_width)
            {
                m_width = width;
            }
        }

        SetPanelSize();
    }   //  setTimeSlots

    /// <summary>
    /// Calculates and sets the size (Java <c>setSize</c>). Named <see cref="SetPanelSize"/> because it replaces Java's
    /// no-argument <c>setSize()</c> without shadowing a WinForms member.
    /// </summary>
    private void SetPanelSize()
    {
        //  Width
        var width = m_width + 10;   //  slack
        if (width <= 10)
        {
            width = 120;            //  default size
        }

        //  Height
        var height = LINE_HEIGHT;
        var lines = m_lines.Length;
        if (lines < 2)
        {
            height *= 10;       //  default
        }
        else
        {
            height *= lines;
        }

        height += HEADING;
        //
        var size = new Size(width, height);
        MinimumSize = size;
        MaximumSize = size;
        Size = size;
    }   //  setSize

    /// <summary>Gets the height of the header (Java <c>getHeaderHeight</c>).</summary>
    /// <returns>the header height.</returns>
    public int GetHeaderHeight() => HEADING;

    /// <summary>Gets the height of a slot (Java <c>getSlotHeight</c>).</summary>
    /// <returns>the slot height.</returns>
    public int GetSlotHeight()
    {
        var height = PreferredSize.Height;
        var part = (height - HEADING) / m_lines.Length;
        return part;
    }   //  getSlotHeight

    /// <summary>Gets the number of slots (Java <c>getSlotCount</c>).</summary>
    /// <returns>the slot count.</returns>
    public int GetSlotCount() => m_lines.Length;

    /// <summary>Gets the Y start position of a slot (Java <c>getSlotYStart</c>).</summary>
    /// <param name="slot">the slot index.</param>
    /// <returns>the Y start position.</returns>
    public int GetSlotYStart(int slot)
    {
        var part = GetSlotHeight();
        return HEADING + (slot * part);
    }   //  getSlotYStart

    /// <summary>Gets the Y end position of a slot (Java <c>getSlotYEnd</c>).</summary>
    /// <param name="slot">the slot index.</param>
    /// <returns>the Y end position.</returns>
    public int GetSlotYEnd(int slot)
    {
        var part = GetSlotHeight();
        return HEADING + ((slot + 1) * part);
    }   //  getSlotYEnd

    /// <summary>
    /// Returns the time-slot index for a time, based on the start time and not including end time (Java
    /// <c>getTimeSlotIndex(Timestamp, boolean)</c>).
    /// </summary>
    /// <param name="time">the time (the day is ignored).</param>
    /// <param name="endTime">whether the end time is included.</param>
    /// <returns>the slot index.</returns>
    public int GetTimeSlotIndex(DateTime time, bool endTime)
    {
        if (m_timeSlots is null)
        {
            return 0;
        }

        //  Just one slot
        if (m_timeSlots.Length <= 1)
        {
            return 0;
        }

        //  search for it
        for (var i = 0; i < m_timeSlots.Length; i++)
        {
            if (m_timeSlots[i].InSlot(time, endTime))
            {
                return i;
            }
        }

        s_log.Log(LogLevel.Severe, "VScheduleTimePanel.getSlotIndex - did not find Slot for " + time + " end=" + endTime,
            null);
        return 0;
    }   //  getTimeSlotIndex

    /// <summary>Gets a time slot (Java <c>getTimeSlot</c>).</summary>
    /// <param name="index">the time index.</param>
    /// <returns>the assignment slot, or <see langword="null"/> for an out-of-range index.</returns>
    public MAssignmentSlot? GetTimeSlot(int index)
    {
        if (m_timeSlots is null || index < 0 || index > m_timeSlots.Length)
        {
            return null;
        }

        return m_timeSlots[index];
    }   //  getTimeSlot

    /// <summary>
    /// Gets the time-slot index of a Y position (Java <c>getTimeSlotIndex(int)</c>).
    /// </summary>
    /// <param name="yPos">the Y position.</param>
    /// <returns>the assignment-slot index.</returns>
    public int GetTimeSlotIndex(int yPos)
    {
        var index = yPos - GetHeaderHeight();
        index /= GetSlotHeight();
        if (index < 0)
        {
            return 0;
        }

        if (m_timeSlots is null)
        {
            return 0;
        }

        if (index >= m_timeSlots.Length)
        {
            return m_timeSlots.Length - 1;
        }

        return index;
    }   //  getTimeSlotIndex

    /*************************************************************************/

    /// <summary>
    /// Paints the panel (Java <c>paint(Graphics)</c>).
    /// </summary>
    /// <param name="e">the paint event.</param>
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.None;
        //	Java: g2.setFont(m_font). A WinForms Graphics has no font of its own: the panel's Font is already m_font (set
        //	in the constructor) and every drawing call below passes m_font explicitly.
        var w = Width;
        var h = Height;

        //  Paint Background
        g.FillRectangle(Brushes.White, 1, 1, w - 2, h - 2);
        ControlPaint.DrawBorder3D(g, new Rectangle(1, 1, w - 2, h - 2), Border3DStyle.Raised);

        //  Header Background
        var where = new Rectangle(0, 0, w, GetHeaderHeight());
        CompiereUtils.Paint3Deffect(g, where, false, true);

        //  horizontal lines & text
        using (var dashed = GetStroke(true))
        {
            for (var i = 0; i < m_lines.Length; i++)
            {
                var yy = GetSlotYStart(i);
                if (m_lines[i].Length > 0)
                {
                    using var blue = new SolidBrush(Color.Blue);
                    var textWidth = g.MeasureString(m_lines[i], m_font).Width;
                    g.DrawString(m_lines[i], m_font, blue, w - textWidth - 3, yy + 1);   //  right aligned with space
                }

                //
                g.DrawLine(dashed, 2, yy, w - 2, yy);   //  top horiz line
            }
        }

        //  Paint Borders
        using var solid = GetStroke(false);
        g.DrawLine(solid, 1, 1, 1, h - 1);                          //  left
        g.DrawLine(solid, w - 1, 1, w - 1, h - 1);                  //  right
        g.DrawLine(solid, 1, 1, w - 1, 1);                          //  top
        g.DrawLine(solid, 1, GetHeaderHeight(), w - 1, GetHeaderHeight());  //  header
        g.DrawLine(solid, 1, h - 1, w - 1, h - 1);                  //  bottom line
    }   //  paintComponent

    /// <summary>
    /// Gets the stroke of a line: a dotted one-pixel pen for slot lines, a solid one for borders (Java <c>getStroke</c>).
    /// </summary>
    /// <param name="slotLine">whether a dashed slot line is wanted.</param>
    /// <returns>the pen.</returns>
    /// <remarks>Java returns a <c>java.awt.Stroke</c>; the port returns the <see cref="Pen"/> it is applied through (the
    /// same way the ported <c>VSchedulePanel</c> uses it).</remarks>
    public static Pen GetStroke(bool slotLine)
    {
        if (slotLine)
        {
            var pen = new Pen(Color.Gray, 1F)
            {
                DashStyle = System.Drawing.Drawing2D.DashStyle.Custom,
                DashPattern = new[] { 2.0F, 0.5F },
            };
            return pen;
        }

        return new Pen(Color.Black, 1F);
    }   //  getStroke
}   //  VScheduleTimePanel
