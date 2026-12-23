using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Db.Core;
using Compiere.Model;
using Compiere.Util;

namespace Compiere;

/// <summary>
/// Application control class: product identity, version reporting, images, the ADempiere home directory and the client/
/// server boot sequence. Port of <c>org.adempiere.Adempiere</c>.
/// </summary>
/// <remarks>
/// <para><b>Namespace note.</b> The Java class lives in package <c>org.adempiere</c> (mapped to <c>Adempiere.*</c> by the
/// port's namespace rule), but the port started out as <c>Compiere.Adempiere</c> because the server-side classes that need
/// it (<c>Msg</c>, <c>AbstractExcelExporter</c>, <c>PackIn</c>) already referenced it there, and a type named
/// <c>Adempiere.Adempiere</c> would be shadowed by the <c>Adempiere</c> namespace itself inside <c>Compiere.*</c> files.
/// The name is therefore kept; this is the only intentional deviation of the class identity.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>java.awt.Image</c>/<c>javax.swing.ImageIcon</c> (the product images) â†’ <c>byte[]?</c>: <c>System.Drawing</c> is a
/// Windows desktop assembly and this class lives in the platform-neutral Core assembly, so the images are returned as the
/// raw resource bytes (the client converts them with <see cref="System.Drawing.Image.FromStream(System.IO.Stream)"/>, as
/// <c>AIcon</c>/<c>EnvImages</c> already do). The images are read from <c>images/AD16.png</c>, <c>images/AD32.png</c>,
/// <c>images/AD10030.png</c>, <c>images/Adempiere.png</c> and <c>images/AdempiereHR.png</c> below the application directory
/// or ADempiere home. The port ships no image resources, so â€” exactly like Java's <c>getResource() == null</c> branch â€” these
/// return <see langword="null"/> when the file is absent.</item>
/// <item><c>javax.jnlp.BasicService</c>/<c>ServiceManager</c> (Java Web Start) have no .NET counterpart: <see cref="GetCodeBase"/>
/// always returns <see langword="null"/>, which is precisely Java's <c>UnavailableServiceException</c> branch, so
/// <see cref="IsWebStartClient"/> is <see langword="false"/> and <see cref="GetCodeBaseHost"/> is <see langword="null"/>.</item>
/// <item><c>System.getProperty("java.vm.name"/"java.vm.version")</c> â†’ <see cref="RuntimeInformation.FrameworkDescription"/>;
/// <c>os.name"/"os.version"/"sun.os.patch.level"</c> â†’ <see cref="RuntimeInformation.OSDescription"/> and
/// <see cref="Environment.OSVersion"/> (the port has no separate patch-level property).</item>
/// <item><c>Class.getPackage()</c> (Implementation-Vendor/Version read from the JAR manifest) â†’ the assembly's
/// <see cref="AssemblyInformationalVersionAttribute"/>/<see cref="AssemblyCompanyAttribute"/>, with the same
/// "Supported by ADempiere community"/"ADempiere" fallback.</item>
/// <item><c>Adempiere.class.getClassLoader().getResourceAsStream("org/adempiere/version.properties")</c> â†’ the first embedded
/// resource whose name ends in <c>version.properties</c>; when the port ships none the Java defaults in
/// <see cref="MAIN_VERSION"/>/<see cref="DATE_VERSION"/>/<see cref="DB_VERSION"/> stay in place, exactly as in Java.</item>
/// <item><c>getSum().hashCode()</c> uses Java's specified <c>String.hashCode</c> algorithm, not the .NET instance hash (which
/// is randomized per process), so <see cref="GetCheckSum"/> is stable and equal to the Java value.</item>
/// <item><c>Login.isJavaOK(isClient)</c> is not ported (it inspects <c>java.version</c>); the port checks that it runs on a
/// supported .NET runtime instead â€” see <see cref="CheckRuntime"/>.</item>
/// <item><c>System.exit(1)</c> â†’ <see cref="Environment.Exit(int)"/>.</item>
/// <item><c>Ini.loadProperties(false)</c> searches the ADempiere home in Java; the ported
/// <see cref="Ini.LoadProperties(string?)"/> takes an explicit file, so <see cref="Startup"/> resolves
/// <c>Adempiere.properties</c> from the ADempiere home and then from the application directory.</item>
/// <item><c>CLogMgt.addHandler(CLogFile.get(...))</c> â†’ the ported logging layer has a single output hook,
/// <see cref="CLogMgt.Sink"/>; the log file is installed into it (level, message, exception appended to the file).</item>
/// <item><c>CLogMgt.isLevelAll()</c> â†’ <c>CLogMgt.GetLevel() == LogLevel.All</c> (the ported <see cref="LogLevel"/> carries the
/// same values).</item>
/// <item><c>DB.setDBTarget(CConnection.get(...))</c> has no counterpart: the ported <see cref="DB"/> resolves its target from the
/// <c>IConnectionProvider</c> that the host installs (the WinForms client does it in <c>Adempiere.Startup</c>). The step is therefore
/// delegated to <see cref="ClientBoot.InstallConnection"/>, which the client layer sets.</item>
/// <item><c>DB.updateMail()</c> is ported as <see cref="DB.UpdateMail"/> (reads <c>AdempiereEnv.properties</c> and updates the System client and
/// user mail settings); the call is kept behind <see cref="ClientBoot.UpdateMail"/>, which the clients install. Java skips it for the client.</item>
/// <item><c>ReportCtl.setReportViewerProvider(new SwingViewerProvider())</c> and
/// <c>ReportStarter.setReportViewerProvider(new SwingJRViewerProvider())</c> are Swing viewer factories; the ported print layer
/// has a single viewer contract, installed through <see cref="ClientBoot.InitClientUi"/>.</item>
/// <item><c>validateConnectionDialog()</c> shows the Swing connection dialog; the ported <c>CConnectionDialog</c> lives in the
/// WinForms client layer, so the interactive branch is delegated to <see cref="ClientBoot.EnsureConnection"/>. Without a hook
/// the Core-only branch still runs (the <c>Connection</c> property is taken from the ADempiere properties, else from the
/// <c>ADEMPIERE_CONNECTION</c> system property through <see cref="SecureEngine.Decrypt"/>).</item>
/// <item><c>Class.forName("org.compiere.wf.DocWorkflowManager")</c>/<c>Class.forName("org.compiere.print.ArchiveEngine")</c>
/// (forcing the static initialisers) â†’ <see cref="Type.GetType(string)"/> + <see cref="RuntimeHelpers.RunClassConstructor"/>-style
/// initialisation via <c>ForceStaticInit</c>, with the same "Not started" warning when the type is missing.</item>
/// <item><c>Splash.getSplash()</c> and <c>Class.forName(className).newInstance()</c> in <see cref="Main"/> are client-layer
/// operations (a splash window and the Swing start class); they are delegated to <see cref="ClientBoot.StartSplash"/> and
/// <see cref="ClientBoot.StartClass"/>. The port's process entry point is the client class <c>Adempiere.Main</c>
/// (<c>client/src/org/adempiere/Adempiere.java</c>); <see cref="Main"/> in this library class reproduces Java's method for
/// fidelity and is not the application entry point.</item>
/// </list>
/// </remarks>
public static class Adempiere
{
    /// <summary>Source-code control id (Java <c>ID</c>).</summary>
    public const string ID = "$Id: Adempiere.java,v 1.8 2006/08/11 02:58:14 jjanke Exp $";

    /// <summary>
    /// Main version string (Java <c>MAIN_VERSION</c>). Conventions for naming the second number: even for stable, odd for
    /// unstable; releases carry a suffix â€” (a) alpha, (b) beta, (t) trunk, (s) stable, (LTS) long-term support.
    /// </summary>
    public static string MAIN_VERSION = "Release 3.9.4";

    /// <summary>Detail version as date, used for client/server comparison (Java <c>DATE_VERSION</c>).</summary>
    public static string DATE_VERSION = "2023-01-24";

    /// <summary>Database version as date, compared with <c>AD_System</c> (Java <c>DB_VERSION</c>).</summary>
    public static string DB_VERSION = "2023-01-24";

    /// <summary>Product name (Java <c>NAME</c>).</summary>
    public const string Name = "ADempiere\u00AE";

    /// <summary>URL of the product (Java <c>URL</c>).</summary>
    public const string URL = "www.adempiere.io";

    /// <summary>16*16 product image (Java <c>s_File16x16</c>).</summary>
    private const string File16x16 = "images/AD16.png";

    /// <summary>32*32 product image (Java <c>s_file32x32</c>).</summary>
    private const string File32x32 = "images/AD32.png";

    /// <summary>100*30 product image (Java <c>s_file100x30</c>).</summary>
    private const string File100x30 = "images/AD10030.png";

    /// <summary>48*15 product image (Java <c>s_file48x15</c>).</summary>
    private const string File48x15 = "images/Adempiere.png";

    /// <summary>48*15 high-resolution product image (Java <c>s_file48x15HR</c>).</summary>
    private const string File48x15Hr = "images/AdempiereHR.png";

    /// <summary>Support e-mail address (Java <c>s_supportEmail</c>).</summary>
    private static string s_supportEmail = string.Empty;

    /// <summary>Subtitle (Java <c>SUB_TITLE</c>).</summary>
    public const string SUB_TITLE = "Smart Suite ERP,CRM and SCM";

    /// <summary>"Powered by" line (Java <c>ADEMPIERE_R</c>).</summary>
    public const string ADEMPIERE_R = "Powered by ADempiere ERP\u00AE";

    /// <summary>Copyright notice (Java <c>COPYRIGHT</c>).</summary>
    public const string COPYRIGHT = "\u00A9 1999-2023 ADempiere\u00AE";

    /// <summary>Implementation version (Java <c>s_ImplementationVersion</c>).</summary>
    private static string? s_implementationVersion;

    /// <summary>Implementation vendor (Java <c>s_ImplementationVendor</c>).</summary>
    private static string? s_implementationVendor;

    /// <summary>16*16 product image bytes (Java <c>s_image16</c>).</summary>
    private static byte[]? s_image16;

    /// <summary>48*15/28*15 logo bytes (Java <c>s_image48x15</c>).</summary>
    private static byte[]? s_image48x15;

    /// <summary>100*30 logo bytes (Java <c>s_imageLogo</c>).</summary>
    private static byte[]? s_imageLogo;

    /// <summary>32*32 icon bytes (Java <c>s_imageIcon32</c>).</summary>
    private static byte[]? s_imageIcon32;

    /// <summary>100*30 icon bytes (Java <c>s_imageIconLogo</c>).</summary>
    private static byte[]? s_imageIconLogo;

    /// <summary>Online manual URL (Java <c>ONLINE_HELP_URL</c>).</summary>
    public const string ONLINE_HELP_URL = "http://wiki.adempiere.net/Manual";

    /// <summary>Path of the web UI used to reset a password (Java <c>RESTORE_PASSWORD_PATH</c>).</summary>
    private const string RESTORE_PASSWORD_PATH = ":8888/webui";

    /// <summary>Property file name Java resolves through <c>Ini.findAdempiereHome()</c>.</summary>
    private const string PropertiesFileName = "Adempiere.properties";

    /// <summary>Guards the one-time initialisation (Java's <c>startup</c> is <c>synchronized</c>).</summary>
    private static readonly object s_lock = new();

    /// <summary>Logging (Java <c>log</c>); non-null once <see cref="Startup"/> ran.</summary>
    private static CLogger? log;

    /// <summary>Whether the port runs database-decoupled (Java <c>unitTestMode</c>).</summary>
    private static bool s_unitTestMode;

    /// <summary>
    /// Client-layer hooks for the members Java implements with Swing classes that live in the WinForms client assembly.
    /// </summary>
    /// <remarks>
    /// The Java class mixes platform-neutral boot code with Swing calls (<c>Splash</c>, <c>CConnectionDialog</c>,
    /// <c>ReportCtl</c>/<c>ReportStarter</c> viewer providers). The port keeps the boot sequence here and lets the client layer
    /// supply those few operations, so <see cref="Compiere.Adempiere.Startup"/> stays a faithful transcription instead of
    /// silently dropping the steps. Each hook documents the Java call it replaces.
    /// </remarks>
    public sealed class ClientBoot
    {
        /// <summary>Java: <c>Splash.getSplash()</c>.</summary>
        public Action? StartSplash { get; init; }

        /// <summary>
        /// Java, inside <c>startup(isClient)</c>: <c>ReportCtl.setReportViewerProvider(new SwingViewerProvider())</c>,
        /// <c>ReportStarter.setReportViewerProvider(new SwingJRViewerProvider())</c> and, for
        /// <c>CLogMgt.isLevelAll()</c>, the dump of <c>System.getProperties()</c>.
        /// </summary>
        public Action? InitClientUi { get; init; }

        /// <summary>Java: <c>validateConnectionDialog()</c> â€” the interactive connection dialog.</summary>
        public Func<bool>? EnsureConnection { get; init; }

        /// <summary>Java: <c>DB.setDBTarget(CConnection.get(getCodeBaseHost()))</c> â€” installs the database target.</summary>
        public Action? InstallConnection { get; init; }

        /// <summary>Java: <c>DB.updateMail()</c> (server-side mail queue).</summary>
        public Action? UpdateMail { get; init; }

        /// <summary>Java: <c>Class.forName(className).getDeclaredConstructor().newInstance()</c> in <see cref="Main"/>.</summary>
        public Action<string>? StartClass { get; init; }

        /// <summary>
        /// Java: <c>CConnection.getServer()</c> resolving the remote <c>Server</c> (EJB/JNDI). The client layer supplies the transport
        /// (the gRPC proxy in this port), so the Core library carries no client transport dependency.
        /// </summary>
        public Func<Compiere.Interfaces.Server?>? GetServer { get; init; }

        /// <summary>
        /// Java: <c>CConnection.isAppsServerOK(boolean)</c>/<c>testAppsServer()</c> asking the remote server; supplied by the client layer for
        /// the same reason as <see cref="GetServer"/>.
        /// </summary>
        public Func<bool>? IsAppsServerOK { get; init; }

        /// <summary>
        /// Java: the <c>Status</c> EJB looked up next to <c>Server</c> in <c>CConnection.queryAppsServerInfo()</c>; the client layer supplies the
        /// transport (the gRPC status proxy in this port). <see langword="null"/> when no application server is configured.
        /// </summary>
        public Func<Compiere.Interfaces.Status?>? GetServerStatus { get; init; }
    }

    /// <summary>The client-layer hooks, once the client has installed them (Java has no equivalent field).</summary>
    public static ClientBoot? Boot { get; set; }

    /// <summary>
    /// Reads <c>version.properties</c> when the port embeds one (Java <c>static {}</c> initialiser).
    /// </summary>
    static Adempiere()
    {
        var stream = OpenVersionProperties();
        if (stream is null)
        {
            return;
        }

        using (stream)
        {
            var properties = ReadProperties(stream);
            if (properties.TryGetValue("MAIN_VERSION", out var mainVersion))
            {
                MAIN_VERSION = mainVersion;
            }

            if (properties.TryGetValue("DATE_VERSION", out var dateVersion))
            {
                DATE_VERSION = dateVersion;
            }

            if (properties.TryGetValue("DB_VERSION", out var dbVersion))
            {
                DB_VERSION = dbVersion;
            }

            if (properties.TryGetValue("IMPLEMENTATION_VERSION", out var implementationVersion))
            {
                s_implementationVersion = implementationVersion;
            }

            if (properties.TryGetValue("IMPLEMENTATION_VENDOR", out var implementationVendor))
            {
                s_implementationVendor = implementationVendor;
            }
        }
    }

    /// <summary>Gets the product name (Java <c>getName</c>).</summary>
    /// <returns>the application name.</returns>
    public static string GetName() => Name;

    /// <summary>Gets the product version (Java <c>getVersion</c>).</summary>
    /// <returns>the version with its date.</returns>
    public static string GetVersion() => MAIN_VERSION + " @ " + DATE_VERSION;

    /// <summary>Gets the short summary used for the window title (Java <c>getSum</c>).</summary>
    /// <returns>the summary.</returns>
    public static string GetSum()
    {
        var sb = new StringBuilder();
        _ = sb.Append(Name).Append(' ').Append(MAIN_VERSION).Append(SUB_TITLE);
        return sb.ToString();
    }

    /// <summary>Gets the long summary used for the window title (Java <c>getSummary</c>).</summary>
    /// <returns>the summary.</returns>
    public static string GetSummary()
    {
        var sb = new StringBuilder();
        _ = sb.Append(Name).Append(' ')
            .Append(MAIN_VERSION).Append('_').Append(DATE_VERSION)
            .Append(" - ").Append(SUB_TITLE)
            .Append(" - ").Append(COPYRIGHT)
            .Append(" Implementation: ").Append(GetImplementationVersion())
            .Append(" - ").Append(GetImplementationVendor());
        return sb.ToString();
    }

    /// <summary>
    /// Resolves the implementation vendor/version from the assembly (Java <c>setPackageInfo</c>, which reads the JAR manifest).
    /// </summary>
    private static void SetPackageInfo()
    {
        if (s_implementationVendor is not null)
        {
            return;
        }

        var assembly = typeof(Adempiere).Assembly;
        s_implementationVendor = assembly.GetCustomAttribute<AssemblyCompanyAttribute>()?.Company;
        s_implementationVersion = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (s_implementationVendor is null)
        {
            s_implementationVendor = "Supported by ADempiere community";
            s_implementationVersion = "ADempiere";
        }
    }

    /// <summary>Gets the implementation version (Java <c>getImplementationVersion</c>).</summary>
    /// <returns>the version, or <see langword="null"/>.</returns>
    public static string? GetImplementationVersion()
    {
        if (s_implementationVersion is null)
        {
            SetPackageInfo();
        }

        return s_implementationVersion;
    }

    /// <summary>Gets the implementation vendor (Java <c>getImplementationVendor</c>).</summary>
    /// <returns>the vendor, or <see langword="null"/>.</returns>
    public static string? GetImplementationVendor()
    {
        if (s_implementationVendor is null)
        {
            SetPackageInfo();
        }

        return s_implementationVendor;
    }

    /// <summary>Gets the checksum of the short summary (Java <c>getCheckSum</c>).</summary>
    /// <returns>the Java <c>String.hashCode</c> of <see cref="GetSum"/>.</returns>
    public static int GetCheckSum() => JavaStringHashCode(GetSum());

    /// <summary>Gets the summary in ASCII, with the trademark and copyright signs spelled out (Java <c>getSummaryAscii</c>).</summary>
    /// <returns>the ASCII summary.</returns>
    public static string GetSummaryAscii()
    {
        var retValue = GetSummary();
        //	Registered Trademark.
        retValue = Compiere.Util.Util.Replace(retValue, "\u00AE", "(r)") ?? retValue;
        //	Trademark.
        retValue = Compiere.Util.Util.Replace(retValue, "\u2122", "(tm)") ?? retValue;
        //	Copyright.
        retValue = Compiere.Util.Util.Replace(retValue, "\u00A9", "(c)") ?? retValue;
        //	Cr.
        retValue = Compiere.Util.Util.Replace(retValue, Env.NL, " ") ?? retValue;
        retValue = Compiere.Util.Util.Replace(retValue, "\n", " ") ?? retValue;
        return retValue;
    }

    /// <summary>Gets the runtime information (Java <c>getJavaInfo</c>, which reports the Java VM name and version).</summary>
    /// <returns>the framework description.</returns>
    public static string GetJavaInfo() => RuntimeInformation.FrameworkDescription;

    /// <summary>Gets the operating-system information (Java <c>getOSInfo</c>).</summary>
    /// <returns>the OS description and version.</returns>
    public static string GetOSInfo() => RuntimeInformation.OSDescription + " " + Environment.OSVersion.VersionString;

    /// <summary>Gets the full product URL (Java <c>getURL</c>).</summary>
    /// <returns>the URL.</returns>
    public static string GetURL() => "http://" + URL;

    /// <summary>Gets the online manual URL (Java <c>getOnlineHelpURL</c>).</summary>
    /// <returns>the URL.</returns>
    public static string GetOnlineHelpURL() => ONLINE_HELP_URL;

    /// <summary>Gets the subtitle (Java <c>getSubtitle</c>).</summary>
    /// <returns>the subtitle.</returns>
    public static string GetSubtitle() => SUB_TITLE;

    /// <summary>Gets the URL of the web UI that restores a password (Java <c>getWebServer</c>).</summary>
    /// <param name="hostName">the server host name.</param>
    /// <returns>the URL.</returns>
    public static string GetWebServer(string hostName) => "http://" + hostName + RESTORE_PASSWORD_PATH;

    /// <summary>Gets the 16x16 product image (Java <c>getImage16</c>).</summary>
    /// <returns>the image bytes, or <see langword="null"/> when the port ships no such resource (as in Java).</returns>
    public static byte[]? GetImage16()
    {
        s_image16 ??= ReadImage(File16x16);
        return s_image16;
    }

    /// <summary>Gets the 28x15 logo image (Java <c>getImageLogoSmall</c>).</summary>
    /// <param name="hr">whether the high-resolution variant is wanted.</param>
    /// <returns>the image bytes, or <see langword="null"/>.</returns>
    public static byte[]? GetImageLogoSmall(bool hr)
    {
        s_image48x15 ??= ReadImage(hr ? File48x15Hr : File48x15);
        return s_image48x15;
    }

    /// <summary>Gets the 100x30 logo image (Java <c>getImageLogo</c>).</summary>
    /// <returns>the image bytes, or <see langword="null"/>.</returns>
    public static byte[]? GetImageLogo()
    {
        s_imageLogo ??= ReadImage(File100x30);
        return s_imageLogo;
    }

    /// <summary>Gets the 32x32 icon (Java <c>getImageIcon32</c>).</summary>
    /// <returns>the image bytes, or <see langword="null"/>.</returns>
    public static byte[]? GetImageIcon32()
    {
        s_imageIcon32 ??= ReadImage(File32x32);
        return s_imageIcon32;
    }

    /// <summary>Gets the 100x30 icon (Java <c>getImageIconLogo</c>).</summary>
    /// <returns>the image bytes, or <see langword="null"/>.</returns>
    public static byte[]? GetImageIconLogo()
    {
        s_imageIconLogo ??= ReadImage(File100x30);
        return s_imageIconLogo;
    }

    /// <summary>Gets the ADempiere home directory (Java <c>getAdempiereHome</c>).</summary>
    /// <returns>the home directory.</returns>
    public static string GetAdempiereHome()
    {
        //	Try the Ini/environment layer (Java: Ini.getAdempiereHome()).
        var retValue = Ini.GetAdempiereHome();

        //	Look in the current directory.
        var userDir = Environment.CurrentDirectory;
        if (string.IsNullOrEmpty(retValue) && userDir.Contains("Adempiere", StringComparison.Ordinal))
        {
            var pos = userDir.IndexOf("Adempiere", StringComparison.Ordinal);
            retValue = userDir[(pos + 9)..];
        }

        return string.IsNullOrEmpty(retValue)
            ? Path.DirectorySeparatorChar + "Adempiere"
            : retValue;
    }

    /// <summary>Gets the support e-mail address (Java <c>getSupportEMail</c>).</summary>
    /// <returns>the address.</returns>
    public static string GetSupportEMail() => s_supportEmail;

    /// <summary>Sets the support e-mail address (Java <c>setSupportEMail</c>).</summary>
    /// <param name="email">the address.</param>
    public static void SetSupportEMail(string email) => s_supportEmail = email;

    /// <summary>Gets the Java Web Start code base (Java <c>getCodeBase</c>).</summary>
    /// <returns>always <see langword="null"/>: the port has no JNLP service, which is Java's own unavailable-service branch.</returns>
    public static Uri? GetCodeBase() => null;

    /// <summary>Whether the client was started through Web Start (Java <c>isWebStartClient</c>).</summary>
    /// <returns>always <see langword="false"/> (see <see cref="GetCodeBase"/>).</returns>
    public static bool IsWebStartClient() => GetCodeBase() is not null;

    /// <summary>Gets the code-base host (Java <c>getCodeBaseHost</c>).</summary>
    /// <returns>always <see langword="null"/> (see <see cref="GetCodeBase"/>).</returns>
    public static string? GetCodeBaseHost() => GetCodeBase()?.Host;

    /// <summary>
    /// Starts the client/server environment: prints the greeting, checks the runtime and loads the Ini parameters
    /// (Java <c>startup</c>).
    /// </summary>
    /// <param name="isClient">whether this is the client (the client needs <see cref="StartupEnvironment"/> called afterwards).</param>
    /// <returns><see langword="true"/> when already started; <see langword="false"/> when the client must still call
    /// <see cref="StartupEnvironment"/>, exactly as in Java.</returns>
    public static bool Startup(bool isClient)
    {
        lock (s_lock)
        {
            //	Already started.
            if (log is not null)
            {
                return true;
            }

            //	Check the runtime.
            if (isClient && !CheckRuntime(isClient))
            {
                Environment.Exit(1);
            }

            Ini.SetClient(isClient);		//	init logging in Ini
            //	Init Log.
            log = CLogger.GetCLogger(typeof(Adempiere));
            //	Greeting.
            log.Info(GetSummaryAscii());

            //	System properties.
            Ini.LoadProperties(FindPropertiesFile());

            //	Set up Log.
            CLogMgt.SetLevel(ParseLevel(Ini.GetProperty(Ini.P_TRACELEVEL)));
            if (isClient && Ini.IsPropertyBool(Ini.P_TRACEFILE)
                && CLogFile.Get(false, null, isClient) is null)
            {
                InstallLogFile(CLogFile.Get(true, Ini.GetAdempiereHome(), isClient));
            }

            //	Set UI (delegated to the client layer: Swing viewer providers).
            if (isClient)
            {
                Boot?.InitClientUi?.Invoke();
                if (CLogMgt.GetLevel() == LogLevel.All)
                {
                    log.Log(LogLevel.Finest, DescribeEnvironment());
                }
            }

            //	Set the default database connection from Ini (delegated: the port installs an IConnectionProvider).
            ValidateConnectionDialog();
            Boot?.InstallConnection?.Invoke();

            if (isClient)		//	don't test the connection
            {
                return false;	//	need to call StartupEnvironment
            }

            return StartupEnvironment(isClient);
        }
    }

    /// <summary>
    /// Makes sure a database connection is configured (Java <c>validateConnectionDialog</c>).
    /// </summary>
    /// <remarks>
    /// The Java method reads the <c>Connection</c> property, falls back to the (decrypted) system property, and otherwise shows
    /// the Swing connection dialog. The port keeps the first two steps; the interactive third step is the client's
    /// <see cref="ClientBoot.EnsureConnection"/> hook.
    /// </remarks>
    private static void ValidateConnectionDialog()
    {
        var attributes = Ini.GetProperty(Ini.P_CONNECTION);

        //	get from the JNLP property (the port reads the environment variable named like the Ini key).
        if (string.IsNullOrEmpty(attributes))
        {
            attributes = SecureEngine.Decrypt(Environment.GetEnvironmentVariable(Ini.P_CONNECTION));
        }

        if (!string.IsNullOrEmpty(attributes))
        {
            return;
        }

        if (Boot?.EnsureConnection is { } ensureConnection)
        {
            if (ensureConnection())
            {
                //	The client saved the result with Ini.setProperty/Ini.saveProperties, as Java does.
                Ini.SaveProperties(Ini.IsClient());
            }

            return;
        }

        log?.Warning("No database connection configured (client layer did not install the connection dialog)");
    }

    /// <summary>
    /// Starts the Adempiere environment (Java <c>startupEnvironment</c>): called automatically for server connections, and by
    /// the client after <see cref="Startup"/>.
    /// </summary>
    /// <param name="isClient">whether this is a client connection.</param>
    /// <returns>whether the environment is ready.</returns>
    public static bool StartupEnvironment(bool isClient)
    {
        _ = Startup(isClient);		//	returns if already initiated
        if (!DB.IsConnected())
        {
            log?.Severe("No Database");
            return false;
        }

        var system = MSystem.Get(Env.GetCtx());	//	Initializes the base context too
        if (system is null)
        {
            return false;
        }

        //	Initialize the main cached singletons.
        _ = ModelValidationEngine.Get();
        try
        {
            var className = system.EncryptionKey;
            if (string.IsNullOrEmpty(className))
            {
                className = Environment.GetEnvironmentVariable(SecureInterface.ADEMPIERE_SECURE);
                if (!string.IsNullOrEmpty(className)
                    && !string.Equals(className, SecureInterface.ADEMPIERE_SECURE_DEFAULT, StringComparison.Ordinal))
                {
                    SecureEngine.Init(className);	//	test it
                    system.Set_ValueOfColumn(X_AD_System.COLUMNNAME_EncryptionKey, className);
                    _ = system.Save();
                }
            }

            SecureEngine.Init(className);

            //
            if (isClient)
            {
                _ = MClient.Get(Env.GetCtx(), 0);			//	Login client loaded later
            }
            else
            {
                _ = MClient.GetAll(Env.GetCtx());
            }
        }
        catch (Exception e)
        {
            log?.Warning("Environment problems: " + e);
        }

        //	Start the workflow document manager (other package) for PO, then the archive engine.
        string? className2 = null;
        try
        {
            className2 = "Compiere.Model.DocWorkflowManager";
            ForceStaticInit(className2);
            //	Initialize the archive engine.
            className2 = "Compiere.Print.ArchiveEngine";
            ForceStaticInit(className2);
        }
        catch (Exception e)
        {
            log?.Warning("Not started: " + className2 + " - " + e.Message);
        }

        if (!isClient)
        {
            Boot?.UpdateMail?.Invoke();
        }

        return true;
    }

    /// <summary>
    /// Java's <c>main</c>: shows the splash, starts the environment and opens the start class.
    /// </summary>
    /// <param name="args">optional start class (the first argument that is not <c>-debug</c>).</param>
    /// <remarks>
    /// The port's real process entry point is the client class <c>Adempiere.Main</c>; this method keeps Java's sequence and
    /// delegates the two client-layer steps to <see cref="ClientBoot"/>.
    /// </remarks>
    public static void Main(string[] args)
    {
        Boot?.StartSplash?.Invoke();
        _ = Startup(true);		//	error exit and init UI

        //	Start with the class argument â€” or the client if nothing was provided.
        var className = "Compiere.Apps.AMenu";
        foreach (var arg in args)
        {
            if (!string.Equals(arg, "-debug", StringComparison.Ordinal))	//	ignore -debug
            {
                className = arg;
                break;
            }
        }

        try
        {
            if (Boot?.StartClass is { } startClass)
            {
                startClass(className);
            }
            else
            {
                ForceStaticInit(className);
            }
        }
        catch (Exception e)
        {
            Console.Error.WriteLine("ADempiere starting: " + className + " - " + e);
            Console.Error.WriteLine(e.StackTrace);
        }
    }

    /// <summary>
    /// Enables the database-decoupled unit-test mode (Java <c>enableUnitTestMode</c>); supposed to be called before an
    /// interface such as <c>I_C_Order</c> is used in a unit test.
    /// </summary>
    public static void EnableUnitTestMode() => s_unitTestMode = true;

    /// <summary>Whether the database-decoupled unit-test mode is on (Java <c>isUnitTestMode</c>).</summary>
    /// <returns>the flag.</returns>
    public static bool IsUnitTestMode() => s_unitTestMode;

    /// <summary>
    /// Runtime check replacing <c>Login.isJavaOK</c> (Java inspects <c>java.version</c>; the port needs a supported .NET runtime).
    /// </summary>
    /// <param name="isClient">whether the check runs for the client.</param>
    /// <returns>whether the runtime is supported.</returns>
    private static bool CheckRuntime(bool isClient)
    {
        _ = isClient;
        return Environment.Version.Major >= 8;
    }

    /// <summary>Resolves the properties file the way Java's <c>Ini.loadProperties(false)</c> does.</summary>
    /// <returns>the file name, or <see langword="null"/> when none exists.</returns>
    private static string? FindPropertiesFile()
    {
        var candidates = new[]
        {
            Path.Combine(Ini.GetAdempiereHome(), PropertiesFileName),
            Path.Combine(AppContext.BaseDirectory, PropertiesFileName),
            Path.Combine(Environment.CurrentDirectory, PropertiesFileName),
        };

        foreach (var candidate in candidates)
        {
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        return null;
    }

    /// <summary>Installs the log file into the ported logging sink (Java <c>CLogMgt.addHandler</c>).</summary>
    /// <param name="logFile">the log file, or <see langword="null"/>.</param>
    private static void InstallLogFile(CLogFile? logFile)
    {
        if (logFile is null)
        {
            return;
        }

        var fileName = logFile.GetFileName();

        //	Publish through the CLogFile itself when it is the active handler. Java added a FileHandler next to the console handler; the
        //	port has a single sink, and CLogFile keeps the file open, so appending with File.AppendAllText threw IOException, whose
        //	handler logged again through the same sink â€” a recursion that ended the process. Going through CLogFile is the writer-safe
        //	equivalent and keeps one sink, so a host that installed its own handler (the client) cannot lose its log when
        //	Adempiere.startup runs again (AMenu constructor).
        var active = CLogFile.Get(false, null, false);
        if (active is not null)
        {
            var handler = active;
            CLogMgt.Sink = record =>
            {
                try
                {
                    handler.Publish(record);
                    handler.Flush();
                }
                catch (IOException)
                {
                    //	Logging must never break the application.
                }
            };
            return;
        }

        var fileLog = CLogger.GetCLogger("org.compiere.Adempiere.LogFile");
        CLogMgt.Sink = record =>
        {
            try
            {
                var line = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture)
                    + " " + record.Level + " " + record.Message
                    + (record.Thrown is null ? string.Empty : Environment.NewLine + record.Thrown)
                    + Environment.NewLine;
                File.AppendAllText(fileName, line);
            }
            catch (IOException e)
            {
                fileLog.Warning("Cannot write log file " + fileName + ": " + e.Message);
            }
        };
    }

    /// <summary>Parses an Ini trace level (Java <c>CLogMgt.setLevel(Ini.getProperty(Ini.P_TRACELEVEL))</c>).</summary>
    /// <param name="level">the configured level name.</param>
    /// <returns>the parsed level, or <see cref="LogLevel.Info"/> when unset/unknown.</returns>
    private static LogLevel ParseLevel(string? level)
    {
        if (string.IsNullOrEmpty(level))
        {
            return LogLevel.Info;
        }

        return Enum.TryParse<LogLevel>(level, ignoreCase: true, out var parsed)
            ? parsed
            : LogLevel.Info;
    }

    /// <summary>Describes the environment for the FINEST dump (Java logs <c>System.getProperties()</c>).</summary>
    /// <returns>the description.</returns>
    private static string DescribeEnvironment() => string.Join(Environment.NewLine, new[]
    {
        "OS=" + GetOSInfo(),
        "Framework=" + GetJavaInfo(),
        "Version=" + GetVersion(),
        "Home=" + GetAdempiereHome(),
        "Connection=" + CConnection.Get().ToStringLong(),
    });

    /// <summary>
    /// Initialises a type by name, standing in for <c>Class.forName(...).newInstance()</c> and for the static-initialiser side
    /// effects Java relies on.
    /// </summary>
    /// <param name="className">the type name.</param>
    private static void ForceStaticInit(string className)
    {
        var type = global::Adempiere.Util.JavaClassNameMapper.Resolve(className)
            ?? typeof(Adempiere).Assembly.GetType(className, throwOnError: false)
            ?? Type.GetType("Compiere.Core." + className, throwOnError: false);
        if (type is null)
        {
            throw new TypeLoadException("Type not found: " + className);
        }

        System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(type.TypeHandle);
    }

    /// <summary>
    /// Reads a product image: the resource embedded in this assembly first (the port of Java's class-path lookup
    /// <c>Adempiere.class.getResource(name)</c>), then the application directory and the ADempiere home, which is where a
    /// deployed installation keeps the same files.
    /// </summary>
    /// <param name="relativePath">the image path, e.g. <c>images/AD16.png</c>.</param>
    /// <returns>the bytes, or <see langword="null"/> when the resource does not exist (as in Java).</returns>
    private static byte[]? ReadImage(string relativePath)
    {
        //	Embedded resource (Java: the jar entry). The logical name keeps the path, so match on the suffix.
        var assembly = typeof(Adempiere).Assembly;
        var suffix = relativePath.Replace('/', '.');
        var resourceName = Array.Find(assembly.GetManifestResourceNames(),
            resource => resource.EndsWith(suffix, StringComparison.OrdinalIgnoreCase));
        if (resourceName is not null)
        {
            using var stream = assembly.GetManifestResourceStream(resourceName);
            if (stream is not null)
            {
                using var buffer = new MemoryStream();
                stream.CopyTo(buffer);
                return buffer.ToArray();
            }
        }

        var candidates = new[]
        {
            Path.Combine(AppContext.BaseDirectory, relativePath),
            Path.Combine(Environment.CurrentDirectory, relativePath),
            Path.Combine(Ini.GetAdempiereHome(), relativePath),
        };

        foreach (var candidate in candidates)
        {
            try
            {
                if (File.Exists(candidate))
                {
                    return File.ReadAllBytes(candidate);
                }
            }
            catch (IOException)
            {
                //	Unreadable: treat as absent, exactly like a missing class-path resource in Java.
            }
        }

        return null;
    }

    /// <summary>
    /// Opens the embedded <c>version.properties</c> the Java static initialiser reads
    /// (<c>getResourceAsStream("org/adempiere/version.properties")</c>).
    /// </summary>
    /// <returns>the stream, or <see langword="null"/> when no such resource is embedded.</returns>
    private static Stream? OpenVersionProperties()
    {
        var assembly = typeof(Adempiere).Assembly;
        var name = Array.Find(assembly.GetManifestResourceNames(),
            resource => resource.EndsWith("version.properties", StringComparison.OrdinalIgnoreCase));
        return name is null ? null : assembly.GetManifestResourceStream(name);
    }

    /// <summary>Reads a Java-style properties stream (Java <c>Properties.load</c>).</summary>
    /// <param name="stream">the stream.</param>
    /// <returns>the key/value pairs.</returns>
    private static Dictionary<string, string> ReadProperties(Stream stream)
    {
        var properties = new Dictionary<string, string>(StringComparer.Ordinal);
        using var reader = new StreamReader(stream, Encoding.Latin1, detectEncodingFromByteOrderMarks: true);
        while (reader.ReadLine() is { } line)
        {
            var trimmed = line.Trim();
            if (trimmed.Length == 0 || trimmed[0] is '#' or '!')
            {
                continue;
            }

            var separator = trimmed.IndexOf('=');
            if (separator < 0)
            {
                separator = trimmed.IndexOf(':');
            }

            if (separator <= 0)
            {
                continue;
            }

            properties[trimmed[..separator].Trim()] = trimmed[(separator + 1)..].Trim();
        }

        return properties;
    }

    /// <summary>Java's specified <c>String.hashCode</c> algorithm (stable across processes, unlike the .NET instance hash).</summary>
    /// <param name="value">the string.</param>
    /// <returns>the hash code.</returns>
    private static int JavaStringHashCode(string value)
    {
        var hash = 0;
        foreach (var c in value)
        {
            hash = unchecked((hash * 31) + c);
        }

        return hash;
    }
}
