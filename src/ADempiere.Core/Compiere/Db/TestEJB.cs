using Compiere.Db.Core;

namespace Compiere.Db;

/// <summary>
/// Test harness for the application-server naming service (EJB remoting): points the connection definition at an apps
/// host, opens the naming context, prints its environment and its bound names and looks the remote <c>Status</c> object
/// up.
/// Port of <c>org.compiere.db.TestEJB</c> (88 Java lines).
/// </summary>
/// <remarks>
/// <para>Substitutions (the JNDI model is the port's in-process substitute, see <c>JndiSubstitutes</c>):</para>
/// <list type="bullet">
/// <item><c>CConnection.get(null)</c> → <see cref="CConnection.Get(string?)"/>; <c>cc.setAppsHost("dev1")</c> →
/// <see cref="CConnection.SetAppsHost(string?)"/>; <c>cc.getInitialContext(false)</c> →
/// <see cref="CConnection.GetInitialContext(bool)"/>.</item>
/// <item><c>javax.naming.InitialContext</c> → <see cref="InitialContext"/>; <c>ic.getEnvironment()</c> → the environment
/// dictionary, rendered by <see cref="EnvironmentText"/> in the <c>{key=value, ...}</c> shape
/// <c>java.util.Hashtable.toString()</c> produces.</item>
/// <item><c>NamingEnumeration&lt;NameClassPair&gt; ic.list("")</c> with the <c>hasMore()/next()</c> loop →
/// <c>foreach</c> over <see cref="InitialContext.List(string?)"/>. Java prints each
/// <c>NameClassPair.toString()</c> ("name: className"); the port looks each listed name up and prints the bound object's
/// type, reproducing that text.</item>
/// <item><c>Status status = (Status)ic.lookup("Status")</c>: the EJB interface is ported
/// (<see cref="Compiere.Interfaces.Status"/>) and the lookup with its runtime cast is kept, but the Java variable is never
/// read either, so the port discards the result (<c>_ =</c>). The JNDI name stays the literal <c>"Status"</c> Java uses
/// (not <see cref="Compiere.Interfaces.Status.JNDI_NAME"/>). The type is fully qualified because
/// <c>Compiere.Util.Status</c> also exists.</item>
/// <item><c>javax.naming.CommunicationException</c> → <see cref="CommunicationException"/>; <c>System.out/System.err
/// .println</c> and <c>printStackTrace</c> → <see cref="Console"/> writes; <c>System.exit(1)</c> →
/// <see cref="Environment.Exit(int)"/> (the JVM exit code is kept).</item>
/// <item><c>main</c> → <see cref="Main(string[])"/>, the port's harness convention (see <c>JdbcTest</c>/<c>TestConnection</c>);
/// the arguments are ignored in Java as well.</item>
/// </list>
/// </remarks>
public class TestEJB
{
    /// <summary>
    /// Runs the test: naming environment, bound names and the <c>Status</c> lookup (Java <c>TestEJB()</c>).
    /// </summary>
    /// <remarks>
    /// Java dereferences the context without a null check (<c>ic.getEnvironment()</c>), so a missing apps-server
    /// configuration is a <c>NullPointerException</c> there; the port keeps the same failure with <c>ic!</c>.
    /// </remarks>
    public TestEJB()
    {
        var cc = CConnection.Get(null);
        cc.SetAppsHost("dev1");
        var ic = cc.GetInitialContext(false)!;
        /**/
        try
        {
            Console.WriteLine(EnvironmentText(ic.GetEnvironment()));
            Console.WriteLine("----------------");
            foreach (var name in ic.List(""))
            {
                //	Java: ne.next().toString() of the NameClassPair = "name: className".
                var bound = ic.Lookup(name);
                Console.WriteLine(name + ": " + bound?.GetType().FullName);
            }
        }
        catch (Exception e)
        {
            Console.Error.WriteLine("..");
            Console.Error.WriteLine(e.ToString());
            Environment.Exit(1);
        }
        /**/

        //
        try
        {
            _ = (Compiere.Interfaces.Status?)ic.Lookup("Status");
            //
        }
        catch (CommunicationException ce)    //	not a "real" error
        {
            Console.Error.WriteLine("=ce=");
            Console.Error.WriteLine(ce.ToString());
        }
        catch (Exception e)
        {
            Console.Error.WriteLine("=e=");
            Console.Error.WriteLine(e.ToString());
        }
    }

    /// <summary>
    /// Runs the harness from the command line (Java <c>main</c>; the arguments are unused in Java as well).
    /// </summary>
    /// <param name="args">Command-line arguments (ignored).</param>
    public static void Main(string[] args)
    {
        _ = new TestEJB();
    }

    /// <summary>
    /// Renders the naming environment the way <c>java.util.Hashtable.toString()</c> does.
    /// </summary>
    /// <param name="environment">Naming environment (Java's <c>InitialContext.getEnvironment()</c>).</param>
    /// <returns>The <c>{key=value, key2=value2}</c> rendering.</returns>
    private static string EnvironmentText(Dictionary<string, string> environment)
        => "{" + string.Join(", ", environment.Select(entry => entry.Key + "=" + entry.Value)) + "}";
}
