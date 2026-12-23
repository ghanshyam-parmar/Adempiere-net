using System.Globalization;
using Adempiere.Exceptions;
using Compiere.Apps;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Grid.Ed;

/// <summary>
/// Right-aligned numeric editor: a text field with a calculator button, the display-type number format, the format/parse
/// cycle, an optional min/max range and the single-row/table-cell editor contract. Port of
/// <c>org.compiere.grid.ed.VNumber</c> (888 Java lines).
/// </summary>
/// <remarks>
/// <para>Java extends <c>JComponent</c> and implements <c>VEditor</c>, <c>ActionListener</c>, <c>KeyListener</c>,
/// <c>FocusListener</c> and <c>VManagedEditor</c>. The port extends the ported <see cref="CPanel"/> (a WinForms composite
/// control must be a <see cref="Control"/>, and <see cref="CPanel"/> is the port's <c>JComponent</c> stand-in with the same
/// border field/paint idiom) and implements <see cref="VEditor"/> — which already extends <see cref="CEditor"/> — and
/// <see cref="VManagedEditor"/>. Every Java field, constructor, method and the nested mouse adapter is carried over; the
/// numeric algorithms (format/parse, the special-value handling, the Integer-vs-amount return type, the range clamp on
/// commit and the plus/minus steps) are unchanged.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JComponent</c> → <see cref="CPanel"/>; <c>this.setLayout(new BorderLayout())</c> has no WinForms counterpart as
/// a value, so the arrangement is expressed with docking: the text field is <see cref="DockStyle.Fill"/> (Java
/// <c>BorderLayout.CENTER</c>) and the button is <see cref="DockStyle.Right"/> (Java <c>BorderLayout.EAST</c>), added in
/// Java's order (Fill first) so the right-docked button keeps its edge space.</item>
/// <item><c>LookAndFeel.installBorder(this, "TextField.border")</c> has no counterpart: the ported <see cref="LookAndFeel"/>
/// installs no borders (it keeps only the data half of a look-and-feel), and a WinForms <see cref="TextBox"/> already draws
/// its standard fixed-3D field border, which is the same visual role.</item>
/// <item><c>JTextField</c> → the ported <see cref="CTextField"/>; <c>getText</c>/<c>setText</c> → <see cref="Control.Text"/>;
/// <c>setHorizontalAlignment(JTextField.TRAILING)</c> → <see cref="TextBox.TextAlign"/> = <see cref="HorizontalAlignment.Right"/>;
/// <c>selectAll</c> → <see cref="TextBoxBase.SelectAll"/>; <c>requestFocus</c> → <see cref="Control.Focus"/>;
/// <c>getPreferredSize()</c> → <see cref="Control.GetPreferredSize"/><c>(Size.Empty)</c>; <see cref="Size"/> replaces
/// <c>Dimension</c>. <c>setPreferredSize(...)</c> has no counterpart — a <see cref="Control"/>'s
/// <see cref="Control.PreferredSize"/> is <b>read-only</b> — so this class keeps the Java preferred size in
/// <c>m_preferredSize</c> and returns it from its <see cref="GetPreferredSize"/> override (the size a WinForms parent
/// layout asks for), while <c>setPreferredSize(null)</c>/<c>setMinimumSize(null)</c> reset to
/// <see cref="Size.Empty"/> on the inner field's <see cref="Control.MinimumSize"/>.</item>
/// <item><c>JButton</c> → the ported <see cref="CButton"/>; <c>setIcon(Env.getImageIcon("Calculator10.gif"))</c> →
/// <see cref="Control.Image"/> from <see cref="AIcon"/> (the port ships no GIF resources, so the calculator glyph is a Font
/// Awesome code point declared here — the same substitution <see cref="ValuePreference"/> and <see cref="RecordInfo"/>
/// use); <c>setMargin(new Insets(0,0,0,0))</c> → <see cref="Control.Padding"/> = an empty <see cref="Padding"/> (Swing's
/// margin is the space inside the button border); <c>setFocusable(false)</c> → <see cref="Control.TabStop"/> =
/// <see langword="false"/> (WinForms has no <c>Focusable</c> property).</item>
/// <item><c>JPopupMenu</c> → <see cref="ContextMenuStrip"/>; the Java inner class <c>VNumber_mouseAdapter</c> (a
/// <c>MouseAdapter</c>) becomes the nested <c>VNumber_mouseAdapter</c> subscribed to <see cref="Control.MouseClick"/>;
/// <c>SwingUtilities.isRightMouseButton(e)</c> → <c>e.Button == MouseButtons.Right</c>; <c>popupMenu.show(Component, x, y)</c>
/// → <see cref="ContextMenuStrip.Show(Control, Point)"/>, and a <see langword="null"/> event source falls back to the
/// editor itself.</item>
/// <item><c>addKeyListener(this)</c> → the <see cref="Control.KeyDown"/>/<see cref="Control.KeyUp"/>/
/// <see cref="Control.KeyPress"/> events calling <see cref="KeyPressed"/>/<see cref="KeyReleased"/>/
/// <see cref="KeyTyped"/>; <c>addFocusListener(this)</c> → the <see cref="Control.Enter"/>/<see cref="Control.Leave"/>
/// events calling <see cref="FocusGained"/>/<see cref="FocusLost"/> (there is no WinForms <c>FocusEvent</c>, so those two
/// take <see cref="EventArgs"/>). <see cref="KeyEventArgs"/> carries no <c>KeyChar</c>, so this class's diagnostic log line
/// reports the key code only (Java logged code and char).</item>
/// <item><c>ActionListener.actionPerformed(ActionEvent)</c> → <see cref="ActionPerformed"/><c>(string?, Control?)</c>:
/// WinForms events carry neither an action command nor a source, so both become parameters and the Java
/// <c>e.getSource() == m_button</c> test is <see cref="object.ReferenceEquals"/> against the button.
/// <c>this.addActionListener(this)</c> → the button's <see cref="Control.Click"/> handler.</item>
/// <item><c>EventListenerList</c> + <c>fireActionPerformed</c> → an explicit <see cref="List{T}"/> of
/// <see cref="EventHandler"/>; Java's <c>ActionEvent</c> command name (the current AWT event's class name), modifiers and
/// event time have no WinForms counterpart, so the port raises a plain <see cref="EventArgs"/>.</item>
/// <item><c>VetoableChangeSupport</c>/<c>fireVetoableChange</c> (Java bean support) → an explicit
/// <see cref="List{T}"/> of <see cref="IVetoableChangeListener"/> raised through the ported
/// <see cref="PropertyChangeEvent"/>, which is the same idiom <c>VCheckBox</c> uses; a listener may still reject the change
/// with <see cref="PropertyVetoException"/>.</item>
/// <item><c>java.math.BigDecimal</c> → <see langword="decimal"/>; <c>Env.ZERO</c>/<c>Env.ONE</c> → the <c>0m</c>/<c>1m</c>
/// literals (the ported <c>Env</c> declares no arithmetic constants); <c>Integer</c> → <see cref="int"/> (the
/// <c>DisplayType.Integer</c> result), <c>Double</c> (the range bounds) → <see langword="double"/>?;
/// <c>RoundingMode.HALF_UP</c> → <see cref="MidpointRounding.AwayFromZero"/> (both round a half away from zero);
/// <c>setScale(maxFractionDigits, HALF_UP)</c> → <see cref="Math.Round(decimal, int, MidpointRounding)"/>;
/// <c>BigDecimal.intValue()</c> → an <see langword="int"/> cast (both truncate toward zero);
/// <c>BigDecimal.signum() == 0</c> → <c>== 0m</c>; <c>compareTo</c> → the comparison operators;
/// <c>new BigDecimal(Double)</c> → a <see langword="decimal"/> cast (Java's exact binary expansion vs the shortest decimal
/// form — the difference only shows up in values a range check already rejects); <c>BigDecimal.add/subtract</c> → the
/// arithmetic operators.</item>
/// <item><b>Documented precision deviations.</b> A <see langword="decimal"/> has no scale, so Java's scale-sensitive
/// <c>BigDecimal.equals</c> in <see cref="HasChanged"/> becomes a value comparison (<c>5.000000</c> and <c>5</c> compare
/// equal here, unequal in Java). A value outside the <see cref="int"/> range on an <c>Integer</c> field throws
/// <see cref="OverflowException"/> from the cast where Java's <c>intValue()</c> wraps silently; and a
/// <c>decimal</c> overflow/underflow is reported as <see cref="OverflowException"/> where Java's unlimited
/// <c>BigDecimal</c> arithmetic cannot overflow.</item>
/// <item><c>DecimalFormat.parse(...)</c>: the ported <see cref="DecimalFormat"/> formats but does not parse, so parsing goes
/// through <see cref="decimal.TryParse(string?, NumberStyles, IFormatProvider?, out decimal)"/> with the format's
/// <see cref="DecimalFormat.Culture"/> and <see cref="NumberStyles.Number"/> (sign, decimal point and the culture's
/// thousands separator — the same grammar the Java format accepts). Java's parse is lenient about trailing characters while
/// <c>TryParse</c> is not; either way an unparseable entry takes Java's "log severe, show 0" fallback. A
/// <see cref="ParseException"/> becomes a <see cref="FormatException"/> (there is no checked-parse type in .NET), which the
/// same <c>catch</c> handles.</item>
/// <item><c>m_format.getMaximumFractionDigits()</c> → <see cref="DecimalFormat.MaximumFractionDigits"/>.</item>
/// <item><c>Double.valueOf(String)</c> (the US-style <c>setRange(String, String)</c> overload) →
/// <see cref="double.Parse(string, NumberStyles, IFormatProvider)"/> with
/// <see cref="CultureInfo.InvariantCulture"/>; its <c>NumberFormatException</c> → <see cref="FormatException"/> (and an
/// out-of-range literal → <see cref="OverflowException"/>), both mapped to <see langword="false"/>.</item>
/// <item><c>Env.getImageIcon(String)</c> is not part of the ported <c>Env</c> → <see cref="AIcon"/> glyph (see above);
/// <c>Env.getFrame(Container)</c> is not part of the ported <c>Env</c> → <see cref="Control.FindForm"/> with
/// <see cref="Form.ActiveForm"/> as fallback (the substitute <see cref="RecordInfo"/> and <see cref="ValuePreference"/>
/// established).</item>
/// <item><c>setFocusable(boolean)</c> (Java <c>JComponent</c>) → <see cref="Control.TabStop"/> of the inner field; Java's
/// BF [ 1834393 ] behaviour (the flag must reach the text field, not the composite) is kept.</item>
/// <item><c>dispose()</c> (Java nulls <c>m_text</c>, <c>m_button</c> and <c>m_mField</c>) → a
/// <see cref="Control.Dispose(bool)"/> override that clears the same fields before the base disposal, so
/// <see cref="GetValue"/> returns <see langword="null"/> after disposal exactly as it does in Java.</item>
/// <item><c>serialVersionUID</c> → <see cref="SerialVersionUid"/> (there is no Java serialization in .NET).
/// <c>StringBuffer</c> → <see cref="string"/>; a <see cref="StringBuilder"/> is not needed for the probe text.</item>
/// <item>The members Java inherits from <c>JComponent</c>/<c>Component</c> and that <see cref="VEditor"/>/<see cref="CEditor"/>
/// declare are provided the same way: <c>getName</c>/<c>setName</c> → <see cref="Control.Name"/>;
/// <c>setFont</c> → <see cref="Control.Font"/>; <c>setForeground</c> → <see cref="Control.ForeColor"/>;
/// <c>setBorder</c> → the border field of <see cref="CPanel"/> (declared again only to state the contract, see
/// <see cref="SetBorder"/>); <c>dispose</c> → <see cref="Control.Dispose()"/> (with the <see cref="Control.Dispose(bool)"/>
/// override above). Java's special SetName/SetName arity distinction (<c>super.setName</c> in the constructor) therefore
/// collapses into the one WinForms property, exactly as in <c>VCheckBox</c>.</item>
/// <item><c>setFont</c> reaches the inner text field in the port: WinForms' <see cref="Control.Font"/> is an ambient
/// property that child controls inherit, so the cell-editor usage (<c>VCellEditor.setFont(table.getFont())</c>,
/// <c>MiniCellEditor</c>) has the intended effect. In Java the inherited <c>JComponent.setFont</c> only changed the
/// composite's own font and the inner <c>JTextField</c> kept its UI font — a documented, harmless improvement of the same
/// call.</item>
/// <item>Java's <c>final</c> on the class is not carried over (the port's editors are subclassable; there is no
/// behavioural reason to forbid it).</item>
/// </list>
/// <para><b>Absent dependencies — documented gaps, not faked.</b> Java's number editor is completed by three classes that
/// this wave does not port; each is a separate file in <c>org.compiere.grid.ed</c>, so nothing of them is re-implemented
/// here (the documented-gap policy used for JFreeChart in <c>VChart</c> and for the script runtimes in
/// <c>ScriptEditor</c>):</para>
/// <list type="bullet">
/// <item><c>MDocNumber</c> (a <c>PlainDocument</c> number-input filter, ~320 Java lines). <c>setDisplayType</c> installs it
/// with <c>m_text.setDocument(new MDocNumber(displayType, m_format, m_text, m_title))</c>; it removes thousands separators
/// while typing, keeps a single decimal separator, suppresses decimals and minus signs for
/// <see cref="DisplayType.Integer"/>, converts a trailing <c>%</c>, and routes <c>= + - / *</c> keystrokes to the
/// calculator. The ported <see cref="CTextField"/> has <b>no</b> document model (a <see cref="TextBox"/> owns its text
/// buffer — the substitution its own remarks record), so this editor cannot install that filter. Until <c>MDocNumber</c> is
/// ported, only <see cref="GetValue"/>'s parse cycle normalises the typed text; <see cref="SetDocument"/> is kept with the
/// Java signature and documents the gap. <see cref="AUTO_POPUP"/> is retained because <c>MDocNumber</c> is its only
/// reader.</item>
/// <item><c>Calculator</c> (the calculator dialog with currency conversion, 682 Java lines). <see cref="StartCalculator"/>
/// ports everything that does not need the dialog — the initial-value parse with the same format, the frame lookup and the
/// operator hand-off contract — and then reports the missing dialog through <see cref="CLogger"/> and returns the original
/// value, which is exactly Java's own abort path (<c>calc.getNumber() == null</c> → <c>return value</c>). Java's body is
/// recorded in that method's remarks so the dialog can be wired in when <c>Calculator</c> lands. The calculator button and
/// the vetoable-change round trip around it stay intact.</item>
/// <item><c>VLookup</c>: only its static <c>FIELD_HIGHT</c> is referenced (Java's
/// <c>setColumns</c> tests <c>CComboBox.FIELD_HIGHT-4</c> but assigns <c>VLookup.FIELD_HIGHT-4</c> — the same captured
/// standard field height in both classes). <c>VLookup</c> is not ported, so the port uses
/// <see cref="CComboBox.FIELD_HIGHT"/> for both sides; the value is identical, only the Java cross-reference disappears.</item>
/// </list>
/// </remarks>
public class VNumber : CPanel, VEditor, VManagedEditor
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = -1473227631807352033L;

    /// <summary>Number of columns (Java <c>SIZE</c>).</summary>
    public const int SIZE = 12;

    /// <summary>
    /// Automatically pop up the calculator (Java <c>AUTO_POPUP</c>). Only <c>MDocNumber</c> reads it; it is kept because the
    /// Java constant is part of this class's API.
    /// </summary>
    public const bool AUTO_POPUP = false;

    /// <summary>
    /// The Font Awesome <c>fa-calculator</c> code point used in place of the Java <c>images/Calculator10.gif</c> resource
    /// (port-only constant; <see cref="AIcon"/> declares no calculator glyph and is not modified).
    /// </summary>
    private const char CalculatorGlyph = '\uf1ec';

    /// <summary>The document filter of the field (Java <c>m_text.setDocument(new MDocNumber(...))</c>).</summary>
    private MDocNumber? m_docNumber;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(VNumber));

    /// <summary>Popup menu with the preference and record-info entries (Java <c>popupMenu</c>, a <c>JPopupMenu</c>).</summary>
    private readonly ContextMenuStrip popupMenu = new();

    /// <summary>Registered vetoable-change listeners (replaces Java's inherited <c>VetoableChangeSupport</c>).</summary>
    private readonly List<IVetoableChangeListener> m_vetoableChangeListeners = new();

    /// <summary>Registered action listeners (replaces Java's inherited <c>EventListenerList</c> entries).</summary>
    private readonly List<EventHandler> m_actionListeners = new();

    /// <summary>The column name, used as the vetoed property name (Java <c>m_columnName</c>).</summary>
    private readonly string m_columnName;

    /// <summary>
    /// Display type (Java <c>m_displayType</c>, <c>protected</c> as in Java; Currency/UoM via Context). A non-numeric type is
    /// normalised to <see cref="DisplayType.Number"/> by <see cref="SetDisplayType"/>.
    /// </summary>
    protected int m_displayType;

    /// <summary>The number format of the display type (Java <c>m_format</c>; assigned by <see cref="SetDisplayType"/>).</summary>
    private DecimalFormat? m_format;

    /// <summary>The title, used for the calculator window (Java <c>m_title</c>).</summary>
    private string? m_title;

    /// <summary>Guards re-entrancy while a keystroke is committing the value (Java <c>m_setting</c>).</summary>
    private bool m_setting;

    /// <summary>The text last set from the value, used as the veto event's old value (Java <c>m_oldText</c>).</summary>
    private string? m_oldText;

    /// <summary>The text the editor started with, restored by ESC and used by the commit (Java <c>m_initialText</c>).</summary>
    private string? m_initialText;

    /// <summary>Whether a min/max range was set (Java <c>m_rangeSet</c>).</summary>
    private bool m_rangeSet;

    /// <summary>The minimum value of the range, or <see langword="null"/> (Java <c>m_minValue</c>).</summary>
    private double? m_minValue;

    /// <summary>The maximum value of the range, or <see langword="null"/> (Java <c>m_maxValue</c>).</summary>
    private double? m_maxValue;

    /// <summary>Whether the user modified the text since the last <see cref="SetValue"/> (Java <c>m_modified</c>).</summary>
    private bool m_modified;

    /// <summary>The text field (Java <c>m_text</c>; cleared by <see cref="Dispose(bool)"/> as in Java).</summary>
    private CTextField? m_text = new CTextField(SIZE);

    /// <summary>The calculator button (Java <c>m_button</c>; cleared by <see cref="Dispose(bool)"/> as in Java).</summary>
    private CButton? m_button = new CButton();

    /// <summary>A holder for the value at some point in the past, used for comparison (Java <c>m_oldValue</c>).</summary>
    private object? m_oldValue;

    /// <summary>The field this editor shows, or <see langword="null"/> (Java <c>m_mField</c>).</summary>
    private GridField? m_mField;

    /// <summary>
    /// Mouse listener that opens the popup menu on a right click. Port of the Java inner class
    /// <c>VNumber_mouseAdapter</c> (a <c>MouseAdapter</c>).
    /// </summary>
    private sealed class VNumber_mouseAdapter
    {
        /// <summary>Creates the adapter for an editor (Java <c>VNumber_mouseAdapter(VNumber)</c>).</summary>
        /// <param name="adaptee">the editor.</param>
        public VNumber_mouseAdapter(VNumber adaptee) => m_adaptee = adaptee;

        /// <summary>The editor the adapter works for (Java <c>m_adaptee</c>).</summary>
        private readonly VNumber m_adaptee;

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

            //	Java: m_adaptee.popupMenu.show((Component)e.getSource(), e.getX(), e.getY()).
            var source = sender as Control ?? m_adaptee;
            m_adaptee.popupMenu.Show(source, e.Location);
        }
    }

    /// <summary>Creates a number editor with the Java bean defaults (Java <c>VNumber()</c>).</summary>
    public VNumber()
        : this("Number", false, false, true, DisplayType.Number, "Number")
    {
    }

    /// <summary>
    /// Creates a right-aligned number field; the popup menu only gets entries when <see cref="SetField"/> is called (Java
    /// <c>VNumber(String, boolean, boolean, boolean, int, String)</c>).
    /// </summary>
    /// <param name="columnName">the column name, used as the control name and as the vetoed property.</param>
    /// <param name="mandatory">whether a value is required.</param>
    /// <param name="isReadOnly">whether the field is read-only.</param>
    /// <param name="isUpdateable">whether the field is updateable.</param>
    /// <param name="displayType">the display type (a non-numeric one is normalised to
    /// <see cref="DisplayType.Number"/>).</param>
    /// <param name="title">the title shown in the calculator window.</param>
    public VNumber(string? columnName, bool mandatory, bool isReadOnly, bool isUpdateable,
        int displayType, string? title)
    {
        //	Java: super.setName(columnName).
        SetName(columnName);
        m_columnName = columnName ?? string.Empty;
        m_title = title;
        SetDisplayType(displayType);
        //
        //	Java: LookAndFeel.installBorder(this, "TextField.border") — no counterpart (see the type remarks).
        //	Java: this.setLayout(new BorderLayout()) — docking instead (see the type remarks).
        var text = m_text!;

        //	***	Text	***
        text.SetBorder(null);
        text.TextAlign = HorizontalAlignment.Right;
        text.KeyDown += OnTextKeyDown;
        text.KeyUp += OnTextKeyUp;
        text.KeyPress += OnTextKeyPress;
        text.Enter += OnTextEnter;
        text.Leave += OnTextLeave;
        //	Background
        SetMandatory(mandatory);
        Controls.Add(text);
        text.Dock = DockStyle.Fill;

        //	***	Button	***
        var button = m_button!;
        button.Image = AIcon.GetIcon(CalculatorGlyph);
        button.ImageAlign = ContentAlignment.MiddleCenter;
        button.Padding = new Padding(0);
        button.TabStop = false;
        button.Click += OnButtonClick;
        Controls.Add(button);
        button.Dock = DockStyle.Right;

        //  Size
        SetColumns(SIZE, 0);
        //	ReadWrite
        if (isReadOnly || !isUpdateable)
        {
            SetReadWrite(false);
        }
        else
        {
            SetReadWrite(true);
        }

        text.MouseClick += new VNumber_mouseAdapter(this).MouseClicked;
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
    /// Sets the text field's document model (Java <c>setDocument(Document)</c>), a hook Java's subclasses used for an
    /// input filter.
    /// </summary>
    /// <param name="document">the document, or <see langword="null"/>.</param>
    /// <remarks>
    /// The ported <see cref="CTextField"/> has no document model (a <see cref="TextBox"/> owns its text buffer — see that
    /// class's remarks), so the argument is accepted for signature parity and is not installed; the number-input filter
    /// itself is the unported <c>MDocNumber</c> (see the type remarks).
    /// </remarks>
    protected void SetDocument(object? document)
    {
        _ = document;
    }

    /// <summary>Selects all the number text (Java <c>selectAll</c>).</summary>
    public void SelectAll() => m_text!.SelectAll();

    /// <summary>
    /// Sets the number of columns and, optionally, the field height (Java <c>setColumns(int, int)</c>).
    /// </summary>
    /// <param name="columns">the column count.</param>
    /// <param name="height">the field height, or 0 to use the default derived from <see cref="SIZE"/> zeros.</param>
    /// <remarks>
    /// <para>Java measures the text field (or a probe <c>CTextField("000000000000")</c> when <paramref name="height"/> is
    /// 0) and applies the result as the preferred and minimum size of the field, of this composite and of the button. A
    /// WinForms <see cref="Control"/>'s <see cref="Control.PreferredSize"/> is <b>read-only</b>, so the computed size is
    /// kept in <c>m_preferredSize</c> and returned by the <see cref="GetPreferredSize"/> override — the value a parent
    /// layout asks a control for — and it is also applied to this composite's <see cref="Control.MinimumSize"/>, the
    /// substitute <see cref="RecordInfo"/> documents for a preferred size.</para>
    /// <para>A <see cref="Control"/>'s <see cref="Control.MinimumSize"/> also has no separate "computed" value
    /// (<see cref="Size.Empty"/> means "none"), so the same measured size serves as the field's minimum, which is what
    /// Java's text-field minimum effectively was. The height branch reproduces Java's <c>VLookup.FIELD_HIGHT</c> reference
    /// with <see cref="CComboBox.FIELD_HIGHT"/> (see the type remarks).</para>
    /// </remarks>
    public void SetColumns(int columns, int height)
    {
        var text = m_text!;
        text.MinimumSize = Size.Empty;
        text.SetColumns(columns);
        Size size;
        if (height > 0)
        {
            size = text.GetPreferredSize(Size.Empty);
            if (height > size.Height)			//	default 16
            {
                size.Height = height;
            }

            if (CComboBox.FIELD_HIGHT - 4 > size.Height)
            {
                size.Height = CComboBox.FIELD_HIGHT - 4;
            }
        }
        else
        {
            //	Java: StringBuffer s = SIZE '0's; new CTextField(s.toString()); copy its preferred/minimum size.
            using var probe = new CTextField(new string('0', SIZE));
            size = probe.GetPreferredSize(Size.Empty);
        }

        //	Java: m_text.setPreferredSize(size); m_text.setMinimumSize(size) — the field fills this composite, so its
        //	minimum is what keeps the Java size.
        text.MinimumSize = size;
        //	Java: this.setPreferredSize(m_text.getPreferredSize()) — causes r/o to be the same length.
        m_preferredSize = size;
        MinimumSize = size;
        var h = size.Height;
        var button = m_button!;
        //	Java: button.setPreferredSize(new Dimension(h, h)) — BorderLayout.EAST width h, full height. The preferred size
        //	is read-only on a WinForms control, so size and minimum are applied.
        button.MinimumSize = new Size(h, h);
        button.Size = new Size(h, h);
        //	A WinForms docked control is sized from its current width, not its preferred width, so the Java
        //	BorderLayout.EAST width is applied explicitly as well.
        button.Width = h;
    }

    /// <summary>The preferred size computed by <see cref="SetColumns(int, int)"/>, or <see cref="Size.Empty"/>.</summary>
    private Size m_preferredSize = Size.Empty;

    /// <summary>
    /// Returns the size <see cref="SetColumns"/> computed for this editor (Java's <c>setPreferredSize</c>); before the
    /// first <see cref="SetColumns"/> call the normal computation applies.
    /// </summary>
    /// <param name="proposedSize">the proposed size.</param>
    /// <returns>the preferred size.</returns>
    /// <remarks>A WinForms <see cref="Control.PreferredSize"/> is read-only, so Java's <c>setPreferredSize</c> is carried
    /// out by overriding this member, which is what a parent layout (dock, table, flow) asks the control for.</remarks>
    public override Size GetPreferredSize(Size proposedSize)
        => m_preferredSize.IsEmpty ? base.GetPreferredSize(proposedSize) : m_preferredSize;

    /// <summary>
    /// Sets the range with min and max (Java <c>setRange(Double, Double)</c>); both bounds may be
    /// <see langword="null"/>.
    /// </summary>
    /// <param name="minValue">the minimum value.</param>
    /// <param name="maxValue">the maximum value.</param>
    /// <returns>always <see langword="true"/>, as in Java.</returns>
    public bool SetRange(double? minValue, double? maxValue)
    {
        m_rangeSet = true;
        m_minValue = minValue;
        m_maxValue = maxValue;
        return m_rangeSet;
    }

    /// <summary>
    /// Sets the range from US-style number strings without grouping (Java <c>setRange(String, String)</c>).
    /// </summary>
    /// <param name="minValue">the minimum value string.</param>
    /// <param name="maxValue">the maximum value string.</param>
    /// <returns><see langword="true"/> when both values parsed.</returns>
    public bool SetRange(string? minValue, string? maxValue)
    {
        if (minValue is null || maxValue is null)
        {
            return false;
        }

        try
        {
            //	Java: Double.valueOf — US style, no grouping.
            m_minValue = double.Parse(minValue, NumberStyles.Float, CultureInfo.InvariantCulture);
            m_maxValue = double.Parse(maxValue, NumberStyles.Float, CultureInfo.InvariantCulture);
        }
        catch (FormatException)
        {
            //	Java: catch (NumberFormatException).
            return false;
        }
        catch (OverflowException)
        {
            //	Java: Double.valueOf never overflows; the port reports the same "not a valid range" result.
            return false;
        }

        m_rangeSet = true;
        return m_rangeSet;
    }

    /// <summary>
    /// Sets and checks the display type: a non-numeric one becomes <see cref="DisplayType.Number"/> and the number format is
    /// taken from the requested type (Java <c>setDisplayType(int)</c>).
    /// </summary>
    /// <param name="displayType">the display type.</param>
    /// <remarks>
    /// Java also installs its <c>MDocNumber</c> document here
    /// (<c>m_text.setDocument(new MDocNumber(displayType, m_format, m_text, m_title))</c>); that class is not ported and the
    /// ported text field has no document model, so only the format is set (see the type remarks).
    /// </remarks>
    public void SetDisplayType(int displayType)
    {
        m_displayType = displayType;
        if (!DisplayType.IsNumeric(displayType))
        {
            m_displayType = DisplayType.Number;
        }

        m_format = DisplayType.GetNumberFormat(displayType);
        //	Java: m_text.setDocument(new MDocNumber(displayType, m_format, m_text, m_title)) — the ported text field has no
        //	document model, so the filter object is kept here and applied from KeyTyped (see that method).
        m_docNumber = m_text is null ? null : new MDocNumber(displayType, m_format, m_text, m_title);
    }

    /// <summary>
    /// Sets the read-write state of the field and the button, hides the button when read-only and passes the state to
    /// <see cref="SetFocusable"/> (Java <c>setReadWrite</c>).
    /// </summary>
    /// <param name="value">whether data can be entered.</param>
    public void SetReadWrite(bool value)
    {
        var text = m_text!;
        var button = m_button!;
        if (text.IsReadWrite() != value)
        {
            text.SetReadWrite(value);
        }

        if (button.IsReadWrite() != value)
        {
            button.SetReadWrite(value);
        }

        //	Don't show button if not ReadWrite
        if (button.Visible != value)
        {
            button.Visible = value;
        }

        SetFocusable(value);
    }

    /// <summary>Whether the editor accepts input (Java <c>isReadWrite</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsReadWrite() => m_text!.IsReadWrite();

    /// <summary>Sets the mandatory state, which also sets the field background (Java <c>setMandatory</c>).</summary>
    /// <param name="mandatory">whether a value is required.</param>
    public void SetMandatory(bool mandatory) => m_text!.SetMandatory(mandatory);

    /// <summary>Whether a value is required (Java <c>isMandatory</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsMandatory() => m_text!.IsMandatory();

    /// <summary>Sets the field background colour (Java <c>setBackground(Color)</c>).</summary>
    /// <param name="color">the colour.</param>
    public void SetBackground(Color color) => m_text!.BackColor = color;

    /// <summary>Sets the field background according to the error state (Java <c>setBackground(boolean)</c>).</summary>
    /// <param name="error">whether the value is in error.</param>
    public void SetBackground(bool error) => m_text!.SetBackground(error);

    /// <summary>Sets the field foreground colour (Java <c>setForeground</c>).</summary>
    /// <param name="color">the colour.</param>
    public void SetForeground(Color color) => m_text!.ForeColor = color;

    /// <summary>
    /// Sets the editor to a value, formatting it through the display type's number format (Java <c>setValue</c>).
    /// </summary>
    /// <param name="value">the value; <see langword="null"/> becomes the empty text.</param>
    /// <remarks>
    /// The text is always recorded as the veto event's old value; it is only pushed into the field when the editor is not in
    /// the middle of committing a keystroke (Java's <c>m_setting</c> guard).
    /// </remarks>
    public void SetValue(object? value)
    {
        Log.Finest("Value=" + value);
        m_oldText = value is null ? string.Empty : FormatValue(value);
        //	only set when not updated here
        if (m_setting)
        {
            return;
        }

        m_text!.Text = m_oldText ?? string.Empty;
        m_initialText = m_oldText;
        m_modified = false;
    }

    /// <summary>Requests the focus for the inner text field (Java <c>requestFocus</c>).</summary>
    public void RequestFocus() => _ = m_text!.Focus();

    /// <summary>
    /// Receives property changes: a change of <see cref="GridField.PROPERTY"/> sets the new value (Java
    /// <c>propertyChange</c>).
    /// </summary>
    /// <param name="evt">the event.</param>
    public void PropertyChange(PropertyChangeEvent evt)
    {
        if (string.Equals(evt.PropertyName, GridField.PROPERTY, StringComparison.Ordinal))
        {
            SetValue(evt.NewValue);
        }
    }

    /// <summary>
    /// Returns the editor value: <see langword="null"/> for empty text, an <see cref="int"/> for
    /// <see cref="DisplayType.Integer"/>, otherwise a <see langword="decimal"/> rounded to the format's fraction digits
    /// (Java <c>getValue</c>).
    /// </summary>
    /// <returns>the value, or <see langword="null"/>.</returns>
    public object? GetValue()
    {
        if (m_text is null || string.IsNullOrEmpty(m_text.Text))
        {
            return null;
        }

        var value = m_text.Text;
        //	return 0 if text deleted
        if (string.IsNullOrEmpty(value))
        {
            if (!m_modified)
            {
                return null;
            }

            return m_displayType == DisplayType.Integer ? 0 : 0m;
        }

        if (value is "." or "," or "-")
        {
            value = "0";
        }

        //	arboleda - solve bug [ 1759771 ] Parse exception when you enter ".." in a numeric field
        if (value == "..")
        {
            value = "0";
            m_text.Text = ".";
        }

        try
        {
            //	Java: Number number = m_format.parse(value).
            if (!TryParseNumber(m_format!, value, out var number))
            {
                throw new FormatException("Number.format could not parse: " + value);
            }

            //	Java: value = number.toString() (US w/o thousands); BigDecimal bd = new BigDecimal(value).
            var bd = number;
            if (m_displayType == DisplayType.Integer)
            {
                //	Java: bd.intValue() — truncates toward zero.
                return (int)bd;
            }

            if (bd == 0m)
            {
                return bd;
            }

            //	Java: bd.setScale(m_format.getMaximumFractionDigits(), RoundingMode.HALF_UP).
            return Math.Round(bd, m_format!.MaximumFractionDigits, MidpointRounding.AwayFromZero);
        }
        catch (Exception exception)
        {
            //	Java: catch (Exception e) { log.log(Level.SEVERE, "Value=" + value, e); }
            Log.Log(LogLevel.Severe, "Value=" + value, exception);
        }

        m_text.Text = m_format!.Format(0);
        return m_displayType == DisplayType.Integer ? 0 : 0m;
    }

    /// <summary>Returns the displayed text (Java <c>getDisplay</c>).</summary>
    /// <returns>the text.</returns>
    public string GetDisplay() => m_text!.Text;

    /// <summary>The title used for the calculator window (Java <c>getTitle</c>).</summary>
    /// <returns>the title, or <see langword="null"/> when the editor has none.</returns>
    public string? GetTitle() => m_title;

    /// <summary>
    /// Adds one to the current value and stores it back (Java <c>plus</c>).
    /// </summary>
    /// <returns>the new value.</returns>
    public object Plus()
    {
        var value = GetValue();
        if (value is null)
        {
            value = m_displayType == DisplayType.Integer ? 0 : 0m;
        }

        //	Add
        if (value is decimal amount)
        {
            value = amount + 1m;	//	Env.ONE
        }
        else if (value is int number)
        {
            value = number + 1;
        }

        //
        SetValue(value);
        return value;
    }

    /// <summary>
    /// Subtracts one from the current value, but not below <paramref name="minimum"/>, and stores it back (Java
    /// <c>minus</c>).
    /// </summary>
    /// <param name="minimum">the minimum value.</param>
    /// <returns>the new value.</returns>
    public object Minus(int minimum)
    {
        var value = GetValue();
        if (value is null)
        {
            if (m_displayType == DisplayType.Integer)
            {
                value = minimum;
            }
            else
            {
                value = (decimal)minimum;	//	new BigDecimal(minimum)
            }

            SetValue(value);
            return value;
        }

        //	Subtract
        if (value is decimal amount)
        {
            var bd = amount - 1m;	//	Env.ONE
            var min = (decimal)minimum;	//	new BigDecimal(minimum)
            value = bd < min ? min : bd;
        }
        else if (value is int number)
        {
            var i = number;
            i--;
            if (i < minimum)
            {
                i = minimum;
            }

            value = i;
        }

        //
        SetValue(value);
        return value;
    }

    /// <summary>
    /// Action listener: the value-preference and record-info menu commands, and the calculator button (Java
    /// <c>actionPerformed</c>).
    /// </summary>
    /// <param name="actionCommand">the Java action command, or <see langword="null"/> (a WinForms control has none).</param>
    /// <param name="source">the control that raised the action, or <see langword="null"/> for a menu item.</param>
    public void ActionPerformed(string? actionCommand, Control? source)
    {
        Log.Config(actionCommand ?? string.Empty);
        if (string.Equals(actionCommand, ValuePreference.NAME, StringComparison.Ordinal))
        {
            if (MRole.GetDefault().IsShowPreference())
            {
                //	The menu entry only exists after setField, so the field is set here (Java would throw otherwise).
                ValuePreference.Start(m_mField!, GetValue());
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
            var str = StartCalculator(this, text.Text, m_format!, m_displayType, m_title, ' ');
            text.Text = str;
            button.Enabled = true;
            try
            {
                FireVetoableChange(m_columnName, m_oldText, GetValue());
            }
            catch (PropertyVetoException)
            {
                //	Java swallows the veto as well.
            }

            _ = text.Focus();
        }
    }

    /// <summary>
    /// Applies the number filter to a typed character (Java installed <c>MDocNumber</c> as the text field's
    /// <c>DocumentFilter</c>; WinForms has no document model, so the filter runs here).
    /// </summary>
    /// <param name="e">the event.</param>
    public void KeyTyped(KeyPressEventArgs e)
    {
        if (m_docNumber is null || m_text is null || e.Handled || char.IsControl(e.KeyChar))
        {
            return;
        }

        //	Java's DocumentFilter.replace(): remove the selection first, then insert the typed character.
        var current = m_text.Text ?? string.Empty;
        var caret = m_text.SelectionStart;
        if (m_text.SelectionLength > 0)
        {
            m_docNumber.Remove(current, caret, m_text.SelectionLength, out var withoutSelection, out _);
            if (withoutSelection is not null)
            {
                current = withoutSelection;
            }
        }

        var outcome = m_docNumber.InsertString(current, caret, e.KeyChar.ToString(), out var result, out var caretPosition);
        e.Handled = true;	//	the filter owns the insertion
        if (outcome == MDocNumberResult.RejectedWithBeep)
        {
            System.Media.SystemSounds.Beep.Play();	//	Java: ADialog.beep()/Toolkit.beep()
        }

        if (result is not null && !string.Equals(result, m_text.Text, StringComparison.Ordinal))
        {
            m_text.Text = result;
        }

        //	Setting Text moves the caret to 0, so the position is restored explicitly: after an accepted character it sits one past the
        //	insertion point (the filter inserted exactly one character), otherwise at the position the filter reported.
        if (result is not null)
        {
            m_text.SelectionStart = outcome == MDocNumberResult.Inserted
                ? Math.Min(result.Length, caret + 1)
                : Math.Clamp(caretPosition < 0 ? caret : caretPosition, 0, result.Length);
        }
    }

    /// <summary>Key pressed — empty, as in Java (Java <c>keyPressed</c>).</summary>
    /// <param name="e">the event.</param>
    public void KeyPressed(KeyEventArgs e)
    {
        _ = e;
    }

    /// <summary>
    /// Key released: ESC restores the initial text, ENTER fires the vetoable change and the action (Java
    /// <c>keyReleased</c>).
    /// </summary>
    /// <param name="e">the event.</param>
    /// <remarks>
    /// WinForms routes ENTER/ESC through the form's <see cref="Form.AcceptButton"/>/<see cref="Form.CancelButton"/> before a
    /// single-line <see cref="TextBox"/> raises its key events, so in a dialog the commit normally settles on
    /// <see cref="Control.Leave"/> → <see cref="CommitChanges"/> (Java's <c>focusLost</c> path); the Java key branch is kept
    /// for the cases in which the field does receive the key.
    /// </remarks>
    public void KeyReleased(KeyEventArgs e)
    {
        Log.Finest("Key=" + e.KeyCode + " -> " + m_text!.Text);

        //  ESC
        if (e.KeyCode == Keys.Escape)
        {
            m_text!.Text = m_initialText ?? string.Empty;
        }

        m_modified = true;
        m_setting = true;
        try
        {
            if (e.KeyCode == Keys.Enter)	//	10
            {
                FireVetoableChange(m_columnName, m_oldText, GetValue());
                FireActionPerformed();
            }
        }
        catch (PropertyVetoException)
        {
            //	Java swallows the veto as well.
        }

        m_setting = false;
    }

    /// <summary>Focus gained: select all the text (Java <c>focusGained</c>).</summary>
    /// <param name="e">the event.</param>
    public void FocusGained(EventArgs e)
    {
        _ = e;
        if (m_text is not null)
        {
            m_text.SelectAll();
        }
    }

    /// <summary>Focus lost: commit the value (Java <c>focusLost</c>).</summary>
    /// <param name="e">the event.</param>
    public void FocusLost(EventArgs e)
    {
        _ = e;
        CommitChanges();
    }

    /// <summary>
    /// Commits the value: clamps it to the range, then fires the vetoable change with the initial text as the old value and
    /// the action (Java <c>commitChanges</c>).
    /// </summary>
    public void CommitChanges()
    {
        var oo = GetValue();
        if (m_rangeSet)
        {
            string? error = null;
            if (oo is int ii)
            {
                if (m_minValue is double minValue && ii < minValue)
                {
                    error = oo + " < " + m_minValue;
                    oo = (int)minValue;
                }
                else if (m_maxValue is double maxValue && ii > maxValue)
                {
                    error = oo + " > " + m_maxValue;
                    oo = (int)maxValue;
                }
            }
            else if (oo is decimal bd)
            {
                //	Java: bd.doubleValue() < m_minValue.
                if (m_minValue is double minValue && (double)bd < minValue)
                {
                    error = oo + " < " + m_minValue;
                    oo = (decimal)minValue;	//	new BigDecimal(m_minValue)
                }
                else if (m_maxValue is double maxValue && (double)bd > maxValue)
                {
                    error = oo + " > " + m_maxValue;
                    oo = (decimal)maxValue;	//	new BigDecimal(m_maxValue)
                }
            }

            if (error is not null)
            {
                Log.Warning(error);
            }
        }

        try
        {
            FireVetoableChange(m_columnName, m_initialText, oo);
            FireActionPerformed();
        }
        catch (PropertyVetoException)
        {
            //	Java swallows the veto as well.
        }
    }

    /// <summary>
    /// Starts the calculator for an invalid entry (Java's deprecated
    /// <c>startCalculator(Container, String, DecimalFormat, int, String)</c> overload).
    /// </summary>
    /// <param name="jc">the component whose window owns the calculator.</param>
    /// <param name="value">the current text.</param>
    /// <param name="format">the number format.</param>
    /// <param name="displayType">the display type.</param>
    /// <param name="title">the calculator title.</param>
    /// <returns>the formatted result, or the original value.</returns>
    [Obsolete("Deprecated in Java: use StartCalculator(Control?, string?, DecimalFormat, int, string?, char).")]
    public static string StartCalculator(Control? jc, string? value,
        DecimalFormat format, int displayType, string? title)
        => StartCalculator(jc, value, format, displayType, title, ' ');

    /// <summary>
    /// Starts the calculator for an invalid entry (Java <c>startCalculator(Container, String, DecimalFormat, int, String,
    /// char)</c>).
    /// </summary>
    /// <param name="jc">the component whose window owns the calculator.</param>
    /// <param name="value">the current text.</param>
    /// <param name="format">the number format.</param>
    /// <param name="displayType">the display type.</param>
    /// <param name="title">the calculator title.</param>
    /// <param name="operator">an optional math operator (<c>+ - * / %</c>), or a space for none.</param>
    /// <returns>the formatted result, or the original value when the calculator is aborted.</returns>
    /// <remarks>
    /// <para>Java parses <paramref name="value"/> with the format, finds the owner window with
    /// <c>Env.getFrame(jc)</c>, creates <c>Calculator(frame, title, displayType, format, startValue)</c>, feeds it the
    /// optional operator with <c>calc.handleInput(operator)</c> when it is one of <c>*+-/%</c>, shows it with
    /// <c>AEnv.showCenterWindow(frame, calc)</c>, reads <c>calc.getNumber()</c> and formats the result — or returns
    /// <paramref name="value"/> when the calculator was aborted (<c>getNumber() == null</c>).</para>
    /// <para><b>Documented gap:</b> the <c>Calculator</c> class (682 Java lines, with currency conversion) is not ported and
    /// is not re-implemented here. Everything except the dialog is ported — the start-value parse with the same format and
    /// the frame lookup — and the missing dialog is reported through <see cref="CLogger"/>. The returned value is the
    /// original one, which is exactly Java's own abort path, so the caller's contract (a string to show, then the vetoable
    /// change) is preserved.</para>
    /// </remarks>
    public static string StartCalculator(Control? jc, string? value,
        DecimalFormat format, int displayType, string? title, char @operator)
    {
        Log.Config("Value=" + value);
        var startValue = 0m;	//	Java: new BigDecimal(0.0)
        try
        {
            if (!string.IsNullOrEmpty(value))
            {
                //	Java: Number number = format.parse(value); startValue = new BigDecimal(number.toString());
                if (!TryParseNumber(format, value, out var number))
                {
                    throw new FormatException("Number.format could not parse: " + value);
                }

                startValue = number;
            }
        }
        catch (FormatException pe)
        {
            //	Java: catch (ParseException pe) { log.info("InvalidEntry - " + pe.getMessage()); }
            Log.Info("InvalidEntry - " + pe.Message);
        }

        //	Find frame — Java: Frame frame = Env.getFrame(jc).
        var frame = jc?.FindForm() ?? Form.ActiveForm;
        //	Java (VNumber.java:718-762): Calculator calc = new Calculator(frame, title, displayType, format, startValue);
        //	if ("*+-/%".indexOf(operator) > -1) calc.handleInput(operator);
        //	AEnv.showCenterWindow(frame, calc); BigDecimal result = calc.getNumber();
        //	if (result != null) return format.format(result); else return value;
        var calc = new Calculator(frame, title, displayType, format, startValue);
        if (@operator != '\0' && new[] { '*', '+', '-', '/', '%' }.Contains(@operator))
        {
            calc.HandleInput(@operator);
        }

        AEnv.ShowCenterWindow(frame, calc);
        var result = calc.GetNumber();
        return result is null ? value ?? string.Empty : format.Format(result.Value);
    }

    /// <summary>
    /// Sets the field and, when there is one, adds the value-preference and record-info menu entries (Java
    /// <c>setField</c>).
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
    /// Makes the inner text field tab-focusable or not (Java <c>setFocusable</c>, BF [ 1834393 ]).
    /// </summary>
    /// <param name="value">whether the field can receive the focus.</param>
    /// <remarks>WinForms has no <c>Focusable</c> property on a control, so the flag is applied to
    /// <see cref="Control.TabStop"/> of the text field.</remarks>
    public void SetFocusable(bool value) => m_text!.TabStop = value;

    /// <summary>Removes an action listener (Java <c>removeActionListener</c>).</summary>
    /// <param name="listener">the listener.</param>
    public void RemoveActionListener(EventHandler listener) => m_actionListeners.Remove(listener);

    /// <summary>Registers an action listener (Java <c>addActionListener</c>).</summary>
    /// <param name="listener">the listener.</param>
    public void AddActionListener(EventHandler listener) => m_actionListeners.Add(listener);

    /// <summary>
    /// Raises the action event to the registered listeners (Java <c>fireActionPerformed</c>).
    /// </summary>
    /// <remarks>
    /// Java builds an <c>ActionEvent</c> whose command is the current AWT event's class name and whose modifiers/time come
    /// from <c>EventQueue</c>; WinForms has no such event carrier, so the port raises a plain <see cref="EventArgs"/> and
    /// notifies the listeners in the same last-to-first order as Java's listener list.
    /// </remarks>
    protected void FireActionPerformed()
    {
        for (var index = m_actionListeners.Count - 1; index >= 0; index--)
        {
            m_actionListeners[index](this, EventArgs.Empty);
        }
    }

    /// <summary>Whether the text was modified since the last <see cref="SetValue"/> (Java <c>isDirty</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsDirty() => m_modified;

    /// <summary>
    /// Rolls the text back to the last set value (Java <c>rollbackChanges</c>).
    /// </summary>
    public void RollbackChanges()
    {
        m_text!.Text = m_oldText ?? string.Empty;
        m_initialText = m_oldText;
        m_modified = false;
    }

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
    /// Registers a value-change listener — a no-op, as in Java (Java <c>addValueChangeListener</c> has an empty body with a
    /// <c>TODO</c>).
    /// </summary>
    /// <param name="listener">the listener.</param>
    public void AddValueChangeListener(ValueChangeListener listener)
    {
        _ = listener;
    }

    /// <summary>
    /// Registers a vetoable-change listener (Java <c>addVetoableChangeListener</c>; the port keeps the listeners so
    /// <see cref="CommitChanges"/> and <see cref="KeyReleased"/> can raise the event, see the type remarks).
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
    /// Sets the table editor border (Java inherits <c>JComponent.setBorder</c>; required by <see cref="VEditor"/>).
    /// </summary>
    /// <param name="border">the border, or <see langword="null"/> to remove it.</param>
    /// <remarks>
    /// Java's <c>VNumber</c> does not override <c>setBorder</c>: the border lives in the inherited <c>JComponent</c> field.
    /// The port's <see cref="CPanel"/> already carries that field and its paint support, so this member forwards to it and
    /// only exists to state the <see cref="VEditor"/> contract on the class.
    /// </remarks>
    public new void SetBorder(Border? border) => base.SetBorder(border);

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
    /// Formats a value with the display type's number format (Java's <c>m_format.format(Object)</c>).
    /// </summary>
    /// <param name="value">the value, normally a number.</param>
    /// <returns>the formatted text.</returns>
    /// <remarks>
    /// Java's <c>DecimalFormat.format(Object)</c> accepts a <c>Number</c> and throws <c>IllegalArgumentException</c> for
    /// anything else; the port converts with <see cref="Convert.ToDecimal(object, IFormatProvider)"/>, which throws
    /// <see cref="InvalidCastException"/>/<see cref="FormatException"/> for the same inputs (an unchecked equivalent).
    /// </remarks>
    private string FormatValue(object? value)
    {
        var format = m_format!;
        return value switch
        {
            null => string.Empty,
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

    /// <summary>
    /// Parses a number with the display type's format culture (the parse half Java got from
    /// <c>DecimalFormat.parse</c>; the ported <see cref="DecimalFormat"/> only formats).
    /// </summary>
    /// <param name="format">the format supplying the culture.</param>
    /// <param name="value">the text, or <see langword="null"/>.</param>
    /// <param name="number">the parsed value, or 0.</param>
    /// <returns><see langword="true"/> when the text parsed.</returns>
    private static bool TryParseNumber(DecimalFormat format, string? value, out decimal number)
    {
        number = 0m;
        if (value is null)
        {
            return false;
        }

        //	Sign, decimal point and the culture's thousands separator — the grammar DecimalFormat accepts.
        return decimal.TryParse(value, NumberStyles.Number, format.Culture, out number);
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
    /// The click handler Java installed with <c>this.addActionListener(this)</c>; it passes the empty action command,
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
    /// <c>ActionListener</c>, and the menu items carry their Java action command).
    /// </summary>
    /// <param name="actionCommand">the Java action command of the menu item.</param>
    /// <param name="source">the control that raised the action (unused).</param>
    private void OnPopupMenuAction(string actionCommand, Control? source) => ActionPerformed(actionCommand, source);
}
