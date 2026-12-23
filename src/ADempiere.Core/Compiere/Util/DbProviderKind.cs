namespace Compiere.Util;

/// <summary>Known SQL dialects used for database-specific behavior in <see cref="DB"/>.</summary>
/// <remarks>
/// MySQL/MariaDB were dropped at the user's request (Java supports them), so their kinds (<c>MySql</c>/<c>MariaDb</c>)
/// are absent. The explicit numeric values keep every surviving kind on the number it had before the removal; 3 and 4
/// are retired, not reused, so no existing value silently changes meaning.
/// </remarks>
public enum DbProviderKind
{
    /// <summary>Unknown or generic ADO.NET provider.</summary>
    Generic = 0,
    /// <summary>PostgreSQL.</summary>
    PostgreSql = 1,
    /// <summary>Oracle.</summary>
    Oracle = 2,
    //	3 and 4 were MySql and MariaDb; MySQL/MariaDB were dropped at the user's request.
    /// <summary>Microsoft SQL Server.</summary>
    SqlServer = 5,
    /// <summary>SQLite.</summary>
    Sqlite = 6
}
