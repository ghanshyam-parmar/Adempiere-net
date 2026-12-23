using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps;

/// <summary>
/// Waiting dialog: a modeless progress window shown while a long operation runs, with a progress bar that ticks every
/// second. Port of <c>org.compiere.apps.Waiting</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JDialog</c> → the ported <see cref="CDialog"/> (a <see cref="Form"/>); <c>this.getContentPane()</c> work
/// disappears because a WinForms form is its own content pane.</item>
/// <item>Java has two constructor families (a <c>Frame</c> owner and a <c>Dialog</c> owner). WinForms has a single window
/// type, so both collapse into the <see cref="Form"/>-owner constructor, exactly as in <see cref="CDialog"/>; callers that
/// passed a <c>CFrame</c> and callers that passed a <c>CDialog</c> both pass their <see cref="Form"/>.</item>
/// <item><c>ActionListener</c> (Java <c>implements ActionListener</c>) → the .NET <see cref="Timer.Tick"/> event, which is
/// wired to <see cref="ActionPerformed"/>; the ported class keeps the Java method.</item>
/// <item><c>javax.swing.Timer</c> → <see cref="System.Windows.Forms.Timer"/> (interval 1 s, started in the initialiser).</item>
/// <item><c>JProgressBar</c> → <see cref="ProgressBar"/>; <c>setValue</c>/<c>setMaximum</c>/<c>setMinimum</c> →
/// <see cref="ProgressBar.Value"/>/<see cref="ProgressBar.Maximum"/>/<see cref="ProgressBar.Minimum"/>. WinForms throws
/// when a value is set outside <c>[Minimum, Maximum]</c> (Swing does not), so <see cref="ActionPerformed"/> clamps the
/// written value while keeping the Java counter arithmetic.</item>
/// <item><c>Box.createVerticalStrut(8)</c>/<c>createHorizontalStrut(8)</c> around the content pane → the dialog
/// <see cref="Control.Padding"/> (8 points on all sides); the Java <c>BorderLayout(5,5)</c> of the main panel becomes its
/// <see cref="Control.Padding"/>.</item>
/// <item><c>setResizable(false)</c> → <see cref="FormBorderStyle.FixedDialog"/> with the maximize/minimize boxes off;
/// <c>WindowConstants.DO_NOTHING_ON_CLOSE</c> → the <see cref="Form.FormClosing"/> handler that cancels a user close;
/// <c>Cursor.getPredefinedCursor(WAIT_CURSOR)</c> → <see cref="Cursors.WaitCursor"/>.</item>
/// <item><c>Env.getImageIcon("C10030.gif")</c> has no ported counterpart (the port ships no GIF icon set): the label uses
/// the <see cref="AIcon"/> help glyph, the same icon the port gives its help actions.</item>
/// <item><c>setIconTextGap(10)</c> has no WinForms counterpart (label padding covers the spacing).</item>
/// <item><c>AEnv.showCenterWindow(Window, Window)</c> is not ported in <see cref="AEnv"/> (it only has the screen-centred
/// <see cref="AEnv.ShowCenterScreen"/>), so <see cref="ShowCenterWindow"/> and <see cref="PositionCenterWindow"/> are
/// implemented locally with the Java body: centre over the parent bounds, clamp to the working area and offset by the
/// screen insets.</item>
/// <item>The Java fields <c>southPanel</c>/<c>southLayout</c> are not declared: their only Java use is commented out in
/// <c>jbInit</c>, and an unread private field is a compiler warning in C#. <c>bDoNotWait</c> is kept because
/// <c>init</c> hides it.</item>
/// <item><c>dispose()</c> → the override of <see cref="Form.Dispose(bool)"/> (a WinForms form's <c>Dispose()</c> is not
/// virtual); it stops the timer and then disposes, as Java does.</item>
/// </list>
/// </remarks>
public class Waiting : CDialog
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = -2078889004176093095L;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(Waiting));

    /// <summary>Current progress value (Java <c>m_timervalue</c>).</summary>
    private int m_timervalue;

    /// <summary>The ticking timer (Java <c>m_timer</c>).</summary>
    private System.Windows.Forms.Timer? m_timer;

    /// <summary>Main panel (Java <c>mainPanel</c>).</summary>
    private readonly CPanel m_mainPanel = new();

    /// <summary>Do-not-wait button (Java <c>bDoNotWait</c>; hidden unless the user may continue).</summary>
    private readonly CButton m_bDoNotWait = new();

    /// <summary>Info label (Java <c>infoLabel</c>).</summary>
    private readonly CLabel m_infoLabel = new();

    /// <summary>Progress bar (Java <c>progressBar</c>).</summary>
    private readonly ProgressBar m_progressBar = new();

    /// <summary>
    /// Constructor — non modal, as otherwise the process is blocked (Java <c>Waiting(Frame, String, boolean, int)</c>).
    /// </summary>
    /// <param name="owner">the owner.</param>
    /// <param name="text">the message to be displayed.</param>
    /// <param name="canNotWait">whether the user can continue with other work.</param>
    /// <param name="timer">timer ticks (seconds) — if 0 then 10.</param>
    public Waiting(Form? owner, string? text, bool canNotWait, int timer)
        : base(owner, Msg.GetMsg(Env.GetCtx(), "Processing"))
    {
        Init(text, canNotWait, timer);
    }

    /// <summary>
    /// Common initialisation; does not show anything when <paramref name="timer"/> is 1 (Java <c>init</c>).
    /// </summary>
    /// <param name="text">the message to be displayed.</param>
    /// <param name="canNotWait">whether the user can continue with other work.</param>
    /// <param name="timer">timer ticks (seconds) — if less than 5 then 10.</param>
    private void Init(string? text, bool canNotWait, int timer)
    {
        Log.Fine(text + " - Sec=" + timer);
        //	Don't show if 1 sec average.
        if (timer == 1)
        {
            return;
        }

        try
        {
            JbInit();
            SetText(text);
            if (!canNotWait)
            {
                m_bDoNotWait.Visible = false;
            }
        }
        catch (Exception exception)
        {
            Log.Log(LogLevel.Severe, "Waiting", exception);
        }

        //	Set progress Bar.
        m_progressBar.Minimum = 0;
        m_progressBar.Maximum = timer < 5 ? 10 : timer; //	min 2 seconds

        //	Timer.
        m_timer = new System.Windows.Forms.Timer { Interval = 1000 }; //	every second
        m_timer.Tick += (_, e) => ActionPerformed(e);
        m_timer.Start();
        ShowCenterWindow(Owner, this);
    }

    /// <summary>Static layout (Java <c>jbInit()</c>).</summary>
    private void JbInit()
    {
        //	Java: setDefaultCloseOperation(WindowConstants.DO_NOTHING_ON_CLOSE).
        FormClosing += (_, e) =>
        {
            if (e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
            }
        };
        //	Java: setResizable(false).
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        //	Java: setCursor(Cursor.getPredefinedCursor(Cursor.WAIT_CURSOR)).
        Cursor = Cursors.WaitCursor;

        //	Java: 8-point struts around the content pane.
        Padding = new Padding(8);

        //	Java (Waiting.java:138-151): the content pane is a BorderLayout whose CENTER holds mainPanel; mainPanel itself is a
        //	BorderLayout(5,5) with the info label NORTH and the progress bar CENTER. The 8 px struts around the content become the
        //	dialog padding.
        var rootPanel = new CPanel { Dock = DockStyle.Fill };
        var rootLayout = new Compiere.Swing.Layout.BorderLayout();
        rootPanel.SetLayout(rootLayout);
        Controls.Add(rootPanel);
        rootLayout.Add(rootPanel, m_mainPanel, Compiere.Swing.Layout.BorderLayout.CENTER);
        var mainLayout = new Compiere.Swing.Layout.BorderLayout(5, 5);
        m_mainPanel.SetLayout(mainLayout);

        m_infoLabel.Font = global::Adempiere.Plaf.AdempierePLAF.GetFont_Label();
        m_infoLabel.TextAlign = ContentAlignment.MiddleCenter;
        //	Java: setHorizontalTextPosition(SwingConstants.RIGHT).
        m_infoLabel.ImageAlign = ContentAlignment.MiddleRight;
        //	Java: setIcon(Env.getImageIcon("C10030.gif")) — the port has no GIF icon set; the help glyph stands in.
        m_infoLabel.Image = AIcon.GetIcon(AIcon.Help);
        //	Java: setIconTextGap(10) — no counterpart.

        mainLayout.Add(m_mainPanel, m_infoLabel, Compiere.Swing.Layout.BorderLayout.NORTH);
        mainLayout.Add(m_mainPanel, m_progressBar, Compiere.Swing.Layout.BorderLayout.CENTER);

        //	The Java south panel with bDoNotWait is commented out in jbInit (only the button exists and is hidden).
        //	Java: bDoNotWait.setText(...); bDoNotWait.addActionListener(this) — all commented out.
    }

    /// <summary>Sets the info text (Java <c>setText(String)</c>).</summary>
    /// <param name="text">the text.</param>
    public void SetText(string? text) => m_infoLabel.Text = text ?? string.Empty;

    /// <summary>
    /// Timer tick / action listener: advances the progress bar (Java <c>actionPerformed(ActionEvent)</c>).
    /// </summary>
    /// <param name="e">the event.</param>
    //	Java @Override: the ported CDialog.ActionPerformed is not virtual, so this hides it with new (as RecordInfo notes).
    public new void ActionPerformed(EventArgs e)
    {
        _ = e;
        //	Java: if (e.getSource() == bDoNotWait) doNotWait(); — the button listener is commented out in jbInit.
        //	WinForms throws when a progress value is outside [Minimum, Maximum] (Swing tolerates it), so the value is
        //	clamped; the counter arithmetic is the Java one.
        var value = m_timervalue++;
        m_progressBar.Value = Math.Clamp(value, m_progressBar.Minimum, m_progressBar.Maximum);
        if (m_timervalue > m_progressBar.Maximum)
        {
            m_timervalue = m_progressBar.Minimum;
        }
    }

    /// <summary>Sets the timer estimate (Java <c>setTimerEstimate(int)</c>).</summary>
    /// <param name="max">seconds.</param>
    public void SetTimerEstimate(int max) => m_progressBar.Maximum = max;

    /// <summary>
    /// The user does not want to wait for the result and continues with other work: callback and dispose (Java
    /// <c>doNotWait()</c>).
    /// </summary>
    public void DoNotWait()
    {
        //	TODO: callback (as in Java)
        Dispose();
    }

    /// <summary>Disposes the dialog and stops the timer (Java <c>dispose()</c>).</summary>
    /// <param name="disposing">whether managed resources are being disposed.</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing && m_timer is not null)
        {
            m_timer.Stop();
            m_timer.Dispose();
            m_timer = null;
        }

        base.Dispose(disposing);
    }

    /// <summary>
    /// Shows the window centred over its parent (Java <c>AEnv.showCenterWindow(Window, Window)</c>; the ported
    /// <see cref="AEnv"/> has no owner-relative centring, so it is implemented here).
    /// </summary>
    /// <param name="parent">the parent window, or <see langword="null"/>.</param>
    /// <param name="window">the window to show.</param>
    private static void ShowCenterWindow(Form? parent, Form window)
    {
        if (parent is null)
        {
            AEnv.ShowCenterScreen(window);
            return;
        }

        PositionCenterWindow(parent, window);
        AEnv.ShowWindow(window);
    }

    /// <summary>
    /// Centres a window over the parent bounds, clamped to the working area (Java
    /// <c>AEnv.positionCenterWindow(Window, Window)</c>).
    /// </summary>
    /// <param name="parent">the parent window.</param>
    /// <param name="window">the window to position.</param>
    private static void PositionCenterWindow(Form parent, Form window)
    {
        //	Java: screen size less the screen insets (task bar and other adornments) — the working area.
        var screen = Screen.FromControl(window).WorkingArea;

        var size = window.Size;
        //	Fit on screen.
        if (size.Height > screen.Height)
        {
            size.Height = screen.Height;
        }

        if (size.Width > screen.Width)
        {
            size.Width = screen.Width;
        }

        window.Size = size;

        //	Centre in parent.
        var parentBounds = parent.Bounds;
        //	Parent is in the upper left corner.
        if (parentBounds.X == parentBounds.Y && parentBounds.X == 0)
        {
            AEnv.PositionCenterScreen(window);
            return;
        }

        //	Find middle.
        var x = parentBounds.X + ((parentBounds.Width - size.Width) / 2);
        if (x < 0)
        {
            x = 0;
        }

        var y = parentBounds.Y + ((parentBounds.Height - size.Height) / 2);
        if (y < 0)
        {
            y = 0;
        }

        //	Is it on Screen?
        if (x + size.Width > screen.Width)
        {
            x = screen.Width - size.Width;
        }

        if (y + size.Height > screen.Height)
        {
            y = screen.Height - size.Height;
        }

        window.StartPosition = FormStartPosition.Manual;
        window.Location = new Point(screen.X + x, screen.Y + y);
    }
}
