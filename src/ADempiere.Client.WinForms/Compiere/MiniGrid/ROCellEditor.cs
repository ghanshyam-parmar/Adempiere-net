using Compiere.Swing;

namespace Compiere.MiniGrid;

/// <summary>
/// Read-only cell editor: an editing text field that never starts editing. Port of
/// <c>org.compiere.minigrid.ROCellEditor</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>DefaultCellEditor</c> over a <c>JTextField</c> and overrides only <c>isCellEditable</c> to return
/// <see langword="false"/>. The port keeps the text field, the read-only decision and the value transfer that Java inherited
/// from <c>DefaultCellEditor</c> (spelled out below because the port's grid contract,
/// <see cref="Compiere.Swing.IDataGridViewCellEditor"/>, declares only <c>getCellEditorValue</c>/<c>isCellEditable</c>).</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>javax.swing.JTextField</c> → <see cref="TextBox"/> (Java used the plain Swing field, not <c>CTextField</c>).</item>
/// <item><c>DefaultCellEditor.getTableCellEditorComponent</c> → <see cref="GetTableCellEditorComponent"/>: sets the text
/// field's text from the value and returns it as the <see cref="Control"/> to host (Java returns the
/// <c>JTextField</c>).</item>
/// <item><c>DefaultCellEditor.getCellEditorValue</c> → <see cref="GetCellEditorValue"/>: returns the text field's text
/// (Java returns <c>((JTextField)getComponent()).getText()</c>).</item>
/// <item><c>DefaultCellEditor.shouldSelectCell</c>/<c>stopCellEditing</c>/<c>cancelCellEditing</c> and the
/// <c>CellEditorListener</c> plumbing are kept with the same constants as Java's defaults (<see langword="true"/>,
/// <see langword="true"/>, no-op, listener list) — <c>AbstractCellEditor</c>/<c>DefaultCellEditor</c> are not ported as base
/// classes, so the members are declared here. The Java <c>editingStopped(boolean)</c> flag has no
/// <see cref="EventArgs"/> counterpart, so listeners receive <see cref="EventArgs.Empty"/>.</item>
/// <item><c>isCellEditable(EventObject)</c> loses its <c>EventObject</c> parameter: the port's cell-editor contract has no
/// event for the decision (same choice as the ported <c>TableCellNone</c>).</item>
/// <item><c>DefaultCellEditor</c>'s <c>clickCountToStart</c> and the <c>JTextField</c> action listener that stops editing on
/// Enter are not carried over: the port's grid commits an edit through <c>DataGridView.EndEdit</c>, so there is no cell
/// editor listener to install.</item>
/// </list>
/// </remarks>
public sealed class ROCellEditor : IDataGridViewCellEditor
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 1957123963696065686L;

    /// <summary>The editing text field (the <c>JTextField</c> Java passed to <c>DefaultCellEditor</c>).</summary>
    private readonly TextBox m_textField = new();

    /// <summary>The ported cell-editor listeners (Java <c>DefaultCellEditor</c>'s listener list).</summary>
    private EventHandler? m_cellEditorListeners;

    /// <summary>Creates the editor over an empty text field (Java <c>ROCellEditor()</c>).</summary>
    public ROCellEditor()
    {
    }

    /// <summary>Sets the value and returns the text field that would edit the cell (Java
    /// <c>DefaultCellEditor.getTableCellEditorComponent</c>).</summary>
    /// <param name="table">the table.</param>
    /// <param name="value">the value.</param>
    /// <param name="isSelected">whether the row is selected.</param>
    /// <param name="row">the row.</param>
    /// <param name="column">the column.</param>
    /// <returns>the editing control.</returns>
    public Control GetTableCellEditorComponent(DataGridView table, object? value, bool isSelected, int row, int column)
    {
        _ = table;
        _ = isSelected;
        _ = row;
        _ = column;

        m_textField.Text = value?.ToString() ?? string.Empty;
        return m_textField;
    }

    /// <summary>Returns the text the editor would contain (Java <c>DefaultCellEditor.getCellEditorValue</c>).</summary>
    /// <returns>the text.</returns>
    public object? GetCellEditorValue() => m_textField.Text;

    /// <summary>Indicates read-only (Java <c>isCellEditable</c>): never editable.</summary>
    /// <returns><see langword="false"/>.</returns>
    public bool IsCellEditable() => false;

    /// <summary>Whether the cell should be selected (Java <c>DefaultCellEditor.shouldSelectCell</c>): always.</summary>
    /// <returns><see langword="true"/>.</returns>
    public bool ShouldSelectCell() => true;

    /// <summary>Stops editing and notifies the listeners (Java <c>DefaultCellEditor.stopCellEditing</c>).</summary>
    /// <returns><see langword="true"/>.</returns>
    public bool StopCellEditing()
    {
        m_cellEditorListeners?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>Cancels editing and notifies the listeners (Java <c>DefaultCellEditor.cancelCellEditing</c>).</summary>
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
}
