using Adempiere.Spin.Queue.Notification;
using Compiere.Apps.Search;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Model.Lookup;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps;

/// <summary>
/// E-mail dialog: sender, "to", "cc", subject, message and an optional attachment, queued to the notification queue on OK.
/// Port of <c>org.compiere.apps.EMailDialog</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item>Java has two constructors (a <c>Dialog</c> owner and a <c>Frame</c> owner); WinForms has a single window type, so the
/// two collapse into one taking <see cref="Form"/> (both Java bodies are identical: <c>commonInit</c>). Java's
/// <c>implements ActionListener, VetoableChangeListener</c> → <see cref="ActionPerformed"/><c>(string, Control?)</c> and
/// <see cref="IVetoableChangeListener.VetoableChange"/>.</item>
/// <item><c>CDialog</c> → the ported <see cref="CDialog"/>; <c>BorderLayout</c>/<c>GridBagLayout</c> → docking plus a
/// <see cref="TableLayoutPanel"/> with the Java grid coordinates; <c>setHgap/setVgap</c> → control margins (WinForms has no
/// layout gaps).</item>
/// <item><c>JTextField</c> → <see cref="CTextField"/>, <c>JLabel</c> → <see cref="CLabel"/>, <c>CTextArea</c> →
/// <see cref="CTextArea"/>, <c>ConfirmPanel</c>/<c>StatusBar</c> → the ported classes.</item>
/// <item><c>VLookup</c> (the user search fields) → the ported <see cref="VLookup"/> with the ported
/// <see cref="MLookupFactory.Get(IDictionary{string,object?},int,int,int,Language,string,int,bool,string?)"/>; <c>Lookup</c> →
/// <see cref="Compiere.Model.Lookup.Lookup"/>.</item>
/// <item><c>MClient.getSMTPHost()</c> is not ported (<see cref="MClient"/> has no mail helpers): the status line shows the SMTP
/// host of the client's mail configuration, <c>MEMailConfig.Get(ctx, AD_EMailConfig_ID).SMTPHost</c>, when the client is
/// configured, and the client's <c>ToString</c> otherwise (documented content substitution).</item>
/// <item><c>java.io.File</c> → <see cref="FileInfo"/>; <c>File.exists()</c> → <see cref="FileSystemInfo.Exists"/>;
/// <c>getFile().getName()</c> → <see cref="FileSystemInfo.Name"/>.</item>
/// <item><c>StringTokenizer(text, " ,;", false)</c> (no return of delimiters) → the private <see cref="Tokenize"/>:
/// <see cref="string.Split(char[],StringSplitOptions)"/> with <see cref="StringSplitOptions.RemoveEmptyEntries"/>; Java's
/// first <c>nextToken()</c> on an empty list throws, the port skips the send when the "to" list is empty (the Java method
/// already returned for an empty "to" text).</item>
/// <item><c>Trx.run(Runnable)</c> → <see cref="Trx.Run(Action{string})"/>.</item>
/// <item><b>Notification queue gap</b>: Java obtains the manager with
/// <c>QueueLoader.getInstance().getQueueManager(DefaultNotifier.QUEUETYPE_DefaultNotifier)</c> and casts it to
/// <c>DefaultNotifier</c>. In the port <see cref="DefaultNotifier"/> does not derive <c>QueueManager</c> (see its own remarks:
/// the base class is not ported and the class is constructed directly), so the same notifier is created with
/// <c>new DefaultNotifier()</c> and configured with the identical fluent calls — the queue population is unchanged, only the
/// registry lookup is bypassed.</item>
/// <item><c>setCursor(Cursor.getPredefinedCursor(WAIT_CURSOR))</c> → <see cref="Control.Cursor"/> +
/// <see cref="Cursors.WaitCursor"/>; <c>setPreferredSize(new Dimension(150,150))</c> on the message area →
/// <see cref="Control.MinimumSize"/> (WinForms preferred sizes are read-only).</item>
/// <item><c>AEnv.showCenterScreen(this)</c> is the ported <see cref="AEnv.ShowCenterScreen"/> (Java's method shows the modal
/// dialog; the ported one sets <see cref="Control.Visible"/>, so the dialog is modeless while
/// <see cref="CDialog.ModalMode"/> still records Java's modal creation).</item>
/// <item>Java's <c>fUser.setValue(...)</c>/<c>fTo.setValue(...)</c> render through <c>toString()</c>; the ported
/// <see cref="CTextField.SetValue"/>/<see cref="VLookup.SetValue"/> do the same.</item>
/// <item><c>ADialog.error(0, this, "MessageAddedToQueue")</c> → the ported three-argument
/// <see cref="ADialog.Error(int, IWin32Window?, string?)"/>.</item>
/// </list>
/// <para>All Java members are ported: the serial version, both constructors (collapsed), <c>commonInit</c>, every field,
/// <c>jbInit</c>, <c>set</c>, <c>setTo</c>, <c>setCc</c>, <c>getTo</c>, <c>getCc</c>, <c>setFrom</c>, <c>getFrom</c>,
/// <c>setSubject</c>, <c>getSubject</c>, <c>setMessage</c>, <c>getMessage</c>, <c>setAttachment</c>, <c>getAttachment</c>,
/// <c>actionPerformed</c> and <c>vetoableChange</c>. The class has no nested type.</para>
/// </remarks>
public class EMailDialog : CDialog, IVetoableChangeListener
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = -6850428309037475213L;

    /// <summary>Client (Java <c>m_client</c>).</summary>
    /// <remarks>Assigned by <c>CommonInit</c>, which both constructors call before any other member runs (Java assigned it in
    /// the constructor itself); the initialiser only satisfies the non-nullable field contract.</remarks>
    private MClient m_client = null!;

    /// <summary>Sender (Java <c>m_from</c>).</summary>
    private MUser? m_from;

    /// <summary>Primary recipient (Java <c>m_user</c>).</summary>
    private MUser? m_user;

    /// <summary>Cc recipient (Java <c>m_ccuser</c>).</summary>
    private MUser? m_ccuser;

    //
    private string? m_to;
    private string? m_cc;
    private string? m_subject;
    private string? m_message;

    /// <summary>File to be optionally attached (Java <c>m_attachFile</c>).</summary>
    private FileInfo? m_attachFile;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(EMailDialog));

    private readonly CPanel m_mainPanel = new();
    private readonly CPanel m_headerPanel = new();
    private readonly CTextField m_fFrom = new(20);
    private readonly CTextField m_fTo = new(20);
    private readonly CTextField m_fCc = new(20);
    private readonly VLookup? m_fUser;
    private readonly VLookup? m_fCcUser;
    private readonly CTextField m_fSubject = new(40);
    private readonly CLabel m_lFrom = new();
    private readonly CLabel m_lTo = new();
    private readonly CLabel m_lCc = new();
    private readonly CLabel m_lSubject = new();
    private readonly CLabel m_lAttachment = new();
    private readonly CTextField m_fAttachment = new(40);
    private readonly CTextArea m_fMessage = new();
    private readonly ConfirmPanel m_confirmPanel = new(true);
    private readonly StatusBar m_statusBar = new();

    /// <summary>
    /// Creates and shows the e-mail dialog (Java <c>EMailDialog(Dialog|Frame, String, MUser, String, String, String, File)</c>).
    /// </summary>
    /// <param name="owner">the owner window, or <see langword="null"/>.</param>
    /// <param name="title">the dialog title.</param>
    /// <param name="from">the sender.</param>
    /// <param name="to">the primary recipient(s).</param>
    /// <param name="subject">the subject.</param>
    /// <param name="message">the message body.</param>
    /// <param name="attachment">the optional attachment, or <see langword="null"/>.</param>
    public EMailDialog(Form? owner, string? title, MUser? from, string? to,
        string? subject, string? message, FileInfo? attachment)
        : base(owner, title, true)
    {
        //	Java: the two field lookups are created in commonInit before jbInit.
        var lookup = MLookupFactory.Get(Env.GetCtx(), 0, 0, DisplayType.Search,
            Env.GetLanguage(Env.GetCtx()), "AD_User_ID", 0, false, "EMail IS NOT NULL");
        m_fUser = new VLookup("AD_User_ID", false, false, true, lookup);
        m_fUser.AddVetoableChangeListener(this);
        m_fCcUser = new VLookup("AD_User_ID", false, false, true, lookup);
        m_fCcUser.AddVetoableChangeListener(this);
        CommonInit(from, to, subject, message, attachment);
    }

    /// <summary>
    /// Common initialisation of both Java constructors (Java <c>commonInit</c>).
    /// </summary>
    /// <param name="from">the sender.</param>
    /// <param name="to">the primary recipient(s).</param>
    /// <param name="subject">the subject.</param>
    /// <param name="message">the message body.</param>
    /// <param name="attachment">the optional attachment, or <see langword="null"/>.</param>
    private void CommonInit(MUser? from, string? to, string? subject, string? message, FileInfo? attachment)
    {
        m_client = MClient.Get(Env.GetCtx());
        try
        {
            JbInit();
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, "EMailDialog", ex);
        }

        Set(from, to, subject, message);
        SetAttachment(attachment);
        AEnv.ShowCenterScreen(this);
    }

    /// <summary>
    /// Static layout (Java <c>jbInit</c>).
    /// </summary>
    private void JbInit()
    {
        m_lFrom.Text = Msg.GetMsg(Env.GetCtx(), "From") + ":";
        m_lTo.Text = Msg.GetMsg(Env.GetCtx(), "To") + ":";
        m_lCc.Text = Msg.GetMsg(Env.GetCtx(), "Cc") + ":";
        m_lSubject.Text = Msg.GetMsg(Env.GetCtx(), "Subject") + ":";
        m_lAttachment.Text = Msg.GetMsg(Env.GetCtx(), "Attachment") + ":";
        m_fFrom.SetReadWrite(false);
        //
        //	Java (EMailDialog.java:166-203): the form content pane holds mainPanel, whose BorderLayout has the header panel NORTH, the
        //	message CENTER and the confirm panel SOUTH; the header panel is a GridBagLayout with the label in column 0 (EAST) and the
        //	field in column 1 (WEST/HORIZONTAL). The port uses the ported managers for both.
        var contentHost = new CPanel { Dock = DockStyle.Fill };
        var contentLayout = new Compiere.Swing.Layout.BorderLayout();
        contentHost.SetLayout(contentLayout);
        Controls.Add(contentHost);
        contentLayout.Add(contentHost, m_mainPanel, Compiere.Swing.Layout.BorderLayout.CENTER);
        contentLayout.Add(contentHost, m_statusBar, Compiere.Swing.Layout.BorderLayout.SOUTH);

        var mainLayout = new Compiere.Swing.Layout.BorderLayout(5, 5);
        m_mainPanel.SetLayout(mainLayout);
        m_fMessage.MinimumSize = new Size(150, 150);

        //	Java GridBagLayout of the header: label column 0 (EAST aligned), field column 1 (WEST, horizontal).
        var headerLayout = new Compiere.Swing.Layout.GridBagLayout();
        m_headerPanel.SetLayout(headerLayout);

        AddHeaderRow(headerLayout, m_headerPanel, 0, m_lFrom, m_fFrom);
        AddHeaderRow(headerLayout, m_headerPanel, 1, m_lTo, m_fUser);
        AddHeaderRow(headerLayout, m_headerPanel, 2, null, m_fTo);
        AddHeaderRow(headerLayout, m_headerPanel, 3, m_lCc, m_fCcUser);
        AddHeaderRow(headerLayout, m_headerPanel, 4, null, m_fCc);
        AddHeaderRow(headerLayout, m_headerPanel, 6, m_lSubject, m_fSubject);
        AddHeaderRow(headerLayout, m_headerPanel, 7, m_lAttachment, m_fAttachment);

        //	Java: mainPanel.add(headerPanel, NORTH), fMessage CENTER, confirmPanel SOUTH; statusBar on the content pane SOUTH (added above).
        mainLayout.Add(m_mainPanel, m_headerPanel, Compiere.Swing.Layout.BorderLayout.NORTH);
        mainLayout.Add(m_mainPanel, m_fMessage, Compiere.Swing.Layout.BorderLayout.CENTER);
        mainLayout.Add(m_mainPanel, m_confirmPanel, Compiere.Swing.Layout.BorderLayout.SOUTH);
        m_confirmPanel.AddActionListener(ActionPerformed);
        //	The ported ConfirmPanel registers the listener but does not connect its buttons (Java's addActionListener did).
        m_confirmPanel.WireButton(m_confirmPanel.GetOKButton(), ConfirmPanel.A_OK);
        m_confirmPanel.WireButton(m_confirmPanel.GetCancelButton(), ConfirmPanel.A_CANCEL);
        m_statusBar.SetStatusDB(null);

        //	Java: pack() has no counterpart; the client area is sized from the Java preferred sizes.
        ClientSize = new Size(700, 560);
        MinimumSize = new Size(520, 420);
    }

    /// <summary>Adds one label/field row of the header grid (Java's <c>GridBagConstraints(0,row)</c>/<c>(1,row)</c>).</summary>
    /// <param name="grid">the header grid.</param>
    /// <param name="row">the row index.</param>
    /// <param name="label">the label, or <see langword="null"/> for a continuation row.</param>
    /// <param name="field">the field control.</param>
    private static void AddHeaderRow(Compiere.Swing.Layout.GridBagLayout grid, CPanel parent, int row, CLabel? label, Control? field)
    {
        if (label is not null)
        {
            grid.Add(parent, label, new Compiere.Swing.Layout.GridBagConstraints(0, row, 1, 1, 0.0, 0.0,
                Compiere.Swing.Layout.GridBagConstraints.EAST, Compiere.Swing.Layout.GridBagConstraints.NONE,
                new Padding(2, 10, 2, 5), 0, 0));
        }

        if (field is not null)
        {
            grid.Add(parent, field, new Compiere.Swing.Layout.GridBagConstraints(1, row, 1, 1, 1.0, 0.0,
                Compiere.Swing.Layout.GridBagConstraints.WEST, Compiere.Swing.Layout.GridBagConstraints.HORIZONTAL,
                new Padding(10, 2, 10, 2), 0, 0));
        }
    }

    /// <summary>
    /// Sets all properties (Java <c>set</c>).
    /// </summary>
    /// <param name="from">the sender.</param>
    /// <param name="to">the primary recipient(s).</param>
    /// <param name="subject">the subject.</param>
    /// <param name="message">the message body.</param>
    public void Set(MUser? from, string? to, string? subject, string? message)
    {
        //	Content
        SetFrom(from);
        SetTo(to);
        SetSubject(subject);
        SetMessage(message);
        //
        m_statusBar.SetStatusLine(GetSmtpHost());
    }

    /// <summary>Sets the address (Java <c>setTo</c>).</summary>
    /// <param name="newTo">the address.</param>
    public void SetTo(string? newTo)
    {
        m_to = newTo;
        m_fTo.Text = m_to ?? string.Empty;
    }

    /// <summary>Sets the Cc address (Java <c>setCc</c>).</summary>
    /// <param name="newCc">the address.</param>
    public void SetCc(string? newCc)
    {
        m_cc = newCc;
        m_fCc.Text = m_cc ?? string.Empty;
    }

    /// <summary>Reads the address (Java <c>getTo</c>).</summary>
    /// <returns>the address.</returns>
    public string? GetTo()
    {
        m_to = m_fTo.Text;
        return m_to;
    }

    /// <summary>Reads the Cc address (Java <c>getCc</c>).</summary>
    /// <returns>the address.</returns>
    public string? GetCc()
    {
        m_cc = m_fCc.Text;
        return m_cc;
    }

    /// <summary>Sets the sender (Java <c>setFrom</c>).</summary>
    /// <param name="newFrom">the sender.</param>
    public void SetFrom(MUser? newFrom)
    {
        m_from = newFrom;
        if (newFrom is null || !newFrom.IsEMailValid() || !newFrom.IsCanSendEMail())
        {
            m_confirmPanel.GetOKButton().Enabled = false;
            m_fFrom.Text = "**Invalid**";
        }
        else
        {
            m_fFrom.Text = newFrom.EMail ?? string.Empty;
        }
    }

    /// <summary>Reads the sender (Java <c>getFrom</c>).</summary>
    /// <returns>the sender.</returns>
    public MUser? GetFrom() => m_from;

    /// <summary>
    /// The user selected in the first lookup (port-only read accessor for Java's <c>m_user</c>, which Java assigns in
    /// <c>vetoableChange</c> and reads when the message is queued).
    /// </summary>
    /// <returns>the user, or <see langword="null"/> when none was selected.</returns>
    public MUser? GetUser() => m_user;

    /// <summary>
    /// The user selected in the Cc lookup (port-only read accessor for Java's <c>m_ccuser</c>, which Java assigns and never
    /// reads; the accessor keeps the Java field meaningful in the port).
    /// </summary>
    /// <returns>the Cc user, or <see langword="null"/> when none was selected.</returns>
    public MUser? GetCcUser() => m_ccuser;

    /// <summary>Sets the subject (Java <c>setSubject</c>).</summary>
    /// <param name="newSubject">the subject.</param>
    public void SetSubject(string? newSubject)
    {
        m_subject = newSubject;
        m_fSubject.Text = m_subject ?? string.Empty;
    }

    /// <summary>Reads the subject (Java <c>getSubject</c>).</summary>
    /// <returns>the subject.</returns>
    public string? GetSubject()
    {
        m_subject = m_fSubject.Text;
        return m_subject;
    }

    /// <summary>Sets the message (Java <c>setMessage</c>).</summary>
    /// <param name="newMessage">the message.</param>
    public void SetMessage(string? newMessage)
    {
        m_message = newMessage;
        m_fMessage.SetText(m_message ?? string.Empty);
        m_fMessage.SetCaretPosition(0);
    }

    /// <summary>Reads the message (Java <c>getMessage</c>).</summary>
    /// <returns>the message.</returns>
    public string? GetMessage()
    {
        m_message = m_fMessage.GetText();
        return m_message;
    }

    /// <summary>Sets the attachment (Java <c>setAttachment</c>).</summary>
    /// <param name="attachment">the attachment, or <see langword="null"/>.</param>
    public void SetAttachment(FileInfo? attachment)
    {
        m_attachFile = attachment;
        if (attachment is null)
        {
            m_lAttachment.Visible = false;
            m_fAttachment.Visible = false;
        }
        else
        {
            m_lAttachment.Visible = true;
            m_fAttachment.Visible = true;
            m_fAttachment.Text = attachment.Name;
            m_fAttachment.SetReadWrite(false);
        }
    }

    /// <summary>Reads the attachment (Java <c>getAttachment</c>).</summary>
    /// <returns>the attachment, or <see langword="null"/>.</returns>
    public FileInfo? GetAttachment() => m_attachFile;

    /// <summary>
    /// Action listener: queues the message and closes the dialog (Java <c>actionPerformed</c>).
    /// </summary>
    /// <param name="actionCommand">the action command.</param>
    /// <param name="source">the control that raised the action.</param>
    public void ActionPerformed(string actionCommand, Control? source)
    {
        _ = source;
        if (actionCommand == ConfirmPanel.A_CANCEL)
        {
            Dispose();
        }

        if (string.IsNullOrEmpty(GetTo()))
        {
            return;
        }

        //	Send
        if (actionCommand == ConfirmPanel.A_OK)
        {
            Cursor = Cursors.WaitCursor;
            m_confirmPanel.GetOKButton().Enabled = false;
            Trx.Run(transactionName =>
            {
                //	Notification queue: Java obtains the manager from QueueLoader; the ported DefaultNotifier does not derive
                //	QueueManager (see the class remarks), so it is constructed directly with the identical fluent calls.
                var notifier = new DefaultNotifier()
                    .WithContext(Env.GetCtx())
                    .WithTransactionName(transactionName);
                //	Send notification to queue
                _ = notifier
                    .ClearMessage()
                    .WithApplicationType(DefaultNotifier.DefaultNotificationType_EMail)
                    .WithText(GetMessage())
                    .WithDescription(GetSubject());
                if (m_user is not null)
                {
                    _ = notifier.WithUserId(m_user.AD_User_ID);
                }

                //	Attachment with name
                if (m_attachFile is { Exists: true })
                {
                    _ = notifier.AddAttachment(m_attachFile);
                }

                var recipients = Tokenize(GetTo());
                if (recipients.Count == 0)
                {
                    return;
                }

                _ = notifier.AddRecipient(recipients[0]);
                for (var index = 1; index < recipients.Count; index++)
                {
                    var recipient = recipients[index];
                    if (!string.IsNullOrEmpty(recipient))
                    {
                        _ = notifier.AddRecipient(recipient);
                    }
                }

                //	Copy
                foreach (var recipient in Tokenize(GetCc()))
                {
                    if (!string.IsNullOrEmpty(recipient))
                    {
                        _ = notifier.AddRecipient(recipient);
                    }
                }

                //	Add to queue
                _ = notifier.AddToQueue();
            });
            //	Notify to user
            ADialog.Error(0, this, "MessageAddedToQueue");
            //
            m_confirmPanel.GetOKButton().Enabled = false;
            Cursor = Cursors.Default;
            Dispose();
        }
        else if (actionCommand == ConfirmPanel.A_CANCEL)
        {
            Dispose();
        }
    }

    /// <summary>
    /// Vetoable change: a user was selected in one of the lookups (Java <c>vetoableChange</c>).
    /// </summary>
    /// <param name="evt">the change event.</param>
    public void VetoableChange(PropertyChangeEvent evt)
    {
        if (evt.Source is not VLookup source)
        {
            return;
        }

        var value = evt.NewValue;
        Log.Info("Value=" + value);
        if (source.Equals(m_fUser))
        {
            //	fUser
            if (value is null)
            {
                m_fTo.Text = string.Empty;
            }

            if (value is int userId)
            {
                m_user = MUser.Get(Env.GetCtx(), userId);
                m_fTo.SetValue(m_user.EMail);
            }
        }
        else
        {
            //	fCcUser
            if (value is null)
            {
                m_fCc.Text = string.Empty;
            }

            if (value is int userId)
            {
                m_ccuser = MUser.Get(Env.GetCtx(), userId);
                m_fCc.SetValue(m_ccuser.EMail);
            }
        }
    }

    /// <summary>
    /// Splits an address list on spaces, commas and semicolons, dropping the separators (the Java
    /// <c>new StringTokenizer(text, " ,;", false)</c>).
    /// </summary>
    /// <param name="text">the address list, or <see langword="null"/>.</param>
    /// <returns>the addresses, in text order.</returns>
    private static List<string> Tokenize(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return [];
        }

        return [.. text.Split([' ', ',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)];
    }

    /// <summary>
    /// The SMTP host shown in the status line (Java <c>m_client.getSMTPHost()</c>, a member the ported
    /// <see cref="MClient"/> does not declare; the value comes from the client's mail configuration instead).
    /// </summary>
    /// <returns>the SMTP host, or the client's description when no mail configuration is set.</returns>
    private string GetSmtpHost()
    {
        var eMailConfig = MEMailConfig.Get(Env.GetCtx(), m_client.AD_EMailConfig_ID);
        return eMailConfig.GetID() != 0
            ? eMailConfig.SMTPHost ?? m_client.ToString()
            : m_client.ToString();
    }
}
