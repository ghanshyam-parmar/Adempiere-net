using Adempiere.Plaf;
using Compiere.Swing;

namespace Compiere.MiniGrid;

/// <summary>
/// Cell renderer showing a centred check box driven by Boolean values. Port of
/// <c>org.compiere.minigrid.CheckRenderer</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>DefaultTableCellRenderer</c> and keeps a <c>JCheckBox</c> that it returns from
/// <c>getTableCellRendererComponent</c> after colouring it by the cell's editable/selected state. The port keeps the same
/// state machine and returns the check box's <see cref="Control"/>.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JTable</c> → <see cref="DataGridView"/>; the returned <c>Component</c> → <see cref="Control"/>.</item>
/// <item><c>JCheckBox</c> → <see cref="CheckBox"/> (the ported <c>CCheckBox</c> is used where Java used the Adempiere
/// subclass, which this renderer does not).</item>
/// <item><c>setMargin(new Insets(0,0,0,0))</c> → <see cref="Control.Padding"/> = <see cref="Padding.Empty"/> (the inner
/// space, which is what <c>Insets</c> was).</item>
/// <item><c>setHorizontalAlignment(JLabel.CENTER)</c> → <see cref="CheckBox.CheckAlign"/> =
/// <see cref="ContentAlignment.MiddleCenter"/>: a check box's alignment is the alignment of its box, as the ported
/// <c>VRowIDRenderer</c> does.</item>
/// <item><c>setOpaque(true)</c> has no WinForms counterpart (a control paints its background opaquely unless
/// <see cref="Control.BackColor"/> is transparent); it is documented rather than dropped silently.</item>
/// <item><c>table.isCellEditable(row, col)</c> → <see cref="IsCellEditable"/>, which combines the grid, row, column and
/// cell read-only flags — the effective DataGridView counterpart of <c>JTable.isCellEditable</c>. Java evaluates it twice
/// in one call; the port evaluates it once (the query has no side effects).</item>
/// <item><c>putClientProperty("SortColumn", …)</c> → <see cref="ClientProperties.Put"/> on the check box, because the
/// port's renderer is a plain class and the check box is the rendering control Java put the property on
/// (<c>DefaultTableCellRenderer</c> is its own component).</item>
/// <item><c>table.getSelectionBackground()</c> → the grid's own selection colour when set, otherwise the ported
/// look-and-feel value under the same key (<c>"Table.selectionBackground"</c>), otherwise
/// <see cref="SystemColors.Highlight"/>.</item>
/// <item><c>addChangeListener(ChangeListener)</c> → the check box's <see cref="CheckBox.CheckedChanged"/> event
/// (<see cref="EventHandler"/>).</item>
/// <item><c>((Boolean)value).booleanValue()</c> → the same unboxing cast (<c>(bool)value</c>), so a non-Boolean value
/// raises <see cref="InvalidCastException"/> exactly where Java raised <c>ClassCastException</c>.</item>
/// </list>
/// </remarks>
public sealed class CheckRenderer : IDataGridViewCellRenderer, IDataGridViewCellRendererComponent
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = -7687503957742100068L;

    /// <summary>Client-property key telling the sorter not to sort on the ID value (Java <c>"SortColumn"</c>).</summary>
    private const string SortColumnKey = "SortColumn";

    /// <summary>Look-and-feel key of the table selection background (Java <c>table.getSelectionBackground()</c>).</summary>
    private const string SelectionBackgroundKey = "Table.selectionBackground";

    /// <summary>The check box shown in the cell (Java <c>m_check</c>).</summary>
    private readonly CheckBox m_check = new();

    /// <summary>Creates the renderer and configures its check box (Java <c>CheckRenderer()</c>).</summary>
    public CheckRenderer()
    {
        m_check.Padding = Padding.Empty;
        m_check.CheckAlign = ContentAlignment.MiddleCenter;
    }

    /// <summary>Returns the check box that renders the cell (Java <c>getTableCellRendererComponent</c>).</summary>
    /// <param name="table">the table.</param>
    /// <param name="value">the Boolean value.</param>
    /// <param name="isSelected">whether the row is selected.</param>
    /// <param name="hasFocus">whether the cell has focus.</param>
    /// <param name="row">the row.</param>
    /// <param name="col">the column.</param>
    /// <returns>the rendering control, always the check box.</returns>
    public Control GetTableCellRendererComponent(DataGridView table, object? value, bool isSelected, bool hasFocus,
        int row, int col)
    {
        var editable = IsCellEditable(table, row, col);

        //  Set client properties to prevent sorting based on ID
        ClientProperties.Put(m_check, SortColumnKey, !editable);

        //  Background & Foreground
        var background = AdempierePLAF.GetFieldBackground_Normal();
        //  Selected is white on blue in Windows
        if (isSelected && !hasFocus)
        {
            background = GetSelectionBackground(table);
        }
        //  row not selected or field has focus
        else
        {
            //  Inactive Background
            if (!editable)
            {
                background = AdempierePLAF.GetFieldBackground_Inactive();
            }
        }

        //  Set Color
        m_check.BackColor = background;

        //  Value
        SetValue(value);
        return m_check;
    }

    /// <summary>Sets the check state from the value (Java <c>setValue</c>).</summary>
    /// <param name="value">the Boolean value; <see langword="null"/> clears the check.</param>
    public void SetValue(object? value) => m_check.Checked = value is not null && (bool)value;

    /// <summary>Registers a listener for check-state changes (Java <c>addChangeListener</c>).</summary>
    /// <param name="listener">the handler.</param>
    public void AddChangeListener(EventHandler listener) => m_check.CheckedChanged += listener;

    /// <summary>
    /// Whether the cell can be edited (Java <c>table.isCellEditable(row, col)</c>): the cell is editable when neither the
    /// grid, nor the row, nor the column, nor the cell itself is read-only.
    /// </summary>
    /// <param name="table">the table.</param>
    /// <param name="row">the row.</param>
    /// <param name="col">the column.</param>
    /// <returns>whether the cell is editable.</returns>
    private static bool IsCellEditable(DataGridView table, int row, int col)
        => !table.ReadOnly
            && !table.Rows[row].ReadOnly
            && !table.Columns[col].ReadOnly
            && !table.Rows[row].Cells[col].ReadOnly;

    /// <summary>
    /// Returns the table selection background (Java <c>table.getSelectionBackground()</c>): the grid's own selection
    /// colour when set, otherwise the ported look-and-feel value, otherwise the system highlight colour.
    /// </summary>
    /// <param name="table">the table.</param>
    /// <returns>the selection background colour.</returns>
    private static Color GetSelectionBackground(DataGridView table)
    {
        var selection = table.DefaultCellStyle.SelectionBackColor;
        if (!selection.IsEmpty)
        {
            return selection;
        }

        return UIManager.GetColor(SelectionBackgroundKey) ?? SystemColors.Highlight;
    }
}
