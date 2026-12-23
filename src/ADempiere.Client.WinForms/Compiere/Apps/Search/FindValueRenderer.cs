using System.Globalization;
using Adempiere.Plaf;
using Compiere.Model;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps.Search;

/// <summary>
/// Renderer for the Find window's Value column: shows the value the way it is used in the query, i.e. numbers and dates
/// formatted, lookups translated and a check box for yes/no columns. Port of
/// <c>org.compiere.apps.search.FindValueRenderer</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>DefaultTableCellRenderer</c> (so it <i>is</i> its own <c>JLabel</c> rendering component) and
/// overrides <c>getTableCellRendererComponent</c> and <c>setValue</c>. The port is a plain renderer that implements the
/// port's renderer contract (<see cref="IDataGridViewCellRenderer"/>) and returns a cached <see cref="CLabel"/> (or a
/// <see cref="CheckBox"/> for a yes/no column) from <see cref="GetTableCellRendererComponent"/> — the same shape the ported
/// <c>IDColumnRenderer</c>/<c>CheckRenderer</c> use.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JTable</c> → <see cref="DataGridView"/>; the returned <c>Component</c> → <see cref="Control"/>.</item>
/// <item><c>DefaultTableCellRenderer</c>/<c>JLabel</c> → a cached <see cref="CLabel"/> (the ported
/// <c>VCellRenderer</c> precedent); <c>JCheckBox</c> → a cached <see cref="CheckBox"/> with
/// <see cref="Control.Padding"/> empty and <see cref="CheckBox.CheckAlign"/> centered.</item>
/// <item><c>setHorizontalAlignment(JLabel.LEFT/RIGHT)</c> → <see cref="Label.TextAlign"/> with
/// <see cref="ContentAlignment.MiddleLeft"/>/<see cref="ContentAlignment.MiddleRight"/>.</item>
/// <item><c>table.getModel().getValueAt(row, Find.INDEX_COLUMNNAME/INDEX_OPERATOR)</c> → the
/// <see cref="DataGridViewRow"/>'s cells at the ported <see cref="Find"/> indexes; the column name is taken from the
/// <see cref="ValueNamePair"/> value when the cell holds one, else from its text (Java did both).</item>
/// <item><c>MQuery.OPERATORS[MQuery.BETWEEN_INDEX]</c> comparison → <see cref="ValueNamePair.Equals(object?)"/> on the
/// ported operator pair.</item>
/// <item><c>AdempierePLAF.getFieldBackground_Normal/Inactive</c> → <see cref="AdempierePLAF.GetFieldBackground_Normal"/>/
/// <see cref="AdempierePLAF.GetFieldBackground_Inactive"/>.</item>
/// <item><c>DisplayType.getNumberFormat(displayType).format(value)</c> → <see cref="DisplayType.GetNumberFormat(int)"/>
/// (a <see cref="DecimalFormat"/>) with the value converted to <see cref="decimal"/>;
/// <c>DisplayType.getDateFormat(...)</c> → <see cref="DisplayType.GetDateFormat(int)"/> and
/// <c>getDateFormat_JDBC()</c> → <see cref="DisplayType.GetDateFormat_Jdbc"/>. <c>java.sql.Date</c> →
/// <see cref="DateTime"/>.</item>
/// <item><c>lookup.getDisplay(value)</c> → <see cref="Lookup.GetDisplay"/> of the field's ported lookup;
/// <c>DisplayType.RowID</c> yields an empty text, as in Java.</item>
/// <item><c>protected void setValue(Object)</c> → <see cref="SetValue(object?)"/>, which keeps Java's signature and applies
/// the text/alignment to the cached label (the port's renderer has no inherited label to call <c>super.setValue</c> on).</item>
/// <item><c>GridField</c> is nullable in the port's <c>Find.GetTargetMField</c>; Java would have thrown a
/// <c>NullPointerException</c> for an unknown column, so the port logs the severe message and treats the display type as 0
/// (the same message Java logged when the field was missing).</item>
/// </list>
/// <para><b>Port gaps:</b> the renderer's "selected" background/foreground are not applied: the ported grid owns the
/// selection colours (its own remarks record that the cell style comes from <see cref="DataGridViewCellStyle"/>), so only the
/// normal/inactive field background is set here, which is the renderer's own contribution.</para>
/// </remarks>
public sealed class FindValueRenderer : IDataGridViewCellRenderer
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 5290173817551899865L;

    /// <summary>The Find window (Java <c>m_find</c>).</summary>
    private readonly Find m_find;

    /// <summary>Whether this is the "to" value column (Java <c>m_valueToColumn</c>).</summary>
    private readonly bool m_valueToColumn;

    /// <summary>Whether BETWEEN is selected (Java <c>m_between</c>).</summary>
    private bool m_between;

    /// <summary>The current column name (Java <c>m_columnName</c>).</summary>
    private volatile string? m_columnName;

    /// <summary>The check box renderer (Java <c>m_check</c>), created lazily.</summary>
    private CheckBox? m_check;

    /// <summary>The label renderer (the port's substitute for the renderer being its own <c>JLabel</c>).</summary>
    private readonly CLabel m_label = new();

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(FindValueRenderer));

    /// <summary>
    /// Creates the renderer (Java <c>FindValueRenderer(Find, boolean)</c>).
    /// </summary>
    /// <param name="find">the Find window.</param>
    /// <param name="valueTo">whether it is the "to" value column.</param>
    public FindValueRenderer(Find find, bool valueTo)
    {
        m_find = find;
        m_valueToColumn = valueTo;
        m_label.TextAlign = ContentAlignment.MiddleLeft;
    }   //  FindValueRenderer

    /// <summary>Gets the check box (Java <c>getCheck</c>).</summary>
    /// <returns>the check box.</returns>
    private CheckBox GetCheck()
    {
        if (m_check is null)
        {
            m_check = new CheckBox
            {
                Padding = Padding.Empty,
                CheckAlign = ContentAlignment.MiddleCenter,
                Text = string.Empty,
            };
        }

        return m_check;
    }   //  getCheck

    /*************************************************************************
     *  Get TableCell RendererComponent
     *  @param table table
     *  @param value value
     *  @param isSelected selected
     *  @param hasFocus focus
     *  @param row row
     *  @param col col
     *  @return renderer component (Label or CheckBox)
     *************************************************************************/

    /// <summary>
    /// Returns the rendering control for a cell (Java <c>getTableCellRendererComponent</c>).
    /// </summary>
    /// <param name="table">the table.</param>
    /// <param name="value">the value.</param>
    /// <param name="isSelected">whether the row is selected.</param>
    /// <param name="hasFocus">whether the cell has focus.</param>
    /// <param name="row">the row.</param>
    /// <param name="col">the column.</param>
    /// <returns>the label, or the check box for a yes/no column.</returns>
    public Control GetTableCellRendererComponent(DataGridView table, object? value, bool isSelected, bool hasFocus,
        int row, int col)
    {
        _ = isSelected;
        _ = hasFocus;
        _ = col;
        //  Column
        m_columnName = null;
        var column = table.Rows[row].Cells[Find.INDEX_COLUMNNAME].Value;
        if (column is not null)
        {
            m_columnName = column is ValueNamePair pair ? pair.Value : column.ToString();
        }

        //  Between - enables valueToColumn
        m_between = false;
        var betweenValue = table.Rows[row].Cells[Find.INDEX_OPERATOR].Value;
        if (m_valueToColumn && betweenValue is not null
            && MQuery.OPERATORS[MQuery.BETWEEN_INDEX].Equals(betweenValue))
        {
            m_between = true;
        }

        var enabled = !m_valueToColumn || (m_valueToColumn && m_between);

        //  set Background
        m_label.BackColor = enabled
            ? AdempierePLAF.GetFieldBackground_Normal()
            : AdempierePLAF.GetFieldBackground_Inactive();

        SetValue(value);
        if (value is null || (m_valueToColumn && !m_between))
        {
            return m_label;
        }

        //
        var field = GetMField();
        if (field is not null && field.GetDisplayType() == DisplayType.YesNo)
        {
            var checkBox = GetCheck();
            checkBox.Checked = value is bool flag
                ? flag
                : value.ToString()?.IndexOf('Y') != -1;
            return checkBox;
        }

        return m_label;
    }   //  getTableCellRendererComponent

    /**************************************************************************
     *  Format Display Value
     *  @param value value
     *************************************************************************/

    /// <summary>
    /// Formats the display value (Java <c>setValue</c>).
    /// </summary>
    /// <param name="value">the value.</param>
    private void SetValue(object? value)
    {
        var enabled = !m_valueToColumn || (m_valueToColumn && m_between);
        if (value is null || !enabled)
        {
            m_label.Text = string.Empty;
            return;
        }

        string? retValue = null;

        //  Strip ' '
        if (value is not null)
        {
            var str = value.ToString() ?? string.Empty;
            if (str.StartsWith('\'') && str.EndsWith('\''))
            {
                str = str[1..^1];
                value = str;
            }
        }

        var displayType = 0;
        var field = GetMField();
        if (field is not null)
        {
            displayType = field.GetDisplayType();
        }
        else
        {
            s_log.Log(LogLevel.Severe,
                "FindValueRenderer.setValue (" + value + ") ColumnName=" + m_columnName + " No Target Column", null);
        }

        m_label.TextAlign = ContentAlignment.MiddleLeft;
        //  Number
        if (DisplayType.IsNumeric(displayType))
        {
            m_label.TextAlign = ContentAlignment.MiddleRight;
            retValue = DisplayType.GetNumberFormat(displayType).Format(ToDecimal(value));
        }
        //  Date
        else if (DisplayType.IsDate(displayType))
        {
            if (value is DateTime date)
            {
                retValue = DisplayType.GetDateFormat(displayType).Format(date);
                m_label.TextAlign = ContentAlignment.MiddleRight;
            }
            else if (value is string text)    //  JDBC format
            {
                try
                {
                    var parsed = DisplayType.GetDateFormat_Jdbc().Parse(text);
                    retValue = DisplayType.GetDateFormat(displayType).Format(parsed);
                    m_label.TextAlign = ContentAlignment.MiddleRight;
                }
                catch (Exception)
                {
                    //  Java swallows the parse failure and shows the raw value.
                    retValue = value?.ToString() ?? string.Empty;
                }
            }
            else
            {
                retValue = value?.ToString() ?? string.Empty;
            }
        }
        //  Row ID
        else if (displayType == DisplayType.RowID)
        {
            retValue = string.Empty;
        }
        //  Lookup
        else if (DisplayType.IsLookup(displayType) && field is not null)
        {
            var lookup = field.GetLookup();
            if (lookup is not null)
            {
                retValue = lookup.GetDisplay(value);
            }
        }
        //  other
        else
        {
            m_label.Text = value?.ToString() ?? string.Empty;
            return;
        }

        m_label.Text = retValue ?? string.Empty;
    }   //  setValue

    /// <summary>
    /// Converts an editor value to a <see cref="decimal"/> for the number format (Java passed the object straight to
    /// <c>NumberFormat.format</c>).
    /// </summary>
    /// <param name="value">the value.</param>
    /// <returns>the number.</returns>
    private static decimal ToDecimal(object? value)
    {
        return value switch
        {
            decimal number => number,
            int integer => integer,
            double real => (decimal)real,
            _ => Convert.ToDecimal(value, CultureInfo.InvariantCulture),
        };
    }

    /// <summary>
    /// Gets the target field (Java <c>getMField</c>).
    /// </summary>
    /// <returns>the field, or <see langword="null"/> when the column has none.</returns>
    private GridField? GetMField() => m_find.GetTargetMField(m_columnName);
}   //  FindValueRenderer
