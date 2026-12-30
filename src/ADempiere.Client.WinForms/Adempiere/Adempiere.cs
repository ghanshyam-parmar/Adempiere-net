using System.Drawing;
using System.Globalization;
using System.Reflection;
using Compiere.Apps;
using Compiere.Db;
using Compiere.Db.Core;
using Compiere.Util;

namespace Adempiere;

/// <summary>
/// The client-layer application class: the port of <c>client/src/org/adempiere/Adempiere.java</c> (the class the desktop client actually
/// starts, a subclass of <c>org.compiere.Adempiere</c>).
/// </summary>
/// <remarks>
/// <para><b>Relationship to <see cref="Compiere.Adempiere"/>.</b> Java's client class extends the library class and only overrides what the
/// desktop needs: the product identity/images, the startup that installs the Swing report viewers and the connection target, and
/// <c>main</c>. C# static classes cannot inherit, so the port delegates every inherited member to <see cref="Compiere.Adempiere"/> and keeps
/// only the client-side additions here (see <see cref="Startup"/>, the image accessors and <see cref="Main"/>).</para>
/// <para><b>Images.</b> The library class returns the logo bytes (<see cref="Compiere.Adempiere.GetImage16"/> and friends); this class caches
/// them as <see cref="Image"/> instances, which is what the Swing class returned and what the WinForms clients use.</para>
/// <para><b>Documented deviations.</b> <c>ResourceBundle</c>-style class-path lookups become assembly manifest resources (handled in the
/// library class), and <c>Ini.findAdempiereHome</c> is the library class's own <c>GetAdempiereHome</c>.</para>
/// </remarks>
public static partial class Adempiere
{
    /// <summary>The name constant (Java <c>NAME</c>).</summary>
    public const string Name = "ADempiere\u00AE";

    /// <summary>The web URL (Java <c>URL</c>).</summary>
    public const string Url = "www.adempiere.io";

    /// <summary>The subtitle (Java <c>SUB_TITLE</c>).</summary>
    public const string SubTitle = "Smart Suite ERP,CRM and SCM";

    /// <summary>The "powered by" line (Java <c>ADEMPIERE_R</c>).</summary>
    public const string AdempiereR = "Powered by ADempiere ERP\u00AE";

    /// <summary>The copyright line (Java <c>COPYRIGHT</c>).</summary>
    public const string Copyright = "\u00A9 1999-2023 ADempiere\u00AE";

    /// <summary>The online manual (Java <c>ONLINE_HELP_URL</c>).</summary>
    private const string OnlineHelpUrl = "http://wiki.adempiere.net/Manual";

    /// <summary>The web-UI reset-password path (Java <c>RESTORE_PASSWORD_PATH</c>).</summary>
    public const string RestorePasswordPath = ":8888/webui";

    /// <summary>The default start class (Java <c>className = "org.compiere.apps.AMenu"</c>).</summary>
    public const string DefaultStartClass = "org.compiere.apps.AMenu";

    /// <summary>Logger of this class (Java <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(Adempiere));

    private static Image? s_image16;
    private static Image? s_image48x15;
    private static Image? s_image48x15Hr;
    private static Image? s_imageLogo;
    private static Image? s_imageIcon32;
    private static Image? s_imageIconLogo;

    /// <summary>Product name (Java <c>getName()</c>).</summary>
    /// <returns>the name.</returns>
    public static string GetName() => Compiere.Adempiere.GetName();

    /// <summary>Version summary (Java <c>getVersion()</c>).</summary>
    /// <returns>the version.</returns>
    public static string GetVersion() => Compiere.Adempiere.GetVersion();

    /// <summary>Version sum (Java <c>getSum()</c>).</summary>
    /// <returns>the sum.</returns>
    public static string GetSum() => Compiere.Adempiere.GetSum();

    /// <summary>Full summary (Java <c>getSummary()</c>).</summary>
    /// <returns>the summary.</returns>
    public static string GetSummary() => Compiere.Adempiere.GetSummary();

    /// <summary>Implementation version (Java <c>getImplementationVersion()</c>).</summary>
    /// <returns>the version from <c>version.properties</c>.</returns>
    public static string? GetImplementationVersion() => Compiere.Adempiere.GetImplementationVersion();

    /// <summary>Implementation vendor (Java <c>getImplementationVendor()</c>).</summary>
    /// <returns>the vendor from <c>version.properties</c>.</returns>
    public static string? GetImplementationVendor() => Compiere.Adempiere.GetImplementationVendor();

    /// <summary>Check sum (Java <c>getCheckSum()</c>).</summary>
    /// <returns>the checksum.</returns>
    public static int GetCheckSum() => Compiere.Adempiere.GetCheckSum();

    /// <summary>ASCII summary (Java <c>getSummaryAscii()</c>).</summary>
    /// <returns>the banner.</returns>
    public static string GetSummaryAscii() => Compiere.Adempiere.GetSummaryAscii();

    /// <summary>Java runtime info (Java <c>getJavaInfo()</c>).</summary>
    /// <returns>the .NET runtime description.</returns>
    public static string GetJavaInfo() => Compiere.Adempiere.GetJavaInfo();

    /// <summary>Operating system info (Java <c>getOSInfo()</c>).</summary>
    /// <returns>the OS description.</returns>
    public static string GetOSInfo() => Compiere.Adempiere.GetOSInfo();

    /// <summary>Product URL (Java <c>getURL()</c>).</summary>
    /// <returns>the URL.</returns>
    public static string GetURL() => Compiere.Adempiere.GetURL();

    /// <summary>Online help URL (Java <c>getOnlineHelpURL()</c>).</summary>
    /// <returns>the manual URL.</returns>
    public static string GetOnlineHelpURL() => Compiere.Adempiere.GetOnlineHelpURL();

    /// <summary>Subtitle (Java <c>getSubtitle()</c>).</summary>
    /// <returns>the subtitle.</returns>
    public static string GetSubtitle() => Compiere.Adempiere.GetSubtitle();

    /// <summary>Web server URL for a host (Java <c>getWebServer(hostName)</c>).</summary>
    /// <param name="hostName">the host.</param>
    /// <returns>the web URL.</returns>
    public static string GetWebServer(string? hostName) => Compiere.Adempiere.GetWebServer(hostName ?? string.Empty);

    /// <summary>ADempiere home directory (Java <c>getAdempiereHome()</c>).</summary>
    /// <returns>the home directory.</returns>
    public static string? GetAdempiereHome() => Compiere.Adempiere.GetAdempiereHome();

    /// <summary>Support e-mail (Java <c>getSupportEMail()</c>).</summary>
    /// <returns>the address.</returns>
    public static string? GetSupportEMail() => Compiere.Adempiere.GetSupportEMail();

    /// <summary>Sets the support e-mail (Java <c>setSupportEMail(String)</c>).</summary>
    /// <param name="email">the address.</param>
    public static void SetSupportEMail(string email) => Compiere.Adempiere.SetSupportEMail(email);

    /// <summary>14Ã—14 window icon (Java <c>getImage16()</c>).</summary>
    /// <returns>the image, or <see langword="null"/> when the resource is missing.</returns>
    public static Image? GetImage16() => s_image16 ??= ToImage(Compiere.Adempiere.GetImage16());

    /// <summary>Small logo (Java <c>getImageLogoSmall(boolean)</c>).</summary>
    /// <param name="hr">high resolution.</param>
    /// <returns>the image.</returns>
    public static Image? GetImageLogoSmall(bool hr)
    {
        if (hr)
        {
            return s_image48x15Hr ??= ToImage(Compiere.Adempiere.GetImageLogoSmall(true));
        }

        return s_image48x15 ??= ToImage(Compiere.Adempiere.GetImageLogoSmall(false));
    }

    /// <summary>Logo (Java <c>getImageLogo()</c>).</summary>
    /// <returns>the image.</returns>
    public static Image? GetImageLogo() => s_imageLogo ??= ToImage(Compiere.Adempiere.GetImageLogo());

    /// <summary>32Ã—32 icon (Java <c>getImageIcon32()</c>).</summary>
    /// <returns>the image.</returns>
    public static Image? GetImageIcon32() => s_imageIcon32 ??= ToImage(Compiere.Adempiere.GetImageIcon32());

    /// <summary>Logo icon (Java <c>getImageIconLogo()</c>).</summary>
    /// <returns>the image.</returns>
    public static Image? GetImageIconLogo() => s_imageIconLogo ??= ToImage(Compiere.Adempiere.GetImageIconLogo());

    /// <summary>
    /// Client startup (Java <c>startup(boolean)</c> in the client class): the library startup plus the Swing report viewers the desktop
    /// registers, and the connection target. Returns <see langword="false"/> for a client because the caller must then run
    /// <see cref="StartupEnvironment"/> â€” exactly Java's contract.
    /// </summary>
    /// <param name="isClient">whether this is the desktop client.</param>
    /// <returns>the library startup result.</returns>
    public static bool Startup(bool isClient)
    {
        //	Java: ReportCtl.setReportViewerProvider(new SwingViewerProvider()); ReportStarter.setReportViewerProvider(new
        //	SwingJRViewerProvider()). The ReportCtl half is ported; the JasperReports half has no ported registry â€” the Jasper process itself is
        //	a documented gap (see Compiere.Jr.Report.JRViewerProvider), so the provider is created but nothing consumes it, exactly like the
        //	library class documents.
        Compiere.Adempiere.Boot = new Compiere.Adempiere.ClientBoot
        {
            InitClientUi = () => Compiere.Print.ReportCtl.SetReportViewerProvider(new Compiere.Print.SwingViewerProvider()),
            EnsureConnection = EnsureConnection,
            InstallConnection = InstallConnection,
            StartSplash = () => Splash.GetSplash(),
            UpdateMail = Compiere.Util.DB.UpdateMail,
            //	Client/server transport: the gRPC proxy lives in this client layer, not in the Core library.
            GetServer = () => Compiere.Servers.Remote.ServerGrpcProxy.FromConfiguredEndpoint(),
            GetServerStatus = () => Compiere.Servers.Remote.StatusGrpcProxy.FromConfiguredEndpoint(),
            IsAppsServerOK = () =>
            {
                var remote = Compiere.Servers.Remote.ServerGrpcProxy.FromConfiguredEndpoint();
                if (remote is null)
                {
                    return false;
                }

                try
                {
                    _ = remote.GetStatus();
                    return true;
                }
                catch (Exception)
                {
                    return false;
                }
                finally
                {
                    remote.Dispose();
                }
            },
        };

        return Compiere.Adempiere.Startup(isClient);
    }

    /// <summary>
    /// Installs the database target from the <c>Connection</c> property (Java: <c>DB.setDBTarget(CConnection.get(getCodeBaseHost()))</c>
    /// inside <c>startup(true)</c>). The ported <see cref="DB"/> resolves its target from an
    /// <see cref="IConnectionProvider"/>, which this installs.
    /// </summary>
    private static void InstallConnection()
    {
        //	Client/server: when the server address is configured, every statement is relayed over gRPC instead of a local driver.
        //	Port-only: Java's JDBC proxy layer, substituted by the gRPC SQL relay (see Servers/Remote/RemoteSqlProvider.cs).
        //	Port-only: ADEMPIERE_GRPC_URL selects the gRPC SQL relay (every statement executes on the server).
        var relayUrl = Environment.GetEnvironmentVariable(Compiere.Servers.Remote.GrpcServerEndpoint.UrlVariable);
        if (!string.IsNullOrWhiteSpace(relayUrl))
        {
            DB.SetConnectionProvider(new Compiere.Servers.Remote.RemoteConnectionProvider(relayUrl!));
            Log.Log(LogLevel.Info, "startup: connection target gRPC " + relayUrl + " (remote SQL)");
            return;
        }

        //	Java client/server model: an application server named in the connection profile (AppsHost/AppsPort) supplies the database settings
        //	(its Status bean), and the client then connects to that database directly - the port does the same over gRPC.
        if (Compiere.Servers.Remote.GrpcServerEndpoint.Resolve() is not null)
        {
            var appsOk = CConnection.Get().IsAppsServerOK(true);
            Log.Log(LogLevel.Info, "startup: application server " + CConnection.Get().GetAppsHost() + ":" + CConnection.Get().GetAppsPort()
                                   + " ok=" + appsOk + " -> database " + CConnection.Get().GetDbHost() + ":" + CConnection.Get().GetDbPort());
        }

        var connection = CConnection.Get();
        if (!string.Equals(connection.GetType(), "PostgreSQL", StringComparison.OrdinalIgnoreCase))
        {
            Log.Log(LogLevel.Warning, "startup: connection type '" + connection.GetType() + "' is not supported");
            return;
        }

        var builder = new Npgsql.NpgsqlConnectionStringBuilder
        {
            Host = connection.GetDbHost(),
            Port = connection.GetDbPort(),
            Database = connection.GetDbName(),
            Username = connection.GetDbUid(),
            Password = connection.GetDbPwd(),
        };
        DB.SetConnectionProvider(new ConnectionProvider(Npgsql.NpgsqlFactory.Instance, builder.ConnectionString,
            DbProviderKind.PostgreSql));
        Log.Fine("startup: connection target " + connection.GetDbHost() + ":" + connection.GetDbPort()
                 + "/" + connection.GetDbName());
    }

    /// <summary>
    /// Java <c>validateConnectionDialog()</c>'s interactive branch: when the properties carry no <c>Connection</c>, the ported
    /// <see cref="CConnectionDialog"/> asks for one and saves it. An unattended run cannot answer a modal dialog, so it skips it and lets
    /// startup fail the way Java fails without a database.
    /// </summary>
    /// <returns>whether a connection was entered and saved.</returns>
    private static bool EnsureConnection()
    {
        if (AEnv.Unattended)
        {
            Log.Log(LogLevel.Warning, "startup: no database connection configured (unattended â€” connection dialog skipped)");
            return false;
        }

        var dialog = new CConnectionDialog(new CConnection(""));
        var connection = dialog.GetConnection();
        if (connection is null)
        {
            return false;
        }

        if (!connection.IsDatabaseOK() && !dialog.IsCancel())
        {
            _ = connection.TestDatabase(true);
        }

        //	Java: set also in ALogin and Ctrl; Ini.setProperty(Ini.P_CONNECTION, cc.toStringLong()); Ini.saveProperties(Ini.isClient()).
        Ini.SetProperty(Ini.P_CONNECTION, connection.ToStringLong());
        Ini.SaveProperties(Ini.IsClient());
        return true;
    }

    /// <summary>Environment startup (Java <c>startupEnvironment(boolean)</c>).</summary>
    /// <param name="isClient">whether this is the desktop client.</param>
    /// <returns>whether the environment is ready.</returns>
    public static bool StartupEnvironment(bool isClient) => Compiere.Adempiere.StartupEnvironment(isClient);

    /// <summary>Enables unit-test mode (Java <c>enableUnitTestMode()</c>).</summary>
    public static void EnableUnitTestMode() => Compiere.Adempiere.EnableUnitTestMode();

    /// <summary>Whether unit-test mode is on (Java <c>isUnitTestMode()</c>).</summary>
    /// <returns>the unit-test flag.</returns>
    public static bool IsUnitTestMode() => Compiere.Adempiere.IsUnitTestMode();

    /// <summary>Code-base host (Java <c>getCodeBaseHost()</c>).</summary>
    /// <returns>the host, or <see langword="null"/> for a local installation.</returns>
    public static string? GetCodeBaseHost() => Compiere.Adempiere.GetCodeBaseHost();

    /// <summary>
    /// Starts the desktop client (Java <c>main(String[] args)</c> in <c>client/src/org/adempiere/Adempiere.java</c>): the splash, the
    /// startup, then the start class named by the first argument that is not <c>-debug</c> (default <see cref="DefaultStartClass"/>).
    /// This is the assembly's entry point; the port-only host boot, the file log sink and the diagnostic switches are in the partial
    /// files (<c>Adempiere.Diagnostics.cs</c>).
    /// </summary>
    /// <param name="args">the command line.</param>
    /// <returns>the process exit code.</returns>
    [STAThread]
    public static int Main(string[] args)
    {
		ApplicationConfiguration.Initialize();
        //	Port-only boot: the application folder (ADEMPIERE_HOME), properties provisioning, WinForms runtime, crash handlers, and the
        //	unattended flags for the diagnostics switches.
        var selfTest = BootHost(args);

        //	IKVM Swing UI: the original Java forms, controls and buttons run on the IKVM.NET JVM for .NET
        //	(Adempiere\JavaSwingUi.cs). It is the client's default UI; --winforms keeps the native WinForms port and
        //	the diagnostic switches (--selftest, --ui-smoke, --printers, ...) keep running on the WinForms path.
        if (!selfTest && JavaSwingUi.IsRequested(args))
        {
            return JavaSwingUi.Run(args);
        }

        //	Java's startup installs the saved look-and-feel before the first window; the port has to do the same, because
        //	WinForms controls read the theme defaults when they are created (AMenu's static initialiser does this too, but by
        //	then the login and splash windows already exist and keep the unthemed fonts).
        global::Adempiere.Plaf.AdempierePLAF.SetPLAF();

        //	Java Adempiere.main (Adempiere.java:649-650): Splash.getSplash(); startup(true);
        _ = Splash.GetSplash();
        _ = Startup(true);		//	error exit and initUI

        //	Port-only: CLogger file sink (Java's startup installs it only when Ini.P_TRACEFILE is "Y"; the shipped properties say "N").
        InstallLogFile();

        //	Java: Class.forName(className).getDeclaredConstructor().newInstance() â€” the diagnostics switches and the start class.
        return RunClient(selfTest, args);
    }

    /// <summary>Converts the library's cached logo bytes into an image (Java returned the <c>Toolkit</c> image directly).</summary>
    /// <param name="bytes">the PNG bytes, or <see langword="null"/>.</param>
    /// <returns>the image, or <see langword="null"/>.</returns>
    private static Image? ToImage(byte[]? bytes)
    {
        if (bytes is null || bytes.Length == 0)
        {
            return null;
        }

        try
        {
            using var stream = new MemoryStream(bytes);
            //	Copy into a new bitmap so the image outlives the stream (Image.FromStream keeps the stream alive).
            using var loaded = Image.FromStream(stream);
            return new Bitmap(loaded);
        }
        catch (ArgumentException)
        {
            return null;
        }
    }
}
