using Compiere.Swing;

namespace Compiere.Report.Core;

/// <summary>
/// Cell editor for the report result table. The Java class is a read-only editor: it never supplies an editing component
/// and never returns a value, and it reports the cell editable only when its report column is writable. Port of
/// <c>org.compiere.report.core.ResultTableCellEditor</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>AbstractCellEditor</c>/<c>TableCellEditor</c> → the port's cell-editor contract,
/// <see cref="Compiere.Swing.IDataGridViewCellEditor"/> (the port has no Swing base class). The <c>TableCellEditor</c>
/// members <c>stopCellEditing</c>, <c>cancelCellEditing</c> and the <c>CellEditorListener</c> add/remove pair, which Java
/// inherited from <c>AbstractCellEditor</c>, are declared here with the same behaviour — as the ported
/// <see cref="Compiere.MiniGrid.ROCellEditor"/> documents for the same substitution.</item>
/// <item><c>JTable</c> → <see cref="DataGridView"/>; the returned <c>java.awt.Component</c> → <see cref="Control"/>.</item>
/// <item><c>getTableCellEditorComponent</c> returns <see langword="null"/> in <b>both</b> Java branches (that is the
/// Java source, not a gap): the cell is never edited in place. The port keeps the two branches and the
/// <see langword="null"/> results.</item>
/// <item><c>getCellEditorValue</c> likewise returns <see langword="null"/> in both Java branches; kept.</item>
/// <item><c>isCellEditable(EventObject)</c>/<c>shouldSelectCell(EventObject)</c> lose their <c>EventObject</c> parameter:
/// the port's cell-editor contract has no event for the decision (same choice as the ported
/// <see cref="TableCellNone"/> and <c>ROCellEditor</c>).</item>
/// </list>
/// </remarks>
public class ResultTableCellEditor : IDataGridViewCellEditor
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = -5173884011593230904L;

    /// <summary>Report column, or <see langword="null"/> for the read-only default editor (Java <c>m_rc</c>).</summary>
    private readonly RColumn? m_rc;

    /// <summary>The ported cell-editor listeners (Java <c>AbstractCellEditor</c>'s listener list).</summary>
    private EventHandler? m_cellEditorListeners;

    /// <summary>
    /// Creates the read-only editor (Java <c>ResultTableCellEditor()</c>).
    /// </summary>
    public ResultTableCellEditor()
    {
    }   //  ResultTableCellEditor

    /// <summary>
    /// Creates the editor for a report column (Java <c>ResultTableCellEditor(RColumn)</c>).
    /// </summary>
    /// <param name="rc">the report column.</param>
    public ResultTableCellEditor(RColumn rc)
    {
        m_rc = rc;
    }   //  ResultTableCellEditor(RColumn)

    /// <summary>
    /// Returns the editing component (Java <c>getTableCellEditorComponent</c>): <see langword="null"/>, because the Java
    /// editor never edits in place.
    /// </summary>
    /// <param name="table">the table (unused).</param>
    /// <param name="value">the value (unused).</param>
    /// <param name="isSelected">whether the row is selected (unused).</param>
    /// <param name="row">the row (unused).</param>
    /// <param name="col">the column (unused).</param>
    /// <returns>always <see langword="null"/>.</returns>
    public Control? GetTableCellEditorComponent(DataGridView table, object? value, bool isSelected, int row, int col)
    {
        _ = table;
        _ = value;
        _ = isSelected;
        _ = row;
        _ = col;
        if (m_rc is null)
        {
            return null;
        }

        return null;
    }   //  getTableCellEditorComponent

    /// <summary>
    /// Returns the edited value (Java <c>getCellEditorValue</c>): <see langword="null"/>, because there is no editing
    /// component.
    /// </summary>
    /// <returns>always <see langword="null"/>.</returns>
    public object? GetCellEditorValue()
    {
        if (m_rc is null)
        {
            return null;
        }

        return null;
    }   //  getCellEditorValue

    /// <summary>
    /// Whether the cell is editable (Java <c>isCellEditable(EventObject)</c>): only when the report column is writable.
    /// </summary>
    /// <returns>the flag.</returns>
    public bool IsCellEditable() => m_rc is not null && !m_rc.IsReadOnly();   //  isCellEditable

    /// <summary>
    /// Whether the cell should be selected (Java <c>shouldSelectCell(EventObject)</c>): same condition as
    /// <see cref="IsCellEditable"/>.
    /// </summary>
    /// <returns>the flag.</returns>
    public bool ShouldSelectCell() => m_rc is not null && !m_rc.IsReadOnly();   //  shouldSelectCell

    /// <summary>
    /// Stops editing and notifies the listeners (Java <c>AbstractCellEditor.stopCellEditing</c>).
    /// </summary>
    /// <returns>always <see langword="true"/>.</returns>
    public bool StopCellEditing()
    {
        m_cellEditorListeners?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>
    /// Cancels editing and notifies the listeners (Java <c>AbstractCellEditor.cancelCellEditing</c>).
    /// </summary>
    public void CancelCellEditing() => m_cellEditorListeners?.Invoke(this, EventArgs.Empty);

    /// <summary>
    /// Adds a cell-editor listener (Java <c>AbstractCellEditor.addCellEditorListener</c>).
    /// </summary>
    /// <param name="handler">the handler.</param>
    public void AddCellEditorListener(EventHandler? handler)
    {
        if (handler is not null)
        {
            m_cellEditorListeners += handler;
        }
    }

    /// <summary>
    /// Removes a cell-editor listener (Java <c>AbstractCellEditor.removeCellEditorListener</c>).
    /// </summary>
    /// <param name="handler">the handler.</param>
    public void RemoveCellEditorListener(EventHandler? handler)
    {
        if (handler is not null)
        {
            m_cellEditorListeners -= handler;
        }
    }
}   //  ResultTableCellEditor
