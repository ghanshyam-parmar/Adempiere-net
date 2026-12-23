using Adempiere.Controller;
using Compiere.Apps;
using Compiere.Grid.Ed;
using Compiere.Model;
using Compiere.Swing;
using Compiere.Util;
using Eevolution.Grid;

namespace Eevolution.Form;

/// <summary>
/// Smart Browser search (criteria) view: lays the browse criteria fields out in an <see cref="ALayout"/> grid — label, editor,
/// dash and "to" editor per range field — and shows/hides them when the browse's display logic changes. Port of
/// <c>org.eevolution.form.VBrowserSearch</c>.
/// </summary>
/// <remarks>
/// <para>Java extends the ported <see cref="BrowserSearch"/> controller and implements <see cref="SmallViewEditable"/> (already
/// implemented by the controller); the port keeps the same shape and implements the controller's five abstract members
/// (<see cref="InitComponents"/>, <see cref="CreateEditor"/>, <see cref="FormatEditor"/>, <see cref="SetComponentVisibility"/>
/// — with <see cref="BrowserSearch.LoadData"/> inherited). The layout state (<c>cols</c>, <c>row</c>, the separator labels)
/// and every method are ported.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>BorderLayout</c> → docking: the centre panel fills the main panel (the Java <c>mainPanel.add(centerPanel,
/// CENTER)</c>). <c>ALayout</c>/<c>ALayoutConstraint</c> → the ported <see cref="ALayout"/>/<see cref="ALayoutConstraint"/>;
/// WinForms' <c>Controls.Add</c> takes no constraint, so the constraint is registered on the layout (the same usage the ported
/// <c>AcctViewer</c> makes).</item>
/// <item><c>Box.createHorizontalStrut(12)</c> → a fixed-width <see cref="Panel"/> (WinForms has no strut component); it keeps
/// the 12-point left gap of Java's layout.</item>
/// <item><c>JPanel</c> → <see cref="CPanel"/>; <c>JLabel</c> → <see cref="CLabel"/>; <c>VEditor</c>/<c>VEditorFactory</c> →
/// the ported <see cref="VEditor"/>/<see cref="VEditorFactory"/>.</item>
/// <item><c>super.dispose()</c> → <see cref="SmallViewController.Dispose"/>; <c>mainPanel.removeAll()</c> →
/// <see cref="Control.Controls"/>'s clear.</item>
/// <item><c>setComponentVisibility(int, Boolean, Boolean)</c> → the ported abstract signature with
/// <see cref="bool"/> parameters; <c>comp.isVisible()</c>/<c>setVisible</c> → <see cref="Control.Visible"/>;
/// <c>comp.getName()</c> → <see cref="Control.Name"/>.</item>
/// <item><c>m_separators</c> is a list that contains <see langword="null"/> for a non-range field, so it is typed
/// <see cref="List{T}"/> of nullable <see cref="CLabel"/>.</item>
/// <item><c>gets an editor's field</c> → <see cref="VEditor.GetField"/>; <c>VEditorFactory.getLabel(field)</c> →
/// <see cref="VEditorFactory.GetLabel"/>.</item>
/// </list>
/// </remarks>
public class VBrowserSearch : BrowserSearch
{
    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(VBrowserSearch));

    /// <summary>Current column of the layout (Java <c>cols</c>).</summary>
    private int m_cols;

    /// <summary>Current row of the layout (Java <c>row</c>).</summary>
    private int m_row;

    /// <summary>Index of the field being formatted (port-only: the ported <see cref="VEditor"/> has no field accessor).</summary>
    private int m_formatIndex;

    /// <summary>Separator labels of the range fields (Java <c>m_separators</c>).</summary>
    private List<CLabel?> m_separators = [];

    /// <summary>The <see cref="ALayout"/> of the centre panel (Java <c>centerLayout</c>).</summary>
    private ALayout? m_centerLayout;

    /// <summary>The centre panel (Java <c>centerPanel</c>).</summary>
    private CPanel? m_centerPanel;

    /// <summary>The main panel returned to the form (Java <c>mainPanel</c>).</summary>
    private CPanel? m_mainPanel;

    /// <summary>
    /// Creates the search view with one column (Java <c>VBrowserSearch(int, int)</c>).
    /// </summary>
    /// <param name="WindowNo">the window number.</param>
    /// <param name="p_AD_Browse_ID">the browse id.</param>
    public VBrowserSearch(int WindowNo, int p_AD_Browse_ID)
        : base(WindowNo, p_AD_Browse_ID)
    {
    }

    /// <summary>
    /// Creates the search view with the given number of columns (Java <c>VBrowserSearch(int, int, int)</c>).
    /// </summary>
    /// <param name="WindowNo">the window number.</param>
    /// <param name="p_AD_Browse_ID">the browse id.</param>
    /// <param name="column">the number of columns.</param>
    public VBrowserSearch(int WindowNo, int p_AD_Browse_ID, int column)
        : base(WindowNo, p_AD_Browse_ID, column)
    {
    }

    /// <summary>
    /// Initialises the components (Java <c>initComponents</c>): the main/centre panels and the centre
    /// <see cref="ALayout"/>.
    /// </summary>
    public override void InitComponents()
    {
        if (m_mainPanel is not null)
        {
            return;
        }

        //
        m_centerLayout = new ALayout();
        m_centerPanel = new CPanel(m_centerLayout);
        m_mainPanel = new CPanel();
        m_separators = [];
        //
        m_mainPanel.Dock = DockStyle.Fill;
        m_centerPanel.Dock = DockStyle.Fill;
        m_mainPanel.Controls.Add(m_centerPanel);
    }

    /// <summary>The main panel of the view (Java <c>getPanel</c>).</summary>
    /// <returns>the panel.</returns>
    public CPanel GetPanel() => m_mainPanel!;

    /// <summary>
    /// Releases the view (Java <c>dispose</c>): the controller's dispose plus the panel's children.
    /// </summary>
    public override void Dispose()
    {
        base.Dispose();
        m_mainPanel?.Controls.Clear();
    }

    /// <summary>
    /// Creates the editor of a field (Java <c>createEditor</c>).
    /// </summary>
    /// <param name="field">the field.</param>
    /// <returns>the editor.</returns>
    public override CEditor CreateEditor(GridField field)
        => VEditorFactory.GetEditor(field, false)
           ?? throw new InvalidOperationException("No editor for " + field.GetColumnName());

    /// <summary>
    /// Adds a field's label and editor (and its range dash/"to" editor) to the layout (Java <c>formatEditor</c>).
    /// </summary>
    /// <param name="editor1">the editor.</param>
    /// <param name="editor2">the "To" editor, or <see langword="null"/>.</param>
    public override void FormatEditor(CEditor editor1, CEditor? editor2)
    {
        ArgumentNullException.ThrowIfNull(editor1);
        s_log.Fine("");

        var editor = editor1 as VEditor;
        var editorTo = editor2 as VEditor;
        var centerPanel = m_centerPanel;
        if (editor is null || centerPanel is null || m_centerLayout is null)
        {
            return;
        }

        ConfigColumns(editor, editorTo);
        //  Create label. Java: VEditorFactory.getLabel(editor.getField()) — the ported VEditor contract has no GetField, so
        //  the field of the same index is taken from the controller (FormatEditor is called once per field, in field order).
        var index = m_formatIndex;
        m_formatIndex++;
        var field = index < GetFieldSize() ? GetField(index) : null;
        var label = field is null ? null : VEditorFactory.GetLabel(field);
        if (label is null)
        {
            AddToCenter(centerPanel, CreateHorizontalStrut(12));	//	left gap
        }
        else
        {
            AddToCenter(centerPanel, label);
        }

        //
        if (editor is Control editorControl)
        {
            AddToCenter(centerPanel, editorControl);
        }

        //	To
        if (editorTo is null)
        {
            m_separators.Add(null);
            return;
        }

        //	Add
        var dash = new CLabel(" - ");
        AddToCenter(centerPanel, dash);
        m_separators.Add(dash);
        //
        if (editorTo is Control editorToControl)
        {
            AddToCenter(centerPanel, editorToControl);
        }
    }

    /// <summary>Adds a control at the current layout position and advances the column (Java's <c>centerPanel.add(comp, constraint)</c>).</summary>
    /// <param name="centerPanel">the centre panel.</param>
    /// <param name="control">the control.</param>
    private void AddToCenter(CPanel centerPanel, Control control)
    {
        centerPanel.Controls.Add(control);
        m_centerLayout?.AddLayoutComponent(control, new ALayoutConstraint(m_row, m_cols++));
    }

    /// <summary>Creates the fixed-width horizontal gap of Java's <c>Box.createHorizontalStrut</c>.</summary>
    /// <param name="width">the width in points.</param>
    /// <returns>the strut.</returns>
    private static Control CreateHorizontalStrut(int width)
        => new Panel
        {
            Size = new Size(width, 20),
            MinimumSize = new Size(width, 20),
            AutoSize = false,
        };

    /// <summary>
    /// Starts a new row when the field (and its "to" field) does not fit in the current row (Java <c>configColumns</c>).
    /// </summary>
    /// <param name="editor">the editor.</param>
    /// <param name="editorTo">the "To" editor, or <see langword="null"/>.</param>
    private void ConfigColumns(VEditor? editor, VEditor? editorTo)
    {
        _ = editor;
        var maxToAdd = GetColumns() * 2;
        var columnsToAdd = GetColumns();
        //	for To field
        if (editorTo is not null)
        {
            columnsToAdd += 2;
        }

        //	Verify if is new row or not
        if (m_cols + columnsToAdd > maxToAdd)
        {
            m_cols = 0;
            m_row++;
        }
    }

    /// <summary>
    /// Shows or hides a field (and its range partner) when the browse's display logic changes (Java
    /// <c>setComponentVisibility</c>, FR [ 349 ]/BR [ 590 ]).
    /// </summary>
    /// <param name="index">the field index.</param>
    /// <param name="visible">whether the field is visible.</param>
    /// <param name="isRange">whether the field is a range.</param>
    public override void SetComponentVisibility(int index, bool visible, bool isRange)
    {
        var editor = GetEditor(index) as VEditor;
        var editorTo = GetFieldTo(index) is null ? null : GetEditorTo(index) as VEditor;
        var centerPanel = m_centerPanel;
        //	Validate null
        if (editor is null || centerPanel is null)
        {
            return;
        }

        var columnName = editor.GetName();	//	the ported editors carry the column name as their control name
        foreach (Control component in centerPanel.Controls)
        {
            if (!string.Equals(columnName, component.Name, StringComparison.Ordinal))
            {
                continue;
            }

            if (visible)
            {
                if (!component.Visible)
                {
                    component.Visible = true;	//	visibility
                    //	FR [ 349 ]
                    if (isRange && editorTo is Control editorToControl)
                    {
                        editorToControl.Visible = true;
                        SetSeparator(index, " - ");
                    }
                }
            }
            else if (component.Visible)
            {
                component.Visible = false;
                //	BR [ 590 ]
                if (isRange && editorTo is Control editorToControl)
                {
                    editorToControl.Visible = false;
                    SetSeparator(index, string.Empty);
                }
            }
        }
    }

    /// <summary>Sets the separator label of a range field, if it has one.</summary>
    /// <param name="index">the field index.</param>
    /// <param name="text">the text.</param>
    private void SetSeparator(int index, string text)
    {
        if (index >= 0 && index < m_separators.Count && m_separators[index] is { } separator)
        {
            separator.Text = text;
        }
    }
}
