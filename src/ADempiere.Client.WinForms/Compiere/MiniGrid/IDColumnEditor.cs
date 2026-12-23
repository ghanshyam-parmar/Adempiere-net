using Compiere.Swing;
using Compiere.Util;

namespace Compiere.MiniGrid;

/// <summary>
/// ID-column cell editor: a check box whose change is pushed to the table immediately, so the selection is noticed without
/// leaving the cell. Port of <c>org.compiere.minigrid.IDColumnEditor</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>AbstractCellEditor</c>, implements <c>TableCellEditor</c> and <c>ActionListener</c>, and keeps the
/// selection as an <see cref="IDColumn"/> so the record ID travels with the check state. The port keeps the same state and
/// the same accessors; the reported value is still the <see cref="IDColumn"/>.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JTable</c> → <see cref="DataGridView"/>; the returned <c>Component</c> → <see cref="Control"/> (and
/// <see langword="null"/> stays <see langword="null"/> for a value that is not an <see cref="IDColumn"/>).</item>
/// <item><c>CCheckBox</c> → the ported <see cref="CCheckBox"/> (Java used the Adempiere subclass); <c>isSelected</c>/
/// <c>setSelected</c> → <see cref="CheckBox.Checked"/>.</item>
/// <item><c>setMargin(new Insets(0,0,0,0))</c> → <see cref="Control.Padding"/> = <see cref="Padding.Empty"/>.</item>
/// <item><c>setHorizontalAlignment(JLabel.CENTER)</c> → <see cref="CheckBox.CheckAlign"/> =
/// <see cref="ContentAlignment.MiddleCenter"/>.</item>
/// <item><c>m_check.addActionListener(this)</c> → the check box's <see cref="CheckBox.CheckedChanged"/> event calling
/// <see cref="ActionPerformed"/>; <see cref="CCheckBox"/> has no <c>AddActionListener</c> member in the port, and a check
/// box's action is its state change, so <c>CheckedChanged</c> is the handler that fires on the same user gesture. Unlike the
/// Java <c>ActionListener</c>, <c>CheckedChanged</c> also fires for programmatic changes, so
/// <see cref="GetTableCellEditorComponent"/> raises a guard flag while it assigns the state — otherwise setting up the editor
/// would already end the edit.</item>
/// <item><c>m_table.editingStopped(new ChangeEvent(this))</c> → <see cref="DataGridView.EndEdit"/> (commit and end the
/// cell edit, the WinForms counterpart of ending editing on the table) followed by the port's cell-editor listener list.
/// The Java <c>ChangeEvent</c> payload has no <see cref="EventArgs"/> counterpart, so handlers receive
/// <see cref="EventArgs.Empty"/>.</item>
/// <item><c>AbstractCellEditor</c>'s listener plumbing is kept as <see cref="AddCellEditorListener"/> /
/// <see cref="RemoveCellEditorListener"/> (as in the ported <c>TableCellNone</c>) and is <i>not</i> a no-op: it is raised
/// from <see cref="StopCellEditing"/> and <see cref="CancelCellEditing"/> as Java's <c>fireEditingStopped</c>/
/// <c>fireEditingCanceled</c> did. Because the port models a Java listener as <see cref="EventHandler"/>, the Java
/// <c>editingStopped(boolean)</c> flag is not carried in the event arguments.</item>
/// <item><c>isCellEditable(EventObject)</c>/<c>shouldSelectCell(EventObject)</c> lose their <c>EventObject</c> parameter: the
/// port's cell-editor contract (<see cref="IDataGridViewCellEditor"/>) has no event for the decision (same choice as the
/// ported <c>TableCellNone</c>).</item>
/// </list>
/// </remarks>
public class IDColumnEditor : IDataGridViewCellEditor
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 7263316764540177503L;

    /// <summary>the selection (Java <c>m_check</c>).</summary>
    private readonly CCheckBox m_check = new();

    /// <summary>temporary value (Java <c>m_value</c>).</summary>
    private IDColumn? m_value;

    /// <summary>The table being edited (Java <c>m_table</c>).</summary>
    private DataGridView? m_table;

    /// <summary>The ported cell-editor listeners (Java <c>AbstractCellEditor</c>'s listener list).</summary>
    private EventHandler? m_cellEditorListeners;

    /// <summary>
    /// Whether the check box is being set programmatically. The substituted <see cref="CheckBox.CheckedChanged"/> event fires
    /// for programmatic changes too, whereas the Java <c>ActionListener</c> fires only for the user's action — this flag keeps
    /// the two equivalent so setting up the editor does not end the edit.
    /// </summary>
    private bool m_setting;

    /// <summary>Creates the editor and its check box (Java <c>IDColumnEditor()</c>).</summary>
    public IDColumnEditor()
    {
        m_check.Padding = Padding.Empty;
        m_check.CheckAlign = ContentAlignment.MiddleCenter;
        m_check.CheckedChanged += ActionPerformed;
    }

    /// <summary>Returns the selection status as an <see cref="IDColumn"/> (Java <c>getCellEditorValue</c>).</summary>
    /// <returns>the current <see cref="IDColumn"/>, or <see langword="null"/> when the cell value was not one.</returns>
    public object? GetCellEditorValue()
    {
        m_value?.SetSelected(m_check.Checked);
        return m_value;
    }

    /// <summary>Sets the value and returns the check box that edits the cell (Java <c>getTableCellEditorComponent</c>).</summary>
    /// <param name="table">the table.</param>
    /// <param name="value">the value; only an <see cref="IDColumn"/> is accepted.</param>
    /// <param name="isSelected">whether the row is selected.</param>
    /// <param name="row">the row.</param>
    /// <param name="column">the column.</param>
    /// <returns>the editing control, or <see langword="null"/> when the value is not an <see cref="IDColumn"/>.</returns>
    public Control? GetTableCellEditorComponent(DataGridView table, object? value, bool isSelected, int row, int column)
    {
        _ = isSelected;
        _ = row;
        _ = column;

        m_table = table;
        //  set value
        if (value is not IDColumn idColumn)
        {
            m_value = null;
            return null;
            //  Java throws no exception either — the throw is commented out in the Java source.
        }

        m_value = idColumn;
        //  set editor value
        m_setting = true;
        try
        {
            m_check.Checked = idColumn.IsSelected();
        }
        finally
        {
            m_setting = false;
        }

        return m_check;
    }

    /// <summary>Whether the cell can be edited (Java <c>isCellEditable</c>): always.</summary>
    /// <returns><see langword="true"/>.</returns>
    public bool IsCellEditable() => true;

    /// <summary>Whether the cell should be selected (Java <c>shouldSelectCell</c>): always.</summary>
    /// <returns><see langword="true"/>.</returns>
    public bool ShouldSelectCell() => true;

    /// <summary>Stops editing and notifies the listeners (Java <c>AbstractCellEditor.stopCellEditing</c>).</summary>
    /// <returns><see langword="true"/>.</returns>
    public bool StopCellEditing()
    {
        m_cellEditorListeners?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>Cancels editing and notifies the listeners (Java <c>AbstractCellEditor.cancelCellEditing</c>).</summary>
    public void CancelCellEditing() => m_cellEditorListeners?.Invoke(this, EventArgs.Empty);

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

    /// <summary>
    /// Action listener of the check box: forces the table to notice the change immediately (Java
    /// <c>actionPerformed</c>).
    /// </summary>
    /// <param name="sender">the check box.</param>
    /// <param name="e">the event.</param>
    public void ActionPerformed(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;

        if (m_setting)
        {
            //  Programmatic selection change, not the user's action (Java's ActionListener only saw user actions).
            return;
        }

        if (m_table is not null)
        {
            //  Java: m_table.editingStopped(new ChangeEvent(this));
            m_table.EndEdit();
            m_cellEditorListeners?.Invoke(this, EventArgs.Empty);
        }
    }
}
