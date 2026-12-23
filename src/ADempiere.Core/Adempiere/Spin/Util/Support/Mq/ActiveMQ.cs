using Adempiere.Apps;
using Adempiere.Exceptions;
using Compiere.Util;

namespace Adempiere.Spin.Util.Support.Mq;

/// <summary>
/// Apache ActiveMQ message-queue support: configuration/validation of the application registration plus the
/// publish/subscribe/connect contract of <c>AbstractMessageQueue</c>.
/// Port of <c>org.spin.util.support.mq.ActiveMQ</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><b>Transport gap (precise)</b>: Java imports <c>javax.jms.*</c> (<c>Connection</c>,
/// <c>ConnectionFactory</c>, <c>Session</c>, <c>Destination</c>, <c>Message</c>, <c>MessageProducer</c>,
/// <c>BytesMessage</c>) and <c>org.apache.activemq.ActiveMQConnectionFactory</c>. No JMS API, no Apache ActiveMQ
/// client and no replacement messaging package exists in this port, and none is invented here. Consequently
/// <see cref="Connect"/> cannot create a broker connection and <see cref="Publish"/> cannot create a session,
/// producer or message. Both keep Java's validation order first, then throw
/// <see cref="AdempiereException"/> carrying <see cref="JmsTransportGap"/> (the exact, documented gap). Everything
/// that does not need the transport is ported in full: registration loading and validation
/// (<see cref="SetAppRegistrationId"/>), the setters/getters, the credential/URL/channel checks of
/// <see cref="TestConnection"/>, and the <c>connection == null</c> guards. <see cref="Disconnect"/> reproduces Java's
/// own <c>@Connection@ @NotFound@</c> error because no JMS connection can ever be set.</item>
/// <item><b>Missing base class</b>: Java's <c>AbstractMessageQueue</c> (which adds an
/// <c>AppRegistrationEventListener</c> registry and <c>fireDeviceEvent</c>) is not ported. Following the convention
/// used for <c>DefaultNotifier</c>, this class implements the ported <see cref="IAppSupport"/> interface directly and
/// exposes the four abstract members of the base class as public members (<see cref="Publish"/>,
/// <see cref="Subscribe"/>, <see cref="Connect"/>, <see cref="Disconnect"/>). The listener registry is unused by
/// <c>ActiveMQ</c> in Java (it never registers/fires events), so nothing observable is lost; re-derive it from
/// <c>AbstractMessageQueue</c> once that class, <c>AppRegistrationEvent</c> and <c>AppRegistrationEventListener</c>
/// are ported.</item>
/// <item><c>org.spin.util.support.mq.IMessageQueue</c> → the ported <see cref="IMessageQueue"/> in
/// <see cref="Compiere.Util"/> (Java's own <c>getType()</c> is renamed <see cref="IMessageQueue.GetMessageType"/>
/// there because <see cref="object.GetType"/> exists; same constants, same members).</item>
/// <item><c>java.util.Properties ctx</c>: only <see cref="Env.GetCtx"/> is used; <c>MADAppRegistration.getById</c> →
/// <see cref="MADAppRegistration.GetById"/> (nullable in the port; the null-forgiving operator keeps Java's
/// immediate dereference).</item>
/// <item><c>e.printStackTrace()</c> in the anonymous test payload's <c>FileNotFoundException</c> catch is not
/// reproduced: the port returns <see langword="null"/>, which is Java's result after printing. The anonymous inner
/// class is ported as the private nested <see cref="TestPayload"/>.</item>
/// <item><c>CLogger</c> stays a field and logs the same message-type annotations Java logs while building the JMS
/// message (the "Message sent" log is unreachable without the transport).</item>
/// </list>
/// </remarks>
public class ActiveMQ : IAppSupport
{
    /// <summary>
    /// The precise port gap: the Apache ActiveMQ / JMS transport is absent and no SDK is fabricated.
    /// </summary>
    private const string JmsTransportGap =
        "Apache ActiveMQ transport is not ported: the Java class uses javax.jms and the ActiveMQ client "
        + "(ActiveMQConnectionFactory, Connection, Session, MessageProducer, BytesMessage), which have no .NET "
        + "counterpart here and no replacement package is added. Application-registration configuration and validation "
        + "are ported; connect/publish cannot open a broker connection.";

    /// <summary>Static logger.</summary>
    private readonly CLogger log = CLogger.GetCLogger(typeof(ActiveMQ));

    /// <summary>Registration id.</summary>
    private int registrationId = 0;

    /// <summary>Secret token (Java's <c>userName</c>).</summary>
    private string? userName = null;

    /// <summary>Password.</summary>
    private string? password = null;

    /// <summary>URL.</summary>
    private string? url = null;

    /// <summary>
    /// Connection placeholder for Java's <c>javax.jms.Connection</c>. The type does not exist in this port and the
    /// value is never assigned (see the transport gap); it is kept so the Java <c>connection == null</c> guards and
    /// their error messages remain in place.
    /// </summary>
    private object? connection = null;

    /// <summary>Creates the ActiveMQ support object.</summary>
    public ActiveMQ()
    {
        //	Constructor
    }

    /// <summary>
    /// Publishes a message to a channel.
    /// </summary>
    /// <param name="channel">Queue/topic name.</param>
    /// <param name="payload">Message payload.</param>
    /// <remarks>
    /// Java creates a JMS session/destination/producer and a <c>TextMessage</c> or <c>BytesMessage</c>. That part is
    /// the documented transport gap; the validation order and the message-type dispatch/logging are kept.
    /// </remarks>
    public void Publish(string channel, IMessageQueue payload)
    {
        if (global::Compiere.Util.Util.IsEmpty(userName))
        {
            throw new AdempiereException("@SecretToken@ @NotFound@");
        }

        if (connection is null)
        {
            throw new AdempiereException("@Connection@ @NotFound@");
        }

        //	Java builds the JMS message here (session/destination/producer); absent transport.
        if (payload.GetMessageType() == IMessageQueue.TEXT)
        {
            log.Config("Message Type (Text)");
        }
        else if (payload.GetMessageType() == IMessageQueue.FILE)
        {
            log.Config("Message Type (File)");
        }

        //	Transport gap: no JMS producer/session can be created.
        throw new AdempiereException(JmsTransportGap);
    }

    /// <summary>
    /// Subscribes to a channel.
    /// </summary>
    /// <param name="channel">Queue/topic name.</param>
    /// <remarks>Java's body performs only the two validations below; it is ported completely.</remarks>
    public void Subscribe(string channel)
    {
        if (global::Compiere.Util.Util.IsEmpty(userName))
        {
            throw new AdempiereException("@AD_User_ID@ @NotFound@");
        }

        if (connection is null)
        {
            throw new AdempiereException("@Connection@ @NotFound@");
        }
    }

    /// <summary>
    /// Sets the application registration id and loads the credentials from it.
    /// </summary>
    /// <param name="registrationId">Application registration id.</param>
    public void SetAppRegistrationId(int registrationId)
    {
        this.registrationId = registrationId;
        var registration = MADAppRegistration.GetById(Env.GetCtx(), GetAppRegistrationId(), null)!;
        var userName = registration.GetParameterValue("UserName");
        var password = registration.GetParameterValue("Password");
        var url = registration.GetParameterValue("URL");
        if (global::Compiere.Util.Util.IsEmpty(userName))
        {
            throw new AdempiereException("@AD_User_ID@ @NotFound@");
        }

        if (global::Compiere.Util.Util.IsEmpty(password))
        {
            throw new AdempiereException("@Password@ @NotFound@");
        }

        if (global::Compiere.Util.Util.IsEmpty(url))
        {
            throw new AdempiereException("@URL@ @NotFound@");
        }

        //	Set values
        SetUserName(userName!);
        SetPassword(password!);
        SetUrl(url!);
    }

    /// <summary>
    /// Gets the application registration id.
    /// </summary>
    /// <returns>Registration id.</returns>
    public int GetAppRegistrationId() => registrationId;

    /// <summary>
    /// Connects to the broker.
    /// </summary>
    /// <remarks>
    /// Java creates an <c>ActiveMQConnectionFactory(userName, password, url)</c> connection and starts it. The
    /// transport is the documented gap.
    /// </remarks>
    public void Connect()
    {
        //	Java: if (connection == null) { new ActiveMQConnectionFactory(...).createConnection(); }
        //	      connection.start();
        throw new AdempiereException(JmsTransportGap);
    }

    /// <summary>
    /// Disconnects from the broker.
    /// </summary>
    /// <remarks>
    /// Java throws <c>@Connection@ @NotFound@</c> when no connection exists; otherwise closes it. No connection can be
    /// created in this port, so the null guard always applies and the close path reports the same gap.
    /// </remarks>
    public void Disconnect()
    {
        if (connection is null)
        {
            throw new AdempiereException("@Connection@ @NotFound@");
        }

        //	
        //	Transport gap: connection.close(); connection = null;
        throw new AdempiereException(JmsTransportGap);
    }

    /// <summary>
    /// Tests the connection using the registration parameters.
    /// </summary>
    /// <returns><c>"Ok"</c> on success, otherwise the Adempiere message/error text (Java's behaviour).</returns>
    public string? TestConnection()
    {
        string? message = null;
        try
        {
            var registration = MADAppRegistration.GetById(Env.GetCtx(), GetAppRegistrationId(), null)!;
            userName = registration.GetParameterValue("UserName");
            password = registration.GetParameterValue("Password");
            url = registration.GetParameterValue("URL");
            var channel = registration.GetParameterValue("TargetChannel");
            if (global::Compiere.Util.Util.IsEmpty(userName))
            {
                return "@AD_User_ID@ @NotFound@";
            }

            if (global::Compiere.Util.Util.IsEmpty(password))
            {
                return "@Password@ @NotFound@";
            }

            if (global::Compiere.Util.Util.IsEmpty(url))
            {
                return "@URL@ @NotFound@";
            }

            if (global::Compiere.Util.Util.IsEmpty(channel))
            {
                return "@Channel@ @NotFound@";
            }

            Connect();
            Publish(channel!, new TestPayload());
            message = "Ok";
        }
        catch (Exception e)
        {
            message = e.Message;
        }

        return message;
    }

    /// <summary>
    /// Sets the secret token/user name.
    /// </summary>
    /// <param name="userName">User name.</param>
    public void SetUserName(string userName) => this.userName = userName;

    /// <summary>
    /// Sets the password.
    /// </summary>
    /// <param name="password">Password.</param>
    public void SetPassword(string password) => this.password = password;

    /// <summary>
    /// Sets the broker URL.
    /// </summary>
    /// <param name="url">Broker URL.</param>
    public void SetUrl(string url) => this.url = url;

    /// <summary>
    /// Java's anonymous <c>IMessageQueue</c> test payload used by <see cref="TestConnection"/> (file type,
    /// <c>"Test.pdf"</c>, text <c>"Hi"</c>, input stream from a hard-coded path).
    /// </summary>
    private sealed class TestPayload : IMessageQueue
    {
        /// <inheritdoc />
        public int GetMessageType() => IMessageQueue.FILE;

        /// <inheritdoc />
        public string? GetMessageAsText() => "Hi";

        /// <inheritdoc />
        public Stream? GetMessageAsInputStream()
        {
            try
            {
                return new FileStream("/tmp/Factura_Nacional_1000158.pdf", FileMode.Open, FileAccess.Read);
            }
            catch (FileNotFoundException)
            {
                //	Java prints the stack trace and returns null; the port returns null.
                return null;
            }
        }

        /// <inheritdoc />
        public object? GetMessage() => GetMessageAsText();

        /// <inheritdoc />
        public string? GetFileName() => "Test.pdf";
    }
} //	ActiveMQ
