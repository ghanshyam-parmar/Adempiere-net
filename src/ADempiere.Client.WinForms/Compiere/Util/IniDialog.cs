using Adempiere.Plaf;
using Compiere.Swing;
using IniResBundle = Compiere.Util.IniRes.IniRes;

namespace Compiere.Util;

/// <summary>
/// Licence dialog: shows the Adempiere licence text and exits the application (status 10) unless it is accepted.
/// Port of <c>org.compiere.util.IniDialog</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JDialog</c> → the ported <see cref="CDialog"/>; <c>JEditorPane</c> → <see cref="CTextPane"/>,
/// <c>JScrollPane</c> → <see cref="CScrollPane"/>, <c>JLabel</c>/<c>JButton</c>/<c>CPanel</c> → <see cref="CLabel"/>/
/// <see cref="CButton"/>/<see cref="CPanel"/>. The Java <c>mainLayout</c>/<c>southLayout</c> objects (BorderLayout/FlowLayout)
/// have no WinForms counterpart: the same arrangement is expressed by the docking order and the flow direction.</item>
/// <item><c>ResourceBundle.getBundle("org.compiere.util.IniRes")</c> → the ported
/// <see cref="Compiere.Util.IniRes.IniRes.GetContents"/> dictionary. The Java <c>getString(key)</c> member does not exist on
/// the ported class, so <see cref="GetRes"/> reads the dictionary here.</item>
/// <item><c>ClassLoader.getResource("org/compiere/license.html")</c> — the port has no class path: the licence file is read
/// from the executable directory or the ADempiere home, and the Java fallback URL
/// <c>http://www.adempiere.org/license.htm</c> is downloaded when neither file exists.</item>
/// <item><c>licensePane.setPage(URL)</c> — the ported <see cref="CTextPane"/> renders RTF/plain text, not HTML (the gap is
/// declared on that class). The licence text is therefore loaded as text; there is no HTML rendering engine in the port.</item>
/// <item><c>setModal(true)</c> plus <c>AdempierePLAF.showCenterScreen(this)</c>: the Java call blocks because the dialog is
/// modal. The ported <see cref="AdempierePLAF.ShowCenterScreen"/> only shows a form modeless, so this dialog is positioned
/// centre-screen and shown with <see cref="Form.ShowDialog()"/>, which is the same blocking behaviour.</item>
/// <item><c>AdempierePLAF.getOKButton()</c>/<c>getCancelButton()</c> (Java <c>org.adempiere.plaf</c>) → the ported
/// <see cref="Adempiere.Plaf.AdempierePLAF.GetOKButton"/>/<see cref="Adempiere.Plaf.AdempierePLAF.GetCancelButton"/>.</item>
/// <item><c>dispose()</c> → the override of <see cref="Form.Dispose(bool)"/> (a WinForms form's <c>Dispose()</c> is not
/// virtual); a closed dialog that was not accepted still rejects the licence, exactly as Java does.</item>
/// <item><c>System.exit(10)</c> → <see cref="Environment.Exit(int)"/>; <c>java.util.logging.Logger</c> →
/// <see cref="CLogger"/>.</item>
/// <item><c>scrollPane.setPreferredSize(new Dimension(700,400))</c> has no counterpart: it becomes
/// <see cref="Control.MinimumSize"/> and the client area is sized explicitly (Java packed through the centring helper).</item>
/// </list>
/// </remarks>
public sealed class IniDialog : CDialog
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = -1469122685638342569L;

    /// <summary>Translation content (Java <c>s_res</c>).</summary>
    private static readonly IReadOnlyDictionary<string, string> s_res = IniResBundle.GetContents();

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(IniDialog));

    /// <summary>Whether the licence was accepted (Java <c>m_accept</c>).</summary>
    private bool m_accept;

    /// <summary>Main panel (Java <c>mainPanel</c>).</summary>
    private readonly CPanel m_mainPanel = new();

    /// <summary>Licence scroll pane (Java <c>scrollPane</c>).</summary>
    private readonly CScrollPane m_scrollPane = new();

    /// <summary>South panel (Java <c>southPanel</c>).</summary>
    private readonly CPanel m_southPanel = new();

    /// <summary>Reject button (Java <c>bReject</c>).</summary>
    private readonly CButton m_bReject = AdempierePLAF.GetCancelButton();

    /// <summary>Accept button (Java <c>bAccept</c>).</summary>
    private readonly CButton m_bAccept = AdempierePLAF.GetOKButton();

    /// <summary>South label (Java <c>southLabel</c>).</summary>
    private readonly CLabel m_southLabel = new();

    /// <summary>Licence pane (Java <c>licensePane</c>).</summary>
    private readonly CTextPane m_licensePane = new();

    /// <summary>
    /// Constructor: shows the licence and exits unless it is accepted (Java <c>IniDialog()</c>).
    /// </summary>
    public IniDialog()
        //	Java: super() then setModal(true) — the port records the modal mode on the base dialog.
        : base(null, null, true)
    {
        try
        {
            JbInit();
            var license = LoadLicense();
            if (license is null)
            {
                CmdReject();
                return;
            }

            m_licensePane.SetText(license);

            //	Java: AdempierePLAF.showCenterScreen(this) — blocks because the dialog is modal. The ported helper shows
            //	modeless, so the dialog is centred and shown modally instead.
            StartPosition = FormStartPosition.CenterScreen;
            ShowDialog();
        }
        catch (Exception exception)
        {
            Log.Log(LogLevel.Severe, "init", exception);
            CmdReject();
        }
    }

    /// <summary>Static layout (Java <c>jbInit()</c>).</summary>
    private void JbInit()
    {
        Text = "Adempiere - " + GetRes("Adempiere_License");
        m_southLabel.Text = GetRes("Do_you_accept");
        m_bReject.Text = GetRes("No");
        m_bAccept.Text = GetRes("Yes_I_Understand");
        //
        //	Java: setDefaultCloseOperation(JDialog.DISPOSE_ON_CLOSE); setModal(true) — handled by CDialog/ShowDialog.
        //
        m_mainPanel.Dock = DockStyle.Fill;
        Controls.Add(m_mainPanel);

        //	Java: setDefaultCloseOperation(JDialog.DISPOSE_ON_CLOSE) — closing the window disposes it, and an unaccepted
        //	licence is rejected (Java's dispose()); WinForms raises FormClosed for the window-close path.
        FormClosed += (_, _) =>
        {
            if (!m_accept)
            {
                CmdReject();
            }
        };

        m_bReject.ForeColor = global::Adempiere.Plaf.AdempierePLAF.GetTextColor_Issue();
        m_bReject.Click += (_, e) => ActionPerformed(e);
        m_bAccept.Click += (_, e) => AcceptAndClose(e);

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
        southLayout.Controls.Add(m_bAccept);
        southLayout.Controls.Add(m_bReject);

        m_licensePane.SetEditable(false);
        m_licensePane.SetContentType("text/html");
        //	Java: scrollPane.setPreferredSize(new Dimension(700, 400)).
        m_scrollPane.MinimumSize = new Size(700, 400);

        //	The Fill child is added first so the bottom child keeps its edge space (WinForms dock layout order).
        m_mainPanel.Controls.Add(m_scrollPane);
        m_scrollPane.Dock = DockStyle.Fill;
        //	Java: scrollPane.getViewport().add(licensePane, null) — the ported pane is its own viewport.
        m_scrollPane.GetViewport().Controls.Add(m_licensePane);
        m_licensePane.Dock = DockStyle.Fill;
        m_mainPanel.Controls.Add(m_southPanel);

        //	Java's pack() has no counterpart.
        ClientSize = new Size(720, 480);
    }

    /// <summary>
    /// Action listener: closes the dialog (Java <c>actionPerformed(ActionEvent)</c>).
    /// </summary>
    /// <param name="e">the event.</param>
    //	Java @Override: the ported CDialog.ActionPerformed is not virtual, so this hides it with new (as RecordInfo notes).
    public new void ActionPerformed(EventArgs e)
    {
        _ = e;
        Dispose();
    }

    /// <summary>Accepts the licence and closes the dialog (the accept branch of the Java <c>actionPerformed</c>).</summary>
    /// <param name="e">the event.</param>
    private void AcceptAndClose(EventArgs e)
    {
        m_accept = true;
        ActionPerformed(e);
    }

    /// <summary>
    /// Whether the licence was accepted (Java <c>isAccepted()</c>).
    /// </summary>
    /// <returns><see langword="true"/> when accepted.</returns>
    public bool IsAccepted() => m_accept;

    /// <summary>
    /// Rejects the licence and exits with status 10 (Java <c>cmd_reject()</c>).
    /// </summary>
    public void CmdReject()
    {
        var info = "License rejected or expired";
        var translated = GetRes("License_rejected");
        if (!string.IsNullOrEmpty(translated))
        {
            info = translated;
        }

        Log.Severe(info);
        Environment.Exit(10);
    }

    /// <summary>
    /// Disposes the dialog; an unaccepted licence is rejected (Java <c>dispose()</c>).
    /// </summary>
    /// <param name="disposing">whether managed resources are being disposed.</param>
    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing && !m_accept)
        {
            CmdReject();
        }
    }

    /// <summary>
    /// Displays the licence and exits if it is rejected (Java <c>accept()</c>).
    /// </summary>
    /// <returns><see langword="true"/> when accepted.</returns>
    public static bool Accept()
    {
        var dialog = new IniDialog();
        if (dialog.IsAccepted())
        {
            Log.Info("License Accepted");
            return true;
        }

        Environment.Exit(10);
        return false; //	never executed.
    }

    /// <summary>
    /// Returns a translation, or <see langword="null"/> when the key is missing (Java <c>ResourceBundle.getString</c>).
    /// </summary>
    /// <param name="key">the key.</param>
    /// <returns>the translation.</returns>
    private static string? GetRes(string key) => s_res.TryGetValue(key, out var value) ? value : null;

    /// <summary>
    /// Loads the licence text: the deployed <c>license.html</c>, else the Java fallback URL
    /// <c>http://www.adempiere.org/license.htm</c> (the substitute for the Java class-path resource).
    /// </summary>
    /// <returns>the licence text, or <see langword="null"/> when it cannot be obtained.</returns>
    private static string? LoadLicense()
    {
        string[] candidates =
        [
            Path.Combine(AppContext.BaseDirectory, "license.html"),
            Path.Combine(Ini.GetAdempiereHome(), "license.html"),
            Path.Combine(Directory.GetCurrentDirectory(), "license.html"),
        ];
        foreach (var candidate in candidates)
        {
            try
            {
                if (File.Exists(candidate))
                {
                    return File.ReadAllText(candidate);
                }
            }
            catch (IOException exception)
            {
                Log.Warning("No license in resource " + candidate + " - " + exception.Message);
            }
        }

        //	Java: url = new URL("http://www.adempiere.org/license.htm").
        Log.Warning("No license in resource ");
        try
        {
            using var client = new System.Net.Http.HttpClient();
            return client.GetStringAsync("http://www.adempiere.org/license.htm").GetAwaiter().GetResult();
        }
        catch (Exception exception)
        {
            Log.Warning("License not available: " + exception.Message);
            return null;
        }
    }
}
