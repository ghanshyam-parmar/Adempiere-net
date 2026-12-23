using Adempiere.Exceptions;

namespace Adempiere.Process.Rpl.Exp;

/// <summary>
/// Developer harness that publishes three text messages plus one empty message to a JMS topic.
/// Port of <c>org.adempiere.process.rpl.exp.MultiplePublisher</c> (61 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Process\Staging</c>; Java package
/// <c>org.adempiere.process.rpl.exp</c> → C# namespace <see cref="Adempiere.Process.Rpl.Exp"/> (the namespace of the
/// ported <c>TopicExportProcessor</c>), so it belongs in
/// <c>Adempiere\Process\Rpl\Exp\MultiplePublisher.cs</c> after the lead relocates it. It is in the same Java package as
/// <c>MultiplePublisher.java</c> ("locate package": <c>org.adempiere.process.rpl.exp</c>, not a top-level package).</para>
/// <para><b>JMS transport gap (precise).</b> Java imports <c>javax.jms.*</c> (<c>TopicConnection</c>,
/// <c>TopicSession</c>, <c>Topic</c>, <c>TopicPublisher</c>, <c>TopicConnectionFactory</c>, <c>TextMessage</c>,
/// <c>Session</c>, <c>JMSException</c>) and <c>javax.naming.*</c> (<c>InitialContext</c>, the JNDI lookups of
/// <c>"TopicDurable"</c> and <c>"asunto"</c>). No JMS API, no JNDI and no replacement messaging package exists in this
/// port, and none is invented here (the ported <c>ActiveMQ</c> support class and <c>TopicExportProcessor</c> document
/// the same gap). The class is a standalone developer harness whose whole body is JMS: the constructor creates the JNDI
/// context/connection factory/connection/session/topic/publisher, <c>publishMessages</c> creates a <c>TextMessage</c>
/// and publishes it three times plus one empty message (advancing the static <c>startindex</c>), and <c>finish</c>
/// closes the connection. Everything that does not need the transport is kept: the class shape, the public
/// <c>topicName</c> constant <c>"asunto"</c>, the <c>topicConnection</c> null field, and - importantly - Java's own
/// failure handling, which swallows every JMS error and only prints a fixed message. Because the constructor's catch
/// swallows the failure and leaves the session null, Java's observable behaviour is exactly: one line
/// "Error en constructor de MultiplePublisher", then one line "Error en metodo publishMessages() de MultiplePublisher"
/// plus a <c>NullPointerException</c> stack trace, then a no-op <c>finish</c>. The port reproduces that behaviour by
/// raising <see cref="AdempiereException"/> with this gap text at the point of the absent JNDI/JMS calls, inside the
/// same try/catch blocks; the caught exception is printed with <see cref="Exception.ToString"/> where Java prints the
/// stack trace.</para>
/// <para><b>Omitted members and locals (with reason):</b></para>
/// <list type="bullet">
/// <item><c>topicSession</c>, <c>topic</c>, <c>topicPublisher</c> fields: their only assignments are the JMS calls that
/// cannot exist, and nothing ever reads them (Java's <c>publishMessages</c> would, but its first JMS statement already
/// fails, see below); keeping never-read fields would violate the port's no-unused-members rule. The JMS types
/// themselves are not fabricated.</item>
/// <item><c>static int startindex</c>: only assigned (<c>startindex = i</c>) after a successful publish loop, which can
/// never run without the transport; its initial value 0 is unobservable, so the counter is not carried.</item>
/// <item>The <c>publishMessages</c> locals <c>TextMessage message</c>, <c>int i</c>, <c>NUMMSGS = 3</c> and
/// <c>MSG_TEXT = "Message"</c>, and the publish loop itself: all are JMS-only, and Java's first statement of the body
/// (<c>topicSession.createTextMessage()</c>) throws because the swallowed constructor left <c>topicSession</c> null. The
/// exact Java lines are preserved as a comment at the throw site so the loop can be restored with a real JMS
/// binding.</item>
/// <item><c>topicConnection</c> is kept (typed <see cref="object"/>? as the placeholder for Java's
/// <c>javax.jms.TopicConnection</c>, the same device the ported <c>ActiveMQ</c> uses) because <c>finish</c> reads it in
/// its null guard.</item>
/// </list>
/// <para>Other substitutions: <c>System.out.println</c> → <see cref="Console"/>; Java method
/// <c>publishMessages</c>/<c>finish</c> → <see cref="PublishMessages"/>/<see cref="Finish"/>;
/// <c>e.printStackTrace()</c> → <see cref="Exception.ToString"/> (the port's stack-trace text equivalent);
/// <c>new String("Message")</c> is a Java anti-pattern with the same value as the literal and is not carried.</para>
/// </remarks>
public class MultiplePublisher
{
    /// <summary>
    /// The precise port gap: the JMS/JNDI transport is absent and no SDK is fabricated.
    /// </summary>
    private const string JmsTransportGap =
        "JMS topic publishing is not ported: MultiplePublisher uses javax.jms (TopicConnection, TopicSession, Topic, "
        + "TopicPublisher, TextMessage, Session, JMSException) and javax.naming (InitialContext lookups of "
        + "\"TopicDurable\" and \"asunto\"), which have no .NET counterpart here and no replacement package is added. "
        + "The class shape and its swallowed-error behaviour are ported; no JNDI context, broker connection, session, "
        + "topic, publisher or message can be created.";

    /// <summary>
    /// Placeholder for Java's <c>javax.jms.TopicConnection</c>. The type does not exist in this port; the value is only
    /// ever null (see the type remarks), kept because <see cref="Finish"/> reads it in Java's null guard.
    /// </summary>
    private object? topicConnection = null;

    /// <summary>Topic name (Java <c>public final String topicName = "asunto"</c>).</summary>
    public readonly string topicName = "asunto";

    /// <summary>
    /// Creates the publisher.
    /// </summary>
    /// <remarks>
    /// Java creates the JNDI context, the durable topic connection factory, the connection, the auto-acknowledge
    /// session, the topic and the publisher, and swallows every failure by printing "Error en constructor de
    /// MultiplePublisher". The transport is the documented gap; the same catch prints the same line.
    /// </remarks>
    public MultiplePublisher()
    {
        try
        {
            //	Java also declares "TopicConnectionFactory topicConnectionFactory = null;" - a JMS-type local that has no
            //	place in the port (it is only used by the absent transport calls below).
            //	Java:
            //	InitialContext contexto = new InitialContext();
            //	topicConnectionFactory = (TopicConnectionFactory) contexto.lookup("TopicDurable");
            //	topicConnection = topicConnectionFactory.createTopicConnection();
            //	topicSession = topicConnection.createTopicSession(false, Session.AUTO_ACKNOWLEDGE);
            //	topic = (Topic) contexto.lookup("asunto");
            //	topicPublisher = topicSession.createPublisher(topic);
            throw new AdempiereException(JmsTransportGap);
        }
        catch (Exception)
        {
            Console.WriteLine("Error en constructor de MultiplePublisher");
        }
    }

    /// <summary>
    /// Publishes the three messages plus the empty one.
    /// </summary>
    /// <remarks>
    /// Java creates a <c>TextMessage</c>, loops <c>NUMMSGS</c> times from the static <c>startindex</c> publishing
    /// <c>"Message " + (i + 1)</c>, publishes one empty <c>Message</c> and stores the next <c>startindex</c>. All of it
    /// needs the absent transport, and Java's first statement already fails on the null session; the whole method is
    /// therefore the same swallowed failure: one fixed line plus the stack trace. The exact Java body is kept below as
    /// a comment.
    /// </remarks>
    public void PublishMessages()
    {
        try
        {
            //	Java body (needs javax.jms):
            //	TextMessage message = null;
            //	int i;
            //	final int NUMMSGS = 3;
            //	final String MSG_TEXT = new String("Message");
            //	message = topicSession.createTextMessage();   <-- fails here: topicSession is null
            //	for (i = startindex; i < startindex + NUMMSGS; i++) {
            //		message.setText(MSG_TEXT + " " + (i + 1));
            //		System.out.println("Publicado mensaje: " + message.getText());
            //		topicPublisher.publish(message);
            //	}
            //	topicPublisher.publish(topicSession.createMessage());
            //	startindex = i;
            throw new AdempiereException(JmsTransportGap);
        }
        catch (Exception e)
        {
            Console.WriteLine("Error en metodo publishMessages() de MultiplePublisher");
            Console.WriteLine(e.ToString());
        }
    }

    /// <summary>
    /// Closes the topic connection, ignoring JMS failures.
    /// </summary>
    /// <remarks>Java catches and ignores <c>JMSException</c>; the port swallows the documented gap instead. No
    /// connection can ever be created, so the branch is unreachable (kept for line-for-line fidelity of the null
    /// guard).</remarks>
    public void Finish()
    {
        if (topicConnection is not null)
        {
            try
            {
                //	Java: topicConnection.close();
                throw new AdempiereException(JmsTransportGap);
            }
            catch (AdempiereException)
            {
                //	Java: catch (JMSException e) { } - ignored.
            }
        }
    }
}
