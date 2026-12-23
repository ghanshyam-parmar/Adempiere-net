using Compiere.Swing;
using Compiere.Util;

namespace Compiere.MiniGrid;

/// <summary>
/// Renderer for the ID (selection) column: a check box for multi-selection, a button for single-selection. Port of
/// <c>org.compiere.minigrid.IDColumnRenderer</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>DefaultTableCellRenderer</c>, creates <i>either</i> a <c>JCheckBox</c> (multi-selection) or a
/// <c>JButton</c> (single-selection) in the constructor and returns it from <c>getTableCellRendererComponent</c>. The port
/// keeps both controls, the layout choice and the value interpretation, and returns the <see cref="Control"/>.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JTable</c> → <see cref="DataGridView"/>; the returned <c>Component</c> → <see cref="Control"/>.</item>
/// <item><c>JCheckBox</c> → <see cref="CheckBox"/>; <c>JButton</c> → <see cref="Button"/> (Java used the plain Swing
/// classes here, not <c>CCheckBox</c>/<c>CButton</c>).</item>
/// <item><c>setMargin(new Insets(0,0,0,0))</c> → <see cref="Control.Padding"/> = <see cref="Padding.Empty"/> on both
/// controls.</item>
/// <item><c>setHorizontalAlignment(JLabel.CENTER)</c> → <see cref="CheckBox.CheckAlign"/> =
/// <see cref="ContentAlignment.MiddleCenter"/>.</item>
/// <item><c>setSize(new Dimension(5,5))</c> → <see cref="Control.Size"/> = <see cref="Size"/>(5, 5).</item>
/// <item><c>putClientProperty("SortColumn", Boolean.FALSE)</c> → <see cref="ClientProperties.Put"/> on the check box: the
/// port's renderer is a plain class, and the check box is the rendering control Java put the property on (the Java renderer
/// <i>is</i> its own component).</item>
/// <item><c>addChangeListener(ChangeListener)</c> → the check box's <see cref="CheckBox.CheckedChanged"/> event
/// (<see cref="EventHandler"/>). With <c>multiSelection = false</c> there is no check box, so the member throws
/// <see cref="NullReferenceException"/> where Java threw <c>NullPointerException</c>.</item>
/// <item><c>value.toString().equals("Y")</c> → the same ordinal comparison (<see cref="string.Equals(string, string, StringComparison)"/>
/// with <see cref="StringComparison.Ordinal"/>).</item>
/// </list>
/// </remarks>
public class IDColumnRenderer : IDataGridViewCellRenderer, IDataGridViewCellRendererComponent
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = -7513837304119751313L;

    /// <summary>Client-property key telling the sorter not to sort on the ID value (Java <c>"SortColumn"</c>).</summary>
    private const string SortColumnKey = "SortColumn";

    /// <summary>Multi-Selection flag (Java <c>m_multiSelection</c>).</summary>
    private readonly bool m_multiSelection;

    /// <summary>The Single-Selection renderer (Java <c>m_button</c>); <see langword="null"/> for multi-selection.</summary>
    private readonly Button? m_button;

    /// <summary>The Multi-Selection renderer (Java <c>m_check</c>); <see langword="null"/> for single-selection.</summary>
    private readonly CheckBox? m_check;

    /// <summary>Creates the renderer (Java <c>IDColumnRenderer(boolean)</c>).</summary>
    /// <param name="multiSelection">determines layout — button for single, check for multi.</param>
    public IDColumnRenderer(bool multiSelection)
    {
        m_multiSelection = multiSelection;
        //          Multi => Check
        if (m_multiSelection)
        {
            var check = new CheckBox
            {
                Padding = Padding.Empty,
                CheckAlign = ContentAlignment.MiddleCenter,
            };
            //  Set client properties to prevent sorting based on ID
            ClientProperties.Put(check, SortColumnKey, false);
            m_check = check;
            m_button = null;
        }
        else    //  Single => Button
        {
            m_button = new Button
            {
                Padding = Padding.Empty,
                Size = new Size(5, 5),
            };
            m_check = null;
        }
    }

    /// <summary>Sets the value (for multi-selection) (Java <c>setValue</c>).</summary>
    /// <param name="value">the value: an <see cref="IDColumn"/>, a <see cref="bool"/>, or text compared with <c>"Y"</c>.</param>
    protected void SetValue(object? value)
    {
        if (!m_multiSelection)
        {
            //  Java's setValue only updates the check box; the button carries no state.
            return;
        }

        var selected = false;
        if (value is null)
        {
            //  nothing
        }
        else if (value is IDColumn idColumn)
        {
            selected = idColumn.IsSelected();
        }
        else if (value is bool flag)
        {
            selected = flag;
        }
        else
        {
            selected = string.Equals(value.ToString(), "Y", StringComparison.Ordinal);
        }

        //
        if (m_check!.Checked != selected)
        {
            m_check.Checked = selected;
        }
    }

    /// <summary>Returns the check box or the button, according to the selection mode (Java
    /// <c>getTableCellRendererComponent</c>).</summary>
    /// <param name="table">the table.</param>
    /// <param name="value">the value: an <see cref="IDColumn"/>, a <see cref="bool"/>, or text.</param>
    /// <param name="isSelected">whether the row is selected.</param>
    /// <param name="hasFocus">whether the cell has focus.</param>
    /// <param name="row">the row.</param>
    /// <param name="column">the column.</param>
    /// <returns>the rendering control: the check box for multi-selection, otherwise the button.</returns>
    public Control GetTableCellRendererComponent(DataGridView table, object? value, bool isSelected, bool hasFocus,
        int row, int column)
    {
        _ = table;
        _ = isSelected;
        _ = hasFocus;
        _ = row;
        _ = column;

        SetValue(value);
        return m_multiSelection ? m_check! : m_button!;
    }

    /// <summary>Registers a listener for check-state changes (Java <c>addChangeListener</c>).</summary>
    /// <param name="listener">the handler.</param>
    public void AddChangeListener(EventHandler listener) => m_check!.CheckedChanged += listener;
}
