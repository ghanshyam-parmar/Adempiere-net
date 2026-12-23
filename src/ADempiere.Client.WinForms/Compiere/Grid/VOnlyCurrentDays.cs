using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Grid;

/// <summary>
/// Queries how many days back history is displayed as current. Port of
/// <c>org.compiere.grid.VOnlyCurrentDays</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>CDialog</c> and implements <c>ActionListener</c>; the port keeps the five buttons, the selected
/// day count and the cancel flag, and reproduces the Java constructor behaviour of showing the dialog.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JDialog</c>/<c>CDialog</c> → <see cref="Form"/>/<see cref="CDialog"/>; <c>Frame</c> → <see cref="Form"/>. The
/// Java dialog is modal (<c>super(parent, title, true)</c>), so the port creates it with <c>modal = true</c>.</item>
/// <item><c>CPanel</c> with Swing's default <c>FlowLayout</c> → <see cref="FlowLayoutPanel"/>, the layout whose behaviour
/// Java relied on (the buttons are added without constraints and flow left to right).</item>
/// <item><c>getContentPane().add(mainPanel, BorderLayout.CENTER)</c> → <see cref="Control.Dock"/> = Fill.</item>
/// <item><c>Point</c> → <see cref="Point"/>; <c>pack()</c> → <see cref="Form.AutoSize"/> with
/// <see cref="AutoSizeMode.GrowAndShrink"/> plus <see cref="Control.CreateControl"/> and
/// <see cref="Control.PerformLayout"/> (the packed size then <i>is</i> <see cref="Control.Width"/>);
/// <c>getPreferredSize().getWidth()</c> → <see cref="Control.Width"/>; <c>setLocation(Point)</c> →
/// <see cref="Form.Location"/>.</item>
/// <item><c>setVisible(true)</c> at the end of the Java constructor → <see cref="Form.ShowDialog"/>: the Java call blocks
/// until the dialog is disposed, which is exactly what a modal <see cref="Form.ShowDialog()"/> does, so the Java caller's
/// sequence (<c>new VOnlyCurrentDays(...)</c>, then <c>isCancel()</c>/<c>getCurrentDays()</c>) keeps working.</item>
/// <item><c>setMargin(Insets)</c> → the button's <see cref="Control.Padding"/> (<c>Insets</c> → <see cref="Padding"/>);
/// <c>setDefaultCapable(true)</c> has no counterpart — the default button is the form's
/// <see cref="Form.AcceptButton"/>, which is set to the day button like Java's
/// <c>getRootPane().setDefaultButton</c>.</item>
/// <item><c>JComponent.setToolTipText</c> → a <see cref="ToolTip"/> component, because a WinForms control only shows a
/// tooltip through a provider (the port's usual tooltip substitution).</item>
/// <item><c>setDefaultCloseOperation(WindowConstants.DISPOSE_ON_CLOSE)</c> needs no call: a WinForms form shown with
/// <see cref="Form.ShowDialog"/> is disposed when it closes (see <see cref="CDialog"/>).</item>
/// <item><c>WindowAdapter.windowClosing</c> → <see cref="Form.FormClosing"/>: it sets the cancel flag when the user closes
/// the window, and is not raised by the <c>dispose()</c> the button handlers call (Java's <c>dispose()</c> did not raise
/// <c>windowClosing</c> either).</item>
/// <item><c>e.getSource()</c> → the event <c>sender</c>; the ported buttons' <c>Click</c> events all route to
/// <see cref="ActionPerformed"/>.</item>
/// </list>
/// </remarks>
public class VOnlyCurrentDays : CDialog
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = 2619306709535014989L;

    /// <summary>The button panel (Java <c>mainPanel</c>).</summary>
    private readonly FlowLayoutPanel mainPanel = new()
    {
        FlowDirection = FlowDirection.LeftToRight,
        WrapContents = false,
        AutoSize = true,
        AutoSizeMode = AutoSizeMode.GrowAndShrink,
        Dock = DockStyle.Fill,
        BackColor = Color.Transparent,
    };

    /// <summary>All history (Java <c>bShowAll</c>).</summary>
    private readonly CButton bShowAll = new();

    /// <summary>One month back (Java <c>bShowMonth</c>).</summary>
    private readonly CButton bShowMonth = new();

    /// <summary>One week back (Java <c>bShowWeek</c>).</summary>
    private readonly CButton bShowWeek = new();

    /// <summary>One day back (Java <c>bShowDay</c>).</summary>
    private readonly CButton bShowDay = new();

    /// <summary>One year back (Java <c>bShowYear</c>).</summary>
    private readonly CButton bShowYear = new();

    /// <summary>Days (0 = all) (Java <c>m_days</c>).</summary>
    private int m_days;

    /// <summary>Whether the dialog was cancelled (Java <c>m_isCancel</c>).</summary>
    private bool m_isCancel;

    /// <summary>Button margin (Java <c>s_margin</c>, an <c>Insets</c> → <see cref="Padding"/>).</summary>
    private static readonly Padding s_margin = new(2);

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(VOnlyCurrentDays));

    /// <summary>
    /// Tooltip provider for the button panel (port-only: Java set the tooltip on the component, WinForms needs a
    /// provider).
    /// </summary>
    private readonly ToolTip m_toolTip = new();

    /// <summary>
    /// Creates and shows the dialog (Java <c>VOnlyCurrentDays(Frame parent, Point buttonLocation)</c>).
    /// </summary>
    /// <param name="parent">the parent frame.</param>
    /// <param name="buttonLocation">the lower left corner of the button the dialog is anchored to.</param>
    public VOnlyCurrentDays(Form? parent, Point buttonLocation)
        : base(parent, Msg.GetMsg(Env.GetCtx(), "VOnlyCurrentDays", true), true)
    {
        try
        {
            JbInit();
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, "VOnlyCurrentDays", e);
        }

        //	Java: pack(), then centre the dialog over the button.
        CreateControl();
        PerformLayout();
        buttonLocation.X -= Width / 2;
        Location = buttonLocation;

        //	Java: setVisible(true) — a modal dialog, so the constructor blocks until it is disposed, as it did in Java.
        ShowDialog();
    }

    /// <summary>Static initialisation and layout (Java <c>jbInit</c>).</summary>
    private void JbInit()
    {
        ConfigureButton(bShowAll, "All");
        ConfigureButton(bShowYear, "Year");
        ConfigureButton(bShowMonth, "Month");
        ConfigureButton(bShowWeek, "Week");
        ConfigureButton(bShowDay, "Day");

        //	Java: mainPanel.add(...) in this order.
        mainPanel.Controls.Add(bShowDay);
        mainPanel.Controls.Add(bShowWeek);
        mainPanel.Controls.Add(bShowMonth);
        mainPanel.Controls.Add(bShowYear);
        mainPanel.Controls.Add(bShowAll);

        //	Java: mainPanel.setToolTipText(Msg.getMsg(ctx, "VOnlyCurrentDays", false)).
        m_toolTip.SetToolTip(mainPanel, Msg.GetMsg(Env.GetCtx(), "VOnlyCurrentDays", false));

        Controls.Add(mainPanel);

        //	Java: getRootPane().setDefaultButton(bShowDay).
        AcceptButton = bShowDay;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;

        FormClosing += (_, _) => m_isCancel = true;
    }

    /// <summary>
    /// Applies the text, margin and click handler of one of the buttons (Java's per-button
    /// <c>setText</c>/<c>setMargin</c>/<c>addActionListener</c> block).
    /// </summary>
    /// <param name="button">the button.</param>
    /// <param name="message">the AD_Message key of its text.</param>
    private void ConfigureButton(CButton button, string message)
    {
        button.Text = Msg.GetMsg(Env.GetCtx(), message);
        button.Padding = s_margin;
        button.Click += ActionPerformed;
    }

    /// <summary>
    /// Records the selected number of days and closes the dialog (Java <c>actionPerformed</c>).
    /// </summary>
    /// <param name="sender">the button that was clicked (Java <c>e.getSource()</c>).</param>
    /// <param name="e">the event arguments.</param>
    public void ActionPerformed(object? sender, EventArgs e)
    {
        _ = e;
        if (ReferenceEquals(sender, bShowDay))
        {
            m_days = 1;
        }
        else if (ReferenceEquals(sender, bShowWeek))
        {
            m_days = 7;
        }
        else if (ReferenceEquals(sender, bShowMonth))
        {
            m_days = 31;
        }
        else if (ReferenceEquals(sender, bShowYear))
        {
            m_days = 365;
        }
        else
        {
            m_days = 0;     //	all
        }

        Dispose();
    }

    /// <summary>The selected number of days (Java <c>getCurrentDays</c>).</summary>
    /// <returns>the days, or 0 for all history.</returns>
    public int GetCurrentDays() => m_days;

    /// <summary>Whether the user cancelled the dialog (Java <c>isCancel</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsCancel() => m_isCancel;
}
