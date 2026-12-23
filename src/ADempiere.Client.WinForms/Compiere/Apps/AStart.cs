namespace Compiere.Apps;

/// <summary>
/// Stand-alone launcher/embedder of the application: the legacy applet wrapper that hosts the client in a container and can
/// also open it in a frame. Port of <c>org.compiere.apps.AStart</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>javax.swing.JApplet</c>. There is no applet host in .NET and <c>JApplet</c> is a
/// <c>Container</c>, not a window, so the port derives from <see cref="UserControl"/>: it keeps the container role and the
/// same lifecycle entry points, which the host calls in the same order (<see cref="Init"/>, <see cref="Start"/>,
/// <see cref="Stop"/>, <see cref="Destroy"/>).</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JApplet</c> → <see cref="UserControl"/>; <c>setSize(Dimension)</c> → <see cref="Control.Size"/> with a
/// <see cref="Size"/>.</item>
/// <item><c>getParameter(key)</c> (the inherited applet parameter) has no counterpart: there is no HTML/applet parameter
/// source, so <see cref="GetParameter(string, string?)"/> reads a process environment variable when
/// <see cref="SetStandAlone"/> selected stand-alone mode and otherwise returns the supplied default (Java returned the
/// parameter or the default). This is documented, not invented behaviour: without an applet host there is nothing to
/// read.</item>
/// <item>The static initializer's <c>UIManager.setLookAndFeel(system)</c> → <see cref="Application.EnableVisualStyles"/>
/// in the static constructor; the Java code swallowed the exception, and the port does the same (visual styles can also be
/// enabled by the host process).</item>
/// <item><c>JFrame</c> in the launcher <c>main</c> → <see cref="Form"/>; <c>BorderLayout.CENTER</c> → <see cref="DockStyle.Fill"/>;
/// <c>Toolkit.getDefaultToolkit().getScreenSize()</c> → <see cref="Screen.PrimaryScreen"/> bounds;
/// <c>frame.setVisible(true)</c> → <see cref="Application.Run(Form)"/>, which starts the message loop exactly as the AWT
/// event thread did and (the WinForms equivalent of <c>EXIT_ON_CLOSE</c>) ends the application when the frame closes.</item>
/// <item>Java's <c>main(String[])</c> is ported as <see cref="RunStandalone"/> — the WinForms project already has its entry
    /// point (<c>Adempiere.Main</c>) and a second <c>Main</c> in the same assembly is a competing entry point (CS0017). The body
/// is unchanged.</item>
/// </list>
/// </remarks>
public sealed class AStart : UserControl
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 2871413592908347578L;

    /// <summary>Whether the launcher runs stand-alone rather than hosted (Java <c>isStandalone</c>).</summary>
    private bool isStandalone;

    /// <summary>Constructs the applet (Java <c>AStart()</c>).</summary>
    public AStart()
    {
    }

    /// <summary>
    /// Initializes the look and feel (Java's static initializer: <c>UIManager.setLookAndFeel(system)</c>).
    /// </summary>
    static AStart()
    {
        try
        {
            Application.EnableVisualStyles();
        }
        catch (Exception)
        {
            //	Java swallowed the exception as well.
        }
    }

    /// <summary>
    /// Gets a parameter value (Java <c>getParameter(String, String)</c>): the environment variable in stand-alone mode,
    /// otherwise the default (see the type remarks — there is no applet parameter source).
    /// </summary>
    /// <param name="key">the parameter name.</param>
    /// <param name="def">the default value.</param>
    /// <returns>the value, or <paramref name="def"/>.</returns>
    public string? GetParameter(string key, string? def)
        => isStandalone ? Environment.GetEnvironmentVariable(key) ?? def : def;

    /// <summary>Initializes the applet (Java <c>init</c>): builds the component tree, reporting failures to the console.</summary>
    public void Init()
    {
        try
        {
            JbInit();
        }
        catch (Exception e)
        {
            //	Java: e.printStackTrace().
            Console.Error.WriteLine(e);
        }
    }

    /// <summary>Component initialization: sets the applet size (Java <c>jbInit</c>).</summary>
    /// <exception cref="Exception">declared by Java; C# has no checked exceptions, so the signature is kept for parity.</exception>
    private void JbInit()
    {
        Size = new Size(400, 300);
    }

    /// <summary>Starts the applet (Java <c>start</c>); the Java body is empty, nothing is started.</summary>
    public void Start()
    {
    }

    /// <summary>Stops the applet (Java <c>stop</c>); the Java body is empty.</summary>
    public void Stop()
    {
    }

    /// <summary>Destroys the applet (Java <c>destroy</c>); the Java body is empty.</summary>
    public void Destroy()
    {
    }

    /// <summary>The applet information (Java <c>getAppletInfo</c>).</summary>
    /// <returns><c>"Start Applet"</c>.</returns>
    public string GetAppletInfo() => "Start Applet";

    /// <summary>The parameter information (Java <c>getParameterInfo</c>).</summary>
    /// <returns>always <see langword="null"/>, as in Java.</returns>
    public string[][]? GetParameterInfo() => null;

    /// <summary>Selects stand-alone mode (Java <c>setStandAlone</c>).</summary>
    /// <param name="ok">whether the launcher runs stand-alone.</param>
    public void SetStandAlone(bool ok) => isStandalone = ok;

    /// <summary>
    /// Stand-alone launcher (Java <c>main(String[])</c>): creates the "applet", puts it in a frame, centres the frame on the
    /// screen and runs the message loop.
    /// </summary>
    /// <param name="args">command-line arguments (unused, as in Java).</param>
    public static void RunStandalone(string[] args)
    {
        _ = args;

        var applet = new AStart();
        applet.isStandalone = true;

        var frame = new Form();
        //	Java: frame.setDefaultCloseOperation(EXIT_ON_CLOSE) — Application.Run does that when the main form closes.
        frame.Text = "Start Applet";
        applet.Dock = DockStyle.Fill;
        frame.Controls.Add(applet);
        applet.Init();
        applet.Start();
        frame.ClientSize = new Size(400, 320);
        var d = Screen.PrimaryScreen?.Bounds ?? Rectangle.Empty;
        frame.Location = new Point(
            (d.Width - frame.Width) / 2,
            (d.Height - frame.Height) / 2);
        Application.Run(frame);
    }
}
