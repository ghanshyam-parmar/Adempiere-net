using Adempiere.Spin.Queue.Notification;
using Adempiere.Spin.Queue.Util;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Model.Lookup;
using Compiere.Util;
using org.adempiere.webui.@event;
using org.adempiere.webui.apps;
using org.adempiere.webui.component;
using org.adempiere.webui.editor;
using org.adempiere.webui.panel;
using Component = org.adempiere.webui.component;

namespace org.adempiere.webui.window;

/// <summary>
/// Port of <c>org.adempiere.webui.window.WEMailDialog</c> (Java 541 lines): the e-mail dialog (from/to/cc/subject/
/// message/attachment). The e-mail is sent to the notification queue on OK (DefaultNotifier EMAil notification), the
/// recipient / cc users are picked with <see cref="WSearchEditor"/> lookups of AD_User, and the status line shows the
/// SMTP host.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item>ZK widgets are the port's component stand-ins (<see cref="Window"/>, <see cref="Borderlayout"/>,
/// <see cref="Center"/>/<see cref="South"/>, <see cref="Grid"/>/, <see cref="Rows"/>/<see cref="Row"/>,
/// <see cref="Label"/>, <see cref="Textbox"/>, <see cref="Separator"/>, <see cref="ConfirmPanel"/>,
/// <see cref="StatusBarPanel"/>). ZK <c>Div</c> (right-aligned label cells) is substituted by a <see cref="Panel"/>
/// with <c>setAlign("right")</c>; the CSS style strings are omitted.</item>
/// <item><c>m_client.getSMTPHost()</c> is not declared by the ported MClient: the private <see cref="GetSmtpHost"/>
/// reads the client's mail configuration (MEMailConfig.SMTPHost) as the WinForms EMailDialog does.</item>
/// <item><c>QueueLoader.getInstance().getQueueManager(QUEUETYPE_DefaultNotifier).withContext(...).withTransactionName(...)</c>
/// → <c>new DefaultNotifier().WithContext(...).WithTransactionName(...)</c> (same fluent builder used by the ported
/// WinForms EMailDialog; QueueLoader exists but the notifier is not a QueueManager subclass in the port).</item>
/// <item>ZK event targets are dispatched by <see cref="onEvent"/> from a <see cref="ZkEvent"/> or the target component /
/// button id string; <c>valueChange</c> implements the webui <see cref="ValueChangeListener"/> (camelCase contract).</item>
/// <item>The attachment is the ported <see cref="FileInfo"/>; the stub's <c>object? attachment</c> property is kept as a
/// read-only alias.</item>
/// </list>
/// </remarks>
public class WEMailDialog : Component.Window, ValueChangeListener
{
    /// <summary>Java <c>log</c>.</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(WEMailDialog));

    /// <summary>Java <c>m_client</c>.</summary>
    private MClient? m_client;

    /// <summary>Java <c>m_from</c>.</summary>
    private MUser? m_from;

    /// <summary>Java <c>m_user</c>: the primary recipient user.</summary>
    private MUser? m_user;

    /// <summary>Java <c>m_ccuser</c>: the cc recipient user.</summary>
    private MUser? m_ccuser;

    /// <summary>Java <c>m_to</c>.</summary>
    private string? m_to;

    /// <summary>Java <c>m_cc</c>.</summary>
    private string? m_cc;

    /// <summary>Java <c>m_subject</c>.</summary>
    private string? m_subject;

    /// <summary>Java <c>m_message</c>.</summary>
    private string? m_message;

    /// <summary>Java <c>m_attachFile</c>.</summary>
    private FileInfo? m_attachFile;

    /// <summary>Java <c>fFrom</c>.</summary>
    private Textbox fFrom = new();

    /// <summary>Java <c>fTo</c>.</summary>
    private Textbox fTo = new();

    /// <summary>Java <c>fCc</c>.</summary>
    private Textbox fCc = new();

    /// <summary>Java <c>fUser</c>.</summary>
    private WSearchEditor? fUser;

    /// <summary>Java <c>fCcUser</c>.</summary>
    private WSearchEditor? fCcUser;

    /// <summary>Java <c>fSubject</c>.</summary>
    private Textbox fSubject = new();

    /// <summary>Java <c>lFrom</c>.</summary>
    private Label lFrom = new();

    /// <summary>Java <c>lTo</c>.</summary>
    private Label lTo = new();

    /// <summary>Java <c>lCc</c>.</summary>
    private Label lCc = new();

    /// <summary>Java <c>lSubject</c>.</summary>
    private Label lSubject = new();

    /// <summary>Java <c>lAttachment</c>.</summary>
    private Label lAttachment = new();

    /// <summary>Java <c>fAttachment</c>.</summary>
    private Textbox fAttachment = new();

    /// <summary>Java <c>fMessage</c>.</summary>
    private Textbox fMessage = new();

    /// <summary>Java <c>confirmPanel</c>.</summary>
    private ConfirmPanel confirmPanel = new(true);

    /// <summary>Java <c>statusBar</c>.</summary>
    private StatusBarPanel statusBar = new();

    /// <summary>Java <c>From</c> property alias (previous stub surface).</summary>
    public MUser? From => m_from;

    /// <summary>Java <c>To</c> property alias (previous stub surface).</summary>
    public string? To => getTo();

    /// <summary>Java <c>Cc</c> property alias (previous stub surface).</summary>
    public string? Cc => getCc();

    /// <summary>Java <c>Subject</c> property alias (previous stub surface).</summary>
    public string? Subject => getSubject();

    /// <summary>Java <c>Message</c> property alias (previous stub surface).</summary>
    public string? Message => getMessage();

    /// <summary>Java <c>attachment</c> property alias (previous stub surface).</summary>
    public object? attachment => m_attachFile;

    /// <summary>Java <c>WEMailDialog(Window owner, String title, MUser from, String to, String subject, String message,
    /// File attachment)</c>.</summary>
    public WEMailDialog(object? owner, string? title, MUser? from, string? to, string? subject, string? message,
        FileInfo? attachment = null)
    {
        _ = owner;
        setTitle(title);
        setWidth("500px");
        setHeight("500px");
        setClosable(true);
        setBorder("normal");
        setStyle("position:absolute");

        commonInit(from, to, subject, message, attachment);
    }

    /// <summary>Java <c>commonInit(MUser from, String to, String subject, String message, File attachment)</c>: loads the
    /// client, creates the two AD_User search editors, builds the layout, sets the values and the attachment and shows
    /// the dialog centred.</summary>
    private void commonInit(MUser? from, string? to, string? subject, string? message, FileInfo? attachment)
    {
        m_client = MClient.Get(Env.GetCtx());
        try
        {
            const int WindowNo = 0;
            const int AD_Column_ID = 0;
            var lookup = MLookupFactory.Get(Env.GetCtx(), WindowNo,
                AD_Column_ID, DisplayType.Search,
                Env.GetLanguage(Env.GetCtx()), "AD_User_ID", 0, false,
                "EMail IS NOT NULL");

            fUser = new WSearchEditor(lookup, "AD_User_ID", "", false, false, true);
            fUser.addValueChangeListener(this);
            fCcUser = new WSearchEditor(lookup, "AD_User_ID", "", false, false, true);
            fCcUser.addValueChangeListener(this);
            jbInit();
        }
        catch (Exception ex)
        {
            log.Log(Compiere.Util.LogLevel.Severe, "EMailDialog", ex);
        }

        set(from, to, subject, message);
        setAttachment(attachment);
        AEnv.showCenterScreen(this);
    }

    /// <summary>Java <c>jbInit()</c>: the grid rows (from, to user lookup, to text, cc user lookup, cc text, subject,
    /// attachment, message, confirm panel) inside the centre of a border layout, the status bar in the south.</summary>
    public void jbInit()
    {
        lFrom.setValue(Msg.GetMsg(Env.GetCtx(), "From") + ":");
        lTo.setValue(Msg.GetMsg(Env.GetCtx(), "To") + ":");
        lCc.setValue(Msg.GetMsg(Env.GetCtx(), "Cc") + ":");
        lSubject.setValue(Msg.GetMsg(Env.GetCtx(), "Subject") + ":");
        lAttachment.setValue(Msg.GetMsg(Env.GetCtx(), "Attachment") + ":");
        fFrom.setReadonly(true);
        statusBar.setStatusDB(null);
        //

        var grid = new Grid();
        grid.setWidth("480px");
        grid.setStyle("margin:0; padding:0; position: absolute; align: center; valign: center;");
        grid.makeNoStrip();
        grid.setOddRowSclass("even");

        var rows = new Rows();
        grid.appendChild(rows);

        var row = new Row();
        rows.appendChild(row);
        var div = new Panel();
        div.setAlign("right");
        div.appendChild(lFrom);
        row.appendChild(div);
        row.appendChild(fFrom);
        fFrom.setWidth("100%");

        row = new Row();
        rows.appendChild(row);
        div = new Panel();
        div.setAlign("right");
        div.appendChild(lTo);
        row.appendChild(div);
        row.appendChild(fUser?.getComponent());
        fUser?.getComponent()?.setWidth("100%");

        row = new Row();
        rows.appendChild(row);
        row.appendChild(new Label(""));
        row.appendChild(fTo);
        fTo.setWidth("100%");

        row = new Row();
        rows.appendChild(row);
        div = new Panel();
        div.setAlign("right");
        div.appendChild(lCc);
        row.appendChild(div);
        row.appendChild(fCcUser?.getComponent());
        fCcUser?.getComponent()?.setWidth("100%");

        row = new Row();
        rows.appendChild(row);
        row.appendChild(new Label(""));
        row.appendChild(fCc);
        fCc.setWidth("100%");

        row = new Row();
        rows.appendChild(row);
        row.setSpans("2");
        row.appendChild(new Separator());

        row = new Row();
        rows.appendChild(row);
        div = new Panel();
        div.setAlign("right");
        div.appendChild(lSubject);
        row.appendChild(div);
        row.appendChild(fSubject);
        fSubject.setWidth("100%");

        row = new Row();
        rows.appendChild(row);
        row.setSpans("2");
        row.appendChild(new Separator());

        row = new Row();
        rows.appendChild(row);
        div = new Panel();
        div.setAlign("right");
        div.appendChild(lAttachment);
        row.appendChild(div);
        row.appendChild(fAttachment);
        fAttachment.setWidth("100%");

        row = new Row();
        rows.appendChild(row);
        row.setSpans("2");
        row.appendChild(fMessage);
        fMessage.setWidth("100%");
        fMessage.setHeight("100%");
        fMessage.setRows(10);

        row = new Row();
        rows.appendChild(row);
        row.setSpans("2");
        row.appendChild(confirmPanel);
        confirmPanel.addActionListener(this);

        var layout = new Borderlayout();
        layout.setWidth("490px");
        layout.setHeight("470px");
        layout.setStyle("background-color: white; position: absolute;");

        var center = new Center();
        center.appendChild(grid);
        layout.appendChild(center);
        center.setStyle("background-color: white");

        var south = new South();
        south.appendChild(statusBar);
        layout.appendChild(south);
        south.setStyle("background-color: white");

        appendChild(layout);
    }

    /// <summary>Java <c>set(MUser from, String to, String subject, String message)</c>: sets the content fields and the
    /// status line (SMTP host).</summary>
    public void set(MUser? from, string? to, string? subject, string? message)
    {
        //  Content
        setFrom(from);
        setTo(to);
        setSubject(subject);
        setMessage(message);
        //
        statusBar.setStatusLine(GetSmtpHost());
    }

    /// <summary>Java <c>setTo(String newTo)</c>.</summary>
    public void setTo(string? newTo)
    {
        m_to = newTo;
        fTo.setText(m_to);
    }

    /// <summary>Java <c>setCc(String newCc)</c>.</summary>
    public void setCc(string? newCc)
    {
        m_cc = newCc;
        fCc.setText(m_cc);
    }

    /// <summary>Java <c>getTo()</c>.</summary>
    public string? getTo()
    {
        m_to = fTo.getText();
        return m_to;
    }

    /// <summary>Java <c>getCc()</c>.</summary>
    public string? getCc()
    {
        m_cc = fCc.getText();
        return m_cc;
    }

    /// <summary>Java <c>setFrom(MUser newFrom)</c>: shows the sender e-mail or "**Invalid**" when the address cannot be
    /// validated / send e-mail is not allowed.</summary>
    public void setFrom(MUser? newFrom)
    {
        m_from = newFrom;
        if (newFrom is null
            || !newFrom.IsEMailValid()
            || !newFrom.IsCanSendEMail())
        {
            fFrom.setText("**Invalid**");
        }
        else
        {
            fFrom.setText(m_from?.EMail);
        }
    }

    /// <summary>Java <c>getFrom()</c>.</summary>
    public MUser? getFrom() => m_from;

    /// <summary>Java <c>setSubject(String newSubject)</c>.</summary>
    public void setSubject(string? newSubject)
    {
        m_subject = newSubject;
        fSubject.setText(m_subject);
    }

    /// <summary>Java <c>getSubject()</c>.</summary>
    public string? getSubject()
    {
        m_subject = fSubject.getText();
        return m_subject;
    }

    /// <summary>Java <c>setMessage(String newMessage)</c>.</summary>
    public void setMessage(string? newMessage)
    {
        m_message = newMessage;
        fMessage.setText(m_message);
    }

    /// <summary>Java <c>getMessage()</c>.</summary>
    public string? getMessage()
    {
        m_message = fMessage.getText();
        return m_message;
    }

    /// <summary>Java <c>setAttachment(File attachment)</c>: hides the attachment label/field when null, otherwise shows
    /// the file name read-only.</summary>
    public void setAttachment(object? value)
    {
        var attachment = value switch
        {
            FileInfo fileInfo => fileInfo,
            string path when path.Length > 0 => new FileInfo(path),
            _ => null,
        };
        m_attachFile = attachment;
        if (attachment is null)
        {
            lAttachment.setVisible(false);
            fAttachment.setVisible(false);
        }
        else
        {
            lAttachment.setVisible(true);
            fAttachment.setVisible(true);
            fAttachment.setText(attachment.Name);
            fAttachment.setReadonly(true);
        }
    }

    /// <summary>Java <c>getAttachment()</c>.</summary>
    public FileInfo? getAttachment() => m_attachFile;

    /// <summary>Java <c>onEvent(Event event)</c>: Cancel closes; with a recipient, OK queues the e-mail notification
    /// (subject/message/attachment/recipients/cc) through DefaultNotifier, reports "MessageAddedToQueue" and closes.</summary>
    public void onEvent(object? e)
    {
        var target = e is ZkEvent zk ? zk.getTarget() : e;
        var id = target switch
        {
            ConfirmPanel panel => panel.getId(),
            Button button => button.getId() ?? button.getName(),
            string text => text,
            _ => null,
        };
        if (id == ConfirmPanel.A_CANCEL)
        {
            onClose();
        }

        if (string.IsNullOrEmpty(getTo()))
        {
            return;
        }

        //  Send
        if (id == ConfirmPanel.A_OK)
        {
            Trx.Run(transactionName =>
            {
                //  Get instance for notifier
                var notifier = new DefaultNotifier()
                    .WithContext(Env.GetCtx())
                    .WithTransactionName(transactionName);
                //  Send notification to queue
                _ = notifier
                    .ClearMessage()
                    .WithApplicationType(DefaultNotifier.DefaultNotificationType_EMail)
                    .WithText(getMessage())
                    .WithDescription(getSubject());
                if (m_user is not null)
                {
                    _ = notifier.WithUserId(m_user.AD_User_ID);
                }

                //  Attachment with name
                if (m_attachFile is { Exists: true })
                {
                    _ = notifier.AddAttachment(m_attachFile);
                }

                var recipients = Tokenize(getTo());
                if (recipients.Count > 0)
                {
                    _ = notifier.AddRecipient(recipients[0]);
                    for (var i = 1; i < recipients.Count; i++)
                    {
                        var recipient = recipients[i];
                        if (!string.IsNullOrEmpty(recipient))
                        {
                            _ = notifier.AddRecipient(recipient);
                        }
                    }
                }

                //  Copy
                foreach (var recipient in Tokenize(getCc()))
                {
                    if (!string.IsNullOrEmpty(recipient))
                    {
                        _ = notifier.AddRecipient(recipient);
                    }
                }

                //  Add to queue
                _ = notifier.AddToQueue();
            });
            //  Notify to user
            FDialog.info(0, this, "MessageAddedToQueue");
            onClose();
        }
        else if (id == ConfirmPanel.A_CANCEL)
        {
            onClose();
        }
    }

    /// <summary>Java <c>valueChange(ValueChangeEvent evt)</c>: a user chosen in the To lookup fills m_user and the To
    /// text with the user's e-mail; the Cc lookup fills m_ccuser and the Cc text.</summary>
    public void valueChange(ValueChangeEvent evt)
    {
        var source = evt.getSource();
        var value = evt.getNewValue();

        log.Info("Value=" + value);

        if (value is null)
        {
            return;
        }

        if (ReferenceEquals(source, fUser))
        {
            //  fUser
            if (value is int AD_User_ID)
            {
                m_user = MUser.Get(Env.GetCtx(), AD_User_ID);
                fTo.setValue(m_user?.EMail);
            }
        }
        else
        {
            //  fCcUser
            if (value is int AD_User_ID)
            {
                m_ccuser = MUser.Get(Env.GetCtx(), AD_User_ID);
                fCc.setValue(m_ccuser?.EMail);
            }
        }
    }

    /// <summary>Java <c>onClose()</c>: closes the dialog (the ported Window dispose).</summary>
    public void onClose()
    {
        dispose();
    }

    /// <summary>Splits an address list on space/comma/semicolon (Java <c>StringTokenizer(..., " ,;", false)</c>).</summary>
    private static List<string> Tokenize(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return [];
        }

        return [.. text.Split([' ', ',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)];
    }

    /// <summary>The SMTP host shown in the status line (Java <c>m_client.getSMTPHost()</c>, not declared by the ported
    /// MClient: read from the client's mail configuration, as the WinForms EMailDialog does).</summary>
    private string GetSmtpHost()
    {
        if (m_client is null)
        {
            return string.Empty;
        }

        var eMailConfig = MEMailConfig.Get(Env.GetCtx(), m_client.AD_EMailConfig_ID);
        return eMailConfig.GetID() != 0
            ? eMailConfig.SMTPHost ?? m_client.ToString() ?? string.Empty
            : m_client.ToString() ?? string.Empty;
    }
}
