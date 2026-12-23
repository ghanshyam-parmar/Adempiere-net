using Adempiere.Plaf;
using Compiere.Apps;
using Compiere.Apps.Search;
using Compiere.Model;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Grid.Ed;

/// <summary>
/// Table-cell editor that hosts a <see cref="VEditor"/> for the field of the cell and reports the edited value back to the
/// grid. Port of <c>org.compiere.grid.ed.VCellEditor</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>AbstractCellEditor</c> and implements <c>TableCellEditor</c>, <c>VetoableChangeListener</c> and
/// <c>ActionListener</c>: a new editor is created the first time a cell asks for one, it receives the cell value, is told the
/// field's read-write state and colours, and its vetoable changes are written into the cell being edited. The port keeps the
/// same sequence (<c>isCellEditable</c> → <c>getTableCellEditorComponent</c> → <c>shouldSelectCell</c> →
/// <c>getCellEditorValue</c>), the same fields and the same methods.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JTable</c> → <see cref="DataGridView"/> (the port's table type, as in <c>VRowIDEditor</c>/<c>MiniCellEditor</c>);
/// the returned <c>Component</c> → <see cref="Control"/>. <c>table.setRowSelectionInterval(row, row)</c> →
/// <see cref="DataGridView.CurrentCell"/> assignment (WinForms selects the row of the current cell and clears the previous
/// selection, which is what Java's call did); <c>table.getEditingRow()</c>/<c>getEditingColumn()</c> →
/// <see cref="DataGridView.CurrentCell"/> (a WinForms grid edits the current cell); <c>table.setValueAt(value, row, col)</c>
/// → the cell's <see cref="DataGridViewCell.Value"/>.</item>
/// <item><c>AbstractCellEditor</c> → the port's cell-editor contract <see cref="IDataGridViewCellEditor"/> (the interface
/// <c>MiniCellEditor</c>/<c>IDColumnEditor</c> implement). Java's <c>isCellEditable(EventObject)</c> keeps its
/// <see cref="EventArgs"/> parameter as the Java-named overload (the click-count decision needs the event), and the
/// interface's parameterless <see cref="IsCellEditable()"/> delegates to it with <see langword="null"/> — the same
/// substitution <c>MiniCellEditor</c> documents. <c>stopCellEditing</c>/<c>cancelCellEditing</c> keep their Java names and
/// the <c>fireEditingStopped</c>/<c>fireEditingCanceled</c> listener notification is reduced to the two methods (the port's
/// contract has no editing-state event).</item>
/// <item><c>EventObject</c> → <see cref="EventArgs"/>; the Java <c>instanceof MouseEvent</c> test becomes
/// <see cref="MouseEventArgs"/> and <c>getClickCount()</c> → <see cref="MouseEventArgs.Clicks"/>.</item>
/// <item><c>ActionListener.actionPerformed(ActionEvent)</c> → <see cref="ActionPerformed"/><c>(string?, Control?)</c> (the
/// port's shape, as in <c>VString</c>/<c>VNumber</c>): WinForms events carry neither command nor source, so both are
/// parameters and Java's <c>e.getSource() == m_editor</c> becomes <see cref="object.ReferenceEquals"/>.</item>
/// <item><c>ActionListener</c> fields and the <c>setActionListener</c> parameter → the port's
/// <see cref="AppsAction.ActionListenerHandler"/> delegate (the same substitution <c>RecordInfo</c>/<c>ConfirmPanel</c> and
/// the ported editors use). Java's <c>buttonListener</c> field is never read in Java either; it is kept with the
/// <c>CS0414</c> suppression the port already uses for such fields.</item>
/// <item><c>lookup.setBorder(UIManager.getBorder("Table.focusCellHighlightBorder"))</c>: the ported
/// <see cref="UIManager"/> exposes no <c>getBorder(key)</c> (it keeps the colour/font half of the defaults table), so the
/// local <see cref="GetFocusCellHighlightBorder"/> supplies a one-pixel highlight border — the same visual role
/// (<c>MiniCellEditor</c> records that Java itself comments this line out).</item>
/// <item><c>lookup.getComponents()[0] instanceof JComboBox</c>: the port tests <see cref="VLookup.GetCombo"/> instead of the
/// component ordering, which is exactly the state that test detected (a non-<see langword="null"/> combo means the combo is
/// the visible centre component).</item>
/// <item><c>AdempierePLAF.getTextColor_Normal()</c> → the ported <see cref="AdempierePLAF"/>;
/// <c>m_editor.setFont(table.getFont())</c> → <see cref="Control.Font"/>.</item>
/// <item><c>VEditorFactory.getEditor(GridField, boolean)</c> → <see cref="VEditorFactory.GetEditor"/>. <b>VEditorFactory is
/// not ported yet</b> (a separate file of <c>org.compiere.grid.ed</c>) and is not re-implemented here: the reference is
/// written as a normal type name and is the documented gap of this class — <see cref="CreateEditor"/> cannot compile until
/// that class lands.</item>
/// <item><c>java.beans.VetoableChangeListener</c> → <see cref="IVetoableChangeListener.VetoableChange"/>: the class
/// registers itself on the editor it creates, exactly as Java does.</item>
/// <item><c>dispose()</c> (Java nulls the field, the editor and the table) → <see cref="Dispose"/>(), the port keeping the
/// Java name because the class is not a <see cref="Control"/>.</item>
/// <item><c>serialVersionUID</c> → <see cref="SerialVersionUid"/> (there is no Java serialization in .NET). Java's
/// <c>final</c> on the class is not carried over (the port's editors are subclassable).</item>
/// </list>
/// </remarks>
public class VCellEditor : IDataGridViewCellEditor, IVetoableChangeListener
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 1406944397509282968L;

    /// <summary>The field of the edited cell (Java <c>m_mField</c>).</summary>
    private GridField? m_mField;

    /// <summary>The editor created on first use (Java <c>m_editor</c>).</summary>
    private VEditor? m_editor;

    /// <summary>The table being edited (Java <c>m_table</c>).</summary>
    private DataGridView? m_table;

#pragma warning disable CS0169, CS0414 // Unused in Java too; kept for field parity.
    /// <summary>Java's unused button listener (Java <c>buttonListener</c>).</summary>
    private AppsAction.ActionListenerHandler? buttonListener;
#pragma warning restore CS0169, CS0414

    /// <summary>The listener Java forwards the editor's action to (Java <c>actionListener</c>).</summary>
    private AppsAction.ActionListenerHandler? actionListener;

    /// <summary>Number of mouse clicks needed to start editing (Java <c>CLICK_TO_START</c>).</summary>
    private static int CLICK_TO_START = 1;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(VCellEditor));

    /// <summary>Creates the cell editor for a field (Java <c>VCellEditor(GridField)</c>).</summary>
    /// <param name="mField">the field of the column.</param>
    public VCellEditor(GridField mField) => m_mField = mField;

    /// <summary>
    /// Creates the editor for the field and registers this cell editor on it (Java <c>createEditor</c>).
    /// </summary>
    /// <remarks><b>Documented gap:</b> <see cref="VEditorFactory"/> is not ported yet — see the type remarks.</remarks>
    private void CreateEditor()
    {
        m_editor = VEditorFactory.GetEditor(m_mField!, true);
        m_editor?.AddVetoableChangeListener(this);
        m_editor?.AddActionListener(OnEditorAction);
    }

    /// <summary>
    /// Whether the cell can start editing (Java <c>isCellEditable(EventObject)</c>): the field must be editable, a mouse
    /// event must carry enough clicks, and the editor is created on first use.
    /// </summary>
    /// <param name="anEvent">the event that triggered editing, or <see langword="null"/>.</param>
    /// <returns>the flag.</returns>
    public bool IsCellEditable(EventArgs? anEvent)
    {
        //	Java: if (!m_mField.isEditable(true)) — row data is in context.
        if (m_mField is null || !m_mField.IsEditable(true))
        {
            return false;
        }

        log.Fine(m_mField.GetHeader()); //	event may be null if cell edit
        //	Not enough mouse clicks.
        if (anEvent is MouseEventArgs mouseEvent && mouseEvent.Clicks < CLICK_TO_START)
        {
            return false;
        }

        if (m_editor is null)
        {
            CreateEditor();
        }

        return true;
    }

    /// <summary>
    /// Whether the cell can start editing, for the port's cell-editor contract (Java's <c>isCellEditable</c> without an
    /// event).
    /// </summary>
    /// <returns>the flag.</returns>
    public bool IsCellEditable() => IsCellEditable(null);

    /// <summary>
    /// Sets the cell value on the editor and returns the control the grid hosts (Java
    /// <c>getTableCellEditorComponent(JTable, Object, boolean, int, int)</c>).
    /// </summary>
    /// <param name="table">the table.</param>
    /// <param name="value">the cell value.</param>
    /// <param name="isSelected">whether the row is selected.</param>
    /// <param name="row">the row.</param>
    /// <param name="col">the column.</param>
    /// <returns>the editing control.</returns>
    public Control GetTableCellEditorComponent(DataGridView table, object? value, bool isSelected, int row, int col)
    {
        _ = isSelected;
        log.Finest((m_mField?.GetColumnName() ?? "") + ": Value=" + value + ", row=" + row + ", col=" + col);
        if (row >= 0 && row < table.Rows.Count && col >= 0 && col < table.Columns.Count)
        {
            //	Force moving to the edited row, as Java's setRowSelectionInterval did.
            table.CurrentCell = table.Rows[row].Cells[col];
        }

        if (m_editor is null)
        {
            CreateEditor();
        }

        if (m_editor is VLookup lookupEditor)
        {
            lookupEditor.SetStopEditing(false);
        }

        m_editor!.SetReadWrite(m_mField?.IsEditable(true) ?? false);

        m_table = table;

        //	Set Value
        m_editor!.SetValue(value);

        //	Set Background/Foreground to "normal" (unselected) colors.
        m_editor!.SetBackground(m_mField?.IsError() ?? false);
        m_editor!.SetForeground(AdempierePLAF.GetTextColor_Normal());

        //	Other UI
        m_editor!.SetFont(table.Font);
        if (m_editor is VLookup lookup)
        {
            if (lookup.GetCombo() is not null)
            {
                lookup.SetBorder(BorderFactory.CreateEmptyBorder());
            }
            else
            {
                lookup.SetBorder(GetFocusCellHighlightBorder());
            }
        }
        else
        {
            m_editor!.SetBorder(GetFocusCellHighlightBorder());
        }

        //
        return (Control)m_editor!;
    }

    /// <summary>The editing cell should be selected (Java <c>shouldSelectCell</c> returns a constant).</summary>
    /// <param name="anEvent">the event, ignored as in Java.</param>
    /// <returns>always <see langword="true"/>.</returns>
    public bool ShouldSelectCell(EventArgs? anEvent)
    {
        _ = anEvent;
        log.Finest(m_mField?.GetColumnName() ?? "");
        return true;
    }

    /// <summary>Returns the value contained in the editor (Java <c>getCellEditorValue</c>).</summary>
    /// <returns>the editor value, or <see langword="null"/> when no editor was created.</returns>
    public object? GetCellEditorValue()
    {
        log.Finest((m_mField?.GetColumnName() ?? "") + ": " + m_editor?.GetValue());
        return m_editor?.GetValue();
    }

    /// <summary>
    /// Writes a value the editor reported into the cell being edited (Java <c>vetoableChange</c>); nothing happens outside
    /// an edit.
    /// </summary>
    /// <param name="e">the property change carrying the new value.</param>
    public void VetoableChange(PropertyChangeEvent e)
    {
        if (m_table is null)
        {
            return;
        }

        log.Fine(e.PropertyName + "=" + e.NewValue);

        var cell = m_table.CurrentCell;
        if (cell is null)
        {
            return;
        }

        //	Java: m_table.setValueAt(e.getNewValue(), m_table.getEditingRow(), m_table.getEditingColumn()).
        m_table.Rows[cell.RowIndex].Cells[cell.ColumnIndex].Value = e.NewValue;
    }

    /// <summary>
    /// The actual editor, for the grid that wants to add listeners to it (Java <c>getEditor</c>).
    /// </summary>
    /// <returns>the editor, or <see langword="null"/> before one was created.</returns>
    public VEditor? GetEditor() => m_editor;

    /// <summary>
    /// Stops the editor (Java <c>actionPerformed</c>): the registered action listener is forwarded the editor's own action.
    /// </summary>
    /// <param name="actionCommand">the Java action command, or <see langword="null"/>.</param>
    /// <param name="source">the control that raised the action, or <see langword="null"/>.</param>
    public void ActionPerformed(string? actionCommand, Control? source)
    {
        log.Finer((m_mField?.GetColumnName() ?? "") + ": Value=" + m_editor?.GetValue());
        if (ReferenceEquals(source, m_editor) && actionListener is not null)
        {
            actionListener(actionCommand ?? string.Empty, source);
        }
    }

    /// <summary>Stops editing and marks the editor as such (Java <c>stopCellEditing</c>).</summary>
    /// <returns>always <see langword="true"/>, as Java's base call returns.</returns>
    public bool StopCellEditing()
    {
        if (m_editor is VLookup lookup)
        {
            lookup.SetStopEditing(true);
        }

        return true;
    }

    /// <summary>Cancels editing and marks the editor as such (Java <c>cancelCellEditing</c>).</summary>
    public void CancelCellEditing()
    {
        if (m_editor is VLookup lookup)
        {
            lookup.SetStopEditing(true);
        }
    }

    /// <summary>Registers the listener the editor's actions are forwarded to (Java <c>setActionListener</c>).</summary>
    /// <param name="listener">the listener, or <see langword="null"/>.</param>
    public void SetActionListener(AppsAction.ActionListenerHandler? listener) => actionListener = listener;

    /// <summary>Disposes the cell editor: the field, the editor and the table are dropped (Java <c>dispose</c>).</summary>
    public void Dispose()
    {
        m_editor = null;
        m_mField = null;
        m_table = null;
    }

    /// <summary>
    /// Supplies Java's <c>UIManager.getBorder("Table.focusCellHighlightBorder")</c>: the ported <see cref="UIManager"/>
    /// keeps no border defaults, so a one-pixel highlight line is returned (see the type remarks).
    /// </summary>
    /// <returns>the border.</returns>
    private static Border GetFocusCellHighlightBorder()
        => BorderFactory.CreateLineBorder(SystemColors.Highlight);

    /// <summary>
    /// Forwards the editor's action to <see cref="ActionPerformed"/> (the handler Java registered with
    /// <c>m_editor.addActionListener(this)</c>).
    /// </summary>
    /// <param name="sender">the editor that raised the action.</param>
    /// <param name="e">the event arguments.</param>
    private void OnEditorAction(object? sender, EventArgs e)
    {
        _ = e;
        ActionPerformed(string.Empty, sender as Control);
    }
}
