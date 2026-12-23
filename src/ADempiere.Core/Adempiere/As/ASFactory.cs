namespace Adempiere.As;

/// <summary>
/// Detects and exposes the installed application server (JBoss / GlassFish), falling back to a null implementation.
/// Port of <c>org.adempiere.as.ASFactory</c>.
/// </summary>
/// <remarks>
/// Java probes the classpath for <c>org.adempiere.as.jboss.JBoss</c> / <c>...glassfish.GlassFish</c>; the port resolves
/// the same names with <see cref="Type.GetType(string)"/>. The fallback is a private implementation returning an empty
/// context environment and port 0, exactly like Java's anonymous class.
/// </remarks>
public class ASFactory
{
    /// <summary>The JBoss application server name.</summary>
    public const string JBOSS = "JBoss";

    /// <summary>The GlassFish application server name.</summary>
    public const string GLASS_FISH = "GlassFish";

    /// <summary>The supported application-server names.</summary>
    public static readonly string[] AS_Names = [JBOSS, GLASS_FISH];

    private static readonly string[] AS_Classes =
    [
        "Adempiere.As.Jboss.JBoss",
        "Adempiere.As.Glassfish.GlassFish"
    ];

    private static readonly IApplicationServer applicationServer = Detect();

    /// <summary>The detected application server.</summary>
    public static IApplicationServer GetApplicationServer() => applicationServer;

    private static IApplicationServer Detect()
    {
        foreach (var className in AS_Classes)
        {
            try
            {
                var type = global::Adempiere.Util.JavaClassNameMapper.Resolve(className);
                if (type is null)
                {
                    continue;
                }

                if (Activator.CreateInstance(type) is IApplicationServer server)
                {
                    return server;
                }
            }
            catch
            {
                // Java swallows Throwable here and tries the next candidate.
            }
        }

        return new NullApplicationServer();
    }

    /// <summary>Fallback used when no application server is installed (Java's anonymous implementation).</summary>
    private sealed class NullApplicationServer : IApplicationServer
    {
        public int GetDefaultNamingServicePort() => 0;

        public Dictionary<string, string> GetInitialContextEnvironment(string? appsHost, int appsPort,
            string? principal, string? credential) => [];
    }
}
