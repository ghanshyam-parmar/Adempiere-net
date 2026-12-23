using System.Data.Common;
using System.Diagnostics;

namespace Compiere.DbPort;

/// <summary>
/// JDBC Performance Test - Oracle: measures the connection strategies (shared, multiple, pre-created, data source,
/// connection cache) and the statement/query/retrieve timings of a <c>SELECT * FROM AD_Column</c>.
/// Port of <c>org.compiere.dbPort.JdbcTest</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><b>Oracle JDBC gap (precise)</b>: Java uses <c>java.sql.DriverManager</c>,
/// <c>java.sql.Connection</c>/<c>Statement</c>/<c>ResultSet</c>, <c>oracle.jdbc.OracleDriver</c> and
/// <c>oracle.jdbc.pool.OracleDataSource</c> against <c>jdbc:oracle:thin:@//dev:1521/dev1</c>. This port has no Oracle
/// ADO.NET provider (Npgsql is the only provider) and no JDBC bridge, so the ADO.NET abstraction
/// (<see cref="DbConnection"/>, <see cref="DbCommand"/>, <see cref="DbDataReader"/>) is used and the two Java
/// connection factories are the documented gap: <see cref="OpenConnection"/> (Java's
/// <c>DriverManager.getConnection(CONNECTION, UID, PWD)</c>) and <see cref="OpenDataSourceConnection"/> (Java's
/// <c>s_ds.getConnection()</c>) throw <see cref="NotSupportedException"/> carrying the exact gap text in
/// <c>OracleJdbcGap</c>. Every strategy, timing and comparison step is ported; only opening the Oracle connection is
/// unavailable. The Java data-source setup (<c>setDriverType("thin")</c>, server <c>dev</c>, <c>tcp</c>, database
/// <c>dev1</c>, port 1521, <c>adempiere</c>/<c>adempiere</c>) and the <c>OracleConnectionCacheImpl</c> block are
/// quoted at their Java location in <see cref="Main"/>; the <c>s_ds</c>/<c>DRIVER</c> fields they configure are
/// omitted because their only other uses are those setup calls and the gap method.</item>
/// <item><b>Connection cache</b>: Java's <c>C_CACHE</c> branches are commented out (they need
/// <c>OracleConnectionCacheImpl</c>). The port keeps the exact resulting behaviour: no branch sets the
/// connection/statement, so the first dereference throws and the existing handlers print it, as in Java.</item>
/// <item><b>Thread subclass</b>: Java's <c>JdbcTest extends Thread</c> with <c>run()</c>. .NET cannot derive from
/// <see cref="Thread"/>, so <see cref="Run"/> keeps the worker body and a private <see cref="Thread"/> drives it (the
/// same substitution as <c>MLocatorLookup.Loader</c>); <see cref="Start"/>/<see cref="Join"/> stand in for the inherited
/// <c>Thread.start()</c>/<c>Thread.join()</c>.</item>
/// <item><c>System.currentTimeMillis()</c> → <see cref="Stopwatch"/> milliseconds; <c>Thread.yield()</c> →
/// <see cref="Thread.Yield"/>; <c>e.printStackTrace()</c> → <see cref="Console.Error"/> (Java prints it to stderr);
/// <c>Statement.setFetchSize(int)</c> is JDBC-only and has no ADO.NET equivalent, so it is omitted at the same call sites
/// while the reported <c>Fetch</c> value is kept.</item>
/// <item><c>main(String[] args)</c> → <see cref="Main"/> (the test-suite driver). Java ignores <c>args</c>, so the unused
/// parameter is omitted. Java's checked <c>throws Exception</c> has no C# counterpart; Java's
/// <c>StatementTiming()</c> catches <c>SQLException</c>, while the Oracle gap is reported as
/// <see cref="NotSupportedException"/>, so the port catches <see cref="Exception"/> to keep Java's
/// "print and continue" effect.</item>
/// <item><b>Omitted dead declarations</b>: <c>s_rType</c>, <c>R_INFO</c>, <c>R_RESULTSET</c>,
/// <c>R_CACHED_ROWSET</c>, <c>R_JDBC_ROWSET</c> and <c>rowSetTiming()</c> — the method does not exist in Java and
/// every reference is inside the commented-out RowSet block of <c>main</c>. Java's <c>int i</c> row counter in
/// <see cref="StatementTiming"/> is likewise omitted: only a commented-out <c>println</c> reads it.</item>
/// </list>
/// </remarks>
public class JdbcTest
{
    // Default no of threads to 10
    private const int NUM_OF_THREADS = 10;

    private const string CONNECTION = "jdbc:oracle:thin:@//dev:1521/dev1";

    private const string UID = "adempiere";
    private const string PWD = "adempiere";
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
        "Multiple PreCreated  ",
        "Data Source          ",
        "Connection Cache     "
    ];

    private const int C_SHARED = 0;
    private const int C_MULTIPLE = 1;
    private const int C_PRECREATED = 2;
    private const int C_DATASOURCE = 3;
    private const int C_CACHE = 4;

    /// <summary>
    /// The precise port gap: the Oracle JDBC driver and the Oracle data source (the two Java connection factories
    /// used by this class) are absent, and no Oracle ADO.NET provider is added.
    /// </summary>
    private const string OracleJdbcGap =
        "Oracle JDBC is not ported: org.compiere.dbPort.JdbcTest opens Oracle connections through "
        + "java.sql.DriverManager (jdbc:oracle:thin:@//dev:1521/dev1) and oracle.jdbc.pool.OracleDataSource, but this "
        + "port has no Oracle ADO.NET provider (Npgsql is the only provider) and no JDBC bridge. The connection "
        + "strategies and all timing logic are ported; opening the Oracle connection cannot be performed.";

    /// <summary>
    /// Main Test Start.
    /// </summary>
    /// <remarks>
    /// <para>Java's <c>main(String[] args)</c> ignores its argument, so it is omitted here.</para>
    /// <para>Java's <c>DriverManager.registerDriver(new oracle.jdbc.OracleDriver())</c> and the
    /// <c>OracleDataSource</c> setup are the documented Oracle gap; the values they configure are:</para>
    /// <code>
    /// s_ds = new OracleDataSource();
    /// s_ds.setDriverType("thin");
    /// s_ds.setServerName("dev");
    /// s_ds.setNetworkProtocol("tcp");
    /// s_ds.setDatabaseName("dev1");
    /// s_ds.setPortNumber(1521);
    /// s_ds.setUser("adempiere");
    /// s_ds.setPassword("adempiere");
    /// // OracleConnectionCacheImpl block: commented out in Java
    /// </code>
    /// <para>Java's commented-out RowSet block (<c>rowSetTiming()</c> and the <c>R_*</c> types) is omitted; see the
    /// type remarks.</para>
    /// </remarks>
    public static void Main()
    {
        try
        {
            /* Load the JDBC driver - see the type remarks: no Oracle driver exists in this port. */
            // OracleDataSource setup - see the documented Oracle gap above.

            s_fetchSize = 10;
            s_cType = C_MULTIPLE;
            StatementTiming();
            StatementTiming();
            StatementTiming();
            s_cType = C_DATASOURCE;
            StatementTiming();
            StatementTiming();
            StatementTiming();
            s_cType = C_CACHE;
            StatementTiming();
            StatementTiming();
            StatementTiming();
            s_fetchSize = 20;
            s_cType = C_MULTIPLE;
            StatementTiming();
            StatementTiming();
            StatementTiming();
            s_cType = C_DATASOURCE;
            StatementTiming();
            StatementTiming();
            StatementTiming();
            s_cType = C_CACHE;
            StatementTiming();
            StatementTiming();
            StatementTiming();
            //
            s_fetchSize = 10;       //  standard value
            //  Java: rowSetTiming() block for R_JDBC_ROWSET/R_CACHED_ROWSET is commented out (and
            //  rowSetTiming() plus the R_* declarations do not exist in the compiled class).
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
            s_cType = C_DATASOURCE;
            s_do_yield = false;
            RunTest();
            RunTest();
            s_do_yield = true;
            RunTest();
            RunTest();
            //
            s_cType = C_CACHE;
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
        JdbcTest[] threadList = new JdbcTest[NUM_OF_THREADS];
        s_conn = new DbConnection?[NUM_OF_THREADS];

        if (s_cType == C_SHARED)
        {
            s_sconn = OpenConnection();
        }
        //
        // spawn threads
        for (int i = 0; i < NUM_OF_THREADS; i++)
        {
            if (s_cType == C_PRECREATED)
            {
                s_conn[i] = OpenConnection();
            }
            //
            threadList[i] = new JdbcTest(i);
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
        //  Java: if (s_cType == C_CACHE) System.out.print (" \tCacheSize=" ...); // commented out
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
            if (s_cType == C_DATASOURCE)
            {
                conn = OpenDataSourceConnection();
            }
            //  Java: if (s_cType == C_CACHE) conn = s_cc.getConnection(); // commented out (OracleConnectionCacheImpl)

            long startStatement = watch.ElapsedMilliseconds;
            //  Java: conn.createStatement() - ADO.NET equivalent is DbConnection.CreateCommand()
            DbCommand? stmt = conn!.CreateCommand();
            //  Java: stmt.setFetchSize(s_fetchSize); - JDBC-only, no ADO.NET equivalent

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
        catch (Exception e)
        {
            //  Java catches java.sql.SQLException; the Oracle gap is a NotSupportedException, so Exception is caught to
            //  keep Java's "print the stack trace and continue with the next test" behaviour.
            Console.Error.WriteLine(e);
        }
    }   //  StatementTiming

    /*************************************************************************/

    /// <summary>
    /// JDBC Test.
    /// </summary>
    /// <param name="id">Thread ID.</param>
    public JdbcTest(int id)
    {
        //	super();
        m_myId = id;
        m_thread = new Thread(Run);
    }   //  JdbcTest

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
            else if (s_cType == C_DATASOURCE)
            {
                s_conn[m_myId] = OpenDataSourceConnection();
                stmt = s_conn[m_myId]!.CreateCommand();
            }
            //  Java: else if (s_cType == C_CACHE) { s_conn[m_myId] = s_cc.getConnection(); ... } // commented out
            //  Java: stmt.setFetchSize(s_fetchSize); - JDBC-only, no ADO.NET equivalent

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
        lock (typeof(JdbcTest))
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
    /// Opens the JDBC connection Java obtains from <c>DriverManager.getConnection(CONNECTION, UID, PWD)</c>.
    /// </summary>
    /// <returns>The opened connection.</returns>
    /// <exception cref="NotSupportedException">Always; the Oracle JDBC transport is the documented gap.</exception>
    private static DbConnection OpenConnection() => throw new NotSupportedException(OracleJdbcGap);

    /// <summary>
    /// Opens the connection Java obtains from <c>s_ds.getConnection()</c> (<c>OracleDataSource</c>).
    /// </summary>
    /// <returns>The opened connection.</returns>
    /// <exception cref="NotSupportedException">Always; the Oracle JDBC transport is the documented gap.</exception>
    private static DbConnection OpenDataSourceConnection() => throw new NotSupportedException(OracleJdbcGap);

}   //  JdbcTest
