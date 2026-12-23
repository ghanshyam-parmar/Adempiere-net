using Compiere.Model;
using Compiere.Swing;
using Compiere.Util;

namespace Adempiere.Apps.Graph;

/// <summary>
/// Performance-analysis panel: the header dashboard, the performance-indicator dials of the user's goals and, next to them,
/// the home dashboard with up to two goal graphs. Port of <c>org.adempiere.apps.graph.PAPanel</c> (184 Java lines); this is
/// the tab <c>AMenu</c> adds when the user has performance goals.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JPanel</c> → <see cref="CPanel"/>; <c>BorderLayout</c> → <see cref="Control.Dock"/> (Java's
/// <c>setLayout(new BorderLayout())</c> has no WinForms layout-manager value).</item>
/// <item><c>Box.createVerticalBox()</c>/<c>Box.createHorizontalBox()</c> → a fill/bottom or fill/left-docked panel pair,
/// because WinForms has no box layout: the vertical boxes become the panel plus a <see cref="DockStyle.Top"/> /
/// <see cref="DockStyle.Bottom"/> child, the horizontal boxes become the panel plus <see cref="DockStyle.Left"/> children.
/// <c>Box.createVerticalStrut(5)</c>/<c>Box.createHorizontalStrut(5)</c> → the same spacer panels with 5 pixels; the two
/// <c>Box.createVerticalGlue()</c> calls have no counterpart (there is no flexible filler in a docking layout) and are
/// dropped — their effect is the empty space a docked layout leaves anyway.</item>
/// <item><c>boxV1</c> (the dial column) is put in the same <see cref="CScrollPane"/> with
/// <c>HORIZONTAL_SCROLLBAR_NEVER</c> (<see cref="CScrollPane.HORIZONTAL_SCROLLBAR_NEVER"/>) and the same 190×180 minimum;
/// the dials stack vertically in a top-down <see cref="FlowLayoutPanel"/> inside the scrolling pane, which is the WinForms
/// equivalent of the Java vertical box.</item>
/// <item><c>boxV2.setPreferredSize(new Dimension(120, 120))</c> → <see cref="Control.MinimumSize"/> of the right column
/// (the WinForms layout gives a docked container its space from the parent, so the Java preferred size only matters as a
/// floor).</item>
/// <item><c>t.setMaximumSize(new Dimension(2000, 80))</c> (the logo header) → <see cref="Control.MaximumSize"/> plus a
/// fixed <see cref="Control.Height"/> of 80, which is what the Java maximum size achieved in the vertical box.</item>
/// <item><c>JScrollPane</c> → <see cref="CScrollPane"/>; <c>scrollPane.getViewport().add(...)</c> → the ported pane is its
/// own viewport (it takes the view in its constructor).</item>
/// <item><c>HtmlDashboard</c>, <see cref="PerformanceIndicator"/>, <see cref="Graph"/> and <see cref="PerformanceDetail"/>
/// are the ported sibling classes of this package, so the tab is complete; the HTML pages they show are the raw-text
/// substitution documented on <c>HtmlDashboard</c>.</item>
/// <item><c>ActionListener</c> → the port's action-command handler (<see cref="ActionPerformed(string, PerformanceIndicator)"/>),
/// registered on every indicator exactly as Java registers <c>this</c>.</item>
/// <item><c>Env.getAD_User_ID</c> → <see cref="Env.GetAD_User_ID"/>; <c>MGoal.getUserGoals</c> →
/// <see cref="MGoal.GetUserGoals"/>; both are ported, so <see cref="Get"/> keeps Java's behaviour: <see langword="null"/>
/// when the user has no goals.</item>
/// <item><c>serialVersionUID</c> → <see cref="SerialVersionUid"/>.</item>
/// </list>
/// <para><b>Layout order.</b> WinForms lays docked children out in reverse z-order (the child added last is docked first), so
/// the fill child is added before its docked siblings; the Java <c>BorderLayout.CENTER</c>/<c>WEST</c>/<c>SOUTH</c>
/// constraints are reproduced one for one in the docking order.</para>
/// <para><b>No Java member is omitted.</b> The private static <c>log</c> is kept (Java logs the goal name on action), the
/// private constructor and the static <see cref="Get"/> factory are both ported, and every Java comment is recorded at the
/// place it belongs.</para>
/// </remarks>
public class PAPanel : CPanel
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 4937417260772233929L;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(PAPanel));

    /// <summary>Goals (Java <c>m_goals</c>).</summary>
    private readonly MGoal[] m_goals;

    /// <summary>
    /// Gets the panel when the user has performance goals (Java <c>get</c>).
    /// </summary>
    /// <returns>The panel, or <see langword="null"/> when the user has no goals.</returns>
    public static PAPanel? Get()
    {
        var adUserId = Env.GetAD_User_ID(Env.GetCtx());
        var goals = MGoal.GetUserGoals(Env.GetCtx(), adUserId);
        if (goals.Length == 0)
        {
            return null;
        }

        return new PAPanel(goals);
    }   //	get

    /// <summary>Creates the panel for the user's goals (Java private constructor <c>PAPanel(MGoal[])</c>).</summary>
    /// <param name="goals">The goals.</param>
    private PAPanel(MGoal[] goals)
        : base()
    {
        m_goals = goals;
        Init();
    }   //	PAPanel

    /// <summary>
    /// Builds the panel: header dashboard, dial column in a scroll pane and the right column with the home dashboard and
    /// up to two goal graphs (Java <c>init</c>).
    /// </summary>
    /// <remarks>The Java layout sketch (vertical box = header over horizontal box = dials | html+bars) is reproduced with
    /// docking; see the type remarks for the box → panel substitutions.</remarks>
    private void Init()
    {
        /* BOXES:
         *
         *  boxV   Header
         *        ********
         *          boxH
         *
         *  boxH  *		  *       *
         *  	  * boxV1 * boxV2 *
         *        *       *       *
         *
         *  boxV1   dial1
         *        ********
         *          dial2
         *
         *  boxV2   HTML
         *        ********
         *          boxH1
         *
         *  boxH1 *		  *       *
         *  	  * bar1  * bar2  *
         *        *       *       *
         *
         *
         *   V1 + HTML in scrollpane
         */

        //	HEADER (boxV's north): the logo page. Java: t.setMaximumSize(new Dimension(2000, 80)).
        var header = new HtmlDashboard("http:///local/logo", null, false)
        {
            Dock = DockStyle.Top,
            Height = 80,
            MaximumSize = new Size(2000, 80),
        };

        //	DIALS below HEADER, LEFT (boxV1 inside the scroll pane).
        var dials = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Location = Point.Empty,
            BackColor = Color.Transparent,
        };
        foreach (var goal in m_goals)
        {
            var pi = new PerformanceIndicator(goal);
            pi.AddActionListener(ActionPerformed);
            dials.Controls.Add(pi);
        }

        //	Java: scrollPane.setHorizontalScrollBarPolicy(HORIZONTAL_SCROLLBAR_NEVER); setMinimumSize(new Dimension(190,180)).
        var scrollPane = new CScrollPane(dials, CScrollPane.VERTICAL_SCROLLBAR_AS_NEEDED,
            CScrollPane.HORIZONTAL_SCROLLBAR_NEVER)
        {
            Dock = DockStyle.Left,
            Width = 190,
            MinimumSize = new Size(190, 180),
        };

        //	RIGHT, HTML + Bars (boxV2).
        var contentHtml = new HtmlDashboard("http:///local/home", m_goals, true)
        {
            Dock = DockStyle.Fill,
            MinimumSize = new Size(120, 120),   //	boxV2.setPreferredSize(new Dimension(120, 120))
        };

        //	boxH1: up to two goal graphs.
        var graphRow = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Dock = DockStyle.Bottom,
            Height = 165,
            BackColor = Color.Transparent,
        };
        for (var i = 0; i < Math.Min(2, m_goals.Length); i++)
        {
            if (m_goals[i].GetMeasure() is not null || m_goals[i].AD_Chart_ID > 0)   //	MGoal goal = pi.getGoal();
            {
                graphRow.Controls.Add(new Graph(m_goals[i]) { Size = new Size(200, 160) });
            }
        }

        var right = new CPanel { Dock = DockStyle.Fill };
        //	Fill first, then the bottom row (WinForms docks in reverse z-order).
        right.Controls.Add(contentHtml);
        right.Controls.Add(graphRow);

        //	below HEADER (boxH): dials, 5px space, right column.
        var strut = new Panel { Dock = DockStyle.Left, Width = 5 };
        var content = new CPanel { Dock = DockStyle.Fill };
        content.Controls.Add(right);
        content.Controls.Add(strut);
        content.Controls.Add(scrollPane);

        //	HEADER + below: the fill panel first, the header top last (see the layout-order remark).
        Controls.Add(content);
        Controls.Add(header);
    }   //	init

    /// <summary>
    /// Handles the indicator activation: opens the drill-down window (Java <c>actionPerformed</c>).
    /// </summary>
    /// <param name="actionCommand">The action command (Java read the source instead; the port's listener contract passes
    /// both).</param>
    /// <param name="source">The indicator that fired.</param>
    public void ActionPerformed(string actionCommand, PerformanceIndicator source)
    {
        _ = actionCommand;
        Log.Info(source.Name);
        var goal = source.GetGoal();
        if (goal.GetMeasure() is not null || goal.AD_Chart_ID > 0)
        {
            _ = new PerformanceDetail(goal);
        }
    }   //	actionPerformed
}
