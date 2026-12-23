using Compiere.Swing;

namespace Compiere.Grid.Ed;

/// <summary>
/// Renderer for the Row-ID column: a selection checkbox or a button. Port of
/// <c>org.compiere.grid.ed.VRowIDRenderer</c>.
/// </summary>
/// <remarks>
/// <b>Documented substitutions:</b> Java implements <c>TableCellRenderer</c> for a <c>JTable</c>; the port keeps the same
/// accessor with a <see cref="DataGridView"/> as the table counterpart and returns the <see cref="Control"/> to render (the
/// Java method's return type is <c>Component</c>). The value is the Java <c>Object[] { rowId, Boolean selected }</c>.
/// </remarks>
public sealed class VRowIDRenderer : IDataGridViewCellRendererComponent
{
    /// <summary>Whether selection is displayed (Java <c>m_select</c>).</summary>
    private bool m_select;

    /// <summary>The non-selectable button (Java <c>m_button</c>).</summary>
    private readonly Button m_button = new();

    /// <summary>The selection checkbox, created on demand (Java <c>m_check</c>).</summary>
    private CheckBox? m_check;

    /// <summary>Creates the renderer (Java <c>VRowIDRenderer(boolean)</c>).</summary>
    /// <param name="enableSelection">whether selection is displayed.</param>
    public VRowIDRenderer(bool enableSelection) => m_select = enableSelection;

    /// <summary>Enables or disables selection display (Java <c>setEnableSelection</c>).</summary>
    /// <param name="showSelection">the flag.</param>
    public void SetEnableSelection(bool showSelection) => m_select = showSelection;

    /// <summary>Returns the component to render the cell (Java <c>getTableCellRendererComponent</c>).</summary>
    /// <param name="table">the table.</param>
    /// <param name="value">the value: <c>{ rowId, Boolean }</c>.</param>
    /// <param name="isSelected">whether the row is selected.</param>
    /// <param name="hasFocus">whether the cell has focus.</param>
    /// <param name="row">the row.</param>
    /// <param name="column">the column.</param>
    /// <returns>the rendering control.</returns>
    public Control GetTableCellRendererComponent(DataGridView table, object? value, bool isSelected, bool hasFocus,
        int row, int column)
    {
        _ = table;
        _ = isSelected;
        _ = hasFocus;
        _ = row;
        _ = column;

        if (m_select)
        {
            m_check ??= new CheckBox
            {
                CheckAlign = ContentAlignment.MiddleCenter,
                AutoSize = false,
                Size = new Size(16, 16),
            };
            var data = value as object?[];
            if (data is null || data.Length < 2 || data[1] is null)
            {
                m_check.Checked = false;
            }
            else
            {
                m_check.Checked = data[1] as bool? ?? false;
            }

            return m_check;
        }

        return m_button;
    }
}
