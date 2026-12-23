using System.Net.Sockets;
using Adempiere.Exceptions;

namespace Compiere.Tools;

/// <summary>
/// Test/list utility for a Java RMI registry.
/// Port of <c>org.compiere.tools.RMIUtil</c> (107 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Process\Staging</c>; Java package <c>org.compiere.tools</c> → C#
/// namespace <see cref="Compiere.Tools"/> (the namespace of the ported <c>Compiere\Tools\FileUtil.cs</c>), so it belongs
/// in <c>Compiere\Tools\RMIUtil.cs</c> after the lead relocates it. "Locate package": the Java file is
/// <c>org/compiere/tools/RMIUtil.java</c>.</para>
/// <para><b>RMI transport gap (precise).</b> Java imports <c>java.rmi.Naming</c>,
/// <c>java.rmi.registry.LocateRegistry</c> and <c>java.rmi.registry.Registry</c>. Java RMI (the remoting/registry
/// protocol, <c>Remote</c>/<c>RemoteException</c> semantics and the <c>rmi://host:port</c> naming service) has no .NET
/// counterpart in this port: there is no RMI registry, no <c>Naming</c>/<c>LocateRegistry</c> equivalent and no
/// replacement remoting package, and none is invented here. Consequently the two constructor blocks cannot list a
/// registry: they keep Java's section headings and the same <c>try</c>/<c>catch</c> shape, raise
/// <see cref="AdempiereException"/> with this gap text where Java calls the RMI API, and the catches print the failure
/// where Java's <c>printStackTrace()</c> does, so the observable output is the same two section headings followed by the
/// two failures.</para>
/// <para><b>Ported local logic.</b> <see cref="TestPort"/> does not need RMI at all: it opens a plain TCP socket to
/// <c>localhost:1099</c> and dumps the bytes the port sends. That is fully expressible, so it is ported with
/// <see cref="TcpClient"/>/<see cref="NetworkStream"/> (Java <c>java.net.Socket</c>/<c>InputStream</c>). Java comments out
/// its only call (<c>// testPort();</c>), so the method is unreachable in Java as well; it is kept for line-for-line
/// fidelity (it is the only local, non-RMI logic in the class) and because it remains callable by a developer harness.
/// <see cref="Main"/> is the Java <c>main</c> test entry point (<c>new RMIUtil()</c>).</para>
/// <para><b>Substitutions:</b></para>
/// <list type="bullet">
/// <item><c>Registry</c>/<c>String[] list = registry.list()</c> and <c>Naming.list("rmi://localhost:1099")</c> →
/// the documented gap above; the <c>size=</c>/<c>-- name</c> print loop is not reachable without a listing and is
/// therefore kept only as a comment at the gap.</item>
/// <item><c>java.net.Socket</c> → <see cref="TcpClient"/>; <c>Socket.getInputStream()</c> →
/// <see cref="TcpClient.GetStream"/>; <c>InputStream.read()</c> → <see cref="NetworkStream.ReadByte"/> (returns
/// <c>-1</c> at end of stream, exactly like Java's <c>read()</c>); <c>(char)i</c> → the same <see cref="char"/>
/// conversion.</item>
/// <item><c>catch (IOException)</c> → <c>catch (Exception)</c>: Java's <c>IOException</c> covers both the connect and
/// the read failure of this block, while .NET splits them into <see cref="SocketException"/> (connect) and
/// <see cref="IOException"/> (read); one catch keeps Java's "print and continue" behaviour for every socket failure.</item>
/// <item><c>e.printStackTrace()</c>/<c>System.err</c> → <see cref="Console.Error"/>; <c>ex.printStackTrace()</c> of the
/// constructor blocks → <see cref="Console.Error"/> too (the port prints <see cref="Exception.ToString"/>, the
/// stack-trace text equivalent).</item>
/// <item><c>System.out.println</c> → <see cref="Console"/>; Java <c>main(String[] args)</c> → <see cref="Main"/> (the C#
/// entry-point name; the port's developer-harness classes port their Java <c>main</c> the same way).</item>
/// <item>The Java comment <c>// System.out.println("- " + RemoteServer.getClientHost());</c> is kept as a comment; the
/// type is RMI-only and does not exist in the port.</item>
/// </list>
/// </remarks>
public class RMIUtil
{
    /// <summary>
    /// The precise port gap: Java RMI has no .NET counterpart and no remoting package is added.
    /// </summary>
    private const string RmiTransportGap =
        "Java RMI is not ported: RMIUtil uses java.rmi.registry.LocateRegistry/Registry and java.rmi.Naming, which have "
        + "no .NET counterpart here and no replacement remoting package is added. The TCP port probe is ported; the "
        + "registry and naming-service listings cannot be expressed.";

    /// <summary>
    /// Creates the utility and lists the RMI registry and naming-service contents.
    /// </summary>
    public RMIUtil()
    {
        //	testPort();
        try
        {
            Console.WriteLine("Registry ------------------------------------");
            //	Java: Registry registry = LocateRegistry.getRegistry();
            //	      System.out.println("- " + registry);
            //	      String[] list = registry.list();
            //	      System.out.println("- size=" + list.length);
            //	      for (int i = 0; i < list.length; i++) { System.out.println("-- " + list[i]); }
            throw new AdempiereException(RmiTransportGap);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex.ToString());
        }

        try
        {
            Console.WriteLine("Server --------------------------------------");
            //	Java: System.out.println("- " + RemoteServer.getClientHost());
            //	      String[] list = Naming.list("rmi://localhost:1099");
            //	      System.out.println("- size=" + list.length);
            //	      for (int i = 0; i < list.length; i++) { System.out.println("-- " + list[i]); }
            throw new AdempiereException(RmiTransportGap);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex.ToString());
        }
    } //	RMIUtil

    /// <summary>
    /// Tests whether the RMI registry port answers and dumps the bytes it sends (Java <c>testPort</c>, commented out of
    /// the constructor in Java as well; see the type remarks).
    /// </summary>
    private void TestPort()
    {
        try
        {
            Console.WriteLine("Test Port -----------------------------------");
            var socket = new TcpClient("localhost", 1099);
            Console.WriteLine("- Socket=" + socket);
            //
            var input = socket.GetStream();
            var i = 0;
            while (i >= 0)
            {
                i = input.ReadByte();
                if (i >= 0)
                {
                    Console.WriteLine((char)i);
                }
            }
        }
        catch (Exception ex)
        {
            //	Java: catch (IOException ex) { ex.printStackTrace(); } - see the type remarks for the wider catch.
            Console.Error.WriteLine(ex.ToString());
        }
    }

    /// <summary>
    /// Test entry point (Java <c>public static void main(String[] args)</c>).
    /// </summary>
    public static void Main(string[] args)
    {
        new RMIUtil();
    } //	Main
} //	RMIUtil
