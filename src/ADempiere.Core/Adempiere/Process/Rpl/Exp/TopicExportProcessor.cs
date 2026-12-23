using System.Globalization;
using System.Xml;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Util;

namespace Adempiere.Process.Rpl.Exp;

/// <summary>
/// Exports a replication document to a JMS topic (EXP processor).
/// Port of <c>org.adempiere.process.rpl.exp.TopicExportProcessor</c> (213 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Process\Staging</c> (staging folders are excluded from compilation);
/// Java package <c>org.adempiere.process.rpl.exp</c> → C# namespace <see cref="Adempiere.Process.Rpl.Exp"/>.</para>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><b>Missing interface</b>: <c>org.adempiere.process.rpl.IExportProcessor</c> is not ported (only the marker
/// <c>IExportProcessorDefinition</c> exists; <c>ExportHelper</c> documents the same gap). The class therefore cannot
/// implement it. The Java contract is a single method, kept here as the public
/// <see cref="Process(IDictionary{string,object?},MEXPProcessor,XmlDocument,Trx)"/> with the identical parameter order;
/// once the interface is ported, add <c>: IExportProcessor</c> and keep the signature.</item>
/// <item><b>JMS/ActiveMQ transport gap (precise)</b>: Java imports <c>javax.jms.*</c> (<c>Connection</c>,
/// <c>DeliveryMode</c>, <c>Destination</c>, <c>JMSException</c>, <c>MessageProducer</c>, <c>Session</c>,
/// <c>TextMessage</c>) and <c>org.apache.activemq.ActiveMQConnectionFactory</c>. No JMS API, no Apache ActiveMQ client
/// and no replacement messaging package exists in this port, and none is invented here (the ported
/// <c>ActiveMQ</c> support class documents the same gap). The XML document is therefore serialised and the send is
/// attempted exactly as Java does, but <see cref="SendJmsMessage"/> cannot create the connection factory, connection,
/// session, destination, producer or text message: after reproducing Java's credential branch and logging the values it
/// would have used, it throws <see cref="AdempiereException"/> carrying the exact gap text. Everything that does not
/// need the transport (parameter reading, validation, serialisation) is ported in full.</item>
/// <item><b>JAXP/DOM gap</b>: <c>javax.xml.transform.TransformerFactory</c>/<c>Transformer</c>/<c>DOMSource</c>/
/// <c>StreamResult</c>/<c>OutputKeys</c> are not ported (no JAXP). Java serialises the <c>org.w3c.dom.Document</c>
/// through an identity transformer with <c>INDENT=yes</c>; the port serialises the same
/// <see cref="System.Xml.XmlDocument"/> with <see cref="XmlDocument.Save(XmlWriter)"/> over an
/// <see cref="XmlWriter"/> configured with <see cref="XmlWriterSettings.Indent"/>, which is the platform's equivalent
/// pretty-print. The JVM-version hack (<c>System.getProperty("java.version").startsWith("1.5.0")</c> →
/// <c>tranFactory.setAttribute("indent-number", 1)</c>) is omitted: there is no JVM and no transformer factory. The
/// serialisation differs only in the XML declaration, whose <c>encoding</c> reflects the <see cref="XmlWriter"/>
/// (UTF-16 over a <c>StringWriter</c>) where the Java transformer declares UTF-8 by default; element content and
/// indentation are the same.</item>
/// <item><c>java.util.Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>.
/// Java does not read <c>ctx</c> in this method either; the parameter is kept for the interface contract.</item>
/// <item><c>org.w3c.dom.Document</c> → <see cref="XmlDocument"/>; <c>java.io.StringWriter</c> →
/// <see cref="StringWriter"/>; <c>throws Exception</c> has no C# counterpart and is not declared;
/// <c>java.lang.Exception</c> → <see cref="Exception"/>; <c>JMSException</c> is the transport gap above.</item>
/// <item><c>expProcessor.getHost()</c>/<c>getPort()</c>/<c>getAccount()</c>/<c>getPasswordInfo()</c> are the generated
/// <see cref="X_EXP_Processor"/> properties. <c>trx.getTrxName()</c> → <see cref="Trx.TrxName"/>.
/// <c>log.info</c> → <see cref="CLogger.Info(string)"/>, <c>log</c> is created for this type
/// (<c>CLogger.getCLogger(getClass())</c>).</item>
/// <item><c>processorParameters[i].getValue().equals("...")</c> → <see cref="string.Equals(string?,string?,StringComparison)"/>
/// with <see cref="StringComparison.Ordinal"/>: Java would throw a <c>NullPointerException</c> for a null
/// <c>Value</c>, the port treats it as "no match" (same branch, no exception).</item>
/// <item><c>Integer.parseInt(String)</c> → <see cref="int.Parse(string,NumberStyles,IFormatProvider)"/> with
/// <see cref="NumberStyles.AllowLeadingSign"/> and the invariant culture (Java's <c>parseInt</c> accepts an optional sign
/// and digits only; the <c>NumberFormatException</c> has no .NET counterpart, <see cref="FormatException"/> is thrown for
/// the same malformed values); <c>Boolean.parseBoolean(String)</c> → <see cref="bool.TryParse(string,out bool)"/>, which
/// yields <see langword="false"/> for every value other than <c>true</c>/<c>True</c>, as Java does.</item>
/// </list>
/// </remarks>
public class TopicExportProcessor
{
    /// <summary>Logger.</summary>
    protected CLogger log = CLogger.GetCLogger(typeof(TopicExportProcessor));

    /// <summary>
    /// The precise port gap: the Apache ActiveMQ / JMS transport is absent and no SDK is fabricated.
    /// </summary>
    private const string JmsTransportGap =
        "JMS topic export is not ported: the Java class uses javax.jms (Connection, Session, Destination, "
        + "MessageProducer, TextMessage) and org.apache.activemq.ActiveMQConnectionFactory, which have no .NET "
        + "counterpart here and no replacement package is added. Parameter validation and the XML serialisation are "
        + "ported; the broker message cannot be created or sent.";

    /// <summary>
    /// Process the export: read the processor parameters, serialise the document and send it to the topic.
    /// </summary>
    /// <param name="ctx">Context (unused in Java as well).</param>
    /// <param name="expProcessor">Export processor configuration.</param>
    /// <param name="document">Document to export.</param>
    /// <param name="trx">Transaction.</param>
    public void Process(IDictionary<string, object?> ctx, MEXPProcessor expProcessor, XmlDocument document, Trx trx)
    {
        var host = expProcessor.Host;
        var port = expProcessor.Port;
        var account = expProcessor.Account;
        var password = expProcessor.PasswordInfo;
        string? protocol = null;
        string? topicName = "";
        string? clientID = null;
        string? timeToLiveStr = null;
        var timeToLive = 10000;
        var isDeliveryModePersistent = true;

        // Read all processor parameters and set them!
        X_EXP_ProcessorParameter[] processorParameters = expProcessor.GetEXP_ProcessorParameters(trx.TrxName);
        if (processorParameters is not null && processorParameters.Length > 0)
        {
            for (var i = 0; i < processorParameters.Length; i++)
            {
                log.Info("ProcesParameter          Value = " + processorParameters[i].Value);
                log.Info("ProcesParameter ParameterValue = " + processorParameters[i].ParameterValue);
                if (string.Equals(processorParameters[i].Value, "topicName", StringComparison.Ordinal))
                {
                    topicName = processorParameters[i].ParameterValue;
                }
                else if (string.Equals(processorParameters[i].Value, "protocol", StringComparison.Ordinal))
                {
                    protocol = processorParameters[i].ParameterValue;
                }
                else if (string.Equals(processorParameters[i].Value, "clientID", StringComparison.Ordinal))
                {
                    clientID = processorParameters[i].ParameterValue;
                }
                else if (string.Equals(processorParameters[i].Value, "timeToLive", StringComparison.Ordinal))
                {
                    timeToLiveStr = processorParameters[i].ParameterValue;
                    timeToLive = int.Parse(timeToLiveStr!, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
                }
                else if (string.Equals(processorParameters[i].Value, "isDeliveryModePersistent", StringComparison.Ordinal))
                {
                    isDeliveryModePersistent = bool.TryParse(processorParameters[i].ParameterValue, out var persistent)
                        && persistent;
                }
                else
                {
                    // Some other mandatory parameter here
                }
            }
        }

        if (global::Compiere.Util.Util.IsEmpty(topicName))
        {
            throw new Exception("Missing " + X_EXP_ProcessorParameter.Table_Name + " with key 'topicName'!");
        }

        if (global::Compiere.Util.Util.IsEmpty(protocol))
        {
            throw new Exception("Missing " + X_EXP_ProcessorParameter.Table_Name + " with key 'protocol'!");
        }

        if (global::Compiere.Util.Util.IsEmpty(clientID))
        {
            throw new Exception("Missing " + X_EXP_ProcessorParameter.Table_Name + " with key 'clientID'!");
        }

        if (global::Compiere.Util.Util.IsEmpty(timeToLiveStr))
        {
            throw new Exception("Missing " + X_EXP_ProcessorParameter.Table_Name + " with key 'timeToLive'!");
        }

        // Construct Transformer Factory and Transformer
        //	Java: TransformerFactory.newInstance() + newTransformer() with OutputKeys.INDENT="yes". JAXP is not ported;
        //	XmlWriter with indentation is the platform equivalent (see the type remarks).
        var settings = new XmlWriterSettings
        {
            Indent = true,
        };
        string markup;
        using (var writer = new StringWriter(CultureInfo.InvariantCulture))
        {
            using (var xmlWriter = XmlWriter.Create(writer, settings))
            {
                document.Save(xmlWriter);
            }

            // =================================== Write to String
            markup = writer.ToString();
        }

        SendJmsMessage(host, port, markup, protocol!, topicName!, clientID!, account, password, timeToLive,
            isDeliveryModePersistent);
    }

    /// <summary>
    /// Sends the serialised document to the JMS topic.
    /// </summary>
    /// <param name="host">Broker host.</param>
    /// <param name="port">Broker port.</param>
    /// <param name="msg">Serialised XML document.</param>
    /// <param name="protocol">Network protocol (tcp, ...), set as an EXP_ProcessorParameter.</param>
    /// <param name="topicName">Topic name, set as an EXP_ProcessorParameter.</param>
    /// <param name="clientID">Client id, set as an EXP_ProcessorParameter. Java does not use it either (the
    /// <c>connection.setClientID(clientID)</c> call is commented out); the port logs it for traceability.</param>
    /// <param name="userName">User name for the connection, or <see langword="null"/> for an anonymous one.</param>
    /// <param name="password">Password for the connection, or <see langword="null"/> for an anonymous one.</param>
    /// <param name="timeToLive">Message time to live in milliseconds.</param>
    /// <param name="isDeliveryModePersistent">Whether the delivery mode is persistent.</param>
    /// <exception cref="AdempiereException">Always: the JMS transport is not ported (see the type remarks).</exception>
    private void SendJmsMessage(string? host, int port, string msg, string? protocol, string? topicName,
        string? clientID, string? userName, string? password, int timeToLive, bool isDeliveryModePersistent)
    {
        // Create a ConnectionFactory
        // network protocol (tcp, ...) set as EXP_ProcessorParameter
        var brokerUrl = protocol + "://" + host + ":" + port;
        //	Java: ActiveMQConnectionFactory connectionFactory = new ActiveMQConnectionFactory(brokerUrl);
        // Create a Connection
        if (userName is not null && password is not null)
        {
            //	Java: connection = connectionFactory.createConnection(userName, password);
            log.Info("JMS connection requested with credentials, user = " + userName);
        }
        else
        {
            //	Java: connection = connectionFactory.createConnection();
            log.Info("JMS connection requested anonymously");
        }

        log.Info("JMS message for broker " + brokerUrl + ", topic = " + topicName + ", clientID = " + clientID
            + ", timeToLive = " + timeToLive + ", persistent = " + isDeliveryModePersistent + ", payload = "
            + msg.Length + " characters");

        //	Java: connection.start(); session = connection.createSession(true, Session.AUTO_ACKNOWLEDGE);
        //	      destination = session.createTopic(topicName); producer = session.createProducer(destination);
        //	      producer.setTimeToLive(timeToLive); producer.setDeliveryMode(PERSISTENT/NON_PERSISTENT);
        //	      TextMessage message = session.createTextMessage(msg); producer.send(message); session.commit();
        //	      log.info("JMS Message sent!"); — all of that needs the absent transport.
        throw new AdempiereException(JmsTransportGap);
    }
}
