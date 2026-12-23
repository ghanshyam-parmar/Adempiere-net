using Adempiere.Exceptions;
using Adempiere.Plaf;
using Compiere.Apps;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Grid.Ed;

/// <summary>
/// Date editor: a right-aligned date text field with a calendar button, the display-type date format and the
/// single-row/table-cell editor contract. The value is maintained as a <see cref="DateTime"/> (Java keeps a
/// <c>java.sql.Timestamp</c>). Port of <c>org.compiere.grid.ed.VDate</c> (693 Java lines).
/// </summary>
/// <remarks>
/// <para>Java extends <c>JComponent</c> and implements <c>VEditor</c>, <c>ActionListener</c>, <c>KeyListener</c> and
/// <c>FocusListener</c>. The port extends the ported <see cref="CPanel"/> (a WinForms composite control must be a
/// <see cref="Control"/>, and <see cref="CPanel"/> is the port's <c>JComponent</c> stand-in with the same border
/// field/paint idiom â€” the mapping <c>VNumber</c>, the sibling editor, uses) and implements <see cref="VEditor"/> â€” which
/// already extends <see cref="CEditor"/>. Every Java field, constructor, method and the nested mouse adapter is carried
/// over.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JComponent</c> â†’ <see cref="CPanel"/>; <c>this.setLayout(new BorderLayout())</c> has no WinForms counterpart as
/// a value, so the arrangement is expressed with docking: the text field is <see cref="DockStyle.Fill"/> (Java
/// <c>BorderLayout.CENTER</c>) and the button is <see cref="DockStyle.Right"/> (Java <c>BorderLayout.EAST</c>), added in
/// Java's order (Fill first) so the right-docked button keeps its edge space.</item>
/// <item><c>LookAndFeel.installBorder(this, "TextField.border")</c> has no counterpart: the ported <see cref="LookAndFeel"/>
/// installs no borders (it keeps only the data half of a look-and-feel) and the port's UI-default table carries a text-field
/// border only in the Contrast theme (as a <see cref="Pen"/>). The port therefore keeps the inner
/// <see cref="CTextField"/>'s native field border as the editor's frame instead of moving the border from the text field to
/// the composite, which is the same single-border result Java's two calls produced.</item>
/// <item><c>JTextField</c> â†’ the ported <see cref="CTextField"/>; <c>getText</c>/<c>setText</c> â†’ <see cref="Control.Text"/>;
/// <c>setHorizontalAlignment(JTextField.TRAILING)</c> â†’ <see cref="TextBox.TextAlign"/> =
/// <see cref="HorizontalAlignment.Right"/>; <c>setColumns(20)</c> â†’ <see cref="CTextField.SetColumns"/>;
/// <c>setFocusable(false)</c> â†’ <see cref="Control.TabStop"/> = <see langword="false"/> (WinForms has no
/// <c>Focusable</c> property); <c>setMinimumSize</c> â†’ <see cref="Control.MinimumSize"/>, <see cref="Size"/> replaces
/// <c>Dimension</c>. <c>setPreferredSize(...)</c> has no counterpart â€” a <see cref="Control"/>'s
/// <see cref="Control.PreferredSize"/> is <b>read-only</b> â€” so this class keeps the Java preferred size in
/// <c>m_preferredSize</c> and returns it from its <see cref="GetPreferredSize"/> override (the size a WinForms parent layout
/// asks for), while the same value becomes <see cref="Control.MinimumSize"/> (Java's second
/// <c>setPreferredSize(getPreferredSize())</c> call).</item>
/// <item><c>JButton</c> â†’ the ported <see cref="CButton"/>; <c>setIcon(Env.getImageIcon("Calendar10.gif"))</c> â†’
/// <see cref="Control.Image"/> from <see cref="AIcon"/> (the port ships no GIF resources, so the calendar glyph is a Font
/// Awesome code point declared here â€” the same substitution <see cref="ValuePreference"/>, <see cref="RecordInfo"/> and
/// <c>VNumber</c> use); <c>setMargin(new Insets(0,0,0,0))</c> â†’ <see cref="Control.Padding"/> = an empty
/// <see cref="Padding"/>; <c>setPreferredSize(new Dimension(h,h))</c> â†’ <see cref="Control.Size"/>/<see cref="Control.Width"/>.</item>
/// <item><c>addKeyListener(this)</c> â†’ the <see cref="Control.KeyDown"/>/<see cref="Control.KeyUp"/>/
/// <see cref="Control.KeyPress"/> events calling <see cref="KeyPressed"/>/<see cref="KeyReleased"/>/
/// <see cref="KeyTyped"/>; <c>addFocusListener(this)</c> â†’ the <see cref="Control.Enter"/>/<see cref="Control.Leave"/>
/// events calling <see cref="FocusGained"/>/<see cref="FocusLost"/>. There is no WinForms <c>FocusEvent</c>, so those two
/// take <see cref="EventArgs"/>; Java's <c>FocusEvent.isTemporary()</c> ("did not get focus first") has no counterpart, so
/// the check is documented and treated as not-temporary.</item>
/// <item><c>setCaret(new VOvrCaret())</c> â†’ <see cref="VOvrCaret.Install"/><c>(TextBoxBase)</c>. A WinForms text box draws
/// its own native caret and exposes no way to hide it, so the overwrite bracket is painted <i>in addition</i> to the native
/// caret (documented gap of <see cref="VOvrCaret"/>).</item>
/// <item><c>setDocument(Document)</c> is kept with an <see cref="object"/> parameter for signature parity; the ported
/// <see cref="CTextField"/> has no document model (a <see cref="TextBox"/> owns its text buffer â€” see that class's
/// remarks).</item>
/// <item><c>SimpleDateFormat</c> â†’ the ported <see cref="SimpleDateFormat"/> (its formatting method is
/// <see cref="SimpleDateFormat.Format(DateTime)"/>, its parsing method throws <see cref="FormatException"/> where Java threw
/// <c>ParseException</c>); <c>DisplayType.getDateFormat(...)</c> â†’ <see cref="DisplayType.GetDateFormat(int)"/>;
/// <c>DisplayType.getDateFormat_JDBC()</c> â†’ <see cref="DisplayType.GetDateFormat_Jdbc"/>.</item>
/// <item><c>java.sql.Timestamp</c>/<c>java.util.Date</c> â†’ <see cref="DateTime"/> (nullable where Java returns
/// <see langword="null"/>); <c>Timestamp.compareTo(new Timestamp(-1)) == 0</c> â†’ equality with
/// <see cref="ClearSentinel"/>, which is Java's <c>new Timestamp(-1)</c> (the epoch minus one millisecond).</item>
/// <item><c>ActionListener.actionPerformed(ActionEvent)</c> â†’ <see cref="ActionPerformed"/><c>(string?, Control?)</c>:
/// WinForms events carry neither an action command nor a source, so both become parameters and the Java
/// <c>e.getSource() == m_button</c> test is <see cref="object.ReferenceEquals"/> against the button.
/// <c>this.addActionListener(this)</c> (on the button) â†’ the button's <see cref="Control.Click"/> handler.</item>
/// <item><c>EventListenerList</c> + commented-out <c>fireActionPerformed</c> â†’ an explicit <see cref="List{T}"/> of
/// <see cref="EventHandler"/> (Java's method is commented out, but <c>addActionListener</c> also registers the listener on
/// the text field: a Swing text field fires its action on ENTER, so the port raises those listeners from the text field's
/// ENTER key).</item>
/// <item><c>VetoableChangeSupport</c>/<c>fireVetoableChange</c> (Java bean support) â†’ an explicit <see cref="List{T}"/> of
/// <see cref="IVetoableChangeListener"/> raised through the ported <see cref="PropertyChangeEvent"/>, the same idiom
/// <c>VCheckBox</c> and <c>VNumber</c> use; a listener may still reject the change with
/// <see cref="PropertyVetoException"/>.</item>
/// <item><c>JPopupMenu</c> â†’ <see cref="ContextMenuStrip"/>; the Java inner class <c>VDate_mouseAdapter</c> (a
/// <c>MouseAdapter</c>) becomes the nested <c>VDate_mouseAdapter</c> subscribed to <see cref="Control.MouseClick"/> (of the
/// text field, as in Java); <c>SwingUtilities.isRightMouseButton(e)</c> â†’ <c>e.Button == MouseButtons.Right</c>;
/// <c>popupMenu.show(Component, x, y)</c> â†’ <see cref="ContextMenuStrip.Show(Control, Point)"/>.</item>
/// <item><c>setEnabled(boolean)</c> â†’ a <see cref="SetEnabled"/> method (WinForms' <see cref="Control.Enabled"/> is not
/// virtual), which forwards to the text field and the button and restores the button's read-write state, exactly as
/// Java does.</item>
/// <item><c>setBackground(Color)</c>/<c>setBackground(boolean)</c>/<c>setForeground(Color)</c> â†’
/// <see cref="SetBackground(Color)"/>/<see cref="SetBackground(bool)"/>/<see cref="SetForeground"/> methods forwarding to
/// the inner text field (Java's overrides do the same; the port does not override
/// <see cref="Control.BackColor"/>/<see cref="Control.ForeColor"/>, the same choice <c>VNumber</c> makes).</item>
/// <item><c>dispose()</c> (Java nulls <c>m_text</c>, <c>m_button</c> and <c>m_mField</c>) â†’ a
/// <see cref="Control.Dispose(bool)"/> override that clears the same fields before the base disposal, so
/// <see cref="GetValue"/> reports <see langword="null"/> after disposal exactly as it does in Java.</item>
/// <item><c>ValuePreference.addMenu</c>/<c>RecordInfo.addMenu</c> take the ported
/// <see cref="AppsAction.ActionListenerHandler"/> instead of an <c>ActionListener</c>; <c>ValuePreference.start</c> â†’
/// <see cref="ValuePreference.Start(GridField, object?, string?)"/>.</item>
/// <item><c>serialVersionUID</c> â†’ <see cref="SerialVersionUid"/> (there is no Java serialization in .NET); a
/// <see cref="CLogger"/> instance keeps Java's <c>log</c>.</item>
/// </list>
/// <para><b>Absent dependencies â€” documented gaps, not faked.</b> Two <c>org.compiere.grid.ed</c> classes that Java's date
/// editor calls are not ported; nothing of them is re-implemented as a public type here:</para>
/// <list type="bullet">
/// <item><c>MDocDate</c> (a <c>PlainDocument</c> date-input filter). <see cref="SetFormat"/> installs it in Java with
/// <c>m_text.setDocument(new MDocDate(displayType, m_format, m_text, m_title))</c>; the ported text field has no document
/// model, so the format is only used for the format/parse cycle of <see cref="SetValue"/> and
/// <see cref="GetTimestamp"/> â€” typed text is not filtered and an unparseable entry simply yields
/// <see langword="null"/>, which is the value Java's own parse fallback produces.</item>
/// <item><c>Calendar</c> (the month-grid popup dialog, 903 Java lines). <see cref="StartCalendar"/> keeps Java's whole
/// contract â€” the frame lookup, the modal call, the "cancelled â†’ original value" and "cleared â†’ null" outcomes â€” and shows
/// the port-only nested <c>VDateCalendarDialog</c>, whose <see cref="DateTimePicker"/> is the established WinForms date
/// control of the port (<c>VPanel</c>, <c>MiniCellEditor</c>). The Swing month grid, the year spinner and the AM/PM switch
/// are replaced by the picker's own calendar drop-down; the dialog reproduces Java's normalisation (date only for
/// <see cref="DisplayType.Date"/>, time-of-day on 1970-01-01 for <see cref="DisplayType.Time"/>, seconds truncated) and its
/// OK/Cancel/Clear outcomes.</item>
/// </list>
/// </remarks>
public class VDate : CPanel, VEditor
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 5265412413586160999L;

    /// <summary>
    /// The Font Awesome <c>fa-calendar-days</c> code point used in place of the Java <c>images/Calendar10.gif</c> resource
    /// (port-only constant; <see cref="AIcon"/> declares no calendar glyph and is not modified).
    /// </summary>
    private const char CalendarGlyph = '\uf073';

    /// <summary>
    /// Java's "clear" sentinel, <c>new Timestamp(-1)</c>: the epoch minus one millisecond. The calendar dialog returns it
    /// when the Clear button is pressed and <see cref="StartCalendar"/> turns it into <see langword="null"/> (a cleared
    /// field), exactly as Java's <c>Calendar.getTimestamp</c> and <c>VDate.startCalendar</c> do.
    /// </summary>
    private static readonly DateTime ClearSentinel = DateTime.UnixEpoch.AddMilliseconds(-1);

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(VDate));

    /// <summary>
    /// Mouse listener that opens the popup menu on a right click. Port of the Java inner class
    /// <c>VDate_mouseAdapter</c> (a <c>MouseAdapter</c>).
    /// </summary>
    private sealed class VDate_mouseAdapter
    {
        /// <summary>Creates the adapter for a date editor (Java <c>VDate_mouseAdapter(VDate)</c>).</summary>
        /// <param name="adaptee">the date editor.</param>
        public VDate_mouseAdapter(VDate adaptee) => m_adaptee = adaptee;

        /// <summary>The editor the adapter works for (Java <c>adaptee</c>).</summary>
        private readonly VDate m_adaptee;

        /// <summary>
        /// Shows the popup menu for a right-button click (Java <c>mouseClicked(MouseEvent)</c>).
        /// </summary>
        /// <param name="sender">the event source (the text field), or <see langword="null"/>.</param>
        /// <param name="e">the mouse event.</param>
        public void MouseClicked(object? sender, MouseEventArgs e)
        {
            //	Java: if (SwingUtilities.isRightMouseButton(e)).
            if (e.Button != MouseButtons.Right)
            {
                return;
            }

            //	Java: adaptee.popupMenu.show((Component)e.getSource(), e.getX(), e.getY()).
            var source = sender as Control ?? m_adaptee;
            m_adaptee.popupMenu.Show(source, e.Location);
        }
    }

    /// <summary>The column name, used as the vetoed property name (Java <c>m_columnName</c>).</summary>
    private readonly string m_columnName;

    /// <summary>Display type (Java <c>m_displayType</c>, <c>protected</c> as in Java; the default is <see cref="DisplayType.Date"/>).</summary>
    protected int m_displayType = DisplayType.Date;

    /// <summary>The title shown by the calendar dialog (Java <c>m_title</c>).</summary>
    private readonly string? m_title;

    /// <summary>Guards re-entrancy while a focus loss is committing the value (Java <c>m_setting</c>).</summary>
    private bool m_setting;

    /// <summary>The text last set from the value, used as the veto event's old value (Java <c>m_oldText</c>).</summary>
    private string m_oldText = string.Empty;

    /// <summary>The text the editor started with, restored by ESC (Java <c>m_initialText</c>).</summary>
    private string m_initialText = string.Empty;

    /// <summary>
    /// The date format of the display type (Java <c>m_format</c>; assigned by <see cref="SetFormat"/>, which the constructors
    /// always call â€” the initializer mirrors Java's <c>DisplayType.Date</c> default while satisfying the nullable analysis).
    /// </summary>
    private SimpleDateFormat m_format = DisplayType.GetDateFormat(DisplayType.Date);

    /// <summary>Whether the editor is read-write (Java <c>m_readWrite</c>).</summary>
    private bool m_readWrite;

    /// <summary>Whether a value is required (Java <c>m_mandatory</c>).</summary>
    private bool m_mandatory;

    /// <summary>The text field (Java <c>m_text</c>; cleared by <see cref="Dispose(bool)"/> as in Java).</summary>
    private CTextField? m_text = new CTextField(12);

    /// <summary>The document filter of the field (Java <c>m_text.setDocument(new MDocDate(...))</c>).</summary>
    private MDocDate? m_docDate;

    /// <summary>The calendar button (Java <c>m_button</c>; cleared by <see cref="Dispose(bool)"/> as in Java).</summary>
    private CButton? m_button = new CButton();

    /// <summary>A holder for the value at some point in the past, used for comparison (Java <c>m_oldValue</c>).</summary>
    private object? m_oldValue;

    /// <summary>Popup menu with the preference and record-info entries (Java <c>popupMenu</c>, a <c>JPopupMenu</c>).</summary>
    private readonly ContextMenuStrip popupMenu = new();

    /// <summary>The field this editor shows, or <see langword="null"/> (Java <c>m_mField</c>).</summary>
    private GridField? m_mField;

    /// <summary>Registered vetoable-change listeners (replaces Java's inherited <c>VetoableChangeSupport</c>).</summary>
    private readonly List<IVetoableChangeListener> m_vetoableChangeListeners = new();

    /// <summary>Registered action listeners (replaces Java's inherited <c>EventListenerList</c> entries).</summary>
    private readonly List<EventHandler> m_actionListeners = new();

    /// <summary>The preferred size computed at construction, or <see cref="Size.Empty"/> (Java's <c>setPreferredSize</c>).</summary>
    private Size m_preferredSize = Size.Empty;

    /// <summary>
    /// Returns the size computed at construction (Java's <c>setPreferredSize</c>); an unset value falls back to the normal
    /// computation.
    /// </summary>
    /// <param name="proposedSize">the proposed size.</param>
    /// <returns>the preferred size.</returns>
    public override Size GetPreferredSize(Size proposedSize)
        => m_preferredSize == Size.Empty ? base.GetPreferredSize(proposedSize) : m_preferredSize;

    /// <summary>Creates an IDE-bean date editor (Java <c>VDate()</c>).</summary>
    public VDate()
        : this(DisplayType.Date)
    {
    }

    /// <summary>Creates a date editor for a display type (Java <c>VDate(int)</c>).</summary>
    /// <param name="displayType">the display type (<see cref="DisplayType.Date"/>, <see cref="DisplayType.DateTime"/> or
    /// <see cref="DisplayType.Time"/>).</param>
    public VDate(int displayType)
        : this("Date", false, false, true, displayType, "Date")
    {
    }

    /// <summary>
    /// Creates a right-aligned date field (Java <c>VDate(String, boolean, boolean, boolean, int, String)</c>).
    /// </summary>
    /// <param name="columnName">the column name, used as the control name and as the vetoed property.</param>
    /// <param name="mandatory">whether a value is required.</param>
    /// <param name="isReadOnly">whether the field is read-only.</param>
    /// <param name="isUpdateable">whether the field is updateable.</param>
    /// <param name="displayType">the display type.</param>
    /// <param name="title">the title shown by the calendar dialog.</param>
    public VDate(string? columnName, bool mandatory, bool isReadOnly, bool isUpdateable,
        int displayType, string? title)
    {
        //	Java: super.setName(columnName).
        SetName(columnName);
        m_columnName = columnName ?? string.Empty;
        m_title = title;
        //
        //	Java: LookAndFeel.installBorder(this, "TextField.border") â€” no counterpart (see the type remarks).
        //	Java: this.setLayout(new BorderLayout()) â€” docking instead (see the type remarks).
        TabStop = false;
        var text = m_text!;

        //  Size â€” Java: setPreferredSize(m_text.getPreferredSize()); height = m_text.getPreferredSize().height;
        //  setMinimumSize(new Dimension(30, height)).
        var textSize = text.GetPreferredSize(Size.Empty);
        var height = textSize.Height;
        MinimumSize = new Size(30, height);

        //	***	Text	***
        //	Java: m_text.setBorder(null) â€” the port keeps the CTextField's native field border (see the type remarks).
        text.TextAlign = HorizontalAlignment.Right;
        //	Java: m_text.addActionListener(l) in addActionListener â€” a Swing text field fires its action on ENTER.
        text.KeyDown += OnTextEnterKey;
        if (m_displayType == DisplayType.Date)
        {
            text.Enter += OnTextEnter;
            text.Leave += OnTextLeave;
            text.KeyDown += OnTextKeyDown;
            text.KeyUp += OnTextKeyUp;
            text.KeyPress += OnTextKeyPress;
            //	Java: m_text.setCaret(new VOvrCaret()).
            new VOvrCaret().Install(text);
        }
        else if (m_displayType == DisplayType.DateTime)
        {
            text.SetColumns(20);
        }

        //	Background
        SetMandatory(mandatory);
        Controls.Add(text);
        text.Dock = DockStyle.Fill;
        //
        if (displayType == DisplayType.DateTime || displayType == DisplayType.Time)
        {
            m_displayType = displayType;	//	default = Date
        }

        SetFormat();

        //	***	Button	***
        var button = m_button!;
        //	Icon at the client's icon size (was 10 px, far smaller than the field row); Java's Calendar16.gif was 16 px.
        button.Image = AIcon.GetIcon(CalendarGlyph, AIcon.SmallIconSize);
        //	Java: setMargin(new Insets(0,0,0,0)); setPreferredSize(new Dimension(height, height)); setFocusable(false).
        button.Padding = new Padding(0);
        button.Size = new Size(height, height);
        button.Width = height;
        button.TabStop = false;
        button.Click += OnButtonClick;
        Controls.Add(button);
        button.Dock = DockStyle.Right;

        //	Preferred Size â€” Java: this.setPreferredSize(this.getPreferredSize()) ("causes r/o to be the same length").
        //	A WinForms Control's PreferredSize is read-only, so the computed value is stored and returned from the
        //	GetPreferredSize override (documented in the method remarks).
        m_preferredSize = new Size(textSize.Width + height, height);
        MinimumSize = m_preferredSize;

        //	ReadWrite
        if (isReadOnly || !isUpdateable)
        {
            SetReadWrite(false);
        }
        else
        {
            SetReadWrite(true);
        }

        text.MouseClick += new VDate_mouseAdapter(this).MouseClicked;
    }

    /// <summary>
    /// Disposes the editor and clears the members Java's <c>dispose()</c> nulls, so <see cref="GetValue"/> reports
    /// <see langword="null"/> afterwards as it does in Java (Java <c>dispose</c>).
    /// </summary>
    /// <param name="disposing"><see langword="true"/> when called from <see cref="Control.Dispose()"/>.</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            m_text = null;
            m_button = null;
            m_mField = null;
        }

        base.Dispose(disposing);
    }

    /// <summary>
    /// Sets the text field's document model (Java <c>setDocument(Document)</c>), the hook Java uses for its date-input
    /// filter.
    /// </summary>
    /// <param name="document">the document, or <see langword="null"/>.</param>
    /// <remarks>
    /// The ported <see cref="CTextField"/> has no document model (a <see cref="TextBox"/> owns its text buffer â€” see that
    /// class's remarks), so the argument is accepted for signature parity and is not installed; the date-input filter itself
    /// is the unported <c>MDocDate</c> (see the type remarks).
    /// </remarks>
    protected void SetDocument(object? document)
    {
        _ = document;
    }

    /// <summary>
    /// Sets the read-write state: the text field is only editable for <see cref="DisplayType.Date"/>, the button is hidden and
    /// disabled when read-only (Java <c>setReadWrite</c>).
    /// </summary>
    /// <param name="value">whether data can be entered.</param>
    public void SetReadWrite(bool value)
    {
        m_readWrite = value;
        var text = m_text!;
        var button = m_button!;
        //	editor
        if (m_displayType == DisplayType.Date)
        {
            text.SetReadWrite(value);	//	sets Background
        }
        else
        {
            text.ReadOnly = true;
            text.TabStop = false;
            SetBackground(false);
        }

        //	Don't show button if not ReadWrite
        if (button.Visible != value)
        {
            button.Visible = value;
        }

        if (button.Enabled != value)
        {
            button.Enabled = value;
        }
    }

    /// <summary>Whether the editor accepts input (Java <c>isReadWrite</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsReadWrite() => m_readWrite;

    /// <summary>Sets the mandatory state, which also sets the field background (Java <c>setMandatory</c>).</summary>
    /// <param name="mandatory">whether a value is required.</param>
    public void SetMandatory(bool mandatory)
    {
        m_mandatory = mandatory;
        m_text!.SetMandatory(mandatory);
        SetBackground(false);
    }

    /// <summary>Whether a value is required (Java <c>isMandatory</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsMandatory() => m_mandatory;

    /// <summary>
    /// Sets the field background according to the error, read-only and mandatory state (Java <c>setBackground(boolean)</c>).
    /// </summary>
    /// <param name="error">whether the value is in error.</param>
    public void SetBackground(bool error)
    {
        var text = m_text!;
        if (error)
        {
            text.BackColor = AdempierePLAF.GetFieldBackground_Error();
        }
        else if (!m_readWrite)
        {
            text.BackColor = AdempierePLAF.GetFieldBackground_Inactive();
        }
        else if (m_mandatory)
        {
            text.BackColor = AdempierePLAF.GetFieldBackground_Mandatory();
        }
        else
        {
            text.BackColor = AdempierePLAF.GetFieldBackground_Normal();
        }
    }

    /// <summary>Sets the field background colour (Java <c>setBackground(Color)</c>).</summary>
    /// <param name="bg">the colour.</param>
    public void SetBackground(Color bg) => m_text!.BackColor = bg;

    /// <summary>Sets the field foreground colour (Java <c>setForeground</c>).</summary>
    /// <param name="color">the colour.</param>
    public void SetForeground(Color color) => m_text!.ForeColor = color;

    /// <summary>
    /// (Re)creates the date format of the display type; required when the format or the locale changes (Java
    /// <c>setFormat</c>).
    /// </summary>
    /// <remarks>
    /// Java also installs its <c>MDocDate</c> document for <see cref="DisplayType.Date"/>
    /// (<c>m_text.setDocument(new MDocDate(m_displayType, m_format, m_text, m_title))</c>); that class is not ported and the
    /// ported text field has no document model, so only the format is set (see the type remarks).
    /// </remarks>
    public void SetFormat()
    {
        m_format = DisplayType.GetDateFormat(m_displayType);
        if (m_displayType == DisplayType.Date)
        {
            //	Java: m_text.setDocument(new MDocDate(m_displayType, m_format, m_text, m_title)); the ported text field has no document
            //	model, so the filter object is kept here and applied from KeyTyped. Java's empty-field branch inserts the typed character
            //	before the rest of today's date, which is also what this wiring produces.
            m_docDate = m_text is null ? null : new MDocDate(m_displayType, m_format, m_text, m_title);
        }
    }

    /// <summary>Requests the focus for the inner text field (Java <c>requestFocus</c>).</summary>
    public void RequestFocus() => _ = m_text!.Focus();

    /// <summary>
    /// Sets the editor to a value: a date is formatted with the display-type format, a string is parsed as JDBC date and then
    /// with the display format (Java <c>setValue</c>).
    /// </summary>
    /// <param name="value">the value: a <see cref="DateTime"/>/<see cref="DateTimeOffset"/> or a string to be parsed;
    /// <see langword="null"/> becomes the empty text.</param>
    public void SetValue(object? value)
    {
        Log.Finest("Value=" + value);
        m_oldText = string.Empty;
        if (value is null)
        {
            //	Nothing to do â€” the empty text stays.
        }
        else if (value is DateTime date)
        {
            m_oldText = m_format.Format(date);
        }
        else if (value is DateTimeOffset offset)
        {
            m_oldText = m_format.Format(offset.DateTime);
        }
        else
        {
            var strValue = value.ToString() ?? string.Empty;
            //	String values - most likely in YYYY-MM-DD	(JDBC format)
            try
            {
                var jdbcDate = DisplayType.GetDateFormat_Jdbc().Parse(strValue);
                m_oldText = m_format.Format(jdbcDate);		//	convert to display value
            }
            catch (FormatException)
            {
                //	Try local string format
                try
                {
                    var localDate = m_format.Parse(strValue);
                    m_oldText = m_format.Format(localDate);
                }
                catch (FormatException pe1)
                {
                    Log.Log(LogLevel.Severe, "setValue - " + pe1.Message);
                    m_oldText = string.Empty;
                }
            }
        }

        if (m_setting)
        {
            return;
        }

        m_text!.Text = m_oldText;
        m_initialText = m_oldText;
    }

    /// <summary>
    /// Receives property changes: a change of <see cref="Compiere.Model.GridField.PROPERTY"/> sets the new value (Java
    /// <c>propertyChange</c>).
    /// </summary>
    /// <param name="evt">the event.</param>
    public void PropertyChange(PropertyChangeEvent evt)
    {
        if (string.Equals(evt.PropertyName, Compiere.Model.GridField.PROPERTY, StringComparison.Ordinal))
        {
            SetValue(evt.NewValue);
        }
    }

    /// <summary>
    /// Returns the editor value as a timestamp: <see langword="null"/> for empty text or unparseable text, otherwise the
    /// parsed date (Java <c>getTimestamp</c>).
    /// </summary>
    /// <returns>the date and time, or <see langword="null"/>.</returns>
    public DateTime? GetTimestamp()
    {
        var text = m_text;
        if (text is null)
        {
            return null;
        }

        var value = text.Text;
        if (string.IsNullOrEmpty(value))
        {
            return null;
        }

        //
        DateTime? ts = null;
        try
        {
            ts = m_format.Parse(value);
        }
        catch (FormatException pe)
        {
            Log.Fine(pe.Message);
        }

        return ts;
    }

    /// <summary>Returns the editor value â€” the timestamp (Java <c>getValue</c>).</summary>
    /// <returns>the value, or <see langword="null"/>.</returns>
    public object? GetValue() => GetTimestamp();

    /// <summary>Returns the displayed text (Java <c>getDisplay</c>).</summary>
    /// <returns>the text.</returns>
    public string GetDisplay() => m_text!.Text;

    /// <summary>
    /// Action listener: the value-preference and record-info menu commands and the calendar button (Java
    /// <c>actionPerformed</c>).
    /// </summary>
    /// <param name="actionCommand">the Java action command, or <see langword="null"/> (a WinForms control has none).</param>
    /// <param name="source">the control that raised the action, or <see langword="null"/> for a menu item.</param>
    public void ActionPerformed(string? actionCommand, Control? source)
    {
        //  Preference
        if (string.Equals(actionCommand, ValuePreference.NAME, StringComparison.Ordinal))
        {
            if (MRole.GetDefault().IsShowPreference())
            {
                //	The menu entry only exists after setField, so the field is set here (Java would throw otherwise).
                ValuePreference.Start(m_mField!, GetValue(), GetDisplay());
            }

            return;
        }

        if (string.Equals(actionCommand, RecordInfo.CHANGE_LOG_COMMAND, StringComparison.Ordinal))
        {
            RecordInfo.Start(m_mField!);
            return;
        }

        if (ReferenceEquals(source, m_button))
        {
            var button = m_button!;
            var text = m_text!;
            button.Enabled = false;
            SetValue(StartCalendar(this, GetTimestamp(), m_format, m_displayType, m_title));
            try
            {
                FireVetoableChange(m_columnName, m_oldText, GetValue());
            }
            catch (PropertyVetoException)
            {
                //	Java swallows the veto as well.
            }

            button.Enabled = true;
            _ = text.Focus();
        }
    }

    /// <summary>
    /// Applies the date filter to a typed character (Java installed <c>MDocDate</c> as the text field's <c>DocumentFilter</c>;
    /// WinForms has no document model, so the filter runs here).
    /// </summary>
    /// <param name="e">the event.</param>
    public void KeyTyped(KeyPressEventArgs e)
    {
        if (m_docDate is null || m_text is null || e.Handled || char.IsControl(e.KeyChar))
        {
            return;
        }

        //	Java's DocumentFilter.replace(): remove the selection first, then insert the typed character.
        var current = m_text.Text ?? string.Empty;
        var caret = m_text.SelectionStart;
        if (m_text.SelectionLength > 0)
        {
            m_docDate.Remove(current, caret, m_text.SelectionLength, out var withoutSelection, out _);
            if (withoutSelection is not null)
            {
                current = withoutSelection;
            }
        }

        var outcome = m_docDate.InsertString(current, caret, e.KeyChar.ToString(), out var result, out var caretPosition);
        e.Handled = true;	//	the filter owns the insertion
        if (outcome == MDocDateResult.RejectedWithBeep)
        {
            System.Media.SystemSounds.Beep.Play();	//	Java: ADialog.beep()/Toolkit.beep()
        }

        if (result is not null && !string.Equals(result, m_text.Text, StringComparison.Ordinal))
        {
            m_text.Text = result;
        }

        if (result is not null)
        {
            m_text.SelectionStart = caretPosition >= 0
                ? Math.Clamp(caretPosition, 0, result.Length)
                : Math.Min(result.Length, caret + 1);
        }
    }

    /// <summary>Key pressed â€” empty, as in Java (Java <c>keyPressed</c>).</summary>
    /// <param name="e">the event.</param>
    public void KeyPressed(KeyEventArgs e)
    {
        _ = e;
    }

    /// <summary>Key released: ESC restores the initial text (Java <c>keyReleased</c>).</summary>
    /// <param name="e">the event.</param>
    public void KeyReleased(KeyEventArgs e)
    {
        Log.Finest("Key=" + e.KeyCode + " - " + (char)e.KeyValue + " -> " + m_text!.Text);
        //  ESC
        if (e.KeyCode == Keys.Escape)
        {
            m_text.Text = m_initialText;
        }
    }

    /// <summary>Focus gained â€” empty, as in Java (Java <c>focusGained</c>).</summary>
    /// <param name="e">the event.</param>
    public void FocusGained(EventArgs e)
    {
        _ = e;
    }

    /// <summary>
    /// Data binding to the grid controller: the value is reported to the vetoable-change listeners and then normalised
    /// (Java <c>focusLost</c>).
    /// </summary>
    /// <param name="e">the event.</param>
    /// <remarks>
    /// Java starts with <c>if (e.isTemporary()) return;</c> â€” a <c>FocusEvent</c> flag that says the focus was lost to a
    /// window deactivation. WinForms' <see cref="EventArgs"/> carries no such flag, so the check is not reproduced (further
    /// down after the vetoable change, where Java performs it).
    /// </remarks>
    public void FocusLost(EventArgs e)
    {
        _ = e;
        m_setting = true;
        try
        {
            var ts = GetTimestamp();		//	getValue
            if (ts is null)					//	format error - just indicate change
            {
                FireVetoableChange(m_columnName, m_oldText, null);
            }
            else
            {
                FireVetoableChange(m_columnName, m_oldText, ts);
            }
        }
        catch (PropertyVetoException)
        {
            //	Java swallows the veto as well.
        }

        m_setting = false;

        //  did not get Focus first â€” Java: if (e.isTemporary()) return (no WinForms counterpart, see the remarks).
        var text = m_text;
        if (text is null || text.Text is null)
        {
            return;
        }

        var value = GetValue();
        if (value is null && IsMandatory())
        {
            // teo_sarca [ 1660595 ] Date field: incorrect functionality on paste
            // setValue(startCalendar(this, getTimestamp(), m_format, m_displayType, m_title));
            var ts = StartCalendar(this, GetTimestamp(), m_format, m_displayType, m_title);
            if (ts is not null)
            {
                SetValue(ts);
            }
            else
            {
                SetValue(m_oldText);
            }
        }
        else
        {
            SetValue(value);
        }
    }

    /// <summary>
    /// Starts the calendar for an invalid entry and returns the selected date (Java
    /// <c>startCalendar(Container, Timestamp, SimpleDateFormat, int, String)</c>).
    /// </summary>
    /// <param name="jc">the component whose window owns the calendar.</param>
    /// <param name="value">the current value, or <see langword="null"/>.</param>
    /// <param name="format">the display format (Java does not use it either; kept for signature parity).</param>
    /// <param name="displayType">the display type.</param>
    /// <param name="title">the dialog title.</param>
    /// <returns>the selected date; the original <paramref name="value"/> when the dialog was cancelled, or
    /// <see langword="null"/> when it was cleared.</returns>
    /// <remarks>
    /// Java looks up the owner frame with <c>Env.getFrame(jc)</c>, creates the unported <c>Calendar</c> dialog, shows it with
    /// <c>AEnv.showCenterWindow(frame, cal)</c>, reads <c>cal.getTimestamp()</c> and maps <c>new Timestamp(-1)</c> to
    /// <see langword="null"/>. The port keeps that contract and shows the port-only <c>VDateCalendarDialog</c> (a
    /// <see cref="DateTimePicker"/> with OK/Cancel/Clear), made modal with <see cref="Form.ShowDialog()"/> so the method
    /// returns after the user's choice â€” Java's <c>showCenterWindow</c> blocked for the same reason (the dialog is modal).
    /// </remarks>
    public static DateTime? StartCalendar(Control? jc, DateTime? value,
        SimpleDateFormat? format, int displayType, string? title)
    {
        Log.Config("Date=" + value);
        _ = format;		//	Java's parameter is not used either.
        //	Find frame â€” Java: Frame frame = Env.getFrame(jc).
        var frame = jc?.FindForm() ?? Form.ActiveForm;
        //	Actual Call â€” Java: Calendar cal = new Calendar(frame, title, value, displayType); AEnv.showCenterWindow(frame, cal).
        var calendar = new VDateCalendarDialog(frame, title, value, displayType);
        AEnv.PositionCenterScreen(calendar);
        if (frame is null)
        {
            calendar.ShowDialog();
        }
        else
        {
            calendar.ShowDialog(frame);
        }

        var result = calendar.GetTimestamp();
        calendar.Dispose();
        Log.Config("Result=" + result);
        if (result is null)
        {
            result = value;		//	original
        }
        else if (result == ClearSentinel)
        {
            result = null;
        }

        return result;
    }

    /// <summary>
    /// Sets the field and, when there is one, adds the value-preference and record-info menu entries (Java <c>setField</c>).
    /// </summary>
    /// <param name="mField">the field.</param>
    public void SetField(GridField mField)
    {
        m_mField = mField;
        if (m_mField is not null
            && MRole.GetDefault().IsShowPreference())
        {
            ValuePreference.AddMenu(OnPopupMenuAction, popupMenu);
        }

        if (m_mField is not null)
        {
            RecordInfo.AddMenu(OnPopupMenuAction, popupMenu);
        }
    }

    /// <summary>The field this editor shows (Java <c>getField</c>).</summary>
    /// <returns>the field, or <see langword="null"/>.</returns>
    public GridField? GetField() => m_mField;

    /// <summary>
    /// Enables or disables the editor, its text field and its button; re-enabling restores the button's read-write state
    /// (Java <c>setEnabled</c>).
    /// </summary>
    /// <param name="enabled">the flag.</param>
    public void SetEnabled(bool enabled)
    {
        base.Enabled = enabled;
        m_text!.Enabled = enabled;
        m_button!.Enabled = enabled;
        if (enabled)
        {
            m_button.SetReadWrite(m_readWrite);
        }
    }

    /// <summary>Removes an action listener (Java <c>removeActionListener</c>).</summary>
    /// <param name="listener">the listener.</param>
    public void RemoveActionListener(EventHandler listener) => m_actionListeners.Remove(listener);

    /// <summary>Registers an action listener; the listeners are raised by the text field's ENTER key (Java
    /// <c>addActionListener</c>).</summary>
    /// <param name="listener">the listener.</param>
    public void AddActionListener(EventHandler listener) => m_actionListeners.Add(listener);

    /// <summary>
    /// Sets the old value of the field to the current value, for future comparisons (Java <c>set_oldValue</c>).
    /// </summary>
    public void Set_oldValue() => m_oldValue = GetValue();

    /// <summary>The old value captured by <see cref="Set_oldValue"/> (Java <c>get_oldValue</c>).</summary>
    /// <returns>the old value.</returns>
    public object? Get_oldValue() => m_oldValue;

    /// <summary>Whether the value differs from the old value (Java <c>hasChanged</c>).</summary>
    /// <returns>the flag.</returns>
    public bool HasChanged()
    {
        //	Both or either could be null (Java).
        if (GetValue() is { } current)
        {
            return m_oldValue is null || !m_oldValue.Equals(current);
        }

        return m_oldValue is not null;
    }

    /// <summary>
    /// Registers a value-change listener â€” a no-op, as in Java (Java <c>addValueChangeListener</c> has an empty body with a
    /// <c>TODO</c>).
    /// </summary>
    /// <param name="listener">the listener.</param>
    public void AddValueChangeListener(ValueChangeListener listener)
    {
        _ = listener;
    }

    /// <summary>
    /// Registers a vetoable-change listener (Java <c>addVetoableChangeListener</c>; the port keeps the listeners so
    /// <see cref="ActionPerformed"/> and <see cref="FocusLost"/> can raise the event, see the type remarks).
    /// </summary>
    /// <param name="listener">the listener.</param>
    public void AddVetoableChangeListener(IVetoableChangeListener listener)
        => m_vetoableChangeListeners.Add(listener);

    /// <summary>Removes a vetoable-change listener (Java <c>removeVetoableChangeListener</c>).</summary>
    /// <param name="listener">the listener.</param>
    public void RemoveVetoableChangeListener(IVetoableChangeListener listener)
        => m_vetoableChangeListeners.Remove(listener);

    /// <summary>Sets the column name (Java inherits <c>Component.setName</c>; required by <see cref="VEditor"/>).</summary>
    /// <param name="columnName">the name; <see langword="null"/> becomes the empty string.</param>
    public void SetName(string? columnName) => Name = columnName ?? string.Empty;

    /// <summary>Returns the column name (Java inherits <c>Component.getName</c>; required by <see cref="VEditor"/>).</summary>
    /// <returns>the name.</returns>
    public string GetName() => Name;

    /// <summary>Sets the font (Java inherits <c>Component.setFont</c>; required by <see cref="VEditor"/>).</summary>
    /// <param name="font">the font.</param>
    public void SetFont(Font font) => Font = font;

    /// <summary>
    /// Raises a vetoable change (Java's inherited <c>fireVetoableChange</c>): every listener is called with the same event and
    /// may reject the change by throwing <see cref="PropertyVetoException"/>.
    /// </summary>
    /// <param name="propertyName">the property name.</param>
    /// <param name="oldValue">the previous value.</param>
    /// <param name="newValue">the proposed value.</param>
    private void FireVetoableChange(string propertyName, object? oldValue, object? newValue)
    {
        if (m_vetoableChangeListeners.Count == 0)
        {
            return;
        }

        var evt = new PropertyChangeEvent(this, propertyName, oldValue, newValue);
        foreach (var listener in m_vetoableChangeListeners.ToArray())
        {
            listener.VetoableChange(evt);
        }
    }

    /// <summary>
    /// Raises the action event to the registered listeners (the port counterpart of the listeners Java registered on the text
    /// field, raised on ENTER).
    /// </summary>
    private void RaiseActionListeners()
    {
        for (var index = m_actionListeners.Count - 1; index >= 0; index--)
        {
            m_actionListeners[index](this, EventArgs.Empty);
        }
    }

    /// <summary>
    /// The text field's ENTER key: Java's text-field action (the listeners registered with <c>addActionListener</c>).
    /// </summary>
    /// <param name="sender">the text field.</param>
    /// <param name="e">the event.</param>
    private void OnTextEnterKey(object? sender, KeyEventArgs e)
    {
        _ = sender;
        if (e.KeyCode == Keys.Enter)
        {
            RaiseActionListeners();
        }
    }

    /// <summary>Forwards a text-field key-down to <see cref="KeyPressed"/> (Java's key listener registration).</summary>
    /// <param name="sender">the text field.</param>
    /// <param name="e">the event.</param>
    private void OnTextKeyDown(object? sender, KeyEventArgs e)
    {
        _ = sender;
        KeyPressed(e);
    }

    /// <summary>Forwards a text-field key-up to <see cref="KeyReleased"/> (Java's key listener registration).</summary>
    /// <param name="sender">the text field.</param>
    /// <param name="e">the event.</param>
    private void OnTextKeyUp(object? sender, KeyEventArgs e)
    {
        _ = sender;
        KeyReleased(e);
    }

    /// <summary>Forwards a text-field key-press to <see cref="KeyTyped"/> (Java's key listener registration).</summary>
    /// <param name="sender">the text field.</param>
    /// <param name="e">the event.</param>
    private void OnTextKeyPress(object? sender, KeyPressEventArgs e)
    {
        _ = sender;
        KeyTyped(e);
    }

    /// <summary>Forwards the text field's focus gain to <see cref="FocusGained"/> (Java's focus listener registration).</summary>
    /// <param name="sender">the text field.</param>
    /// <param name="e">the event.</param>
    private void OnTextEnter(object? sender, EventArgs e)
    {
        _ = sender;
        FocusGained(e);
    }

    /// <summary>Forwards the text field's focus loss to <see cref="FocusLost"/> (Java's focus listener registration).</summary>
    /// <param name="sender">the text field.</param>
    /// <param name="e">the event.</param>
    private void OnTextLeave(object? sender, EventArgs e)
    {
        _ = sender;
        FocusLost(e);
    }

    /// <summary>
    /// The click handler Java installed with <c>m_button.addActionListener(this)</c>; it passes the empty action command,
    /// because a WinForms control has none (see the type remarks).
    /// </summary>
    /// <param name="sender">the button.</param>
    /// <param name="e">the event arguments.</param>
    private void OnButtonClick(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        ActionPerformed(string.Empty, m_button);
    }

    /// <summary>
    /// Adapts the ported popup-menu handler to the editor's action listener (Java passed <c>this</c> as the
    /// <c>ActionListener</c>; the menu items carry their Java action command).
    /// </summary>
    /// <param name="actionCommand">the Java action command of the menu item.</param>
    /// <param name="source">the control that raised the action (unused).</param>
    private void OnPopupMenuAction(string actionCommand, Control? source) => ActionPerformed(actionCommand, source);

    /// <summary>
    /// Port-only substitute for the unported <c>org.compiere.grid.ed.Calendar</c> dialog: a <see cref="DateTimePicker"/> with
    /// the OK/Cancel confirm bar and Java's Clear button. The month grid, the year spinner and the AM/PM switch of the Java
    /// dialog are not reproduced (see the type remarks); the normalisation of the returned value and the three outcomes
    /// (OK / Cancel / Clear) are.
    /// </summary>
    private sealed class VDateCalendarDialog : CDialog
    {
        /// <summary>The date picker, which replaces the Java month grid (port-only control).</summary>
        private readonly DateTimePicker m_picker = new();

        /// <summary>The confirm bar with OK and Cancel (Java <c>Calendar.bOK</c>/<c>bCancel</c>).</summary>
        private readonly ConfirmPanel m_confirmPanel = new(true);

        /// <summary>The Clear button (Java <c>Calendar</c>'s <c>Msg.getMsg(ctx, "Key_Clear")</c> button).</summary>
        private readonly CButton m_clearButton;

        /// <summary>The display type the value is normalised for (Java <c>Calendar.m_displayType</c>).</summary>
        private readonly int m_displayType;

        /// <summary>Whether OK was pressed (Java <c>!m_abort</c>).</summary>
        private bool m_accepted;

        /// <summary>Whether Clear was pressed (Java <c>m_clear</c>).</summary>
        private bool m_cleared;

        /// <summary>
        /// Creates the calendar dialog (Java <c>Calendar(Frame, String, Timestamp, int)</c>).
        /// </summary>
        /// <param name="owner">the owner window, or <see langword="null"/>.</param>
        /// <param name="title">the dialog title.</param>
        /// <param name="start">the date to start with, or <see langword="null"/> for "now" (Java <c>loadData</c>).</param>
        /// <param name="displayType">the display type.</param>
        public VDateCalendarDialog(Form? owner, string? title, DateTime? start, int displayType)
            : base(owner, title, owner is not null)
        {
            m_displayType = displayType;
            m_clearButton = new CButton(Msg.GetMsg(Env.GetCtx(), "Key_Clear"));

            //	Java loadData: a null start is "now"; a Time field is pinned to 1970-01-01.
            var value = start ?? DateTime.Now;
            if (displayType == DisplayType.Time)
            {
                value = new DateTime(1970, 1, 1, value.Hour, value.Minute, 0);
            }

            m_picker.Format = DateTimePickerFormat.Custom;
            m_picker.CustomFormat = displayType switch
            {
                DisplayType.DateTime => "yyyy-MM-dd HH:mm:ss",
                DisplayType.Time => "HH:mm:ss",
                _ => "yyyy-MM-dd",
            };
            //	Java has hour/minute spinners for a time field; the picker's up/down control is their counterpart.
            m_picker.ShowUpDown = displayType == DisplayType.Time;
            m_picker.Value = value;
            m_picker.Dock = DockStyle.Top;

            m_confirmPanel.Dock = DockStyle.Bottom;
            m_confirmPanel.AddActionListener(OnConfirmAction);
            m_confirmPanel.WireButton(m_confirmPanel.GetOKButton(), ConfirmPanel.A_OK);
            m_confirmPanel.WireButton(m_confirmPanel.GetCancelButton(), ConfirmPanel.A_CANCEL);
            m_confirmPanel.AddComponent(m_clearButton);
            m_clearButton.Click += OnClearClick;

            Controls.Add(m_picker);
            Controls.Add(m_confirmPanel);
            ClientSize = new Size(280, 96);
        }

        /// <summary>
        /// Returns the selected date, normalised like Java <c>Calendar.getTimestamp</c>: <see langword="null"/> when the dialog
        /// was cancelled, <see cref="ClearSentinel"/> when Clear was pressed, otherwise a date-only value for
        /// <see cref="DisplayType.Date"/>, a 1970-01-01 time for <see cref="DisplayType.Time"/> and a second-truncated
        /// date-time for <see cref="DisplayType.DateTime"/>.
        /// </summary>
        /// <returns>the value, or <see langword="null"/>.</returns>
        public DateTime? GetTimestamp()
        {
            if (m_cleared)
            {
                return ClearSentinel;
            }

            if (!m_accepted)
            {
                return null;
            }

            var value = m_picker.Value;
            return m_displayType switch
            {
                //	Java: new java.sql.Date(time).getTime().
                DisplayType.Date => new DateTime(value.Year, value.Month, value.Day),
                //	Java: new Time(time).getTime() â€” based on 1970-01-01.
                DisplayType.Time => new DateTime(1970, 1, 1, value.Hour, value.Minute, 0),
                //	Java's Calendar.getTimestamp truncates the seconds.
                _ => new DateTime(value.Year, value.Month, value.Day, value.Hour, value.Minute, 0),
            };
        }

        /// <summary>
        /// Handles the confirm bar: OK accepts the value, Cancel aborts (Java <c>actionPerformed</c>).
        /// </summary>
        /// <param name="actionCommand">the Java action command.</param>
        /// <param name="source">the control that raised the action.</param>
        private void OnConfirmAction(string actionCommand, Control? source)
        {
            _ = source;
            if (string.Equals(actionCommand, ConfirmPanel.A_OK, StringComparison.Ordinal))
            {
                m_accepted = true;
                DialogResult = DialogResult.OK;
            }
            else if (string.Equals(actionCommand, ConfirmPanel.A_CANCEL, StringComparison.Ordinal))
            {
                m_accepted = false;
                DialogResult = DialogResult.Cancel;
            }
        }

        /// <summary>
        /// Handles the Clear button: the field is cleared, which <see cref="StartCalendar"/> maps to
        /// <see langword="null"/> (Java <c>m_clear = true</c>).
        /// </summary>
        /// <param name="sender">the button.</param>
        /// <param name="e">the event arguments.</param>
        private void OnClearClick(object? sender, EventArgs e)
        {
            _ = sender;
            _ = e;
            m_cleared = true;
            DialogResult = DialogResult.OK;
        }
    }
}