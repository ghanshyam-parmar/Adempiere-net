using Compiere.Apps;
using Compiere.Model;
using Compiere.Swing;

namespace Adempiere.Apps.Graph;

/// <summary>
/// Performance-detail window: the drill-down frame of a goal, holding the user-selectable <see cref="Graph"/> and a
/// confirmation panel. Port of <c>org.adempiere.apps.graph.PerformanceDetail</c> (83 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>CFrame</c> → the ported <see cref="CFrame"/> (a <see cref="Form"/>); the Java content pane
/// (<c>getContentPane().add(barPanel, BorderLayout.CENTER)</c>/<c>(confirmPanel, SOUTH)</c>) becomes docking on the form
/// itself — a WinForms form <i>is</i> its own content pane.</item>
/// <item><c>setIconImage(Adempiere.getImage16())</c> → <c>EnvImages.WindowIcon()</c>: the ported
/// <c>Compiere.Adempiere.GetImage16()</c> returns the 16×16 logo <b>bytes</b> and the client's window icon helper converts
/// the same logo asset into an <see cref="Icon"/> — the substitution the ported <c>AWindow</c> and <c>ALogin</c> already
/// use.</item>
/// <item><c>AEnv.addToWindowManager(this)</c> — <b>documented gap</b>: the ported <see cref="AEnv.AddToWindowManager"/>
/// accepts an <see cref="AWindow"/> only (the client's window manager is the <c>AMenu</c> document/tab shell), so a
/// <see cref="CFrame"/>-based detail window is not registered there. This is the same gap <c>AMenu</c> records for
/// <c>WindowManager</c>/<c>WindowMenu</c>; the window is still shown with <see cref="AEnv.ShowCenterScreen(Form)"/>.</item>
/// <item><c>AEnv.showCenterScreen(this)</c> → <see cref="AEnv.ShowCenterScreen(Form)"/> (same centring, same show).</item>
/// <item><c>ActionListener</c> → <see cref="ActionPerformed(string, Control?)"/>, registered on the
/// <see cref="ConfirmPanel"/> with the ported <c>AppsAction.ActionListenerHandler</c> signature; Java's
/// <c>e.getActionCommand().equals(ConfirmPanel.A_OK)</c> is the same string comparison against
/// <see cref="ConfirmPanel.A_OK"/>.</item>
/// <item><c>dispose()</c> → <see cref="Form.Dispose()"/> (WinForms' close-and-release).</item>
/// <item><c>serialVersionUID</c> → <see cref="SerialVersionUid"/>.</item>
/// </list>
/// <para><b>Layout order.</b> The fill child is added before the bottom child, because WinForms docks in reverse z-order;
/// the Java <c>CENTER</c>/<c>SOUTH</c> constraints are reproduced exactly.</para>
/// <para><b>No Java member is omitted.</b> Both fields are kept (<see cref="m_barPanel"/> and <see cref="m_confirmPanel"/>),
/// the constructor, the private <c>init()</c> and <c>actionPerformed</c> are all ported; Java declares no logger, so the
/// port adds none either.</para>
/// </remarks>
public class PerformanceDetail : CFrame
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = -5994488373513922522L;

    /// <summary>The graph panel with the user chart-type selector (Java <c>barPanel</c>).</summary>
    private readonly Graph m_barPanel;

    /// <summary>The confirmation panel with the OK button (Java <c>confirmPanel</c>).</summary>
    private readonly ConfirmPanel m_confirmPanel = new();

    /// <summary>
    /// Creates and shows the detail window of a goal (Java <c>PerformanceDetail(MGoal)</c>). Called from
    /// <see cref="PAPanel"/> and <see cref="ViewPI"/>.
    /// </summary>
    /// <param name="goal">The goal.</param>
    public PerformanceDetail(MGoal goal)
        : base(goal.Name)
    {
        //	Java: setIconImage(Adempiere.getImage16()).
        Icon = EnvImages.WindowIcon();
        m_barPanel = new Graph(goal, true);
        Init();
        //	Java: AEnv.addToWindowManager(this) - the ported AEnv registers AWindow only (documented gap).
        AEnv.ShowCenterScreen(this);
    }   //	PerformanceDetail

    /// <summary>Static init (Java <c>init</c>).</summary>
    private void Init()
    {
        //	Fill first, then the south panel (WinForms docks in reverse z-order).
        Controls.Add(m_barPanel);
        m_barPanel.Dock = DockStyle.Fill;
        Controls.Add(m_confirmPanel);

        //	Java pack()s the dialog from its preferred sizes; WinForms needs the size set explicitly (the default 300x300
        //	squeezes the panel and hides the buttons).
        ClientSize = new Size(620, 460);
        MinimumSize = new Size(480, 340);
        StartPosition = FormStartPosition.CenterParent;
        m_confirmPanel.Dock = DockStyle.Bottom;
        m_confirmPanel.AddActionListener(ActionPerformed);
    }   //	init

    /// <summary>
    /// Action listener: closes the window on OK (Java <c>actionPerformed</c>).
    /// </summary>
    /// <param name="actionCommand">The action command.</param>
    /// <param name="source">The control that raised the action (Java used the event source; kept for the port's shared
    /// listener signature).</param>
    public void ActionPerformed(string actionCommand, Control? source)
    {
        _ = source;
        if (actionCommand == ConfirmPanel.A_OK)
        {
            Dispose();
        }
    }   //	actionPerformed
}
