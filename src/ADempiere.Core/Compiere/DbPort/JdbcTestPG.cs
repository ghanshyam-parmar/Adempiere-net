using System.Data.Common;
using System.Diagnostics;

namespace Compiere.DbPort;

/// <summary>
/// JDBC Performance Test - PostgreSQL: measures the connection strategies (shared, multiple, pre-created) and the
/// statement/query/retrieve timings of a <c>SELECT * FROM AD_Column</c>.
/// Port of <c>org.compiere.dbPort.JdbcTestPG</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><b>JDBC → ADO.NET</b>: Java uses <c>java.sql.Connection</c>/<c>Statement</c>/<c>ResultSet</c> and
/// <c>DriverManager</c>; the port uses <see cref="DbConnection"/>, <see cref="DbCommand"/>,
/// <see cref="DbDataReader"/> and opens every connection through <see cref="OpenConnection"/>, which maps the Java
/// <c>jdbc:postgresql://host:port/database</c> URL onto an <see cref="Npgsql.NpgsqlConnection"/> exactly as
/// <c>Compiere.Db.TestConnection</c> does (Npgsql is the only provider in this port).</item>
/// <item><c>DriverManager.registerDriver(new org.postgresql.Driver())</c>: the Npgsql provider is resolved when the
/// connection is opened, so no registration call is needed; the Java statement is documented at its location.</item>
/// <item><b>Thread subclass</b>: Java's <c>JdbcTestPG extends Thread</c> with <c>run()</c>. .NET cannot derive from
/// <see cref="Thread"/>, so <see cref="Run"/> keeps the worker body and a private <see cref="Thread"/> drives it (the
/// same substitution as <c>MLocatorLookup.Loader</c>); <see cref="Start"/>/<see cref="Join"/> stand in for the inherited
/// <c>Thread.start()</c>/<c>Thread.join()</c>.</item>
/// <item><c>System.currentTimeMillis()</c> → <see cref="Stopwatch"/> milliseconds; <c>Thread.yield()</c> →
/// <see cref="Thread.Yield"/>; <c>e.printStackTrace()</c> → <see cref="Console.Error"/> (Java prints it to stderr);
/// <c>java.sql.SQLException</c> → <see cref="DbException"/>.</item>
/// <item><c>main(String[] args)</c> → <see cref="Main"/> (the test-suite driver). Java ignores <c>args</c>, so the unused
/// parameter is omitted. Java's checked <c>throws Exception</c> has no C# counterpart.</item>
/// <item><b>Omitted dead declarations</b>: <c>s_rType</c>, <c>R_INFO</c> and <c>R_RESULTSET</c> are declared but never
/// read in Java (the RowSet variants are commented out), and <c>C_DATASOURCE</c>/<c>C_CACHE</c> are commented out, so
/// they are not ported. Java's <c>int i</c> row counter in <see cref="StatementTiming"/> is likewise omitted: only a
/// commented-out <c>println</c> reads it. Java's commented-out <c>stmt.setFetchSize(s_fetchSize)</c> is not ported (it
/// is dead code; Java's PostgreSQL run never sets a fetch size).</item>
/// </list>
/// </remarks>
public class JdbcTestPG
{
    // Default no of threads to 10
    private const int NUM_OF_THREADS = 10;

    private const string CONNECTION = "jdbc:postgresql://linux:5432/compiere";

    private const string UID = "compiere";
    private const string PWD = "compiere";
    private const string STATEMENT = "SELECT * FROM AD_Column";

    // Java's static final boolean: kept as a runtime field so the WITH_OUTPUT branches stay reachable code.
    private static readonly bool WITH_OUTPUT = false;

    private static bool s_do_yield = true;

    private static DbConnection? s_sconn = null;

    /// <summary>
    /// Per-thread connections. Java starts with <see langword="null"/> and replaces the array in
    /// <see cref="RunTest"/>; the port starts with an empty array so the field itself is never null.
    /// </summary>
    private static DbConnection?[] s_conn = [];

    private static int s_fetchSize = 10;

    //  Connection
    private static int s_cType = 0;
    private static readonly string[] C_INFO =
    [
        "Shared Connection    ",
        "Multiple Connections ",
        "Multiple PreCreated  "
    ];

    private const int C_SHARED = 0;
    private const int C_MULTIPLE = 1;
    private const int C_PRECREATED = 2;

    /// <summary>
    /// Main Test.
    /// </summary>
    /// <remarks>
    /// Java's <c>main(String[] args)</c> ignores its argument, so it is omitted here.
    /// Java's <c>DriverManager.registerDriver(new org.postgresql.Driver())</c> has no counterpart: the Npgsql provider
    /// is resolved on first use.
    /// </remarks>
    public static void Main()
    {
        try
        {
            /* Load the JDBC driver - Npgsql registers its provider automatically (see the type remarks). */

            s_cType = C_MULTIPLE;
            StatementTiming();
            StatementTiming();
            StatementTiming();
            //
            s_fetchSize = 10;       //  standard value

            //
            s_cType = C_SHARED;
            s_do_yield = false;
            RunTest();
            RunTest();
            s_do_yield = true;
            RunTest();
            RunTest();
            //
            s_cType = C_MULTIPLE;
            s_do_yield = false;
            RunTest();
            RunTest();
            s_do_yield = true;
            RunTest();
            RunTest();
            //
            s_cType = C_PRECREATED;
            s_do_yield = false;
            RunTest();
            RunTest();
            s_do_yield = true;
            RunTest();
            RunTest();
            //
        }
        catch (Exception e)
        {
            Console.Error.WriteLine(e);
        }
    }   //  Main

    /*************************************************************************/

    /// <summary>
    /// Run the test.
    /// </summary>
    /// <remarks>
    /// Java declares <c>static void runTest() throws Exception</c>; the exceptions propagate to the caller exactly as in
    /// Java (there is no C# <c>throws</c> clause).
    /// </remarks>
    public static void RunTest()
    {
        // Create the threads
        JdbcTestPG[] threadList = new JdbcTestPG[NUM_OF_THREADS];
        s_conn = new DbConnection?[NUM_OF_THREADS];

        if (s_cType == C_SHARED)
        {
            s_sconn = OpenConnection();
        }
        //
        // spawn threads
        for (int i = 0; i < NUM_OF_THREADS; i++)
        {
            if (WITH_OUTPUT)
            {
                Console.WriteLine("Starting #" + i);
            }
            if (s_cType == C_PRECREATED)
            {
                s_conn[i] = OpenConnection();
            }
            //
            threadList[i] = new JdbcTestPG(i);
            threadList[i].Start();
        }

        // Start everyone at the same time
        Stopwatch watch = Stopwatch.StartNew();
        SetGreenLight();

        //  wait for all threads to end
        for (int i = 0; i < NUM_OF_THREADS; i++)
        {
            threadList[i].Join();
        }
        //
        if (s_sconn is not null)
        {
            s_sconn.Close();
        }
        s_sconn = null;
        for (int i = 0; i < NUM_OF_THREADS; i++)
        {
            if (s_conn[i] is DbConnection connection)
            {
                connection.Close();
            }
            s_conn[i] = null;
        }
        long result = watch.ElapsedMilliseconds;
        Console.Write(C_INFO[s_cType]
            + "Threads=" + NUM_OF_THREADS
            + " \tYield=" + (s_do_yield ? "true" : "false")
            + " \tms= " + result
            + " \teach= " + (result / NUM_OF_THREADS));
        Console.WriteLine();
    }   //  RunTest


    /// <summary>
    /// Statement Timing.
    /// </summary>
    public static void StatementTiming()
    {
        try
        {
            Stopwatch watch = Stopwatch.StartNew();
            long startConnection = watch.ElapsedMilliseconds;
            DbConnection? conn = null;
            if (s_cType == C_MULTIPLE)
            {
                conn = OpenConnection();
            }

            long startStatement = watch.ElapsedMilliseconds;
            //  Java: conn.createStatement() - ADO.NET equivalent is DbConnection.CreateCommand()
            DbCommand? stmt = conn!.CreateCommand();
            //  Java: stmt.setFetchSize(s_fetchSize); // commented out in Java

            long startQuery = watch.ElapsedMilliseconds;
            stmt.CommandText = STATEMENT;
            DbDataReader? rs = stmt.ExecuteReader();

            long startRetrieve = watch.ElapsedMilliseconds;
            while (rs.Read())
            {
                rs.GetString(0);
            }
            long endRetrieve = watch.ElapsedMilliseconds;
            //  Java: System.out.println(i); // commented out; the row counter i is omitted

            rs.Close();
            rs = null;
            long endQuery = watch.ElapsedMilliseconds;

            stmt.Dispose();
            stmt = null;
            long endStatement = watch.ElapsedMilliseconds;

            conn!.Close();
            conn = null;
            long endConnection = watch.ElapsedMilliseconds;

            //
            Console.WriteLine(C_INFO[s_cType]
                + "Fetch=" + s_fetchSize
                + " \tConn=" + (startStatement - startConnection)
                + " \tStmt=" + (startQuery - startStatement)
                + " \tQuery=" + (startRetrieve - startQuery)
                + " \tRetrieve=" + (endRetrieve - startRetrieve)
                + " \tClRs=" + (endQuery - endRetrieve)
                + " \tClStmt=" + (endStatement - endQuery)
                + " \tClConn=" + (endConnection - endStatement)
                + " \t- Total=" + (endConnection - startConnection)
                + " \tStmt=" + (endStatement - startStatement)
                + " \tQuery=" + (endQuery - startQuery));
        }
        catch (DbException e)
        {
            Console.Error.WriteLine(e);
        }
    }   //  StatementTiming


    /*************************************************************************/

    /// <summary>
    /// JdbcTest Thread.
    /// </summary>
    /// <param name="id">Thread ID.</param>
    public JdbcTestPG(int id)
    {
        //	super();
        m_myId = id;
        m_thread = new Thread(Run);
    }

    private int m_myId = 0;

    /// <summary>The thread that executes <see cref="Run"/> (Java's inherited <c>Thread</c>).</summary>
    private readonly Thread m_thread;

    /// <summary>Starts the worker thread (Java's inherited <c>Thread.start()</c>).</summary>
    public void Start() => m_thread.Start();

    /// <summary>Waits for the worker thread to finish (Java's inherited <c>Thread.join()</c>).</summary>
    public void Join() => m_thread.Join();

    /// <summary>
    /// Async Worker.
    /// </summary>
    public void Run()
    {
        DbDataReader? rs = null;
        DbCommand? stmt = null;

        try
        {
            if (WITH_OUTPUT)
            {
                Console.WriteLine("Thread " + m_myId + " waiting");
            }
            while (!GetGreenLight())
            {
                Thread.Yield();
            }
            if (WITH_OUTPUT)
            {
                Console.WriteLine("Thread " + m_myId + " started");
            }

            // Get the connection & statement
            if (s_cType == C_SHARED)
            {
                stmt = s_sconn!.CreateCommand();
            }
            else if (s_cType == C_MULTIPLE)
            {
                s_conn[m_myId] = OpenConnection();
                stmt = s_conn[m_myId]!.CreateCommand();
            }
            else if (s_cType == C_PRECREATED)
            {
                stmt = s_conn[m_myId]!.CreateCommand();
            }
            //  Java: stmt.setFetchSize(s_fetchSize); // commented out in Java

            // Execute the Query
            stmt!.CommandText = STATEMENT;
            rs = stmt!.ExecuteReader();

            // Loop through the results
            while (rs.Read())
            {
                if (s_do_yield)
                {
                    Thread.Yield(); // Yield To other threads
                }
            }

            // Close all the resources
            rs.Close();
            rs = null;

            // Close the statement
            stmt!.Dispose();
            stmt = null;

            // Close the local connection
            if (s_cType == C_SHARED || s_cType == C_PRECREATED)
            {
                //	Java: empty statement
            }
            else
            {
                s_conn[m_myId]!.Close();
                s_conn[m_myId] = null;
            }
        }
        catch (Exception e)
        {
            Console.WriteLine("Thread " + m_myId + " got Exception: " + e);
            Console.Error.WriteLine(e);
            return;
        }
        if (WITH_OUTPUT)
        {
            Console.WriteLine("Thread " + m_myId + " finished");
        }
    }

    /*************************************************************************/

    private static bool greenLight = false;

    /// <summary>Sets the starting signal (Java's <c>static synchronized void setGreenLight()</c>).</summary>
    private static void SetGreenLight()
    {
        //  Java's "static synchronized" locks the class object.
        lock (typeof(JdbcTestPG))
        {
            greenLight = true;
        }
    }

    /// <summary>Whether the threads may start (Java's <c>synchronized boolean getGreenLight()</c>).</summary>
    /// <returns>The green-light flag.</returns>
    private bool GetGreenLight()
    {
        //  Java's instance "synchronized" locks this instance.
        lock (this)
        {
            return greenLight;
        }
    }

    /// <summary>
    /// Opens the connection Java obtains from <c>DriverManager.getConnection(CONNECTION, UID, PWD)</c>.
    /// </summary>
    /// <returns>The opened PostgreSQL connection.</returns>
    private static DbConnection OpenConnection()
    {
        var connectionString = BuildConnectionString(CONNECTION, UID, PWD);
        var connection = new Npgsql.NpgsqlConnection(connectionString);
        connection.Open();
        return connection;
    }

    /// <summary>
    /// Maps a JDBC URL onto an Npgsql connection string (the same mapping <c>Compiere.Db.TestConnection</c> uses;
    /// only PostgreSQL is supported in this port).
    /// </summary>
    /// <param name="jdbcUrl">JDBC URL (<c>jdbc:postgresql://host:port/database</c>).</param>
    /// <param name="uid">User.</param>
    /// <param name="pwd">Password.</param>
    /// <returns>The Npgsql connection string.</returns>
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

}   //  JdbcTestPG
