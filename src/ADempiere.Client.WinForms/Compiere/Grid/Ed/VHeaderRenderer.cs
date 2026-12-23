using Adempiere.Plaf;
using Compiere.Apps;
using Compiere.MiniGrid;
using Compiere.Model;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Grid.Ed;

/// <summary>
/// Table header renderer that aligns the header by display type, shows the sort arrow and, for multi-selection, offers
/// the "select all" check box that checks every row of its column. Port of
/// <c>org.compiere.grid.ed.VHeaderRenderer</c> (342 Java lines).
/// </summary>
/// <remarks>
/// <para>Java is a <c>final</c> class implementing <c>TableCellRenderer</c>, <c>MouseListener</c> and
/// <c>ChangeListener</c>; Java installs it per column with <c>TableColumn.setHeaderRenderer(renderer)</c>. A
/// <see cref="DataGridView"/> paints its column headers natively and has no per-column header renderer, so the port keeps
/// the Java renderer contract — <see cref="GetTableCellRendererComponent"/> returns the <see cref="Control"/> Java
/// returned as a <c>Component</c> — plus the complete check-box/selection state machine, the sort-arrow decision and the
/// display-type alignment decisions; installing the returned control in a header is left to the caller (see the port gaps
/// below).</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>TableCellRenderer</c> → the port's marker contract <see cref="IDataGridViewCellRenderer"/>; the accessor
/// <c>getTableCellRendererComponent(JTable, Object, boolean, boolean, int, int)</c> keeps its name and argument order as
/// <see cref="GetTableCellRendererComponent"/>(<see cref="DataGridView"/>, <see cref="object"/>?, <see cref="bool"/>,
/// <see cref="bool"/>, <see cref="int"/>, <see cref="int"/>), and its Java <c>Component</c> result becomes the
/// <see cref="Control"/> the ported renderers return.</item>
/// <item><c>JTable</c> → <see cref="DataGridView"/>; <c>getRowCount</c> → <see cref="DataGridView.Rows"/> count,
/// <c>getValueAt</c>/<c>setValueAt</c> → <see cref="DataGridViewRow.Cells"/> values (Java's <c>column</c> is a view
/// index, so <see cref="ConvertColumnIndexToModel"/> maps it to the grid's column index first);
/// <c>convertColumnIndexToModel</c>/<c>convertColumnIndexToView</c> have no member on a plain
/// <see cref="DataGridView"/> — the ported <see cref="MiniTable"/> declares them, but this renderer works for any grid, so
/// the <see cref="DataGridViewColumn.DisplayIndex"/> lookup is implemented locally;</item>
/// <item><c>JTableHeader</c>/<c>TableColumnModel</c> → the grid's own column-header area: the header colours and font are
/// read from <see cref="DataGridView.ColumnHeadersDefaultCellStyle"/>, <c>getColumnIndexAtX</c> becomes
/// <see cref="DataGridView.HitTest(int, int)"/> restricted to
/// <see cref="DataGridViewHitTestType.ColumnHeader"/>, and <c>getTableHeader().repaint()</c> →
/// <see cref="Control.Invalidate()"/> (the grid paints its headers, so there is no header-only repaint);</item>
/// <item><c>getTableHeader().getDefaultRenderer().getTableCellRendererComponent(...)</c> (the
/// <c>VHeaderRenderer(int)</c> path) → a new <see cref="CLabel"/> built from the grid's header style, with the value as its
/// text and its alignment from the grid's header alignment, because WinForms has no header-renderer component to fetch
/// (Java reused the header's default renderer instance and let it set the text); the Java
/// <c>setPreferredSize(new Dimension(0, 0))</c> becomes <see cref="Control.Size"/> = <see cref="Size.Empty"/>;</item>
/// <item><c>JLabel</c> → <see cref="CLabel"/> (the port's label; it also carries <c>ToolTipText</c>, which Java set with
/// <c>setToolTipText</c>); <c>setHorizontalAlignment(JLabel.RIGHT/CENTER/LEFT)</c> → the
/// <see cref="ContentAlignment"/> stored in <c>m_alignment</c> and written to <see cref="Label.TextAlign"/>;
/// <c>setIcon(Icon)</c> → <see cref="Label.Image"/> with <c>Image</c> as the Java <c>Icon</c>; Java's
/// <c>setHorizontalTextPosition(SwingConstants.LEADING)</c> has no WinForms counterpart, so the image is aligned to the
/// leading edge and a left padding reserves its width for left-aligned text;</item>
/// <item><c>JCheckBox</c> → <see cref="CheckBox"/>; <c>setMargin(Insets)</c> → <see cref="Control.Padding"/>,
/// <c>setHorizontalAlignment(JLabel.CENTER)</c> → <see cref="CheckBox.CheckAlign"/>,
/// <c>isSelected</c>/<c>setSelected</c> → <see cref="CheckBox.Checked"/>, <c>addItemListener</c> →
/// <see cref="CheckBox.CheckedChanged"/>, <c>doClick()</c> → <see cref="DoClick"/> (a local toggle: a WinForms
/// <see cref="CheckBox"/> has no <c>PerformClick</c>, which the button controls declare instead),
/// <c>setEnabled</c> → <see cref="Control.Enabled"/>, <c>setForeground</c>/<c>setBackground</c>/<c>setFont</c> →
/// <see cref="Control.ForeColor"/>/<see cref="Control.BackColor"/>/<see cref="Control.Font"/>;
/// <c>setBorder(new MatteBorder(...))</c> is implemented locally through the port's <c>BorderSupport</c> (a
/// <see cref="CheckBox"/> has no border member) and <c>setBorderPainted(true)</c> has no counterpart;</item>
/// <item><c>CButton</c> → the ported <see cref="CButton"/>; <c>setMargin(Insets)</c> → <see cref="Control.Padding"/>,
/// <c>putClientProperty("Plastic.is3D", Boolean.FALSE)</c> → <see cref="ClientProperties.Put"/>,
/// <c>setText</c> → <see cref="Control.Text"/>, <c>setIcon</c> → <see cref="ButtonBase.Image"/>,
/// <c>setHorizontalTextPosition(SwingConstants.LEADING)</c> → <see cref="ButtonBase.ImageAlign"/> plus padding,
/// <c>setPreferredSize</c> → <see cref="Control.Size"/>;</item>
/// <item><c>Icon</c> → <see cref="Image"/>; <c>Color</c>/<c>Font</c> → <see cref="Color"/>/<see cref="Font"/> (a header
/// colour that the grid style leaves empty is resolved against the grid's own colour, which is what the Java header
/// returned); <c>Insets</c> → <see cref="Padding"/>; <c>Dimension</c> → <see cref="Size"/>;</item>
/// <item><c>MouseListener</c> registered on the <c>JTableHeader</c> → the grid's <see cref="Control.MouseDown"/>,
/// <see cref="Control.MouseUp"/> and <see cref="Control.MouseClick"/> events, registered once per grid (Java re-added the
/// listener on every render, which AWT accumulates); <c>MouseEvent.getClickCount()</c> →
/// <see cref="MouseEventArgs.Clicks"/>; <c>e.consume()</c> has no counterpart (a listener cannot consume a WinForms mouse
/// event, so the grid's own header handling — e.g. the ported <see cref="CTable"/> click-to-sort — still sees the click);</item>
/// <item><c>ChangeListener.stateChanged(ChangeEvent)</c> → <see cref="StateChanged"/>(<see cref="object"/>?,
/// <see cref="EventArgs"/>), the signature the ported <see cref="IDColumnRenderer.AddChangeListener"/> and
/// <see cref="MiniTable.AddChangeListener"/> take. WinForms raises <see cref="CheckBox.CheckedChanged"/> for programmatic
/// changes too, so the Java <c>m_headerOnly</c> flag is consumed immediately instead of swallowing the next user click
/// (Java relied on <c>setSelected</c> not firing an <c>ItemEvent</c>);</item>
/// <item>the Java inner class <c>MyItemListener implements ItemListener</c> → the nested
/// <see cref="MyItemListener"/>; a Java non-static inner class sees the outer fields, while a C# nested class has no outer
/// instance, so it holds the renderer (the port's nested-listener idiom); <c>itemStateChanged</c> →
/// <see cref="MyItemListener.ItemStateChanged"/>, <c>e.getSource() instanceof AbstractButton</c> →
/// <c>sender is CheckBox</c>, and <c>e.getStateChange() == ItemEvent.SELECTED</c> → <see cref="CheckBox.Checked"/>;</item>
/// <item><c>Env.getImageIcon2("uparrow"/"downarrow")</c> — the ported <c>Env</c> has no image accessor: the two names
/// resolve to Font Awesome glyphs through <see cref="AIcon"/> (the repository's GIF → glyph policy); <see cref="AIcon"/>
/// declares no arrow glyph and is not modified, so the code points are declared in this file;</item>
/// <item><c>IDColumn.setSelected</c> → <see cref="Compiere.Util.IDColumn.SetSelected"/>; <c>Boolean</c> → <see cref="bool"/>;
/// <c>(MiniTable) m_table</c> → the same cast (an invalid cast raises <see cref="InvalidCastException"/> where Java raised
/// <c>ClassCastException</c>);</item>
/// <item>Java's <c>protected handleClickEvent(MouseEvent)</c> → the private <see cref="HandleClickEvent"/>, because a
/// protected member of a sealed class is warning CS0628 and a sealed class has no subclass caller (the only caller is
/// <see cref="MouseClicked"/>);</item>
/// <item><c>m_multiSelection</c> is read only by the constructor, which is the only place Java reads it; keeping that
/// read is why the field is not dropped as unused;</item>
/// <item>the no-argument constructor leaves <c>m_alignment</c> unset in Java (the <c>int</c> field keeps its default,
/// which is not a <c>JLabel</c> constant); the port leaves the <see cref="ContentAlignment"/> default in the same state —
/// that construction path never reads the alignment.</item>
/// </list>
/// <para><b>Port gaps (documented, nothing faked):</b> a <see cref="DataGridView"/> has no
/// <c>TableColumn.setHeaderRenderer</c> and no header component to install, so the ported <see cref="CTable"/> installs the
/// renderer on its own header-renderer registry and paints the header through a nested header cell that calls
/// <see cref="GetTableCellRendererComponent"/> and draws its text, alignment, colours, sort arrow and select-all check box.
/// A WinForms <see cref="CheckBox"/> declares no <c>PerformClick</c> (the button
/// controls do), so <see cref="DoClick"/> reproduces the Java <c>doClick</c> toggle locally — the dependency gap the port's
/// <c>CheckBox</c> leaves. <c>JCheckBox.setBorderPainted</c>, Swing's
/// <c>horizontalTextPosition</c> layout and <c>MouseEvent.consume()</c> have no WinForms counterpart; the Java per-column
/// header renderer's placement in the header is a caller concern. <c>JTable.getTableHeader()</c> returning
/// <see langword="null"/> cannot happen here, so the Java null guard is retained only for parity and a
/// <see cref="DataGridView"/> header always exists.</para>
/// </remarks>
public sealed class VHeaderRenderer : IDataGridViewCellRenderer, IDataGridViewCellRendererComponent
{
    /// <summary>Client-property key of the Swing 3D hint Java put on the button (Java <c>"Plastic.is3D"</c>).</summary>
    private const string PlasticIs3DKey = "Plastic.is3D";

    /// <summary>
    /// The Font Awesome <c>fa-arrow-up</c> code point used in place of Java's <c>Env.getImageIcon2("uparrow")</c>
    /// (port-only constant; <see cref="AIcon"/> declares no arrow glyph and is not modified).
    /// </summary>
    private const char UpArrowGlyph = '\uf062';

    /// <summary>
    /// The Font Awesome <c>fa-arrow-down</c> code point used in place of Java's <c>Env.getImageIcon2("downarrow")</c>
    /// (port-only constant; <see cref="AIcon"/> declares no arrow glyph and is not modified).
    /// </summary>
    private const char DownArrowGlyph = '\uf063';

    /// <summary>Preferred header width from the field's list-view width, or <see langword="null"/> (Java <c>prefWidth</c>).</summary>
    private int? prefWidth;

    /// <summary>The 3D button used for single selection or no selection (Java <c>m_button</c>).</summary>
    private CButton? m_button;

    /// <summary>The multi-selection check box (Java <c>m_check</c>).</summary>
    private CheckBox? m_check;

    /// <summary>The header alignment (Java <c>m_alignment</c>, which was a <c>JLabel</c> alignment constant).</summary>
    private ContentAlignment m_alignment;

    /// <summary>The label used when the renderer was created with a <see cref="GridField"/> (Java <c>m_label</c>).</summary>
    private CLabel? m_label;

    /// <summary>
    /// Whether multi-selection is rendered (Java <c>m_multiSelection</c>). Java writes it and never reads it outside the
    /// constructor; the port reads it in the constructor for that reason.
    /// </summary>
    private bool m_multiSelection;

    /// <summary>The grid being rendered (Java <c>m_table</c>).</summary>
    private DataGridView? m_table;

    /// <summary>The view column being rendered (Java <c>m_column</c>).</summary>
    private int m_column;

    /// <summary>Whether a mouse press is pending (Java <c>mousePressed</c>).</summary>
    private bool mousePressed;

    /// <summary>Whether the next check-box change is a header-only change (Java <c>m_headerOnly</c>).</summary>
    private bool m_headerOnly;

    /// <summary>
    /// The border Java re-created on every render (Java
    /// <c>new MatteBorder(0, 0, 1, 1, AdempierePLAF.getSecondary1())</c>). Port-only field: a <see cref="CheckBox"/> has no
    /// border member, so the border is held here and painted through the port's <c>BorderSupport</c>; it is re-created on
    /// every render, exactly as Java re-created it.
    /// </summary>
    private MatteBorder? m_checkBorder;

    /// <summary>
    /// The grid this renderer's mouse handlers are registered on (port-only). Java added the listener to the header on
    /// every render; the port tracks the grid so a repaint cannot multiply the registrations.
    /// </summary>
    private DataGridView? m_mouseListenerTable;

    /// <summary>Creates the renderer for the plain single-selection header (Java <c>VHeaderRenderer()</c>).</summary>
    public VHeaderRenderer()
    {
        //	Assumes no multi-selection
        m_check = null;
        m_button = new CButton();
        m_button.Padding = Padding.Empty;
        ClientProperties.Put(m_button, PlasticIs3DKey, false);
    }

    /// <summary>
    /// Creates the renderer for the multi-selection header of the ID column (Java <c>VHeaderRenderer(boolean)</c>).
    /// </summary>
    /// <param name="multiSelection">whether the header shows the "select all" check box instead of the button.</param>
    public VHeaderRenderer(bool multiSelection)
    {
        m_multiSelection = multiSelection;
        if (m_multiSelection)
        {
            m_button = null;
            var check = new CheckBox
            {
                Padding = Padding.Empty,
                CheckAlign = ContentAlignment.MiddleCenter,
            };
            m_check = check;
            check.CheckedChanged += new MyItemListener(this).ItemStateChanged;

            //	Java calls m_check.setBorder(...) on every render; a WinForms check box has no border member, so the port
            //	attaches the port's border painter here and lets the render update the border it reads.
            BorderSupport.Attach(check, () => m_checkBorder);
            m_alignment = ContentAlignment.MiddleCenter;
        }
        else
        {
            m_alignment = ContentAlignment.MiddleRight;
        }
    }

    /// <summary>
    /// Creates the renderer for a grid field: the alignment follows the field's display type and the field's preferred
    /// list-view width is kept (Java <c>VHeaderRenderer(GridField)</c>).
    /// </summary>
    /// <param name="field">the grid field whose column is rendered.</param>
    public VHeaderRenderer(GridField field)
    {
        //	Alignment
        if (DisplayType.IsNumeric(field.GetDisplayType()))
        {
            m_alignment = ContentAlignment.MiddleRight;
        }
        else if (field.GetDisplayType() == DisplayType.YesNo)
        {
            m_alignment = ContentAlignment.MiddleCenter;
        }
        else
        {
            m_alignment = ContentAlignment.MiddleLeft;
        }

        //	Java: new JLabel() — AutoSize is off so the Java preferred-size decisions are effective as Size.
        m_label = new CLabel { AutoSize = false };
        if (field.GetPreferredWidthInListView() != 0)
        {
            prefWidth = field.GetPreferredWidthInListView();
        }
    }

    /// <summary>
    /// Creates the renderer for a display type: only the alignment is decided, the table's default header appearance is
    /// used for the rest (Java <c>VHeaderRenderer(int)</c>).
    /// </summary>
    /// <param name="displayType">the ADempiere display type of the column.</param>
    public VHeaderRenderer(int displayType)
    {
        //	Alignment
        if (DisplayType.IsNumeric(displayType))
        {
            m_alignment = ContentAlignment.MiddleRight;
        }
        else if (displayType == DisplayType.YesNo)
        {
            m_alignment = ContentAlignment.MiddleCenter;
        }
        else
        {
            m_alignment = ContentAlignment.MiddleLeft;
        }
    }

    /// <summary>
    /// Item listener of the header check box: it sets the check state of every row in the tracked column. Port of the Java
    /// inner class <c>VHeaderRenderer.MyItemListener</c> (an <c>ItemListener</c>).
    /// </summary>
    /// <remarks>
    /// Java's non-static inner class sees the renderer's fields directly; the ported nested class has no outer instance, so
    /// it keeps the renderer (the port's nested-listener idiom). The <c>ItemEvent</c> becomes the check box's
    /// <see cref="CheckBox.CheckedChanged"/> event and <c>ItemEvent.getStateChange() == ItemEvent.SELECTED</c> becomes
    /// <see cref="CheckBox.Checked"/>. Java declared the inner class package-private; a nested class inside a public class
    /// is <see langword="internal"/> in C#.
    /// </remarks>
    internal sealed class MyItemListener
    {
        /// <summary>The renderer whose rows are updated (the Java outer instance).</summary>
        private readonly VHeaderRenderer m_owner;

        /// <summary>Creates the listener for a renderer (Java <c>MyItemListener()</c>).</summary>
        /// <param name="owner">the renderer.</param>
        public MyItemListener(VHeaderRenderer owner) => m_owner = owner;

        /// <summary>
        /// Applies the header check box's state to every row of the column (Java <c>itemStateChanged</c>).
        /// </summary>
        /// <param name="sender">the check box that raised the event (Java <c>e.getSource()</c>).</param>
        /// <param name="e">the event arguments (Java <c>ItemEvent</c>).</param>
        public void ItemStateChanged(object? sender, EventArgs e)
        {
            if (sender is not CheckBox check)
            {
                return;     //	Java: if (source instanceof AbstractButton == false) return;
            }

            if (m_owner.m_headerOnly)
            {
                m_owner.m_headerOnly = false;
                return;
            }

            var isChecked = check.Checked;      //	Java: e.getStateChange() == ItemEvent.SELECTED
            var table = m_owner.m_table;
            if (table is null)
            {
                return;     //	Java would throw a NullPointerException here (nothing has been rendered yet).
            }

            //	Java's getValueAt/setValueAt use the view column index; the grid stores the cells in column-index order.
            var modelColumn = ConvertColumnIndexToModel(table, m_owner.m_column);
            for (var row = 0; row < table.Rows.Count; row++)
            {
                var cell = table.Rows[row].Cells[modelColumn];
                var data = cell.Value;
                if (data is IDColumn idColumn)
                {
                    idColumn.SetSelected(isChecked);
                    cell.Value = idColumn;
                }
                else if (data is bool)
                {
                    cell.Value = isChecked;
                }
            }

            //	Java: ((MiniTable) m_table).fireRowSelectionEvent();
            ((MiniTable)table).FireRowSelectionEvent();
        }
    }

    /// <summary>
    /// Clears the header's "select all" check box when a row's check box is cleared, without touching the rows (Java
    /// <c>stateChanged</c>).
    /// </summary>
    /// <remarks>
    /// Java's <c>ChangeListener</c> becomes an <see cref="EventHandler"/>-shaped method, which is what the ported
    /// <see cref="IDColumnRenderer.AddChangeListener"/> and <see cref="MiniTable.AddChangeListener"/> accept. Where Java
    /// dereferences the header check box (and would throw for a single-selection renderer), the port returns.
    /// </remarks>
    /// <param name="sender">the row check box that changed (Java <c>e.getSource()</c>).</param>
    /// <param name="e">the event arguments (Java <c>ChangeEvent</c>).</param>
    public void StateChanged(object? sender, EventArgs e)
    {
        if (sender is not CheckBox check)
        {
            return;     //	Java: if (source instanceof AbstractButton == false) return;
        }

        var isChecked = check.Checked;
        if (!isChecked && m_check is not null && m_check.Checked)
        {
            m_headerOnly = true;
            m_check.Checked = false;    //	Java: m_check.setSelected(false)
            m_table?.Invalidate();      //	Java: m_table.getTableHeader().repaint()
        }
    }

    /// <summary>
    /// Returns the control that renders the header cell — the header label with its sort arrow, the header button, or the
    /// multi-selection check box (Java <c>getTableCellRendererComponent</c>).
    /// </summary>
    /// <remarks>
    /// The Java method also receives the selected/focus/row state; a table header never uses it, so those arguments are
    /// accepted for the renderer contract and ignored, as in Java. Java's table-header default renderer component is
    /// replaced by a label built from the grid's header style (see the class remarks).
    /// </remarks>
    /// <param name="table">the grid whose header is rendered.</param>
    /// <param name="value">the header value (the column's header text).</param>
    /// <param name="isSelected">whether the cell is selected (unused, as in Java).</param>
    /// <param name="hasFocus">whether the cell has focus (unused, as in Java).</param>
    /// <param name="row">the row, -1 for a header (unused, as in Java).</param>
    /// <param name="column">the view column index of the header.</param>
    /// <returns>the rendering control.</returns>
    public Control GetTableCellRendererComponent(DataGridView table, object? value, bool isSelected, bool hasFocus,
        int row, int column)
    {
        _ = isSelected;
        _ = hasFocus;
        _ = row;

        //	Indicator for the invisible column
        Image? icon = null;
        m_table = table;
        m_column = column;
        if (table is CTable cTable)
        {
            if (cTable.GetSortColumn() == ConvertColumnIndexToModel(table, column))
            {
                icon = cTable.IsSortAscending()
                    ? GetImageIcon("uparrow")
                    : GetImageIcon("downarrow");
            }
        }

        //	If VHeaderRenderer was just created with the display type as argument
        if (m_label is null && m_button is null && m_check is null)
        {
            //	Java asks the table header's default renderer for its component. A DataGridView paints its headers
            //	itself, so the port builds the equivalent label from the grid's header style.
            var headerStyle = table.ColumnHeadersDefaultCellStyle;
            var headerComponent = new CLabel
            {
                AutoSize = false,
                Text = value?.ToString() ?? string.Empty,
                TextAlign = ToContentAlignment(headerStyle.Alignment),
                BackColor = GetHeaderBackColor(table),
                ForeColor = GetHeaderForeColor(table),
                Font = GetHeaderFont(table),
            };
            if (value is null)
            {
                headerComponent.Size = Size.Empty;
            }

            SetIcon(headerComponent, icon);
            return headerComponent;
        }

        //	If VHeaderRenderer has been created with a GridField as argument
        if (m_button is null && m_check is null)
        {
            var label = m_label!;
            label.TextAlign = m_alignment;
            if (value is null)
            {
                label.Size = Size.Empty;
            }
            else
            {
                label.Text = value.ToString() ?? string.Empty;
                if (prefWidth is > 0)
                {
                    label.Size = new Size(prefWidth.Value, label.Height);
                    label.ToolTipText = value.ToString();
                }
            }

            SetIcon(label, icon);
            return label;
        }

        //	VHeaderRenderer has been created with multi-selection true
        if (m_button is null)
        {
            if (table is not null)
            {
                var check = m_check!;
                check.ForeColor = GetHeaderForeColor(table);
                check.BackColor = GetHeaderBackColor(table);

                //	Java: m_check.setBorder(new MatteBorder(0, 0, 1, 1, AdempierePLAF.getSecondary1())).
                m_checkBorder = new MatteBorder(0, 0, 1, 1, AdempierePLAF.GetSecondary1());
                BorderSupport.Apply(check, m_checkBorder);
                check.Font = GetHeaderFont(table);
                //	Java: setBorderPainted(true) — a WinForms check box always paints itself (no counterpart).
                check.Enabled = true;
                AttachMouseListeners(table);    //	Java: header.addMouseListener(this)
            }

            return m_check!;
        }

        //	VHeaderRenderer has been created with no argument
        var button = m_button;
        if (value is null)
        {
            button.Size = Size.Empty;
            return button;
        }

        button.Text = value.ToString() ?? string.Empty;
        SetIcon(button, icon);
        return button;
    }

    /// <summary>
    /// Clicks the header's check box when the header of the tracked column was clicked (Java
    /// <c>handleClickEvent</c>).
    /// </summary>
    /// <remarks>
    /// Java declares the method <c>protected</c>; a protected member of a sealed class is warning CS0628, so it is private
    /// here — <see cref="MouseClicked"/> is its only caller. Java's event source was the table header, so the port checks
    /// that the click actually landed on a column header (the handlers are registered on the whole grid).
    /// </remarks>
    /// <param name="e">the mouse event.</param>
    private void HandleClickEvent(MouseEventArgs e)
    {
        var table = m_table;
        if (table is null)
        {
            return;
        }

        DataGridView.HitTestInfo hit;
        try
        {
            hit = table.HitTest(e.X, e.Y);
        }
        catch (InvalidOperationException)
        {
            return;     //	The grid has no layout yet (the same guard the ported MiniTable applies to its hit tests).
        }

        if (hit.Type != DataGridViewHitTestType.ColumnHeader)
        {
            return;     //	Java's listener only received header events.
        }

        var viewColumn = ConvertColumnIndexToView(table, hit.ColumnIndex);
        var column = ConvertColumnIndexToModel(table, viewColumn);

        if (viewColumn == m_column && e.Clicks == 1 && column != -1)
        {
            DoClick(m_check!);      //	Java: m_check.doClick()
        }
    }

    /// <summary>
    /// Clicks the header check box by toggling its check state, which raises
    /// <see cref="CheckBox.CheckedChanged"/> (Java <c>JCheckBox.doClick()</c>).
    /// </summary>
    /// <remarks>
    /// <b>Local implementation (dependency gap):</b> a WinForms <see cref="CheckBox"/> has no <c>PerformClick</c>; that
    /// member is declared on <see cref="Button"/>/<see cref="RadioButton"/> (and other button-shaped controls), not on
    /// <see cref="ButtonBase"/>, which is the <see cref="CheckBox"/> base. The Java press-and-toggle is therefore
    /// reproduced with the state change the click performs, and <see cref="CheckBox.CheckedChanged"/> is the
    /// <c>ItemEvent</c> the Java listener handled; the click event Java also fired has no listener in this class.
    /// </remarks>
    /// <param name="check">the header check box.</param>
    private static void DoClick(CheckBox check) => check.Checked = !check.Checked;

    /// <summary>
    /// Handles a mouse click: after a pending press on the header, clicks the header check box (Java
    /// <c>mouseClicked</c>).
    /// </summary>
    /// <param name="sender">the event source (the grid).</param>
    /// <param name="e">the mouse event.</param>
    public void MouseClicked(object? sender, MouseEventArgs e)
    {
        if (mousePressed)
        {
            mousePressed = false;
            HandleClickEvent(e);
            //	Java: e.consume() — WinForms mouse events cannot be consumed (no counterpart).
        }
    }

    /// <summary>Does nothing; Java's <c>mouseEntered</c> is empty.</summary>
    /// <param name="sender">the event source (the grid).</param>
    /// <param name="e">the mouse event.</param>
    public void MouseEntered(object? sender, MouseEventArgs e)
    {
    }

    /// <summary>Does nothing; Java's <c>mouseExited</c> is empty.</summary>
    /// <param name="sender">the event source (the grid).</param>
    /// <param name="e">the mouse event.</param>
    public void MouseExited(object? sender, MouseEventArgs e)
    {
    }

    /// <summary>Records that a mouse press is pending (Java <c>mousePressed</c>).</summary>
    /// <param name="sender">the event source (the grid).</param>
    /// <param name="e">the mouse event.</param>
    public void MousePressed(object? sender, MouseEventArgs e)
    {
        mousePressed = true;
    }

    /// <summary>Does nothing; Java's <c>mouseReleased</c> is empty.</summary>
    /// <param name="sender">the event source (the grid).</param>
    /// <param name="e">the mouse event.</param>
    public void MouseReleased(object? sender, MouseEventArgs e)
    {
    }

    /// <summary>
    /// Registers this renderer's mouse handlers on the grid (Java <c>header.addMouseListener(this)</c>).
    /// </summary>
    /// <remarks>
    /// <b>Documented deviation:</b> Java added the listener to the table header on every render, which AWT accumulates;
    /// the port registers once per grid and moves the registration when the renderer is used on another grid, so a repaint
    /// never multiplies the handlers. The empty <see cref="MouseEntered"/>/<see cref="MouseExited"/> handlers are ported
    /// but not subscribed (they have no behaviour, exactly as in Java).
    /// </remarks>
    /// <param name="table">the grid.</param>
    private void AttachMouseListeners(DataGridView table)
    {
        if (ReferenceEquals(m_mouseListenerTable, table))
        {
            return;
        }

        if (m_mouseListenerTable is not null)
        {
            m_mouseListenerTable.MouseDown -= MousePressed;
            m_mouseListenerTable.MouseUp -= MouseReleased;
            m_mouseListenerTable.MouseClick -= MouseClicked;
        }

        m_mouseListenerTable = table;
        table.MouseDown += MousePressed;
        table.MouseUp += MouseReleased;
        table.MouseClick += MouseClicked;
    }

    /// <summary>
    /// Resolves the two sort-arrow image names Java asked <c>Env</c> for (Java
    /// <c>Env.getImageIcon2("uparrow")</c>/<c>"downarrow"</c>).
    /// </summary>
    /// <remarks>
    /// The ported <c>Env</c> has no image accessor, so the names resolve to the client's Font Awesome glyphs (the
    /// repository's GIF → glyph policy). <see cref="AIcon"/> declares no arrow glyph and is not modified, so the code
    /// points are declared in this file.
    /// </remarks>
    /// <param name="name">the Java image name.</param>
    /// <returns>the image, or <see langword="null"/> for an unknown name or when the icon font is unavailable.</returns>
    private static Image? GetImageIcon(string name) => name switch
    {
        "uparrow" => AIcon.GetIcon(UpArrowGlyph),
        "downarrow" => AIcon.GetIcon(DownArrowGlyph),
        _ => null,
    };

    /// <summary>
    /// Converts a view column index to the grid's column index (Java <c>JTable.convertColumnIndexToModel</c>).
    /// </summary>
    /// <remarks>
    /// A <see cref="DataGridView"/> stores the cells in column-index order and only the
    /// <see cref="DataGridViewColumn.DisplayIndex"/> follows the view order. The ported <see cref="MiniTable"/> declares
    /// the same helper, but this renderer works with any grid, so the lookup is implemented locally.
    /// </remarks>
    /// <param name="table">the grid.</param>
    /// <param name="viewColumnIndex">the view column index.</param>
    /// <returns>the grid column index.</returns>
    private static int ConvertColumnIndexToModel(DataGridView table, int viewColumnIndex)
    {
        if (viewColumnIndex < 0)
        {
            return viewColumnIndex;
        }

        foreach (DataGridViewColumn column in table.Columns)
        {
            if (column.DisplayIndex == viewColumnIndex)
            {
                return column.Index;
            }
        }

        return viewColumnIndex;
    }

    /// <summary>
    /// Converts a grid column index to the view column index (Java <c>JTable.convertColumnIndexToView</c>).
    /// </summary>
    /// <param name="table">the grid.</param>
    /// <param name="modelColumnIndex">the grid column index.</param>
    /// <returns>the view column index.</returns>
    private static int ConvertColumnIndexToView(DataGridView table, int modelColumnIndex)
    {
        if (modelColumnIndex < 0 || modelColumnIndex >= table.Columns.Count)
        {
            return modelColumnIndex;
        }

        return table.Columns[modelColumnIndex].DisplayIndex;
    }

    /// <summary>
    /// The effective column-header foreground: the header style's colour, or the grid's own when the style leaves it
    /// empty (Java <c>header.getForeground()</c>).
    /// </summary>
    /// <param name="table">the grid.</param>
    /// <returns>the colour.</returns>
    private static Color GetHeaderForeColor(DataGridView table)
    {
        var style = table.ColumnHeadersDefaultCellStyle;
        return style.ForeColor.IsEmpty ? table.ForeColor : style.ForeColor;
    }

    /// <summary>
    /// The effective column-header background: the header style's colour, or the grid's own when the style leaves it
    /// empty (Java <c>header.getBackground()</c>).
    /// </summary>
    /// <param name="table">the grid.</param>
    /// <returns>the colour.</returns>
    private static Color GetHeaderBackColor(DataGridView table)
    {
        var style = table.ColumnHeadersDefaultCellStyle;
        return style.BackColor.IsEmpty ? table.BackColor : style.BackColor;
    }

    /// <summary>
    /// The effective column-header font, falling back to the grid's font (Java <c>header.getFont()</c>).
    /// </summary>
    /// <param name="table">the grid.</param>
    /// <returns>the font.</returns>
    private static Font GetHeaderFont(DataGridView table)
        => table.ColumnHeadersDefaultCellStyle.Font ?? table.Font;

    /// <summary>
    /// Maps a grid header alignment to the content alignment of a label or button (Java's <c>JLabel</c> alignment
    /// constants).
    /// </summary>
    /// <param name="alignment">the grid header alignment.</param>
    /// <returns>the content alignment.</returns>
    private static ContentAlignment ToContentAlignment(DataGridViewContentAlignment alignment) => alignment switch
    {
        DataGridViewContentAlignment.MiddleCenter => ContentAlignment.MiddleCenter,
        DataGridViewContentAlignment.MiddleRight => ContentAlignment.MiddleRight,
        DataGridViewContentAlignment.TopLeft => ContentAlignment.TopLeft,
        DataGridViewContentAlignment.TopCenter => ContentAlignment.TopCenter,
        DataGridViewContentAlignment.TopRight => ContentAlignment.TopRight,
        DataGridViewContentAlignment.BottomLeft => ContentAlignment.BottomLeft,
        DataGridViewContentAlignment.BottomCenter => ContentAlignment.BottomCenter,
        DataGridViewContentAlignment.BottomRight => ContentAlignment.BottomRight,
        _ => ContentAlignment.MiddleLeft,
    };

    /// <summary>
    /// Applies the image the way Java's <c>setIcon</c> plus <c>setHorizontalTextPosition(SwingConstants.LEADING)</c>
    /// placed it in front of the text.
    /// </summary>
    /// <remarks>
    /// WinForms has no horizontal text position: the image is aligned to the leading edge and a left padding reserves its
    /// width so it does not overlap leading-aligned text (the text keeps its own alignment, as Java's
    /// <c>horizontalAlignment</c> did).
    /// </remarks>
    /// <param name="control">the label or button being rendered.</param>
    /// <param name="image">the sort-arrow image, or <see langword="null"/> to clear it.</param>
    private static void SetIcon(Control control, Image? image)
    {
        var padding = image is null ? Padding.Empty : new Padding(image.Width + 2, 0, 0, 0);
        switch (control)
        {
            case CLabel label:
                label.Image = image;
                label.ImageAlign = ContentAlignment.MiddleLeft;
                label.Padding = padding;
                break;
            case Button button:
                button.Image = image;
                button.ImageAlign = ContentAlignment.MiddleLeft;
                button.TextAlign = ContentAlignment.MiddleCenter;
                button.Padding = padding;
                break;
        }
    }
}
