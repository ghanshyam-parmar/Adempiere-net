namespace Compiere.Interfaces;

/// <summary>
/// Remote status of an Adempiere application server (EJB remote interface).
/// Port of <c>org.compiere.interfaces.Status</c>.
/// </summary>
/// <remarks>
/// Java marks this as an EJB remote interface; C# has no EJB, so the port keeps it as a plain interface with the same
/// contract and the same JNDI/EJB name constants.
/// </remarks>
public interface Status
{
    /// <summary>The JNDI name.</summary>
    public const string JNDI_NAME = "adempiere/Status";

    /// <summary>The EJB name.</summary>
    public const string EJB_NAME = "adempiereStatus";

    /// <summary>The build date version.</summary>
    string? GetDateVersion();

    /// <summary>The main version.</summary>
    string? GetMainVersion();

    /// <summary>The database type.</summary>
    string? GetDbType();

    /// <summary>The database host.</summary>
    string? GetDbHost();

    /// <summary>The database port.</summary>
    int GetDbPort();

    /// <summary>The database name.</summary>
    string? GetDbName();

    /// <summary>The connection URL.</summary>
    string? GetConnectionURL();

    /// <summary>The database user.</summary>
    string? GetDbUid();

    /// <summary>The database password.</summary>
    string? GetDbPwd();

    /// <summary>The firewall host.</summary>
    string? GetFwHost();

    /// <summary>The firewall port.</summary>
    int GetFwPort();

    /// <summary>The version count.</summary>
    int GetVersionCount();

    /// <summary>The database count.</summary>
    int GetDatabaseCount();

    /// <summary>The status text.</summary>
    string? GetStatus();
}
