using System.Text;

namespace Compiere.Util;

/// <summary>
/// Apps Server Connection Test.
/// Port of <c>org.compiere.util.ConnectTest</c> (192 Java lines).
/// </summary>
/// <remarks>
/// <para>
/// JNDI/JNP/EJB gap: Java builds a <c>javax.naming.InitialContext</c> over the JBoss JNP provider and walks the naming
/// tree (<c>testJNP</c>), then looks the remote EJB up through <c>context.lookup(Status.JNDI_NAME)</c> (<c>testEJB</c>).
/// Neither <c>javax.naming</c> (JNDI/JNDI tree walking) nor a remote EJB container exists in the port; the C# port keeps
/// the EJB contract only as <c>Compiere.Interfaces.Status</c>. The two JNDI-only methods (Java lines 74-163) and the
/// context creation in the constructor (lines 55-70) are therefore documented gaps; this port keeps the environment
/// setup/printing of the constructor and <see cref="Main"/> intact.
/// </para>
/// <para>
/// Substitutions: <c>java.util.Hashtable</c> -&gt; <see cref="Dictionary{TKey,TValue}"/>; Java's
/// <c>Hashtable.toString()</c> (<c>{k=v, k=v}</c>) -&gt; <see cref="FormatEnvironment"/> (the JDK collection's
/// <c>AbstractMap.toString</c> format); <c>InetAddress.getLocalHost().getHostName()</c> -&gt;
/// <see cref="System.Net.Dns.GetHostName"/>; <c>UnknownHostException</c> -&gt;
/// <see cref="System.Net.Sockets.SocketException"/>; <c>printStackTrace()</c> -&gt; <see cref="Exception.ToString"/>
/// written to standard error.
/// </para>
/// <para>
/// The Java <c>main</c> variable <c>ct</c> is not otherwise used, so the port leaves the constructor call as a plain
/// expression (same object, same lifetime).
/// </para>
/// </remarks>
public class ConnectTest
{
    /// <summary>Java <c>InitialContext.INITIAL_CONTEXT_FACTORY</c> property name.</summary>
    private const string InitialContextFactory = "java.naming.factory.initial";

    /// <summary>Java <c>InitialContext.URL_PKG_PREFIXES</c> property name.</summary>
    private const string InitialContextUrlPkgPrefixes = "java.naming.factory.url.pkgs";

    /// <summary>Java <c>InitialContext.PROVIDER_URL</c> property name.</summary>
    private const string InitialContextProviderUrl = "java.naming.provider.url";

    /// <summary>
    /// Connection Test Constructor.
    /// </summary>
    /// <param name="serverName">Server name or IP.</param>
    public ConnectTest(string? serverName)
    {
        Console.WriteLine("ConnectTest: " + serverName);
        Console.WriteLine();
        //
        var env = new Dictionary<string, string>(StringComparer.Ordinal);
        env[InitialContextFactory] = "org.jnp.interfaces.NamingContextFactory";
        env[InitialContextUrlPkgPrefixes] = "org.jboss.naming:org.jnp.interfaces";
        env[InitialContextProviderUrl] = serverName ?? "";
        //	env.put(InitialContext.SECURITY_PROTOCOL, "");				//	"ssl"
        //	env.put(InitialContext.SECURITY_AUTHENTICATION, "none");	//	"none", "simple", "strong"
        //	env.put(InitialContext.SECURITY_PRINCIPAL, "");
        //	env.put(InitialContext.SECURITY_CREDENTIALS, "");

        //	Get Context
        Console.WriteLine("Creating context ...");
        Console.WriteLine("  " + FormatEnvironment(env));
        //	GAP: javax.naming.InitialContext is absent from the port.
        //	InitialContext context = null;
        //	try { context = new InitialContext(env); }
        //	catch (Exception e) { System.err.println("ERROR: Could not create context: " + e); return; }
        //	GAP: testJNP(serverName, context) walks the JNDI tree through NamingEnumeration<NameClassPair>.
        //	GAP: testEJB(serverName, context) does context.lookup(Status.JNDI_NAME) and calls the remote EJB.
    }	//	ConnectTest

    /// <summary>Start Method.</summary>
    /// <param name="args">serverName.</param>
    public static void Main(string[] args)
    {
        string? serverName = null;
        if (args.Length > 0)
        {
            serverName = args[0];
        }

        if (string.IsNullOrEmpty(serverName))
        {
            try
            {
                serverName = System.Net.Dns.GetHostName();
            }
            catch (System.Net.Sockets.SocketException ex)
            {
                Console.Error.WriteLine(ex.ToString());
            }
        }

        //	Start
        new ConnectTest(serverName);	//	Java: ConnectTest ct = new ConnectTest (serverName);
    }	//	main

    /// <summary>
    /// Renders the environment like Java's <c>Hashtable.toString()</c> (<c>AbstractMap</c> format).
    /// </summary>
    /// <param name="env">Environment entries.</param>
    /// <returns>The text Java printed for the hashtable.</returns>
    private static string FormatEnvironment(Dictionary<string, string> env)
    {
        var sb = new StringBuilder("{");
        var first = true;
        foreach (var entry in env)
        {
            if (!first)
            {
                sb.Append(", ");
            }

            sb.Append(entry.Key).Append('=').Append(entry.Value);
            first = false;
        }

        return sb.Append('}').ToString();
    }
}	//	ConnectTest
