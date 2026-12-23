using Adempiere.Plaf;
using Compiere.Apps;
using Compiere.Swing;

namespace Compiere.MiniGrid;

/// <summary>
/// Cell renderer that shows a centred, opaque Adempiere button — the grid's per-row action button. Port of
/// <c>org.compiere.minigrid.ButtonRenderer</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>DefaultTableCellRenderer</c>, builds a <see cref="CButton"/> from
/// <c>new AppsAction("Delete", null, false)</c> and returns that button from <c>getTableCellRendererComponent</c>. The port
/// keeps the button, the background logic and the value/listener accessors; only the return type's counterpart changes.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>javax.swing.JTable</c> → <see cref="DataGridView"/>; the returned <c>java.awt.Component</c> →
/// <see cref="Control"/>.</item>
/// <item>The Java <c>(CButton)act.getButton()</c> cast becomes an <c>as</c> test with a fresh <see cref="CButton"/>
/// fallback, because <see cref="AppsAction.GetButton"/> returns <see cref="Control"/> in the port (a non-toggle action
/// still creates a <see cref="CButton"/>).</item>
/// <item><c>setMargin(new Insets(0,0,0,0))</c> → <see cref="Control.Padding"/> = <see cref="Padding.Empty"/>: WinForms has
/// no separate text margin; the padding is the space between border and content, which is what <c>Insets</c> was.</item>
/// <item><c>setHorizontalAlignment(JLabel.CENTER)</c> → <see cref="ButtonBase.TextAlign"/> =
/// <see cref="ContentAlignment.MiddleCenter"/>, the same mapping the ported <c>CLabel</c> uses for
/// <c>JLabel.CENTER</c>.</item>
/// <item><c>setOpaque(true)</c> has no WinForms counterpart: a control paints its background opaquely unless
/// <see cref="Control.BackColor"/> is transparent, so there is nothing to set. Documented rather than dropped silently —
/// <see cref="CButton"/> does not default to a transparent background (unlike <c>CCheckBox</c>).</item>
/// <item><c>table.getSelectionBackground()</c> → the grid's own <see cref="DataGridView.DefaultCellStyle"/> selection colour
/// when one is set, otherwise the ported look-and-feel value under the same key
/// (<c>"Table.selectionBackground"</c>), otherwise <see cref="SystemColors.Highlight"/>.</item>
/// <item><c>addActionListener(ActionListener)</c> → the button's <see cref="Control.Click"/> event; the port models a Java
/// listener as an <see cref="EventHandler"/>, exactly as the ported <c>VEditor</c> contract does for
/// <c>addActionListener</c>.</item>
/// <item><c>setValue(Object)</c> writes the button text, as in Java (<see cref="CButton.Text"/>).</item>
/// </list>
/// </remarks>
public sealed class ButtonRenderer : IDataGridViewCellRenderer, IDataGridViewCellRendererComponent
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = -7687503957742100068L;

    /// <summary>Look-and-feel key of the table selection background (Java <c>table.getSelectionBackground()</c>).</summary>
    private const string SelectionBackgroundKey = "Table.selectionBackground";

    /// <summary>The button shown in the cell (Java <c>m_check</c>).</summary>
    private readonly CButton m_check;

    /// <summary>
    /// Creates the renderer and its "Delete" action button (Java <c>ButtonRenderer()</c>).
    /// </summary>
    public ButtonRenderer()
    {
        var action = new AppsAction("Delete", null, false);
        m_check = action.GetButton() as CButton ?? new CButton();
        m_check.Padding = Padding.Empty;
        m_check.TextAlign = ContentAlignment.MiddleCenter;
    }

    /// <summary>Returns the centred button that renders the cell (Java <c>getTableCellRendererComponent</c>).</summary>
    /// <param name="table">the table.</param>
    /// <param name="value">the value; not drawn by the button, as in Java.</param>
    /// <param name="isSelected">whether the row is selected.</param>
    /// <param name="hasFocus">whether the cell has focus.</param>
    /// <param name="row">the row.</param>
    /// <param name="col">the column.</param>
    /// <returns>the rendering control, always the button.</returns>
    public Control GetTableCellRendererComponent(DataGridView table, object? value, bool isSelected, bool hasFocus,
        int row, int col)
    {
        _ = value;
        _ = row;
        _ = col;

        //  Background & Foreground
        var background = AdempierePLAF.GetFieldBackground_Normal();
        //  Selected is white on blue in Windows
        if (isSelected && !hasFocus)
        {
            background = GetSelectionBackground(table);
        }

        //  Set Color
        m_check.BackColor = background;

        //  Value: Java intentionally does not call setValue here (the line is commented out in the Java source).
        return m_check;
    }

    /// <summary>Sets the button text from the value (Java <c>setValue</c>).</summary>
    /// <param name="value">the value; <see langword="null"/> clears the text.</param>
    public void SetValue(object? value)
        => m_check.Text = value is null ? string.Empty : value.ToString() ?? string.Empty;

    /// <summary>Registers a click listener for the button (Java <c>addActionListener</c>).</summary>
    /// <param name="listener">the handler.</param>
    public void AddActionListener(EventHandler listener) => m_check.Click += listener;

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
