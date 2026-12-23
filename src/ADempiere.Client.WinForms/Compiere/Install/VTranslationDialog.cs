using Compiere.Apps;
using Compiere.Apps.Forms;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Install;

/// <summary>
/// Translation import/export dialog: chooses the client, the language and the translation table and imports or exports the
/// translation XML files. Port of <c>org.compiere.install.VTranslationDialog</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <see cref="TranslationController"/>, implements <c>FormPanel</c> and <c>ActionListener</c>, and is
/// registered as a form so it runs inside a <c>FormFrame</c>. The port keeps that shape: it derives from
/// <see cref="TranslationController"/>, implements <see cref="FormPanel"/> and keeps every field, <c>jbInit</c>,
/// <c>dynInit</c>, <c>init</c>, <c>dispose</c> and <c>actionPerformed</c>.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>FormPanel.init(int, FormFrame)</c> → <see cref="Init"/>; the ported <see cref="FormFrame"/> is the host, and
/// <c>getContentPane()</c> returns the hosting <see cref="Form"/> whose controls receive the panel and the status bar
/// (dock: fill for the panel, bottom for the status bar).</item>
/// <item><c>FormPanel.dispose()</c> → <see cref="Dispose"/>: Java disposed the <c>FormFrame</c>; the port disposes the frame
/// the form was initialised with (the same body as Java's, and no base-class clash because the class is not a
/// <see cref="Control"/>).</item>
/// <item><c>JComboBox</c> → <see cref="CComboBox"/>; <c>JLabel</c> → <see cref="CLabel"/>; <c>JButton</c> →
/// <see cref="CButton"/>; <c>JPanel</c> → <see cref="CPanel"/>; <c>StatusBar</c> → the ported
/// <see cref="StatusBar"/>.</item>
/// <item><c>GridBagLayout</c> → <see cref="TableLayoutPanel"/> with the same grid coordinates (client 0/0, language 1/1,
/// table 2, buttons 3) and the Java <c>Insets</c> kept as control margins; the Java field <c>mainLayout</c> disappears
/// because a <see cref="TableLayoutPanel"/> lays itself out.</item>
/// <item><c>ActionListener.actionPerformed(ActionEvent)</c> → <see cref="ActionPerformed"/> taking the source control, since
/// Java compared <c>e.getSource()</c> with the two buttons.</item>
/// <item><c>JFileChooser</c> with <c>DIRECTORIES_ONLY</c> → <see cref="FolderBrowserDialog"/> for both the open and the save
/// direction (Java selected a directory in both cases); <c>getSelectedFile().getAbsolutePath()</c> →
/// <see cref="FolderBrowserDialog.SelectedPath"/>.</item>
/// <item><c>Ini.getAdempiereHome() + File.separator + "data"</c> → <see cref="Path.Combine(string,string)"/> over
/// <see cref="Ini.GetAdempiereHome"/>.</item>
/// <item><c>ADialog.error(windowNo, comp, "LanguageSetupError", msg)</c> — the ported <see cref="ADialog"/> has the one-argument
/// form only (the 4-argument Java overload translates a title and parses the message), so the same dialog is shown with
/// <see cref="MessageBox"/>: title <c>Msg.getMsg(ctx, "LanguageSetupError")</c>, body the message, error icon.</item>
/// <item><c>setCursor(...)</c> → <see cref="Control.Cursor"/> with <see cref="Cursors.WaitCursor"/>/
/// <see cref="Cursors.Default"/>; <c>KeyNamePair</c>/<c>ValueNamePair</c> are the ported pairs (<c>getKey</c> →
/// <see cref="KeyNamePair.Key"/>, <c>getValue</c> → <see cref="ValueNamePair.Value"/>).</item>
/// <item><c>ArrayList</c> → <see cref="IList{T}"/> from <see cref="TranslationController"/>; <c>String</c> comparisons keep
/// Java's ordinal semantics.</item>
/// </list>
/// </remarks>
public class VTranslationDialog : TranslationController, FormPanel
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = -5072470836657762574L;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private new static readonly CLogger log = CLogger.GetCLogger(typeof(VTranslationDialog));

    /// <summary>The panel of the form (Java <c>panel</c>).</summary>
    private readonly CPanel m_panel = new();

    /// <summary>The hosting frame, or <see langword="null"/> (Java <c>m_frame</c>).</summary>
    private FormFrame? m_frame;

    /// <summary>The grid of the panel (Java <c>mainLayout</c> — a <see cref="TableLayoutPanel"/> in the port).</summary>
    private readonly TableLayoutPanel m_mainLayout = new();

    /// <summary>Language selector (Java <c>cbLanguage</c>).</summary>
    private readonly CComboBox m_cbLanguage = new();

    /// <summary>Language label (Java <c>lLanguage</c>).</summary>
    private readonly CLabel m_lLanguage = new();

    /// <summary>Table label (Java <c>lTable</c>).</summary>
    private readonly CLabel m_lTable = new();

    /// <summary>Table selector (Java <c>cbTable</c>).</summary>
    private readonly CComboBox m_cbTable = new();

    /// <summary>Export button (Java <c>bExport</c>).</summary>
    private readonly CButton m_bExport = new();

    /// <summary>Import button (Java <c>bImport</c>).</summary>
    private readonly CButton m_bImport = new();

    /// <summary>Status bar (Java <c>statusBar</c>).</summary>
    private readonly StatusBar m_statusBar = new();

    /// <summary>Client label (Java <c>lClient</c>).</summary>
    private readonly CLabel m_lClient = new();

    /// <summary>Client selector (Java <c>cbClient</c>).</summary>
    private readonly CComboBox m_cbClient = new();

    /// <summary>
    /// Creates the dialog form; the panel is initialised through <see cref="Init"/> (Java <c>VTranslationDialog()</c>).
    /// </summary>
    public VTranslationDialog()
    {
    }

    /// <summary>
    /// Static init: builds the panel with its grid and buttons (Java <c>jbInit</c>).
    /// </summary>
    private void JbInit()
    {
        //	Java: panel.setLayout(mainLayout) — a GridBagLayout becomes a TableLayoutPanel with the same grid coordinates.
        m_mainLayout.ColumnCount = 2;
        m_mainLayout.RowCount = 4;
        m_mainLayout.AutoSize = true;
        m_mainLayout.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        m_mainLayout.Dock = DockStyle.Top;
        m_mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        m_mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        for (var row = 0; row < m_mainLayout.RowCount; row++)
        {
            m_mainLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        }

        m_panel.Dock = DockStyle.Fill;
        m_panel.Controls.Add(m_mainLayout);
        //	Java: lClient/lLanguage/lTable texts and the language tooltip.
        m_lClient.Text = Msg.Translate(Env.GetCtx(), "AD_Client_ID");
        m_lClient.Anchor = AnchorStyles.Right;
        m_lClient.Margin = new Padding(5, 5, 5, 5);
        m_lLanguage.Text = Msg.Translate(Env.GetCtx(), "AD_Language");
        m_lLanguage.ToolTipText = Msg.Translate(Env.GetCtx(), "IsSystemLanguage");
        m_lLanguage.Anchor = AnchorStyles.Right;
        m_lLanguage.Margin = new Padding(5, 5, 5, 5);
        m_lTable.Text = Msg.Translate(Env.GetCtx(), "AD_Table_ID");
        m_lTable.Anchor = AnchorStyles.Right;
        m_lTable.Margin = new Padding(5, 5, 5, 5);
        //
        m_bExport.Text = Msg.GetMsg(Env.GetCtx(), "Export");
        m_bExport.Anchor = AnchorStyles.Right;
        m_bExport.Margin = new Padding(5, 5, 5, 5);
        m_bExport.Click += (_, _) => ActionPerformed(m_bExport);
        m_bImport.Text = Msg.GetMsg(Env.GetCtx(), "Import");
        m_bImport.Anchor = AnchorStyles.Left;
        m_bImport.Margin = new Padding(5, 5, 5, 5);
        m_bImport.Click += (_, _) => ActionPerformed(m_bImport);
        //
        m_cbClient.Dock = DockStyle.Fill;
        m_cbClient.Margin = new Padding(5, 5, 5, 5);
        m_cbLanguage.Dock = DockStyle.Fill;
        m_cbLanguage.Margin = new Padding(5, 5, 5, 5);
        m_cbTable.Dock = DockStyle.Fill;
        m_cbTable.Margin = new Padding(5, 5, 5, 5);
        //
        //	Java: cbClient (1,0), lClient (0,0), cbLanguage (1,1), lLanguage (0,1), lTable (0,2), cbTable (1,2),
        //	bExport (0,3), bImport (1,3).
        m_mainLayout.Controls.Add(m_lClient, 0, 0);
        m_mainLayout.Controls.Add(m_cbClient, 1, 0);
        m_mainLayout.Controls.Add(m_lLanguage, 0, 1);
        m_mainLayout.Controls.Add(m_cbLanguage, 1, 1);
        m_mainLayout.Controls.Add(m_lTable, 0, 2);
        m_mainLayout.Controls.Add(m_cbTable, 1, 2);
        m_mainLayout.Controls.Add(m_bExport, 0, 3);
        m_mainLayout.Controls.Add(m_bImport, 1, 3);
    }

    /// <summary>
    /// Dynamic init: fills the client, language and table selectors and connects the status bar (Java <c>dynInit</c>).
    /// </summary>
    private void DynInit()
    {
        //	Fill Client.
        foreach (var client in GetClientList())
        {
            m_cbClient.AddElement(client);
        }

        //	Fill Language.
        foreach (var language in GetLanguageList())
        {
            m_cbLanguage.AddElement(language);
        }

        //	Fill Table.
        foreach (var table in GetTableList())
        {
            m_cbTable.AddElement(table);
        }

        //	Info.
        SetStatusBar(m_statusBar);
    }

    /// <summary>
    /// Initialises the panel for its hosting form (Java <c>FormPanel.init(int, FormFrame)</c>).
    /// </summary>
    /// <param name="WindowNo">the window number.</param>
    /// <param name="frame">the hosting frame.</param>
    public void Init(int WindowNo, FormFrame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);

        log.Info("");
        m_WindowNo = WindowNo;
        m_frame = frame;
        Env.SetContext(Env.GetCtx(), m_WindowNo, "IsSOTrx", "Y");
        try
        {
            JbInit();
            DynInit();
            var contentPane = frame.GetContentPane();
            if (contentPane is not null)
            {
                //	Java: contentPane.add(panel, CENTER) and add(statusBar, SOUTH). The fill child is added first so the
                //	bottom child keeps its edge space (WinForms dock layout order).
                m_statusBar.Dock = DockStyle.Bottom;
                contentPane.Controls.Add(m_panel);
                contentPane.Controls.Add(m_statusBar);
            }
        }
        catch (Exception ex)
        {
            log.Log(LogLevel.Severe, "", ex);
        }
    }

    /// <summary>
    /// Releases the form (Java <c>FormPanel.dispose()</c>): the hosting frame is disposed, as in Java.
    /// </summary>
    public void Dispose()
    {
        m_frame?.Dispose();
    }

    /// <summary>
    /// Action listener of the import and export buttons (Java <c>actionPerformed</c>).
    /// </summary>
    /// <param name="source">the control that raised the action (Java's <c>e.getSource()</c>).</param>
    public void ActionPerformed(Control? source)
    {
        if (m_cbLanguage.GetValue() is not ValueNamePair adLanguage)
        {
            m_statusBar.SetStatusLine(Msg.GetMsg(Env.GetCtx(), "LanguageSetupError"), true);
            return;
        }

        if (m_cbTable.GetValue() is not ValueNamePair adTable)
        {
            return;
        }

        var isImport = ReferenceEquals(source, m_bImport);
        var adClientId = -1;
        if (m_cbClient.GetValue() is KeyNamePair adClient)
        {
            adClientId = adClient.Key;
        }

        //	Java: JFileChooser(startDir) with DIRECTORIES_ONLY, showOpenDialog for import and showSaveDialog for export.
        var startDir = Path.Combine(Ini.GetAdempiereHome(), "data");
        using var chooser = new FolderBrowserDialog
        {
            SelectedPath = startDir,
            ShowNewFolderButton = true,
        };
        if (chooser.ShowDialog(m_panel) != DialogResult.OK)
        {
            return;
        }

        var directory = chooser.SelectedPath;
        //
        m_statusBar.SetStatusLine(directory);
        m_panel.Cursor = Cursors.WaitCursor;
        var t = new Translation(Env.GetCtx());
        var msg = t.ValidateLanguage(adLanguage.Value);
        if (msg.Length > 0)
        {
            //	Java: ADialog.error(m_WindowNo, panel, "LanguageSetupError", msg) — see the class remarks.
            _ = MessageBox.Show(m_panel, msg, Msg.GetMsg(Env.GetCtx(), "LanguageSetupError"),
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        //	All Tables.
        string? result;
        if (adTable.Value.Length == 0)
        {
            result = null;
            for (var i = 1; i < m_cbTable.GetItemCount(); i++)
            {
                if (m_cbTable.GetItemAt(i) is not ValueNamePair table)
                {
                    continue;
                }

                result = isImport
                    ? t.ImportTrl(directory, adClientId, adLanguage.Value, table.Value)
                    : t.ExportTrl(directory, adClientId, adLanguage.Value, table.Value);
            }

            if (string.IsNullOrEmpty(result))
            {
                result = (isImport ? "Import" : "Export") + " Successful. [" + directory + "]";
            }

            m_statusBar.SetStatusLine(directory);
        }
        else	//	single table
        {
            result = isImport
                ? t.ImportTrl(directory, adClientId, adLanguage.Value, adTable.Value)
                : t.ExportTrl(directory, adClientId, adLanguage.Value, adTable.Value);

            if (string.IsNullOrEmpty(result))
            {
                result = (isImport ? "Import" : "Export") + " Successful. [" + directory + "]";
            }

            m_statusBar.SetStatusLine(result);
        }

        //
        m_panel.Cursor = Cursors.Default;
    }
}
