using System.Globalization;
using Compiere.Grid.Ed;
using Compiere.Model;
using Compiere.Plaf;
using Compiere.Util;

namespace Compiere.Apps.Search;

/// <summary>
/// Schedule panel: paints one day/week/month of resource assignments — a heading per day, the time-slot grid, and the
/// assignment blocks — and opens the assignment dialog on a double click. Port of
/// <c>org.compiere.apps.search.VSchedulePanel</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>JComponent</c>, implements <c>MouseListener</c> and paints in <c>paint(Graphics)</c>. The port is a
/// <see cref="Control"/> that paints in <see cref="OnPaint"/> and handles the double click in
/// <see cref="OnMouseDoubleClick"/> (Swing's <c>mouseClicked</c> with <c>getClickCount() &gt;= 2</c>).</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>paint(Graphics)</c> → <see cref="OnPaint(PaintEventArgs)"/>; <c>Graphics2D</c> → <see cref="Graphics"/>;
/// <c>getClipBounds()</c> → <see cref="PaintEventArgs.ClipRectangle"/>.</item>
/// <item><c>setPreferredSize</c>/<c>setMinimumSize</c>/<c>setMaximumSize</c> → <see cref="Control.MinimumSize"/>/
/// <see cref="Control.MaximumSize"/>/<see cref="Control.Size"/> (a WinForms preferred size is read-only); the Java
/// <c>getPreferredSize()</c> reads become the control's <see cref="Control.Size"/>.</item>
/// <item><c>FontMetrics.stringWidth</c> → <see cref="Graphics.MeasureString(string,Font)"/>; <c>Font("serif", PLAIN,
/// 12)</c> → "Times New Roman" 12.</item>
/// <item><c>BasicStroke</c> → <see cref="Pen"/>: <see cref="VScheduleTimePanel.GetStroke(bool)"/> supplies the same dotted
/// slot pen and solid border pen.</item>
/// <item><c>AttributedString</c>/<c>LineBreakMeasurer</c>/<c>TextLayout</c> (the multi-line assignment text with an italic
/// description) have no WinForms counterpart: the text is drawn with <see cref="Graphics.DrawString(string,Font,Brush,RectangleF,StringFormat)"/>
/// inside the assignment rectangle, which wraps it the same way, but the italic run for the description is not reproduced
/// (a <see cref="Font"/> has no per-run style).</item>
/// <item><c>Color.getColor</c> of the assignment slot: the ported <see cref="MAssignmentSlot"/> omits Java's
/// <c>getColor(boolean)</c> (no <c>java.awt</c> in the model layer), so the same colour decision is implemented here as
/// <see cref="GetColor"/> with the slot's Java status constants.</item>
/// <item><c>getHeading(index)</c> uses <c>DateFormat.getDateInstance(FULL, login locale)</c>; the port formats the date
/// with the culture's long-date pattern ("D") of the login language's <see cref="CultureInfo"/>, which is the .NET
/// equivalent of the FULL date format.</item>
/// <item><c>compiere.plaf.CompiereUtils.paint3Deffect</c> → <see cref="CompiereUtils.Paint3Deffect"/>; <c>fill3DRect</c> →
/// a white fill plus <see cref="ControlPaint.DrawBorder3D"/>.</item>
/// <item><c>Timestamp</c> → <see cref="DateTime"/>; <c>TimeUtil.getDaysBetween</c>/<c>getDayTime</c>/
/// <c>addDays</c> → the ported <see cref="TimeUtil"/> members. <c>new BigDecimal(1)</c> → <c>1m</c>.</item>
/// <item><c>Env.getFrame(this)</c> is not ported: the owner handed to the assignment dialog is
/// <see cref="Control.FindForm"/> (the window the panel is in), the same window Java's helper returned.</item>
/// <item><c>MouseListener</c> (clicked/pressed/released/entered/exited) → the control's mouse events; only the double click
/// carries behaviour in Java, so only <see cref="OnMouseDoubleClick"/> is overridden.</item>
/// <item><c>dispose()</c> → <see cref="Dispose(bool)"/> (Java's <c>dispose</c> name is taken by
/// <see cref="Control.Dispose()"/>).</item>
/// <item><c>ma.setS_Resource_ID/setAssignDateFrom/setQty</c> of a new <c>MResourceAssignment</c> →
/// <see cref="Compiere.Model.PO.Set_ValueOfColumn"/> with the column names: the generated
/// <c>X_S_ResourceAssignment</c> exposes those columns getter-only, the same substitution
/// <see cref="Compiere.Grid.Ed.VAssignmentDialog"/> documents for the identical three columns.</item>
/// </list>
/// <para><b>Port gaps:</b> the italic description run of the assignment text (see above). Java writes two
/// <c>System.out.println</c> diagnostics ("Invalid DateRange", "Existing=…"); both are kept as logger calls so the client has
/// no console writes.</para>
/// </remarks>
public class VSchedulePanel : Control
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = -7779310781236274016L;

    /// <summary>Text margin (Java <c>MARGIN</c>).</summary>
    private const int MARGIN = 2;

    /// <summary>Number of days (Java <c>m_noDays</c>).</summary>
    private int m_noDays = 1;

    /// <summary>Height (Java <c>m_height</c>).</summary>
    private int m_height = 250;

    /// <summary>Day-slot width (Java <c>m_dayWidth</c>).</summary>
    private int m_dayWidth = 170;

    /// <summary>Time panel for the layout information (Java <c>m_timePanel</c>).</summary>
    private VScheduleTimePanel? m_timePanel;

    /// <summary>Assignment slots (Java <c>m_slots</c>).</summary>
    private MAssignmentSlot[]? m_slots;

    /// <summary>Position of the slots (Java <c>m_where</c>).</summary>
    private Rectangle[]? m_where;

    /// <summary>Start date (Java <c>m_startDate</c>).</summary>
    private DateTime? m_startDate;

    /// <summary>Whether new assignments may be created (Java <c>m_createNew</c>).</summary>
    private bool m_createNew;

    /// <summary>Resource id (Java <c>m_S_Resource_ID</c>).</summary>
    private int m_S_Resource_ID;

    /// <summary>The info window for the callback (Java <c>m_infoSchedule</c>).</summary>
    private InfoSchedule? m_infoSchedule;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(VSchedulePanel));

    /// <summary>Creates the panel (Java <c>VSchedulePanel()</c>).</summary>
    public VSchedulePanel()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
            | ControlStyles.OptimizedDoubleBuffer, true);
        SetHeight(250);
    }

    /// <summary>
    /// Sets the type and calculates the number of days (Java <c>setType</c>).
    /// </summary>
    /// <param name="type">the schedule type — see <see cref="VSchedule.TYPE_DAY"/> and friends.</param>
    public void SetType(int type)
    {
        if (type == VSchedule.TYPE_MONTH)
        {
            m_noDays = 31;
        }
        else if (type == VSchedule.TYPE_WEEK)
        {
            m_noDays = 7;
        }
        else
        {
            m_noDays = 1;
        }

        SetPanelSize();
    }   //  setType

    /// <summary>Sets the info window for the callback (Java <c>setInfoSchedule</c>).</summary>
    /// <param name="is">the info window.</param>
    public void SetInfoSchedule(InfoSchedule is_)
    {
        m_infoSchedule = is_;
    }

    /// <summary>Enables or disables creating new assignments (Java <c>setCreateNew</c>).</summary>
    /// <param name="createNew">whether new assignments may be created.</param>
    public void SetCreateNew(bool createNew) => m_createNew = createNew;

    /// <summary>From the height, calculates and sets the size (Java <c>setHeight</c>).</summary>
    /// <param name="height">the height in pixels.</param>
    public void SetHeight(int height)
    {
        m_height = height;
        SetPanelSize();
    }   //  setHeight

    /// <summary>
    /// Calculates and sets the size (Java <c>setSize</c>). Named <see cref="SetPanelSize"/> because it replaces Java's
    /// no-argument <c>setSize()</c> without shadowing a WinForms member.
    /// </summary>
    private void SetPanelSize()
    {
        //  width
        m_dayWidth = 0;
        using (var graphics = CreateGraphics())
        {
            for (var i = 0; i < m_noDays; i++)
            {
                var width = graphics.MeasureString(GetHeading(i), Font).ToSize().Width;
                if (width > m_dayWidth)
                {
                    m_dayWidth = width;
                }
            }
        }

        m_dayWidth += 20;
        if (m_dayWidth < 180)   //  minimum width
        {
            m_dayWidth = 180;
        }

        var w = m_noDays * m_dayWidth;
        //
        var size = new Size(w, m_height);
        MinimumSize = size;
        MaximumSize = size;
        Size = size;
    }   //  setSize

    /// <summary>Sets the time panel for the information about the tile slots (Java <c>setTimePanel</c>).</summary>
    /// <param name="timePanel">the time panel.</param>
    public void SetTimePanel(VScheduleTimePanel timePanel) => m_timePanel = timePanel;

    /**************************************************************************
     *  Set Slots
     *  @param mass Assignment Slots
     *  @param S_Resource_ID resource
     *  @param startDate start date
     *  @param endDate end date
     *************************************************************************/

    /// <summary>
    /// Sets the assignment slots and calculates their rectangles (Java <c>setAssignmentSlots</c>).
    /// </summary>
    /// <param name="mass">the assignment slots.</param>
    /// <param name="sResourceId">the resource.</param>
    /// <param name="startDate">the start date.</param>
    /// <param name="endDate">the end date.</param>
    public void SetAssignmentSlots(MAssignmentSlot[] mass, int sResourceId,
        DateTime startDate, DateTime endDate)
    {
        s_log.Fine("S_Resource_ID=" + sResourceId);
        m_S_Resource_ID = sResourceId;
        m_noDays = TimeUtil.GetDaysBetween(startDate, endDate);
        m_startDate = startDate;
        //
        m_slots = mass;
        m_where = new Rectangle[m_slots.Length];
        //
        //  Calculate Assignments
        for (var i = 0; m_slots is not null && i < m_slots.Length; i++)
        {
            var mas = m_slots[i];
            var dayIndex = TimeUtil.GetDaysBetween(m_startDate, mas.GetStartTime());
            if (dayIndex < 0 || dayIndex >= m_noDays)
            {
                s_log.Warning("Assignment " + i + " Invalid DateRange " + mas.GetInfo());
            }

            //
            var xWidth = m_dayWidth / mas.GetXMax();
            var xStart = dayIndex * m_dayWidth;  //  start day slot
            xStart += mas.GetXPos() * xWidth;    //  offset
            var yStart = (m_timePanel?.GetSlotYStart(mas.GetYStart())) ?? 0;
            var yEnd = (m_timePanel?.GetSlotYEnd(mas.GetYEnd())) ?? 0;
            m_where[i] = new Rectangle(xStart + 1, yStart + 1, xWidth - 1, yEnd - yStart - 1);
        }   //  calculate assignments

        //
        SetPanelSize();
        Invalidate();
    }   //  setAssignmentSlots

    /*************************************************************************/

    /// <summary>
    /// Paints the panel (Java <c>paint(Graphics)</c>).
    /// </summary>
    /// <param name="e">the paint event.</param>
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        var clipBounds = e.ClipRectangle;
        var w = Width;
        var h = Height;

        //  Paint Background
        g.FillRectangle(Brushes.White, 1, 1, w - 2, h - 2);
        ControlPaint.DrawBorder3D(g, new Rectangle(1, 1, w - 2, h - 2), Border3DStyle.Raised);

        if (m_timePanel is null)    //  required
        {
            return;
        }

        var headerHeight = m_timePanel.GetHeaderHeight();

        //  horizontal lines -
        using (var dashed = VScheduleTimePanel.GetStroke(true))
        {
            for (var i = 1; i < m_timePanel.GetSlotCount(); i++)
            {
                var yy = m_timePanel.GetSlotYStart(i);
                g.DrawLine(dashed, 1, yy, w - 2, yy);   //  top horiz line
            }
        }

        //  heading and right vertical lines |
        using (var solid = VScheduleTimePanel.GetStroke(false))
        {
            for (var i = 0; i < m_noDays; i++)
            {
                var where = new Rectangle(i * m_dayWidth, 0, m_dayWidth, headerHeight);
                if (!where.IntersectsWith(clipBounds))
                {
                    continue;
                }

                //  Header Background
                CompiereUtils.Paint3Deffect(g, where, false, true);
                using (var blue = new SolidBrush(Color.Blue))
                {
                    var heading = GetHeading(i);
                    var size = g.MeasureString(heading, Font);
                    var hh = size.Height;
                    g.DrawString(heading, Font, blue,
                        where.X + ((m_dayWidth - size.Width) / 2F),   //  center
                        ((where.Height - hh) / 2F));                  //  center
                }

                //  line
                var xEnd = (i + 1) * m_dayWidth;
                g.DrawLine(solid, xEnd, 1, xEnd, h - 1);   //  right part
            }
        }

        //  Paint Assignments
        for (var i = 0; m_slots is not null && m_where is not null && i < m_slots.Length; i++)
        {
            if (!m_where[i].IntersectsWith(clipBounds))
            {
                continue;
            }

            //  Background
            using (var background = new SolidBrush(GetColor(m_slots[i], true)))
            {
                g.FillRectangle(background, m_where[i]);
            }

            //  Text (Java paints an AttributedString with an italic description; see the type remarks)
            var stringValue = m_slots[i].GetInfoNameDescription();
            var wrappingWidth = m_where[i].Width - (2 * MARGIN);
            var layoutRectangle = new RectangleF(
                m_where[i].X + MARGIN, m_where[i].Y + MARGIN,
                Math.Max(1, wrappingWidth), Math.Max(1, m_where[i].Height - (2 * MARGIN)));
            using var foreground = new SolidBrush(GetColor(m_slots[i], false));
            using var format = new StringFormat
            {
                Trimming = StringTrimming.Word,
                FormatFlags = StringFormatFlags.LineLimit,
            };
            g.DrawString(stringValue, Font, foreground, layoutRectangle, format);
        }   //  assignments

        //  Paint Borders
        using (var solid = VScheduleTimePanel.GetStroke(false))
        {
            g.DrawLine(solid, 1, 1, 1, h - 1);                          //  left
            g.DrawLine(solid, 1, 1, w - 1, 1);                          //  top
            g.DrawLine(solid, 1, headerHeight, w - 1, headerHeight);    //  heading line
            g.DrawLine(solid, w - 1, 1, w - 1, h - 1);                  //  right
            g.DrawLine(solid, 1, h - 1, w - 1, h - 1);                  //  bottom line
        }
    }   //  paint

    /// <summary>
    /// Returns the colour of an assignment slot (the port's substitute for the omitted Java <c>MAssignmentSlot.getColor</c>).
    /// </summary>
    /// <param name="slot">the slot.</param>
    /// <param name="background">whether the background (otherwise the foreground) colour is wanted.</param>
    /// <returns>the colour.</returns>
    /// <remarks>The Java member returns <c>java.awt.Color</c> and is intentionally not ported in the model layer (see its
    /// remarks); the same status mapping is applied here.</remarks>
    private static Color GetColor(MAssignmentSlot slot, bool background)
    {
        //  Not found, Inactive, not available
        if (slot.GetStatus() == MAssignmentSlot.STATUS_NotAvailable)
        {
            return background ? Color.Gray : Color.Magenta;
        }

        //  Holiday
        if (slot.GetStatus() == MAssignmentSlot.STATUS_UnAvailable)
        {
            return background ? Color.Gray : Color.Pink;
        }

        //  Vacation
        if (slot.GetStatus() == MAssignmentSlot.STATUS_NonBusinessDay)
        {
            return background ? Color.LightGray : Color.Red;
        }

        //  Out of normal hours
        if (slot.GetStatus() == MAssignmentSlot.STATUS_NotInSlotDay
            || slot.GetStatus() == MAssignmentSlot.STATUS_NotInSlotTime)
        {
            return background ? Color.LightGray : Color.Black;
        }

        //  Assigned
        if (slot.GetStatus() == MAssignmentSlot.STATUS_NotConfirmed)
        {
            return background ? Color.Blue : Color.White;
        }

        //  Confirmed
        if (slot.GetStatus() == MAssignmentSlot.STATUS_Confirmed)
        {
            return background ? Color.Blue : Color.Black;
        }

        //  Unknown
        return background ? Color.Black : Color.White;
    }

    /// <summary>
    /// Returns the heading of a day index (Java <c>getHeading</c>).
    /// </summary>
    /// <param name="index">the day index.</param>
    /// <returns>the formatted date.</returns>
    private string GetHeading(int index)
    {
        var cal = m_startDate ?? DateTime.Now;
        cal = cal.AddDays(index);
        //
        var locale = Language.GetLoginLanguage().GetLocale();
        return cal.ToString("D", locale);
    }   //  getHeading

    /// <summary>
    /// Double click: opens the assignment dialog for the hit assignment, or creates one (Java <c>mouseClicked</c> with a
    /// click count of two).
    /// </summary>
    /// <param name="e">the mouse event.</param>
    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        base.OnMouseDoubleClick(e);
        s_log.Finer(e.ToString() ?? string.Empty);
        var hitRect = new Rectangle(e.X - 1, e.Y - 1, 3, 3);

        //  Day
        var dayIndex = e.X / m_dayWidth;
        if (dayIndex >= m_noDays)
        {
            dayIndex = m_noDays - 1;
        }

        //  Time
        var timeIndex = m_timePanel?.GetTimeSlotIndex(e.Y) ?? 0;

        //  check if there is an existing assignment
        if (m_slots is not null && m_where is not null)
        {
            for (var i = 0; i < m_slots.Length; i++)
            {
                if (m_where[i].IntersectsWith(hitRect))
                {
                    var mas = m_slots[i];
                    s_log.Fine("Existing=" + mas.GetInfo());
                    if (!mas.IsAssignment())
                    {
                        return;
                    }

                    //
                    var dialog = new VAssignmentDialog(FindForm(), mas.GetMAssignment()!, false, m_createNew);
                    m_infoSchedule!.MAssignmentCallback(dialog.GetMResourceAssignment()!);
                    return;
                }
            }
        }

        if (m_createNew && m_timePanel is not null)
        {
            var ma = new MResourceAssignment(Env.GetCtx(), 0, null);
            //	The generated X_S_ResourceAssignment exposes these columns getter-only, so they are written through the
            //	PO value layer (the same substitution VAssignmentDialog documents).
            ma.Set_ValueOfColumn("S_Resource_ID", m_S_Resource_ID);
            var slotTime = m_timePanel.GetTimeSlot(timeIndex)?.GetStartTime() ?? DateTime.Now;
            ma.Set_ValueOfColumn("AssignDateFrom",
                TimeUtil.GetDayTime(TimeUtil.AddDays(m_startDate, dayIndex) ?? DateTime.Now, slotTime));
            ma.Set_ValueOfColumn("Qty", 1m);
            var dialog = new VAssignmentDialog(FindForm(), ma, false, m_createNew);
            m_infoSchedule!.MAssignmentCallback(dialog.GetMResourceAssignment()!);
        }
    }   //  mouseClicked

    /// <summary>Disposes the panel's references (Java <c>dispose</c>): the callback target and the slot arrays.</summary>
    /// <param name="disposing">whether managed resources are being disposed.</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            m_infoSchedule = null;
            m_timePanel = null;
            m_where = null;
            m_slots = null;
            Controls.Clear();
        }

        base.Dispose(disposing);
    }   //  dispose
}   //  VSchedulePanel
