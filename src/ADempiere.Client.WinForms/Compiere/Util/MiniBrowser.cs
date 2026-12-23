using Adempiere.Plaf;
using Compiere.Swing;

namespace Compiere.Util;

/// <summary>
/// Mini browser window that shows a URL. Port of <c>org.compiere.util.MiniBrowser</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JDialog</c> → the ported <see cref="CDialog"/> (a <see cref="Form"/>); <c>JEditorPane</c> →
/// <see cref="CTextPane"/> and <c>JScrollPane</c> → <see cref="CScrollPane"/>.</item>
/// <item><c>JDialog.DISPOSE_ON_CLOSE</c> is WinForms' modal-close behaviour and is what <see cref="CDialog"/> documents;
/// <c>getContentPane()</c> disappears because a WinForms form is its own content pane.</item>
/// <item><c>editorPane.setPage(URL)</c> — the ported <see cref="CTextPane"/> wraps a <see cref="RichTextBox"/>, which renders
/// RTF/plain text and <b>not</b> HTML (the gap is declared on <see cref="CTextPane"/> itself). The page is therefore loaded
/// through <see cref="System.Net.Http.HttpClient"/> (HTTP/HTTPS) or <see cref="File.ReadAllText(string)"/> (file URLs) and
/// set as text; there is no HTML rendering engine in the port.</item>
/// <item><c>showCenterScreen</c> → <see cref="AdempierePLAF.ShowCenterScreen(Form?)"/>; the Java dialog is modeless, so it is
/// shown modeless here too.</item>
/// <item><c>scrollPane.setPreferredSize(new Dimension(500,500))</c> has no WinForms counterpart: it becomes
/// <see cref="Control.MinimumSize"/> and the client area is sized from it (Java's <c>pack()</c> in the centring helper).</item>
/// <item>Java extends <c>JDialog</c> directly and therefore does not strip title mnemonics; the port derives from
/// <see cref="CDialog"/>, whose title removes a single <c>&amp;</c> — a cosmetic difference that only shows for URLs
/// containing an ampersand.</item>
/// </list>
/// </remarks>
public class MiniBrowser : CDialog
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = 9084820549169098075L;

    /// <summary>Scroll pane (Java <c>scrollPane</c>).</summary>
    private readonly CScrollPane m_scrollPane = new();

    /// <summary>Editor pane (Java <c>editorPane</c>).</summary>
    private readonly CTextPane m_editorPane = new();

    /// <summary>Default constructor (Java <c>MiniBrowser()</c>).</summary>
    public MiniBrowser()
        : this(null)
    {
    }

    /// <summary>Creates a mini browser with a URL (Java <c>MiniBrowser(String)</c>).</summary>
    /// <param name="url">the URL.</param>
    public MiniBrowser(string? url)
    {
        //	Java: setDefaultCloseOperation(JDialog.DISPOSE_ON_CLOSE).
        try
        {
            JbInit();
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception);
        }

        SetURL(url);
        AdempierePLAF.ShowCenterScreen(this);
    }

    /// <summary>Static initialisation (Java <c>jbInit()</c>).</summary>
    private void JbInit()
    {
        //	Java: scrollPane.setPreferredSize(new Dimension(500,500)).
        m_scrollPane.MinimumSize = new Size(500, 500);
        Controls.Add(m_scrollPane);
        m_scrollPane.Dock = DockStyle.Fill;
        //	Java: scrollPane.getViewport().add(editorPane, null) — the ported pane is its own viewport.
        m_scrollPane.GetViewport().Controls.Add(m_editorPane);
        m_editorPane.Dock = DockStyle.Fill;

        //	Java's pack() has no counterpart.
        ClientSize = new Size(520, 520);
    }

    /// <summary>Sets the URL and loads its content (Java <c>setURL(String)</c>).</summary>
    /// <param name="url">the URL, or <see langword="null"/> for the Adempiere home page.</param>
    private void SetURL(string? url)
    {
        var myURL = string.IsNullOrEmpty(url) ? "http://www.adempiere.org" : url;
        //	Java: this.setTitle(myURL).
        Text = myURL;

        //	Set URL.
        Uri? realUrl = null;
        try
        {
            realUrl = new Uri(myURL);
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine("MiniBrowser.setURL (set) - " + exception);
        }

        if (realUrl is null)
        {
            return;
        }

        //	Open.
        try
        {
            m_editorPane.SetText(LoadContent(realUrl));
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine("MiniBrowser.setURL (open) - " + exception);
        }
    }

    /// <summary>
    /// Loads the page content: a local file for <c>file:</c> URLs, the HTTP response body otherwise (the substitute for
    /// <c>JEditorPane.setPage(URL)</c>, see the class remarks).
    /// </summary>
    /// <param name="url">the URL.</param>
    /// <returns>the page text.</returns>
    private static string LoadContent(Uri url)
    {
        if (url.IsFile)
        {
            return File.ReadAllText(url.LocalPath);
        }

        using var client = new System.Net.Http.HttpClient();
        return client.GetStringAsync(url).GetAwaiter().GetResult();
    }
}
