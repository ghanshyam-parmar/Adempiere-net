using System.Globalization;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.MiniGrid;

/// <summary>
/// Mini-table cell editor for the value classes the grid shows — <c>Timestamp</c>, <c>BigDecimal</c>, <c>Double</c>,
/// <c>Integer</c>, <c>String</c> — selected by display type. Port of <c>org.compiere.minigrid.MiniCellEditor</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>AbstractCellEditor</c>, implements <c>TableCellEditor</c> and holds a <c>VEditor</c> that it builds
/// from the display type (first constructor) or from the column class (second constructor): <c>VDate</c> for dates,
/// <c>VNumber</c> for amounts/numbers/integers, <c>VString</c> otherwise. The port keeps both constructors, the display-type
/// and class dispatch, the value transfer and the border/font handling.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JTable</c> → <see cref="DataGridView"/>; the returned <c>Component</c> → <see cref="Control"/>.</item>
/// <item><b><c>VDate</c>, <c>VNumber</c> and <c>VString</c> are not ported yet</b> (<c>Compiere.Grid.Ed</c> currently has
/// <c>VEditor</c>, <c>VComboBox</c>, <c>VLine</c>, <c>VManagedEditor</c>, <c>VOvrCaret</c>, <c>VRowIDEditor</c> and
/// <c>VRowIDRenderer</c> only), and the port's <c>VEditor</c> is an interface that no control implements yet, so the editor
/// cannot be typed as <c>VEditor</c> or instantiated from those classes. The substitution follows the mapping the port
/// already uses for date fields (<c>VPanel</c>): a <see cref="DateTimePicker"/> for
/// <c>DisplayType.Date</c>/<c>DisplayType.DateTime</c> and the ported <see cref="CTextField"/> for amounts, numbers, integers
/// and strings, with the value conversion <c>VNumber.getValue</c>/<c>VString.getValue</c> performed here
/// (<see cref="GetEditorValue"/>): <see langword="null"/> for an empty numeric field, <see cref="int"/> for
/// <c>DisplayType.Integer</c>, <see cref="decimal"/> for <c>Amount</c>/<c>Number</c>, the text for a string (empty string
/// included, as <c>VString.getValue</c> returns it) and a <see cref="DateTime"/> for a date. When
/// <c>VDate</c>/<c>VNumber</c>/<c>VString</c> are ported, only <see cref="CreateEditor"/> and the two value helpers need to
/// return them.</item>
/// <item><c>m_editor.setValue(Object)</c> → <see cref="SetEditorValue"/> (the <see cref="DateTimePicker"/> is unchecked for
/// <see langword="null"/>, which is the WinForms way to show "no date"; a <see cref="CTextField"/> receives the text).</item>
/// <item><c>m_editor.setBorder(Border)</c> → <see cref="SetBorder"/>: <see cref="CTextField.SetBorder"/> for the text field,
/// otherwise the port's <see cref="BorderSupport"/> (padding from the border insets plus a paint handler), which is how the
/// ported controls implement Swing's single border field.</item>
/// <item><c>m_editor.setFont(table.getFont())</c> → <see cref="Control.Font"/> (WinForms exposes the font as a property; the
/// ported editors do the same).</item>
/// <item><c>table.getFont()</c> → <see cref="Control.Font"/> of the grid.</item>
/// <item><c>AbstractCellEditor</c>'s listener plumbing is kept as <see cref="AddCellEditorListener"/> /
/// <see cref="RemoveCellEditorListener"/> (as in the ported <c>TableCellNone</c>), and it is <i>not</i> a no-op: it is raised
/// from <see cref="StopCellEditing"/> and <see cref="CancelCellEditing"/>, as Java's <c>fireEditingStopped</c>/
/// <c>fireEditingCanceled</c> did. The Java <c>editingStopped(boolean)</c> flag has no <see cref="EventArgs"/>
/// counterpart.</item>
/// <item><c>isCellEditable(EventObject)</c>/<c>shouldSelectCell(EventObject)</c> lose their <c>EventObject</c> parameter —
/// the port's contract (<see cref="IDataGridViewCellEditor"/>) has no event for the decision — and keep
/// <c>AbstractCellEditor</c>'s constant <see langword="true"/>.</item>
/// <item>Java's number/date formatting (<c>VNumber.m_format</c>, <c>VDate</c>'s date format) is not reproduced: the
/// substituted controls show <see cref="object.ToString"/> text and the date picker uses
/// <c>yyyy-MM-dd</c>/<c>yyyy-MM-dd HH:mm:ss</c> custom formats.</item>
/// <item><c>DisplayType.String</c> → <see cref="DisplayType.StringType"/> in the port (the constant cannot be named
/// <c>String</c>).</item>
/// </list>
/// </remarks>
public class MiniCellEditor : IDataGridViewCellEditor
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 4431508736596874253L;

    /// <summary>Date format of the date picker for <see cref="DisplayType.Date"/>.</summary>
    private const string DateFormat = "yyyy-MM-dd";

    /// <summary>Date format of the date picker for <see cref="DisplayType.DateTime"/>.</summary>
    private const string DateTimeFormat = "yyyy-MM-dd HH:mm:ss";

    /// <summary>The editing control (Java <c>VEditor m_editor</c>).</summary>
    private readonly Control m_editor;

    /// <summary>
    /// The display type the editor was created for. Java's <c>VNumber</c>/<c>VDate</c> carried their display type
    /// themselves (it decides the value type and the date format); the substituted controls do not, so it is kept here.
    /// </summary>
    private readonly int m_displayType;

    /// <summary>The border set through <see cref="SetBorder"/> (Java <c>JComponent.border</c> of the editor).</summary>
    private Border? m_border;

    /// <summary>The ported cell-editor listeners (Java <c>AbstractCellEditor</c>'s listener list).</summary>
    private EventHandler? m_cellEditorListeners;

    /// <summary>
    /// Default constructor: creates the editor for a display type (Java <c>MiniCellEditor(Class, int)</c>).
    /// </summary>
    /// <param name="c">the value class; kept for signature parity — the display type selects the editor, as in Java.</param>
    /// <param name="displayType">the display type.</param>
    public MiniCellEditor(Type? c, int displayType)
    {
        _ = c;

        m_displayType = displayType;
        m_editor = CreateEditor(displayType);
        if (m_editor is not CTextField)
        {
            BorderSupport.Attach(m_editor, () => m_border);
        }
    }

    /// <summary>
    /// Default constructor: creates the editor from the column class (Java <c>MiniCellEditor(Class)</c>). The class is
    /// mapped to the display type Java's <c>VDate</c>/<c>VNumber</c>/<c>VString</c> constructors implied:
    /// <c>Timestamp</c> → <c>Date</c>, <c>BigDecimal</c> → <c>Amount</c>, <c>Double</c> → <c>Number</c>,
    /// <c>Integer</c> → <c>Integer</c>, everything else → <c>String</c>.
    /// </summary>
    /// <param name="c">the value class.</param>
    public MiniCellEditor(Type? c)
        : this(c, GetDisplayType(c))
    {
    }

    /// <summary>Sets the value and returns the editor control (Java <c>getTableCellEditorComponent</c>).</summary>
    /// <param name="table">the table.</param>
    /// <param name="value">the value.</param>
    /// <param name="isSelected">whether the row is selected.</param>
    /// <param name="row">the row.</param>
    /// <param name="column">the column.</param>
    /// <returns>the editing control.</returns>
    public Control GetTableCellEditorComponent(DataGridView table, object? value, bool isSelected, int row, int column)
    {
        _ = isSelected;
        _ = row;
        _ = column;

        //  Set Value
        SetEditorValue(value);

        //  Set UI
        SetBorder(null);
        //  Java: m_editor.setBorder(UIManager.getBorder("Table.focusCellHighlightBorder")) is commented out there.
        m_editor.Font = table.Font;
        return m_editor;
    }

    /// <summary>Returns the value contained in the editor (Java <c>getCellEditorValue</c>).</summary>
    /// <returns>the value, or <see langword="null"/> when the editor is empty.</returns>
    public object? GetCellEditorValue() => GetEditorValue();

    /// <summary>Sets the border of the editor control (Java <c>setBorder</c>).</summary>
    /// <param name="border">the border, or <see langword="null"/> to remove it.</param>
    public void SetBorder(Border? border)
    {
        m_border = border;
        if (m_editor is CTextField field)
        {
            field.SetBorder(border);
            return;
        }

        BorderSupport.Apply(m_editor, border);
    }

    /// <summary>Whether the cell can be edited (Java <c>AbstractCellEditor.isCellEditable</c>): always.</summary>
    /// <returns><see langword="true"/>.</returns>
    public bool IsCellEditable() => true;

    /// <summary>Whether the cell should be selected (Java <c>AbstractCellEditor.shouldSelectCell</c>): always.</summary>
    /// <returns><see langword="true"/>.</returns>
    public bool ShouldSelectCell() => true;

    /// <summary>Stops editing and notifies the listeners (Java <c>AbstractCellEditor.stopCellEditing</c>).</summary>
    /// <returns><see langword="true"/>.</returns>
    public bool StopCellEditing()
    {
        m_cellEditorListeners?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>Cancels editing and notifies the listeners (Java <c>AbstractCellEditor.cancelCellEditing</c>).</summary>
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

    /// <summary>
    /// Maps the column class to the display type the Java constructor dispatch used (Java <c>MiniCellEditor(Class)</c>):
    /// <c>Timestamp.class</c> → <c>VDate()</c> (date), <c>BigDecimal.class</c> → <c>VNumber(Amount)</c>,
    /// <c>Double.class</c> → <c>VNumber(Number)</c>, <c>Integer.class</c> → <c>VNumber(Integer)</c>, else <c>VString</c>.
    /// </summary>
    /// <param name="c">the value class.</param>
    /// <returns>the display type.</returns>
    private static int GetDisplayType(Type? c)
    {
        if (c == typeof(DateTime))          //  Java java.sql.Timestamp.class
        {
            return DisplayType.Date;
        }

        if (c == typeof(decimal))           //  Java java.math.BigDecimal.class
        {
            return DisplayType.Amount;
        }

        if (c == typeof(double))
        {
            return DisplayType.Number;
        }

        if (c == typeof(int))
        {
            return DisplayType.Integer;
        }

        return DisplayType.StringType;      //  Java DisplayType.String / VString
    }

    /// <summary>
    /// Creates the control for a display type (Java's <c>VDate</c>/<c>VNumber</c>/<c>VString</c> branches of both
    /// constructors).
    /// </summary>
    /// <param name="displayType">the display type.</param>
    /// <returns>the editing control.</returns>
    private static Control CreateEditor(int displayType)
    {
        if (displayType == DisplayType.Date)
        {
            return CreateDateEditor(false);
        }

        if (displayType == DisplayType.DateTime)
        {
            return CreateDateEditor(true);
        }

        if (displayType == DisplayType.Amount
            || displayType == DisplayType.Number
            || displayType == DisplayType.Integer)
        {
            //  Java VNumber("Amount"|"Number"|"Integer", false, false, true, displayType, …): right-aligned text.
            return new CTextField { TextAlign = HorizontalAlignment.Right };
        }

        //  Java VString() — and the default branch of the display-type constructor.
        return new CTextField();
    }

    /// <summary>Creates the date picker (Java <c>VDate()</c>/<c>VDate(DisplayType.DateTime)</c>).</summary>
    /// <param name="dateTime">whether time is edited as well.</param>
    /// <returns>the date picker.</returns>
    private static DateTimePicker CreateDateEditor(bool dateTime) => new()
    {
        Format = DateTimePickerFormat.Custom,
        CustomFormat = dateTime ? DateTimeFormat : DateFormat,
        //  Java's VDate shows an empty field for a null value; a WinForms date picker shows "no value" when unchecked.
        ShowCheckBox = true,
        Checked = false,
    };

    /// <summary>Copies a value into the editor control (Java <c>m_editor.setValue</c>).</summary>
    /// <param name="value">the value, or <see langword="null"/>.</param>
    private void SetEditorValue(object? value)
    {
        if (m_editor is DateTimePicker date)
        {
            if (value is null)
            {
                date.Checked = false;
                return;
            }

            date.Value = ToDateTime(value);
            date.Checked = true;
            return;
        }

        if (m_editor is CTextField field)
        {
            //  Java VNumber.setValue formats the value, VString.setValue uses the text — the format is not ported.
            field.Text = value?.ToString() ?? string.Empty;
        }
    }

    /// <summary>
    /// Reads the value out of the editor control (Java <c>VNumber.getValue</c>/<c>VString.getValue</c>/<c>VDate.getValue</c>).
    /// </summary>
    /// <returns>the value, or <see langword="null"/> when the editor is empty.</returns>
    private object? GetEditorValue()
    {
        if (m_editor is DateTimePicker date)
        {
            //  Java VDate.getValue returns java.sql.Timestamp for both date display types.
            if (!date.Checked)
            {
                return null;
            }

            return date.Value;
        }

        if (m_editor is CTextField field)
        {
            var text = field.Text;
            if (m_displayType == DisplayType.Integer)
            {
                //  Java VNumber.getValue returns null for empty text, Integer otherwise, 0 when the text cannot be parsed.
                if (text.Length == 0)
                {
                    return null;
                }

                return int.TryParse(text, NumberStyles.Integer, CultureInfo.CurrentCulture, out var integer)
                    ? integer
                    : 0;
            }

            if (m_displayType == DisplayType.Amount || m_displayType == DisplayType.Number)
            {
                //  Java VNumber.getValue returns null for empty text, BigDecimal otherwise, Env.ZERO when the text cannot be
                //  parsed.
                if (text.Length == 0)
                {
                    return null;
                }

                return decimal.TryParse(text, NumberStyles.Number, CultureInfo.CurrentCulture, out var number)
                    ? number
                    : decimal.Zero;
            }

            //  Java VString.getValue returns the text — the empty string included.
            return text;
        }

        return null;
    }

    /// <summary>Converts an editor value to a <see cref="DateTime"/> (the port's <c>java.sql.Timestamp</c>).</summary>
    /// <param name="value">the value.</param>
    /// <returns>the date and time.</returns>
    private static DateTime ToDateTime(object value)
    {
        if (value is DateTime timestamp)
        {
            return timestamp;
        }

        if (value is DateTimeOffset offset)
        {
            return offset.DateTime;
        }

        if (value is string text
            && DateTime.TryParse(text, CultureInfo.CurrentCulture, DateTimeStyles.None, out var parsed))
        {
            return parsed;
        }

        return Convert.ToDateTime(value, CultureInfo.CurrentCulture);
    }
}
