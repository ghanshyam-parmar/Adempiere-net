using System.Globalization;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using Adempiere.Plaf;
using Compiere.Swing;
using Npgsql;

namespace Compiere.Apps;

/// <summary>
/// Connection test dialog (not translated, as in Java): probes the server ports, the database connection and the active
/// application users, printing every result into its text area. Port of <c>org.compiere.apps.ALoginTest</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JDialog</c> → <see cref="CDialog"/>; Java's two window families collapse into the single <see cref="Form"/>
/// owner, as everywhere in this port.</item>
/// <item><c>ActionListener</c>/<c>Runnable</c> → the <see cref="Button.Click"/> event wired to
/// <see cref="ActionPerformed"/> and a <see cref="Thread"/> running <see cref="Run"/>.</item>
/// <item><c>JButton</c>/<c>JScrollPane</c>/<c>JTextArea</c>/<c>CPanel</c>/<c>FlowLayout</c> → <see cref="CButton"/>,
/// <see cref="CScrollPane"/>, <see cref="CTextArea"/>, <see cref="CPanel"/> and a right-to-left
/// <see cref="FlowLayoutPanel"/>. The Java layout objects (the <c>mainLayout</c>/<c>southLayout</c> fields) have no
/// WinForms counterpart: the same arrangement is expressed by the docking order and the flow direction.</item>
/// <item><c>java.net.Socket</c>/<c>InetAddress</c> → <see cref="TcpClient"/> with
/// <see cref="TcpClient.Connect(string, int)"/>; <c>UnknownHostException</c> → the
/// <see cref="SocketError.HostNotFound"/> socket error, other failures → any other exception (Java's
/// <c>IOException</c>).</item>
/// <item><c>java.sql.DriverManager</c>/<c>Connection</c>/<c>DatabaseMetaData</c>/<c>Statement</c>/<c>ResultSet</c> →
/// <see cref="NpgsqlConnection"/> with its database/server metadata and a command/reader pair. The Java code built Oracle
/// thin/OCI JDBC URLs; the port talks to PostgreSQL (the only database the port supports), so the URL is the
/// <c>postgresql://host:port/database</c> equivalent and the Oracle "server connection" (<c>jdbc:oracle:oci8:@</c>) attempt
/// has no counterpart and is reported instead of attempted.</item>
/// <item><c>System.getProperty("java.vm.name"/"java.vm.version")</c> → <see cref="RuntimeInformation.FrameworkDescription"/>
/// and <see cref="Environment.Version"/>; the line reads <c>Using .NET=</c> rather than <c>Using Java=</c>.</item>
/// <item><c>Thread.isInterrupted()</c> → the <see cref="m_interrupted"/> flag the exit handler sets, because .NET's
/// <see cref="Thread.Interrupt"/> does not abort socket/database waits. The Java busy-wait
/// <c>while (m_worker.isAlive()) m_worker.interrupt();</c> is kept as a poll with a 100 ms join so the UI thread does not
/// spin.</item>
/// <item><c>pack()</c> has no counterpart: the client area is sized from the Java preferred sizes (a 400×400 scroll pane
/// plus the button bar).</item>
/// <item><c>System.out.println</c> stays <see cref="Console.WriteLine"/>; the text area is updated on the UI thread
/// (<see cref="Control.InvokeRequired"/>/<see cref="Control.BeginInvoke(Delegate)"/>) because Java appended from the worker
/// thread, which WinForms does not allow.</item>
/// <item>Java creates the dialog modal and <c>AEnv.showCenterScreen(this)</c> blocks until it is closed. The ported
/// <see cref="AEnv.ShowCenterScreen"/> shows a form modeless (the same documented behaviour as the ported
/// <c>RecordInfo</c>), so the constructor returns immediately while the dialog stays open; <see cref="CDialog.ModalMode"/>
/// still records that it was created as modal.</item>
/// <item><c>AdempierePLAF</c> (Java <c>org.adempiere.plaf</c>) → the ported <see cref="Adempiere.Plaf.AdempierePLAF"/>.</item>
/// </list>
/// </remarks>
public class ALoginTest : CDialog
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = 23728881908041435L;

    /// <summary>Host (Java <c>m_host</c>).</summary>
    private string? m_host;

    /// <summary>Port (Java <c>m_port</c>).</summary>
    private string? m_port;

    /// <summary>Database name (Java <c>m_dbName</c>).</summary>
    private string? m_dbName;

    /// <summary>User id (Java <c>m_uid</c>).</summary>
    private string? m_uid;

    /// <summary>Password (Java <c>m_pwd</c>).</summary>
    private string? m_pwd;

    /// <summary>The test thread (Java <c>m_worker</c>).</summary>
    private Thread? m_worker;

    /// <summary>Whether the user asked to stop the tests (the port of the thread's interrupted flag).</summary>
    private volatile bool m_interrupted;

    /// <summary>Main panel (Java <c>mainPanel</c>).</summary>
    private readonly CPanel m_mainPanel = new();

    /// <summary>South panel (Java <c>southPanel</c>).</summary>
    private readonly CPanel m_southPanel = new();

    /// <summary>Exit button (Java <c>bOK</c>).</summary>
    private readonly CButton m_bOK = new();

    /// <summary>Info scroll pane (Java <c>infoPane</c>).</summary>
    private readonly CScrollPane m_infoPane = new();

    /// <summary>Info text area (Java <c>info</c>).</summary>
    private readonly CTextArea m_info = new();

    /// <summary>
    /// Constructor (Java <c>ALoginTest(Dialog, String, String, String, String, String)</c>).
    /// </summary>
    /// <param name="frame">the owner.</param>
    /// <param name="host">the host.</param>
    /// <param name="dbName">the database name.</param>
    /// <param name="port">the port.</param>
    /// <param name="uid">the user id.</param>
    /// <param name="pwd">the password.</param>
    public ALoginTest(Form? frame, string? host, string? dbName, string? port, string? uid, string? pwd)
        : base(frame, "Connect Test: " + host, true)
    {
        m_host = host;
        m_dbName = dbName;
        m_port = port;
        m_uid = uid;
        m_pwd = pwd;
        try
        {
            JbInit();
        }
        catch (Exception exception)
        {
            Inform("Internal Error = " + exception.Message);
        }

        //	Start Tests.
        try
        {
            //	The worker appends through BeginInvoke, which needs a created window handle; create it on this thread first.
            _ = Handle;
            m_worker = new Thread(Run);
            m_worker.Start();
        }
        catch (Exception exception)
        {
            Inform("Internal Error = " + exception);
        }

        AEnv.ShowCenterScreen(this);
    }

    /// <summary>Static layout (Java <c>jbInit()</c>).</summary>
    private void JbInit()
    {
        //	Java: setDefaultCloseOperation(JDialog.DISPOSE_ON_CLOSE) — a WinForms form shown modally is disposed on close.
        m_mainPanel.Dock = DockStyle.Fill;
        Controls.Add(m_mainPanel);

        m_bOK.Text = "Exit";
        m_bOK.Click += (_, e) => ActionPerformed(e);

        m_info.BackColor = AdempierePLAF.GetFieldBackground_Inactive();

        //	Java: southPanel.setLayout(new FlowLayout()); southLayout.setAlignment(FlowLayout.RIGHT).
        var southLayout = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            AutoSize = true,
            Dock = DockStyle.Fill,
            BackColor = Color.Transparent,
        };
        m_southPanel.Dock = DockStyle.Bottom;
        m_southPanel.Controls.Add(southLayout);
        southLayout.Controls.Add(m_bOK);

        //	Java: infoPane.setPreferredSize(new Dimension(400, 400)).
        m_infoPane.MinimumSize = new Size(400, 400);

        //	The Fill child is added first so the bottom child keeps its edge space (WinForms dock layout order).
        m_mainPanel.Controls.Add(m_infoPane);
        m_infoPane.Dock = DockStyle.Fill;
        //	Java: infoPane.getViewport().add(info) — the ported pane is its own viewport.
        m_infoPane.GetViewport().Controls.Add(m_info);
        m_info.Dock = DockStyle.Fill;
        m_mainPanel.Controls.Add(m_southPanel);

        //	Java's pack() has no counterpart.
        ClientSize = new Size(440, 460);
    }

    /// <summary>Prints a line to the console and appends it to the info area (Java <c>inform(String)</c>).</summary>
    /// <param name="text">the text.</param>
    private void Inform(string? text)
    {
        Console.WriteLine(text);
        if (InvokeRequired)
        {
            //	Java appended from the worker thread; WinForms requires the UI thread.
            BeginInvoke((Action)(() => Inform(text)));
            return;
        }

        m_info.Append(text);
        m_info.Append("\n");
        m_info.SetCaretPosition(m_info.GetText().Length);
    }

    /// <summary>Action listener: stops the tests and closes the dialog (Java <c>actionPerformed(ActionEvent)</c>).</summary>
    /// <param name="e">the event.</param>
    //	Java @Override: the ported CDialog.ActionPerformed is not virtual, so this hides it with new (as RecordInfo notes).
    public new void ActionPerformed(EventArgs e)
    {
        _ = e;
        //	Java: if (e.getSource() == bOK) — the exit button is the only source.
        m_interrupted = true;
        while (m_worker is not null && m_worker.IsAlive)
        {
            m_worker.Interrupt();
            //	Java spins on interrupt(); the port polls so the UI thread is not busy-waiting.
            _ = m_worker.Join(100);
        }

        Dispose();
    }

    /// <summary>
    /// Runs the individual tests (Java <c>run()</c>): server ports, JDBC connection and the active application users.
    /// </summary>
    public void Run()
    {
        var vmName = RuntimeInformation.FrameworkDescription;
        var vmVersion = Environment.Version.ToString();
        Inform("Using .NET=" + vmName + " " + vmVersion);
        Inform("");
        //
        var found = false;
        var foundJdbc = false;
        Inform("*** Testing connection to Server: " + m_host + " ***");
        if (string.IsNullOrEmpty(m_host))
        {
            Inform("ERROR: invalid host name");
            return;
        }

        var host = m_host;
        Inform("Trying Echo - Port 7");
        found = TestHostPort(host, 7);

        Inform("Trying FTP - Port 21");
        if (TestHostPort(host, 21) && !found)
        {
            found = true;
        }

        Inform("Trying HTTP - Port 80");
        if (TestHostPort(host, 80) && !found)
        {
            found = true;
        }

        Inform("Trying Kerberos - Port 88");
        if (TestHostPort(host, 88) && !found)
        {
            found = true;
        }

        Inform("Trying NetBios Session - Port 139");
        if (TestHostPort(host, 139) && !found)
        {
            found = true;
        }

        Inform("Trying RMI - Port 1099");
        if (TestHostPort(host, 1099) && !found)
        {
            found = true;
        }

        Inform("Trying Oracle Connection Manager - Port 1630");
        if (TestHostPort(host, 1630) && !found)
        {
            found = true;
        }

        Inform("Trying Oracle JDBC - TCP Port 1521");
        foundJdbc = TestHostPort(host, 1521);

        int jdbcPort;
        try
        {
            jdbcPort = int.Parse(m_port ?? string.Empty, CultureInfo.InvariantCulture);
        }
        catch (Exception exception)
        {
            Inform("ERROR: Cannot parse port=" + m_port);
            Inform(exception.Message);
            return;
        }

        if (jdbcPort != 1521)
        {
            Inform("Trying Oracle JDBC - TCP Port " + jdbcPort);
            if (TestHostPort(host, jdbcPort) && !foundJdbc)
            {
                foundJdbc = true;
            }
        }

        //	Test Interrupt.
        if (m_interrupted)
        {
            return;
        }

        /* Info */
        if (found && foundJdbc)
        {
            Inform("*** Server found: " + host + " ***");
            Inform("");
        }
        else if (!found && foundJdbc)
        {
            Inform("*** Server found: " + host + " (JDBC only) ***");
            Inform("");
        }
        else if (found && !foundJdbc)
        {
            Inform("ERROR: Server found: " + host + " - but no JDBC ***");
            Inform("Make sure that the Oracle Listener process is active");
            return;
        }
        else
        {
            Inform("ERROR: Server NOT found: " + host + "***");
            Inform("End Test: Make sure that you can ping the Server");
            return;
        }

        /*********************************************************************/

        Inform("Connect to DB: " + m_dbName);

        Inform("Connect with entered parameters");
        if (!TestJdbc(host, jdbcPort, m_dbName, m_uid, m_pwd))
        {
            if (m_interrupted)
            {
                return;
            }

            if (jdbcPort != 1521)
            {
                Inform("Connect with standard JDBC port 1521");
                if (TestJdbc(host, 1521, m_dbName, m_uid, m_pwd))
                {
                    Inform("Please set port to 1521");
                    return;
                }

                if (m_interrupted)
                {
                    return;
                }
            }

            Inform("Connect with user system/manager");
            if (TestJdbc(host, 1521, m_dbName, "system", "manager"))
            {
                Inform("Please check ADEMPIERE user id and password");
                Inform(".... and please change SYSTEM password");
                return;
            }
        }

        Inform("*** Adempiere database found: " + host + ":" + jdbcPort + "/" + m_dbName + " ***");
        if (m_interrupted)
        {
            return;
        }

        /*********************************************************************/

        Inform("");
        Inform("Testing available application users:");
        TestAdempiereUsers(host, jdbcPort);

        Inform("");
        Inform("*** Test complete **");
    }

    /// <summary>
    /// Tests whether a host/port accepts a connection (Java <c>testHostPort(String, int)</c>).
    /// </summary>
    /// <param name="host">the host.</param>
    /// <param name="port">the port.</param>
    /// <returns><see langword="true"/> when the connection succeeded.</returns>
    private bool TestHostPort(string host, int port)
    {
        TcpClient? pingSocket = null;
        try
        {
            //	Resolve address and establish socket.
            var client = new TcpClient();
            client.Connect(host, port);
            pingSocket = client;
        }
        catch (SocketException exception) when (exception.SocketErrorCode == SocketError.HostNotFound)
        {
            Inform("  Unknown Host: " + exception);
        }
        catch (Exception exception)
        {
            Inform("  IO Exception: " + exception);
        }

        if (pingSocket is not null)
        {
            try
            {
                pingSocket.Close();
            }
            catch (Exception exception)
            {
                Inform("  IO close exception: " + exception);
            }

            Inform("  *** success ***");
            return true;
        }

        return false;
    }

    /// <summary>
    /// Tests the database connection (Java <c>testJDBC(String, int, String, String, String)</c>).
    /// </summary>
    /// <param name="host">the host.</param>
    /// <param name="port">the port.</param>
    /// <param name="sid">the database name.</param>
    /// <param name="uid">the user id.</param>
    /// <param name="pwd">the password.</param>
    /// <returns><see langword="true"/> when the client connection succeeded.</returns>
    private bool TestJdbc(string host, int port, string? sid, string? uid, string? pwd)
    {
        var ok = false;

        //	Java: "jdbc:oracle:thin:@//host:port/sid" — the port talks PostgreSQL, the only database it supports.
        var urlC = "postgresql://" + host + ":" + port + "/" + sid;
        try
        {
            Inform("  Trying Client connection URL=" + urlC + ", User=" + uid);
            var builder = new NpgsqlConnectionStringBuilder
            {
                Host = host,
                Port = port,
                Database = sid ?? string.Empty,
                Username = uid ?? string.Empty,
                Password = pwd ?? string.Empty,
            };
            using var con = new NpgsqlConnection(builder.ConnectionString);
            con.Open();
            Inform("  - connected");
            //
            Inform("  - Driver Name:\t" + con.GetType().FullName);
            Inform("  - Driver Version:\t" + typeof(NpgsqlConnection).Assembly.GetName().Version);
            Inform("  - DB Name:\t" + con.Database);
            Inform("  - DB Version:\t" + con.ServerVersion);
            //
            con.Close();
            Inform("  *** success ***");
            ok = true;
        }
        catch (Exception exception)
        {
            Inform("  ERROR: " + exception.Message);
        }

        //	The Java "server connection" used the Oracle OCI driver (jdbc:oracle:oci8:@), which has no .NET counterpart.
        Inform("  Server (OCI) connection is Oracle-specific - skipped by the PostgreSQL port");

        return ok;
    }

    /// <summary>
    /// Lists the active application users (Java <c>testAdempiereUsers(String, int)</c>).
    /// </summary>
    /// <param name="host">the host.</param>
    /// <param name="port">the port.</param>
    private void TestAdempiereUsers(string host, int port)
    {
        const string sql = "SELECT Name, Password FROM AD_User WHERE IsActive='Y'";
        var urlC = "postgresql://" + host + ":" + port + "/" + m_dbName;
        try
        {
            Inform("  - Client connection URL=" + urlC + ", User=" + m_uid);
            var builder = new NpgsqlConnectionStringBuilder
            {
                Host = host,
                Port = port,
                Database = m_dbName ?? string.Empty,
                Username = m_uid ?? string.Empty,
                Password = m_pwd ?? string.Empty,
            };
            using var con = new NpgsqlConnection(builder.ConnectionString);
            con.Open();
            Inform("  - connected");
            using var stmt = con.CreateCommand();
            stmt.CommandText = sql;
            Inform("  - statement created");
            using var rs = stmt.ExecuteReader();
            Inform("  - query executed listing active application users:");
            while (rs.Read())
            {
                var user = rs.GetString(0);
                var password = rs.GetString(1);
                var answer = ">>  User = " + user;
                if ((string.Equals(user, "System", StringComparison.Ordinal)
                     || string.Equals(user, "SuperUser", StringComparison.Ordinal))
                    && string.Equals(password, "System", StringComparison.Ordinal))
                {
                    answer += "  with standard password (should be changed)";
                }

                Inform(answer);
            }

            rs.Close();
            Inform("  - query closed");
            stmt.Dispose();
            Inform("  - statement closed");
            con.Close();
            Inform("  - connection closed");
        }
        catch (Exception exception)
        {
            Inform("  ERROR: " + exception.Message);
        }
    }
}
