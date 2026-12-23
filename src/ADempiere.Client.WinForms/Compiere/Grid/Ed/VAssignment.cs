using Adempiere.Exceptions;
using Adempiere.Plaf;
using Compiere.Apps;
using Compiere.Apps.Search;
using Compiere.Model;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Grid.Ed;

/// <summary>
/// Resource assignment editor: a read-only text field showing "resource date qty uom" and a button that opens
/// <see cref="VAssignmentDialog"/> (or the resource schedule when no assignment exists yet), plus the change-log popup. Port
/// of <c>org.compiere.grid.ed.VAssignment</c> (447 Java lines).
/// </summary>
/// <remarks>
/// <para>The port keeps the two halves of the Java control — the <see cref="CTextField"/> that displays the assignment and
/// the <see cref="CButton"/> that starts the dialog — and the same data contract: <see cref="SetValue(object?)"/> reads the
/// assignment through <c>S_ResourceAssignment_ID</c>, <see cref="GetValue"/> returns the id, and every change is reported to
/// the registered vetoable-change listeners.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JComponent</c> → <see cref="CPanel"/> (the sibling editors' stand-in); Java's <c>BorderLayout</c> becomes docking
/// (text field <see cref="DockStyle.Fill"/>, button <see cref="DockStyle.Right"/>), with the fill control added first so the
/// docked edge keeps its space.</item>
/// <item><c>JTextField</c> → <see cref="CTextField"/>; <c>CButton</c> → the ported <see cref="CButton"/> (which carries the
/// Java read-write/mandatory state); <c>JPopupMenu</c> → <see cref="ContextMenuStrip"/>; <c>CMenuItem</c> → the ported
/// <see cref="CMenuItem"/> (a <see cref="ToolStripMenuItem"/>, not a <see cref="Control"/>).</item>
/// <item><c>LookAndFeel.installBorder</c> → <see cref="BorderSupport"/>; <c>setPreferredSize</c> → the stored size returned
/// from <see cref="GetPreferredSize"/> (a WinForms control's preferred size is read-only); <c>setMargin(Insets)</c> →
/// <see cref="Control.Padding"/>; <c>setFocusable</c> → <see cref="Control.TabStop"/>.</item>
/// <item><c>setEditable(false)</c> → <see cref="TextBoxBase.ReadOnly"/> = <see langword="true"/>; the Java field is
/// permanently non-editable (it is a display for the assignment), and the ported <see cref="CTextField.SetReadWrite"/>
/// would also recolour the field, which Java's <c>setEditable</c> does not do.
/// <c>setHorizontalAlignment(JTextField.LEADING)</c> → <see cref="TextBox.TextAlign"/> = <see cref="HorizontalAlignment.Left"/>.</item>
/// <item><c>Env.getImageIcon("Assignment10.gif")</c>/<c>"Zoom16.gif"</c> → Font Awesome glyphs through
/// <see cref="AIcon"/> (the port ships no GIF resources); <see cref="AIcon"/> declares neither glyph and is not modified, so
/// the code points are declared in <see cref="AssignmentGlyph"/>/<see cref="ZoomGlyph"/> (the
/// <c>VLocationDialog.OnlineGlyph</c> precedent).</item>
/// <item><c>Env.getFrame(Component)</c> → <see cref="Control.FindForm"/>.</item>
/// <item><c>PreparedStatement</c>/<c>ResultSet</c>/<c>SQLException</c> → <see cref="DB.PrepareStatement(string,string?)"/>
/// plus a <see cref="System.Data.Common.DbDataReader"/> read through <see cref="JdbcRead"/> (the JDBC nullable coercion).
/// Java keeps one statement and rebinds it with <c>setInt</c>; the ported <see cref="DB.PrepareStatement"/> binds its
/// positional parameters when it is created, so the statement is recreated for a new id and the field keeps Java's
/// lifetime/disposal (closed by <see cref="Dispose(bool)"/>).</item>
/// <item><c>DateFormat</c>/<c>NumberFormat</c> → the ported <see cref="SimpleDateFormat"/>/<see cref="DecimalFormat"/> from
/// <see cref="DisplayType"/>; <c>getTimestamp</c>/<c>getBigDecimal</c> nulls are formatted as
/// <see cref="DateTime.MinValue"/>/<c>0</c>, where Java's formatter would throw.</item>
/// <item><c>VAssignmentDialog</c> and <c>InfoSchedule</c>: the dialog is ported (same namespace). <b><c>InfoSchedule</c> is not
/// ported yet</b> (one of the remaining <c>org.compiere.apps.search</c> classes), so the new-assignment branch — Java's
/// "start InfoSchedule directly" path — reports the port's documented <c>NotPortedFeature</c> message through
/// <see cref="ADialog.Info"/> instead of referencing the class; the existing-assignment flow through
/// <see cref="VAssignmentDialog"/> is complete. Java's constructors block (they show the modal window); the ported dialogs do
/// not show themselves, so they are shown with <see cref="Form.ShowDialog()"/>, and the resource value is read back
/// afterwards.</item>
/// <item><c>ActionListener.actionPerformed(ActionEvent)</c> → <see cref="ActionPerformed"/><c>(string?, Control?)</c>: WinForms
/// events carry neither an action command nor a source, so both are parameters (the sibling editors' idiom). Java's
/// <c>e.getSource() == m_text</c> test distinguishes ENTER on the text from a button click; the text field's
/// <see cref="TextBox.KeyDown"/> handler passes the text field while the button's click passes the button. A
/// <see cref="CMenuItem"/> is not a <see cref="Control"/>, so the popup's click passes <see langword="null"/> as source —
/// exactly the outcome of Java's source test for that item.</item>
/// <item><c>fireVetoableChange</c>/<c>VetoableChangeSupport</c> → an explicit listener list raised through
/// <see cref="PropertyChangeEvent"/> (the sibling editors' idiom); Java's property name is <c>getName()</c>, which is
/// <see langword="null"/> because the constructor's <c>setName</c> is commented out — the port passes
/// <see cref="Control.Name"/> (the empty string, the WinForms default).</item>
/// <item><c>RecordInfo.addMenu</c> takes the ported <see cref="AppsAction.ActionListenerHandler"/>; the change-log command
/// arrives at <see cref="ActionPerformed"/>, where Java compared <c>e.getActionCommand()</c>.</item>
/// <item><c>dispose()</c> (Java closes the statement and nulls the fields) → a <see cref="Control.Dispose(bool)"/> override.</item>
/// <item><c>addActionListener</c> and <c>addValueChangeListener</c> are empty methods in Java (both carry a <c>TODO</c>) and
/// stay empty, documented rather than invented.</item>
/// <item><b>Interface dispatch:</b> the class re-lists <see cref="CEditor"/> in its base list on purpose, as
/// <c>VString</c> does: <see cref="SetBackground(bool)"/>/<see cref="SetFont"/> and the other editor members the port adds
/// to a <see cref="CPanel"/> must be the ones a <see cref="CEditor"/> cast reaches.</item>
/// <item><c>serialVersionUID</c> → <see cref="SerialVersionUid"/> (there is no Java serialization in .NET).</item>
/// </list>
/// </remarks>
public class VAssignment : CPanel, VEditor, CEditor
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 1362298262975012883L;

    /// <summary>
    /// The Font Awesome <c>fa-tasks</c> code point used in place of Java's <c>images/Assignment10.gif</c> (port-only
    /// constant; <see cref="AIcon"/> declares no assignment glyph and is not modified).
    /// </summary>
    private const char AssignmentGlyph = '\uf0ae';

    /// <summary>
    /// The Font Awesome <c>fa-magnifying-glass</c> code point used in place of Java's <c>images/Zoom16.gif</c> (port-only;
    /// <see cref="AIcon.Query"/> carries the same glyph, used here through the local constant that documents the image name).
    /// </summary>
    private const char ZoomGlyph = '\uf002';

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(VAssignment));

    /// <summary>Data value (Java <c>m_value</c>).</summary>
    private object? m_value;

    /// <summary>Statement to read the assignment (Java <c>m_pstmt</c>).</summary>
    private SqlStatement? m_pstmt;

    /// <summary>The text field (Java <c>m_text</c>).</summary>
    private CTextField? m_text = new(VLookup.DISPLAY_LENGTH);

    /// <summary>The button that opens the dialog (Java <c>m_button</c>).</summary>
    private CButton? m_button = new();

    /// <summary>The popup menu (Java <c>popupMenu</c>).</summary>
    private readonly ContextMenuStrip m_popupMenu = new();

#pragma warning disable CS0414 // Filled in the constructor but never read again, exactly as in Java.
    /// <summary>The "InfoResource" menu item (Java <c>menuEditor</c>).</summary>
    private CMenuItem? m_menuEditor;
#pragma warning restore CS0414

    /// <summary>Whether the editor is read-write (Java <c>m_readWrite</c>).</summary>
    private bool m_readWrite;

    /// <summary>Whether the editor is mandatory (Java <c>m_mandatory</c>).</summary>
    private bool m_mandatory;

    /// <summary>The date format (Java <c>m_dateFormat</c>).</summary>
    private readonly SimpleDateFormat m_dateFormat = DisplayType.GetDateFormat(DisplayType.DateTime);

    /// <summary>The quantity format (Java <c>m_qtyFormat</c>).</summary>
    private readonly DecimalFormat m_qtyFormat = DisplayType.GetNumberFormat(DisplayType.Quantity);

    /// <summary>The grid field (Java <c>m_mField</c>).</summary>
    private GridField? m_mField;

    /// <summary>Registered vetoable-change listeners (replaces Java's <c>VetoableChangeSupport</c>).</summary>
    private readonly List<IVetoableChangeListener> m_vetoableChangeListeners = new();

    /// <summary>The preferred size computed at construction (Java's <c>setPreferredSize</c>).</summary>
    private Size m_preferredSize = Size.Empty;

    /// <summary>Creates the editor for the IDE (Java <c>VAssignment()</c>).</summary>
    public VAssignment()
        : this(false, false, true)
    {
    }	//	VAssigment

    /// <summary>
    /// Creates the resource-assignment editor (Java <c>VAssignment(boolean, boolean, boolean)</c>).
    /// </summary>
    /// <param name="mandatory">whether the field is mandatory.</param>
    /// <param name="isReadOnly">whether the field is read-only.</param>
    /// <param name="isUpdateable">whether the field is updateable.</param>
    public VAssignment(bool mandatory, bool isReadOnly, bool isUpdateable)
    {
        var text = m_text!;
        var button = m_button!;

        //	Java: LookAndFeel.installBorder(this, "TextField.border").
        BorderSupport.Apply(this, BorderFactory.CreateLineBorder(SystemColors.ControlDark));

        //	Size.
        text.SetBorder(null);
        var textSize = text.GetPreferredSize(Size.Empty);
        m_preferredSize = textSize;		//	causes r/o to be the same length
        var height = textSize.Height;

        //	***	Text	***
        text.ReadOnly = true;			//	Java: setEditable(false)
        text.TabStop = false;			//	Java: setFocusable(false)
        text.TextAlign = HorizontalAlignment.Left;	//	Java: setHorizontalAlignment(JTextField.LEADING)
        //	Background.
        SetMandatory(mandatory);

        //	***	Button	***
        button.Image = AIcon.GetIcon(AssignmentGlyph, 10);
        button.Padding = Padding.Empty;	//	Java: setMargin(new Insets(0, 0, 0, 0))
        button.Size = new Size(height, height);
        button.TabStop = true;		//	Java: setFocusable(true)
        button.Click += (_, _) => ActionPerformed(null, button);

        //	Preferred Size.
        m_preferredSize = GetPreferredSize(Size.Empty);		//	causes r/o to be the same length

        //	ReadWrite.
        SetReadWrite(!isReadOnly && isUpdateable);

        //	Popup.
        text.MouseClick += new VAssignment_mouseAdapter(this).MouseClicked;
        var menuEditor = new CMenuItem(Msg.GetMsg(Env.GetCtx(), "InfoResource"))
        {
            Image = AIcon.GetIcon(ZoomGlyph),
        };
        m_menuEditor = menuEditor;
        //	Java: menuEditor.addActionListener(this) — a ToolStripMenuItem is not a Control, so the item's click calls the
        //	handler with a null source (see the type remarks).
        menuEditor.Click += (_, _) => ActionPerformed(menuEditor.Text, null);
        _ = m_popupMenu.Items.Add(menuEditor);

        //	Layout (Java: this.add(m_text, BorderLayout.CENTER); this.add(m_button, BorderLayout.EAST)).
        Controls.Add(text);
        text.Dock = DockStyle.Fill;
        Controls.Add(button);
        button.Dock = DockStyle.Right;
    }	//	VAssignment

    /// <summary>The preferred size computed at construction (Java's <c>setPreferredSize</c>).</summary>
    /// <param name="proposedSize">the proposed size.</param>
    /// <returns>the preferred size.</returns>
    public override Size GetPreferredSize(Size proposedSize)
        => m_preferredSize == Size.Empty ? base.GetPreferredSize(proposedSize) : m_preferredSize;

    /// <summary>
    /// Mouse listener of the text field (Java <c>VAssignment_mouseAdapter</c>): a double click starts the dialog, a right
    /// click shows the popup.
    /// </summary>
    /// <remarks>A nested class is kept exactly as in Java; the WinForms event carries the source control and the
    /// coordinates, so <c>SwingUtilities.isRightMouseButton</c> is <see cref="MouseEventArgs.Button"/> and
    /// <c>popupMenu.show(Component, x, y)</c> is <see cref="ContextMenuStrip.Show(Control?,int,int)"/>.</remarks>
    private sealed class VAssignment_mouseAdapter
    {
        /// <summary>The editor this adapter serves (Java <c>adaptee</c>).</summary>
        private readonly VAssignment m_adaptee;

        /// <summary>Creates the adapter (Java <c>VAssignment_mouseAdapter(VAssignment)</c>).</summary>
        /// <param name="adaptee">the editor.</param>
        public VAssignment_mouseAdapter(VAssignment adaptee) => m_adaptee = adaptee;

        /// <summary>Handles the click (Java <c>mouseClicked</c>).</summary>
        /// <param name="sender">the text field.</param>
        /// <param name="e">the mouse event.</param>
        public void MouseClicked(object? sender, MouseEventArgs e)
        {
            //	Double Click.
            if (e.Clicks > 1)
            {
                m_adaptee.ActionPerformed("Mouse", sender as Control);
            }

            //	popup menu.
            if (e.Button == MouseButtons.Right)
            {
                m_adaptee.m_popupMenu.Show(sender as Control ?? m_adaptee, e.Location);
            }
        }	//	mouse Clicked
    }	//	VAssignment_mouseAdapter

    /// <summary>
    /// Releases the resources (Java <c>dispose</c>): closes the statement and clears the controls.
    /// </summary>
    /// <param name="disposing">whether managed resources are being released.</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            try
            {
                m_pstmt?.Dispose();
            }
            catch (Exception e)
            {
                log.Log(LogLevel.Severe, "VAssignment.dispose", e);
            }

            m_pstmt = null;
            m_text = null;
            m_button = null;
        }

        base.Dispose(disposing);
    }	//	dispose

    /// <summary>Sets the mandatory state (Java <c>setMandatory</c>).</summary>
    /// <param name="mandatory">whether the field is mandatory.</param>
    public void SetMandatory(bool mandatory)
    {
        m_mandatory = mandatory;
        m_button?.SetMandatory(mandatory);
        SetBackground(false);
    }	//	setMandatory

    /// <summary>Whether the field is mandatory (Java <c>isMandatory</c>).</summary>
    /// <returns>the state.</returns>
    public bool IsMandatory() => m_mandatory;

    /// <summary>Sets the read-write state (Java <c>setReadWrite</c>).</summary>
    /// <param name="readWrite">whether the field accepts input.</param>
    public void SetReadWrite(bool readWrite)
    {
        m_readWrite = readWrite;
        m_button?.SetReadWrite(readWrite);
        SetBackground(false);
    }	//	setReadWrite

    /// <summary>Whether the field accepts input (Java <c>isReadWrite</c>).</summary>
    /// <returns>the state.</returns>
    public bool IsReadWrite() => m_readWrite;

    /// <summary>Sets the foreground colour (Java <c>setForeground</c>).</summary>
    /// <param name="color">the colour.</param>
    public void SetForeground(Color color)
    {
        if (m_text is not null)
        {
            m_text.ForeColor = color;
        }
    }	//	SetForeground

    /// <summary>Sets the background from the field state (Java <c>setBackground(boolean)</c>).</summary>
    /// <param name="error">whether the field has an error.</param>
    public void SetBackground(bool error)
    {
        if (error)
        {
            SetBackground(AdempierePLAF.GetFieldBackground_Error());
        }
        else if (!m_readWrite)
        {
            SetBackground(AdempierePLAF.GetFieldBackground_Inactive());
        }
        else if (m_mandatory)
        {
            SetBackground(AdempierePLAF.GetFieldBackground_Mandatory());
        }
        else
        {
            SetBackground(AdempierePLAF.GetInfoBackground());
        }
    }	//	setBackground

    /// <summary>Sets the text field background (Java <c>setBackground(Color)</c>).</summary>
    /// <param name="color">the colour.</param>
    public void SetBackground(Color color)
    {
        if (m_text is not null)
        {
            m_text.BackColor = color;
        }
    }	//	setBackground

    /// <summary>Requests the focus (Java <c>requestFocus</c>).</summary>
    public void RequestFocus() => _ = m_text?.Focus();

    /// <summary>
    /// Sets (looks up) the value (Java <c>setValue</c>): the assignment id is resolved to "resource date qty uom".
    /// </summary>
    /// <remarks>
    /// Java's <c>if (value == m_value)</c> compares references; the port keeps <see cref="object.ReferenceEquals"/> for
    /// parity. Boxed <see cref="int"/> values are not interned in .NET, so the short-circuit Java's <c>Integer</c> cache
    /// produced for small ids does not occur here: an equal id is re-read from the database (a visible no-op, not a
    /// correctness change).
    /// </remarks>
    /// <param name="value">the <c>S_ResourceAssignment_ID</c>.</param>
    public void SetValue(object? value)
    {
        if (ReferenceEquals(value, m_value))
        {
            return;
        }

        m_value = value;
        var S_ResourceAssignment_ID = value is int id ? id : 0;
        //	Set Empty.
        if (S_ResourceAssignment_ID == 0)
        {
            if (m_text is not null)
            {
                m_text.Text = string.Empty;
            }

            return;
        }

        //	Statement (recreated per id: the ported statement binds its parameter on creation — see the type remarks).
        try
        {
            m_pstmt?.Dispose();
            var statement = DB.PrepareStatement(
                "SELECT r.Name,ra.AssignDateFrom,ra.Qty,uom.UOMSymbol "
                + "FROM S_ResourceAssignment ra, S_Resource r, S_ResourceType rt, C_UOM uom "
                + "WHERE ra.S_ResourceAssignment_ID=?"
                + " AND ra.S_Resource_ID=r.S_Resource_ID"
                + " AND r.S_ResourceType_ID=rt.S_ResourceType_ID"
                + " and rt.C_UOM_ID=uom.C_UOM_ID",
                new object?[] { S_ResourceAssignment_ID }, null);
            m_pstmt = statement;
            //
            using var rs = statement.ExecuteReader();
            if (rs.Read())
            {
                var sb = new System.Text.StringBuilder(JdbcRead.GetString(rs, 0) ?? string.Empty);
                _ = sb.Append(' ').Append(m_dateFormat.Format(JdbcRead.GetTimestamp(rs, 1) ?? DateTime.MinValue))
                    .Append(' ').Append(m_qtyFormat.Format(JdbcRead.GetDecimal(rs, 2) ?? 0m))
                    .Append(' ').Append((JdbcRead.GetString(rs, 3) ?? string.Empty).Trim());
                if (m_text is not null)
                {
                    m_text.Text = sb.ToString();
                }
            }
            else if (m_text is not null)
            {
                m_text.Text = "<" + S_ResourceAssignment_ID + ">";
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, string.Empty, e);
        }
    }	//	setValue

    /// <summary>Returns the value (Java <c>getValue</c>).</summary>
    /// <returns>the <c>S_ResourceAssignment_ID</c>.</returns>
    public object? GetValue() => m_value;

    /// <summary>Returns the displayed text (Java <c>getDisplay</c>).</summary>
    /// <returns>the text.</returns>
    public string GetDisplay() => m_text?.Text ?? string.Empty;

    /// <summary>Sets the grid field and registers the change-log menu (Java <c>setField</c>).</summary>
    /// <param name="mField">the field.</param>
    public void SetField(GridField mField)
    {
        m_mField = mField;
        if (m_mField is not null)
        {
            _ = RecordInfo.AddMenu((_, _) => ActionPerformed(RecordInfo.CHANGE_LOG_COMMAND, null), m_popupMenu);
        }
    }	//	setField

    /// <summary>Gets the grid field (Java <c>getField</c>).</summary>
    /// <returns>the field, or <see langword="null"/>.</returns>
    public GridField? GetField() => m_mField;

    /// <summary>
    /// Empty in Java too (the Java body only holds a commented-out <c>m_text.addActionListener</c>): the value is dispatched
    /// through the vetoable-change listeners instead of an action event.
    /// </summary>
    /// <param name="listener">the listener.</param>
    public void AddActionListener(EventHandler listener)
    {
        _ = listener;
    }   //  addActionListener

    /// <summary>
    /// Handles the button, the popup and the change-log command (Java <c>actionPerformed</c>): starts
    /// <see cref="VAssignmentDialog"/> (existing assignment) or the resource schedule (new assignment) and reports the id.
    /// </summary>
    /// <param name="actionCommand">the action command, or <see langword="null"/> for the button/text field.</param>
    /// <param name="source">the control that raised the action (Java <c>e.getSource()</c>).</param>
    public void ActionPerformed(string? actionCommand, Control? source)
    {
        _ = source;
        if (string.Equals(actionCommand, RecordInfo.CHANGE_LOG_COMMAND, StringComparison.Ordinal))
        {
            if (m_mField is not null)
            {
                RecordInfo.Start(m_mField);
            }

            return;
        }

        var button = m_button;
        if (button is null || !button.Enabled)
        {
            return;
        }

        button.Enabled = false;
        //
        var S_ResourceAssignment_ID = GetValue() is int oldValue ? oldValue : 0;
        MResourceAssignment? ma = new MResourceAssignment(Env.GetCtx(), S_ResourceAssignment_ID, null);

        //	Start VAssignment Dialog.
        if (S_ResourceAssignment_ID != 0)
        {
            using var vad = new VAssignmentDialog(FindForm(), ma, true, true);
            _ = vad.ShowDialog();
            ma = vad.GetMResourceAssignment();
        }
        //	Start InfoSchedule directly.
        else
        {
            using var infoSchedule = new InfoSchedule(FindForm(), ma, true);
            _ = infoSchedule.ShowDialog();
            ma = infoSchedule.GetMResourceAssignment();
        }

        //	Set Value.
        if (ma is not null && ma.S_ResourceAssignment_ID != 0)
        {
            SetValue(ma.S_ResourceAssignment_ID);
            try
            {
                FireVetoableChange(Name, new object(), GetValue());
            }
            catch (PropertyVetoException pve)
            {
                log.Log(LogLevel.Severe, string.Empty, pve);
            }
        }

        button.Enabled = true;
        RequestFocus();
    }	//	actionPerformed

    /// <summary>Reacts to a field property change (Java <c>propertyChange</c>).</summary>
    /// <param name="evt">the property-change event.</param>
    public void PropertyChange(PropertyChangeEvent evt)
    {
        if (string.Equals(evt.PropertyName, GridField.PROPERTY, StringComparison.Ordinal))
        {
            SetValue(evt.NewValue);
        }
    }   //  propertyChange

    /// <summary>
    /// Empty in Java too (a leftover <c>TODO</c>): the assignment editor dispatches the value instead of publishing it.
    /// </summary>
    /// <param name="listener">the listener.</param>
    public void AddValueChangeListener(ValueChangeListener listener)
    {
        _ = listener;
    }

    /// <summary>Registers a vetoable-change listener.</summary>
    /// <param name="listener">the listener.</param>
    public void AddVetoableChangeListener(IVetoableChangeListener listener) => m_vetoableChangeListeners.Add(listener);

    /// <summary>Removes a vetoable-change listener.</summary>
    /// <param name="listener">the listener.</param>
    public void RemoveVetoableChangeListener(IVetoableChangeListener listener)
        => _ = m_vetoableChangeListeners.Remove(listener);

    /// <summary>Gets the control name (Java <c>getName</c>).</summary>
    /// <returns>the name.</returns>
    public string GetName() => Name;

    /// <summary>Sets the control name (Java <c>setName</c>).</summary>
    /// <param name="columnName">the column name.</param>
    public void SetName(string? columnName) => Name = columnName ?? string.Empty;

    /// <summary>Sets the font (Java <c>setFont</c>, required by <see cref="VEditor"/>); forwards it to the text field.</summary>
    /// <param name="font">the font.</param>
    public void SetFont(Font font)
    {
        base.Font = font;
        if (m_text is not null)
        {
            m_text.Font = font;
        }
    }

    /// <summary>Sets the border (Java inherits <c>JComponent.setBorder</c>; required by <see cref="VEditor"/>).</summary>
    /// <param name="border">the border, or <see langword="null"/> to remove it.</param>
    public new void SetBorder(Border? border) => BorderSupport.Apply(this, border);

    /// <summary>
    /// Raises the vetoable-change event (Java <c>fireVetoableChange</c>).
    /// </summary>
    /// <param name="propertyName">the property name.</param>
    /// <param name="oldValue">the old value.</param>
    /// <param name="newValue">the new value.</param>
    private void FireVetoableChange(string propertyName, object? oldValue, object? newValue)
    {
        var evt = new PropertyChangeEvent(this, propertyName, oldValue, newValue);
        foreach (var listener in m_vetoableChangeListeners)
        {
            listener.VetoableChange(evt);
        }
    }
}	//	VAssignment
