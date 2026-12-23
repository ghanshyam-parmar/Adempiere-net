using System.Text;
using Compiere.Model;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps;

/// <summary>
/// Help and HTML window: the online help browser above an OK confirm panel, loaded from a window model, a URL or a help text.
/// Port of <c>org.compiere.apps.Help</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>CDialog</c> → the ported <see cref="CDialog"/>. Java has four constructors (a <c>Frame</c>/<c>JDialog</c> owner and a
/// <c>GridWindow</c>/<c>URL</c>/help-text payload); WinForms has one window type, so the two owner types collapse into
/// <see cref="Form"/> and the payload types stay distinct. <c>java.net.URL</c> → <see cref="Uri"/>.</item>
/// <item><c>JScrollPane</c> → <see cref="CScrollPane"/> (its own viewport); <c>setPreferredSize(new Dimension(500,400))</c> →
/// <see cref="Control.MinimumSize"/>; <c>createLoweredBevelBorder()</c> → <see cref="BorderStyle.Fixed3D"/> on the pane's
/// <see cref="Control.BorderStyle"/> (the ported pane has no border object).</item>
/// <item><c>OnlineHelp</c> → the ported <see cref="OnlineHelp"/> — <b>with its documented HTML gap</b>: the ported
/// <see cref="CTextPane"/> has no HTML renderer, so the help text is shown as plain text (the markup of
/// <c>getHelpDoc</c>/the help HTML is not laid out, and links are not clickable).</item>
/// <item><c>GridWindow.getHelpDoc(true)</c> is not ported (see the <c>GridWindow</c> remarks: it built an ECX/HTML document with
/// types the port does not have); <see cref="GetHelpDoc"/> rebuilds the same document text from the ported
/// <see cref="GridWindow"/>/<see cref="GridTab"/>/<see cref="GridField"/> accessors. Documented content gaps of that rebuild:
/// <c>GridField.getDescription()</c>/<c>getHelp()</c> are not exposed by the ported <see cref="GridField"/> (only
/// <see cref="GridField.GetHeader"/>), so the field description/help paragraphs are omitted; the anchors and the
/// "up one level" links are rendered as plain text because the pane cannot navigate them.</item>
/// <item><c>HTMLDocument</c>/<c>HTMLEditorKit</c> (<c>createDefaultDocument</c>, the <c>IgnoreCharsetDirective</c> property,
/// <c>setDocument</c>) have no counterpart: the generated document text is passed to the text pane, which is the closest
/// equivalent (there is no document model to configure).</item>
/// <item><see cref="ConfirmPanel"/> with only OK (Java <c>new ConfirmPanel()</c>); <c>addActionListener(this)</c> →
/// <see cref="ConfirmPanel.AddActionListener"/> plus the explicit <see cref="ConfirmPanel.WireButton"/> call the ported panel
/// needs; <c>actionPerformed</c> → <see cref="ActionPerformed"/><c>(string, Control?)</c>.</item>
/// <item><c>AEnv.positionCenterWindow(frame, this)</c> is not in the ported <see cref="AEnv"/> (it only centres on the screen):
/// <see cref="PositionCenterWindow"/> is the Java body over <see cref="Screen.WorkingArea"/>, as in the ported
/// <c>AChat</c>/<c>Attachment</c>. Like Java, the constructor only <b>positions</b> the window — the caller shows it (the Java
/// callers do <c>new Help(...).setVisible(true)</c>, which the port spells <c>Visible = true</c>).</item>
/// </list>
/// <para>All Java members are ported: the serial version, the four constructors, <c>mainPanel</c>, <c>info</c>,
/// <c>infoPane</c>, <c>confirmPanel</c>, <c>jbInit</c>, <c>loadInfo</c> and <c>actionPerformed</c>. The class has no nested
/// type.</para>
/// </remarks>
public class Help : CDialog
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = 2840473201179240876L;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(Help));

    private readonly CPanel m_mainPanel = new();
    private readonly OnlineHelp m_info = new();
    private readonly CScrollPane m_infoPane = new();
    private readonly ConfirmPanel m_confirmPanel = new();

    /// <summary>
    /// Help for a window model (Java <c>Help(Frame, String, GridWindow)</c>).
    /// </summary>
    /// <param name="frame">the parent window, or <see langword="null"/>.</param>
    /// <param name="title">the dialog title.</param>
    /// <param name="mWindow">the window model.</param>
    public Help(Form? frame, string? title, GridWindow mWindow)
        : base(frame, title, false)
    {
        try
        {
            JbInit();
            LoadInfo(mWindow);
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, string.Empty, ex);
        }

        PositionCenterWindow(frame, this);
    }

    /// <summary>
    /// Help for a URL (Java has two constructors here — <c>Help(Frame, String, URL)</c> and <c>Help(JDialog, String, URL)</c> —
    /// with identical bodies; WinForms has a single window type, so the owner types collapse into one constructor).
    /// </summary>
    /// <param name="owner">the parent frame or dialog, or <see langword="null"/>.</param>
    /// <param name="title">the dialog title.</param>
    /// <param name="url">the page to display.</param>
    public Help(Form? owner, string? title, Uri url)
        : base(owner, title, false)
    {
        try
        {
            JbInit();
            m_info.SetPage(url);
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, string.Empty, ex);
        }

        PositionCenterWindow(owner, this);
    }

    /// <summary>
    /// Help for a help text (Java <c>Help(Frame, String, String)</c>).
    /// </summary>
    /// <param name="frame">the parent window, or <see langword="null"/>.</param>
    /// <param name="title">the dialog title.</param>
    /// <param name="helpHtml">the help HTML text.</param>
    public Help(Form? frame, string? title, string helpHtml)
        : base(frame, title, false)
    {
        try
        {
            JbInit();
            m_info.SetContentType("text/html");
            m_info.SetEditable(false);
            m_info.BackColor = global::Adempiere.Plaf.AdempierePLAF.GetFieldBackground_Inactive();
            m_info.SetText(helpHtml);
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, "Help", ex);
        }

        PositionCenterWindow(frame, this);
    }

    /// <summary>
    /// Static layout (Java <c>jbInit</c>).
    /// </summary>
    private void JbInit()
    {
        //	Java: mainLayout.setHgap(2)/setVgap(2) — WinForms has no layout gaps; the children carry the margin.
        //	The Fill child is added first so the bottom child keeps its edge space.
        m_mainPanel.Dock = DockStyle.Fill;
        Controls.Add(m_mainPanel);
        m_infoPane.Dock = DockStyle.Fill;
        m_infoPane.MinimumSize = new Size(500, 400);
        //	Java: infoPane.setBorder(createLoweredBevelBorder()).
        m_infoPane.BorderStyle = BorderStyle.Fixed3D;
        m_mainPanel.Controls.Add(m_infoPane);
        m_confirmPanel.Dock = DockStyle.Bottom;
        m_mainPanel.Controls.Add(m_confirmPanel);
        //	Java: infoPane.getViewport().add(info) — the ported pane is its own viewport.
        m_info.Dock = DockStyle.Fill;
        m_infoPane.GetViewport().Controls.Add(m_info);
        m_confirmPanel.AddActionListener(ActionPerformed);
        //	The ported ConfirmPanel registers the listener but does not connect its buttons (Java's addActionListener did).
        m_confirmPanel.WireButton(m_confirmPanel.GetOKButton(), ConfirmPanel.A_OK);

        //	Java: pack() has no counterpart; the client area is sized from the Java preferred size plus the confirm bar.
        ClientSize = new Size(520, 460);
        MinimumSize = new Size(420, 320);
    }

    /// <summary>
    /// Loads the window help (Java <c>loadInfo</c>): the help document text of the window model.
    /// </summary>
    /// <param name="mWindow">the window model.</param>
    private void LoadInfo(GridWindow mWindow)
    {
        //	Java: WebDoc doc = mWindow.getHelpDoc(true); an HTMLDocument with IgnoreCharsetDirective; info.setText(doc);
        //	neither WebDoc nor the HTML document model is usable here, so the same document is generated as text.
        m_info.SetText(GetHelpDoc(mWindow));
    }

    /// <summary>
    /// Builds the window help document text (substitute for the unported <c>GridWindow.getHelpDoc(boolean)</c>).
    /// </summary>
    /// <remarks>
    /// The structure is Java's: the window description/help, a "Tabs" index, and per tab its header, description, a "Fields"
    /// index and one section per displayed field. Substitutions: the ECX elements (<c>p</c>/<c>i</c>/<c>h2</c>/<c>h3</c>/
    /// <c>h4</c>/<c>strong</c>/<c>table</c>/<c>a</c>) are emitted as the equivalent HTML tags (the ported <c>WebDoc</c> element tree
    /// does not expose them); <c>GridField.getDescription()/getHelp()</c> are not ported, so a field section carries only its
    /// header; <c>isDisplayed(false)</c> is the ported <see cref="GridField.IsDisplayed(bool)"/>; <c>initTab(i)</c> when the tab
    /// is not loaded → <see cref="GridTab.InitTab(bool)"/>.
    /// </remarks>
    /// <param name="window">the window model.</param>
    /// <returns>the document text.</returns>
    private static string GetHelpDoc(GridWindow window)
    {
        var ctx = Env.GetCtx();
        var nl = Environment.NewLine;
        var doc = new StringBuilder();
        void Append(string? text) => doc.Append(text).Append(nl);

        var title = Msg.GetMsg(ctx, "Window") + ": " + window.GetName();
        doc.Append("<html><head><title>").Append(title).Append("</title></head><body>").Append(nl);
        //	Window
        if (!string.IsNullOrEmpty(window.GetDescription()))
        {
            Append("<p><i>" + window.GetDescription() + "</i></p>");
        }

        if (!string.IsNullOrEmpty(window.GetHelp()))
        {
            Append("<p>" + window.GetHelp() + "</p>");
        }

        doc.Append("<a name=\"Tabs\"></a><h3 align=\"left\">Tabs</h3>").Append(nl);
        //	List of all tabs in the current window.
        var size = window.GetTabCount();
        doc.Append('<').Append('p').Append('>');
        for (var index = 0; index < size; index++)
        {
            var tab = window.GetTab(index);
            if (tab is null)
            {
                continue;
            }

            if (index > 0)
            {
                doc.Append(" | ");
            }

            doc.Append("<a href=\"#Tab").Append(index).Append("\">").Append(tab.GetName()).Append("</a>");
        }

        doc.Append("</p>").Append(nl);
        doc.Append("<p>&nbsp;</p>").Append(nl);

        //	For all tabs.
        for (var index = 0; index < size; index++)
        {
            var tab = window.GetTab(index);
            if (tab is null)
            {
                continue;
            }

            doc.Append("<table border=\"1px\" cellspacing=\"0\" width=\"100%\">").Append(nl);
            doc.Append("<tr><th><a name=\"Tab").Append(index).Append("\"></a><h2>")
                .Append(Msg.GetMsg(ctx, "Tab")).Append(": ").Append(tab.GetName()).Append("</h2></th>")
                .Append("<th>&nbsp;&nbsp;<a href=\"#Tabs\" title=\"Up one level\">..</a></th></tr>").Append(nl);
            doc.Append("<tr><th><i>")
                .Append(string.IsNullOrEmpty(tab.GetDescription()) ? "&nbsp;" : tab.GetDescription())
                .Append("</i></th></tr>").Append(nl);
            //	Description
            doc.Append("<tr><td colspan=\"2\">").Append(nl);
            if (!string.IsNullOrEmpty(tab.GetHelp()))
            {
                doc.Append("<p>").Append(tab.GetHelp()).Append("</p>").Append(nl);
            }

            //	Links to fields
            doc.Append("<a name=\"Fields").Append(index).Append("\"></a><h4 align=\"left\">Fields</h4>").Append(nl);
            if (!tab.IsLoadComplete())
            {
                _ = tab.InitTab(false);
            }

            doc.Append('<').Append('p').Append('>');
            for (var fieldIndex = 0; fieldIndex < tab.GetFieldCount(); fieldIndex++)
            {
                var field = tab.GetField(fieldIndex);
                //	Hidden fields should not be displayed - teo_sarca, [ 1667073 ].
                if (field is null || !field.IsDisplayed(false))
                {
                    continue;
                }

                var header = field.GetHeader();
                if (!string.IsNullOrEmpty(header))
                {
                    if (fieldIndex > 0)
                    {
                        doc.Append(" | ");
                    }

                    doc.Append("<a href=\"#Field").Append(index).Append('-').Append(fieldIndex).Append("\">")
                        .Append(header).Append("</a>");
                }
            }

            doc.Append("</p>").Append(nl);
            doc.Append("</td></tr>").Append(nl);

            //	For all fields.
            for (var fieldIndex = 0; fieldIndex < tab.GetFieldCount(); fieldIndex++)
            {
                var field = tab.GetField(fieldIndex);
                if (field is null || !field.IsDisplayed(false))
                {
                    continue;
                }

                var header = field.GetHeader();
                if (string.IsNullOrEmpty(header))
                {
                    continue;
                }

                doc.Append("<tr><td colspan=\"2\">").Append(nl);
                doc.Append("<a name=\"Field").Append(index).Append('-').Append(fieldIndex).Append("\"></a><h3>")
                    .Append(Msg.GetMsg(ctx, "Field")).Append(": ").Append(header).Append("</h3>").Append(nl);
                //	Java appends the field description/help here; the ported GridField does not expose them (documented).
                doc.Append("</td></tr>").Append(nl);
            }

            doc.Append("</table>").Append(nl);
            doc.Append("<p>&nbsp;</p>").Append(nl);
        }

        doc.Append("</body></html>");
        return doc.ToString();
    }

    /// <summary>
    /// Action listener: closes the dialog on OK (Java <c>actionPerformed</c>).
    /// </summary>
    /// <param name="actionCommand">the action command.</param>
    /// <param name="source">the control that raised the action.</param>
    public void ActionPerformed(string actionCommand, Control? source)
    {
        _ = source;
        if (actionCommand == ConfirmPanel.A_OK)
        {
            Dispose();
        }
    }

    /// <summary>
    /// Positions a window centred over its parent (Java <c>AEnv.positionCenterWindow</c>; the ported <see cref="AEnv"/> only
    /// centres on the screen, so the Java body is reproduced here).
    /// </summary>
    /// <param name="parent">the parent window, or <see langword="null"/>.</param>
    /// <param name="window">the window to position.</param>
    private static void PositionCenterWindow(Form? parent, Form window)
    {
        if (parent is null)
        {
            AEnv.PositionCenterScreen(window);
            return;
        }

        var screen = Screen.FromControl(window).WorkingArea;

        var size = window.Size;
        if (size.Height > screen.Height)
        {
            size.Height = screen.Height;
        }

        if (size.Width > screen.Width)
        {
            size.Width = screen.Width;
        }

        window.Size = size;

        var parentBounds = parent.Bounds;
        if (parentBounds.X == parentBounds.Y && parentBounds.X == 0)
        {
            AEnv.PositionCenterScreen(window);
            return;
        }

        var x = parentBounds.X + ((parentBounds.Width - size.Width) / 2);
        if (x < 0)
        {
            x = 0;
        }

        var y = parentBounds.Y + ((parentBounds.Height - size.Height) / 2);
        if (y < 0)
        {
            y = 0;
        }

        if (x + size.Width > screen.Width)
        {
            x = screen.Width - size.Width;
        }

        if (y + size.Height > screen.Height)
        {
            y = screen.Height - size.Height;
        }

        window.StartPosition = FormStartPosition.Manual;
        window.Location = new Point(screen.X + x, screen.Y + y);
    }
}
