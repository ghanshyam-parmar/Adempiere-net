using Compiere.Grid.Ed;
using Compiere.Model;
using Compiere.Model.Lookup;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps.Search;

/// <summary>
/// Cell editor for the Find window's Value fields: the editing control depends on the display type of the selected column
/// and saves the entry the way it is used in the query. Port of <c>org.compiere.apps.search.FindValueEditor</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>AbstractCellEditor</c> and implements <c>TableCellEditor</c>, holding a <c>VEditor</c> that it
/// creates per cell from the target field (a <c>VNumber</c> for a key, otherwise whatever <c>VEditorFactory</c> returns, with
/// a <c>VString</c> fallback). The port implements the port's cell-editor contract
/// (<see cref="IDataGridViewCellEditor"/>) with the same dispatch and value transfer.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JTable</c> → <see cref="DataGridView"/>; the returned <c>Component</c> → <see cref="Control"/> (the ported
/// <see cref="VEditor"/> implementations are controls; the interface itself has no <c>Control</c> base, so the return is an
/// explicit cast — the same adaptation <c>MiniCellEditor</c>/<c>VCellEditor</c> record).</item>
/// <item><c>table.getModel().getValueAt(row, Find.INDEX_OPERATOR)</c> → <see cref="DataGridViewRow"/>'s cell value at the
/// ported <see cref="Find.INDEX_OPERATOR"/> (the ported <c>Find</c> grid is unbound, so the row/column indexes are the model
/// indexes Java used).</item>
/// <item><c>MQuery.OPERATORS[MQuery.BETWEEN_INDEX]</c>/<c>ValueNamePair</c> → the ported <see cref="MQuery.OPERATORS"/> and
/// <see cref="ValueNamePair"/>; the Java <c>equals</c> test is the ported <see cref="ValueNamePair.Equals(object?)"/>.</item>
/// <item><c>isCellEditable(EventObject)</c>/<c>shouldSelectCell(EventObject)</c> lose their <c>EventObject</c> parameter —
/// the port's contract has no event for the decision — and keep the constant <see langword="true"/>.</item>
/// <item><c>getCellEditorValue</c> → <see cref="GetCellEditorValue"/>; a <see langword="null"/> editor yields
/// <see langword="null"/>, as in Java.</item>
/// </list>
/// <para><b>Port gaps:</b> none. The disabled ("to" without BETWEEN) branch returns <see langword="null"/> through the
/// non-nullable contract with the same meaning Java's <c>null</c> return had.</para>
/// </remarks>
public sealed class FindValueEditor : IDataGridViewCellEditor
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = -4819832280924881253L;

    /// <summary>The Find window (Java <c>m_find</c>).</summary>
    private readonly Find m_find;

    /// <summary>Whether this is the "to" value column (Java <c>m_valueToColumn</c>).</summary>
    private readonly bool m_valueToColumn;

    /// <summary>Whether BETWEEN is selected (Java <c>m_between</c>).</summary>
    private bool m_between;

    /// <summary>The editor (Java <c>m_editor</c>), created per cell.</summary>
    private VEditor? m_editor;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(FindValueEditor));

    /// <summary>
    /// Creates the editor (Java <c>FindValueEditor(Find, boolean)</c>).
    /// </summary>
    /// <param name="find">the Find window.</param>
    /// <param name="valueTo">whether it is the "to" value column.</param>
    public FindValueEditor(Find find, bool valueTo)
    {
        m_find = find;
        m_valueToColumn = valueTo;
    }   //  FindValueEditor

    /// <summary>
    /// Gets the current value of the editor (Java <c>getCellEditorValue</c>): the editor's value, which is an
    /// <see cref="int"/>, a <see cref="decimal"/> or a <see cref="string"/>.
    /// </summary>
    /// <returns>the value, or <see langword="null"/> when there is no editor.</returns>
    public object? GetCellEditorValue()
    {
        if (m_editor is null)
        {
            return null;
        }

        var obj = m_editor.GetValue();  //  returns Integer, BigDecimal, String
        s_log.Config("Obj=" + obj);
        return obj;
    }   //  getCellEditorValue

    /// <summary>
    /// Creates the editor control for a cell and sets its value (Java <c>getTableCellEditorComponent</c>).
    /// </summary>
    /// <param name="table">the table.</param>
    /// <param name="value">the value.</param>
    /// <param name="isSelected">whether the cell is selected (unused, as in Java).</param>
    /// <param name="row">the row.</param>
    /// <param name="col">the column (unused, as in Java).</param>
    /// <returns>the editor control, or <see langword="null"/> when the "to" column is disabled.</returns>
    public Control GetTableCellEditorComponent(DataGridView table, object? value, bool isSelected, int row, int col)
    {
        _ = isSelected;
        _ = col;
        //  Between - enables valueToColumn
        m_between = false;
        var betweenValue = table.Rows[row].Cells[Find.INDEX_OPERATOR].Value;
        if (m_valueToColumn && betweenValue is not null
            && MQuery.OPERATORS[MQuery.BETWEEN_INDEX].Equals(betweenValue))
        {
            m_between = true;
        }

        var enabled = !m_valueToColumn || (m_valueToColumn && m_between);
        s_log.Config("(" + value + ") - Enabled=" + enabled);

        if (enabled)
        {
            string? columnName = null;
            var column = table.Rows[row].Cells[Find.INDEX_COLUMNNAME].Value;
            if (column is ValueNamePair pair)
            {
                columnName = pair.Value;
            }

            //  Create Editor
            var field = m_find.GetTargetMField(columnName);
            if (field is not null && field.IsKey())
            {
                m_editor = new VNumber(columnName, false, false, true, DisplayType.Integer, columnName);
            }
            else
            {
                m_editor = VEditorFactory.GetEditor(field, true);
            }

            if (m_editor is null)
            {
                m_editor = new VString();
            }

            m_editor.SetValue(value);
            m_editor.SetReadWrite(enabled);
            m_editor.SetBorder(null);
        }
        else
        {
            m_editor = null;
        }

        //
        return (Control)m_editor!;
    }   //  getTableCellEditorComponent

    /// <summary>
    /// Whether the cell is editable (Java <c>isCellEditable</c>): always.
    /// </summary>
    /// <returns><see langword="true"/>.</returns>
    public bool IsCellEditable() => true;

    /// <summary>
    /// Whether the cell should be selected (Java <c>shouldSelectCell</c>): only for the value column, or when the "to"
    /// column is enabled by BETWEEN.
    /// </summary>
    /// <returns>the flag.</returns>
    public bool ShouldSelectCell() => !m_valueToColumn || (m_valueToColumn && m_between);

    /// <summary>Stops editing (Java <c>AbstractCellEditor.stopCellEditing</c>).</summary>
    /// <returns><see langword="true"/>.</returns>
    public bool StopCellEditing() => true;

    /// <summary>Cancels editing (Java <c>AbstractCellEditor.cancelCellEditing</c>).</summary>
    public void CancelCellEditing()
    {
    }
}   //  FindValueEditor
