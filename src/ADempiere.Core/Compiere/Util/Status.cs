namespace Compiere.Util;

/// <summary>
/// Connection status of this application server (database and firewall endpoints).
/// Port of <c>org.compiere.util.Status</c>.
/// </summary>
public interface Status
{
    /// <summary>The database type.</summary>
    string? GetDbType();

    /// <summary>The database host.</summary>
    string? GetDbHost();

    /// <summary>The database port.</summary>
    int GetDbPort();

    /// <summary>The database name.</summary>
    string? GetDbName();

    /// <summary>The JDBC connection URL.</summary>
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
