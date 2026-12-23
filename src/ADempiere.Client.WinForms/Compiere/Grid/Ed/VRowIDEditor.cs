using Compiere.Util;

namespace Compiere.Grid.Ed;

/// <summary>
/// Row-ID cell editor providing the selection checkbox. Port of <c>org.compiere.grid.ed.VRowIDEditor</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b> Java extends <c>AbstractCellEditor</c> and implements <c>TableCellEditor</c> for a
/// <c>JTable</c>; WinForms grid cells are edited through <c>IDataGridViewEditingControl</c>, which the port's grid
/// (<see cref="Compiere.Grid.VTable"/>) does not use for this column, so the class keeps the Java contract with a
/// <see cref="DataGridView"/> as the table counterpart: <c>GetTableCellEditorComponent</c> returns the editing
/// <see cref="Control"/>, and the caller hosts it. The value is the Java <c>Object[] { rowId, Boolean selected }</c>.</para>
/// <para>The checkbox is a <see cref="CheckBox"/> (Java <c>JCheckBox</c>) centred with no margin.</para>
/// </remarks>
public class VRowIDEditor
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = -787968703981149591L;

    private readonly CheckBox m_cb = new();
    private object?[]? m_rid;
    private bool m_select;

    private static readonly CLogger log = CLogger.GetCLogger(typeof(VRowIDEditor));

    /// <summary>Creates the editor (Java <c>VRowIDEditor(boolean)</c>).</summary>
    /// <param name="select">whether selection is enabled.</param>
    public VRowIDEditor(bool select)
    {
        m_select = select;
        m_cb.Margin = Padding.Empty;
        m_cb.Padding = Padding.Empty;
        m_cb.CheckAlign = ContentAlignment.MiddleCenter;
        m_cb.AutoSize = false;
        m_cb.Size = new Size(16, 16);
    }

    /// <summary>Enables or disables selection display (Java <c>setEnableSelection</c>).</summary>
    /// <param name="showSelection">the flag.</param>
    public void SetEnableSelection(bool showSelection) => m_select = showSelection;

    /// <summary>Whether the cell can start editing (Java <c>isCellEditable</c>).</summary>
    /// <param name="anEvent">the event, ignored as in Java.</param>
    /// <returns>the selection flag.</returns>
    public bool IsCellEditable(EventArgs? anEvent)
    {
        _ = anEvent;
        return m_select;
    }

    /// <summary>
    /// Sets the initial value and returns the control to host (Java <c>getTableCellEditorComponent</c>).
    /// </summary>
    /// <param name="table">the table.</param>
    /// <param name="value">the value: <c>{ rowId, Boolean }</c>.</param>
    /// <param name="isSelected">whether the row is selected.</param>
    /// <param name="row">the row.</param>
    /// <param name="col">the column.</param>
    /// <returns>the editing control.</returns>
    public Control GetTableCellEditorComponent(DataGridView table, object? value, bool isSelected, int row, int col)
    {
        _ = table;
        _ = isSelected;
        log.Fine("Value=" + value + ", row=" + row + ", col=" + col);
        m_rid = value as object?[];
        if (m_rid is null || m_rid.Length < 2 || m_rid[1] is null)
        {
            m_cb.Checked = false;
        }
        else
        {
            m_cb.Checked = m_rid[1] as bool? ?? false;
        }

        return m_cb;
    }

    /// <summary>Whether the editing cell should be selected (Java <c>shouldSelectCell</c>).</summary>
    /// <param name="anEvent">the event, ignored as in Java.</param>
    /// <returns>the selection flag.</returns>
    public bool ShouldSelectCell(EventArgs? anEvent)
    {
        _ = anEvent;
        return m_select;
    }

    /// <summary>Returns the value contained in the editor (Java <c>getCellEditorValue</c>).</summary>
    /// <returns>the <c>{ rowId, Boolean }</c> array, or <see langword="null"/>.</returns>
    public object? GetCellEditorValue()
    {
        log.Fine("" + m_cb.Checked);
        if (m_rid is null || m_rid.Length < 2)
        {
            return null;
        }

        m_rid[1] = m_cb.Checked;
        return m_rid;
    }
}
