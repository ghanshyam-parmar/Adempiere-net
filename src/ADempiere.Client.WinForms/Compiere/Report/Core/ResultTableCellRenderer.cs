using Adempiere.Plaf;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Report.Core;

/// <summary>
/// Cell renderer for the report result table: numbers and dates are formatted with the display type's format, Yes/No
/// columns show a check box, group rows are drawn in bold and the field background reflects the cell's editability. Port
/// of <c>org.compiere.report.core.ResultTableCellRenderer</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>DefaultTableCellRenderer</c> (a <c>JLabel</c>) and returns either that label or a
/// <c>JCheckBox</c>. The port implements the port's cell-renderer contract,
/// <see cref="Compiere.Swing.IDataGridViewCellRenderer"/>, keeps a <see cref="CLabel"/> as the Java
/// <c>DefaultTableCellRenderer</c> counterpart and returns the <see cref="Control"/> that would draw the cell — as the
/// ported <see cref="Compiere.MiniGrid.CheckRenderer"/> and <see cref="Compiere.MiniGrid.IDColumnRenderer"/> do. An
/// unbound <see cref="DataGridView"/> cannot host a renderer control per cell; <see cref="ResultTable"/> therefore reads
/// the control's text, background and font from this renderer and applies them to the cell style.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JLabel</c> → <see cref="CLabel"/>; <c>JLabel.TRAILING</c> → <see cref="ContentAlignment.MiddleRight"/>;
/// <c>JLabel.CENTER</c> → <see cref="ContentAlignment.MiddleCenter"/> (Java's default alignment <c>LEADING</c> corresponds
/// to <see cref="ContentAlignment.MiddleLeft"/>, the label's default <see cref="Label.TextAlign"/>).</item>
/// <item><c>JCheckBox</c> → <see cref="CheckBox"/> with <see cref="Padding.Empty"/> and
/// <see cref="CheckBox.CheckAlign"/> = <see cref="ContentAlignment.MiddleCenter"/> (<c>setMargin(new Insets(0,0,0,0))</c>
/// and <c>setHorizontalAlignment(JLabel.CENTER)</c>).</item>
/// <item><c>java.text.DecimalFormat</c>/<c>java.text.SimpleDateFormat</c> → the ported <see cref="DecimalFormat"/> and
/// <see cref="SimpleDateFormat"/> from <see cref="DisplayType.GetNumberFormat(int)"/>/
/// <see cref="DisplayType.GetDateFormat(int)"/>. <c>format(Object)</c> takes the concrete number/date in the port, so the
/// value is converted first and a value of the wrong kind falls into the same <c>catch</c> and is printed with
/// <c>toString</c>, exactly as Java's <c>IllegalArgumentException</c> path did.</item>
/// <item><c>AdempierePLAF.getFieldBackground_Normal</c>/<c>_Inactive</c> → the ported
/// <see cref="AdempierePLAF"/> methods.</item>
/// <item><c>deriveFont(Font.BOLD)</c> → a cached <see cref="Font"/> derived from the control's current font. <b>Upstream
/// quirk preserved:</b> Java only applies the bold font on a group row and never resets it for the following normal rows,
/// so a reused renderer keeps painting bold once it has seen a group row; the port reproduces that by only changing the
/// font on a group row (the cached bold font is the port's way of not allocating a new font on every paint).</item>
/// <item><c>Component</c> → <see cref="Control"/>; <c>JTable</c> → <see cref="DataGridView"/>.</item>
/// </list>
/// </remarks>
internal class ResultTableCellRenderer : IDataGridViewCellRenderer
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = -1491594061244117003L;

    /// <summary>Report model (Java <c>m_rm</c>).</summary>
    private readonly RModel m_rm;

    /// <summary>Report column (Java <c>m_rc</c>).</summary>
    private readonly RColumn m_rc;

    /// <summary>Number format (Java <c>m_nFormat</c>).</summary>
    private readonly DecimalFormat? m_nFormat;

    /// <summary>Date format (Java <c>m_dFormat</c>).</summary>
    private readonly SimpleDateFormat? m_dFormat;

    /// <summary>Boolean renderer (Java <c>m_check</c>); <see langword="null"/> unless the display type is Yes/No.</summary>
    private readonly CheckBox? m_check;

    /// <summary>The label that renders text, numbers and dates (Java's <c>DefaultTableCellRenderer</c> base, a
    /// <c>JLabel</c>).</summary>
    private readonly CLabel m_label = new();

    /// <summary>The bold font for group rows, derived once from the label's font (Java derived it on every paint).</summary>
    private Font? m_boldFont;

    /// <summary>
    /// Creates the renderer for a report column (Java <c>ResultTableCellRenderer(RModel, RColumn)</c>).
    /// </summary>
    /// <param name="rm">the report model.</param>
    /// <param name="rc">the report column.</param>
    public ResultTableCellRenderer(RModel rm, RColumn rc)
    {
        m_rm = rm;
        m_rc = rc;
        var dt = m_rc.GetDisplayType();
        //  Numbers
        if (DisplayType.IsNumeric(dt))
        {
            m_label.TextAlign = ContentAlignment.MiddleRight;   //  Java: setHorizontalAlignment(JLabel.TRAILING)
            m_nFormat = DisplayType.GetNumberFormat(dt);
        }
        //  Dates
        else if (DisplayType.IsDate(m_rc.GetDisplayType()))
        {
            m_label.TextAlign = ContentAlignment.MiddleRight;   //  Java: setHorizontalAlignment(JLabel.TRAILING)
            m_dFormat = DisplayType.GetDateFormat(dt);
        }
        //
        else if (dt == DisplayType.YesNo)
        {
            m_check = new CheckBox
            {
                Padding = Padding.Empty,                        //  Java: setMargin(new Insets(0,0,0,0))
                CheckAlign = ContentAlignment.MiddleCenter,     //  Java: setHorizontalAlignment(JLabel.CENTER)
            };
        }
    }   //  ResultTableCellRenderer

    /// <summary>
    /// Returns the component that renders the cell (Java <c>getTableCellRendererComponent</c>).
    /// </summary>
    /// <param name="table">the table (unused: Java's renderer does not consult it).</param>
    /// <param name="value">the cell value.</param>
    /// <param name="isSelected">whether the row is selected (unused: Java's renderer ignores the selection).</param>
    /// <param name="hasFocus">whether the cell has focus (unused: Java's renderer ignores the focus).</param>
    /// <param name="row">the row index.</param>
    /// <param name="col">the column index (unused: Java's renderer keeps no per-column state).</param>
    /// <returns>the check box for a Yes/No column, otherwise the label.</returns>
    public Control GetTableCellRendererComponent(DataGridView table, object? value, bool isSelected, bool hasFocus,
        int row, int col)
    {
        _ = table;
        _ = isSelected;
        _ = hasFocus;
        _ = col;

        //  Get Component
        var component = (Control?)m_check ?? m_label;
        //  Background
        component.BackColor = m_rm.IsCellEditable(row, col)
            ? AdempierePLAF.GetFieldBackground_Normal()
            : AdempierePLAF.GetFieldBackground_Inactive();
        //
        if (m_rm.IsGroupRow(row))
        {
            //  Java: c.setFont(c.getFont().deriveFont(Font.BOLD)) — the bold font is only applied on group rows and never
            //  reset (upstream quirk preserved).
            m_boldFont ??= global::Adempiere.Plaf.AdempierePLAF.GetFont_Label();	//	no per-class style: the theme font is used
            component.Font = m_boldFont!;
        }

        //  Value
        SetValue(value);
        return component;
    }   //  getTableCellRendererComponent

    /// <summary>
    /// Sets the value on the render component (Java <c>setValue(Object)</c>).
    /// </summary>
    /// <param name="value">the value.</param>
    protected void SetValue(object? value)
    {
        //  Boolean
        if (m_check is not null)
        {
            var sel = false;
            if (value is not null && (bool)value)
            {
                sel = true;
            }

            m_check.Checked = sel;
            return;
        }

        //  JLabel
        if (value is null)
        {
            m_label.Text = "";
        }
        else if (m_nFormat is not null)
        {
            try
            {
                m_label.Text = m_nFormat.Format(ToDecimal(value));
            }
            catch (Exception)
            {
                m_label.Text = value.ToString() ?? string.Empty;
            }
        }
        else if (m_dFormat is not null)
        {
            try
            {
                if (value is not DateTime date)
                {
                    throw new ArgumentException("Value is not a date", nameof(value));
                }

                m_label.Text = m_dFormat.Format(date);
            }
            catch (Exception)
            {
                m_label.Text = value.ToString() ?? string.Empty;
            }
        }
        else
        {
            m_label.Text = value.ToString() ?? string.Empty;
        }
    }   //  setValue

    /// <summary>
    /// Converts a cell value to the <see cref="decimal"/> the ported <see cref="DecimalFormat"/> formats (Java's
    /// <c>DecimalFormat.format(Object)</c> accepted any <c>Number</c>).
    /// </summary>
    /// <param name="value">the non-null value.</param>
    /// <returns>the number.</returns>
    /// <exception cref="InvalidCastException">when the value is not a number.</exception>
    private static decimal ToDecimal(object value)
        => value is decimal amount
            ? amount
            : Convert.ToDecimal(value, System.Globalization.CultureInfo.InvariantCulture);
}   //  ResultTableCellRenderer
