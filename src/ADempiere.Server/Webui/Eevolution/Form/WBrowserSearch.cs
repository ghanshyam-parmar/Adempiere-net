using org.adempiere.webui.editor;

namespace org.eevolution.form;

/// <summary>
/// Port of <c>org.eevolution.form.WBrowserSearch</c> (Java 232 lines, partial/structural): the browser search panel
/// (SmallViewEditable): components, editor creation and per-field visibility.
/// </summary>
public class WBrowserSearch
{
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
