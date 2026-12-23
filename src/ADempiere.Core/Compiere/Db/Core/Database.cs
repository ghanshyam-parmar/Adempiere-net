using Compiere.Util;

namespace Compiere.Db.Core;

/// <summary>
/// Database factory: resolves an <see cref="AdempiereDatabase"/> for a database type or JDBC-style URL.
/// Port of <c>org.compiere.db.Database</c>.
/// </summary>
/// <remarks>
/// Only Oracle and PostgreSQL are supported. MySQL/MariaDB were dropped at the user's request; Java supports them
/// (its <c>DB_NAMES</c>/<c>DB_CLASSES</c> also carry <c>DB_MySQL</c>/<c>DB_MariaDB</c>), so the two constants, the
/// matching array entries and the <c>mysql</c>/<c>mariadb</c> URL branches are absent here. The surviving entries keep
/// Java's order and therefore its indexes (<c>DB_ORACLE</c> = 0, <c>DB_POSTGRESQL</c> = 1).
/// </remarks>
public class Database
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(Database));

    /// <summary>Database type: Oracle.</summary>
    public static string DB_ORACLE = "Oracle";

    /// <summary>Database type: PostgreSQL.</summary>
    public static string DB_POSTGRESQL = "PostgreSQL";

    /// <summary>The supported database names.</summary>
    public static string[] DB_NAMES = [DB_ORACLE, DB_POSTGRESQL];

    /// <summary>The implementing classes, aligned with <see cref="DB_NAMES"/>.</summary>
    public static Type[] DB_CLASSES = [typeof(DB_Oracle), typeof(DB_PostgreSQL)];

    /// <summary>The connection timeout in seconds.</summary>
    public static int CONNECTION_TIMEOUT = 10;

    /// <summary>Creates the database implementation for a type, or <see langword="null"/>.</summary>
    public static AdempiereDatabase? GetDatabase(string? type)
    {
        for (var i = 0; i < DB_NAMES.Length; i++)
        {
            if (DB_NAMES[i].Equals(type))
            {
                return (AdempiereDatabase?)Activator.CreateInstance(DB_CLASSES[i]);
            }
        }

        return null;
    }

    /// <summary>Creates the database implementation matching a JDBC-style URL, or <see langword="null"/>.</summary>
    public static AdempiereDatabase? GetDatabaseFromURL(string? url)
    {
        if (url is null)
        {
            Log.Severe("No Database URL");
            return null;
        }

        if (url.Contains("oracle", StringComparison.Ordinal))
        {
            return new DB_Oracle();
        }

        if (url.Contains("postgresql", StringComparison.Ordinal))
        {
            return new DB_PostgreSQL();
        }

        Log.Severe("No Database for " + url);
        return null;
    }
}
