using System.Net;
using System.Net.Mail;
using Adempiere.Core.Domains.Models;
using Compiere.Model;

namespace Compiere.Util;

/// <summary>
/// E-mail message with SMTP delivery, configured from <c>AD_EMailConfig</c>.
/// Port of <c>org.compiere.util.EMail</c>.
/// </summary>
/// <remarks>
/// Substitutions for JavaMail (<c>javax.mail</c>), which .NET does not provide:
/// <list type="bullet">
/// <item><c>Session</c> â†’ <see cref="EMailSession"/> over the same <c>mail.*</c> property bag (see <see cref="GetEMailProperties"/>).</item>
/// <item><c>SMTPTransport</c>/<c>Transport</c> â†’ <see cref="SmtpClient"/> built per send from those properties.</item>
/// <item><c>MimeMessage</c>/<c>MimeBodyPart</c>/<c>Multipart</c> â†’ <see cref="MailMessage"/> plus <see cref="Attachment"/> list.</item>
/// <item><c>InternetAddress</c> â†’ <see cref="EMailAddress"/>; <c>Authenticator</c> â†’ <see cref="EMailAuthenticator"/>.</item>
/// <item><c>DataSource</c>/<c>DataHandler</c>/<c>FileDataSource</c> â†’ stored attachment descriptors (file / bytes).</item>
/// </list>
/// Documented gaps: IMAP/POP3 retrieval (<see cref="GetStore"/>, <see cref="GetDefaultFolder"/>) â€” .NET has no built-in
/// IMAP client; the OAuth2 SASL provider (<c>java.security.Provider</c>) â€” no equivalent, so OAuth tokens are passed as the
/// SMTP password; URI attachments are logged and skipped; and the SMTP extensions (8BITMIME, DSN return option) have no
/// .NET counterpart.
/// </remarks>
public sealed class EMail
{
    /// <summary>The HTML mail marker used by the server bean.</summary>
    public const string HTML_MAIL_MARKER = "ContentType=text/html;";

    /// <summary>The success result of <see cref="Send"/>.</summary>
    public const string SENT_OK = "OK";

    private static readonly CLogger Log = CLogger.GetCLogger(typeof(EMail));

    private EMailAddress? from;
    private List<EMailAddress>? to;
    private List<EMailAddress>? cc;
    private List<EMailAddress>? bcc;
    private EMailAddress? replyTo;
    private string? subject;
    private string? messageText;
    private string? messageHTML;
    private string? host;
    private int port;
    private string? protocol;
    private string? encryptionType;
    private string? authMechanism;
    private bool isSmtpAuthorization;
    private string? domain;
    private long timeout;
    private long connectionTimeout;
    private int eMailConfigId;
    private List<object>? attachments;
    private EMailAuthenticator? auth;
    private string? user;
    private string token = "";
    private IDictionary<string, object?>? ctx;
    private MClient? client;
    private bool isManual;
    private bool valid;
    private string? sentMsg;
    private EMailSession? session;
    private string? messageId;

    /// <summary>Creates an e-mail for a client.</summary>
    public EMail(MClient client, string? from, string? to, string? subject, string? message)
        : this(client, 0, from, to, subject, message, false)
    {
    }

    /// <summary>Creates an e-mail for a client with an explicit mail config.</summary>
    public EMail(MClient client, int eMailConfigId, string? from, string? to, string? subject, string? message,
        bool html)
    {
        this.client = client;
        ctx = client.GetCtx();
        isManual = false;
        // FR [ 402 ]
        SetEMailParameters(eMailConfigId);
        // Configure e-mail.
        ConfigureEMail(from, to, subject, message, html);
        valid = IsValid(true);
    }

    /// <summary>Creates a manual e-mail (deprecated in Java as well).</summary>
    [Obsolete("Use the MClient-based constructor")]
    public EMail(string smtpHost, string? from, string? to, string? subject, string? message, bool html)
        : this(smtpHost, MEMailConfig.DEFAULT_SMTP_PORT, MEMailConfig.PROTOCOL_SMTP,
            MEMailConfig.ENCRYPTIONTYPE_None, MEMailConfig.AUTHMECHANISM_Login, from, to, subject, message, html)
    {
    }

    /// <summary>Creates a manual e-mail with full settings (deprecated in Java as well).</summary>
    [Obsolete("Use the MClient-based constructor")]
    public EMail(string? smtpHost, int smtpPort, string? protocol, string? encryptionType, string? authMechanism,
        string? from, string? to, string? subject, string? message, bool html)
    {
        SetSmtpHost(smtpHost);
        SetPort(smtpPort);
        SetProtocol(protocol);
        SetEncryptionType(encryptionType);
        SetAuthMechanism(authMechanism);
        isSmtpAuthorization = false;
        isManual = true;
        //
        if (from is null && to is null)
        {
            return;
        }

        // For send.
        ConfigureEMail(from, to, subject, message, html);
        // Is valid?
        valid = IsValid(true);
    }

    /// <summary>Creates a manual e-mail skeleton (deprecated in Java as well).</summary>
    [Obsolete("Use the MClient-based constructor")]
    public EMail(string? smtpHost, int smtpPort, string? protocol, string? encryptionType, string? authMechanism)
        : this(smtpHost, smtpPort, protocol, encryptionType, authMechanism, null, null, null, null, false)
    {
    }

    /// <summary>Creates an e-mail for a client and config, to be filled later.</summary>
    public EMail(MClient client, int eMailConfigId)
        : this(client, eMailConfigId, null, null, null, null, false)
    {
    }

    /// <summary>Creates an e-mail for a client, using its configured mail config.</summary>
    public EMail(MClient client)
        : this(client, client.AD_EMailConfig_ID)
    {
    }

    /// <summary>The mail session (created on first use).</summary>
    public EMailSession GetSession()
    {
        if (session is not null)
        {
            return session;
        }

        session = new EMailSession(GetEMailProperties(), auth);
        session.SetDebug(CLogMgt.IsLevelFinest());
        return session;
    }

    /// <summary>The IMAP/POP3 store â€” not supported (see the class remarks).</summary>
    public object? GetStore() => null;

    /// <summary>The default folder â€” not supported (see the class remarks).</summary>
    public object? GetDefaultFolder() => null;

    /// <summary>Sends the e-mail, returning <see cref="SENT_OK"/> or the error text.</summary>
    public string Send()
    {
        Log.Info("(" + host + ") " + from + " -> " + to);
        sentMsg = null;
        //
        if (!IsValid(true))
        {
            sentMsg = "Invalid Data";
            return sentMsg;
        }

        // FR [ 402 ]
        try
        {
            GetSession();
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Warning, "Auth=" + auth + " - " + e, e);
            sentMsg = e.ToString();
            return sentMsg;
        }

        try
        {
            using var message = new MailMessage();
            // Addresses
            if (from is not null)
            {
                message.From = from.ToMailAddress();
            }

            foreach (var address in GetTos() ?? [])
            {
                message.To.Add(address.ToMailAddress());
            }

            foreach (var address in GetCcs() ?? [])
            {
                message.CC.Add(address.ToMailAddress());
            }

            foreach (var address in GetBccs() ?? [])
            {
                message.Bcc.Add(address.ToMailAddress());
            }

            if (replyTo is not null)
            {
                message.ReplyToList.Add(replyTo.ToMailAddress());
            }

            message.Headers.Add("Comments", "AdempiereMail");
            message.Subject = GetSubject() ?? "";
            SetContent(message);
            messageId = "<" + Guid.NewGuid().ToString("N") + "@" + host + ">";
            Log.Fine("message =" + message.Subject);

            using var smtp = CreateSmtpClient();
            smtp.Send(message);
            Log.Fine("Success - MessageID=" + messageId);
        }
        catch (SmtpException me)
        {
            var sb = new System.Text.StringBuilder("(ME)");
            sb.Append(": ").Append(me.Message);
            if (me.InnerException is not null)
            {
                sb.Append(" ").Append(me.InnerException.Message);
            }

            // Java appends the client id when the host cannot be reached.
            if (me.Message.Contains("Could not connect to SMTP host:", StringComparison.Ordinal)
                || me.StatusCode == SmtpStatusCode.GeneralFailure)
            {
                var cc = "??";
                if (ctx is not null && ctx.TryGetValue("#AD_Client_ID", out var clientId))
                {
                    cc = clientId?.ToString() ?? "??";
                }

                sb.Append(" - AD_Client_ID=" + cc);
            }

            if (CLogMgt.IsLevelFinest())
            {
                Log.Log(LogLevel.Warning, sb.ToString(), me);
            }
            else
            {
                Log.Log(LogLevel.Warning, sb.ToString());
            }

            sentMsg = sb.ToString();
            return sb.ToString();
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "", e);
            sentMsg = e.Message;
            return e.Message;
        }

        if (CLogMgt.IsLevelFinest())
        {
            DumpMessage();
        }

        sentMsg = SENT_OK;
        return sentMsg;
    }

    /// <summary>The JavaMail-style property bag derived from the configuration.</summary>
    public Dictionary<string, string> GetEMailProperties()
    {
        var props = new Dictionary<string, string>();

        // For debug.
        if (CLogMgt.IsLevelFinest())
        {
            props["mail.debug"] = "true";
        }

        // Set host.
        if (host is not null)
        {
            props["mail.host"] = host;
        }

        props["mail.store.protocol"] = GetStringProtocol();
        props["mail.transport.protocol"] = GetStringProtocol();

        // SMTP
        if (GetProtocol() == MEMailConfig.PROTOCOL_SMTP)
        {
            if (timeout > 0)
            {
                props["mail.smtp.timeout"] = timeout.ToString();
            }

            if (timeout > 0)
            {
                props["mail.smtp.connectiontimeout"] = connectionTimeout.ToString();
            }

            props["mail.smtp.port"] = GetPort().ToString();

            // createAuthenticator was called.
            if (isSmtpAuthorization && auth is not null)
            {
                props["mail.smtp.auth"] = "true";
            }

            if (GetAuthMechanism() != MEMailConfig.AUTHMECHANISM_OAuth)
            {
                if (GetEncryptionType() == MEMailConfig.ENCRYPTIONTYPE_SSL)
                {
                    props["mail.smtp.ssl.enable"] = "true";
                }
                else if (GetEncryptionType() is MEMailConfig.ENCRYPTIONTYPE_TLS
                         or MEMailConfig.ENCRYPTIONTYPE_STARTTLS)
                {
                    props["mail.smtp.starttls.enable"] = "true";
                }

                if (GetAuthMechanism() == MEMailConfig.AUTHMECHANISM_NTLM)
                {
                    props["mail.smtp.auth.mechanisms"] = "NTLM";
                    if (domain is not null)
                    {
                        props["mail.smtp.auth.ntlm.domain"] = domain;
                    }
                }
            }
            else
            {
                props["mail.smtp.starttls.enable"] = "true";
                props["mail.smtp.sasl.enable"] = "true";
                props["mail.smtp.sasl.mechanisms"] = "XOAUTH2";
                props["mail.imaps.sasl.mechanisms.oauth2.oauthToken"] = token;
            }
        }

        if (GetProtocol() == MEMailConfig.PROTOCOL_IMAP)
        {
            if (timeout > 0)
            {
                props["mail.imap.timeout"] = timeout.ToString();
            }

            if (timeout > 0)
            {
                props["mail.imap.connectiontimeout"] = connectionTimeout.ToString();
            }

            if (auth is not null)
            {
                props["mail.imap.auth"] = "true";
            }

            props["mail.imap.port"] = GetPort().ToString();

            if (GetAuthMechanism() != MEMailConfig.AUTHMECHANISM_OAuth)
            {
                if (GetEncryptionType() == MEMailConfig.ENCRYPTIONTYPE_SSL)
                {
                    props["mail.imap.ssl.enable"] = "true";
                }
                else if (GetEncryptionType() is MEMailConfig.ENCRYPTIONTYPE_TLS
                         or MEMailConfig.ENCRYPTIONTYPE_STARTTLS)
                {
                    props["mail.imap.starttls.enable"] = "true";
                }

                if (GetAuthMechanism() == MEMailConfig.AUTHMECHANISM_NTLM)
                {
                    props["mail.imap.auth.mechanisms"] = "NTLM";
                    if (domain is not null)
                    {
                        props["mail.imap.auth.ntlm.domain"] = domain;
                    }
                }
            }
            else
            {
                props["mail.imap.starttls.enable"] = "true";
                props["mail.imap.sasl.enable"] = "true";
                props["mail.imap.sasl.mechanisms"] = "XOAUTH2";
            }
        }

        return props;
    }

    private void SetEMailParameters(int eMailConfigId)
    {
        if (eMailConfigId != 0)
        {
            this.eMailConfigId = eMailConfigId;
        }

        // Validate config.
        if (eMailConfigId == 0 && client is not null)
        {
            eMailConfigId = client.AD_EMailConfig_ID;
        }

        var eMailConfig = MEMailConfig.Get(ctx!, eMailConfigId);
        // Valid null.
        if (eMailConfig.GetID() != 0)
        {
            host = eMailConfig.SMTPHost;
            port = eMailConfig.Port;
            timeout = eMailConfig.Timeout;
            connectionTimeout = eMailConfig.ConnectionTimeout;
            protocol = eMailConfig.Protocol;
            encryptionType = eMailConfig.EncryptionType;
            authMechanism = eMailConfig.AuthMechanism;
            isSmtpAuthorization = eMailConfig.IsSmtpAuthorization == "Y";
            domain = eMailConfig.LDAPDomain;
        }
        else
        {
            _ = GetPort();
            _ = GetProtocol();
            _ = GetEncryptionType();
            _ = GetAuthMechanism();
            isSmtpAuthorization = false;
        }
    }

    private void ConfigureEMail(string? from, string? to, string? subject, string? message, bool html)
    {
        SetFrom(from);
        AddTo(to);
        if (string.IsNullOrEmpty(subject))
        {
            SetSubject("."); // pass validation
        }
        else
        {
            SetSubject(subject);
        }

        if (!string.IsNullOrEmpty(message))
        {
            if (html)
            {
                SetMessageHTML(subject!, message!);
            }
            else
            {
                SetMessageText(message);
            }
        }
    }

    /// <summary>Sets the port.</summary>
    public void SetPort(int port) => this.port = port;

    /// <summary>The configured mail config id (Java's <c>gerEMailConfigId</c> typo preserved).</summary>
    public int GerEMailConfigId() => eMailConfigId;

    /// <summary>The port (defaulted from protocol/encryption when unset).</summary>
    public int GetPort()
    {
        // Set default.
        if (port <= 0)
        {
            if (GetProtocol() == MEMailConfig.PROTOCOL_SMTP)
            {
                port = GetEncryptionType() == MEMailConfig.ENCRYPTIONTYPE_None
                    ? MEMailConfig.DEFAULT_SMTP_PORT
                    : MEMailConfig.DEFAULT_SMTP_SSL_PORT;
            }
            else if (GetProtocol() == MEMailConfig.PROTOCOL_POP3)
            {
                port = GetEncryptionType() == MEMailConfig.ENCRYPTIONTYPE_None
                    ? MEMailConfig.DEFAULT_POP3_PORT
                    : MEMailConfig.DEFAULT_POP3_SSL_PORT;
            }
            else if (GetProtocol() == MEMailConfig.PROTOCOL_IMAP)
            {
                port = GetEncryptionType() == MEMailConfig.ENCRYPTIONTYPE_None
                    ? MEMailConfig.DEFAULT_IMAP_PORT
                    : MEMailConfig.DEFAULT_IMAP_SSL_PORT;
            }
        }

        // Return.
        return port;
    }

    /// <summary>Sets the protocol.</summary>
    public void SetProtocol(string? protocol) => this.protocol = protocol;

    /// <summary>The protocol (SMTP by default).</summary>
    public string GetProtocol() => protocol ??= MEMailConfig.PROTOCOL_SMTP;

    /// <summary>Sets the encryption type.</summary>
    public void SetEncryptionType(string? encryptionType) => this.encryptionType = encryptionType;

    /// <summary>The encryption type (none by default).</summary>
    public string GetEncryptionType() => encryptionType ??= MEMailConfig.ENCRYPTIONTYPE_None;

    /// <summary>Sets the authentication mechanism.</summary>
    public void SetAuthMechanism(string? authMechanism) => this.authMechanism = authMechanism;

    /// <summary>The authentication mechanism (login by default).</summary>
    public string GetAuthMechanism() => authMechanism ??= MEMailConfig.AUTHMECHANISM_Login;

    /// <summary>The last send message.</summary>
    public string? GetSentMsg() => sentMsg;

    /// <summary>Whether the last send succeeded.</summary>
    public bool IsSentOK() => sentMsg is not null && SENT_OK == sentMsg;

    private void DumpMessage()
    {
        if (messageId is null)
        {
            return;
        }

        Log.Fine("- Message-ID: " + messageId);
    }

    /// <summary>Whether SMTP authorization is used.</summary>
    public bool IsSmtpAuthorization() => isSmtpAuthorization;

    /// <summary>The sent message id (JavaMail generated it; the port generates it at send time).</summary>
    public string? GetMessageID() => messageId;

    /// <summary>Sets the SMTP credentials (or the OAuth user/token when the mechanism is OAuth).</summary>
    public void CreateAuthenticator(string? username, string? password)
    {
        isSmtpAuthorization = false;
        if (GetAuthMechanism() == MEMailConfig.AUTHMECHANISM_OAuth)
        {
            user = username;
            token = password ?? "";
            isSmtpAuthorization = true;
        }
        else
        {
            if (username is null || password is null)
            {
                Log.Warning("Ignored - " + username + "/" + password);
                auth = null;
            }
            else
            {
                auth = new EMailAuthenticator(username, password);
                isSmtpAuthorization = true;
            }
        }
    }

    /// <summary>The JavaMail protocol name.</summary>
    public string GetStringProtocol()
    {
        if (GetProtocol() == MEMailConfig.PROTOCOL_SMTP)
        {
            return "smtp";
        }

        if (GetProtocol() == MEMailConfig.PROTOCOL_IMAP)
        {
            return "imap";
        }

        if (GetProtocol() == MEMailConfig.PROTOCOL_POP3)
        {
            return "pop3s";
        }

        return "";
    }

    /// <summary>The sender.</summary>
    public EMailAddress? GetFrom() => from;

    /// <summary>Sets the sender (adding the configured BCC copies, as Java does).</summary>
    public void SetFrom(string? newFrom)
    {
        if (newFrom is null)
        {
            valid = false;
            return;
        }

        try
        {
            from = new EMailAddress(newFrom, true);
            // No client.
            if (isManual)
            {
                return;
            }

            // Java calls addBcc() unconditionally here (upstream bug preserved).
            _ = MSysConfig.GetBooleanValue("MAIL_SEND_BCC_TO_FROM", false, Env.GetAD_Client_ID(Env.GetCtx()));
            AddBcc(newFrom);

            // Add copy.
            var bccAddressForAllMails = MSysConfig.GetValue("MAIL_SEND_BCC_TO_ADDRESS",
                Env.GetAD_Client_ID(Env.GetCtx()));
            if (!string.IsNullOrEmpty(bccAddressForAllMails))
            {
                AddBcc(bccAddressForAllMails);
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Warning, newFrom + ": " + e);
            valid = false;
        }
    }

    /// <summary>Adds a "to" recipient.</summary>
    public bool AddTo(string? newTo)
    {
        if (string.IsNullOrEmpty(newTo))
        {
            valid = false;
            return false;
        }

        EMailAddress ia;
        try
        {
            ia = new EMailAddress(newTo, true);
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Warning, newTo + ": " + e);
            valid = false;
            return false;
        }

        to ??= [];
        to.Add(ia);
        return true;
    }

    /// <summary>The first "to" recipient.</summary>
    public EMailAddress? GetTo() => to is null || to.Count == 0 ? null : to[0];

    /// <summary>All "to" recipients.</summary>
    public EMailAddress[]? GetTos() => to is null || to.Count == 0 ? null : [.. to];

    /// <summary>Adds a "cc" recipient.</summary>
    public bool AddCc(string? newCc)
    {
        if (string.IsNullOrEmpty(newCc))
        {
            return false;
        }

        EMailAddress ia;
        try
        {
            ia = new EMailAddress(newCc, true);
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Warning, newCc + ": " + e);
            return false;
        }

        cc ??= [];
        cc.Add(ia);
        return true;
    }

    /// <summary>All "cc" recipients.</summary>
    public EMailAddress[]? GetCcs() => cc is null || cc.Count == 0 ? null : [.. cc];

    /// <summary>Adds a "bcc" recipient.</summary>
    public bool AddBcc(string? newBcc)
    {
        if (string.IsNullOrEmpty(newBcc))
        {
            return false;
        }

        EMailAddress ia;
        try
        {
            ia = new EMailAddress(newBcc, true);
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Warning, newBcc + ": " + e.Message);
            return false;
        }

        bcc ??= [];
        bcc.Add(ia);
        return true;
    }

    /// <summary>All "bcc" recipients.</summary>
    public EMailAddress[]? GetBccs() => bcc is null || bcc.Count == 0 ? null : [.. bcc];

    /// <summary>Sets the reply-to address.</summary>
    public bool SetReplyTo(string? newTo)
    {
        if (string.IsNullOrEmpty(newTo))
        {
            return false;
        }

        EMailAddress ia;
        try
        {
            ia = new EMailAddress(newTo, true);
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Warning, newTo + ": " + e);
            return false;
        }

        replyTo = ia;
        return true;
    }

    /// <summary>The reply-to address.</summary>
    public EMailAddress? GetReplyTo() => replyTo;

    /// <summary>Sets the subject.</summary>
    public void SetSubject(string? newSubject)
    {
        if (string.IsNullOrEmpty(newSubject))
        {
            valid = false;
        }
        else
        {
            subject = newSubject;
        }
    }

    /// <summary>The subject.</summary>
    public string? GetSubject() => subject;

    /// <summary>Sets the plain-text message.</summary>
    public void SetMessageText(string? newMessage)
    {
        if (string.IsNullOrEmpty(newMessage))
        {
            valid = false;
        }
        else
        {
            messageText = newMessage;
            if (!messageText!.EndsWith('\n'))
            {
                messageText += "\n";
            }
        }
    }

    /// <summary>The plain-text message with CRLF line endings.</summary>
    public string GetMessageCRLF()
    {
        if (messageText is null)
        {
            return "";
        }

        var chars = messageText.ToCharArray();
        var sb = new System.Text.StringBuilder();
        for (var i = 0; i < chars.Length; i++)
        {
            var c = chars[i];
            if (c == '\n')
            {
                var previous = i - 1;
                if (previous >= 0 && chars[previous] == '\r')
                {
                    sb.Append(c);
                }
                else
                {
                    sb.Append("\r\n");
                }
            }
            else
            {
                sb.Append(c);
            }
        }

        return sb.ToString();
    }

    /// <summary>Sets the HTML message.</summary>
    public void SetMessageHTML(string? html)
    {
        if (string.IsNullOrEmpty(html))
        {
            valid = false;
        }
        else
        {
            messageHTML = html;
            if (!messageHTML!.EndsWith('\n'))
            {
                messageHTML += "\n";
            }
        }
    }

    /// <summary>Sets the HTML message from a subject and HTML fragment.</summary>
    public void SetMessageHTML(string subject, string? message)
    {
        this.subject = subject;
        var sb = new System.Text.StringBuilder("<HTML>\n")
            .Append("<HEAD>\n")
            .Append("<TITLE>\n")
            .Append(subject + "\n")
            .Append("</TITLE>\n")
            .Append("</HEAD>\n");
        sb.Append("<BODY>\n")
            .Append("<H2>" + subject + "</H2>" + "\n")
            .Append(message)
            .Append("\n")
            .Append("</BODY>\n");
        sb.Append("</HTML>\n");
        messageHTML = sb.ToString();
    }

    /// <summary>The HTML message.</summary>
    public string? GetMessageHTML() => messageHTML;

    /// <summary>Adds a file attachment.</summary>
    public void AddAttachment(FileInfo? file)
    {
        if (file is null)
        {
            return;
        }

        attachments ??= [];
        attachments.Add(file);
    }

    /// <summary>Adds file attachments.</summary>
    public void AddAttachments(IEnumerable<FileInfo>? files)
    {
        if (files is null)
        {
            return;
        }

        foreach (var file in files)
        {
            AddAttachment(file);
        }
    }

    /// <summary>Adds a URI attachment (logged and skipped at send: the port has no URL data source).</summary>
    public void AddAttachment(Uri? url)
    {
        if (url is null)
        {
            return;
        }

        attachments ??= [];
        attachments.Add(url);
    }

    /// <summary>Adds an in-memory attachment.</summary>
    public void AddAttachment(byte[]? data, string? type, string? name)
    {
        if (data is null)
        {
            return;
        }

        AddAttachment(new ByteArrayDataSource(data, type).SetName(name));
    }

    /// <summary>Adds a data-source attachment.</summary>
    public void AddAttachment(ByteArrayDataSource? dataSource)
    {
        if (dataSource is null)
        {
            return;
        }

        attachments ??= [];
        attachments.Add(dataSource);
    }

    private void SetContent(MailMessage message)
    {
        // Local character set (Java reads Ini.getCharset()).
        message.SubjectEncoding = System.Text.Encoding.UTF8;
        message.BodyEncoding = System.Text.Encoding.UTF8;

        // Simple message.
        if (attachments is null || attachments.Count == 0)
        {
            if (string.IsNullOrEmpty(messageHTML))
            {
                message.Body = GetMessageCRLF();
            }
            else
            {
                message.Body = messageHTML;
                message.IsBodyHtml = true;
            }

            Log.Fine("(simple) " + GetSubject());
            return;
        }

        // Multi-part message.
        if (string.IsNullOrEmpty(messageHTML))
        {
            message.Body = GetMessageCRLF();
        }
        else
        {
            message.Body = messageHTML;
            message.IsBodyHtml = true;
        }

        foreach (var attachment in attachments)
        {
            switch (attachment)
            {
                case FileInfo file when file.Exists:
                    message.Attachments.Add(new Attachment(file.FullName));
                    Log.Fine("Added Attachment " + file.Name);
                    break;
                case FileInfo file:
                    Log.Log(LogLevel.Warning, "File does not exist: " + file);
                    break;
                case ByteArrayDataSource dataSource:
                    message.Attachments.Add(new Attachment(new MemoryStream(dataSource.GetData() ?? []),
                        dataSource.GetName() ?? "attachment", dataSource.GetContentType() ?? "application/octet-stream"));
                    Log.Fine("Added Attachment " + dataSource.GetName());
                    break;
                case Uri url:
                    // Java streams the URL through URLDataSource; the port logs and skips (documented gap).
                    Log.Log(LogLevel.Warning, "URI attachments are not supported: " + url);
                    break;
                default:
                    Log.Log(LogLevel.Warning, "Attachement type unknown: " + attachment);
                    break;
            }
        }
    }

    /// <summary>Sets the SMTP host.</summary>
    public void SetSmtpHost(string? newSmtpHost)
    {
        if (string.IsNullOrEmpty(newSmtpHost))
        {
            valid = false;
        }
        else
        {
            host = newSmtpHost;
        }
    }

    /// <summary>The SMTP host.</summary>
    public string? GetSmtpHost() => host;

    /// <summary>Whether the message is valid.</summary>
    public bool IsValid() => valid;

    /// <summary>Whether the message is valid, optionally re-checking every field.</summary>
    public bool IsValid(bool recheck)
    {
        if (!recheck)
        {
            return valid;
        }

        // From
        if (from is null || from.Address.Length == 0 || from.Address.Contains(' '))
        {
            Log.Warning("From is invalid=" + from);
            return false;
        }

        // To
        var ias = GetTos();
        if (ias is null)
        {
            Log.Warning("No To");
            return false;
        }

        for (var i = 0; i < ias.Length; i++)
        {
            if (ias[i] is null || ias[i].Address.Length == 0 || ias[i].Address.Contains(' '))
            {
                Log.Warning("To(" + i + ") is invalid=" + ias[i]);
                return false;
            }
        }

        // Host
        if (string.IsNullOrEmpty(host))
        {
            Log.Warning("SMTP Host is invalid" + host);
            return false;
        }

        // Subject
        if (string.IsNullOrEmpty(subject))
        {
            Log.Warning("Subject is invalid=" + subject);
            return false;
        }

        return true;
    }

    /// <summary>The stored attachments.</summary>
    public object[] GetAttachments() => attachments is null ? [] : [.. attachments];

    /// <inheritdoc />
    public override string ToString()
        => "EMail[" + "From:" + from
           + ",To:" + GetTo()
           + ",Subject=" + GetSubject()
           + "]";

    /// <summary>Validates mail delivery by sending a test message (Java's helper).</summary>
    public static string? ValidateMailDelivery(IDictionary<string, object?> ctx, string? requestEMail,
        string? requestPassword, int eMailConfigId, string? name)
    {
        if (string.IsNullOrEmpty(requestEMail))
        {
            return "No Request EMail for " + name;
        }

        var email = new EMail(MClient.Get(ctx), eMailConfigId, requestEMail, requestEMail,
            "Adempiere EMail Test", "Adempiere EMail Test", false);
        email.CreateAuthenticator(requestEMail, requestPassword);

        try
        {
            var returnMessage = email.Send();
            if (SENT_OK == returnMessage)
            {
                Log.Info("Sent Test EMail to " + requestEMail);
                return "OK";
            }

            var mailConfig = new MEMailConfig(ctx, eMailConfigId, null);
            Log.Warning("Could NOT send Test EMail from "
                        + mailConfig.SMTPHost + ": " + requestEMail
                        + " to " + requestEMail + ": " + returnMessage);
            return returnMessage;
        }
        catch (Exception ex)
        {
            Log.Severe(name + " - " + ex.Message);
            return ex.Message;
        }
    }

    private SmtpClient CreateSmtpClient()
    {
        var smtp = new SmtpClient(host, GetPort())
        {
            DeliveryMethod = SmtpDeliveryMethod.Network,
            EnableSsl = GetEncryptionType() is MEMailConfig.ENCRYPTIONTYPE_SSL
                or MEMailConfig.ENCRYPTIONTYPE_TLS
                or MEMailConfig.ENCRYPTIONTYPE_STARTTLS
        };

        if (timeout > 0)
        {
            smtp.Timeout = (int)Math.Min(timeout, int.MaxValue);
        }

        if (auth is not null)
        {
            smtp.UseDefaultCredentials = false;
            smtp.Credentials = auth.GetPasswordAuthentication();
        }
        else if (GetAuthMechanism() == MEMailConfig.AUTHMECHANISM_OAuth && user is not null)
        {
            // The OAuth token is used as the SMTP password (the SASL provider has no .NET equivalent).
            smtp.UseDefaultCredentials = false;
            smtp.Credentials = new NetworkCredential(user, token);
        }

        return smtp;
    }

    /// <summary>
    /// Creates a manual (context-free) e-mail exactly as Java's
    /// <c>new EMail(host, port, protocol, encryptionType, authMechanism, from, to, subject, message, html)</c>.
    /// </summary>
    /// <remarks>
    /// This is the setup tool's sanctioned construction path: <c>org.compiere.install.ConfigurationData</c> (ported as
    /// <c>Compiere.Install.ConfigurationData</c>) sends its mail-server connectivity test mail before any
    /// <see cref="MClient"/> or database context exists, which is why the port keeps Java's manual constructor reachable
    /// through this factory for that caller instead of un-obsoleting it for client code. Call
    /// <see cref="CreateAuthenticator(string?, string?)"/> and <see cref="Send"/> exactly as Java does.
    /// </remarks>
    /// <param name="host">the SMTP host.</param>
    /// <param name="port">the SMTP port.</param>
    /// <param name="protocol">the protocol code (<see cref="MEMailConfig.PROTOCOL_SMTP"/>, ...).</param>
    /// <param name="encryptionType">the encryption-type code (<see cref="MEMailConfig.ENCRYPTIONTYPE_None"/>, ...).</param>
    /// <param name="authMechanism">the authentication-mechanism code
    /// (<see cref="MEMailConfig.AUTHMECHANISM_Login"/>, ...).</param>
    /// <param name="from">the sender address.</param>
    /// <param name="to">the recipient address.</param>
    /// <param name="subject">the subject.</param>
    /// <param name="message">the message body.</param>
    /// <param name="html">whether the body is HTML.</param>
    /// <returns>the e-mail, configured but not yet sent.</returns>
    public static EMail CreateWithoutClient(string host, int port, string protocol, string encryptionType,
        string authMechanism, string from, string to, string subject, string message, bool html)
    {
        // The manual constructor is [Obsolete] to steer client code to the MClient-based path; the installer has no
        // client context, so it is reached here intentionally. The suppression is contained in this method.
#pragma warning disable CS0618
        return new EMail(host, port, protocol, encryptionType, authMechanism, from, to, subject, message, html);
#pragma warning restore CS0618
    }
}
