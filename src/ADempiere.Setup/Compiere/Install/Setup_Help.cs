using Compiere.Apps;
using Compiere.Swing;

namespace Compiere.Install;

/// <summary>
/// Setup Online Help: the modal dialog that shows the online server-setup help page. Port of
/// <c>org.compiere.install.Setup_Help</c> (Java 173 lines).
/// </summary>
/// <remarks>
/// <para>The dialog keeps Java's layout: a main panel with the help browser in a scroll pane (CENTER) and an OK button row
/// (SOUTH), the title "<i>Adempiere Server Setup Help</i>", the 600×400 preferred size of the browser and the same
/// positioning over the parent window. It is shown modally, like Java's <c>JDialog(parent, true)</c>.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JDialog</c> → the ported <see cref="CDialog"/> (a <see cref="Form"/>); Java's two constructors
/// (<c>JDialog(Frame, boolean)</c> and <c>JDialog(Dialog, boolean)</c>) collapse into one taking a <see cref="Form"/>, because
/// WinForms has a single window type for frames and dialogs. Java's modal flag is kept: the port shows the dialog with
/// <see cref="Form.ShowDialog()"/>, which blocks until it is disposed, exactly like <c>setVisible(true)</c> on a modal
/// <c>JDialog</c>.</item>
/// <item><c>JPanel</c> → <see cref="CPanel"/>; <c>JButton</c> → <see cref="CButton"/>; <c>JScrollPane</c> →
/// <see cref="CScrollPane"/>; <c>JEditorPane</c>/<c>OnlineHelp</c> → the ported <see cref="OnlineHelp"/> (a
/// <see cref="CTextPane"/>).</item>
/// <item><c>BorderLayout</c> (the <c>mainLayout</c> field) → the ported <see cref="Compiere.Swing.Layout.BorderLayout"/>;
/// <c>southPanel</c>'s default <c>FlowLayout</c> (the OK button centred in its row) → the ported
/// <see cref="Compiere.Swing.Layout.FlowLayout"/> installed on the panel.</item>
/// <item><c>centerScrollPane.getViewport().add(editorPane, null)</c> → <see cref="CScrollPane.GetViewport"/> and
/// <see cref="Control.Controls"/> (the ported scroll pane is its own viewport); <c>setPreferredSize(new Dimension(600, 400))</c>
/// → <see cref="Control.MinimumSize"/> (Java's pack sizes the dialog from it).</item>
/// <item><c>enableEvents(AWTEvent.WINDOW_EVENT_MASK)</c> has no counterpart: WinForms always raises the window events.
/// <c>processWindowEvent(WINDOW_CLOSING)</c> → <c>dispose()</c> is WinForms' behaviour for a dialog shown with
/// <see cref="Form.ShowDialog()"/> (see <see cref="CDialog"/>), so no override is carried.</item>
/// <item><c>pack()</c> has no counterpart: the client area is sized from the main panel's preferred size (the 600×400
/// browser plus the OK row), the same substitution <c>Help</c>/<c>MiniBrowser</c> document. The Java <c>getSize()</c>/
/// <c>getLocation()</c> centring over the parent becomes <see cref="Control.Size"/>/<see cref="Control.Location"/> arithmetic
/// with an explicit <see cref="FormStartPosition.Manual"/> start position.</item>
/// <item><c>ActionListener</c>/<c>ActionEvent.getSource()</c> → <see cref="ActionPerformed"/><c>(EventArgs)</c>: the only
/// listener Java added is the OK button, and its branch calls <c>dispose()</c>, so the port's handler disposes the dialog.</item>
/// <item><b>Help-page loading.</b> Java's <c>editorPane.setPage("http://wiki.adempiere.net/ServerSetupHelp")</c> is the
/// synchronous <c>JEditorPane.setPage(URL)</c>, which throws <see cref="IOException"/> when the page cannot be loaded; its
/// catch branch replaces the page with the <c>PleaseCheck</c>/<c>UnableToConnect</c> message. The ported
/// <see cref="OnlineHelp.SetPage(Uri)"/> loads the page asynchronously and reports a load failure with its own error page
/// (the port has no HTML renderer, see the <see cref="OnlineHelp"/> remarks); the Java catch is kept for a synchronous
/// failure (for example an invalid URI) and keeps Java's exact fallback text.</item>
/// <item><c>ResourceBundle.getBundle("org.compiere.install.SetupRes")</c> → the ported <see cref="SetupRes"/> bundle.</item>
/// </list>
/// </remarks>
public class Setup_Help : CDialog
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = 7299630217823615456L;

    /// <summary>Translation bundle (Java <c>static ResourceBundle res</c>).</summary>
    private static readonly SetupRes s_res = new();

    /// <summary>The help page Java loads (the literal URL of <c>dynInit</c>).</summary>
    private const string HelpUrl = "http://wiki.adempiere.net/ServerSetupHelp";

    /// <summary>Main panel (Java <c>mainPanel</c>).</summary>
    private readonly CPanel mainPanel = new();

    /// <summary>South panel with the OK button (Java <c>southPanel</c>; Java's default <c>FlowLayout</c>).</summary>
    private readonly CPanel southPanel = new();

    /// <summary>OK button (Java <c>bOK</c>).</summary>
    private readonly CButton bOK = new();

    /// <summary>Layout of the main panel (Java <c>mainLayout</c>, a <c>new BorderLayout()</c> with Java's zero gaps).</summary>
    private readonly Compiere.Swing.Layout.BorderLayout mainLayout = new();

    /// <summary>Flow layout of the south panel (Java's <c>CPanel</c> default: centered, gap 5/5).</summary>
    private readonly Compiere.Swing.Layout.FlowLayout southLayout = new();

    /// <summary>Scroll pane around the help browser (Java <c>centerScrollPane</c>).</summary>
    private readonly CScrollPane centerScrollPane = new();

    /// <summary>Help browser (Java <c>editorPane = new OnlineHelp()</c>).</summary>
    private readonly OnlineHelp editorPane = new();

    /// <summary>
    /// Creates, positions and shows the help dialog (Java <c>Setup_Help(Frame)</c> / <c>Setup_Help(Dialog)</c>): the
    /// constructor blocks until the dialog is closed, because it is modal.
    /// </summary>
    /// <param name="parent">the parent window, or <see langword="null"/>.</param>
    public Setup_Help(Form? parent)
        : base(parent, true)	//	Java: super(parent, true) — modal
    {
        Init(parent);
    }	//	Setup_Help

    /// <summary>
    /// Constructor initialisation (Java <c>init(Window parent)</c>): builds and fills the dialog, centres it over the parent,
    /// sizes it and shows it modally.
    /// </summary>
    /// <param name="parent">the parent window, or <see langword="null"/>.</param>
    /// <remarks>
    /// Java computes the location from the parent's size/location and the dialog's preferred size, then packs and shows it,
    /// swallowing any exception of that last step; the port reproduces that order. Because a WinForms dialog shown with
    /// <see cref="Form.ShowDialog()"/> blocks inside this constructor, the Java caller's single
    /// <c>new Setup_Help(this)</c> keeps its meaning.
    /// </remarks>
    private void Init(Form? parent)
    {
        //	Java: enableEvents(AWTEvent.WINDOW_EVENT_MASK) — WinForms raises the window events without registration.
        try
        {
            JbInit();
            DynInit();
        }
        catch (Exception exception)
        {
            //	Java: e.printStackTrace().
            Console.Error.WriteLine(exception);
        }

        if (parent is not null)
        {
            //	Java: Dimension dlgSize = getPreferredSize(); Dimension frmSize = parent.getSize(); Point loc = parent.getLocation();
            //	setLocation((frmSize.width - dlgSize.width) / 2 + loc.x, (frmSize.height - dlgSize.height) / 2 + loc.y).
            var dialogSize = GetPreferredSize(Size.Empty);
            if (dialogSize.Width <= 0 || dialogSize.Height <= 0)
            {
                dialogSize = ClientSize;	//	the size jbInit derived from the content
            }

            var frameSize = parent.Size;
            var location = parent.Location;
            StartPosition = FormStartPosition.Manual;
            Location = new Point(
                ((frameSize.Width - dialogSize.Width) / 2) + location.X,
                ((frameSize.Height - dialogSize.Height) / 2) + location.Y);
        }

        try
        {
            //	Java: pack(); setVisible(true) — pack() has no counterpart (jbInit sizes the client area) and the modal show
            //	blocks exactly as a modal JDialog does.
            ShowDialog();
        }
        catch (Exception)
        {
            //	Java swallowed the exception of pack()/setVisible() as well.
        }
    }	//	init

    /// <summary>
    /// Static layout (Java <c>jbInit()</c>): the title, the main panel with the browser in the centre and the OK row at the
    /// bottom.
    /// </summary>
    private void JbInit()
    {
        //	Java: this.setTitle(res.getString("AdempiereServerSetup") + " " + res.getString("Help")).
        Text = s_res.GetString("AdempiereServerSetup") + " " + s_res.GetString("Help");

        //	Java: mainPanel.setLayout(mainLayout).
        mainPanel.Name = "mainPanel";
        mainPanel.Dock = DockStyle.Fill;
        mainPanel.SetLayout(mainLayout);
        Controls.Add(mainPanel);

        //	Java: bOK.setText(res.getString("Ok")); bOK.addActionListener(this).
        bOK.Text = s_res.GetString("Ok");
        bOK.Click += (_, e) => ActionPerformed(e);

        //	Java: southPanel.add(bOK, null) — the CPanel default FlowLayout centres the button in its row.
        southPanel.Name = "southPanel";
        southPanel.SetLayout(southLayout);
        southLayout.Add(southPanel, bOK);

        //	Java: mainPanel.add(southPanel, BorderLayout.SOUTH).
        mainLayout.Add(mainPanel, southPanel, Compiere.Swing.Layout.BorderLayout.SOUTH);
        //	Java: setResizable(true) — the WinForms default border is resizable, nothing to set.

        //	Java: centerScrollPane.setPreferredSize(new Dimension(600, 400)).
        centerScrollPane.MinimumSize = new Size(600, 400);
        //	Java: mainPanel.add(centerScrollPane, BorderLayout.CENTER).
        mainLayout.Add(mainPanel, centerScrollPane, Compiere.Swing.Layout.BorderLayout.CENTER);
        //	Java: centerScrollPane.getViewport().add(editorPane, null) — the ported pane is its own viewport.
        editorPane.Dock = DockStyle.Fill;
        centerScrollPane.GetViewport().Controls.Add(editorPane);

        //	Java's pack() has no counterpart: the dialog takes the preferred size of the main panel (the 600x400 browser plus
        //	the OK row). The fallback keeps the dialog usable when the layout cannot report a preferred size yet.
        var preferred = mainPanel.GetPreferredSize(Size.Empty);
        ClientSize = preferred.Width > 0 && preferred.Height > 0 ? preferred : new Size(600, 440);
    }	//	jbInit

    /// <summary>
    /// Sets the content (Java <c>dynInit()</c>): loads the online server-setup help page, or shows Java's fallback text when
    /// the page cannot be loaded synchronously.
    /// </summary>
    /// <remarks>
    /// The ported <see cref="OnlineHelp.SetPage(Uri)"/> loads asynchronously and reports its own failure page, so the Java
    /// <c>IOException</c> branch only runs for a synchronous failure (see the type remarks); its text is Java's verbatim
    /// concatenation, including the tab before the support URL.
    /// </remarks>
    private void DynInit()
    {
        try
        {
            //	Java: editorPane.setPage("http://wiki.adempiere.net/ServerSetupHelp").
            editorPane.SetPage(new Uri(HelpUrl));
        }
        catch (IOException)
        {
            //	Java: editorPane.setText(res.getString("PleaseCheck") + "\thttp://www.adempiere.org/support <p>("
            //	+ res.getString("UnableToConnect") + ")").
            editorPane.SetText(s_res.GetString("PleaseCheck")
                + "\thttp://www.adempiere.org/support <p>("
                + s_res.GetString("UnableToConnect") + ")");
        }
    }	//	dynInit

    /// <summary>
    /// Action listener (Java <c>actionPerformed(ActionEvent)</c>): closes the dialog.
    /// </summary>
    /// <param name="e">the event.</param>
    //	Java @Override: the ported CDialog.ActionPerformed is not virtual, so this hides it with new (as IniDialog documents).
    public new void ActionPerformed(EventArgs e)
    {
        _ = e;
        //	Java: if (e.getSource() == bOK) dispose() — bOK is the only listener Java registered.
        Dispose();
    }	//	actionPerformed
}	//	Setup_Help
