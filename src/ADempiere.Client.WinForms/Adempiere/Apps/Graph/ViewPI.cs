using Compiere.Apps;
using Compiere.Model;
using Compiere.Swing;
using Compiere.Util;

namespace Adempiere.Apps.Graph;

/// <summary>
/// Performance-indicator browser: the form that lists every accessible goal as a <see cref="PerformanceIndicator"/> and opens
/// the detail window of the clicked one. Port of <c>org.adempiere.apps.graph.ViewPI</c> (146 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JPanel</c> â†’ <see cref="CPanel"/>; <c>FormPanel</c>/<c>FormFrame</c> â†’ the ported client's form contract:
/// <see cref="Init"/> takes the owning <see cref="Form"/> (the port has no <c>FormFrame</c>; the same substitution
/// <c>WFActivity</c>/<c>WFPanel</c> document). <c>FormPanel.dispose()</c> â†’ the <see cref="Control.Dispose(bool)"/>
/// override (dispose the frame when it does not own this panel, exactly as <c>WFActivity</c> does) and Java's
/// <c>removeAll()</c> â†’ <see cref="Control.Controls"/>.<c>Clear()</c>.</item>
/// <item><c>BoxLayout(this, BoxLayout.PAGE_AXIS)</c> â†’ a top-down <see cref="FlowLayoutPanel"/> inside the panel: WinForms
/// has no layout-manager value to set on <see cref="Control.LayoutEngine"/>, and a vertical flow is the faithful equivalent
/// of Java's page-axis box (the Java <c>add(pi)</c> loop becomes <c>Controls.Add</c> on that panel, in the same goal
/// order).</item>
/// <item><c>m_frame.pack()</c> (Java <c>sizeIt</c>) has no WinForms counterpart: the port calls
/// <see cref="Control.PerformLayout()"/> so the form still lays itself out from the content's preferred size.</item>
/// <item><c>JScrollPane</c> â†’ <see cref="CScrollPane"/>; <c>m_frame.getContentPane().add(scroll, CENTER)</c> and
/// <c>(confirmPanel, SOUTH)</c> â†’ docking, with the fill child added before the bottom child (WinForms docks in reverse
/// z-order).</item>
/// <item><c>ActionListener</c> â†’ <see cref="ActionPerformed(string, Control?)"/>: the one Java method handles both the
/// <see cref="ConfirmPanel"/> command and the indicator source, and the port keeps that single method. The confirm panel's
/// <c>AppsAction.ActionListenerHandler</c> is passed directly; the indicator's
/// <c>PerformanceIndicator.ActionListenerHandler</c> gets a one-line adapter, because the two ported delegate types differ
/// in their second parameter (the port cannot make Java's single <c>ActionEvent</c> type serve both).</item>
/// <item><c>Level.SEVERE</c> â†’ <see cref="LogLevel.Severe"/>; <c>serialVersionUID</c> â†’ <see cref="SerialVersionUid"/>.</item>
/// </list>
/// <para><b>Added by the port (reported):</b> <see cref="GetWindowNo"/> exposes the stored <c>m_WindowNo</c>. Java assigns
/// that field and never reads it, which would be an unused private field under the workspace's warnings-as-errors rule; the
/// accessor gives it the reader and mirrors the ported <c>AWindow.GetWindowNo</c> idiom. Nothing else is added.</para>
/// <para><b>No Java member is omitted.</b> <see cref="Init"/>, <see cref="SizeIt"/>, the private <see cref="InitPanel"/>,
/// <see cref="ActionPerformed(string, Control?)"/>, the field set and the static logger are all ported; the logger is used
/// exactly where Java uses it.</para>
/// </remarks>
public class ViewPI : CPanel, Compiere.Apps.Forms.FormPanel
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 8022906851004145960L;

    /// <summary>Window number (Java <c>m_WindowNo</c>).</summary>
    private int m_WindowNo;

    /// <summary>The hosting form, or <see langword="null"/> (Java <c>m_frame</c>; Java's type is <c>FormFrame</c>).</summary>
    private System.Windows.Forms.Form? m_frame;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(ViewPI));

    /// <summary>Confirmation panel (Java <c>confirmPanel</c>).</summary>
    private readonly ConfirmPanel m_confirmPanel = new();

    /// <summary>The vertical indicator stack (the port of Java's page-axis <c>BoxLayout</c> on this panel).</summary>
    private readonly FlowLayoutPanel m_indicatorPanel = new()
    {
        FlowDirection = FlowDirection.TopDown,
        WrapContents = false,
        AutoSize = true,
        AutoSizeMode = AutoSizeMode.GrowAndShrink,
        Location = Point.Empty,
        BackColor = Color.Transparent,
    };

    /// <summary>
    /// Initialises the form panel in its host (Java <c>init(int, FormFrame)</c>).
    /// </summary>
    /// <param name="WindowNo">The window number.</param>
    /// <param name="frame">The hosting form, or <see langword="null"/> (the ported client has no <c>FormFrame</c>).</param>
    /// <summary>Initialises the panel through the form contract (Java <c>init(int, FormFrame)</c>).</summary>
    /// <param name="windowNo">the window number.</param>
    /// <param name="frame">the owning form frame.</param>
    void Compiere.Apps.Forms.FormPanel.Init(int windowNo, Compiere.Apps.Forms.FormFrame frame)
        => Init(windowNo, frame.GetCFrame());

    /// <summary>Frees the panel through the form contract (Java <c>dispose()</c>).</summary>
    void Compiere.Apps.Forms.FormPanel.Dispose() => Dispose();

    public void Init(int WindowNo, System.Windows.Forms.Form? frame)
    {
        Log.Fine("");
        m_WindowNo = WindowNo;
        m_frame = frame;
        try
        {
            //	Top Selection Panel is commented out in Java as well:
            //	m_frame.getContentPane().add(selectionPanel, BorderLayout.NORTH);
            //	Center
            InitPanel();
            if (frame is not null)
            {
                var scroll = new CScrollPane(this) { Dock = DockStyle.Fill };
                //	Fill first, then the south panel (WinForms docks in reverse z-order).
                frame.Controls.Add(scroll);
                //	South
                m_confirmPanel.AddActionListener(ActionPerformed);
                frame.Controls.Add(m_confirmPanel);
                m_confirmPanel.Dock = DockStyle.Bottom;
            }
        }
        catch (Exception exception)
        {
            Log.Log(LogLevel.Severe, "", exception);
        }

        SizeIt();
    }   //	init

    /// <summary>The window number the panel was initialised with.</summary>
    /// <returns>The window number.</returns>
    public int GetWindowNo() => m_WindowNo;

    /// <summary>
    /// Sizes the window (Java <c>sizeIt</c>).
    /// </summary>
    /// <remarks>Java called <c>m_frame.pack()</c>; WinForms forms size themselves, so the port performs the layout pass the
    /// pack used to trigger (see the type remarks).</remarks>
    private void SizeIt()
    {
        //	Frame size: Java packs the form frame to the preferred size (FormFrame.pack()), so the indicators are all
        //	visible. The WinForms frame has no pack: the client area is sized to the indicator column plus the confirm bar
        //	and the menu/title bars (the previous 300x300 default clipped the list).
        m_frame?.PerformLayout();

        if (m_frame is CFrame frame)
        {
            var content = Size;
            var confirm = m_confirmPanel.GetPreferredSize(Size.Empty);
            var clientWidth = Math.Max(content.Width, confirm.Width) + 24;
            var clientHeight = content.Height + confirm.Height + 12;
            if (frame.ClientSize.Width < clientWidth || frame.ClientSize.Height < clientHeight)
            {
                frame.ClientSize = new Size(Math.Max(clientWidth, 260), Math.Max(clientHeight, 220));
            }
        }
        //	Dimension size = m_frame.getPreferredSize(); ... (commented out in Java as well)
    }   //	size

    /// <summary>
    /// Initialises the indicator list (Java <c>initPanel</c>).
    /// </summary>
    private void InitPanel()
    {
        //	Java: new BoxLayout(this, BoxLayout.PAGE_AXIS); the port uses the vertical flow panel instead.
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        if (m_indicatorPanel.Parent is null)
        {
            Controls.Add(m_indicatorPanel);
        }

        var goals = MGoal.GetGoals(Env.GetCtx());
        foreach (var goal in goals)
        {
            var pi = new PerformanceIndicator(goal);
            pi.AddActionListener((command, indicator) => ActionPerformed(command, indicator));
            m_indicatorPanel.Controls.Add(pi);
        }
    }   //	initPanel

    /// <summary>
    /// Action listener for the OK button and for the indicator drill-down (Java <c>actionPerformed</c>).
    /// </summary>
    /// <param name="actionCommand">The action command.</param>
    /// <param name="source">The indicator or control that raised the action.</param>
    public void ActionPerformed(string actionCommand, Control? source)
    {
        if (actionCommand == ConfirmPanel.A_OK)
        {
            Dispose();
        }
        else if (source is PerformanceIndicator pi)
        {
            Log.Info(pi.Name);
            var goal = pi.GetGoal();
            if (goal.GetMeasure() is not null || goal.AD_Chart_ID > 0)
            {
                _ = new PerformanceDetail(goal);
            }
        }
    }   //	actionPerformed

    /// <summary>
    /// Releases the panel and, when it does not own this panel, its frame (Java <c>dispose</c>).
    /// </summary>
    /// <param name="disposing">Whether managed resources are being disposed.</param>
    /// <remarks>Java disposed the <c>FormFrame</c> and called <c>removeAll()</c>. In WinForms the form owns its own
    /// lifetime, so the frame is disposed only when it does not own this panel (the same rule and reason as
    /// <c>WFActivity.Dispose</c>); <see cref="Control.Controls"/>.<c>Clear()</c> is Java's <c>removeAll()</c>.</remarks>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            var frame = m_frame;
            m_frame = null;
            if (frame is not null && !frame.IsDisposed && !ReferenceEquals(frame, FindForm()))
            {
                frame.Dispose();
            }

            Controls.Clear();
        }

        base.Dispose(disposing);
    }   //	dispose
}