using org.adempiere.webui.editor;
using org.adempiere.webui.component;

namespace org.eevolution.form;

/// <summary>
/// Port of <c>org.eevolution.form.WBrowserSearch</c> (Java 232 lines, partial/structural): the browser search panel
/// (SmallViewEditable): components, editor creation and per-field visibility.
/// </summary>
public class WBrowserSearch
{
    /// <summary>Java <c>BrowserSearch.COLUMNS_1</c>: one criteria column pair per row.</summary>
    public const int COLUMNS_1 = 1;

    /// <summary>Java <c>BrowserSearch.COLUMNS_2</c>: two criteria column pairs per row.</summary>
    public const int COLUMNS_2 = 2;

    /// <summary>The window number (Java <c>WindowNo</c> ctor arg).</summary>
    public int WindowNo { get; }

    /// <summary>The smart browse id (Java <c>p_AD_Browse_ID</c> ctor arg).</summary>
    public int AD_Browse_ID { get; }

    /// <summary>The number of column pairs (Java <c>getColumns()</c>).</summary>
    public int Columns { get; private set; }

    /// <summary>Java <c>WBrowserSearch(int WindowNo, int p_AD_Browse_ID)</c>.</summary>
    public WBrowserSearch(int windowNo, int adBrowseId) : this(windowNo, adBrowseId, COLUMNS_1)
    {
    }

    /// <summary>Java <c>WBrowserSearch(int WindowNo, int p_AD_Browse_ID, int columns)</c>.</summary>
    public WBrowserSearch(int windowNo, int adBrowseId, int columns)
    {
        WindowNo = windowNo;
        AD_Browse_ID = adBrowseId;
        Columns = columns;
    }

    /// <summary>Java <c>getColumns()</c>.</summary>
    public int getColumns() => Columns;

    /// <summary>Java <c>setColumns(int)</c>.</summary>
    public void setColumns(int columns) => Columns = columns;

    /// <summary>Java <c>init()</c> (BrowserSearch): creates the search grid components (only once).</summary>
    public void init() => initComponents();

    /// <summary>Java <c>validateParameters()</c>: the ported search grid has no criteria editors, so there is nothing
    /// mandatory to miss; returns <see langword="null"/> (valid).</summary>
    public string? validateParameters() => null;

    /// <summary>The main panel (Java mainPanel; ZK Panel substituted by a marker object).</summary>
    public object? mainPanel { get; private set; }

    /// <summary>The editors (Java m_editors).</summary>
    protected readonly List<WEditor?> m_editors = [];

    /// <summary>The "to" editors of range fields (Java m_editorsTo).</summary>
    protected readonly List<WEditor?> m_editorsTo = [];

    /// <summary>The separators (Java m_separators: ZK Labels).</summary>
    protected readonly List<string> m_separators = [];

    /// <summary>Java <c>initComponents()</c>: create the panel once (the ZK grid build-up is substituted).</summary>
    public void initComponents()
    {
        if (mainPanel is not null)
        {
            return;
        }

        m_separators.Clear();
        mainPanel = new object();
    }

    /// <summary>Java <c>getPanel()</c>.</summary>
    public object? getPanel() => mainPanel;

    /// <summary>Java <c>createEditor(GridField)</c>: WebEditorFactory.getEditor(field, false).</summary>
    public WEditor? createEditor(Compiere.Model.GridField? field)
        => field is null ? null : WebEditorFactory.getEditor(field, false);

    /// <summary>Java <c>formatEditor(CEditor, CEditor)</c>: stretch the editor to fill the grid cell.</summary>
    public void formatEditor(object? editor1, object? editor2)
    {
        if (editor1 is WEditor editor)
        {
            editor.fillHorizontal();
        }

        if (editor2 is WEditor editorTo)
        {
            editorTo.fillHorizontal();
        }
    }

    /// <summary>Java <c>getEditor(int)</c> / <c>getEditorTo(int)</c>.</summary>
    public WEditor? getEditor(int index) => index >= 0 && index < m_editors.Count ? m_editors[index] : null;

    public WEditor? getEditorTo(int index) => index >= 0 && index < m_editorsTo.Count ? m_editorsTo[index] : null;

    /// <summary>Java <c>setComponentVisibility(int, Boolean, Boolean)</c>.</summary>
    public void setComponentVisibility(int index, bool visible, bool isRange)
    {
        var editor = getEditor(index);
        var editorTo = getEditorTo(index);
        if (editor is null)
        {
            return;
        }

        if (visible)
        {
            if (!editor.isVisible())
            {
                editor.setVisible(true);
                if (isRange && editorTo is not null)
                {
                    if (index < m_separators.Count)
                    {
                        m_separators[index] = "";
                    }

                    editorTo.setVisible(true);
                }
            }
        }
        else if (editor.isVisible())
        {
            editor.setVisible(false);
            if (isRange && editorTo is not null)
            {
                if (index < m_separators.Count)
                {
                    m_separators[index] = "";
                }

                editorTo.setVisible(false);
            }
        }
    }
}
