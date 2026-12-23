namespace Compiere.Swing;

/// <summary>
/// Dummy cell editor/renderer for an invisible column. Port of <c>org.compiere.swing.TableCellNone</c>.
/// </summary>
/// <remarks>
/// Java implements both <c>TableCellEditor</c> and <c>TableCellRenderer</c> and returns <see langword="null"/> from both
/// component methods, so the column is never drawn and never edited. The port keeps the same members and contract; the
/// WinForms grid asks a cell's editor/renderer only when it is visible, so a null control means "nothing to show".
/// </remarks>
public class TableCellNone : IDataGridViewCellEditor, IDataGridViewCellRenderer
{
    private object? m_value;
    private readonly string m_columnName;

    /// <summary>Creates the placeholder for a column (Java <c>TableCellNone(String)</c>).</summary>
    /// <param name="columnName">the column name.</param>
    public TableCellNone(string columnName)
    {
        m_columnName = columnName;
    }

    /// <summary>The column this placeholder belongs to.</summary>
    public string GetColumnName() => m_columnName;

    /// <summary>Returns the value the grid passed in (Java <c>getCellEditorValue</c>).</summary>
    /// <returns>the value.</returns>
    public object? GetCellEditorValue() => m_value;

    /// <summary>Interprets the value (Java <c>getTableCellEditorComponent</c>).</summary>
    /// <param name="value">the value.</param>
    /// <returns>always <see langword="null"/> (nothing to draw).</returns>
    public Control? GetTableCellEditorComponent(object? value)
    {
        m_value = value;
        return null;
    }

    /// <summary>Describes the value for the renderer (Java <c>getTableCellRendererComponent</c>).</summary>
    /// <param name="value">the value.</param>
    /// <returns>always <see langword="null"/> (nothing to draw).</returns>
    public Control? GetTableCellRendererComponent(object? value)
    {
        m_value = value;
        return null;
    }

    /// <summary>Whether the cell is editable (Java <c>isCellEditable</c>): never.</summary>
    /// <returns><see langword="false"/>.</returns>
    public bool IsCellEditable() => false;

    /// <summary>Whether the cell should be selected (Java <c>shouldSelectCell</c>): never.</summary>
    /// <returns><see langword="false"/>.</returns>
    public bool ShouldSelectCell() => false;

    /// <summary>Stops editing (Java <c>stopCellEditing</c>).</summary>
    /// <returns><see langword="true"/>.</returns>
    public bool StopCellEditing() => true;

    /// <summary>Cancels editing (Java <c>cancelCellEditing</c>).</summary>
    public void CancelCellEditing()
    {
    }

    /// <summary>Adds a listener (Java <c>addCellEditorListener</c>); the placeholder has no state to report.</summary>
    /// <param name="handler">the handler.</param>
    public void AddCellEditorListener(EventHandler? handler)
    {
    }

    /// <summary>Removes a listener (Java <c>removeCellEditorListener</c>).</summary>
    /// <param name="handler">the handler.</param>
    public void RemoveCellEditorListener(EventHandler? handler)
    {
    }
}

/// <summary>Contract of the cell editor the ported grid relies on (Java <c>TableCellEditor</c>).</summary>
public interface IDataGridViewCellEditor
{
    /// <summary>The current value.</summary>
    /// <returns>the value.</returns>
    object? GetCellEditorValue();

    /// <summary>Whether the cell is editable.</summary>
    /// <returns>the flag.</returns>
    bool IsCellEditable();
}

/// <summary>Contract of the cell renderer the ported grid relies on (Java <c>TableCellRenderer</c>).</summary>
public interface IDataGridViewCellRenderer
{
}

/// <summary>
/// Contract of a renderer that can produce its rendering component (Java <c>TableCellRenderer.getTableCellRendererComponent</c>).
/// </summary>
/// <remarks>
/// <para>Java's <c>TableCellRenderer</c> declares both <c>getTableCellRendererComponent</c> and <c>getPreferredSize</c>; the
/// port's <see cref="IDataGridViewCellRenderer"/> is only the marker the renderer registries use, because a
/// <see cref="DataGridView"/> cell is painted by its cell template and no renderer instance can be returned to it. This
/// companion contract keeps the Java method signature on the renderers that the ported grid's formatting pipeline
/// (<see cref="CTable"/>) actually drives: the grid calls it and copies the returned
/// control's text, alignment and colours into the cell style.</para>
/// </remarks>
public interface IDataGridViewCellRendererComponent
{
    /// <summary>
    /// Returns the control that renders the cell (Java <c>getTableCellRendererComponent(JTable, Object, boolean, boolean,
    /// int, int)</c>).
    /// </summary>
    /// <param name="table">the grid being rendered.</param>
    /// <param name="value">the cell value.</param>
    /// <param name="isSelected">whether the row/cell is selected.</param>
    /// <param name="hasFocus">whether the cell has focus.</param>
    /// <param name="row">the row index, or -1 for a header.</param>
    /// <param name="column">the column index.</param>
    /// <returns>the rendering control.</returns>
    Control GetTableCellRendererComponent(DataGridView table, object? value, bool isSelected, bool hasFocus, int row,
        int column);
}