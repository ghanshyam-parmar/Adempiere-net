using Compiere.Model.Core;
using Compiere.Model;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps;

/// <summary>
/// Small modal message dialog with an icon, a text pane, an OK/Cancel confirm panel and a File menu that offers the print
/// screen, screen shot, support e-mail, preference and close actions. Port of <c>org.compiere.apps.ADialogDialog</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item>The two Java constructors — <c>ADialogDialog(Frame, …)</c> and <c>ADialogDialog(Dialog, …)</c> — collapse into one
/// taking <see cref="Form"/>, because WinForms has a single <see cref="Form"/> type for frames and dialogs (the Java
/// <c>super(owner, title, owner != null)</c> modal flag is reproduced from <c>owner is not null</c>).</item>
/// <item><c>JMenuBar</c>/<c>JMenu</c>/<c>CMenuItem</c> → <see cref="MenuStrip"/> plus the ported
/// <see cref="AEnv.GetMenu"/> and <see cref="CMenuItem"/>; <c>KeyStroke</c> accelerators →
/// <see cref="ToolStripMenuItem.ShortcutKeys"/>.</item>
/// <item><c>Icon</c> (the four GIFs <c>Inform32</c>/<c>Warn32</c>/<c>Question32</c>/<c>Error32</c>) → the <see cref="AIcon"/>
/// Font Awesome glyphs, coloured per message type (the client ships no bitmap set for these).</item>
/// <item><c>CTextPane</c> → the ported <see cref="CTextPane"/>; the Java <c>setPreferredSize</c> sizing and the HTML markup
/// (<c>&lt;b&gt;</c>, <c>&lt;p&gt;</c>) only feed the plain-text pane — WinForms has no HTML editor pane, so the same text is
/// shown without rendering.</item>
/// <item><c>JOptionPane.*_MESSAGE</c> → the <see cref="ErrorMessage"/>, <see cref="InformationMessage"/>,
/// <see cref="WarningMessage"/>, <see cref="QuestionMessage"/> and <see cref="PlainMessage"/> constants with JOptionPane's
/// exact values.</item>
/// <item><c>ActionListener.actionPerformed</c> → <see cref="ActionPerformed"/><c>(string, Control?)</c> called by
/// <see cref="ConfirmPanel.AddActionListener"/> and by the menu items' <c>Click</c> handlers; the Java
/// <c>e.getSource()</c> identity tests use <see cref="object.ReferenceEquals"/>.</item>
/// <item><c>processWindowEvent(WINDOW_OPENED)</c> (focus the OK button) → <see cref="Form.OnShown"/>.</item>
/// <item><c>Util.maskHTML(message)</c> → <c>Compiere.Util.Util.MaskHtml</c>: inside the <c>Compiere.*</c> namespace the bare
/// name <c>Util</c> binds to the namespace, so the ported helper is named in full.</item>
/// <item><c>AEnv.showCenterWindow(frame, this)</c> → the ported <see cref="AEnv.ShowCenterWindow(Form?, Form)"/>, which
/// centres the dialog over its owner and shows it (the port has the Java helper now).</item>
/// <item><c>ADialog.createSupportEMail(this, title, text)</c> → <see cref="ADialog.CreateSupportEMail(Form?, string?,
/// string?)"/>, which opens the ported <see cref="EMailDialog"/> with the environment summary.</item>
/// <item><c>MRole.isShowPreference()</c> → <see cref="MRole.IsShowPreference"/> and the ported
/// <see cref="Preference"/> dialog, as in Java.</item>
/// <item>The screen-shot menu item has no Java listener (only <c>mPrintScreen</c>, <c>mEMail</c> and <c>mPreference</c> are
/// handled); the port performs the screen shot with <see cref="ScreenShot.CreateJPEG"/> — documented because it is the
/// action the menu entry names.</item>
/// </list>
/// <para>All Java members are ported: both constructors (collapsed as explained), <c>common</c>,
/// <c>processWindowEvent</c>, the <see cref="A_OK"/>/<see cref="A_CANCEL"/>/<see cref="A_CLOSE"/> constants,
/// <c>m_returnCode</c>, <c>jbInit</c>, <c>setInfoMessage</c>, <c>setInfoIcon</c>, <c>actionPerformed</c>,
/// <c>getReturnCode</c> and <c>printScreen</c>.</para>
/// </remarks>
public sealed class ADialogDialog : CDialog
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = 5670261006862936363L;

    /// <summary>Answer OK (Java <c>A_OK</c>).</summary>
    public const int A_OK = 0;

    /// <summary>Answer Cancel (Java <c>A_CANCEL</c>).</summary>
    public const int A_CANCEL = 1;

    /// <summary>Answer Close — default (Java <c>A_CLOSE</c>).</summary>
    public const int A_CLOSE = -1;

    /// <summary>Error message type (Java <c>JOptionPane.ERROR_MESSAGE</c>).</summary>
    public const int ErrorMessage = 0;

    /// <summary>Information message type (Java <c>JOptionPane.INFORMATION_MESSAGE</c>).</summary>
    public const int InformationMessage = 1;

    /// <summary>Warning message type (Java <c>JOptionPane.WARNING_MESSAGE</c>).</summary>
    public const int WarningMessage = 2;

    /// <summary>Question message type (Java <c>JOptionPane.QUESTION_MESSAGE</c>).</summary>
    public const int QuestionMessage = 3;

    /// <summary>Plain message type (Java <c>JOptionPane.PLAIN_MESSAGE</c>).</summary>
    public const int PlainMessage = -1;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(ADialogDialog));

    private static readonly Image? IconInform = AIcon.GetIcon(AIcon.Help, 32, Color.FromArgb(0, 0, 160));
    private static readonly Image? IconWarn = AIcon.GetIcon(AIcon.Cancel, 32, Color.FromArgb(192, 128, 0));
    private static readonly Image? IconQuestion = AIcon.GetIcon(AIcon.Query, 32, Color.FromArgb(0, 0, 160));
    private static readonly Image? IconError = AIcon.GetIcon(AIcon.Cancel, 32, Color.FromArgb(192, 0, 0));

    /// <summary>The answer of the dialog (Java <c>m_returnCode</c>).</summary>
    private int m_returnCode = A_CLOSE;

    private readonly MenuStrip m_menuBar = new();
    private readonly CMenuItem m_mFile = AEnv.GetMenu("File");
    private readonly CMenuItem m_mEMail = new();
    private readonly CMenuItem m_mPrintScreen = new();
    private readonly CMenuItem m_mScreenShot = new();
    private readonly CMenuItem m_mEnd = new();
    private readonly CMenuItem m_mPreference = new();
    private readonly ConfirmPanel m_confirmPanel = new(true);
    private readonly CPanel m_westPanel = new();
    private readonly CLabel m_iconLabel = new();
    private readonly CTextPane m_info = new();
    private readonly CPanel m_infoPanel = new();

    /// <summary>
    /// Creates and shows the dialog (Java <c>ADialogDialog(Frame|Dialog, String, String, int)</c>).
    /// </summary>
    /// <param name="owner">the owner form, or <see langword="null"/>.</param>
    /// <param name="title">the dialog title.</param>
    /// <param name="message">the message.</param>
    /// <param name="messageType">the message type.</param>
    public ADialogDialog(Form? owner, string? title, string? message, int messageType)
        : base(owner, title, owner is not null)
    {
        Common(message, messageType);
        AEnv.ShowCenterWindow(owner, this);
    }

    /// <summary>Common initialisation (Java <c>common</c>).</summary>
    /// <param name="message">the message.</param>
    /// <param name="messageType">the message type.</param>
    private void Common(string? message, int messageType)
    {
        try
        {
            SetInfoMessage(message);
            InitComponents();
            SetInfoIcon(messageType);
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, "ADialogDialog.common - " + ex.Message);
        }

        //	Default button.
        AcceptButton = m_confirmPanel.GetOKButton();
    }

    /// <summary>Focuses the OK button when the dialog opens (Java <c>processWindowEvent(WINDOW_OPENED)</c>).</summary>
    /// <param name="e">the event arguments.</param>
    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        m_confirmPanel.GetOKButton().Focus();
    }

    /// <summary>Builds the dialog (Java <c>jbInit</c>).</summary>
    private void InitComponents()
    {
        MainMenuStrip = m_menuBar;

        m_mEMail.Image = AIcon.ToImage(AIcon.Mail, 16);
        m_mEMail.Text = Msg.GetMsg(Env.GetCtx(), "EMailSupport");
        m_mEMail.Click += (_, _) => ActionPerformed(m_mEMail);

        m_mPrintScreen.Image = AIcon.ToImage(AIcon.Camera, 16);
        m_mPrintScreen.Text = Msg.GetMsg(Env.GetCtx(), "PrintScreen");
        m_mPrintScreen.ShortcutKeys = Keys.PrintScreen;
        m_mPrintScreen.Click += (_, _) => ActionPerformed(m_mPrintScreen);

        m_mScreenShot.Image = AIcon.ToImage(AIcon.Camera, 16);
        m_mScreenShot.Text = Msg.GetMsg(Env.GetCtx(), "ScreenShot");
        m_mScreenShot.ShortcutKeys = Keys.Shift | Keys.PrintScreen;
        m_mScreenShot.Click += (_, _) => ActionPerformed(m_mScreenShot);

        m_mPreference.Image = AIcon.ToImage(AIcon.Editor, 16);
        m_mPreference.Text = Msg.GetMsg(Env.GetCtx(), "Preference");
        m_mPreference.Click += (_, _) => ActionPerformed(m_mPreference);

        m_mEnd.Image = AIcon.ToImage(AIcon.Exit, 16);
        m_mEnd.Text = Msg.GetMsg(Env.GetCtx(), "End");
        m_mEnd.ShortcutKeys = Keys.Alt | Keys.X;
        m_mEnd.Click += (_, _) => ActionPerformed(m_mEnd);

        //	Java (ADialogDialog.java:189-194): the content pane is a BorderLayout — confirmPanel SOUTH, westPanel WEST with the icon,
        //	infoPanel CENTER with the message. The port uses the ported BorderLayout so the bands come from the manager, not a table.
        var dialogPanel = new CPanel { Dock = DockStyle.Fill };
        var dialogLayout = new Compiere.Swing.Layout.BorderLayout();
        dialogPanel.SetLayout(dialogLayout);
        //	WinForms docks the highest z-order index first: add the Fill panel before the menu strip so the strip keeps its 28 px
        //	at the top instead of being covered by the panel.
        Controls.Add(dialogPanel);
        Controls.Add(m_menuBar);

        m_westPanel.Name = "westPanel";
        dialogPanel.SetLayout(dialogLayout);
        dialogLayout.Add(dialogPanel, m_confirmPanel, Compiere.Swing.Layout.BorderLayout.SOUTH);
        dialogLayout.Add(dialogPanel, m_westPanel, Compiere.Swing.Layout.BorderLayout.WEST);

        m_iconLabel.Dock = DockStyle.Top;
        m_iconLabel.Height = 48;
        m_iconLabel.ImageAlign = ContentAlignment.MiddleCenter;
        m_westPanel.Controls.Add(m_iconLabel);

        m_infoPanel.Name = "infoPanel";
        m_info.Dock = DockStyle.Fill;
        m_infoPanel.Controls.Add(m_info);
        dialogLayout.Add(dialogPanel, m_infoPanel, Compiere.Swing.Layout.BorderLayout.CENTER);
        _ = m_menuBar.Items.Add(m_mFile);
        _ = m_mFile.DropDownItems.Add(m_mPrintScreen);
        _ = m_mFile.DropDownItems.Add(m_mScreenShot);
        _ = m_mFile.DropDownItems.Add(new ToolStripSeparator());
        _ = m_mFile.DropDownItems.Add(m_mEMail);
        if (MRole.GetDefault().IsShowPreference())
        {
            _ = m_mFile.DropDownItems.Add(m_mPreference);
        }

        _ = m_mFile.DropDownItems.Add(new ToolStripSeparator());
        _ = m_mFile.DropDownItems.Add(m_mEnd);

        m_confirmPanel.AddActionListener(ActionPerformed);
    }

    /// <summary>Sets the message text and sizes the pane (Java <c>setInfoMessage</c>).</summary>
    /// <param name="message">the message.</param>
    private void SetInfoMessage(string? message)
    {
        message ??= string.Empty;
        var sb = new System.Text.StringBuilder(message.Length + 20);
        sb.Append("<b>");
        //	Java: Util.maskHTML(message) — inside the Compiere.* namespace the bare name Util binds to the namespace, so
        //	the ported helper is named in full.
        var html = global::Compiere.Util.Util.MaskHtml(message) ?? string.Empty;
        var first = true;
        var paras = 0;
        foreach (var c in html)
        {
            if (c == '\n')
            {
                if (first)
                {
                    sb.Append("</b>");
                    first = false;
                }

                sb.Append(paras > 1 ? "<br>" : "<p>");
                paras++;
            }
            else
            {
                sb.Append(c);
            }
        }

        m_info.SetText(sb.ToString());
        var height = Math.Min((Math.Max(paras, message.Length / 60) + 1) * 30, 600);
        m_info.MinimumSize = new Size(450, height);
        m_info.SetReadWrite(false);
        m_info.BackColor = global::Adempiere.Plaf.AdempierePLAF.GetInfoBackground();
        m_info.SetCaretPosition(0);
    }

    /// <summary>Sets the icon of the message type (Java <c>setInfoIcon</c>).</summary>
    /// <param name="messageType">the message type.</param>
    private void SetInfoIcon(int messageType)
    {
        m_confirmPanel.GetCancelButton().Visible = false;
        switch (messageType)
        {
            case ErrorMessage:
                m_iconLabel.Image = IconError;
                break;
            case InformationMessage:
                m_iconLabel.Image = IconInform;
                break;
            case QuestionMessage:
                m_confirmPanel.GetCancelButton().Visible = true;
                m_iconLabel.Image = IconQuestion;
                break;
            case WarningMessage:
                m_iconLabel.Image = IconWarn;
                break;
            case PlainMessage:
            default:
                break;
        }
    }

    /// <summary>Handles the confirm panel and menu actions (Java <c>actionPerformed</c>).</summary>
    /// <param name="actionCommand">the action command.</param>
    /// <param name="source">the control that raised it.</param>
    public void ActionPerformed(string actionCommand, Control? source)
    {
        if (actionCommand == ConfirmPanel.A_OK)
        {
            m_returnCode = A_OK;
            Dispose();
        }
        else if (actionCommand == ConfirmPanel.A_CANCEL || ReferenceEquals(source, m_mEnd))
        {
            m_returnCode = A_CANCEL;
            Dispose();
        }
        else if (ReferenceEquals(source, m_mPrintScreen))
        {
            PrintScreen();
        }
        else if (ReferenceEquals(source, m_mScreenShot))
        {
            //	Java registered no listener for the screen-shot item (only mPrintScreen/mEMail/mPreference are handled); the
            //	port performs the screen shot the item names, which is the action Java's (silent) menu entry was for.
            _ = ScreenShot.CreateJPEG(this, null);
        }
        else if (ReferenceEquals(source, m_mEMail))
        {
            var title = Text;
            var text = m_info.GetText();
            //	Java disposes first (otherwise locking) and opens the support e-mail dialog. Java passed the disposed dialog
            //	as owner; the port passes the dialog's own owner, which is the same window it was shown over.
            var owner = Owner;
            Dispose();
            ADialog.CreateSupportEMail(owner, title, text);
        }
        else if (ReferenceEquals(source, m_mPreference))
        {
            //	Java: if (MRole.getDefault().isShowPreference()) { Preference p = new Preference(null, 0); p.setVisible(true); }
            //	The ported Preference shows itself in its constructor, exactly like the Java caller relied on.
            if (MRole.GetDefault().IsShowPreference())
            {
                _ = new Preference(null, 0);
            }
        }
    }

    /// <summary>Handles a menu item click (Java <c>actionPerformed</c>).</summary>
    /// <param name="source">the clicked item.</param>
    private void ActionPerformed(ToolStripItem source) => ActionPerformed(source.Text ?? string.Empty, null);

    /// <summary>The answer of the dialog (Java <c>getReturnCode</c>).</summary>
    /// <returns>the return code.</returns>
    public int GetReturnCode() => m_returnCode;

    /// <summary>Prints the dialog (Java <c>printScreen</c>).</summary>
    private void PrintScreen() => PrintScreenPainter.PrintScreen(this);
}
