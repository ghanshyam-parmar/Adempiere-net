using Adempiere.Plaf;
using Compiere.Apps.Search;
using Compiere.Grid.Ed;
using Compiere.Model;
using Compiere.Swing;
using Compiere.Util;

namespace Eevolution.Grid;

/// <summary>
/// Cell editor of the Smart Browser grid: it keeps one <see cref="VEditor"/> per column (created lazily from the
/// <see cref="GridField"/>), shows it while the cell is edited, pushes a changed value into the field and runs the field's
/// callout. Port of <c>org.eevolution.grid.VBrowserCellEditor</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>AbstractCellEditor</c> and implements <c>TableCellEditor</c>, <c>VetoableChangeListener</c> and
/// <c>ActionListener</c>; the port implements the ported cell-editor contract (<see cref="IDataGridViewCellEditor"/>) and
/// <see cref="IVetoableChangeListener"/>, keeps the same fields and methods, and raises the Java
/// <c>AbstractCellEditor</c> listeners through <see cref="AddCellEditorListener"/>/<see cref="RemoveCellEditorListener"/>
/// (the shape the ported <see cref="IDColumnEditor"/> uses).</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JTable</c> → <see cref="DataGridView"/>; <c>Component</c> → <see cref="Control"/>; <c>JComboBox</c> →
/// <see cref="CComboBox"/>; <c>EventObject</c> parameters disappear because the ported cell-editor contract carries no event
/// for the editable/should-select decisions (the same choice the ported <c>TableCellNone</c>/<c>IDColumnEditor</c> make).
/// </item>
/// <item><c>VEditorFactory.getEditor(field, true)</c> → <see cref="VEditorFactory.GetEditor(GridField?,bool)"/>;
/// <c>m_editor</c> is the ported <see cref="VEditor"/> (a <see cref="Control"/> for every ported editor, so the returned
/// component is the editor's own control).</item>
/// <item><c>addVetoableChangeListener(this)</c>/<c>addActionListener(this)</c> →
/// <see cref="VEditor"/>'s <c>AddVetoableChangeListener</c>/<c>AddActionListener</c>; the Java
/// <c>actionPerformed(ActionEvent)</c> comparison with the editor becomes the sender comparison in
/// <see cref="ActionPerformed"/>.</item>
/// <item><c>table.setRowSelectionInterval(row, row)</c> → <see cref="DataGridViewRow.Selected"/> of that row (the ported grid
/// is in full-row selection mode); <c>table.getFont()</c> → <see cref="Control.Font"/>.</item>
/// <item><c>UIManager.getBorder("Table.focusCellHighlightBorder")</c> has no ported key: a lookup that is not a combo box, and
/// every other editor, get an empty border from <see cref="BorderFactory.CreateEmptyBorder()"/> — the cell itself paints the
/// selection, so the visual result is the same (documented gap: the focus highlight border is not reproduced).</item>
/// <item><c>lookup.getComponents()[0] instanceof JComboBox</c> → <see cref="VLookup.GetCombo"/> is a
/// <see cref="CComboBox"/> (the ported lookup exposes its combo box that way); the empty border of the combo-box case is kept.
/// </item>
/// <item><c>table.processCallOut(field, newValue, oldValue, row, col)</c> → <see cref="VBrowserTable.ProcessCallOut"/>; the
/// grid field is re-read with <see cref="VBrowserTable.GetGridFieldAt"/> before the value is set, exactly as Java does
/// (BR [ 268 ]).</item>
/// <item><c>dispose()</c> → <see cref="Dispose"/>; <c>stopCellEditing</c>/<c>cancelCellEditing</c> keep the
/// <c>VLookup.setStopEditing(true)</c> calls of Java.</item>
/// </list>
/// </remarks>
public sealed class VBrowserCellEditor : IDataGridViewCellEditor, IVetoableChangeListener
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 1406944397509282968L;

    /// <summary>Number of clicks needed to start editing (Java <c>CLICK_TO_START</c>).</summary>
    private static readonly int s_clickToStart = 1;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(VBrowserCellEditor));

    /// <summary>Current row (Java <c>row</c>).</summary>
    private int m_row = -1;

    /// <summary>Current column (Java <c>col</c>).</summary>
    private int m_col = -1;

    /// <summary>The field (Java <c>m_mField</c>; Java's <c>dispose</c> clears it).</summary>
    private GridField? m_field;

    /// <summary>The table editor (Java <c>m_editor</c>).</summary>
    private VEditor? m_editor;

    /// <summary>The table (Java <c>table</c>).</summary>
    private VBrowserTable? m_table;

    /// <summary>The action listener (Java <c>actionListener</c>).</summary>
    private EventHandler? m_actionListener;

    /// <summary>The ported cell-editor listeners (Java <c>AbstractCellEditor</c>'s listener list).</summary>
    private EventHandler? m_cellEditorListeners;

    /// <summary>
    /// Creates the editor for a field (Java <c>VBrowserCellEditor(GridField)</c>); the table editor itself is created lazily
    /// when editing starts.
    /// </summary>
    /// <param name="mField">the field.</param>
    public VBrowserCellEditor(GridField mField)
    {
        ArgumentNullException.ThrowIfNull(mField);
        m_field = mField;
    }

    /// <summary>
    /// Creates the table editor (Java <c>createEditor</c>).
    /// </summary>
    private void CreateEditor()
    {
        var field = m_field;
        if (field is null)
        {
            return;
        }

        m_editor = VEditorFactory.GetEditor(field, true);
        m_editor?.AddVetoableChangeListener(this);
        m_editor?.AddActionListener(ActionPerformed);
    }

    /// <summary>
    /// Whether the cell can be edited: the field must be editable and, for a mouse event, enough clicks are needed (Java
    /// <c>isCellEditable(EventObject)</c>).
    /// </summary>
    /// <returns><see langword="true"/> when the cell can be edited.</returns>
    public bool IsCellEditable()
    {
        var field = m_field;
        if (field is null || !field.IsEditable(false))	//	row data is in context
        {
            return false;
        }

        s_log.Fine(field.GetHeader());		//	event may be null if CellEdit
        //	not enough mouse clicks: the ported contract carries no event, so the Java click test cannot be
        //	reproduced here (the WinForms grid starts the edit on its own gesture; see the class remarks).
        _ = s_clickToStart;
        if (m_editor is null)
        {
            CreateEditor();
        }

        return true;
    }

    /// <summary>
    /// Sets the value and returns the component that edits the cell (Java <c>getTableCellEditorComponent</c>).
    /// </summary>
    /// <param name="table">the table.</param>
    /// <param name="value">the value.</param>
    /// <param name="isSelected">whether the row is selected.</param>
    /// <param name="row">the row.</param>
    /// <param name="column">the column.</param>
    /// <returns>the editor, or <see langword="null"/> when no editor could be created.</returns>
    public Control? GetTableCellEditorComponent(DataGridView table, object? value, bool isSelected, int row, int column)
    {
        _ = isSelected;
        var field = m_field;
        if (field is null)
        {
            return null;
        }

        s_log.Finest(field.GetColumnName() + ": Value=" + value + ", row=" + row + ", col=" + column);
        if (row >= 0 && row < table.Rows.Count)
        {
            table.Rows[row].Selected = true;	//	force moving to new row
        }

        if (m_editor is null)
        {
            CreateEditor();
        }

        var editor = m_editor;
        if (editor is null)
        {
            return null;
        }

        if (editor is VLookup lookup)
        {
            lookup.SetStopEditing(false);
        }

        m_row = row;
        m_col = column;
        editor.SetReadWrite(field.IsEditable(false));

        m_table = table as VBrowserTable;

        //	Set Value
        editor.SetValue(value);

        //	Set Background/Foreground to "normal" (unselected) colors
        editor.SetBackground(field.IsError());
        editor.SetForeground(AdempierePLAF.GetTextColor_Normal());

        //  Other UI
        if (editor is Control control)
        {
            control.Font = table.Font;
        }

        //	Java: the lookup's combo box gets an empty border, every other editor the table's focus-cell highlight border.
        //	The ported UIManager has no such key, so both get an empty border (see the class remarks).
        if (editor is VLookup lookupEditor && lookupEditor.GetCombo() is CComboBox)
        {
            lookupEditor.SetBorder(BorderFactory.CreateEmptyBorder());
        }
        else
        {
            editor.SetBorder(BorderFactory.CreateEmptyBorder());
        }

        //
        return editor as Control;
    }

    /// <summary>Whether the editing cell should be selected (Java <c>shouldSelectCell</c>): always.</summary>
    /// <returns><see langword="true"/>.</returns>
    public bool ShouldSelectCell() => true;

    /// <summary>
    /// The value contained in the editor (Java <c>getCellEditorValue</c>).
    /// </summary>
    /// <returns>the editor value, or <see langword="null"/>.</returns>
    public object? GetCellEditorValue()
    {
        var value = m_editor?.GetValue();
        s_log.Finest((m_field?.GetColumnName() ?? "") + ": " + value);
        return value;
    }

    /// <summary>
    /// Vetoable change listener of the editor (Java <c>vetoableChange</c>): the changed value is pushed into the grid field
    /// and the field's callout is processed.
    /// </summary>
    /// <param name="evt">the property-change event.</param>
    public void VetoableChange(PropertyChangeEvent evt)
    {
        ArgumentNullException.ThrowIfNull(evt);

        var table = m_table;
        if (table is null)
        {
            return;
        }

        s_log.Fine(evt.PropertyName + "=" + evt.NewValue);
        if (!Equals(evt.OldValue, evt.NewValue))
        {
            //	BR [ 268 ]
            var gridField = table.GetGridFieldAt(m_row, m_col);
            if (gridField is null)
            {
                return;
            }

            gridField.SetValue(evt.NewValue, true);

            if (gridField.GetCallout() is not null)
            {
                _ = table.ProcessCallOut(gridField, evt.NewValue, evt.OldValue, m_row, m_col);
            }
        }
    }

    /// <summary>
    /// The editor of the cell (Java <c>getEditor</c>).
    /// </summary>
    /// <returns>the editor, or <see langword="null"/>.</returns>
    public VEditor? GetEditor() => m_editor;

    /// <summary>
    /// Action listener of the editor (Java <c>actionPerformed</c>): forwards the action to the registered listener when the
    /// editor is the source.
    /// </summary>
    /// <param name="sender">the editor (Java's <c>e.getSource()</c>).</param>
    /// <param name="e">the event.</param>
    public void ActionPerformed(object? sender, EventArgs e)
    {
        _ = e;
        s_log.Finer((m_field?.GetColumnName() ?? "") + ": Value=" + m_editor?.GetValue());
        if (ReferenceEquals(sender, m_editor) && m_actionListener is not null)
        {
            m_actionListener(m_editor as Control, EventArgs.Empty);
        }
    }

    /// <summary>
    /// Releases the editor references (Java <c>dispose</c>).
    /// </summary>
    public void Dispose()
    {
        m_editor = null;
        m_field = null;
        m_table = null;
    }

    /// <summary>
    /// Stops editing: the listeners are notified and a lookup stops its popup (Java <c>stopCellEditing</c>).
    /// </summary>
    /// <returns><see langword="true"/>.</returns>
    public bool StopCellEditing()
    {
        m_cellEditorListeners?.Invoke(this, EventArgs.Empty);
        if (m_editor is VLookup lookup)
        {
            lookup.SetStopEditing(true);
        }

        return true;
    }

    /// <summary>
    /// Cancels editing: the listeners are notified and a lookup stops its popup (Java <c>cancelCellEditing</c>).
    /// </summary>
    public void CancelCellEditing()
    {
        m_cellEditorListeners?.Invoke(this, EventArgs.Empty);
        if (m_editor is VLookup lookup)
        {
            lookup.SetStopEditing(true);
        }
    }

    /// <summary>Sets the action listener (Java <c>setActionListener</c>).</summary>
    /// <param name="listener">the listener, or <see langword="null"/>.</param>
    public void SetActionListener(EventHandler? listener) => m_actionListener = listener;

    /// <summary>Adds a cell-editor listener (Java <c>addCellEditorListener</c>).</summary>
    /// <param name="handler">the handler.</param>
    public void AddCellEditorListener(EventHandler? handler)
    {
        if (handler is not null)
        {
            m_cellEditorListeners += handler;
        }
    }

    /// <summary>Removes a cell-editor listener (Java <c>removeCellEditorListener</c>).</summary>
    /// <param name="handler">the handler.</param>
    public void RemoveCellEditorListener(EventHandler? handler)
    {
        if (handler is not null)
        {
            m_cellEditorListeners -= handler;
        }
    }
}
