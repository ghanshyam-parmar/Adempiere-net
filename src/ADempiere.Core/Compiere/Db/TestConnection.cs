using System.Data.Common;
using System.Diagnostics;
using System.Text;

namespace Compiere.Db;

/// <summary>
/// Connection-performance probe (driver/connection/statement/query timings).
/// Port of <c>org.compiere.db.TestConnection</c>.
/// </summary>
/// <remarks>
/// Java resolves a JDBC driver through <c>DriverManager</c>. .NET has no JDBC, so the port maps the
/// <c>jdbc:postgresql://host:port/db</c> URL onto an <see cref="Npgsql.NpgsqlConnection"/> (the same mapping the rest of
/// this port uses) and documents all other JDBC URLs as unsupported.
/// </remarks>
public class TestConnection
{
    private readonly string m_jdbcURL;
    private readonly string m_uid;
    private readonly string m_pwd;
    private string m_sql = "SELECT * FROM AD_Element";
    private DbConnection? m_conn;

    /// <summary>Runs the probe for a JDBC URL, user and password.</summary>
    public TestConnection(string? jdbcURL, string? uid, string? pwd)
    {
        Console.WriteLine("Test Connection for " + jdbcURL);
        m_jdbcURL = jdbcURL ?? "";
        m_uid = uid ?? "adempiere";
        m_pwd = pwd ?? "adempiere";
        Init();
        if (m_conn is not null)
        {
            var time = Test();
            time += Test();
            time += Test();
            time += Test();
            Console.WriteLine();
            Console.WriteLine("Total Average (" + m_jdbcURL + ")= " + (time / 4) + "ms");
        }
    }

    /// <summary>The SQL used for the read test.</summary>
    public string GetSql() => m_sql;

    /// <summary>Sets the SQL used for the read test.</summary>
    public void SetSql(string sql) => m_sql = sql;

    private void Init()
    {
        var watch = Stopwatch.StartNew();
        // Java obtains the driver, then registers the Oracle driver as a fallback; the port resolves the
        // provider when the connection is opened instead.
        watch.Stop();
        Console.WriteLine("(1) Driver = " + watch.ElapsedMilliseconds + "ms");
        //
        watch.Restart();
        try
        {
            m_conn = OpenConnection();
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("Init = get Connection: " + ex.Message);
        }

        watch.Stop();
        Console.WriteLine("(2) Get Connection = " + watch.ElapsedMilliseconds + "ms");
        //
        watch.Restart();
        try
        {
            m_conn?.Close();
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("Init = close Connection: " + ex.Message);
        }

        watch.Stop();
        Console.WriteLine("(3) Close Connection = " + watch.ElapsedMilliseconds + "ms");
    }

    private long Test()
    {
        Console.WriteLine();
        var totalWatch = Stopwatch.StartNew();
        var watch = Stopwatch.StartNew();
        try
        {
            m_conn = OpenConnection();
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("Test get Connection: " + ex.Message);
            return -1;
        }

        watch.Stop();
        Console.WriteLine("(A) Get Connection = " + watch.ElapsedMilliseconds + "ms");
        //
        try
        {
            watch.Restart();
            using var stmt = m_conn!.CreateCommand();
            watch.Stop();
            Console.WriteLine("(B) Create Statement = " + watch.ElapsedMilliseconds + "ms");
            //
            watch.Restart();
            stmt.CommandText = m_sql;
            using var rs = stmt.ExecuteReader();
            watch.Stop();
            Console.WriteLine("(C) Execute Query = " + watch.ElapsedMilliseconds + "ms");
            //
            var no = 0;
            watch.Restart();
            while (rs.Read())
            {
                var i = rs.IsDBNull(0) ? 0 : rs.GetInt32(0);
                var s = rs.GetOrdinal("Name") is var nameOrdinal && !rs.IsDBNull(nameOrdinal)
                    ? rs.GetString(nameOrdinal)
                    : "";
                i += s.Length;
                no++;
            }

            watch.Stop();
            var perTen = no >= 10 ? (watch.ElapsedMilliseconds / (no / 10)).ToString() : "n/a";
            Console.WriteLine("(D) Read ResultSet = " + watch.ElapsedMilliseconds + "ms - per 10 rows " + perTen + "ms");
            //
            watch.Restart();
            rs.Close();
            watch.Stop();
            Console.WriteLine("(E) Close ResultSet = " + watch.ElapsedMilliseconds + "ms");
            //
            watch.Restart();
            stmt.Dispose();
            watch.Stop();
            Console.WriteLine("(F) Close Statement = " + watch.ElapsedMilliseconds + "ms");
        }
        catch (DbException e)
        {
            Console.Error.WriteLine("Test: " + e.Message);
        }

        //
        watch.Restart();
        try
        {
            m_conn?.Close();
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("Test close Connection: " + ex.Message);
        }

        watch.Stop();
        Console.WriteLine("(G) Close Connection = " + watch.ElapsedMilliseconds + "ms");

        totalWatch.Stop();
        Console.WriteLine("Total Test = " + totalWatch.ElapsedMilliseconds + "ms");
        return totalWatch.ElapsedMilliseconds;
    }

    private DbConnection OpenConnection()
    {
        var connectionString = BuildConnectionString(m_jdbcURL, m_uid, m_pwd);
        var connection = new Npgsql.NpgsqlConnection(connectionString);
        connection.Open();
        return connection;
    }

    /// <summary>Maps a JDBC URL onto an Npgsql connection string (only PostgreSQL is supported).</summary>
    private static string BuildConnectionString(string jdbcUrl, string uid, string pwd)
    {
        const string Prefix = "jdbc:postgresql://";
        if (!jdbcUrl.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase))
        {
            throw new NotSupportedException("Only jdbc:postgresql:// URLs are supported by this port: " + jdbcUrl);
        }

        var rest = jdbcUrl[Prefix.Length..];
        var slash = rest.IndexOf('/');
        if (slash < 0)
        {
            throw new ArgumentException("JDBC URL has no database name: " + jdbcUrl, nameof(jdbcUrl));
        }

        var authority = rest[..slash];
        var database = rest[(slash + 1)..];
        var colon = authority.IndexOf(':');
        var host = colon < 0 ? authority : authority[..colon];
        var port = colon < 0 ? "5432" : authority[(colon + 1)..];

        var builder = new Npgsql.NpgsqlConnectionStringBuilder
        {
            Host = host,
            Port = int.TryParse(port, out var portNumber) ? portNumber : 5432,
            Database = database,
            Username = uid,
            Password = pwd
        };
        return builder.ConnectionString;
    }

    /// <summary>Runs the probe from the command line (Java's <c>main</c>).</summary>
    public static void Run(string[] args)
    {
        var url = "jdbc:postgresql://localhost:5432/adempiere";
        const string Uid = "adempiere";
        const string Pwd = "adempiere";
        //
        if (args.Length == 0)
        {
            Console.WriteLine("TestConnection <jdbcUrl> <uid> <pwd>");
            Console.WriteLine("Example: jdbc:postgresql://dev:5432/adempiere adempiere adempiere");
        }
        else if (args.Length > 0)
        {
            url = args[0];
        }

        Console.WriteLine();
        var test = new TestConnection(url, Uid, Pwd);
        _ = test.GetSql();
    }
}
