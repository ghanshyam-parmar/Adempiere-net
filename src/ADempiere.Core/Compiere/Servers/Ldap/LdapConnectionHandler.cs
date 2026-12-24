using System.Net.Sockets;
using Compiere.Model;
using Compiere.Util;

namespace Compiere.Servers.Ldap;

/// <summary>
/// LDAP connection handler: reads bind/unbind/search requests from one socket, builds the response with <see cref="LdapResult"/>
/// and closes the connection when the result says so.
/// </summary>
/// <remarks>
/// Port of <c>org.compiere.ldap.LdapConnectionHandler</c> (serverRoot, 208 Java lines). Java's <c>java.net.Socket</c> streams →
/// <see cref="Socket.Receive(byte[], int, int, SocketFlags)"/> / <see cref="Socket.Send(byte[])"/>; the Java <c>Thread</c> subclass is a
/// plain class whose <see cref="Start"/> starts a background thread.
/// </remarks>
public class LdapConnectionHandler
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(LdapConnectionHandler));
    private Socket? m_socket;
    private MLdapProcessor? m_model;

    /// <summary>Creates the handler for an accepted socket (Java <c>LdapConnectionHandler(Socket, MLdapProcessor)</c>).</summary>
    /// <param name="socket">the accepted socket.</param>
    /// <param name="model">the LDAP processor model.</param>
    public LdapConnectionHandler(Socket socket, MLdapProcessor model)
    {
        try
        {
            m_socket = socket;
            m_socket.NoDelay = true; //	should not be required (setTcpNoDelay)
            m_model = model;
        }
        catch (Exception exception)
        {
            Log.Log(LogLevel.Severe, "", exception);
        }
    }

    /// <summary>Starts the handler on a background thread (Java <c>Thread.start()</c>).</summary>
    public void Start()
    {
        var thread = new Thread(Run) { IsBackground = true, Name = "LdapConnectionHandler" };
        thread.Start();
    }

    /// <summary>Handles the connection (Java <c>run()</c>).</summary>
    public void Run()
    {
        try
        {
            if (m_socket is null || !m_socket.Connected)
            {
                return;
            }

            var msg = new LdapMessage();
            var ldapUser = new MLdapUser();
            var result = new LdapResult();
            var activeSession = true;
            while (activeSession)
            {
                //	Read.
                var buffer = new byte[512];
                var length = m_socket.Receive(buffer, 0, 512, SocketFlags.None);

                //	Decode the input message buffer.
                result.Reset(msg, ldapUser);
                msg.Reset(result);
                msg.Decode(buffer, length);
                if (msg.GetOperation() == LdapMessage.UNBIND_REQUEST)
                {
                    break;
                }

                //	Not unbind, so we can create a response.
                var bytes = result.GetResult(m_model!);

                //	Send the response back.
                _ = m_socket.Send(bytes);

                //	If there's error or successfully authenticated the user, close the connection to avoid too many open connections.
                if (result.GetDone())
                {
                    break;
                }
            }
        }
        catch (Exception exception)
        {
            Log.Log(LogLevel.Severe, "run - " + exception.Message, exception);
        }

        try
        {
            m_socket?.Close();
        }
        catch (Exception exception)
        {
            Log.Log(LogLevel.Warning, "Socket - " + exception.Message, exception);
        }

        m_socket = null;
    }

    /// <inheritdoc />
    public override string ToString() => "LdapConnectionHandler[" + GetHashCode() + "]";
}
