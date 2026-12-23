using System.Globalization;
using System.Net;
using System.Net.Mail;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using Compiere.Db.Core;
using Compiere.Model;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Install;

/// <summary>
/// Configuration data of the ADempiere server setup: the environment property keys, the environment properties loaded from
/// <c>AdempiereEnv.properties</c>, the .NET-runtime/ASP.NET-host/database/mail type tables, the test methods and the two
/// files the wizard writes (<c>AdempiereEnv.properties</c> and the merged <c>Adempiere.properties</c> via
/// <see cref="Ini"/>).
/// </summary>
/// <remarks>
/// <para>
/// Port of <c>org.compiere.install.ConfigurationData</c> (1,794 Java lines). The class keeps Java's order and every method
/// that is not JVM/J2EE-specific is carried over byte-faithfully (the ADEMPIERE_HOME/keystore/database/mail/FTP/webstore
/// flow, <c>load</c>/<c>test</c>/<c>save</c>, the port probes, the messages and the property keys it still uses).
/// </para>
/// <para><b>Java → .NET deviation (the reason for this rewrite).</b> The user decided that this build needs no Java and no
/// J2EE application server: the server side is ASP.NET (Kestrel, self-hosted). Everything that configured a JVM or a
/// servlet container is therefore removed and replaced by .NET-native configuration:</para>
/// <list type="bullet">
/// <item>Java runtime configuration - Java's <c>JAVA_HOME</c> constant, <c>JAVA_TYPE</c>
/// (<c>"ADEMPIERE_JAVA_TYPE"</c>), <c>ADEMPIERE_JAVA_OPTIONS</c>, the <c>JAVATYPE_ORACLE</c>/<c>JAVATYPE_OPENJDK</c>/
/// <c>JAVATYPE_MAC</c> values, the three <c>ConfigVM*</c> classes and <c>setJavaType</c>/<c>getJavaType</c>/
/// <c>setJavaHome</c> - are replaced by <see cref="DOTNET_ROOT"/> (env var / installation folder of the .NET runtime that
/// hosts the ASP.NET server), <see cref="ADEMPIERE_DOTNET_VERSION"/> (required runtime version, "8.0" by default) and
/// <see cref="InitDotNet"/>/<see cref="TestDotNet"/>/<see cref="GetDotNetRoot"/>/<see cref="SetDotNetRoot"/>/
/// <see cref="GetDotNetVersion"/>/<see cref="SetDotNetVersion"/>. The <c>m_javaConfig</c> registry is kept with the single
/// <see cref="ConfigVMDotNet"/>, and <see cref="InitDotNet"/>/<see cref="TestDotNet"/> keep Java's
/// <c>initJava(int)</c>/<c>testJava()</c> delegation to it. <c>dotnet(.exe)</c> in the root and a major version
/// &gt;= 8 replace Java's <c>java(.exe)</c>/JVM-version check.</item>
/// <item>J2EE application-server configuration - Java's <c>APPSTYPE_TOMCAT</c>/<c>APPSTYPE_JETTY</c>/<c>APPSTYPE_WILDFLY</c>
/// values, the <c>ConfigTomcat</c>/<c>ConfigJetty</c>/<c>ConfigWildfly</c> classes, the <c>ADEMPIERE_APPS_DEPLOY</c>
/// (WAR/EAR deployment) key, the JNP/web/SSL port keys (<c>ADEMPIERE_JNP_PORT</c>, <c>ADEMPIERE_WEB_PORT</c>,
/// <c>ADEMPIERE_SSL_PORT</c>) and <c>ADEMPIERE_WEB_ALIAS</c> - are replaced by the ASP.NET Core host:
/// <see cref="APPS_TYPE_ASPNET"/> (the only <see cref="APPS_TYPE"/> entry),
/// <see cref="ADEMPIERE_APPS_SERVER"/> (host name), <see cref="ADEMPIERE_APPS_PATH"/> (the published ASP.NET app folder,
/// no deployment into a container), <see cref="ADEMPIERE_HTTP_PORT"/> (8080) and <see cref="ADEMPIERE_HTTPS_PORT"/> (8443)
/// with <see cref="ASPNETCORE_URLS"/> derived by <see cref="GetAppsServerUrls"/> in Kestrel's wildcard form
/// <c>http://+:8080;https://+:8443</c>. <c>get/setAppsServerDeployDir</c>, <c>get/setAppsServerJNPPort</c>,
/// <c>get/setAppsServerWebPort</c> and <c>get/setAppsServerSSLPort</c> are gone; the HTTP/HTTPS accessors keep the same
/// panel-or-property shape. The <c>m_appsConfig</c> registry is kept with the single <see cref="ConfigAspNet"/>, and
/// <see cref="InitAppsServer"/>/<see cref="TestAppsServer"/> keep Java's <c>initAppsServer(int)</c>/<c>testAppsServer()</c>
/// delegation to it.</item>
/// <item><c>save()</c> writes the .NET environment (ADEMPIERE_HOME, DOTNET_ROOT, ADEMPIERE_DOTNET_VERSION,
/// ADEMPIERE_APPS_TYPE=aspnet, ADEMPIERE_APPS_SERVER, ADEMPIERE_APPS_PATH, ADEMPIERE_HTTP_PORT, ADEMPIERE_HTTPS_PORT and
/// the computed ASPNETCORE_URLS) instead of the JAVA_*/J2EE keys, then the unchanged database/mail/FTP/keystore/webstore
/// keys. Legacy keys found in an old file are removed, so no <c>JAVA_*</c> key is ever written again; <c>load()</c>
/// ignores them.</item>
/// </list>
/// <para><b>Platform substitutions (ported from the Java original):</b></para>
/// <list type="bullet">
/// <item><c>java.util.Properties</c> → the ported <see cref="Compiere.Util.Properties"/> (a documented shim for Java's
/// line-oriented properties file format; see its remarks).</item>
/// <item><c>System.getProperty("ADEMPIERE_HOME")</c> → <see cref="Environment.GetEnvironmentVariable(string)"/>;
/// <c>System.getProperty("user.dir")</c> → <see cref="Environment.CurrentDirectory"/>; <c>System.setProperty</c> →
/// <see cref="Environment.SetEnvironmentVariable(string,string?)"/> (the Java version treats the JVM-property namespace as
/// process-wide too, and child <c>dotnet</c> processes read the environment).</item>
/// <item><c>java.io.File</c> (a path that may denote a directory) → a path string plus
/// <see cref="Directory.Exists(string)"/>/<see cref="File.Exists(string)"/> for <c>exists()</c> and
/// <see cref="Path.GetFullPath(string)"/> for <c>getAbsolutePath()</c>; <c>File.separator</c> →
/// <see cref="Path.Combine(string,string)"/>.</item>
/// <item><c>java.net.InetAddress</c> → <see cref="Dns"/> host-name lookups with plain <see cref="string"/> hosts:
/// <c>getLocalHost().getHostName()</c> → <see cref="Dns.GetHostName()"/>; <c>getByName(server).getHostName()</c> →
/// <see cref="Dns.GetHostEntry(string)"/><c>.HostName</c>.</item>
/// <item><c>javax.mail.internet.InternetAddress</c> → <see cref="MailAddress"/>.</item>
/// <item><c>java.net.Socket</c> → <see cref="TcpClient"/>; <c>java.net.ServerSocket</c> → <see cref="TcpListener"/>;
/// <c>java.net.URL</c>/<c>URLConnection.getContent()</c> → <see cref="System.Net.Http.HttpClient"/>.</item>
/// <item><c>javax.swing.DefaultComboBoxModel</c> → the ported <see cref="CComboBox.SetModel(object?[])"/>;
/// <c>C*Field</c>/<c>CLabel</c> text → the WinForms <see cref="System.Windows.Forms.Control.Text"/> property;
/// <c>getPassword()</c> → the ported <see cref="CPassword"/>'s text (WinForms has no separate char buffer);
/// <c>setEnabled</c> → <see cref="System.Windows.Forms.Control.Enabled"/>.</item>
/// <item><c>javax.swing.JOptionPane</c> → the equivalent <see cref="System.Windows.Forms.MessageBox"/>; <c>System.err.println</c>
/// → <see cref="Console.Error"/>.</item>
/// <item><c>ResourceBundle</c> (<c>ConfigurationPanel.res</c>) → the <see cref="ConfigurationPanel.Res"/> bundle.</item>
/// <item><c>sun.security.tools.keytool</c>/JKS (<see cref="KeyStoreMgt"/>) → the PFX/X509 keystore port;
/// <c>setCommonName</c>/<c>setOrganization</c>/... and <c>verify(JFrame)</c> keep their Java roles.</item>
/// <item>Java's context-free <c>new EMail(...)</c> →
/// <see cref="EMail.CreateWithoutClient(string,int,string,string,string,string,string,string,string,bool)"/>.</item>
/// <item><c>java.util.logging.Level.SEVERE</c> → <see cref="LogLevel.Severe"/>; <c>ex.getLocalizedMessage()</c> →
/// <see cref="Exception.Message"/>; <c>Integer.parseInt</c>/<c>String.valueOf(int)</c> → invariant-culture parsing and
/// formatting; <c>toLowerCase()</c> → <see cref="string.ToLowerInvariant()"/>.</item>
/// </list>
/// <para><b>Further documented deviations:</b></para>
/// <list type="bullet">
/// <item>The Java field initializers of <c>m_javaConfig</c>, <c>m_appsConfig</c> and <c>m_databaseConfig</c> pass <c>this</c>
/// to the <c>Config</c> subclasses. C# instance field initializers cannot reference <c>this</c>, so the three registries are
/// created at the start of the constructor with exactly Java's elements and order: one <see cref="ConfigVMDotNet"/>, one
/// <see cref="ConfigAspNet"/>, and Oracle (two entries, exactly Java's flags)/PostgreSQL. Java's MySQL/MariaDB entries were
/// dropped at the user's request and are absent here. This ctor-time initialisation is the structural deviation the .NET
/// retarget documents.</item>
/// <item><see cref="InitDotNet"/>/<see cref="InitAppsServer"/> keep Java's delegation to the registered <c>Config</c>
/// objects, but guard it against re-entry: the port's <see cref="ConfigVMDotNet.Init"/>/<see cref="ConfigAspNet.Init"/>
/// fill the .NET/ASP.NET defaults by calling back into <see cref="InitDotNet"/>/<see cref="InitAppsServer"/> (Java's
/// <c>ConfigVM*.init()</c>/<c>ConfigTomcat.init()</c> filled them themselves), so the nested call only applies the
/// panel/property defaults instead of calling the <c>Config</c> again.</item>
/// <item><c>testPort(...)</c>/<c>testServerPort(...)</c> are <c>internal</c> instead of Java's <c>protected</c>: C#
/// protected members are not callable through a base-typed reference, and the <c>Config</c> subclasses call
/// <c>p_data.TestPort(...)</c> on a <see cref="ConfigurationData"/> reference - exactly as Java's package-private
/// visibility allowed.</item>
/// <item>Java's two identical <c>catch (Exception)</c>/<c>catch (Throwable)</c> blocks in <c>save()</c> collapse into one:
/// C# has no <c>Throwable</c> that is not an <see cref="Exception"/>.</item>
/// <item>Where Java would throw a <c>NullPointerException</c> the port keeps the same failure mode through the
/// null-forgiving operator; the one exception is the properties writes in <c>testMail</c>, where a null UI/property value -
/// only reachable in silent mode, where Java threw <c>NullPointerException</c> - is written as <c>""</c>.</item>
/// <item>Java's <c>DBTYPE</c> lists 5 entries while <c>m_databaseConfig</c> holds 3 (its MySQL/MariaDB entries are
/// commented out) and an index 3/4 therefore reads past the config array in Java. MySQL/MariaDB were dropped at the
/// user's request, so the port shrinks both arrays to the three surviving entries; every <c>DBTYPE</c> index now resolves
/// a config class.</item>
/// <item>Java reset an unparsable port to <c>"0"</c> and returned 0. The ASP.NET HTTP/HTTPS accessors instead fall back to
/// their documented defaults (8080/8443), because 0 is never a valid Kestrel binding port.</item>
/// <item>Java's <c>AUTHMECHANISMS</c>/<c>EMAIL_PROTOCOL</c>/<c>ENCRYPTIONTYPE</c> tables, the mail/FTP/database accessors,
/// the port probes and the file-writing body of <c>save()</c> are unchanged.</item>
/// </list>
/// </remarks>
public class ConfigurationData
{
    /// <summary>
    /// UI panel (Java <c>protected ConfigurationPanel p_panel</c>); <see langword="null"/> in silent mode. Declared
    /// <c>internal</c> because the Java package gave the same assembly-wide access.
    /// </summary>
    internal ConfigurationPanel? p_panel = null;

    /// <summary>
    /// Environment properties (Java <c>protected Properties p_properties = new Properties()</c>). Declared
    /// <c>internal</c> for the same reason as <see cref="p_panel"/>: <see cref="Config"/> and
    /// <see cref="ConfigurationPanel"/> are in the same Java package but not derived classes.
    /// </summary>
    internal Properties p_properties = new();

    /// <summary>ADempiere home as an absolute path (Java <c>private File m_adempiereHome</c>; set by
    /// <see cref="TestAdempiere"/>).</summary>
    private string? m_adempiereHome;

    /// <summary>Static logger (Java <c>static CLogger log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(ConfigurationData));

    /// <summary>Properties file name (Java <c>ADEMPIERE_ENV_FILE</c>).</summary>
    public const string ADEMPIERE_ENV_FILE = "AdempiereEnv.properties";

    /// <summary>Adempiere home (Java <c>ADEMPIERE_HOME</c>).</summary>
    public const string ADEMPIERE_HOME = "ADEMPIERE_HOME";

    /// <summary>
    /// .NET installation root key. .NET replacement for Java's <c>JAVA_HOME</c>: the folder that contains
    /// <c>dotnet.exe</c> (the runtime that hosts the self-hosted ASP.NET/Kestrel server).
    /// </summary>
    public const string DOTNET_ROOT = "DOTNET_ROOT";

    /// <summary>
    /// Required .NET runtime version key. .NET replacement for Java's <c>JAVA_TYPE</c> (<c>"ADEMPIERE_JAVA_TYPE"</c>) and
    /// <c>ADEMPIERE_JAVA_OPTIONS</c>: the runtime version the ASP.NET server must run on ("8.0" by default, major
    /// version 8 or newer).
    /// </summary>
    public const string ADEMPIERE_DOTNET_VERSION = "ADEMPIERE_DOTNET_VERSION";

    /// <summary>Default keystore password (Java <c>KEYSTORE_PASSWORD</c>).</summary>
    public const string KEYSTORE_PASSWORD = "myPassword";

    /// <summary>Application-server type key (Java <c>ADEMPIERE_APPS_TYPE</c>; the value is
    /// <see cref="APPS_TYPE_ASPNET"/>).</summary>
    public const string ADEMPIERE_APPS_TYPE = "ADEMPIERE_APPS_TYPE";

    /// <summary>Application-server host key (Java <c>ADEMPIERE_APPS_SERVER</c>; now the ASP.NET host name).</summary>
    public const string ADEMPIERE_APPS_SERVER = "ADEMPIERE_APPS_SERVER";

    /// <summary>
    /// Application-server directory key (Java <c>ADEMPIERE_APPS_PATH</c>; now the published ASP.NET app folder - the
    /// folder the server assembly was published into, not a WAR/EAR deployment target).
    /// </summary>
    public const string ADEMPIERE_APPS_PATH = "ADEMPIERE_APPS_PATH";

    /// <summary>
    /// Kestrel HTTP port key. .NET replacement for Java's JNP/Web port keys (<c>ADEMPIERE_JNP_PORT</c>,
    /// <c>ADEMPIERE_WEB_PORT</c>).
    /// </summary>
    public const string ADEMPIERE_HTTP_PORT = "ADEMPIERE_HTTP_PORT";

    /// <summary>
    /// Kestrel HTTPS port key. .NET replacement for Java's SSL port key (<c>ADEMPIERE_SSL_PORT</c>).
    /// </summary>
    public const string ADEMPIERE_HTTPS_PORT = "ADEMPIERE_HTTPS_PORT";

    /// <summary>
    /// Kestrel binding URL list key (<c>ASPNETCORE_URLS</c>). Derived from the HTTP/HTTPS ports by
    /// <see cref="GetAppsServerUrls"/> in Kestrel's wildcard form, e.g. <c>http://+:8080;https://+:8443</c>.
    /// </summary>
    public const string ASPNETCORE_URLS = "ASPNETCORE_URLS";

    /// <summary>Keystore file key (Java <c>ADEMPIERE_KEYSTORE</c>).</summary>
    public const string ADEMPIERE_KEYSTORE = "ADEMPIERE_KEYSTORE";

    /// <summary>Keystore password key (Java <c>ADEMPIERE_KEYSTOREPASS</c>).</summary>
    public const string ADEMPIERE_KEYSTOREPASS = "ADEMPIERE_KEYSTOREPASS";

    /// <summary>Keystore code-signing alias key (Java <c>ADEMPIERE_KEYSTORECODEALIAS</c>).</summary>
    public const string ADEMPIERE_KEYSTORECODEALIAS = "ADEMPIERE_KEYSTORECODEALIAS";

    /// <summary>Keystore web alias key (Java <c>ADEMPIERE_KEYSTOREWEBALIAS</c>).</summary>
    public const string ADEMPIERE_KEYSTOREWEBALIAS = "ADEMPIERE_KEYSTOREWEBALIAS";

    /// <summary>Certificate common name key (Java <c>ADEMPIERE_CERT_CN</c>).</summary>
    public const string ADEMPIERE_CERT_CN = "ADEMPIERE_CERT_CN";

    /// <summary>Certificate organization key (Java <c>ADEMPIERE_CERT_ORG</c>).</summary>
    public const string ADEMPIERE_CERT_ORG = "ADEMPIERE_CERT_ORG";

    /// <summary>Certificate organizational unit key (Java <c>ADEMPIERE_CERT_ORG_UNIT</c>).</summary>
    public const string ADEMPIERE_CERT_ORG_UNIT = "ADEMPIERE_CERT_ORG_UNIT";

    /// <summary>Certificate location key (Java <c>ADEMPIERE_CERT_LOCATION</c>).</summary>
    public const string ADEMPIERE_CERT_LOCATION = "ADEMPIERE_CERT_LOCATION";

    /// <summary>Certificate state key (Java <c>ADEMPIERE_CERT_STATE</c>).</summary>
    public const string ADEMPIERE_CERT_STATE = "ADEMPIERE_CERT_STATE";

    /// <summary>Certificate country key (Java <c>ADEMPIERE_CERT_COUNTRY</c>).</summary>
    public const string ADEMPIERE_CERT_COUNTRY = "ADEMPIERE_CERT_COUNTRY";

    /// <summary>Database type key (Java <c>ADEMPIERE_DB_TYPE</c>).</summary>
    public const string ADEMPIERE_DB_TYPE = "ADEMPIERE_DB_TYPE";

    /// <summary>Database path key (Java <c>ADEMPIERE_DB_PATH</c>).</summary>
    public const string ADEMPIERE_DB_PATH = "ADEMPIERE_DB_PATH";

    /// <summary>Database server key (Java <c>ADEMPIERE_DB_SERVER</c>).</summary>
    public const string ADEMPIERE_DB_SERVER = "ADEMPIERE_DB_SERVER";

    /// <summary>Database port key (Java <c>ADEMPIERE_DB_PORT</c>).</summary>
    public const string ADEMPIERE_DB_PORT = "ADEMPIERE_DB_PORT";

    /// <summary>Database name key (Java <c>ADEMPIERE_DB_NAME</c>).</summary>
    public const string ADEMPIERE_DB_NAME = "ADEMPIERE_DB_NAME";

    /// <summary>Database URL key (Java <c>ADEMPIERE_DB_URL</c>; derived, written by the JDBC layer).</summary>
    public const string ADEMPIERE_DB_URL = "ADEMPIERE_DB_URL";

    /// <summary>Database user key (Java <c>ADEMPIERE_DB_USER</c>).</summary>
    public const string ADEMPIERE_DB_USER = "ADEMPIERE_DB_USER";

    /// <summary>Database password key (Java <c>ADEMPIERE_DB_PASSWORD</c>).</summary>
    public const string ADEMPIERE_DB_PASSWORD = "ADEMPIERE_DB_PASSWORD";

    /// <summary>Database system password key (Java <c>ADEMPIERE_DB_SYSTEM</c>).</summary>
    public const string ADEMPIERE_DB_SYSTEM = "ADEMPIERE_DB_SYSTEM";

    /// <summary>Mail server key (Java <c>ADEMPIERE_MAIL_SERVER</c>).</summary>
    public const string ADEMPIERE_MAIL_SERVER = "ADEMPIERE_MAIL_SERVER";

    /// <summary>Mail user key (Java <c>ADEMPIERE_MAIL_USER</c>).</summary>
    public const string ADEMPIERE_MAIL_USER = "ADEMPIERE_MAIL_USER";

    /// <summary>Mail password key (Java <c>ADEMPIERE_MAIL_PASSWORD</c>).</summary>
    public const string ADEMPIERE_MAIL_PASSWORD = "ADEMPIERE_MAIL_PASSWORD";

    /// <summary>Admin e-mail address key (Java <c>ADEMPIERE_ADMIN_EMAIL</c>).</summary>
    public const string ADEMPIERE_ADMIN_EMAIL = "ADEMPIERE_ADMIN_EMAIL";

    /// <summary>Mail-updated marker key (Java <c>ADEMPIERE_MAIL_UPDATED</c>).</summary>
    public const string ADEMPIERE_MAIL_UPDATED = "ADEMPIERE_MAIL_UPDATED";

    /// <summary>Mail port key (Java <c>ADEMPIERE_MAIL_PORT</c>, FR [ 402 ]).</summary>
    public const string ADEMPIERE_MAIL_PORT = "ADEMPIERE_MAIL_PORT";

    /// <summary>Mail protocol key (Java <c>ADEMPIERE_MAIL_PT</c>, value <c>ADEMPIERE_MAIL_PROTOCOL</c>).</summary>
    public const string ADEMPIERE_MAIL_PT = "ADEMPIERE_MAIL_PROTOCOL";

    /// <summary>Mail encryption-type key (Java <c>ADEMPIERE_MAIL_ET</c>, value <c>ADEMPIERE_MAIL_ENCRYPTION_TYPE</c>).</summary>
    public const string ADEMPIERE_MAIL_ET = "ADEMPIERE_MAIL_ENCRYPTION_TYPE";

    /// <summary>Mail authentication-mechanism key (Java <c>ADEMPIERE_MAIL_AM</c>, value
    /// <c>ADEMPIERE_MAIL_AUTHENTICATION_MECHANISM</c>).</summary>
    public const string ADEMPIERE_MAIL_AM = "ADEMPIERE_MAIL_AUTHENTICATION_MECHANISM";

    /// <summary>FTP server key (Java <c>ADEMPIERE_FTP_SERVER</c>).</summary>
    public const string ADEMPIERE_FTP_SERVER = "ADEMPIERE_FTP_SERVER";

    /// <summary>FTP user key (Java <c>ADEMPIERE_FTP_USER</c>).</summary>
    public const string ADEMPIERE_FTP_USER = "ADEMPIERE_FTP_USER";

    /// <summary>FTP password key (Java <c>ADEMPIERE_FTP_PASSWORD</c>).</summary>
    public const string ADEMPIERE_FTP_PASSWORD = "ADEMPIERE_FTP_PASSWORD";

    /// <summary>FTP prefix key (Java <c>ADEMPIERE_FTP_PREFIX</c>).</summary>
    public const string ADEMPIERE_FTP_PREFIX = "ADEMPIERE_FTP_PREFIX";

    /// <summary>Web-store context key (Java <c>ADEMPIERE_WEBSTORES</c>).</summary>
    public const string ADEMPIERE_WEBSTORES = "ADEMPIERE_WEBSTORES";

    /// <summary>Kestrel's default HTTP port (Java defaulted the web port through the Tomcat/Jetty/WildFly Config classes).</summary>
    private const int DEFAULT_HTTP_PORT = 8080;

    /// <summary>Kestrel's default HTTPS port (Java defaulted the SSL port through the Tomcat/Jetty/WildFly Config classes).</summary>
    private const int DEFAULT_HTTPS_PORT = 8443;

    /// <summary>Default required .NET runtime version (the port targets <c>net8.0</c>).</summary>
    private const string DEFAULT_DOTNET_VERSION = "8.0";

    /// <summary>Oldest supported .NET major version: the ASP.NET server is built for .NET 8 or newer.</summary>
    private const int MINIMUM_DOTNET_MAJOR_VERSION = 8;

    /// <summary>
    /// Default published ASP.NET app folder below ADEMPIERE_HOME. Java's container configs pointed at an external server
    /// installation (<c>/opt/tomcat</c>, ...) and a deployment directory; a self-hosted ASP.NET app is published into the
    /// installation tree instead.
    /// </summary>
    private const string DEFAULT_APPS_FOLDER = "web";

    /// <summary>
    /// Preferred published server assembly names inside <see cref="ADEMPIERE_APPS_PATH"/> (the ASP.NET host the setup
    /// validates). The first match is the assembly Kestrel is started with.
    /// </summary>
    internal static readonly string[] AppsServerAssemblyNames = ["ADempiere.Web.dll", "ADempiere.Server.dll"];

    /// <summary>The assembly name the deployment logs when the published app folder has no recognizable server assembly.</summary>
    internal const string DefaultAppsServerAssembly = "ADempiere.Web.dll";

    /// <summary>
    /// Legacy Java/J2EE property keys. Java's <c>save()</c> wrote them through the removed <c>ConfigVM*</c>/J2EE
    /// configuration classes; an environment file copied from a Java installation may still contain them. They are
    /// removed before the .NET environment is stored, so no <c>JAVA_*</c>/J2EE key is written again.
    /// </summary>
    private static readonly string[] LegacyPropertyKeys =
    [
        "JAVA_HOME",
        "ADEMPIERE_JAVA_TYPE",
        "ADEMPIERE_JAVA_OPTIONS",
        "ADEMPIERE_APPS_DEPLOY",
        "ADEMPIERE_JNP_PORT",
        "ADEMPIERE_WEB_PORT",
        "ADEMPIERE_SSL_PORT",
        "ADEMPIERE_WEB_ALIAS",
    ];

    /// <summary>Updates a property only when its value actually changes (Java <c>updateProperty</c>).</summary>
    /// <param name="property">the property key.</param>
    /// <param name="value">the new value; <see langword="null"/> is stored as <c>""</c> (Java does the same).</param>
    private void UpdateProperty(string property, string? value)
    {
        if (value == null)
        {
            value = string.Empty;
        }

        var currentValue = p_properties.Get(property);
        if (currentValue == null)
        {
            p_properties.Put(property, value);
        }
        else if (!currentValue.Equals(value, StringComparison.Ordinal))
        {
            p_properties.Put(property, value);
        }
    }

    /// <summary>
    /// Creates the configuration data (Java <c>ConfigurationData(ConfigurationPanel panel)</c>).
    /// </summary>
    /// <param name="panel">the UI panel, or <see langword="null"/> for the silent setup. Java initialised the
    /// <c>m_javaConfig</c>/<c>m_appsConfig</c>/<c>m_databaseConfig</c> registries in field initializers; a C# field
    /// initializer may not reference <c>this</c>, so the three registries are created here - same elements, same order
    /// (documented deviation).</param>
    public ConfigurationData(ConfigurationPanel? panel)
    {
        p_panel = panel;
        //	Java initialised these registries inline (field initializers may pass `this` there): one .NET runtime type,
        //	one ASP.NET host type and the database registry (Java's MySQL/MariaDB entries were dropped at the user's
        //	request).
        m_javaConfig = [new ConfigVMDotNet(this)];
        m_appsConfig = new ConfigAspNet(this);
        m_databaseConfig = [new ConfigOracle(this, true), new ConfigOracle(this, false), new ConfigPostgreSQL(this)];
    }

    /// <summary>
    /// Loads the configuration from <see cref="ADEMPIERE_ENV_FILE"/> in the ADempiere home and fills the panel; when no
    /// environment file is found the defaults are applied instead (Java <c>load()</c>).
    /// </summary>
    /// <returns>always <see langword="true"/> (Java's contract; a read failure is only logged).</returns>
    public bool Load()
    {
        //	Load C:\Adempiere\AdempiereEnv.properties
        var adempiereHome = Environment.GetEnvironmentVariable(ADEMPIERE_HOME);
        if (string.IsNullOrEmpty(adempiereHome))
        {
            adempiereHome = Environment.CurrentDirectory;
        }

        var envLoaded = false;
        var fileName = Path.Combine(adempiereHome!, ADEMPIERE_ENV_FILE);
        var env = new FileInfo(fileName);
        if (env.Exists)
        {
            try
            {
                p_properties.Load(fileName);
            }
            catch (Exception e)
            {
                log.Warning(e.ToString());
            }

            log.Info(env.ToString());
            if (p_properties.Count > 5)
            {
                envLoaded = true;
            }

            var loaded = new Properties();
            loaded.PutAll(p_properties);
            //
            //	.NET runtime (Java: setJavaType/initJava/setJavaHome - the JVM is gone; DOTNET_ROOT and the required
            //	ADEMPIERE_DOTNET_VERSION replace JAVA_HOME/ADEMPIERE_JAVA_TYPE)
            InitDotNet();
            if (loaded.ContainsKey(DOTNET_ROOT))
            {
                SetDotNetRoot(loaded.Get(DOTNET_ROOT));
            }

            if (loaded.ContainsKey(ADEMPIERE_DOTNET_VERSION))
            {
                SetDotNetVersion(loaded.Get(ADEMPIERE_DOTNET_VERSION));
            }

            //
            SetAdempiereHome(p_properties.Get(ADEMPIERE_HOME));
            var s = p_properties.Get(ADEMPIERE_KEYSTOREPASS);
            if (string.IsNullOrEmpty(s))
            {
                s = KEYSTORE_PASSWORD;
                p_properties.Put(ADEMPIERE_KEYSTOREPASS, s);
            }

            SetKeyStore(s);
            //
            //	ASP.NET host (Java: setAppsServerType/initAppsServer plus the web/SSL port overrides of the container)
            var appServerIndex = SetAppsServerType(p_properties.Get(ADEMPIERE_APPS_TYPE));
            InitAppsServer(appServerIndex);
            if (loaded.ContainsKey(ADEMPIERE_APPS_SERVER))
            {
                SetAppsServer(loaded.Get(ADEMPIERE_APPS_SERVER));
            }

            if (loaded.ContainsKey(ADEMPIERE_APPS_PATH))
            {
                SetAppsServerDir(loaded.Get(ADEMPIERE_APPS_PATH));
            }

            if (loaded.ContainsKey(ADEMPIERE_HTTP_PORT))
            {
                SetAppsServerHttpPort(loaded.Get(ADEMPIERE_HTTP_PORT));
            }

            if (loaded.ContainsKey(ADEMPIERE_HTTPS_PORT))
            {
                SetAppsServerHttpsPort(loaded.Get(ADEMPIERE_HTTPS_PORT));
            }

            //	Legacy Java/J2EE keys in an old file (JAVA_HOME, ADEMPIERE_JAVA_TYPE, ADEMPIERE_JAVA_OPTIONS,
            //	ADEMPIERE_APPS_DEPLOY, ADEMPIERE_JNP_PORT, ADEMPIERE_WEB_PORT, ADEMPIERE_SSL_PORT, ADEMPIERE_WEB_ALIAS)
            //	are ignored here and removed by Save().
            //
            var dbTypeIndex = SetDatabaseType(p_properties.Get(ADEMPIERE_DB_TYPE));
            InitDatabase(p_properties.Get(ADEMPIERE_DB_NAME), dbTypeIndex);	//	fills Database Options
            if (loaded.ContainsKey(ADEMPIERE_DB_NAME))
            {
                SetDatabaseDiscovered(loaded.Get(ADEMPIERE_DB_NAME));
            }

            if (loaded.ContainsKey(ADEMPIERE_DB_SERVER))
            {
                SetDatabaseServer(loaded.Get(ADEMPIERE_DB_SERVER));
            }

            if (loaded.ContainsKey(ADEMPIERE_DB_PORT))
            {
                SetDatabasePort(loaded.Get(ADEMPIERE_DB_PORT));
            }

            if (loaded.ContainsKey(ADEMPIERE_DB_NAME))
            {
                SetDatabaseName(loaded.Get(ADEMPIERE_DB_NAME));
            }

            if (loaded.ContainsKey(ADEMPIERE_DB_USER))
            {
                SetDatabaseUser(loaded.Get(ADEMPIERE_DB_USER));
            }

            if (loaded.ContainsKey(ADEMPIERE_DB_PASSWORD))
            {
                SetDatabasePassword(loaded.Get(ADEMPIERE_DB_PASSWORD));
            }

            if (loaded.ContainsKey(ADEMPIERE_DB_SYSTEM))
            {
                SetDatabaseSystemPassword(loaded.Get(ADEMPIERE_DB_SYSTEM));
            }

            if (p_panel != null)
            {
                p_panel.fMailServer.Text = p_properties.Get(ADEMPIERE_MAIL_SERVER) ?? string.Empty;
                p_panel.fMailUser.Text = p_properties.Get(ADEMPIERE_MAIL_USER) ?? string.Empty;
                p_panel.fMailPassword.Text = p_properties.Get(ADEMPIERE_MAIL_PASSWORD) ?? string.Empty;
                p_panel.fAdminEMail.Text = p_properties.Get(ADEMPIERE_ADMIN_EMAIL) ?? string.Empty;
                //	Add new Values
                p_panel.fMailPort.Text = p_properties.Get(ADEMPIERE_MAIL_PORT) ?? string.Empty;
                SetEncryptionType(p_properties.Get(ADEMPIERE_MAIL_ET));
                SetAuthMechanism(p_properties.Get(ADEMPIERE_MAIL_AM));
                SetProtocol(p_properties.Get(ADEMPIERE_MAIL_PT));
            }
        }

        string? localhost = null;
        var hostName = "unknown";
        try
        {
            localhost = Dns.GetHostName();
            hostName = localhost;
        }
        catch (Exception)
        {
            log.Severe("Cannot get local host name");
        }

        //	No environment file found - defaults
        //	envLoaded = false;
        if (!envLoaded)
        {
            log.Info("Defaults");
            InitDotNet();
            //
            SetAdempiereHome(adempiereHome);
            SetKeyStore(KEYSTORE_PASSWORD);
            //	AppsServer (ASP.NET host)
            InitAppsServer();
            SetAppsServer(hostName);
            //	Database Server
            InitDatabase(string.Empty);
            var connectionName = GetDatabaseDiscovered();
            if (connectionName != null)
            {
                SetDatabaseName(ResolveDatabaseName(connectionName));
            }

            SetDatabaseSystemPassword(string.Empty);
            SetDatabaseServer(hostName);
            SetDatabaseUser("adempiere");
            SetDatabasePassword("adempiere");
            //	Mail Server
            if (p_panel != null)
            {
                p_panel.fMailServer.Text = hostName;
                p_panel.fMailUser.Text = "info";
                p_panel.fMailPassword.Text = string.Empty;
                p_panel.fAdminEMail.Text = "info@" + hostName;
            }
            //
        }	//	!envLoaded

        //	Default FTP stuff
        if (!p_properties.ContainsKey(ADEMPIERE_FTP_SERVER))
        {
            p_properties.SetProperty(ADEMPIERE_FTP_SERVER, "localhost");
            p_properties.SetProperty(ADEMPIERE_FTP_USER, "anonymous");
            p_properties.SetProperty(ADEMPIERE_FTP_PASSWORD, "user@host.com");
            p_properties.SetProperty(ADEMPIERE_FTP_PREFIX, "my");
        }

        //	Java set a default ADEMPIERE_JAVA_OPTIONS value and an ADEMPIERE_WEB_ALIAS here; both keys are gone with the
        //	JVM/J2EE configuration. The .NET host is configured by DOTNET_ROOT/ADEMPIERE_DOTNET_VERSION and
        //	ADEMPIERE_HTTP_PORT/ADEMPIERE_HTTPS_PORT/ASPNETCORE_URLS instead.

        //	(String)p_properties.get(ADEMPIERE_DB_URL)	//	derived

        //	Keystore Alias
        if (!p_properties.ContainsKey(ADEMPIERE_KEYSTORECODEALIAS))
        {
            p_properties.SetProperty(ADEMPIERE_KEYSTORECODEALIAS, "adempiere");
        }

        if (!p_properties.ContainsKey(ADEMPIERE_KEYSTOREWEBALIAS))
        {
            p_properties.SetProperty(ADEMPIERE_KEYSTOREWEBALIAS, "adempiere");
        }

        return true;
    }

    /// <summary>
    /// Resolves the real database name from a native connection profile name using the selected database configuration
    /// (Java <c>resolveDatabaseName(String)</c>).
    /// </summary>
    /// <param name="connectionName">the native connection name.</param>
    /// <returns>the resolved database name, or <paramref name="connectionName"/> when it cannot be resolved.</returns>
    public string? ResolveDatabaseName(string? connectionName)
    {
        var index = p_panel!.fDatabaseType.SelectedIndex;
        if (index < 0 || index >= DBTYPE.Length)
        {
            log.Warning("DatabaseType Index invalid: " + index);
        }
        else if (m_databaseConfig[index] == null)
        {
            log.Warning("DatabaseType Config missing: " + DBTYPE[index]);
        }
        else
        {
            return m_databaseConfig[index]!.GetDatabaseName(connectionName);
        }

        return connectionName;
    }

    /// <summary>
    /// Tests all configuration sections in Java's order (Java <c>test()</c>): the .NET runtime replaces the JVM check,
    /// then ADempiere home/keystore, ASP.NET host, database and mail.
    /// </summary>
    /// <returns><see langword="true"/> when every section passed.</returns>
    public bool Test()
    {
        var error = TestDotNet();
        if (error != null)
        {
            log.Severe(error);
            return false;
        }

        error = TestAdempiere();
        if (error != null)
        {
            log.Warning(error);
            return false;
        }

        if (p_panel != null)
        {
            p_panel.SetStatusBar(p_panel.lAppsServer.Text);
        }

        error = TestAppsServer();
        if (error != null)
        {
            log.Warning(error);
            return false;
        }

        if (p_panel != null)
        {
            p_panel.SetStatusBar(p_panel.lDatabaseServer.Text);
        }

        error = TestDatabase();
        if (error != null)
        {
            log.Warning(error);
            return false;
        }

        if (p_panel != null)
        {
            p_panel.SetStatusBar(p_panel.lMailServer.Text);
        }

        error = TestMail();
        if (error != null)
        {
            log.Warning(error);
            return false;
        }

        return true;
    }

    /// <summary>
    /// Tests the ADempiere home and the keystore, setting <see cref="m_adempiereHome"/> (Java <c>testAdempiere()</c>).
    /// </summary>
    /// <returns>the error message, or <see langword="null"/> when the test passed.</returns>
    private string? TestAdempiere()
    {
        //	Adempiere Home
        var adempiereHome = GetAdempiereHome() ?? string.Empty;
        var pass = adempiereHome.Length > 0
                   && (Directory.Exists(adempiereHome) || File.Exists(adempiereHome));
        string? error = "Not found: AdempiereHome = " + adempiereHome;
        if (p_panel != null)
        {
            p_panel.SignalOK(p_panel.okAdempiereHome, "ErrorAdempiereHome", pass, true, error);
        }

        if (!pass)
        {
            return error;
        }

        m_adempiereHome = Path.GetFullPath(adempiereHome);
        log.Info("OK: AdempiereHome = " + m_adempiereHome);
        p_properties.SetProperty(ADEMPIERE_HOME, m_adempiereHome);
        //	Java: System.setProperty(ADEMPIERE_HOME, ...) - Java's process-wide property namespace has no direct
        //	counterpart; the port keeps the value in this process' environment so later path lookups (and the child
        //	dotnet process) agree.
        Environment.SetEnvironmentVariable(ADEMPIERE_HOME, m_adempiereHome);

        //	KeyStore
        var fileName = KeyStoreMgt.GetKeystoreFileName(m_adempiereHome);
        p_properties.SetProperty(ADEMPIERE_KEYSTORE, fileName);

        //	KeyStore Password
        var pw = p_panel != null ? p_panel.fKeyStore.Text : p_properties.Get(ADEMPIERE_KEYSTOREPASS);
        pass = !string.IsNullOrEmpty(pw);
        error = "Invalid Key Store Password = " + pw;
        if (p_panel != null)
        {
            p_panel.SignalOK(p_panel.okKeyStore, "KeyStorePassword", pass, true, error);
        }

        if (!pass)
        {
            return error;
        }

        p_properties.SetProperty(ADEMPIERE_KEYSTOREPASS, pw!);
        var ks = p_panel != null
            ? new KeyStoreMgt(fileName, p_panel.fKeyStore.Text.ToCharArray())
            : new KeyStoreMgt(fileName, pw!.ToCharArray());
        ks.SetCommonName(p_properties.GetProperty(ADEMPIERE_CERT_CN));
        ks.SetOrganization(p_properties.GetProperty(ADEMPIERE_CERT_ORG));
        ks.SetOrganizationUnit(p_properties.GetProperty(ADEMPIERE_CERT_ORG_UNIT));
        ks.SetLocation(p_properties.GetProperty(ADEMPIERE_CERT_LOCATION));
        ks.SetState(p_properties.GetProperty(ADEMPIERE_CERT_STATE));
        ks.SetCountry(p_properties.GetProperty(ADEMPIERE_CERT_COUNTRY));
        error = p_panel != null
            ? ks.Verify(p_panel.FindForm())
            : ks.Verify(null);
        pass = error == null;
        if (p_panel != null)
        {
            p_panel.SignalOK(p_panel.okKeyStore, "KeyStorePassword", pass, true, error);
        }

        if (!pass)
        {
            return error;
        }

        log.Info("OK: KeyStore = " + fileName);
        return null;
    }

    /// <summary>
    /// Tests the (optional) mail settings (Java <c>testMail()</c>).
    /// </summary>
    /// <returns>always <see langword="null"/> (Java's contract; a failure is recorded with <c>signalOK</c> and the panel
    /// status bar).</returns>
    private string? TestMail()
    {
        //	Mail Server
        var server = p_panel != null
            ? p_panel.fMailServer.Text
            : p_properties.Get(ADEMPIERE_MAIL_SERVER);
        var pass = !string.IsNullOrEmpty(server)
                   && !server!.ToLowerInvariant().Contains("localhost", StringComparison.Ordinal)
                   && !server.Equals("127.0.0.1", StringComparison.Ordinal);
        string? error = "Error Mail Server = " + server;
        string? mailServer = null;
        try
        {
            if (pass)
            {
                mailServer = ResolveHostName(server!);
            }
        }
        catch (Exception e)
        {
            error += " - " + e.Message;
            pass = false;
        }

        if (p_panel != null)
        {
            p_panel.SignalOK(p_panel.okMailServer, "ErrorMailServer", pass, true, error);
        }

        if (!pass)
        {
            p_properties.SetProperty(ADEMPIERE_MAIL_SERVER, string.Empty);
            return error;
        }

        p_properties.SetProperty(ADEMPIERE_MAIL_SERVER, mailServer!);
        //	FR [ 402 ]
        //	Mail Port
        var mailPort = p_panel != null
            ? p_panel.fMailPort.Text
            : p_properties.Get(ADEMPIERE_MAIL_PORT);
        var port = 25;
        if (mailPort != null)
        {
            try
            {
                port = int.Parse(mailPort, CultureInfo.InvariantCulture);
            }
            catch (Exception)
            {
                //	Java: empty catch (NumberFormatException) - keep the default port.
            }
        }

        //	Mail Protocol
        var mailProtocol = GetProtocol();
        //	Mail Encryption Type
        var mailEncryptionType = GetEncryptionType();
        //	Mail Authentication Mechanism
        var mailAuthMechanism = GetAuthMechanism();
        //	Mail User
        var mailUser = p_panel != null
            ? p_panel.fMailUser.Text
            : p_properties.Get(ADEMPIERE_MAIL_USER);
        var mailPassword = p_panel != null
            ? p_panel.fMailPassword.Text
            : p_properties.Get(ADEMPIERE_MAIL_PASSWORD);
        //	log.config("Mail User = " + mailUser + "/" + mailPassword);

        //	Mail Address
        var adminEMailString = p_panel != null
            ? p_panel.fAdminEMail.Text
            : p_properties.Get(ADEMPIERE_ADMIN_EMAIL);
        MailAddress? adminEMail = null;
        try
        {
            adminEMail = new MailAddress(adminEMailString!);
        }
        catch (Exception e)
        {
            error = "Not valid: " + adminEMailString + " - " + e.Message;
            pass = false;
        }

        //
        if (pass)
        {
            error = "Not verified EMail = " + adminEMail;
            pass = TestMailServer(mailServer!, adminEMail!, mailUser, mailPassword,
                port, mailProtocol, mailEncryptionType, mailAuthMechanism);
        }

        if (p_panel != null)
        {
            p_panel.SignalOK(p_panel.okMailUser, "ErrorMail", pass, false, error);
        }

        if (pass)
        {
            log.Info("OK: EMail = " + adminEMail);
            p_properties.SetProperty(ADEMPIERE_ADMIN_EMAIL, adminEMail!.ToString());
            p_properties.SetProperty(ADEMPIERE_MAIL_USER, mailUser ?? string.Empty);
            p_properties.SetProperty(ADEMPIERE_MAIL_PASSWORD, mailPassword ?? string.Empty);
            p_properties.SetProperty(ADEMPIERE_MAIL_UPDATED, "No");
            p_properties.SetProperty(ADEMPIERE_MAIL_PORT, mailPort ?? string.Empty);
            p_properties.SetProperty(ADEMPIERE_MAIL_PT, mailProtocol ?? string.Empty);
            p_properties.SetProperty(ADEMPIERE_MAIL_ET, mailEncryptionType ?? string.Empty);
            p_properties.SetProperty(ADEMPIERE_MAIL_AM, mailAuthMechanism ?? string.Empty);
        }
        else
        {
            log.Warning(error!);
            p_properties.SetProperty(ADEMPIERE_ADMIN_EMAIL, string.Empty);
            p_properties.SetProperty(ADEMPIERE_MAIL_USER, string.Empty);
            p_properties.SetProperty(ADEMPIERE_MAIL_PASSWORD, string.Empty);
            p_properties.SetProperty(ADEMPIERE_MAIL_UPDATED, string.Empty);
            p_properties.SetProperty(ADEMPIERE_MAIL_PORT, string.Empty);
            p_properties.SetProperty(ADEMPIERE_MAIL_PT, string.Empty);
            p_properties.SetProperty(ADEMPIERE_MAIL_ET, string.Empty);
            p_properties.SetProperty(ADEMPIERE_MAIL_AM, string.Empty);
        }

        return null;
    }

    /// <summary>
    /// Probes the mail ports and sends the setup test message (Java
    /// <c>testMailServer(InetAddress, InternetAddress, ...)</c>).
    /// </summary>
    /// <param name="mailServer">the resolved mail host name.</param>
    /// <param name="adminEMail">the admin address.</param>
    /// <param name="mailUser">the mail user.</param>
    /// <param name="mailPassword">the mail password.</param>
    /// <param name="port">the mail port.</param>
    /// <param name="protocol">the protocol code (FR [ 402 ]).</param>
    /// <param name="encryptionType">the encryption-type code (FR [ 402 ]).</param>
    /// <param name="authMechanism">the authentication-mechanism code (FR [ 402 ]).</param>
    /// <returns><see langword="true"/> when the server answered and the test mail was sent.</returns>
    private bool TestMailServer(string mailServer, MailAddress adminEMail,
        string? mailUser, string? mailPassword, int port, string? protocol, string? encryptionType,
        string? authMechanism)
    {
        var smtpOK = false;
        var imapOK = false;
        //	Change Protocol
        if (protocol == null)
        {
            protocol = MEMailConfig.PROTOCOL_SMTP;
        }
        else if (protocol.Length > 1)
        {
            protocol = protocol.Substring(0, 1);
        }

        //	Change Encryption Type
        if (encryptionType == null)
        {
            encryptionType = MEMailConfig.ENCRYPTIONTYPE_None;
        }
        else if (encryptionType.Length > 1)
        {
            encryptionType = encryptionType.Substring(0, 1);
        }

        //	Change Authentication Mechanism
        if (authMechanism == null)
        {
            authMechanism = MEMailConfig.AUTHMECHANISM_Login;
        }
        else if (authMechanism.Length > 1)
        {
            authMechanism = authMechanism.Substring(0, 1);
        }

        if (TestPort(mailServer, port, true))
        {
            log.Config("OK: SMTP Server contacted");
            smtpOK = true;
        }
        else
        {
            log.Info("SMTP Server NOT available");
        }

        //	For IMAP
        if (TestPort(mailServer, port, true))
        {
            log.Config("OK: IMAP4 Server contacted");
            imapOK = true;
        }
        else
        {
            log.Info("IMAP4 Server NOT available");
        }

        //
        if (!smtpOK)
        {
            const string noActiveMailServer = "No active Mail Server";
            if (p_panel != null)
            {
                p_panel.SignalOK(p_panel.okMailServer, "ErrorMailServer", false, false, noActiveMailServer);
            }

            log.Warning(noActiveMailServer);
            return false;
        }

        //
        try
        {
            //	FR [ 402 ]
            //	Add support to send mail without context
            var email = EMail.CreateWithoutClient(mailServer, port, protocol, encryptionType, authMechanism,
                adminEMail.ToString(), adminEMail.ToString(),
                "Adempiere Server Setup Test", "Test: " + GetProperties(), false);
            email.CreateAuthenticator(mailUser, mailPassword);
            if (EMail.SENT_OK.Equals(email.Send()))
            {
                log.Info("OK: Send Test Email to " + adminEMail);
            }
            else
            {
                log.Warning("Could NOT send Email to " + adminEMail);
            }
        }
        catch (Exception ex)
        {
            log.Severe(ex.Message);
            return false;
        }

        //
        if (!imapOK)
        {
            return false;
        }

        //
        return true;
    }

    /// <summary>
    /// Tests an application-server port from the client perspective (Java <c>testPort(String protocol, String server,
    /// int port, String file)</c>), using an HTTP request where Java opened a <c>URLConnection</c> and called
    /// <c>getContent()</c>.
    /// </summary>
    /// <param name="protocol">the URL protocol (<c>http</c>, <c>https</c>).</param>
    /// <param name="server">the server name.</param>
    /// <param name="port">the port.</param>
    /// <param name="file">the file/path.</param>
    /// <returns><see langword="true"/> when the server answered.</returns>
    internal bool TestPort(string protocol, string server, int port, string file)
    {
        Console.WriteLine("testPort[" + protocol + "," + server + ", " + port + ", " + file + "]");
        Uri url;
        try
        {
            url = new UriBuilder(protocol, server, port, file).Uri;
        }
        catch (Exception ex)
        {
            log.Severe("No URL for Protocol=" + protocol
                       + ", Server=" + server
                       + ": " + ex.Message);
            return false;
        }

        try
        {
            using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
            using var response = client.GetAsync(url).ConfigureAwait(false).GetAwaiter().GetResult();
            if (response.IsSuccessStatusCode)
            {
                log.Warning("In Use=" + url);	//	error
            }
            else
            {
                //	Java's URLConnection.getContent() throws for an HTTP error status; the same state is reported here.
                log.Fine("Not used=" + url);	//	ok
                return false;
            }
        }
        catch (Exception)
        {
            log.Fine("Not used=" + url);	//	ok
            return false;
        }

        return true;
    }

    /// <summary>
    /// Tests whether a server port can be bound locally (Java <c>testServerPort(int)</c>), using a
    /// <see cref="TcpListener"/> where Java created a <c>ServerSocket</c>.
    /// </summary>
    /// <param name="port">the port.</param>
    /// <returns><see langword="true"/> when the port can be created.</returns>
    internal bool TestServerPort(int port)
    {
        Console.WriteLine("testServerPort: " + port);
        try
        {
            var listener = new TcpListener(IPAddress.Any, port);
            listener.Start();
            log.Fine(listener.LocalEndpoint + " - created");
            listener.Stop();
        }
        catch (Exception ex)
        {
            log.Warning("Port " + port + ": " + ex.Message);
            return false;
        }

        return true;
    }

    /// <summary>
    /// Tests whether a host answers on a port (Java <c>testPort(InetAddress host, int port, boolean shouldBeUsed)</c>),
    /// using a <see cref="TcpClient"/> where Java opened a <c>Socket</c>.
    /// </summary>
    /// <param name="host">the host (the Java <c>InetAddress</c> is represented by its host name).</param>
    /// <param name="port">the port.</param>
    /// <param name="shouldBeUsed"><see langword="true"/> when the port is expected to be in use.</param>
    /// <returns><see langword="true"/> when a connection was established.</returns>
    internal bool TestPort(string host, int port, bool shouldBeUsed)
    {
        Console.WriteLine("testPort[" + host + ", " + port + "]");
        TcpClient pingSocket;
        try
        {
            pingSocket = new TcpClient(host, port);
        }
        catch (Exception e)
        {
            if (shouldBeUsed)
            {
                log.Warning("Open Socket " + host + ":" + port + " - " + e.Message);
            }
            else
            {
                log.Fine(host + ":" + port + " - " + e.Message);
            }

            return false;
        }

        if (!shouldBeUsed)
        {
            log.Warning("Open Socket " + host + ":" + port + " - " + pingSocket);
        }

        log.Fine(host + ":" + port + " - " + pingSocket);
        //	Java: if (pingSocket == null) return false; - the constructor above either connected or threw, so the port
        //	keeps the branch as this comment (a connected TcpClient cannot be null here).
        //	success
        try
        {
            pingSocket.Close();
        }
        catch (Exception e)
        {
            log.Warning("close socket=" + e.ToString());
        }

        return true;
    }

    /// <summary>
    /// Port-only overload for callers that resolved the host to an <see cref="IPAddress"/> (the Java method takes an
    /// <c>InetAddress</c> and logs <c>getHostAddress()</c>, which is what <see cref="object.ToString"/> returns here).
    /// </summary>
    /// <param name="host">the host address.</param>
    /// <param name="port">the port.</param>
    /// <param name="shouldBeUsed"><see langword="true"/> when the port is expected to be in use.</param>
    /// <returns><see langword="true"/> when a connection was established.</returns>
    internal bool TestPort(IPAddress host, int port, bool shouldBeUsed) => TestPort(host.ToString(), port, shouldBeUsed);

    /// <summary>
    /// Saves the environment properties and the Ini properties (Java <c>save()</c>). Java's <c>Config</c> classes wrote
    /// the JAVA_*/J2EE environment here; the .NET build writes the .NET runtime and the ASP.NET/Kestrel host instead, then
    /// the unchanged database/mail/FTP/keystore/webstore keys.
    /// </summary>
    /// <returns><see langword="true"/> when both files were written.</returns>
    public bool Save()
    {
        //	Add
        p_properties.SetProperty("ADEMPIERE_MAIN_VERSION", Compiere.Adempiere.MAIN_VERSION);
        p_properties.SetProperty("ADEMPIERE_DATE_VERSION", Compiere.Adempiere.DATE_VERSION);
        p_properties.SetProperty("ADEMPIERE_DB_VERSION", Compiere.Adempiere.DB_VERSION);

        //	.NET environment (replaces the JAVA_HOME/ADEMPIERE_JAVA_TYPE/ADEMPIERE_JAVA_OPTIONS and J2EE keys the Java
        //	Config classes wrote): runtime root + required version, then the ASP.NET Core host and its Kestrel ports.
        if (m_adempiereHome != null)
        {
            p_properties.SetProperty(ADEMPIERE_HOME, m_adempiereHome);
        }

        p_properties.SetProperty(DOTNET_ROOT, GetDotNetRoot() ?? string.Empty);
        p_properties.SetProperty(ADEMPIERE_DOTNET_VERSION, GetDotNetVersion());
        p_properties.SetProperty(ADEMPIERE_APPS_TYPE, APPS_TYPE_ASPNET);
        p_properties.SetProperty(ADEMPIERE_APPS_SERVER, GetAppsServer() ?? string.Empty);
        p_properties.SetProperty(ADEMPIERE_APPS_PATH, GetAppsServerDir() ?? string.Empty);
        p_properties.SetProperty(ADEMPIERE_HTTP_PORT, GetAppsServerHttpPort().ToString(CultureInfo.InvariantCulture));
        p_properties.SetProperty(ADEMPIERE_HTTPS_PORT, GetAppsServerHttpsPort().ToString(CultureInfo.InvariantCulture));
        p_properties.SetProperty(ASPNETCORE_URLS, GetAppsServerUrls());
        //	No JAVA_*/J2EE key may be written any more - drop what an old Java environment file carried.
        RemoveLegacyPropertyKeys();

        //		Create Connection
        var ccType = Database.DB_ORACLE;
        foreach (var dbType in DBTYPE)
        {
            if (GetDatabaseType()!.Equals(dbType, StringComparison.Ordinal))
            {
                ccType = dbType;
                break;
            }
        }

        CConnection? cc = null;
        try
        {
            cc = CConnection.Get(ccType,
                GetDatabaseServer()!, GetDatabasePort(), GetDatabaseName()!,
                GetDatabaseUser(), GetDatabasePassword());
            cc.SetAppsHost(GetAppsServer());
            //	Java stored the JNP (RMI) port here; the ASP.NET host publishes its HTTP/Kestrel port instead.
            cc.SetAppsPort(GetAppsServerHttpPort());
            cc.SetConnectionProfile(CConnection.PROFILE_LAN);
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, "connection", e);
            return false;
        }

        p_properties.SetProperty(Ini.P_CONNECTION, SecureEngine.Encrypt(cc!.ToStringLong()) ?? string.Empty);

        log.Finest(p_properties.ToString());

        //	Before we save, load Ini
        Ini.SetClient(false);
        var fileName = Path.Combine(m_adempiereHome!, Ini.ADEMPIERE_PROPERTY_FILE);
        Ini.LoadProperties(fileName);

        //	Save Environment
        fileName = Path.Combine(m_adempiereHome!, ADEMPIERE_ENV_FILE);
        try
        {
            using var stream = new StreamWriter(fileName, append: false, System.Text.Encoding.Latin1);
            //	Java wrote through a FileOutputStream (ISO-8859-1, non-ASCII escaped); the shim's escapeUnicode flag
            //	selects exactly that store(OutputStream) variant, so the produced file is byte-compatible.
            p_properties.Store(stream, ADEMPIERE_ENV_FILE, escapeUnicode: true);
            stream.Flush();
        }
        catch (Exception e)
        {
            log.Severe("Cannot save Properties to " + fileName + " - " + e.ToString());
            if (p_panel != null)
            {
                MessageBox.Show(p_panel,
                    ConfigurationPanel.Res.GetString("ErrorSave"),
                    ConfigurationPanel.Res.GetString("AdempiereServerSetup"),
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            else
            {
                Console.Error.WriteLine(ConfigurationPanel.Res.GetString("ErrorSave"));
            }

            return false;
        }
        //	Java's second catch block (Throwable) repeats the body above; C# has no Throwable that is not an
        //	Exception, so the two blocks collapse into one (documented deviation).

        log.Info(fileName);
        return SaveIni();
    }

    /// <summary>
    /// Removes the Java/J2EE keys a pre-.NET environment file may contain: the fixed legacy keys plus any remaining
    /// <c>JAVA_*</c>/<c>ADEMPIERE_JAVA_*</c> entry. Called by <see cref="Save"/> before the properties are stored, so the
    /// .NET environment file never carries Java configuration.
    /// </summary>
    private void RemoveLegacyPropertyKeys()
    {
        foreach (var key in LegacyPropertyKeys)
        {
            p_properties.Remove(key);
        }

        //	The Keys collection is a live view of the table, so materialize the matches before removing them.
        var staleKeys = p_properties.Keys
            .Where(key => key.StartsWith("JAVA_", StringComparison.Ordinal)
                          || key.StartsWith("ADEMPIERE_JAVA_", StringComparison.Ordinal))
            .ToArray();
        foreach (var key in staleKeys)
        {
            p_properties.Remove(key);
        }
    }

    /// <summary>
    /// Synchronizes and saves the connection info in <c>Adempiere.properties</c> (Java <c>saveIni()</c>).
    /// </summary>
    /// <returns><see langword="true"/> when the Ini file was saved.</returns>
    private bool SaveIni()
    {
        Ini.SetAdempiereHome(m_adempiereHome);
        //	Create Connection
        string? url = null;
        try
        {
            var ccType = Database.DB_ORACLE;
            var cc = CConnection.Get(ccType,
                GetDatabaseServer()!, GetDatabasePort(), GetDatabaseName()!,
                GetDatabaseUser(), GetDatabasePassword());
            cc.SetAppsHost(GetAppsServer());
            //	Java set the JNP (RMI) port; the ASP.NET host uses its HTTP/Kestrel port.
            cc.SetAppsPort(GetAppsServerHttpPort());
            cc.SetConnectionProfile(CConnection.PROFILE_LAN);
            url = cc.ToStringLong();
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, "connection", e);
            return false;
        }

        if (url == null)
        {
            log.Warning("No Connection");
            return false;
        }

        Ini.SetProperty(Ini.P_CONNECTION, url);
        Ini.SaveProperties(false);
        return true;
    }

    /// <summary>
    /// Returns the environment properties (Java package-private <c>getProperties()</c>); declared <c>internal</c> for the
    /// same assembly-wide visibility the Java package gave it.
    /// </summary>
    /// <returns>the properties.</returns>
    internal Properties GetProperties() => p_properties;

    /// <summary>
    /// Returns the ADempiere home from the panel, or from the properties in silent mode (Java <c>getAdempiereHome()</c>).
    /// </summary>
    /// <returns>the ADempiere home path, or <see langword="null"/>.</returns>
    public string? GetAdempiereHome()
    {
        return p_panel != null
            ? p_panel.fAdempiereHome.Text
            : p_properties.Get(ADEMPIERE_HOME);
    }

    /// <summary>
    /// Sets the ADempiere home on the panel, or in the properties in silent mode (Java <c>setAdempiereHome(String)</c>).
    /// </summary>
    /// <param name="adempiereHome">the ADempiere home path.</param>
    public void SetAdempiereHome(string? adempiereHome)
    {
        if (p_panel != null)
        {
            p_panel.fAdempiereHome.Text = adempiereHome ?? string.Empty;
        }
        else
        {
            UpdateProperty(ADEMPIERE_HOME, adempiereHome);
        }
    }

    /// <summary>
    /// Returns the keystore password from the panel (Java <c>getKeyStore()</c>).
    /// </summary>
    /// <returns>the keystore password; <c>""</c> when the field is empty.</returns>
    public string GetKeyStore()
    {
        //	WinForms' TextBox has no null buffer (Java's getPassword() returns null only for a null document), so the
        //	Java null branch is unreachable; the real text is returned exactly as CPassword documents.
        return p_panel!.fKeyStore.Text;
    }

    /// <summary>
    /// Sets the keystore password on the panel, or in the properties in silent mode (Java <c>setKeyStore(String)</c>).
    /// </summary>
    /// <param name="password">the password.</param>
    public void SetKeyStore(string? password)
    {
        if (p_panel != null)
        {
            p_panel.fKeyStore.Text = password ?? string.Empty;
        }
        else
        {
            UpdateProperty(ADEMPIERE_KEYSTOREPASS, password);
        }
    }

    /**************************************************************************
     * .NET Runtime Settings
     *************************************************************************/

    /// <summary>
    /// Fills the .NET runtime defaults: <c>DOTNET_ROOT</c> and the required runtime version. .NET replacement for Java's
    /// <c>initJava()</c>/<c>initJava(int)</c> (and the removed <c>ConfigVM*</c>.<c>init</c> classes): the default root is the
    /// <c>DOTNET_ROOT</c> environment variable, else <c>&lt;ProgramFiles&gt;\dotnet</c>, else the directory of the runtime
    /// executing this process (<see cref="RuntimeEnvironment.GetRuntimeDirectory"/>); the default version is
    /// <see cref="DEFAULT_DOTNET_VERSION"/>.
    /// </summary>
    public void InitDotNet()
    {
        SetDotNetRoot(GetDefaultDotNetRoot());
        if (string.IsNullOrWhiteSpace(p_properties.Get(ADEMPIERE_DOTNET_VERSION)))
        {
            SetDotNetVersion(DEFAULT_DOTNET_VERSION);
        }
    }

    /// <summary>
    /// Tests the .NET runtime configuration: the root must contain <c>dotnet.exe</c> (<c>dotnet</c> on Unix) and the
    /// required version must be 8.x or newer. .NET replacement for Java's <c>testJava()</c>; same contract, it returns the
    /// error message or <see langword="null"/>.
    /// </summary>
    /// <returns>the error message, or <see langword="null"/> when the test passed.</returns>
    public string? TestDotNet()
    {
        //	Java testJava(): the registered Config class owns the check. The .NET build has a single runtime type, and the
        //	registry keeps Java's shape (m_javaConfig[index]) so the delegation is the same.
        var index = 0;
        if (index < 0 || index >= m_javaConfig.Length)
        {
            return "DotNetType Index invalid: " + index;
        }

        if (m_javaConfig[index] == null)
        {
            return "DotNetType Config class missing: " + index;
        }

        return m_javaConfig[index]!.Test();
    }

    /// <summary>
    /// Returns the .NET installation root from the panel, or from the properties in silent mode. .NET replacement for
    /// Java's <c>getJavaHome()</c>.
    /// </summary>
    /// <returns>the root folder, or <see langword="null"/>.</returns>
    public string? GetDotNetRoot()
    {
        return p_panel != null
            ? p_panel.fDotNetRoot.Text
            : p_properties.Get(DOTNET_ROOT);
    }

    /// <summary>
    /// Sets the .NET installation root on the panel, or in the properties in silent mode. .NET replacement for Java's
    /// <c>setJavaHome(String)</c>.
    /// </summary>
    /// <param name="dotNetRoot">the root folder.</param>
    public void SetDotNetRoot(string? dotNetRoot)
    {
        if (p_panel != null)
        {
            p_panel.fDotNetRoot.Text = dotNetRoot ?? string.Empty;
        }
        else
        {
            UpdateProperty(DOTNET_ROOT, dotNetRoot);
        }
    }

    /// <summary>
    /// Returns the required .NET runtime version (property-backed; Java's <c>getJavaType()</c> returned the VM type from a
    /// combo box, but the panel now has no version field). Defaults to <see cref="DEFAULT_DOTNET_VERSION"/>.
    /// </summary>
    /// <returns>the version, e.g. <c>"8.0"</c>.</returns>
    public string GetDotNetVersion()
    {
        var version = p_properties.Get(ADEMPIERE_DOTNET_VERSION);
        return string.IsNullOrWhiteSpace(version) ? DEFAULT_DOTNET_VERSION : version;
    }

    /// <summary>
    /// Sets the required .NET runtime version. .NET replacement for Java's <c>setJavaType(String)</c>: the version is
    /// property-backed because the panel contract has no version field.
    /// </summary>
    /// <param name="dotNetVersion">the version, e.g. <c>"8.0"</c>.</param>
    public void SetDotNetVersion(string? dotNetVersion)
    {
        UpdateProperty(ADEMPIERE_DOTNET_VERSION, dotNetVersion);
    }

    /// <summary>
    /// Resolves the default .NET installation root: the <c>DOTNET_ROOT</c> environment variable, else
    /// <c>&lt;ProgramFiles&gt;\dotnet</c> when it exists, else the directory of the runtime executing this process
    /// (<see cref="RuntimeEnvironment.GetRuntimeDirectory"/>, the closest .NET counterpart of Java's
    /// <c>System.getProperty("java.home")</c>).
    /// </summary>
    /// <returns>the default root folder.</returns>
    private static string GetDefaultDotNetRoot()
    {
        var environmentRoot = Environment.GetEnvironmentVariable(DOTNET_ROOT);
        if (!string.IsNullOrWhiteSpace(environmentRoot))
        {
            return environmentRoot;
        }

        var programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        if (!string.IsNullOrWhiteSpace(programFiles))
        {
            var installRoot = Path.Combine(programFiles, "dotnet");
            if (Directory.Exists(installRoot))
            {
                return installRoot;
            }
        }

        return RuntimeEnvironment.GetRuntimeDirectory()
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
    }

    /// <summary>
    /// The runtime host inside a .NET root (<c>dotnet.exe</c> on Windows, <c>dotnet</c> elsewhere). Java used the same
    /// construction for <c>JAVA_HOME/bin/java</c>.
    /// </summary>
    /// <param name="dotNetRoot">the .NET installation root.</param>
    /// <returns>the full path of the runtime host.</returns>
    private static string GetDotNetExecutable(string dotNetRoot)
        => Path.Combine(dotNetRoot, OperatingSystem.IsWindows() ? "dotnet.exe" : "dotnet");

    /// <summary>
    /// Parses the major version out of <see cref="ADEMPIERE_DOTNET_VERSION"/> (<c>"8"</c>, <c>"8.0"</c>, <c>"8.0.404"</c>,
    /// <c>"v8.0"</c>). Java parsed its JVM version out of the home path with <c>String.contains</c>; the .NET
    /// configuration carries an explicit version string instead.
    /// </summary>
    /// <param name="version">the configured version text.</param>
    /// <param name="majorVersion">the parsed major version.</param>
    /// <returns><see langword="true"/> when a major version was parsed.</returns>
    private static bool TryParseDotNetMajorVersion(string version, out int majorVersion)
    {
        majorVersion = 0;
        if (string.IsNullOrWhiteSpace(version))
        {
            return false;
        }

        var majorText = version.Trim().TrimStart('v', 'V');
        var separator = majorText.IndexOf('.');
        if (separator >= 0)
        {
            majorText = majorText[..separator];
        }

        return int.TryParse(majorText, NumberStyles.Integer, CultureInfo.InvariantCulture, out majorVersion);
    }

    /**************************************************************************
     * Apps Server Settings (ASP.NET Core / Kestrel)
     *************************************************************************/

    /// <summary>
    /// The only application host: ASP.NET Core (Kestrel, self-hosted). Port-only constant replacing Java's J2EE server
    /// values <c>APPSTYPE_TOMCAT</c>/<c>APPSTYPE_JETTY</c>/<c>APPSTYPE_WILDFLY</c>.
    /// </summary>
    public const string APPS_TYPE_ASPNET = "aspnet";

    /// <summary>
    /// Application-host types (Java <c>APPSTYPE</c>). ASP.NET Core is the only supported host now that the J2EE
    /// application server was removed.
    /// </summary>
    public static string[] APPS_TYPE = [APPS_TYPE_ASPNET];

    /// <summary>Default HTTP port (Kestrel), replacing the Java web-port defaults of the container configs.</summary>
    internal const int DefaultHttpPort = DEFAULT_HTTP_PORT;

    /// <summary>Default HTTPS port (Kestrel), replacing the Java SSL-port defaults of the container configs.</summary>
    internal const int DefaultHttpsPort = DEFAULT_HTTPS_PORT;

    /// <summary>
    /// Initializes the ASP.NET host defaults (Java <c>initAppsServer()</c>): the host type is
    /// <see cref="APPS_TYPE_ASPNET"/>, the published app folder defaults below ADEMPIERE_HOME, the Kestrel ports are
    /// 8080/8443 and <see cref="ASPNETCORE_URLS"/> is derived from them.
    /// </summary>
    public void InitAppsServer()
    {
        var index = p_panel != null ? p_panel.fAppsType.SelectedIndex : SetAppsServerType(p_properties.Get(ADEMPIERE_APPS_TYPE));
        InitAppsServer(index);
    }

    /// <summary>Initializes the ASP.NET host defaults for a type index (Java <c>initAppsServer(int)</c>).</summary>
    /// <param name="index">the application-host type index (0 = ASP.NET).</param>
    private void InitAppsServer(int index)
    {
        if (index < 0 || index >= APPS_TYPE.Length)
        {
            log.Warning("AppsServerType Index invalid: " + index);
        }
        else if (p_panel != null && p_panel.fAppsType.SelectedIndex != index)
        {
            p_panel.fAppsType.SelectedIndex = index;
        }

        //	Application host type (Java selected a container class from APPSTYPE; only ASP.NET remains).
        if (p_panel != null)
        {
            p_panel.fAppsType.SelectedIndex = 0;
        }
        else
        {
            p_properties.SetProperty(ADEMPIERE_APPS_TYPE, APPS_TYPE_ASPNET);
        }

        //	Published ASP.NET app folder (Java's container configs pointed at an external server install and a WAR/EAR
        //	deployment directory; a self-hosted ASP.NET app is published into the installation tree). The panel seeds the
        //	field with "." like Java's fServerDir, so "." counts as "not chosen yet".
        var appsDir = GetAppsServerDir();
        if (string.IsNullOrWhiteSpace(appsDir) || appsDir == ".")
        {
            var adempiereHome = GetAdempiereHome();
            SetAppsServerDir(string.IsNullOrWhiteSpace(adempiereHome) ? "." : Path.Combine(adempiereHome, DEFAULT_APPS_FOLDER));
        }

        //	Kestrel ports and the binding URLs derived from them.
        SetAppsServerHttpPort(DefaultHttpPort.ToString(CultureInfo.InvariantCulture));
        SetAppsServerHttpsPort(DefaultHttpsPort.ToString(CultureInfo.InvariantCulture));
        p_properties.SetProperty(ASPNETCORE_URLS, GetAppsServerUrls());
    }

    /// <summary>
    /// Tests the ASP.NET host configuration (Java <c>testAppsServer()</c>, which delegated to the Tomcat/Jetty/WildFly
    /// <c>Config</c> classes): the host must resolve, the published app folder must contain the server assembly, and the
    /// Kestrel HTTP/HTTPS ports must be free.
    /// </summary>
    /// <returns>the error message, or <see langword="null"/> when the test passed.</returns>
    public string? TestAppsServer()
    {
        //	Java testAppsServer(): the registered Config class owns the check (it was the Tomcat/Jetty/WildFly instance; the
        //	.NET build has the single ConfigAspNet).
        var index = p_panel != null
            ? p_panel.fAppsType.SelectedIndex
            : SetAppsServerType(p_properties.Get(ADEMPIERE_APPS_TYPE));
        if (index < 0 || index >= APPS_TYPE.Length)
        {
            return "AppsServerType Index invalid: " + index;
        }

        if (m_appsConfig == null)
        {
            return "AppsServerType Config class missing: " + index;
        }

        return m_appsConfig.Test();
    }

    /// <summary>
    /// Sets the application-host type and returns its index (Java <c>setAppsServerType(String)</c>).
    /// </summary>
    /// <param name="appsType">the application-host type (<see cref="APPS_TYPE_ASPNET"/>).</param>
    /// <returns>the selected index.</returns>
    public int SetAppsServerType(string? appsType)
    {
        var index = -1;
        for (var i = 0; i < APPS_TYPE.Length; i++)
        {
            if (APPS_TYPE[i].Equals(appsType, StringComparison.Ordinal))
            {
                index = i;
                break;
            }
        }

        if (index == -1)
        {
            index = 0;
            log.Warning("Invalid AppsType=" + appsType);
        }

        if (p_panel != null)
        {
            p_panel.fAppsType.SelectedIndex = index;
        }
        else
        {
            UpdateProperty(ADEMPIERE_APPS_TYPE, appsType);
        }

        return index;
    }

    /// <summary>
    /// Returns the application-host type (Java <c>getAppsServerType()</c>).
    /// </summary>
    /// <returns>the application-host type.</returns>
    public string? GetAppsServerType()
    {
        return p_panel != null
            ? p_panel.fAppsType.SelectedItem as string
            : p_properties.Get(ADEMPIERE_APPS_TYPE);
    }

    /// <summary>
    /// Returns the ASP.NET host name (Java <c>getAppsServer()</c>).
    /// </summary>
    /// <returns>the host name.</returns>
    public string? GetAppsServer()
    {
        return p_panel != null
            ? p_panel.fAppsServer.Text
            : p_properties.Get(ADEMPIERE_APPS_SERVER);
    }

    /// <summary>
    /// Sets the ASP.NET host name (Java <c>setAppsServer(String)</c>).
    /// </summary>
    /// <param name="appsServer">the host name.</param>
    public void SetAppsServer(string? appsServer)
    {
        if (p_panel != null)
        {
            p_panel.fAppsServer.Text = appsServer ?? string.Empty;
        }
        else
        {
            UpdateProperty(ADEMPIERE_APPS_SERVER, appsServer);
        }
    }

    /// <summary>
    /// Returns the published ASP.NET app folder (Java <c>getAppsServerDir()</c>; no WAR/EAR deployment directory any more).
    /// </summary>
    /// <returns>the published app folder.</returns>
    public string? GetAppsServerDir()
    {
        return p_panel != null
            ? p_panel.fAppsDir.Text
            : p_properties.Get(ADEMPIERE_APPS_PATH);
    }

    /// <summary>
    /// Sets the published ASP.NET app folder (Java <c>setAppsServerDir(String)</c>).
    /// </summary>
    /// <param name="appsServerDir">the published app folder.</param>
    public void SetAppsServerDir(string? appsServerDir)
    {
        if (p_panel != null)
        {
            p_panel.fAppsDir.Text = appsServerDir ?? string.Empty;
        }
        else
        {
            UpdateProperty(ADEMPIERE_APPS_PATH, appsServerDir);
        }
    }

    /// <summary>
    /// Enables or disables the published-app-folder entry (Java <c>setAppsServerDir(boolean)</c>).
    /// </summary>
    /// <param name="enable">whether the field is enabled.</param>
    public void SetAppsServerDir(bool enable)
    {
        if (p_panel != null)
        {
            p_panel.fAppsDir.Enabled = enable;
            //	Java kept its browse button in a comment here as well.
        }
    }

    /// <summary>
    /// Returns the Kestrel HTTP port (ASP.NET replacement for Java's <c>getAppsServerWebPort()</c>); an unset or unparsable
    /// value falls back to the default 8080 (Java reset it to <c>"0"</c>, which is never a valid Kestrel port).
    /// </summary>
    /// <returns>the port.</returns>
    public int GetAppsServerHttpPort()
    {
        var port = p_panel != null
            ? p_panel.fHttpPort.Text
            : p_properties.Get(ADEMPIERE_HTTP_PORT);
        if (!string.IsNullOrWhiteSpace(port)
            && int.TryParse(port, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsedPort)
            && parsedPort is > IPEndPoint.MinPort and <= IPEndPoint.MaxPort)
        {
            return parsedPort;
        }

        SetAppsServerHttpPort(DefaultHttpPort.ToString(CultureInfo.InvariantCulture));
        return DefaultHttpPort;
    }

    /// <summary>
    /// Sets the Kestrel HTTP port (ASP.NET replacement for Java's <c>setAppsServerWebPort(String)</c>).
    /// </summary>
    /// <param name="appsServerHttpPort">the port.</param>
    public void SetAppsServerHttpPort(string? appsServerHttpPort)
    {
        if (p_panel != null)
        {
            p_panel.fHttpPort.Text = appsServerHttpPort ?? string.Empty;
        }
        else
        {
            UpdateProperty(ADEMPIERE_HTTP_PORT, appsServerHttpPort);
        }
    }

    /// <summary>
    /// Enables or disables the HTTP port entry (ASP.NET replacement for Java's <c>setAppsServerWebPort(boolean)</c>).
    /// </summary>
    /// <param name="enable">whether the field is enabled.</param>
    public void SetAppsServerHttpPort(bool enable)
    {
        if (p_panel != null)
        {
            p_panel.fHttpPort.Enabled = enable;
        }
    }

    /// <summary>
    /// Returns the Kestrel HTTPS port (ASP.NET replacement for Java's <c>getAppsServerSSLPort()</c>); an unset or unparsable
    /// value falls back to the default 8443 (Java reset it to <c>"0"</c>, which is never a valid Kestrel port).
    /// </summary>
    /// <returns>the port.</returns>
    public int GetAppsServerHttpsPort()
    {
        var port = p_panel != null
            ? p_panel.fHttpsPort.Text
            : p_properties.Get(ADEMPIERE_HTTPS_PORT);
        if (!string.IsNullOrWhiteSpace(port)
            && int.TryParse(port, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsedPort)
            && parsedPort is > IPEndPoint.MinPort and <= IPEndPoint.MaxPort)
        {
            return parsedPort;
        }

        SetAppsServerHttpsPort(DefaultHttpsPort.ToString(CultureInfo.InvariantCulture));
        return DefaultHttpsPort;
    }

    /// <summary>
    /// Sets the Kestrel HTTPS port (ASP.NET replacement for Java's <c>setAppsServerSSLPort(String)</c>).
    /// </summary>
    /// <param name="appsServerHttpsPort">the port.</param>
    public void SetAppsServerHttpsPort(string? appsServerHttpsPort)
    {
        if (p_panel != null)
        {
            p_panel.fHttpsPort.Text = appsServerHttpsPort ?? string.Empty;
        }
        else
        {
            UpdateProperty(ADEMPIERE_HTTPS_PORT, appsServerHttpsPort);
        }
    }

    /// <summary>
    /// Enables or disables the HTTPS port entry (ASP.NET replacement for Java's <c>setAppsServerSSLPort(boolean)</c>).
    /// </summary>
    /// <param name="enable">whether the field is enabled.</param>
    public void SetAppsServerHttpsPort(bool enable)
    {
        if (p_panel != null)
        {
            p_panel.fHttpsPort.Enabled = enable;
        }
    }

    /// <summary>
    /// Returns Kestrel's binding URL list for the configured ports, in the wildcard form Kestrel accepts and the setup
    /// writes to <see cref="ASPNETCORE_URLS"/>: <c>http://+:{httpPort};https://+:{httpsPort}</c>. Port-only replacement for
    /// Java's JNP/web/SSL port properties (Kestrel replaces the RMI/JNDI endpoints of the J2EE server).
    /// </summary>
    /// <returns>the <c>ASPNETCORE_URLS</c> value.</returns>
    public string GetAppsServerUrls()
        => "http://+:" + GetAppsServerHttpPort().ToString(CultureInfo.InvariantCulture)
           + ";https://+:" + GetAppsServerHttpsPort().ToString(CultureInfo.InvariantCulture);

    /// <summary>
    /// Finds the published ASP.NET server assembly inside the app folder: one of <see cref="AppsServerAssemblyNames"/>, or
    /// the assembly named by a <c>*.deps.json</c> file. Used by <see cref="TestAppsServer"/> and by the deployment step,
    /// which logs the Kestrel start command <c>dotnet &lt;app&gt;\&lt;name&gt;.dll</c>.
    /// </summary>
    /// <param name="appDirectory">the published app folder (<see cref="ADEMPIERE_APPS_PATH"/>).</param>
    /// <returns>the full path of the server assembly, or <see langword="null"/> when the folder has none.</returns>
    internal static string? FindAppsServerAssembly(string? appDirectory)
    {
        if (string.IsNullOrWhiteSpace(appDirectory) || !Directory.Exists(appDirectory))
        {
            return null;
        }

        foreach (var assemblyName in AppsServerAssemblyNames)
        {
            var assemblyPath = Path.Combine(appDirectory, assemblyName);
            if (File.Exists(assemblyPath))
            {
                return Path.GetFullPath(assemblyPath);
            }
        }

        try
        {
            foreach (var depsFile in Directory.EnumerateFiles(appDirectory, "*.deps.json"))
            {
                var depsName = Path.GetFileName(depsFile);
                var assemblyPath = Path.Combine(appDirectory, depsName[..^".deps.json".Length] + ".dll");
                if (File.Exists(assemblyPath))
                {
                    return Path.GetFullPath(assemblyPath);
                }
            }
        }
        catch (Exception e)
        {
            log.Warning("Cannot inspect ASP.NET app folder " + appDirectory + " - " + e.Message);
        }

        return null;
    }

    /**************************************************************************
     * Database Settings
     *************************************************************************/

    /// <summary>Database types (Java <c>DBTYPE</c>).</summary>
    public static string[] DBTYPE =
    [
        Database.DB_ORACLE,
        Database.DB_ORACLE + "XE",
        Database.DB_POSTGRESQL,
    ];

    /// <summary>.NET runtime configurations (Java <c>m_javaConfig</c>: one entry per JVM type; the .NET build has one).</summary>
    private readonly Config?[] m_javaConfig;

    /// <summary>Application-host configuration (Java <c>m_appsConfig</c>: the selected J2EE container; here <see cref="ConfigAspNet"/>).</summary>
    private readonly Config? m_appsConfig;

    /// <summary>Database configurations (Java <c>m_databaseConfig</c>; its MySQL/MariaDB entries were dropped at the
    /// user's request, so the array aligns one-to-one with <see cref="DBTYPE"/>).</summary>
    private readonly Config?[] m_databaseConfig;

    /// <summary>
    /// Initializes the database defaults for the selected panel type (Java <c>initDatabase(String selected)</c>).
    /// </summary>
    /// <param name="selected">the selected database/connection name.</param>
    public void InitDatabase(string? selected)
    {
        var index = p_panel != null ? p_panel.fDatabaseType.SelectedIndex : 0;
        InitDatabase(selected, index);
    }

    /// <summary>Initializes the database defaults for a type index (Java <c>initDatabase(String, int)</c>).</summary>
    /// <param name="selected">the selected database/connection name.</param>
    /// <param name="index">the database type index.</param>
    private void InitDatabase(string? selected, int index)
    {
        if (index < 0 || index >= DBTYPE.Length)
        {
            log.Warning("DatabaseType Index invalid: " + index);
        }
        else if (m_databaseConfig[index] == null)
        {
            log.Warning("DatabaseType Config missing: " + DBTYPE[index]);
            if (p_panel != null)
            {
                p_panel.fDatabaseType.SelectedIndex = 0;
            }
        }
        else
        {
            m_databaseConfig[index]!.Init();

            if (p_panel != null)
            {
                var databases = m_databaseConfig[index]!.DiscoverDatabases(selected);
                p_panel.fDatabaseDiscovered.SetModel(databases);
                p_panel.fDatabaseDiscovered.Enabled = databases.Length != 0;
                if (databases.Length > 0)
                {
                    p_panel.fDatabaseName.Text = databases[0];
                }
            }
        }
    }

    /// <summary>
    /// Tests the database configuration (Java <c>testDatabase()</c>).
    /// </summary>
    /// <returns>the error message, or <see langword="null"/> when the test passed.</returns>
    public string? TestDatabase()
    {
        var index = p_panel != null
            ? p_panel.fDatabaseType.SelectedIndex
            : SetDatabaseType(p_properties.Get(ADEMPIERE_DB_TYPE));
        if (index < 0 || index >= DBTYPE.Length)
        {
            return "DatabaseType Index invalid: " + index;
        }

        if (m_databaseConfig[index] == null)
        {
            return "DatabaseType Config class missing: " + index;
        }

        return m_databaseConfig[index]!.Test();
    }

    /// <summary>
    /// Sets the database type and returns its index (Java <c>setDatabaseType(String)</c>; the match ignores case).
    /// </summary>
    /// <param name="databaseType">the database type.</param>
    /// <returns>the selected index.</returns>
    public int SetDatabaseType(string? databaseType)
    {
        var index = -1;
        for (var i = 0; i < DBTYPE.Length; i++)
        {
            if (DBTYPE[i].Equals(databaseType, StringComparison.OrdinalIgnoreCase))
            {
                databaseType = DBTYPE[i];
                index = i;
                break;
            }
        }

        if (index == -1)
        {
            index = 0;
            log.Warning("Invalid DatabaseType=" + databaseType);
        }

        if (p_panel != null)
        {
            p_panel.fDatabaseType.SelectedIndex = index;
        }
        else
        {
            UpdateProperty(ADEMPIERE_DB_TYPE, databaseType);
        }

        return index;
    }

    /// <summary>
    /// Returns the selected database type (Java <c>getDatabaseType()</c>).
    /// </summary>
    /// <returns>the database type.</returns>
    public string? GetDatabaseType()
    {
        return p_panel != null
            ? p_panel.fDatabaseType.SelectedItem as string
            : p_properties.Get(ADEMPIERE_DB_TYPE);
    }

    /// <summary>
    /// Sets the mail encryption type and returns its index (Java <c>setEncryptionType(String)</c>).
    /// </summary>
    /// <param name="encryptionType">the encryption type.</param>
    /// <returns>the selected index.</returns>
    public int SetEncryptionType(string? encryptionType)
    {
        var index = -1;
        for (var i = 0; i < ENCRYPTIONTYPE.Length; i++)
        {
            if (ENCRYPTIONTYPE[i].Equals(encryptionType, StringComparison.Ordinal))
            {
                index = i;
                break;
            }
        }

        if (index == -1)
        {
            index = 0;
            log.Warning("Invalid EncryptionType=" + encryptionType);
        }

        if (p_panel != null)
        {
            p_panel.fEncryptionType.SelectedIndex = index;
        }
        else
        {
            UpdateProperty(ADEMPIERE_MAIL_ET, encryptionType);
        }

        return index;
    }

    /// <summary>
    /// Returns the mail encryption type (Java <c>getEncryptionType()</c>).
    /// </summary>
    /// <returns>the encryption type.</returns>
    public string? GetEncryptionType()
    {
        return p_panel != null
            ? p_panel.fEncryptionType.SelectedItem as string
            : p_properties.Get(ADEMPIERE_MAIL_ET);
    }

    /// <summary>
    /// Sets the mail protocol and returns its index (Java <c>setProtocol(String)</c>).
    /// </summary>
    /// <param name="protocol">the protocol.</param>
    /// <returns>the selected index.</returns>
    public int SetProtocol(string? protocol)
    {
        var index = -1;
        for (var i = 0; i < EMAIL_PROTOCOL.Length; i++)
        {
            if (EMAIL_PROTOCOL[i].Equals(protocol, StringComparison.Ordinal))
            {
                index = i;
                break;
            }
        }

        if (index == -1)
        {
            index = 0;
            log.Warning("Invalid Protocol=" + protocol);
        }

        if (p_panel != null)
        {
            p_panel.fMailProtocol.SelectedIndex = index;
        }
        else
        {
            UpdateProperty(ADEMPIERE_MAIL_PT, protocol);
        }

        return index;
    }

    /// <summary>
    /// Returns the mail protocol (Java <c>getProtocol()</c>).
    /// </summary>
    /// <returns>the protocol.</returns>
    public string? GetProtocol()
    {
        return p_panel != null
            ? p_panel.fMailProtocol.SelectedItem as string
            : p_properties.Get(ADEMPIERE_MAIL_PT);
    }

    /// <summary>
    /// Sets the mail authentication mechanism and returns its index (Java <c>setAuthMechanism(String)</c>).
    /// </summary>
    /// <param name="authMechanism">the authentication mechanism.</param>
    /// <returns>the selected index.</returns>
    public int SetAuthMechanism(string? authMechanism)
    {
        var index = -1;
        for (var i = 0; i < AUTHMECHANISMS.Length; i++)
        {
            if (AUTHMECHANISMS[i].Equals(authMechanism, StringComparison.Ordinal))
            {
                index = i;
                break;
            }
        }

        if (index == -1)
        {
            index = 0;
            log.Warning("Invalid AuthenticationMechanism=" + authMechanism);
        }

        if (p_panel != null)
        {
            p_panel.fAuthMechanism.SelectedIndex = index;
        }
        else
        {
            UpdateProperty(ADEMPIERE_MAIL_AM, authMechanism);
        }

        return index;
    }

    /// <summary>
    /// Returns the mail authentication mechanism (Java <c>getAuthMechanism()</c>).
    /// </summary>
    /// <returns>the authentication mechanism.</returns>
    public string? GetAuthMechanism()
    {
        return p_panel != null
            ? p_panel.fAuthMechanism.SelectedItem as string
            : p_properties.Get(ADEMPIERE_MAIL_AM);
    }

    /// <summary>
    /// Returns the discovered database (Java <c>getDatabaseDiscovered()</c>; Java dereferences the panel without a null
    /// check, which the port keeps).
    /// </summary>
    /// <returns>the selected discovered database.</returns>
    public string? GetDatabaseDiscovered() => p_panel!.fDatabaseDiscovered.SelectedItem as string;

    /// <summary>
    /// Sets the discovered database (Java <c>setDatabaseDiscovered(String)</c>).
    /// </summary>
    /// <param name="databaseDiscovered">the discovered database.</param>
    public void SetDatabaseDiscovered(string? databaseDiscovered)
    {
        if (p_panel != null)
        {
            p_panel.fDatabaseDiscovered.SetSelectedItem(databaseDiscovered);
        }
    }

    /// <summary>
    /// Returns the database name (Java <c>getDatabaseName()</c>).
    /// </summary>
    /// <returns>the database name.</returns>
    public string? GetDatabaseName()
    {
        return p_panel != null
            ? p_panel.fDatabaseName.Text
            : p_properties.Get(ADEMPIERE_DB_NAME);
    }

    /// <summary>
    /// Sets the database name (Java <c>setDatabaseName(String)</c>).
    /// </summary>
    /// <param name="databaseName">the database name.</param>
    public void SetDatabaseName(string? databaseName)
    {
        if (p_panel != null)
        {
            p_panel.fDatabaseName.Text = databaseName ?? string.Empty;
        }
        else
        {
            UpdateProperty(ADEMPIERE_DB_NAME, databaseName);
        }
    }

    /// <summary>
    /// Returns the database user password (Java <c>getDatabasePassword()</c>).
    /// </summary>
    /// <returns>the password (never <see langword="null"/>, Java returns <c>""</c>).</returns>
    public string GetDatabasePassword()
    {
        if (p_panel != null)
        {
            //	Java: char[] pw = fDatabasePassword.getPassword(); if (pw != null) return new String(pw); return "";
            //	WinForms' TextBox text is never null, so the Java null branch is unreachable.
            return p_panel.fDatabasePassword.Text;
        }

        return p_properties.Get(ADEMPIERE_DB_PASSWORD) ?? string.Empty;
    }

    /// <summary>
    /// Sets the database user password (Java <c>setDatabasePassword(String)</c>).
    /// </summary>
    /// <param name="databasePassword">the password.</param>
    public void SetDatabasePassword(string? databasePassword)
    {
        if (p_panel != null)
        {
            p_panel.fDatabasePassword.Text = databasePassword ?? string.Empty;
        }
        else
        {
            UpdateProperty(ADEMPIERE_DB_PASSWORD, databasePassword);
        }
    }

    /// <summary>
    /// Returns the database port (Java <c>getDatabasePort()</c>); an unparsable value is reset to <c>"0"</c>.
    /// </summary>
    /// <returns>the port, or 0.</returns>
    public int GetDatabasePort()
    {
        var port = p_panel != null
            ? p_panel.fDatabasePort.Text
            : p_properties.Get(ADEMPIERE_DB_PORT);
        try
        {
            return int.Parse(port!, CultureInfo.InvariantCulture);
        }
        catch (Exception)
        {
            //	Java: empty catch (Exception) - the value is reset and 0 returned.
            SetDatabasePort("0");
        }

        return 0;
    }

    /// <summary>
    /// Sets the database port (Java <c>setDatabasePort(String)</c>).
    /// </summary>
    /// <param name="databasePort">the port.</param>
    public void SetDatabasePort(string? databasePort)
    {
        if (p_panel != null)
        {
            p_panel.fDatabasePort.Text = databasePort ?? string.Empty;
        }
        else
        {
            UpdateProperty(ADEMPIERE_DB_PORT, databasePort);
        }
    }

    /// <summary>
    /// Returns the database server (Java <c>getDatabaseServer()</c>).
    /// </summary>
    /// <returns>the database server.</returns>
    public string? GetDatabaseServer()
    {
        return p_panel != null
            ? p_panel.fDatabaseServer.Text
            : p_properties.Get(ADEMPIERE_DB_SERVER);
    }

    /// <summary>
    /// Sets the database server (Java <c>setDatabaseServer(String)</c>).
    /// </summary>
    /// <param name="databaseServer">the database server.</param>
    public void SetDatabaseServer(string? databaseServer)
    {
        if (p_panel != null)
        {
            p_panel.fDatabaseServer.Text = databaseServer ?? string.Empty;
        }
        else
        {
            UpdateProperty(ADEMPIERE_DB_SERVER, databaseServer);
        }
    }

    /// <summary>
    /// Returns the database system password (Java <c>getDatabaseSystemPassword()</c>).
    /// </summary>
    /// <returns>the password (never <see langword="null"/>, Java returns <c>""</c>).</returns>
    public string GetDatabaseSystemPassword()
    {
        if (p_panel != null)
        {
            //	Java: char[] pw = fSystemPassword.getPassword(); if (pw != null) return new String(pw); return "";
            //	WinForms' TextBox text is never null, so the Java null branch is unreachable.
            return p_panel.fSystemPassword.Text;
        }

        return p_properties.Get(ADEMPIERE_DB_SYSTEM) ?? string.Empty;
    }

    /// <summary>
    /// Sets the database system password (Java <c>setDatabaseSystemPassword(String)</c>).
    /// </summary>
    /// <param name="databaseSystemPassword">the password.</param>
    public void SetDatabaseSystemPassword(string? databaseSystemPassword)
    {
        if (p_panel != null)
        {
            p_panel.fSystemPassword.Text = databaseSystemPassword ?? string.Empty;
        }
        else
        {
            UpdateProperty(ADEMPIERE_DB_SYSTEM, databaseSystemPassword);
        }
    }

    /// <summary>
    /// Enables or disables the database system password entry (Java
    /// <c>setDatabaseSystemPassword(boolean)</c>).
    /// </summary>
    /// <param name="enable">whether the field is enabled.</param>
    public void SetDatabaseSystemPassword(bool enable)
    {
        if (p_panel != null)
        {
            p_panel.fSystemPassword.Enabled = enable;
        }
    }

    /// <summary>
    /// Returns the database user (Java <c>getDatabaseUser()</c>).
    /// </summary>
    /// <returns>the database user.</returns>
    public string? GetDatabaseUser()
    {
        return p_panel != null
            ? p_panel.fDatabaseUser.Text
            : p_properties.Get(ADEMPIERE_DB_USER);
    }

    /// <summary>
    /// Sets the database user (Java <c>setDatabaseUser(String)</c>).
    /// </summary>
    /// <param name="databaseUser">the database user.</param>
    public void SetDatabaseUser(string? databaseUser)
    {
        if (p_panel != null)
        {
            p_panel.fDatabaseUser.Text = databaseUser ?? string.Empty;
        }
        else
        {
            UpdateProperty(ADEMPIERE_DB_USER, databaseUser);
        }
    }

    /// <summary>
    /// Resolves a host name the way Java's <c>InetAddress.getByName(server).getHostName()</c> does
    /// (<c>InetAddress</c> → <see cref="Dns"/> substitution documented on the type).
    /// </summary>
    /// <param name="server">the server name.</param>
    /// <returns>the resolved host name.</returns>
    private static string ResolveHostName(string server) => Dns.GetHostEntry(server).HostName;

    /**************************************************************************
     * Mail Settings (FR [ 402 ] tables, unchanged from Java)
     *************************************************************************/

    /// <summary>No encryption (Java <c>ENCRYPTIONTYPE_None</c>).</summary>
    private const string ENCRYPTIONTYPE_None = "None";

    /// <summary>SSL (Java <c>ENCRYPTIONTYPE_SSL</c>).</summary>
    private const string ENCRYPTIONTYPE_SSL = "SSL";

    /// <summary>TLS (Java <c>ENCRYPTIONTYPE_TLS</c>).</summary>
    private const string ENCRYPTIONTYPE_TLS = "TLS";

    /// <summary>STARTTLS (Java <c>ENCRYPTIONTYPE_STARTTLS</c>).</summary>
    private const string ENCRYPTIONTYPE_STARTTLS = "STARTTLS";

    /// <summary>Encryption types (Java <c>ENCRYPTIONTYPE</c>).</summary>
    public static string[] ENCRYPTIONTYPE =
        [ENCRYPTIONTYPE_None, ENCRYPTIONTYPE_SSL, ENCRYPTIONTYPE_TLS, ENCRYPTIONTYPE_STARTTLS];

    /// <summary>Login (Java <c>AUTHMECHANISM_LOGIN</c>).</summary>
    private const string AUTHMECHANISM_LOGIN = "Login";

    /// <summary>Plain (Java <c>AUTHMECHANISM_PLAIN</c>).</summary>
    private const string AUTHMECHANISM_PLAIN = "Plain";

    /// <summary>Digest-MD5 (Java <c>AUTHMECHANISM_DIGEST_MD5</c>).</summary>
    private const string AUTHMECHANISM_DIGEST_MD5 = "Digest-MD5";

    /// <summary>NTLM (Java <c>AUTHMECHANISM_NTLM</c>).</summary>
    private const string AUTHMECHANISM_NTLM = "NTLM";

    /// <summary>OAuth2 (Java <c>AUTHMECHANISM_OAUTH</c>).</summary>
    private const string AUTHMECHANISM_OAUTH = "OAUTH2";

    /// <summary>Authentication mechanisms (Java <c>AUTHMECHANISMS</c>).</summary>
    public static string[] AUTHMECHANISMS =
        [AUTHMECHANISM_LOGIN, AUTHMECHANISM_PLAIN, AUTHMECHANISM_DIGEST_MD5, AUTHMECHANISM_NTLM, AUTHMECHANISM_OAUTH];

    /// <summary>SMTP (Java <c>PROTOCOL_SMTP</c>).</summary>
    private const string PROTOCOL_SMTP = "SMTP";

    /// <summary>IMAP (Java <c>PROTOCOL_IMAP</c>).</summary>
    private const string PROTOCOL_IMAP = "IMAP";

    /// <summary>E-mail protocols (Java <c>EMAIL_PROTOCOL</c>).</summary>
    public static string[] EMAIL_PROTOCOL = [PROTOCOL_SMTP, PROTOCOL_IMAP];
}
