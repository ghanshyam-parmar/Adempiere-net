using Compiere.Model;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps;

/// <summary>
/// Application chat window: shows the confidential history of a chat and saves a new entry. Port of
/// <c>org.compiere.apps.AChat</c>.
/// </summary>
/// <remarks>
/// <para>The dialog is modal in Java (<c>super(frame, title, true)</c>, "needs to be modal otherwise APanel does not
/// recognize change") and its constructor shows it. The ported <see cref="CDialog"/> only records the modality and
/// <see cref="AEnv.ShowWindow"/> shows the form modeless, so the caller decides how to wait: <see cref="Form.ShowDialog"/> or
/// the constructor's own modeless show, exactly as the ported <c>Attachment</c> documents for the same Java pattern.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JDialog</c>/<c>CDialog</c> → <see cref="CDialog"/> (a <see cref="Form"/>); Java's <c>Frame</c> owner is a
/// <see cref="Form"/> owner and <c>this.getContentPane()</c> work disappears because a WinForms form is its own content
/// pane.</item>
/// <item><c>BorderLayout(5,5)</c> and the layout object have no WinForms counterpart and are omitted: the main panel
/// composes by docking (the split pane fills, the confirm panel docks bottom), which is the same substitution the ported
/// <c>Attachment</c> and <c>PLAFEditor</c> make.</item>
/// <item><c>JSplitPane(JSplitPane.VERTICAL_SPLIT, …)</c> → <see cref="SplitContainer"/> with
/// <see cref="SplitContainer.Orientation"/> = <see cref="Orientation.Horizontal"/> (a stacked, top/bottom split); the initial
/// distance is set in the <see cref="Form.Load"/> handler to the Java preferred sizes (300 over 200, i.e. 60 %).</item>
/// <item><c>CTextPane</c>/<c>CTextArea</c> → the ported <see cref="CTextPane"/>/<see cref="CTextArea"/>.
/// <c>setPreferredSize(new Dimension(…))</c> → <see cref="Control.MinimumSize"/> (a WinForms control's preferred size is
/// read-only, the same mapping the ported <c>Attachment.GImage</c> documents); <c>setMargin(new Insets(2,2,2,2))</c> →
/// <see cref="Control.Padding"/> = <c>new Padding(2)</c> (the argument order differs:
/// <c>Insets(top,left,bottom,right)</c> versus <c>Padding(left,top,right,bottom)</c>).</item>
/// <item><c>setReadWrite(false)</c> → <see cref="CTextPane.SetReadWrite"/>; <c>requestFocus()</c> →
/// <see cref="Control.Focus"/>; <c>dispose()</c> → <see cref="Form.Dispose()"/>.</item>
/// <item><c>implements ActionListener</c>/<c>actionPerformed(ActionEvent)</c> → <see cref="ActionPerformed"/> with the port's
/// handler signature (<c>actionCommand</c> + <c>source</c>): <see cref="ConfirmPanel.AddActionListener"/> raises the OK and
/// Cancel commands, and the two buttons are wired explicitly (<see cref="ConfirmPanel.WireButton"/>) because a WinForms
/// button click does not reach a dialog listener on its own.</item>
/// <item><c>AEnv.showCenterWindow(Frame, Window)</c> is not on the ported <see cref="AEnv"/> (it has only the
/// screen-centred <see cref="AEnv.ShowCenterScreen"/>), so <see cref="ShowCenterWindow"/> and
/// <see cref="PositionCenterWindow"/> implement the Java body locally — the same local helper the ported <c>Attachment</c>
/// and <c>Waiting</c> carry. <b>Reported gap</b>: a shared <c>AEnv.ShowCenterWindow(Form, Form)</c> would remove the
/// duplication.</item>
/// <item><c>MChat.CONFIDENTIALTYPE_Internal</c> is declared <see langword="private"/> in the ported <see cref="MChat"/>
/// (Java inherited it as a public constant from the generated <c>X_CM_Chat</c>), so the value is repeated in
/// <see cref="ConfidentialTypeInternal"/> with Java's <c>"I"</c> and reported as a dependency gap.</item>
/// <item><c>staticInit() throws Exception</c> → a plain method: C# has no checked exceptions, and the constructor keeps the
/// Java try/catch around it. <c>log.log(Level.SEVERE, "", ex)</c> → <see cref="CLogger.Log(LogLevel, string, Exception)"/>.</item>
/// <item><c>serialVersionUID</c> → <see cref="SerialVersionUid"/> (there is no Java serialization in .NET).</item>
/// <item>The declared-but-unused Java fields <c>m_WindowNo</c> and <c>m_change</c> are kept with port-only read accessors
/// (<see cref="GetWindowNo"/>, <see cref="IsChange"/>), so the port declares every Java member and still compiles
/// warning-free.</item>
/// </list>
/// </remarks>
public class AChat : CDialog
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = -8555071848521981730L;

    /// <summary>
    /// Confidential type internal ("I"). Java reads <c>MChat.CONFIDENTIALTYPE_Internal</c>, which the ported
    /// <see cref="MChat"/> declares privately (see the class remarks).
    /// </summary>
    private const string ConfidentialTypeInternal = "I";

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(AChat));

    /// <summary>Window number (Java <c>m_WindowNo</c>; Java never reads it).</summary>
    private readonly int m_WindowNo;

    /// <summary>The chat model (Java <c>m_chat</c>).</summary>
    private readonly MChat m_chat;

    /// <summary>Change indicator (Java <c>m_change = false</c>; Java never reads or writes it).</summary>
    private bool m_change = false;

    /// <summary>Main panel (Java <c>mainPanel</c>; Java's <c>BorderLayout(5,5)</c> has no counterpart, it docks).</summary>
    private readonly CPanel mainPanel = new();

    /// <summary>Chat history (Java <c>historyText</c>).</summary>
    private readonly CTextPane historyText = new();

    /// <summary>The new entry (Java <c>newText</c>).</summary>
    private readonly CTextArea newText = new();

    /// <summary>Confirm panel (Java <c>confirmPanel</c>).</summary>
    private readonly ConfirmPanel confirmPanel = new(true);

    /// <summary>
    /// Constructor: loads the chat when the ID is not 0 and shows the window (Java
    /// <c>AChat(Frame, int, int, int, int, String, String)</c>).
    /// </summary>
    /// <param name="frame">the owning frame, or <see langword="null"/>.</param>
    /// <param name="WindowNo">the window number.</param>
    /// <param name="CM_Chat_ID">the chat id, or 0 to create a chat for the record.</param>
    /// <param name="AD_Table_ID">the table id.</param>
    /// <param name="Record_ID">the record key.</param>
    /// <param name="Description">the description.</param>
    /// <param name="trxName">the transaction name, or <see langword="null"/>.</param>
    public AChat(Form? frame, int WindowNo, int CM_Chat_ID,
        int AD_Table_ID, int Record_ID, string? Description,
        string? trxName)
        : base(frame, Msg.GetMsg(Env.GetCtx(), "Chat") + " " + Description, true)
    {
        //	Needs to be modal otherwise APanel does not recognize the change.
        log.Config("ID=" + CM_Chat_ID
            + ", Table=" + AD_Table_ID + ", Record=" + Record_ID);
        //
        m_WindowNo = WindowNo;
        //
        try
        {
            StaticInit();
        }
        catch (Exception ex)
        {
            log.Log(LogLevel.Severe, "", ex);
        }

        //	Create Model.
        if (CM_Chat_ID == 0)
        {
            m_chat = new MChat(Env.GetCtx(), AD_Table_ID, Record_ID, Description, trxName);
        }
        else
        {
            m_chat = new MChat(Env.GetCtx(), CM_Chat_ID, trxName);
        }

        LoadChat();
        //
        try
        {
            ShowCenterWindow(frame, this);
        }
        catch (Exception)
        {
            //	Java swallows the positioning failure.
        }

        newText.Focus();
    }

    /// <summary>
    /// Static setup (Java <c>staticInit</c>): history above, the new-entry text below and the confirm panel at the bottom.
    /// </summary>
    private void StaticInit()
    {
        Controls.Add(mainPanel);
        mainPanel.Dock = DockStyle.Fill;
        //
        //	Java: setPreferredSize(new Dimension(350,300)) — a WinForms preferred size is read-only, so the values drive the
        //	minimum size and the initial splitter distance (see the class remarks).
        historyText.MinimumSize = new Size(350, 300);
        historyText.SetReadWrite(false);
        historyText.SetMargin(new Padding(2));
        newText.MinimumSize = new Size(350, 200);
        newText.SetMargin(new Padding(2));
        //
        //	Java: new JSplitPane(JSplitPane.VERTICAL_SPLIT, true, historyText, newText). A VERTICAL_SPLIT stacks the two
        //	components, which is a horizontal splitter in WinForms.
        var textPane = new SplitContainer { Orientation = Orientation.Horizontal };
        mainPanel.Controls.Add(textPane);
        textPane.Dock = DockStyle.Fill;
        textPane.Panel1.Controls.Add(historyText);
        historyText.Dock = DockStyle.Fill;
        textPane.Panel2.Controls.Add(newText);
        newText.Dock = DockStyle.Fill;
        Load += (_, _) => SetSplitterDistance(textPane);

        //	TODO Confidentiality — the Java source has the same placeholder.

        //	South.
        mainPanel.Controls.Add(confirmPanel);
        confirmPanel.Dock = DockStyle.Bottom;
        confirmPanel.AddActionListener(ActionPerformed);
        confirmPanel.WireButton(confirmPanel.GetOKButton(), ConfirmPanel.A_OK);
        confirmPanel.WireButton(confirmPanel.GetCancelButton(), ConfirmPanel.A_CANCEL);

        //	Java: pack() has no counterpart; the client size is the Java preferred size (350 wide; 300 + 200 high) plus the
        //	confirm panel.
        ClientSize = new Size(370, 540);
        MinimumSize = new Size(320, 420);
    }

    /// <summary>
    /// Places the splitter at the ratio of the two Java preferred heights (300 over 200, i.e. 60 %).
    /// </summary>
    /// <param name="textPane">the split container.</param>
    private static void SetSplitterDistance(SplitContainer textPane)
    {
        var height = textPane.Height;
        if (height <= 0)
        {
            return;
        }

        var distance = (int)(height * (300.0 / 500.0));
        distance = Math.Max(distance, textPane.Panel1MinSize);
        distance = Math.Min(distance, height - textPane.Panel2MinSize);
        if (distance > 0)
        {
            textPane.SplitterDistance = distance;
        }
    }

    /// <summary>
    /// Loads the chat history into the history pane (Java <c>loadChat</c>).
    /// </summary>
    private void LoadChat()
    {
        var text = m_chat.GetHistory(ConfidentialTypeInternal).ToString();
        historyText.SetText(text);
    }

    /// <summary>
    /// Action listener (Java <c>actionPerformed(ActionEvent)</c>): OK saves the new entry (creating the chat record when it
    /// is new) and both OK and Cancel close the dialog.
    /// </summary>
    /// <param name="actionCommand">the action command (Java <c>e.getActionCommand()</c>).</param>
    /// <param name="source">the control that raised the action.</param>
    public void ActionPerformed(string actionCommand, Control? source)
    {
        _ = source;
        if (actionCommand == ConfirmPanel.A_OK)
        {
            var data = newText.GetText();
            if (!string.IsNullOrEmpty(data))
            {
                log.Config(data);
                if (m_chat.GetID() == 0)
                {
                    m_chat.SaveEx();
                }

                var entry = new MChatEntry(m_chat, data);
                entry.SaveEx();
            }	//	data to be saved
        }

        Dispose();
    }

    /// <summary>
    /// The window number (port-only read accessor for the Java field <c>m_WindowNo</c>, which Java assigns and never
    /// reads).
    /// </summary>
    /// <returns>the window number.</returns>
    public int GetWindowNo() => m_WindowNo;

    /// <summary>
    /// The change indicator (port-only read accessor for the Java field <c>m_change</c>, which Java assigns and never
    /// reads).
    /// </summary>
    /// <returns>the flag.</returns>
    public bool IsChange() => m_change;

    /// <summary>
    /// Shows the window centred over its parent (Java <c>AEnv.showCenterWindow(Window, Window)</c>; the ported
    /// <see cref="AEnv"/> has no owner-relative centring, so it is implemented here, as in the ported <c>Attachment</c>).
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
    /// Centres a window over the parent bounds, clamped to the working area (Java <c>AEnv.positionCenterWindow</c>).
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
