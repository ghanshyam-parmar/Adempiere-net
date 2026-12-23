using Adempiere.Plaf;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps;

/// <summary>
/// Status bar: the status line, the record-count/DB status and the info line of a window. Port of
/// <c>org.compiere.apps.StatusBar</c> (implements <see cref="IStatusBar"/>).
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JPanel</c> + <c>BorderLayout</c> → a <see cref="CPanel"/> whose three labels dock
/// (<see cref="DockStyle.Top"/> for the info line, <see cref="DockStyle.Right"/> for the DB status and
/// <see cref="DockStyle.Fill"/> for the status line). The Java <c>BorderLayout</c> gaps (hgap/vgap 2) become the label
/// <see cref="Control.Margin"/>s.</item>
/// <item><c>JLabel</c> → <see cref="CLabel"/>; <c>setOpaque(false)</c> is the ported label's transparent background;
/// <c>setHorizontalAlignment(SwingConstants.CENTER)</c> → <see cref="Label.TextAlign"/>;
/// <c>setHorizontalTextPosition</c> has no WinForms counterpart for a text-only label.</item>
/// <item><c>BorderFactory.createEtchedBorder()</c> → <see cref="BorderFactory.CreateEtchedBorder"/>,
/// <c>BorderFactory.createLineBorder(Color)</c> → <see cref="BorderFactory.CreateLineBorder(Color)"/>.</item>
/// <item><c>java.awt.event.MouseAdapter</c> (the Java inner class <c>StatusBar_mouseAdapter</c>) → the nested
/// <see cref="StatusBarMouseAdapter"/> wired to <see cref="Control.Click"/>.</item>
/// <item><c>Env.getFrame(Component)</c> has no port in the ported <see cref="Env"/>: the equivalent is
/// <see cref="Control.FindForm"/>, which walks the same control tree up to the owning window.</item>
/// <item><c>Thread.yield()</c> → <see cref="Thread.Yield"/>.</item>
/// <item><c>AdempierePLAF</c> (Java <c>org.adempiere.plaf</c>) → the ported
/// <see cref="Adempiere.Plaf.AdempierePLAF"/>.</item>
/// </list>
/// </remarks>
public class StatusBar : CPanel, IStatusBar
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 1465783013058042860L;

    /// <summary>Status line (Java <c>statusLine</c>).</summary>
    private readonly CLabel m_statusLine = new();

    /// <summary>DB/record status (Java <c>statusDB</c>).</summary>
    private readonly CLabel m_statusDB = new();

    /// <summary>Info line (Java <c>infoLine</c>).</summary>
    private readonly CLabel m_infoLine = new();

    /// <summary>Whether the status line carries an error (Java <c>mt_error</c>).</summary>
    private bool m_mtError;

    /// <summary>Status line text (Java <c>mt_text</c>).</summary>
    private string? m_mtText;

    /// <summary>DB status text (Java <c>m_text</c>).</summary>
    private string? m_text;

    /// <summary>The last data status event (Java <c>m_dse</c>).</summary>
    private DataStatusEvent? m_dse;

    /// <summary>Creates the standard status bar (Java <c>StatusBar()</c>).</summary>
    public StatusBar()
        : this(false)
    {
    }

    /// <summary>Creates a status bar with additional info (Java <c>StatusBar(boolean)</c>).</summary>
    /// <param name="withInfo">whether the info line is shown.</param>
    public StatusBar(bool withInfo)
    {
        //	Java's status bar is a JPanel in BorderLayout.SOUTH, so it takes the height of its labels (~23 px). A docked
        //	WinForms panel claims whatever the parent's dock layout leaves, which in the Info windows was the whole south panel
        //	and pushed the confirm panel to zero height (no OK/Cancel buttons at all). A fixed height keeps every layout honest.
        AutoSize = false;
        Height = 28;
        MinimumSize = new Size(0, 28);
        JbInit();
        Name = "statusBar";
        if (!withInfo)
        {
            m_infoLine.Visible = false;
        }
    }

    /// <summary>
    /// Static layout: etches the two status labels, colours the DB status blue and docks the three labels
    /// (Java <c>jbInit()</c>).
    /// </summary>
    private void JbInit()
    {
        m_statusLine.SetBorder(BorderFactory.CreateEtchedBorder());
        m_statusLine.Text = "statusLine";
        m_statusLine.TabStop = false;

        m_statusDB.ForeColor = global::Adempiere.Plaf.AdempierePLAF.GetTextColor_Label();
        m_statusDB.SetBorder(BorderFactory.CreateEtchedBorder());
        m_statusDB.Text = "#";
        m_statusDB.TabStop = false;
        m_statusDB.Click += new StatusBarMouseAdapter(this).MouseClicked;

        m_infoLine.Font = AdempierePLAF.GetFont_Label();
        m_infoLine.SetBorder(BorderFactory.CreateLineBorder(AdempierePLAF.GetSecondary2()));
        m_infoLine.TextAlign = ContentAlignment.MiddleCenter;
        m_infoLine.Text = "info";

        //	Java: BorderLayout(CENTER/EAST/NORTH) with hgap/vgap 2. The Fill child is added first so the top/right
        //	children keep their edge space (WinForms dock layout order).
        m_statusLine.Margin = new Padding(2);
        m_statusDB.Margin = new Padding(2);
        m_infoLine.Margin = new Padding(2);
        Controls.Add(m_statusLine);
        m_statusLine.Dock = DockStyle.Fill;
        Controls.Add(m_statusDB);
        m_statusDB.Dock = DockStyle.Right;
        Controls.Add(m_infoLine);
        m_infoLine.Dock = DockStyle.Top;
    }

    /// <summary>Sets the standard (non error) status line (Java <c>setStatusLine(String)</c>).</summary>
    /// <param name="text">the text.</param>
    public void SetStatusLine(string? text)
    {
        if (text is null)
        {
            SetStatusLine("", false);
        }
        else
        {
            SetStatusLine(text, false);
        }
    }

    /// <summary>Sets the status line (Java <c>setStatusLine(String, boolean)</c>).</summary>
    /// <param name="text">the text.</param>
    /// <param name="error">whether it is an error.</param>
    public void SetStatusLine(string? text, bool error)
    {
        m_mtError = error;
        m_mtText = text;
        m_statusLine.ForeColor = m_mtError
            ? AdempierePLAF.GetTextColor_Issue()
            : AdempierePLAF.GetTextColor_OK();
        m_statusLine.Text = " " + m_mtText;
        //
        Thread.Yield();
    }

    /// <summary>Gets the status line text (Java <c>getStatusLine()</c>).</summary>
    /// <returns>the trimmed status line text.</returns>
    public string GetStatusLine() => m_statusLine.Text.Trim();

    /// <summary>Sets the tooltip of the status line (Java <c>setStatusToolTip(String)</c>).</summary>
    /// <param name="tip">the tip.</param>
    public void SetStatusToolTip(string? tip) => m_statusLine.ToolTipText = tip;

    /// <summary>Sets the DB/record status (Java <c>setStatusDB(String, DataStatusEvent)</c>).</summary>
    /// <param name="text">the text.</param>
    /// <param name="dse">the data status event.</param>
    public void SetStatusDB(string? text, DataStatusEvent? dse)
    {
        if (string.IsNullOrEmpty(text))
        {
            m_statusDB.Text = "";
            m_statusDB.Visible = false;
        }
        else
        {
            var textValue = " " + text + " ";
            m_statusDB.Text = textValue;
            if (!m_statusDB.Visible)
            {
                m_statusDB.Visible = true;
            }
        }

        //	Save.
        m_text = text;
        m_dse = dse;
    }

    /// <summary>Sets the DB/record status (Java <c>setStatusDB(String)</c>).</summary>
    /// <param name="text">the text.</param>
    public void SetStatusDB(string? text) => SetStatusDB(text, null);

    /// <summary>Sets the DB/record status from a number (Java <c>setStatusDB(int)</c>).</summary>
    /// <param name="no">the number.</param>
    public void SetStatusDB(int no) => SetStatusDB(no.ToString(System.Globalization.CultureInfo.InvariantCulture), null);

    /// <summary>Sets the info line (Java <c>setInfo(String)</c>).</summary>
    /// <param name="text">the text.</param>
    public void SetInfo(string? text)
    {
        if (!m_infoLine.Visible)
        {
            m_infoLine.Visible = true;
        }

        m_infoLine.Text = text ?? string.Empty;
    }

    /// <summary>Adds a component to the east of the status bar (Java <c>addStatusComponent(JComponent)</c>).</summary>
    /// <param name="component">the component.</param>
    public void AddStatusComponent(Control component)
    {
        ArgumentNullException.ThrowIfNull(component);
        Controls.Add(component);
        component.Dock = DockStyle.Right;
    }

    /// <summary>
    /// Shows "who" changed the displayed record (Java <c>mouseClicked(MouseEvent)</c>; package-private there, hence
    /// <c>internal</c> here). The Java event is only a carrier, so the port accepts <see cref="EventArgs"/>.
    /// </summary>
    /// <param name="e">the mouse event.</param>
    internal void MouseClicked(EventArgs e)
    {
        _ = e;
        if (m_dse is null || m_dse.CreatedBy is null || !MRole.GetDefault().IsShowPreference())
        {
            return;
        }

        //
        var title = Msg.GetMsg(Env.GetCtx(), "Who") + m_text;
        //	Java: new RecordInfo(Env.getFrame(this), title, m_dse) — Env.getFrame is FindForm in the port.
        var info = new RecordInfo(FindForm(), title, m_dse);
        AEnv.ShowCenterScreen(info.GetDialog());
    }

    /// <summary>
    /// Mouse adapter for the status bar (port of the Java inner class <c>StatusBar_mouseAdapter</c>, which extended
    /// <c>java.awt.event.MouseAdapter</c> and forwarded <c>mouseClicked</c>).
    /// </summary>
    private sealed class StatusBarMouseAdapter
    {
        /// <summary>The status bar receiving the event (Java <c>adaptee</c>).</summary>
        private readonly StatusBar m_adaptee;

        /// <summary>Creates the adapter (Java <c>StatusBar_mouseAdapter(StatusBar)</c>).</summary>
        /// <param name="adaptee">the status bar.</param>
        internal StatusBarMouseAdapter(StatusBar adaptee)
        {
            m_adaptee = adaptee;
        }

        /// <summary>Forwards a click (Java <c>mouseClicked(MouseEvent)</c>).</summary>
        /// <param name="sender">the event source.</param>
        /// <param name="e">the mouse event.</param>
        internal void MouseClicked(object? sender, EventArgs e)
        {
            _ = sender;
            m_adaptee.MouseClicked(e);
        }
    }
}
