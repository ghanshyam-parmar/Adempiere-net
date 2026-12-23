using Adempiere.Plaf;
using Compiere.MiniGrid;
using Compiere.Model;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Grid.Ed;

/// <summary>
/// Table cell renderer that formats a cell by its ADempiere display type (number, date, lookup, button, password, check
/// box) and colours it by the row's editable/selected/issue state. Port of <c>org.compiere.grid.ed.VCellRenderer</c>
/// (292 Java lines, including the <c>getters</c> of FR [2866571] and the preferred width of FR [3051618]).
/// </summary>
/// <remarks>
/// <para>Java is a <c>final</c> class extending <c>DefaultTableCellRenderer</c> — i.e. it <i>is</i> the rendering
/// <c>JLabel</c>, and for <c>YesNo</c> it returns a cached <c>JCheckBox</c> instead. The port keeps the renderer contract
/// the ported siblings use: <see cref="GetTableCellRendererComponent"/> returns the <see cref="Control"/> that renders the
/// cell (the label or the check box), which is the Java method's <c>Component</c> result, and the formatting/colouring
/// state machine is unchanged. The renderer is installed exactly where Java installed it: the ported
/// <see cref="Compiere.Grid.GridController"/> registers it on the grid's <see cref="Compiere.Swing.CTable.SetCellRenderer"/>
/// registry, and the grid's formatting pipeline calls <see cref="GetTableCellRendererComponent"/> and copies the returned
/// control's text, alignment and colours into the cell style (a <see cref="DataGridView"/> has no per-column renderer hook,
/// so the pipeline is the install point).</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>DefaultTableCellRenderer</c>/<c>JLabel</c> → a cached <see cref="CLabel"/>. <c>getTableCellRendererComponent</c>
/// returns <see cref="Control"/> (Java's <c>Component</c>), and the <c>super.getTableCellRendererComponent(...)</c> call
/// becomes "set the label's text and font", because the port renderer is not itself the component.</item>
/// <item><c>JTable</c> → <see cref="DataGridView"/>; <c>getFont</c> → <see cref="Control.Font"/>,
/// <c>isCellEditable(row, col)</c> → the effective read-only check of the grid, row, column and cell (the same helper the
/// ported <see cref="CheckRenderer"/> uses); <c>getSelectionBackground</c>/<c>getSelectionForeground</c> → the grid's
/// configured selection colours, falling back to the ported look-and-feel value and then the system colours (the
/// <see cref="CheckRenderer"/> substitution).</item>
/// <item><c>JCheckBox</c> → <see cref="CheckBox"/>; <c>setMargin(Insets)</c> → <see cref="Control.Padding"/>,
/// <c>setHorizontalAlignment(JLabel.CENTER)</c> → <see cref="CheckBox.CheckAlign"/>, <c>setOpaque(true)</c> has no
/// WinForms counterpart and is expressed by giving the box the normal field background (the ported
/// <see cref="CheckRenderer"/> records the same gap).</item>
/// <item><c>JLabel.RIGHT</c>/<c>JLabel.CENTER</c> → <see cref="ContentAlignment"/> values on the label/check box.</item>
/// <item><c>DecimalFormat.format(Object)</c> → <see cref="DecimalFormat.Format(decimal)"/> after a
/// <see cref="Convert.ToDecimal(object, IFormatProvider)"/> conversion (Java's formatter takes a <c>Number</c>;
/// <see cref="DecimalFormat"/> in the port only formats <see cref="decimal"/>).</item>
/// <item><c>SimpleDateFormat.format(Object)</c> → <see cref="SimpleDateFormat.Format(DateTime)"/>; a boxed
/// <see cref="DateTime"/> is used directly, any other value is converted with
/// <see cref="Convert.ToDateTime(object, IFormatProvider)"/> (Java took a <c>Date</c>).</item>
/// <item><c>Lookup</c> → the ported <see cref="Compiere.Model.Lookup.Lookup"/> (qualified because the simple name
/// <c>Lookup</c> binds to that namespace); <c>getDisplay(Object)</c> → <see cref="Compiere.Model.Lookup.Lookup.GetDisplay"/>,
/// <c>dispose()</c> → <see cref="Compiere.Model.Lookup.Lookup.Dispose"/>.</item>
/// <item><c>org.adempiere.apps.graph.GraphUtil.brighter(Color, double)</c> is not ported, so its three-line body is
/// implemented locally in <see cref="Brighter"/>; <c>AdempierePLAF.getFieldBackground_*</c>/<c>getTextColor_*</c> are the
/// ported <see cref="AdempierePLAF"/> members.</item>
/// <item><c>Insets</c> → <see cref="Padding"/>; <c>Dimension</c> → <see cref="Size"/>; <c>Icon</c> → <see cref="Image"/>.
/// </item>
/// <item>The Java <c>protected setValue(Object)</c> is <c>private</c> in the port: the class is <c>final</c> in Java, so no
/// subclass could ever call or override it, and a protected member of a sealed class is a compiler warning (CS0628) — the
/// same reasoning <see cref="VHeaderRenderer"/> records.</item>
/// <item><c>dispose()</c> → <see cref="IDisposable.Dispose"/> (the ported <see cref="Compiere.Model.Lookup.Lookup"/>, which
/// the renderer owns, is an <see cref="IDisposable"/> as well).</item>
/// <item>Java's <c>table instanceof org.compiere.grid.VTable</c> branch asks <c>VTable.getColorCode(row)</c>; the ported
/// <see cref="Compiere.Grid.VTable.GetColorCode"/> delegates to the tab's <c>GridTable</c>, exactly like the Java override
/// (a <see cref="MiniTable"/>'s rows report theirs through <see cref="MiniTable.GetColorCode"/>).</item>
/// <item><b>Port gap:</b> Java's <c>this.setName(columnName)</c>/<c>getPreferredSize</c>/<c>setPreferredSize</c> are
/// <c>Component</c> members of the renderer; the port keeps the column name on the label and the preferred size in
/// <see cref="SetPreferredSize"/>/<see cref="GetPreferredSize"/> (a <see cref="Control"/>'s preferred size is read-only, so
/// the stored size is also applied to the label's <see cref="Control.Size"/>).</item>
/// </list>
/// </remarks>
public sealed class VCellRenderer : IDataGridViewCellRenderer, IDataGridViewCellRendererComponent, IDisposable
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 3135422746697244864L;

    /// <summary>Look-and-feel key of the table selection background (Java <c>table.getSelectionBackground()</c>).</summary>
    private const string SelectionBackgroundKey = "Table.selectionBackground";

    /// <summary>Look-and-feel key of the table selection foreground (Java <c>table.getSelectionForeground()</c>).</summary>
    private const string SelectionForegroundKey = "Table.selectionForeground";

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(VCellRenderer));

    /// <summary>The display type (Java <c>m_displayType</c>).</summary>
    private int m_displayType;

    /// <summary>The column name (Java <c>m_columnName</c>; <see langword="null"/> for the display-type constructor).</summary>
    private string? m_columnName;

    /// <summary>The field's lookup (Java <c>m_lookup</c>).</summary>
    private Compiere.Model.Lookup.Lookup? m_lookup;

    /// <summary>Whether the column is encrypted (Java <c>m_password</c>).</summary>
    private bool m_password;

    /// <summary>The date format, for date display types (Java <c>m_dateFormat</c>).</summary>
    private SimpleDateFormat? m_dateFormat;

    /// <summary>The number format, for numeric display types (Java <c>m_numberFormat</c>).</summary>
    private DecimalFormat? m_numberFormat;

    /// <summary>The check box, for the <c>YesNo</c> display type (Java <c>m_check</c>).</summary>
    private CheckBox? m_check;

    /// <summary>The label that renders every non-check-box value (the port's counterpart of the Java renderer label).</summary>
    private readonly CLabel m_label;

    /// <summary>The preferred size, when one was set (Java <c>Component.setPreferredSize</c>).</summary>
    private Size? m_preferredSize;

    /// <summary>Creates the renderer for a grid field (Java <c>VCellRenderer(GridField)</c>).</summary>
    /// <param name="mField">the field model.</param>
    public VCellRenderer(GridField mField)
        : this(mField.GetDisplayType())
    {
        m_columnName = mField.GetColumnName();
        m_label.Name = m_columnName;
        m_lookup = mField.GetLookup();
        m_password = mField.IsEncryptedField();
        if (mField.GetPreferredWidthInListView() > 0)
        {
            var height = GetPreferredSize(Size.Empty).Height;
            SetPreferredSize(new Size(mField.GetPreferredWidthInListView(), height));
        }
    }

    /// <summary>Creates the renderer for a MiniGrid column (Java <c>VCellRenderer(int)</c>).</summary>
    /// <param name="displayType">the display type.</param>
    public VCellRenderer(int displayType)
    {
        m_displayType = displayType;
        m_label = new CLabel { AutoSize = false };

        //	Number
        if (DisplayType.IsNumeric(m_displayType))
        {
            m_numberFormat = DisplayType.GetNumberFormat(m_displayType);
            m_label.TextAlign = ContentAlignment.MiddleRight;
        }
        //	Date
        else if (DisplayType.IsDate(m_displayType))
        {
            m_dateFormat = DisplayType.GetDateFormat(m_displayType);
        }
        //	YesNo
        else if (m_displayType == DisplayType.YesNo)
        {
            m_check = new CheckBox
            {
                Padding = Padding.Empty,
                CheckAlign = ContentAlignment.MiddleCenter,
                BackColor = AdempierePLAF.GetFieldBackground_Normal(),
            };
        }
    }

    /// <summary>
    /// Returns the control that renders the cell — the check box for <c>YesNo</c>, otherwise the formatted, coloured label
    /// (Java <c>getTableCellRendererComponent</c>).
    /// </summary>
    /// <param name="table">the table.</param>
    /// <param name="value">the value.</param>
    /// <param name="isSelected">whether the row is selected.</param>
    /// <param name="hasFocus">whether the cell has focus.</param>
    /// <param name="row">the row.</param>
    /// <param name="col">the column.</param>
    /// <returns>the rendering control.</returns>
    /// <remarks>
    /// Java's <c>JTable</c> passes view indices; the port passes the same indices into the grid's rows/cells. A grid that
    /// calls the renderer with a row/column outside its bounds (for example while it is being rebuilt) is treated as
    /// non-editable instead of throwing — the null-safe counterpart of Java's always-valid indices.
    /// </remarks>
    public Control GetTableCellRendererComponent(DataGridView table, object? value, bool isSelected, bool hasFocus,
        int row, int col)
    {
        Control control;
        if (m_displayType == DisplayType.YesNo)
        {
            control = m_check ??= new CheckBox
            {
                Padding = Padding.Empty,
                CheckAlign = ContentAlignment.MiddleCenter,
            };
        }
        else
        {
            //	Java: super.getTableCellRendererComponent(...) returns the renderer label; c.setFont(table.getFont()).
            control = m_label;
            m_label.Font = table.Font;      //	Java: c.setFont(table.getFont())
        }

        //	Background & Foreground
        var bg = AdempierePLAF.GetFieldBackground_Normal();
        var fg = AdempierePLAF.GetTextColor_Normal();

        //	Inactive Background
        var ro = !IsCellEditable(table, row, col);
        if (ro)
        {
            bg = AdempierePLAF.GetFieldBackground_Inactive();
            if (isSelected && !hasFocus)
            {
                //	Java: bg.darker().
                bg = Darker(bg);
            }
        }

        //	Foreground
        var cCode = 0;

        //	Grid
        if (table is Compiere.Grid.VTable vTable)
        {
            //	Java: cCode = ((VTable)table).getColorCode(row) — the ported grid resolves it through its GridTab's
            //	GridTable (see Compiere.Grid.VTable.GetColorCode).
            cCode = vTable.GetColorCode(row);
        }
        //	MiniGrid
        else if (table is MiniTable miniTable)
        {
            cCode = miniTable.GetColorCode(row);
        }

        //	Java: cCode == 0 is black (fg unchanged), negative is the issue colour, positive the OK colour.
        if (cCode < 0)
        {
            fg = AdempierePLAF.GetTextColor_Issue();        //	Red
        }
        else if (cCode > 0)
        {
            fg = AdempierePLAF.GetTextColor_OK();           //	Blue
        }

        //	Highlighted row
        if (isSelected)
        {
            //	Windows is white on blue
            bg = GetSelectionBackground(table);
            fg = GetSelectionForeground(table);
            if (hasFocus)
            {
                bg = Brighter(bg, .9);
            }
        }

        //	Set Color
        control.BackColor = bg;
        control.ForeColor = fg;
        //
        //	Format it
        SetValue(value);
        return control;
    }

    /// <summary>
    /// Formats the display value into the label, or sets the check box (Java <c>setValue</c>).
    /// </summary>
    /// <param name="value">the value.</param>
    private void SetValue(object? value)
    {
        string? retValue = null;
        try
        {
            //	Checkbox
            if (m_displayType == DisplayType.YesNo)
            {
                if (m_check is not null)
                {
                    m_check.Checked = value is bool flag ? flag : "Y".Equals(value);
                }

                return;
            }

            if (value is null)
            {
                //	Java leaves retValue null, which the label shows as an empty text.
            }
            //	Number
            else if (DisplayType.IsNumeric(m_displayType))
            {
                retValue = FormatNumber(value);
            }
            //	Date
            else if (DisplayType.IsDate(m_displayType))
            {
                retValue = FormatDate(value);
            }
            //	Row ID
            else if (m_displayType == DisplayType.RowID)
            {
                retValue = "";
            }
            //	Lookup
            else if (m_lookup is not null && (DisplayType.IsLookup(m_displayType)
                                              || m_displayType == DisplayType.Location
                                              || m_displayType == DisplayType.Account
                                              || m_displayType == DisplayType.Locator
                                              || m_displayType == DisplayType.PAttribute))
            {
                retValue = m_lookup.GetDisplay(value);
            }
            //	Button
            else if (m_displayType == DisplayType.Button)
            {
                retValue = "Record_ID".Equals(m_columnName, StringComparison.Ordinal) ? "#" + value + "#" : null;
            }
            //	Password (fixed string)
            else if (m_password)
            {
                retValue = "**********";
            }
            //	other (String ...)
            else
            {
                m_label.Text = value.ToString() ?? string.Empty;
                return;
            }
        }
        catch (Exception e)
        {
            //	Java logs "(value) class-name"; a null value made Java throw while logging, so the port logs "null" there.
            log.Log(LogLevel.Severe, "(" + value + ") " + (value?.GetType().Name ?? "null"), e);
            retValue = value?.ToString();
        }

        m_label.Text = retValue ?? string.Empty;
    }

    /// <summary>Formats a numeric value with the display type's number format (Java <c>m_numberFormat.format(value)</c>).</summary>
    /// <param name="value">the value.</param>
    /// <returns>the formatted text.</returns>
    private string FormatNumber(object value)
    {
        var format = m_numberFormat ?? DisplayType.GetNumberFormat(m_displayType);
        m_numberFormat = format;
        return value switch
        {
            decimal amount => format.Format(amount),
            int number => format.Format(number),
            long number => format.Format(number),
            short number => format.Format(number),
            byte number => format.Format(number),
            double number => format.Format((decimal)number),
            float number => format.Format((decimal)number),
            _ => format.Format(Convert.ToDecimal(value, format.Culture)),
        };
    }

    /// <summary>Formats a date value with the display type's date format (Java <c>m_dateFormat.format(value)</c>).</summary>
    /// <param name="value">the value.</param>
    /// <returns>the formatted text.</returns>
    private string FormatDate(object value)
    {
        var format = m_dateFormat ?? DisplayType.GetDateFormat(m_displayType);
        m_dateFormat = format;
        return value is DateTime timestamp
            ? format.Format(timestamp)
            : format.Format(Convert.ToDateTime(value, System.Globalization.CultureInfo.InvariantCulture));
    }

    /// <summary>
    /// Whether the cell can be edited (Java <c>table.isCellEditable(row, col)</c>): the cell is editable when neither the
    /// grid, nor the row, nor the column, nor the cell itself is read-only.
    /// </summary>
    /// <param name="table">the table.</param>
    /// <param name="row">the row.</param>
    /// <param name="col">the column.</param>
    /// <returns>whether the cell is editable; <see langword="false"/> for an out-of-range row/column.</returns>
    private static bool IsCellEditable(DataGridView table, int row, int col)
        => row >= 0 && row < table.Rows.Count
           && col >= 0 && col < table.Columns.Count
           && !table.ReadOnly
           && !table.Rows[row].ReadOnly
           && !table.Columns[col].ReadOnly
           && !table.Rows[row].Cells[col].ReadOnly;

    /// <summary>
    /// Returns the table selection background (Java <c>table.getSelectionBackground()</c>): the grid's own selection colour
    /// when set, otherwise the ported look-and-feel value, otherwise the system highlight colour.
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

    /// <summary>
    /// Returns the table selection foreground (Java <c>table.getSelectionForeground()</c>): the grid's own colour when set,
    /// otherwise the ported look-and-feel value, otherwise the system highlight-text colour.
    /// </summary>
    /// <param name="table">the table.</param>
    /// <returns>the selection foreground colour.</returns>
    private static Color GetSelectionForeground(DataGridView table)
    {
        var selection = table.DefaultCellStyle.SelectionForeColor;
        if (!selection.IsEmpty)
        {
            return selection;
        }

        return UIManager.GetColor(SelectionForegroundKey) ?? SystemColors.HighlightText;
    }

    /// <summary>
    /// Brightens a colour (Java <c>org.adempiere.apps.graph.GraphUtil.brighter</c>): each channel is divided by the factor
    /// and capped at 255; a factor outside <c>0..1</c> becomes <c>0.7</c>.
    /// </summary>
    /// <param name="color">the colour.</param>
    /// <param name="factor">the factor, 0..1 (0.7 is the AWT default).</param>
    /// <returns>the brighter colour.</returns>
    private static Color Brighter(Color color, double factor)
    {
        if (factor < 0.0 || factor > 1.0)
        {
            factor = 0.7;
        }

        return Color.FromArgb(
            Math.Min((int)(color.R / factor), 255),
            Math.Min((int)(color.G / factor), 255),
            Math.Min((int)(color.B / factor), 255));
    }

    /// <summary>
    /// Darkens a colour by Java's rule (Java <c>java.awt.Color.darker()</c>): each channel is multiplied by <c>0.7</c>.
    /// </summary>
    /// <param name="color">the colour.</param>
    /// <returns>the darker colour.</returns>
    private static Color Darker(Color color)
    {
        const double factor = 0.7;
        return Color.FromArgb(
            Math.Max((int)(color.R * factor), 0),
            Math.Max((int)(color.G * factor), 0),
            Math.Max((int)(color.B * factor), 0));
    }

    /// <summary>
    /// The preferred size, when one was set (Java <c>Component.getPreferredSize</c>).
    /// </summary>
    /// <param name="proposedSize">the proposed size.</param>
    /// <returns>the set preferred size, or the label's own preferred size.</returns>
    public Size GetPreferredSize(Size proposedSize) => m_preferredSize ?? m_label.GetPreferredSize(proposedSize);

    /// <summary>
    /// Sets the preferred size (Java <c>Component.setPreferredSize</c>).
    /// </summary>
    /// <param name="size">the size.</param>
    /// <remarks>
    /// A <see cref="Control"/>'s preferred size is computed, not assigned, so the stored size is also applied to the label's
    /// <see cref="Control.Size"/> (with auto-size off), which is what the caller of Java's <c>getPreferredSize</c> used it
    /// for.
    /// </remarks>
    public void SetPreferredSize(Size size)
    {
        m_preferredSize = size;
        m_label.AutoSize = false;
        m_label.Size = size;
    }

    /// <summary>The column name, or <see langword="null"/> (Java <c>getColumnName</c>).</summary>
    /// <returns>the column name.</returns>
    public string? GetColumnName() => m_columnName;

    /// <summary>The field's lookup, or <see langword="null"/> (Java <c>getLookup</c>).</summary>
    /// <returns>the lookup.</returns>
    public Compiere.Model.Lookup.Lookup? GetLookup() => m_lookup;

    /// <summary>The display type (Java <c>getDisplayType</c>).</summary>
    /// <returns>the display type.</returns>
    public int GetDisplayType() => m_displayType;

    /// <summary>Whether the rendered column is encrypted (Java <c>isPassword</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsPassword() => m_password;

    /// <summary>
    /// The string representation (Java <c>toString</c>).
    /// </summary>
    /// <returns>the text.</returns>
    public override string ToString()
        => "VCellRenderer[" + m_columnName + ",DisplayType=" + m_displayType + " - " + m_lookup + "]";

    /// <summary>
    /// Releases the lookup the renderer owns (Java <c>dispose</c>).
    /// </summary>
    public void Dispose()
    {
        m_lookup?.Dispose();
        m_lookup = null;
    }
}
