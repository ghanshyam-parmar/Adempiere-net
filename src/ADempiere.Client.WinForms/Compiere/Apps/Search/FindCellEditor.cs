using Adempiere.Plaf;
using Compiere.Grid.Ed;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps.Search;

/// <summary>
/// Cell editor used by the Find window's advanced grid: wraps a <see cref="CEditor"/>, forces the edited row to be selected,
/// and applies the normal text colour, the grid font and the focus-cell border. Port of
/// <c>org.compiere.apps.search.FindCellEditor</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>AbstractCellEditor</c>, implements <c>TableCellEditor</c> and <c>ActionListener</c>, and is
/// constructed with the editor component it wraps. The port implements the port's cell-editor contract
/// (<see cref="IDataGridViewCellEditor"/>) and keeps the same members (<c>getTableCellEditorComponent</c>,
/// <c>getCellEditorValue</c>, the editability/selection answers and <c>dispose</c>).</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JTable</c> → <see cref="DataGridView"/>; <c>Component</c>/<c>JComponent</c> → <see cref="Control"/>;
/// <c>CEditor</c> → the ported <see cref="CEditor"/> interface (its implementations are controls).</item>
/// <item><c>table.setRowSelectionInterval(row, row)</c> → <see cref="DataGridViewRow.Selected"/> = <see langword="true"/>
/// on the edited row.</item>
/// <item><c>AdempierePLAF.getTextColor_Normal()</c> → <see cref="AdempierePLAF.GetTextColor_Normal"/> and the control's
/// <see cref="Control.ForeColor"/>.</item>
/// <item><c>((JComponent)m_editor).setFont(table.getFont())</c> → <see cref="Control.Font"/> via
/// <see cref="VEditor.SetFont"/> when the editor exposes it, otherwise the control's font.</item>
/// <item><c>BorderFactory.createEmptyBorder()</c> for a <c>JComboBox</c> and
/// <c>UIManager.getBorder("Table.focusCellHighlightBorder")</c> otherwise: the ported <see cref="UIManager"/> exposes its
/// defaults through <see cref="UIManager.Get(object)"/>, so the focus border is looked up there and the empty border is
/// applied as <see langword="null"/> through <see cref="BorderSupport.Apply"/> (which is how the ported controls express
/// "no border"); when a combo box is edited its own flat style is kept.</item>
/// <item><c>isCellEditable(EventObject)</c>/<c>shouldSelectCell(EventObject)</c> lose their <c>EventObject</c> parameter —
/// the port's contract has no event for the decision — and keep the constant <see langword="true"/>.</item>
/// <item><c>actionPerformed</c> is empty in Java (the listener is commented out in its constructor) and is kept as the empty
/// <see cref="ActionPerformed"/> method.</item>
/// <item><c>dispose</c> → <see cref="Dispose"/>: the ported <see cref="CEditor"/> is not disposable, so the method clears the
/// two references, as Java did.</item>
/// </list>
/// <para><b>Port gaps:</b> none.</para>
/// </remarks>
public sealed class FindCellEditor : IDataGridViewCellEditor
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = -6542861196427426178L;

    /// <summary>Click count that starts editing (Java <c>CLICK_TO_START</c>).</summary>
    private const int CLICK_TO_START = 1;

    /// <summary>The table editor (Java <c>m_editor</c>).</summary>
    private CEditor? m_editor;

    /// <summary>The table (Java <c>m_table</c>); kept as Java kept it.</summary>
    private DataGridView? m_table;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(FindCellEditor));

    /// <summary>
    /// Creates the editor for a grid (Java <c>FindCellEditor(CEditor)</c>).
    /// </summary>
    /// <param name="component">the editor component.</param>
    public FindCellEditor(CEditor component)
    {
        m_editor = component;
    }   //  FindCellEditor

    /// <summary>
    /// Whether the cell is editable (Java <c>isCellEditable</c>): always.
    /// </summary>
    /// <returns><see langword="true"/>.</returns>
    public bool IsCellEditable() => true;

    /// <summary>
    /// Sets an initial value for the editor and returns the control (Java <c>getTableCellEditorComponent</c>).
    /// </summary>
    /// <param name="table">the table.</param>
    /// <param name="value">the value.</param>
    /// <param name="isSelected">whether the cell is selected (unused, as in Java).</param>
    /// <param name="row">the row.</param>
    /// <param name="col">the column (unused, as in Java).</param>
    /// <returns>the editor control.</returns>
    public Control GetTableCellEditorComponent(DataGridView table, object? value, bool isSelected, int row, int col)
    {
        _ = isSelected;
        _ = col;
        s_log.Config("r=" + row);
        if (row >= 0)
        {
            table.Rows[row].Selected = true;    //  force moving to new row
        }

        m_table = table;

        var editor = m_editor!;
        //  Set Value
        editor.SetValue(value);

        //  Set Background/Foreground to "normal" (unselected) colors
        if (editor is Control control)
        {
            control.ForeColor = AdempierePLAF.GetTextColor_Normal();

            //  Other UI
            control.Font = table.Font;
            if (editor is CComboBox)
            {
                BorderSupport.Apply(control, null);     //  Java: setBorder(BorderFactory.createEmptyBorder())
            }
            else
            {
                var border = UIManager.Get("Table.focusCellHighlightBorder") as Border;
                if (editor is VEditor vEditor)
                {
                    vEditor.SetBorder(border);
                }
                else
                {
                    BorderSupport.Apply(control, border);
                }
            }
        }

        //
        return (Control)editor;
    }   //  getTableCellEditorComponent

    /// <summary>
    /// Whether the editing cell should be selected (Java <c>shouldSelectCell</c>): always.
    /// </summary>
    /// <returns><see langword="true"/>.</returns>
    public bool ShouldSelectCell() => true;

    /// <summary>
    /// Returns the value contained in the editor (Java <c>getCellEditorValue</c>).
    /// </summary>
    /// <returns>the value, or <see langword="null"/> when the editor was disposed.</returns>
    public object? GetCellEditorValue() => m_editor?.GetValue();

    /// <summary>Stops editing (Java <c>AbstractCellEditor.stopCellEditing</c>).</summary>
    /// <returns><see langword="true"/>.</returns>
    public bool StopCellEditing() => true;

    /// <summary>Cancels editing (Java <c>AbstractCellEditor.cancelCellEditing</c>).</summary>
    public void CancelCellEditing()
    {
    }

    /// <summary>Action editor — stops the editor (Java <c>actionPerformed</c>: empty).</summary>
    public void ActionPerformed()
    {
    }

    /// <summary>Disposes the editor references (Java <c>dispose</c>).</summary>
    public void Dispose()
    {
        m_editor = null;
        m_table = null;
    }   //  dispose

    /// <summary>
    /// The table of the last edit (port-only read accessor for the Java field <c>m_table</c>, which Java assigns and never
    /// reads).
    /// </summary>
    /// <returns>the table, or <see langword="null"/> after <see cref="Dispose"/>.</returns>
    public DataGridView? GetTable() => m_table;
}   //  FindCellEditor
