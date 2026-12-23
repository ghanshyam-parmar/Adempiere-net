using System.Globalization;
using System.Net;

namespace Compiere.Install;

/// <summary>
/// ASP.NET Core (Kestrel, self-hosted) application configuration.
/// Port-only replacement for the five J2EE application-server checks <c>org.compiere.install.ConfigTomcat</c>,
/// <c>org.compiere.install.ConfigJetty</c>, <c>org.compiere.install.ConfigWildfly</c>,
/// <c>org.compiere.install.ConfigJBoss</c> and <c>org.compiere.install.ConfigGlassfish</c>.
/// </summary>
/// <remarks>
/// <para>
/// This build has no Java/J2EE application server: the server side is a self-hosted ASP.NET Core application on Kestrel, so
/// the wizard validates one ASP.NET application folder and its HTTP/HTTPS endpoints instead of five container layouts. The
/// Java classes differed only in the container directory and the default ports while sharing the same body (resolve the host,
/// require the server/deployment directories, then probe the ports); that body is kept here, with the J2EE-specific parts
/// removed: there is no JNP port and no deployment directory - a published ASP.NET application needs no WAR/EAR deployment.
/// </para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>Tomcat/Jetty/WildFly/JBoss/GlassFish server + deploy directories</c> → the single ASP.NET application folder
/// (<c>ADEMPIERE_APPS_PATH</c>, read with <see cref="ConfigurationData.GetAppsServerDir"/>). In place of
/// <c>ConfigTomcat.getDeployDir()</c> the port asks whether the application was published: at least one
/// <c>*.runtimeconfig.json</c> or assembly (<c>*.dll</c>) in the folder. A folder without a published application only warns -
/// the ASP.NET app may not have been built yet, exactly the state the Java deployment directory could be in before Ant ran.</item>
/// <item><c>java.net.InetAddress.getByName(server)</c> → <see cref="Dns.GetHostEntry(string)"/>; the resolved
/// <see cref="IPHostEntry"/> carries the name Java reads with <c>InetAddress.getHostName()</c>.
/// <c>String.toLowerCase().indexOf("localhost")</c> → <see cref="string.ToLowerInvariant"/> +
/// <see cref="string.Contains(string, StringComparison)"/>; <c>String.valueOf(int)</c> →
/// <see cref="int.ToString(IFormatProvider)"/> with <see cref="CultureInfo.InvariantCulture"/>.</item>
/// <item><c>getPanel().okServerDir / okWebPort / okSSLPort</c> → the panel's Kestrel rows <c>okAppsDir</c> /
/// <c>okHttpPort</c> / <c>okHttpsPort</c>; <c>okAppsServer</c> keeps its name. The bundle keys stay Java-compatible:
/// "ErrorAppsServer" for the host, "ErrorAppsDir" for the application folder (the new key that replaces "ErrorServerDir"),
/// and "ErrorWebPort" for both endpoints - exactly what the Java Tomcat/Jetty/WildFly tests pass for the web and SSL ports
/// (the new "SslPort"/"SslPortInfo" keys are the HTTPS field's label/tooltip; the base bundle has no separate
/// "ErrorSslPort" entry).</item>
/// <item><c>p_data.getAppsServerJNPPort()</c>/<c>getAppsServerWebPort()</c>/<c>getAppsServerSSLPort()</c> →
/// <see cref="ConfigurationData.GetAppsServerHttpPort"/> / <see cref="ConfigurationData.GetAppsServerHttpsPort"/>; the J2EE
/// JNP port has no counterpart and its property is no longer written.</item>
/// <item>The client-side probes behind <c>p_data.TestPort("http"|"https", host, port, "/")</c> and
/// <c>p_data.TestServerPort(port)</c> are unchanged ports (an HTTP GET through <see cref="System.Net.Http.HttpClient"/> and a
/// <see cref="System.Net.Sockets.TcpListener"/> bind): "port in use" means the same for Kestrel as it did for Tomcat - Kestrel
/// has to bind the HTTP/HTTPS endpoint itself, so the probe requires the port to be free.</item>
/// <item><c>p_data.initAppsServer()</c> already fills the Kestrel defaults (application type <c>aspnet</c>, host, application
/// folder, HTTP 8080, HTTPS 8443 and <c>ASPNETCORE_URLS</c>), so <see cref="Init"/> only delegates to it; Java's
/// <c>setAppsServerDir</c>/<c>setAppsServerDeployDir</c>/<c>setAppsServerJNPPort</c> defaults disappear with the containers.</item>
/// </list>
/// </remarks>
public class ConfigAspNet : Config
{
    /// <summary>
    /// Creates the ASP.NET application configuration (Java <c>ConfigTomcat(ConfigurationData)</c> shape).
    /// </summary>
    /// <param name="data">the configuration.</param>
    public ConfigAspNet(ConfigurationData data)
        : base(data)
    {
    }

    /// <summary>
    /// Sets the ASP.NET/Kestrel defaults (Java <c>ConfigTomcat.init</c>, now filled by the data class because the container
    /// directory, the JNP port and the deployment directory no longer exist).
    /// </summary>
    public override void Init()
    {
        p_data.InitAppsServer();
    }

    /// <summary>Tests the ASP.NET application settings (Java <c>ConfigTomcat.test</c>).</summary>
    /// <returns><see langword="null"/> when everything passed, otherwise the error message.</returns>
    public override string? Test()
    {
        ConfigurationPanel? panel = GetPanel();

        //	AppsServer
        string? server = p_data.GetAppsServer();
        var pass = server is not null && server.Length > 0
            && !server.ToLowerInvariant().Contains("localhost", StringComparison.Ordinal)
            && !server.Equals("127.0.0.1");
        IPHostEntry? appsServer = null;
        var error = "Not correct: AppsServer = " + server;
        try
        {
            if (pass)
            {
                //	Java's InetAddress.getByName() returns an IP literal unchanged (the template uses 0.0.0.0);
                //	Dns.GetHostEntry rejects unspecified addresses, so the literal case is reproduced here.
                if (System.Net.IPAddress.TryParse(server, out var literal))
                {
                    appsServer = new IPHostEntry { HostName = literal.ToString(), AddressList = [literal] };
                }
                else
                {
                    appsServer = Dns.GetHostEntry(server!);
                }
            }
        }
        catch (Exception e)
        {
            error += " - " + e.Message;
            pass = false;
        }

        if (panel is not null)
        {
            SignalOK(panel.okAppsServer, "ErrorAppsServer", pass, true, error);
        }

        if (!pass)
        {
            return error;
        }

        log.Info("OK: AppsServer = " + appsServer);
        SetProperty(ConfigurationData.ADEMPIERE_APPS_SERVER, appsServer!.HostName);
        SetProperty(ConfigurationData.ADEMPIERE_APPS_TYPE, p_data.GetAppsServerType()!);

        //	Apps Dir (the ASP.NET application folder - Java's server path)
        var appsDir = p_data.GetAppsServerDir();
        var appsDirExists = appsDir is not null && Directory.Exists(appsDir);
        var published = appsDirExists && HasPublishedApplication(appsDir!);
        pass = appsDirExists && published;
        error = appsDirExists
            ? "Not published yet: " + appsDir
            : "Not found: " + appsDir;
        if (panel is not null)
        {
            //	A missing folder is critical; an empty one only warns (the ASP.NET app may not be published yet).
            SignalOK(panel.okAppsDir, "ErrorAppsDir", pass, !appsDirExists, error);
        }

        if (!appsDirExists)
        {
            return error;
        }

        if (!published)
        {
            log.Warning(error);
        }

        SetProperty(ConfigurationData.ADEMPIERE_APPS_PATH, appsDir!);
        log.Info("OK: AppsDir = " + appsDir);

        //	HTTP Port (Java's web port; Kestrel binds it directly, so it must be free)
        var httpPort = p_data.GetAppsServerHttpPort();
        pass = !p_data.TestPort("http", appsServer!.HostName, httpPort, "/")
               && p_data.TestServerPort(httpPort);
        error = "Not correct: HTTP Port = " + httpPort;
        if (panel is not null)
        {
            SignalOK(panel.okHttpPort, "ErrorWebPort", pass, true, error);
        }

        if (!pass)
        {
            return error;
        }

        log.Info("OK: HTTP Port = " + httpPort);
        SetProperty(ConfigurationData.ADEMPIERE_HTTP_PORT, httpPort.ToString(CultureInfo.InvariantCulture));

        //	HTTPS Port (Java's SSL port; the 4444/443 defaults of the J2EE containers become Kestrel's 8443)
        var httpsPort = p_data.GetAppsServerHttpsPort();
        pass = !p_data.TestPort("https", appsServer!.HostName, httpsPort, "/")
               && p_data.TestServerPort(httpsPort);
        error = "Not correct: HTTPS Port = " + httpsPort;
        if (panel is not null)
        {
            //	Java's Tomcat/Jetty/WildFly tests signalled the SSL port with "ErrorWebPort" as well - kept (no ErrorSslPort key).
            SignalOK(panel.okHttpsPort, "ErrorWebPort", pass, true, error);
        }

        if (!pass)
        {
            return error;
        }

        log.Info("OK: HTTPS Port = " + httpsPort);
        SetProperty(ConfigurationData.ADEMPIERE_HTTPS_PORT, httpsPort.ToString(CultureInfo.InvariantCulture));
        //
        return null;
    }

    /// <summary>
    /// Reports whether the ASP.NET application has been published into <paramref name="appsDir"/>: a published
    /// <c>dotnet</c> application has a <c>*.runtimeconfig.json</c> next to its assemblies (the component list that the J2EE
    /// containers' deployment directory used to prove before Ant copied the WAR/EAR).
    /// </summary>
    /// <param name="appsDir">the ASP.NET application folder.</param>
    /// <returns><see langword="true"/> when at least one <c>*.runtimeconfig.json</c> or <c>*.dll</c> was found.</returns>
    private static bool HasPublishedApplication(string appsDir)
    {
        try
        {
            return Directory.EnumerateFiles(appsDir, "*.runtimeconfig.json", SearchOption.TopDirectoryOnly).Any()
                   || Directory.EnumerateFiles(appsDir, "*.dll", SearchOption.TopDirectoryOnly).Any();
        }
        catch (Exception)
        {
            //	An unreadable folder cannot prove that the application was published (reported as a warning by Test).
            return false;
        }
    }
}
