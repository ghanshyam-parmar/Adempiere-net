using System.Data.Common;
using System.Text;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Install;

/// <summary>
/// Base class of every environment-specific configuration check of the setup wizard: a JVM type, an application-server
/// type or a database type. Holds the shared <see cref="ConfigurationData"/>, the logger and the property/UI helpers, and
/// declares the two hooks every concrete configuration implements (<see cref="Init"/> and <see cref="Test"/>).
/// Port of <c>org.compiere.install.Config</c> (155 Java lines, abstract).
/// </summary>
/// <remarks>
/// <para>
/// The class is a line-for-line port: the protected <c>p_data</c> field, the static <c>log</c>, the constructor, the
/// abstract <c>init()</c>/<c>test()</c> hooks, the overridable database discovery, the panel/property helpers,
/// <c>signalOK</c> and <c>getWebStores</c> keep Java's order and bodies. Every concrete configuration
/// (<see cref="ConfigOracle"/>/<see cref="ConfigPostgreSQL"/> for the databases, <see cref="ConfigVMDotNet"/>/
/// <see cref="ConfigAspNet"/> for Java's <c>ConfigVM*</c>/<c>ConfigTomcat</c>/<c>ConfigJetty</c>/<c>ConfigWildfly</c> set)
/// derives from it. Java also has <c>ConfigMySQL</c>/<c>ConfigMariaDB</c>; MySQL/MariaDB were dropped at the user's
/// request.
/// </para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>java.sql.Connection</c> → <see cref="DbConnection"/>; <c>java.sql.Statement</c> → <see cref="DbCommand"/>;
/// <c>java.sql.ResultSet</c> → <see cref="DbDataReader"/>; <c>DB.close(ResultSet, Statement)</c> →
/// <see cref="DB.Close(DbDataReader?, DbCommand?)"/>. The parameterless overload that creates a statement from a
/// <see cref="TransactionConnection"/> is a port-only convenience for the database configurations, which use the
/// ported <see cref="TransactionConnection"/> wrapper instead of a raw connection.</item>
/// <item><c>SPanel</c>-independent UI helpers: <c>org.compiere.swing.CCheckBox</c> → the ported
/// <see cref="CCheckBox"/>; <c>ConfigurationPanel.signalOK</c> keeps its Java signature (the port declares it
/// <c>internal</c>, see <see cref="ConfigurationPanel"/>).</item>
/// <item>The Java class is abstract with package-private <c>init()</c>/<c>test()</c>; C# has no package-private
/// inheritance contract that a derived class can widen, so both are declared <see langword="public"/> abstract here
/// (documented order-compatible deviation).</item>
/// <item><c>ConfigurationData.p_panel</c> is <see langword="null"/> in silent mode, so <see cref="GetPanel"/> returns
/// <see cref="ConfigurationPanel"/>? — the same nullable state Java's <c>null</c> field carries.</item>
/// </list>
/// </remarks>
public abstract class Config
{
    /// <summary>Configuration data (Java <c>protected ConfigurationData p_data</c>).</summary>
    protected ConfigurationData p_data;

    /// <summary>Logger (Java <c>static CLogger log</c>).</summary>
    protected static readonly CLogger log = CLogger.GetCLogger(typeof(Config));

    /// <summary>
    /// Creates a configuration check for <paramref name="data"/> (Java <c>Config(ConfigurationData)</c>).
    /// </summary>
    /// <param name="data">the shared configuration data.</param>
    public Config(ConfigurationData data)
    {
        p_data = data;
    }

    /// <summary>
    /// Initializes the defaults of this configuration into the shared data (Java <c>abstract void init()</c>).
    /// </summary>
    public abstract void Init();

    /// <summary>
    /// Tests the current configuration (Java <c>abstract String test()</c>).
    /// </summary>
    /// <returns>the error message, or <see langword="null"/> when the test passed.</returns>
    public abstract string? Test();

    /// <summary>
    /// Discovers the databases that can be selected for the given connection profile (Java
    /// <c>discoverDatabases(String)</c>). The base implementation returns an empty array; the database configurations
    /// override it. A port-only <see langword="null"/>-tolerant signature because the panel's combo box can hand over a
    /// <see langword="null"/> selection.
    /// </summary>
    /// <param name="selected">the selected connection/profile name.</param>
    /// <returns>the discovered databases.</returns>
    public virtual string[] DiscoverDatabases(string? selected) => [];

    /// <summary>
    /// Returns the real database name for a native connection profile name (Java
    /// <c>getDatabaseName(String)</c>); the base implementation returns the name unchanged.
    /// </summary>
    /// <param name="nativeConnectionName">the native connection/profile name.</param>
    /// <returns>the database name.</returns>
    public virtual string? GetDatabaseName(string? nativeConnectionName) => nativeConnectionName;

    /// <summary>
    /// Returns the configuration panel, or <see langword="null"/> in silent mode (Java <c>protected getPanel()</c>).
    /// </summary>
    /// <returns>the panel, or <see langword="null"/>.</returns>
    protected ConfigurationPanel? GetPanel() => p_data.p_panel;

    /// <summary>
    /// Stores a configuration property in the shared environment properties (Java
    /// <c>protected setProperty(String, String)</c>).
    /// </summary>
    /// <param name="key">the property key.</param>
    /// <param name="value">the value (Java's <c>java.util.Properties.setProperty</c> rejects a null value).</param>
    protected void SetProperty(string key, string value) => p_data.p_properties.SetProperty(key, value);

    /// <summary>
    /// Reads a configuration property, returning <c>""</c> when it is missing (Java
    /// <c>protected getProperty(String)</c> calls <c>getProperty(key, "")</c>).
    /// </summary>
    /// <param name="key">the property key.</param>
    /// <returns>the value, or <c>""</c>.</returns>
    protected string GetProperty(string key) => p_data.p_properties.GetProperty(key, string.Empty) ?? string.Empty;

    /// <summary>
    /// Signals the result of one test to the panel (Java package-private
    /// <c>signalOK(CCheckBox, String, boolean, boolean, String)</c>). Declared <c>internal</c> so every concrete
    /// configuration in the assembly can call it exactly as the Java subclasses could call the package-private method.
    /// </summary>
    /// <param name="cb">the check box to update.</param>
    /// <param name="resString">the resource key for the success/error text.</param>
    /// <param name="pass">whether the test passed.</param>
    /// <param name="critical">whether a failure is critical (red background).</param>
    /// <param name="errorMsg">the error message, or <see langword="null"/> when the test passed.</param>
    internal void SignalOK(CCheckBox cb, string resString, bool pass, bool critical, string? errorMsg)
        => p_data.p_panel!.SignalOK(cb, resString, pass, critical, errorMsg);

    /// <summary>
    /// Returns the active web-store context names, comma separated (Java <c>protected getWebStores(Connection)</c>).
    /// </summary>
    /// <param name="con">the database connection.</param>
    /// <returns>the web-store contexts, e.g. <c>/wstore,/wstore2</c>.</returns>
    protected string GetWebStores(DbConnection con)
    {
        const string sql = "SELECT WebContext FROM W_Store WHERE IsActive='Y'";
        DbCommand? stmt = null;
        DbDataReader? rs = null;
        var result = new StringBuilder();
        try
        {
            stmt = con.CreateCommand();
            stmt.CommandText = sql;
            rs = stmt.ExecuteReader();
            while (rs.Read())
            {
                if (result.Length > 0)
                {
                    result.Append(',');
                }

                result.Append(rs.GetString(0));
            }
        }
        catch (Exception e)
        {
            log.Severe(e.ToString());
        }
        finally
        {
            DB.Close(rs, stmt);
            rs = null;
            stmt = null;
        }

        return result.ToString();
    }

    /// <summary>
    /// Returns the active web-store context names from a ported <see cref="TransactionConnection"/> (port-only overload;
    /// Java passes its <c>java.sql.Connection</c> directly and the port's database configurations hold the wrapper).
    /// </summary>
    /// <param name="con">the transaction connection.</param>
    /// <returns>the web-store contexts.</returns>
    protected string GetWebStores(TransactionConnection con) => GetWebStores(con.Connection);
}
