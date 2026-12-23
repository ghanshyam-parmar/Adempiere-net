namespace Compiere.Util;

/// <summary>
/// Message Queuing (Oracle Advanced Queuing transport).
/// Port of <c>org.compiere.util.Queue</c>.
/// </summary>
/// <remarks>
/// <para><b>Port scope (measured on the Java source)</b>: the Java class body is almost entirely dead code, so this
/// port is deliberately an empty sealed class. The file has exactly four <c>*/</c> occurrences: the licence header
/// (line 16), the class Javadoc (line 28), the <c>serialVersionUID</c> Javadoc (line 34) and line 447. One block comment
/// opened on line 36 therefore swallows lines 37-446 — the whole queue implementation — so the only member the Java
/// compiler sees inside <c>public final class Queue implements Serializable</c> is
/// <c>private static final long serialVersionUID = -4858407108018676415L</c>. That field is a Java-serialization
/// artifact with no C# counterpart and is omitted, as in every ported class; <c>java.io.Serializable</c> itself has no
/// counterpart here. No Java member is omitted, and no member is added: there is no live behaviour to port.</para>
/// <para><b>Why the dead block cannot be ported as live code</b>: the commented block is a complete Oracle AQ transport
/// that depends on <c>oracle.AQ.*</c> / <c>oracle.jms.*</c> types that do not exist in this port and that are not
/// re-created here (no invented messaging types):</para>
/// <list type="bullet">
/// <item>session/queue lifecycle — <c>AQDriverManager.createAQSession</c>, <c>AQSession</c>,
/// <c>AQQueue</c>, <c>AQQueueTable</c>, <c>AQQueueTableProperty</c>, <c>AQQueueProperty</c>,
/// <c>AQQueueTable.drop</c>, <c>AQQueue.start</c>, <c>Queue.close(boolean)</c>;</item>
/// <item>queue names/flags — <c>s_queueName = "AQ_"</c>, <c>s_toServer = "S"</c>, <c>s_toClient = "C"</c>,
/// <c>s_table_extension = "_Tab"</c>, payload type <c>RAW</c>, sort order <c>ENQ_TIME</c>,
/// <c>setMultiConsumer(false)</c>, <c>AQQueueProperty.INFINITE</c> retention;</item>
/// <item>message API — <c>AQMessage</c>, <c>AQRawPayload</c> (<c>setStream</c>/<c>getBytes</c>),
/// <c>AQEnqueueOption</c>, <c>AQDequeueOption</c> (<c>setWaitTime</c>, <c>DEQUEUE_REMOVE</c>,
/// <c>DEQUEUE_BROWSE</c>), <c>queue.enqueue</c>/<c>queue.dequeue</c>;</item>
/// <item>error handling — <c>AQException</c> and <c>AQOracleSQLException.getErrorCode() == 25228</c> (one-second
/// dequeue timeout, treated as "no message");</item>
/// <item>payload serialization — <c>ObjectOutputStream</c>/<c>ObjectInputStream</c> over
/// <c>java.io.Serializable</c>, which .NET has no equivalent for.</item>
/// </list>
/// <para><b>Commented Java API surface (dead in Java, therefore not declared here)</b>: <c>close(boolean)</c>,
/// <c>send(Serializable, boolean)</c>, <c>receive(boolean)</c>, <c>listMessages(boolean)</c>,
/// <c>sendToServer</c>, <c>sendToClient</c>, <c>receiveFromServer</c>, <c>receiveFromClient</c>, the private
/// <c>createSession/getSession/createQueue/getQueue/dropQueues/deserialize</c> helpers and <c>main</c>. Nothing in the
/// Java tree calls them (a tree-wide search finds no caller of <c>Queue.*</c>), and re-creating the class shell with
/// these signatures would be inventing API that javac never sees. If the Java body is ever uncommented, port the
/// transport behind an interface instead of re-deriving the AQ types.</para>
/// </remarks>
public sealed class Queue
{
}   //  Queue
